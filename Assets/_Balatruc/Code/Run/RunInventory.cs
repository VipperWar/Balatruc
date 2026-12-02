using System.Collections.Generic;
using Balatruc.Core.Items;
using Balatruc.Data;
using UnityEngine;

namespace Balatruc.Run
{
    /// <summary>
    /// Objetos de la run en curso (RunManager.Items), como en The Binding of Isaac. Lo que se guarda son los ids en
    /// RunState; los ItemDefinition salen del ItemCatalog. Es también el IItemContext con el que actúan los efectos.
    ///   · Activo: solo cabe uno. Cambiarlo hay que confirmarlo (ItemPickup.Offer lo pregunta) y el anterior se pierde
    ///     en la expedición (RunState.lostLootIds). Llega con la barra llena; se usa con ella llena y la vacía.
    ///     Se recarga ganando duelos (AddVictoryCharge) o con el tiempo (Tick), según el objeto.
    ///     Los de un solo uso no tienen barra: al usarlos se pierden.
    ///   · Pasivos: se añaden a la lista y sus efectos se aplican al conseguirlos.
    ///   · Instantáneos: se aplican y desaparecen; no se guardan.
    ///   · Pools (CanAppear): no sale lo perdido ni lo que se tiene (activo o pasivos). Los instantáneos, siempre.
    ///   · Cartas: pueden salir en las pools, pero aún no hay baraja de la run donde guardarlas.
    /// </summary>
    public sealed class RunInventory : IItemContext
    {
        /// <summary>Resultado de intentar usar el activo.</summary>
        public enum UseResult
        {
            NoItem,
            NotCharged,
            Used
        }

        private readonly RunManager run;
        private static readonly HashSet<string> WarnedIds = new HashSet<string>();

        public RunInventory(RunManager run)
        {
            this.run = run;
        }

        private RunState State => run.State;

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => WarnedIds.Clear();

        /// <summary>El objeto activo que lleva el jugador, o null.</summary>
        public ItemDefinition ActiveItem => Find(State?.activeItemId);

        /// <summary>Los pasivos conseguidos, en orden (sin los que falten en el catálogo).</summary>
        public IEnumerable<ItemDefinition> Passives
        {
            get
            {
                if (State?.itemIds == null) yield break;
                foreach (string id in State.itemIds)
                {
                    var item = Find(id);
                    if (item != null) yield return item;
                }
            }
        }

        // ------------------------------------------------------------------ Pools

        /// <summary>
        /// ¿Puede salir en una pool? No, si se ha perdido en esta run o si ya se tiene (el activo o un pasivo).
        /// Los instantáneos siempre. Pásalo como filtro a LootTable.Roll.
        /// </summary>
        public bool CanAppear(LootDefinition loot)
        {
            if (loot == null) return false;
            if (State == null) return true;
            if (loot is ItemDefinition item && item.Kind == ItemKind.Instant) return true;
            if (State.lostLootIds.Contains(loot.Id)) return false;
            return !Owns(loot);
        }

        /// <summary>Lo lleva ahora: es el activo o uno de los pasivos.</summary>
        public bool Owns(LootDefinition loot) =>
            loot != null && State != null && (loot.Id == State.activeItemId || State.itemIds.Contains(loot.Id));

        // ------------------------------------------------------------------ Conseguir

        /// <summary>El activo que se perdería al conseguir <paramref name="loot"/>, o null si no hay que cambiar nada.</summary>
        public ItemDefinition WouldReplace(LootDefinition loot)
        {
            if (!(loot is ItemDefinition item) || !item.IsActive) return null;
            var current = ActiveItem;
            return current != null && current != item ? current : null;
        }

        /// <summary>
        /// Da un objeto o una carta sin preguntar: si es un activo y ya se lleva otro, el anterior se pierde.
        /// Desde el juego, usa ItemPickup.Offer, que pide confirmación. false si no se ha podido dar.
        /// </summary>
        public bool Give(LootDefinition loot)
        {
            if (State == null || loot == null) return false;

            switch (loot)
            {
                case ItemDefinition item:
                    GiveItem(item);
                    break;
                case CardDefinition card:
                    // TODO: a la baraja de la run, cuando exista en RunState.
                    Debug.LogWarning($"[Objetos] Carta {card.DisplayName}: aún no hay baraja de la run donde guardarla.");
                    return false;
                default:
                    Debug.LogWarning($"[Objetos] No se sabe dar {loot.name} ({loot.GetType().Name}).");
                    return false;
            }

            run.Save(); // GDD 10: se guarda tras compras y elecciones
            return true;
        }

        private void GiveItem(ItemDefinition item)
        {
            switch (item.Kind)
            {
                case ItemKind.Active:
                    var previous = ActiveItem;
                    if (previous == item) return; // ya lo lleva
                    if (previous != null) Lose(previous);
                    State.activeItemId = item.Id;
                    State.activeItemCharge = ActiveCharge.Full(item.Charges); // llega cargado
                    Debug.Log($"[Objetos] Objeto activo: {item.DisplayName} ({Describe(item)}).");
                    break;

                case ItemKind.Passive:
                    State.itemIds.Add(item.Id);
                    Debug.Log($"[Objetos] Pasivo conseguido: {item.DisplayName}.");
                    item.Apply(this);
                    break;

                default:
                    Debug.Log($"[Objetos] Instantáneo: {item.DisplayName}.");
                    item.Apply(this);
                    break;
            }
        }

        /// <summary>Se pierde en esta expedición: ya no vuelve a salir en ninguna pool.</summary>
        private void Lose(LootDefinition loot)
        {
            if (!State.lostLootIds.Contains(loot.Id)) State.lostLootIds.Add(loot.Id);
            Debug.Log($"[Objetos] {loot.DisplayName} se pierde en esta expedición: ya no saldrá en las pools.");
        }

        // ------------------------------------------------------------------ Usar y recargar el activo

        /// <summary>Partes de la barra del activo (0 si no lleva o si es de un solo uso).</summary>
        public int ActiveParts
        {
            get
            {
                var item = ActiveItem;
                return item != null && item.HasChargeBar ? item.Charges : 0;
            }
        }

        /// <summary>Partes llenas de la barra del activo.</summary>
        public int ActiveChargeParts => State?.activeItemCharge.charge ?? 0;

        /// <summary>Lo lleno de la barra (0–1), contando la parte que se llena con el tiempo. 1 si es de un solo uso.</summary>
        public float ActiveFill
        {
            get
            {
                var item = ActiveItem;
                if (item == null) return 0f;
                if (!item.HasChargeBar) return 1f;
                return State.activeItemCharge.Fill(item.Charges, item.RechargeSeconds, item.Recharge == RechargeMode.Time);
            }
        }

        /// <summary>Lleva un activo y se puede usar ya.</summary>
        public bool ActiveReady
        {
            get
            {
                var item = ActiveItem;
                return item != null && (!item.HasChargeBar || State.activeItemCharge.IsFull(item.Charges));
            }
        }

        /// <summary>
        /// Usa el activo si la barra está llena: aplica sus efectos y la vacía. Si es de un solo uso, se pierde en
        /// la expedición y deja el recuadro libre.
        /// </summary>
        public UseResult UseActive()
        {
            var item = ActiveItem;
            if (item == null) return UseResult.NoItem;
            if (!ActiveReady) return UseResult.NotCharged;

            item.Apply(this);
            if (item.SingleUse)
            {
                State.activeItemId = "";
                State.activeItemCharge = ActiveCharge.Empty;
                Debug.Log($"[Objetos] Usado (un solo uso): {item.DisplayName}.");
                Lose(item);
            }
            else
            {
                State.activeItemCharge = ActiveCharge.Empty;
                Debug.Log($"[Objetos] Usado: {item.DisplayName}. La barra se vacía ({Describe(item)}).");
            }

            run.Save();
            return UseResult.Used;
        }

        /// <summary>
        /// Duelo ganado: suma partes a la barra del activo (1 por un rival normal, 2 por el guardián o el jefe).
        /// También llena las barras por tiempo. Lo que sobra se pierde.
        /// </summary>
        public void AddVictoryCharge(bool guardianOrBoss)
        {
            var item = ActiveItem;
            if (item == null || !item.HasChargeBar) return;

            var before = State.activeItemCharge;
            State.activeItemCharge = before.Add(ActiveCharge.ForVictory(guardianOrBoss), item.Charges);
            if (State.activeItemCharge.charge == before.charge) return; // ya estaba llena

            Debug.Log($"[Objetos] Victoria{(guardianOrBoss ? " (guardián o jefe)" : "")}: {item.DisplayName} " +
                      $"{State.activeItemCharge.charge}/{item.Charges}.");
            run.Save();
        }

        /// <summary>Tiempo de exploración: recarga los activos por tiempo. Lo llama el HUD solo mientras se explora.</summary>
        public void Tick(float seconds)
        {
            var item = ActiveItem;
            if (item == null || !item.HasChargeBar || item.Recharge != RechargeMode.Time) return;

            bool wasFull = State.activeItemCharge.IsFull(item.Charges);
            State.activeItemCharge = State.activeItemCharge.Tick(seconds, item.RechargeSeconds, item.Charges);
            if (!wasFull && State.activeItemCharge.IsFull(item.Charges))
                Debug.Log($"[Objetos] {item.DisplayName} se ha recargado.");
        }

        /// <summary>Pruebas: quita todos los objetos y olvida los perdidos.</summary>
        public void Clear()
        {
            if (State == null) return;
            State.activeItemId = "";
            State.activeItemCharge = ActiveCharge.Empty;
            State.itemIds.Clear();
            State.lostLootIds.Clear();
        }

        private static string Describe(ItemDefinition item)
        {
            if (item.SingleUse) return "un solo uso";
            return item.Recharge == RechargeMode.Time
                ? $"se recarga en {item.RechargeSeconds:0} s"
                : $"barra de {item.Charges} parte(s), se recarga ganando duelos";
        }

        private static ItemDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var catalog = ItemCatalog.Instance;
            var item = catalog != null ? catalog.Find(id) : null;
            if (item == null && WarnedIds.Add(id))
                Debug.LogWarning($"[Objetos] No hay ningún objeto con id «{id}» en Resources/{ItemCatalog.ResourcePath}.");
            return item;
        }

        // ------------------------------------------------------------------ IItemContext

        public void AddChickpeas(int amount)
        {
            if (State == null) return;
            State.chickpeas = Mathf.Max(0, State.chickpeas + amount);
            Debug.Log($"[Objetos] Bolsa: {(amount >= 0 ? "+" : "")}{amount} garbanzos (total {State.chickpeas}).");
        }

        public void RevealSecretRooms()
        {
            // TODO: falta la funcionalidad (Lentes de la verdad). La sala secreta ya existe en el mapa
            // (RoomNode.secret, RoomTransitionTrigger.Reveal...): queda decidir qué se ve y cuánto dura.
            Debug.Log("[Objetos] Revelar salas secretas: aún sin funcionalidad.");
        }
    }
}

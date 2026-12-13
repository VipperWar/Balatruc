using System;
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
    ///   · Acompañante: solo cabe uno y cambiarlo se confirma como el activo (el anterior se pierde). Interviene en el
    ///     duelo (UseCompanion, desde el botón de la mesa de Truc) las veces por duelo de su objeto; BeginDuel las
    ///     recupera al empezar cada duelo. Si es de un solo uso, se marcha tras intervenir.
    ///   · Sucesos (Raise): los efectos IItemTriggeredEffect de lo que se lleva (activo, acompañante y pasivos)
    ///     reciben los RunEvent de la expedición: duelos, salida de piso...
    ///   · Condiciones: un activo con un efecto IItemUseCondition que dice que no, no se usa ni gasta la carga.
    ///   · Pools (CanAppear): no sale lo perdido ni lo que se tiene (activo, acompañante o pasivos). Los instantáneos, siempre.
    ///   · Cartas: pueden salir en las pools, pero aún no hay baraja de la run donde guardarlas.
    /// </summary>
    public sealed class RunInventory : IItemContext
    {
        /// <summary>Resultado de intentar usar el activo.</summary>
        public enum UseResult
        {
            NoItem,
            NotCharged,

            /// <summary>Cargado, pero ahora no se puede usar (IItemUseCondition): no se gasta nada.</summary>
            Unavailable,

            Used
        }

        private readonly RunManager run;
        private static readonly HashSet<string> WarnedIds = new HashSet<string>();

        public RunInventory(RunManager run)
        {
            this.run = run;
        }

        private RunState State => run.State;

        // Usos que le quedan al acompañante en el duelo en curso. No se guarda: los duelos no se guardan a medias.
        private int companionUsesLeft;

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => WarnedIds.Clear();

        /// <summary>El objeto activo que lleva el jugador, o null.</summary>
        public ItemDefinition ActiveItem => Find(State?.activeItemId);

        /// <summary>El acompañante que lleva el jugador, o null.</summary>
        public ItemDefinition CompanionItem => Find(State?.companionItemId);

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

        /// <summary>Lo lleva ahora: es el activo, el acompañante o uno de los pasivos.</summary>
        public bool Owns(LootDefinition loot) =>
            loot != null && State != null &&
            (loot.Id == State.activeItemId || loot.Id == State.companionItemId || State.itemIds.Contains(loot.Id));

        // ------------------------------------------------------------------ Conseguir

        /// <summary>
        /// El activo o el acompañante que se perdería al conseguir <paramref name="loot"/>, o null si no hay que
        /// cambiar nada.
        /// </summary>
        public ItemDefinition WouldReplace(LootDefinition loot)
        {
            if (!(loot is ItemDefinition item)) return null;
            var current = item.IsActive ? ActiveItem : item.IsCompanion ? CompanionItem : null;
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

                case ItemKind.Companion:
                    var previousCompanion = CompanionItem;
                    if (previousCompanion == item) return; // ya lo lleva
                    if (previousCompanion != null) Lose(previousCompanion);
                    State.companionItemId = item.Id;
                    companionUsesLeft = DuelSessions.Current != null ? item.UsesPerDuel : 0; // conseguido en mitad de un duelo
                    Debug.Log($"[Objetos] Acompañante: {item.DisplayName} " +
                              $"({(item.SingleUse ? "un solo uso" : $"{item.UsesPerDuel} uso(s) por duelo")}).");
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
            if (item == null)
            {
                ItemLog.Denied("Activo", "No llevas ningún objeto activo.");
                return UseResult.NoItem;
            }
            if (!ActiveReady)
            {
                var charge = State.activeItemCharge;
                ItemLog.Denied(item.DisplayName, item.Recharge == RechargeMode.Time
                    ? $"Aún se está recargando ({charge.timer:0} de {item.RechargeSeconds:0} s)."
                    : $"La barra aún no está llena ({charge.charge}/{item.Charges}; se llena ganando duelos).");
                return UseResult.NotCharged;
            }
            var blocking = item.BlockingEffect(this);
            if (blocking != null)
            {
                ItemLog.Denied(item.DisplayName, $"Ahora no se puede: {ItemLog.LabelOf(blocking)} ({WhyNot(blocking)}). No gasta la carga.");
                return UseResult.Unavailable;
            }

            ItemLog.Info($"▶ Usa el activo {item.DisplayName}.");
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

        // ------------------------------------------------------------------ Acompañante

        /// <summary>Empieza un duelo: el acompañante recupera sus usos (RunDuel lo llama antes de lanzarlo).</summary>
        public void BeginDuel()
        {
            var companion = CompanionItem;
            companionUsesLeft = companion != null ? companion.UsesPerDuel : 0;
        }

        /// <summary>Usos que le quedan al acompañante en este duelo.</summary>
        public int CompanionUsesLeft => CompanionItem != null ? companionUsesLeft : 0;

        /// <summary>
        /// ¿Puede intervenir ahora? Hace falta acompañante con usos, una partida en curso en la que le toque decidir al
        /// jugador (IDuelSession.PlayerCanAct) y que sus efectos se puedan aplicar (IItemUseCondition).
        /// </summary>
        public UseResult CanUseCompanion()
        {
            var companion = CompanionItem;
            if (companion == null) return UseResult.NoItem;
            if (companionUsesLeft <= 0) return UseResult.NotCharged;
            var duel = CurrentDuel;
            if (duel == null || !duel.PlayerCanAct || !CanApply(companion)) return UseResult.Unavailable;
            return UseResult.Used;
        }

        /// <summary>
        /// El acompañante interviene: aplica sus efectos y gasta un uso. Si es de un solo uso, se marcha y se pierde en
        /// la expedición. Si no puede (CanUseCompanion), no pasa nada y devuelve el motivo.
        /// </summary>
        public UseResult UseCompanion()
        {
            var result = CanUseCompanion();
            if (result != UseResult.Used)
            {
                var item = CompanionItem;
                ItemLog.Denied(item != null ? item.DisplayName : "Acompañante", result switch
                {
                    UseResult.NoItem => "No llevas acompañante.",
                    _ when CurrentDuel == null => "Solo interviene dentro de un duelo.",
                    UseResult.NotCharged => $"No le quedan usos en este duelo (0/{item?.UsesPerDuel}).",
                    _ => CurrentDuel == null ? "Solo interviene dentro de un duelo."
                       : !CurrentDuel.PlayerCanAct ? "Aún no te toca decidir."
                       : item?.BlockingEffect(this) is IItemEffect blocking ? $"{ItemLog.LabelOf(blocking)} ({WhyNot(blocking)})."
                       : "Ahora no puede.",
                });
                return result;
            }

            var companion = CompanionItem;
            companionUsesLeft--;
            ItemLog.Info($"▶ Interviene el acompañante {companion.DisplayName} (uso {companion.UsesPerDuel - companionUsesLeft}/{companion.UsesPerDuel}).");
            companion.Apply(this);
            if (companion.SingleUse)
            {
                State.companionItemId = "";
                companionUsesLeft = 0;
                Debug.Log($"[Objetos] {companion.DisplayName} ha intervenido y se marcha (un solo uso).");
                Lose(companion);
            }
            else
            {
                Debug.Log($"[Objetos] {companion.DisplayName} ha intervenido: le quedan {companionUsesLeft}/{companion.UsesPerDuel} en este duelo.");
            }

            run.Save();
            return UseResult.Used;
        }

        /// <summary>IItemContext: el acompañante no llegó a intervenir; recupera el uso (sin pasar de los del duelo).</summary>
        public void RefundCompanionUse()
        {
            var companion = CompanionItem;
            if (companion == null) return;
            companionUsesLeft = Mathf.Min(companionUsesLeft + 1, companion.UsesPerDuel);
            Debug.Log($"[Objetos] {companion.DisplayName} no ha llegado a intervenir: recupera el uso ({companionUsesLeft}/{companion.UsesPerDuel}).");
        }

        // Por qué un efecto no se puede aplicar ahora (para la consola).
        private string WhyNot(IItemEffect effect)
        {
            switch (effect)
            {
                case ScareCorridorRivalEffect _:
                    return CurrentEncounter == null ? "no hay ningún duelo al lado" : "este rival no huye y no da ventaja";
                case RevealSecretRoomsEffect _:
                    return MapExploration.Current == null ? "no hay mapa"
                         : DuelSessions.Current != null ? "en un duelo no"
                         : "no estás en la sala que da a una sala secreta sin descubrir";
                case SignalRivalTopCardsEffect _:
                    return "solo dentro de un duelo";
                case BuryCardForNextHandEffect _:
                    return CurrentDuel == null ? "solo dentro de un duelo" : "ahora no se puede enterrar ninguna carta";
                default:
                    return "su condición no se cumple";
            }
        }

        /// <summary>Pruebas: quita todos los objetos y olvida los perdidos.</summary>
        public void Clear()
        {
            if (State == null) return;
            State.activeItemId = "";
            State.activeItemCharge = ActiveCharge.Empty;
            State.companionItemId = "";
            companionUsesLeft = 0;
            State.itemIds.Clear();
            State.lostLootIds.Clear();
            State.keys = 0;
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

        // ------------------------------------------------------------------ Condiciones y sucesos

        /// <summary>
        /// ¿Se puede usar ahora? No, si algún efecto con condición (IItemUseCondition) dice que no.
        /// Para activos y acompañantes.
        /// </summary>
        public bool CanApply(ItemDefinition item)
        {
            if (item == null) return false;
            foreach (var effect in item.Effects)
                if (effect is IItemUseCondition condition && !condition.CanApply(this))
                    return false;
            return true;
        }

        /// <summary>Lo que se lleva ahora: activo, acompañante y pasivos (sin repetir).</summary>
        public List<ItemDefinition> Carried()
        {
            var carried = new List<ItemDefinition>();
            void Add(ItemDefinition item)
            {
                if (item != null && !carried.Contains(item)) carried.Add(item);
            }
            Add(ActiveItem);
            Add(CompanionItem);
            foreach (var passive in Passives) Add(passive);
            return carried;
        }

        /// <summary>
        /// Reparte un suceso de la expedición a los efectos que lo escuchan (IItemTriggeredEffect) de lo que se lleva.
        /// Se recorre una copia: un efecto puede dar o quitar objetos sin romper el reparto. Un efecto que falla no
        /// para a los demás.
        /// </summary>
        public void Raise(RunEvent runEvent)
        {
            if (State == null) return;
            foreach (var item in Carried())
            {
                foreach (var effect in item.Effects)
                {
                    if (!(effect is IItemTriggeredEffect triggered)) continue;
                    try
                    {
                        triggered.OnRunEvent(this, runEvent);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                        Debug.LogError($"[Objetos] {item.DisplayName} ha fallado con el suceso {runEvent.Kind}.");
                    }
                }
            }
        }

        // ------------------------------------------------------------------ IItemContext

        public int Chickpeas => State?.chickpeas ?? 0;

        public int FloorIndex => State?.floorIndex ?? 0;

        public bool IsTutorial => State != null && State.tutorial;

        public IDuelEncounter CurrentEncounter => DuelEncounters.Current;

        public IDuelSession CurrentDuel => DuelSessions.Current;

        public void AddChickpeas(int amount)
        {
            if (State == null) return;
            State.chickpeas = Mathf.Max(0, State.chickpeas + amount);
            Debug.Log($"[Objetos] Bolsa: {(amount >= 0 ? "+" : "")}{amount} garbanzos (total {State.chickpeas}).");
        }

        public int Keys => State?.keys ?? 0;

        public void AddKeys(int amount)
        {
            if (State == null) return;
            State.keys = Mathf.Max(0, State.keys + amount);
            Debug.Log($"[Objetos] Llaves: {(amount >= 0 ? "+" : "")}{amount} (total {State.keys}).");
        }

        /// <summary>
        /// Gasta una llave para abrir una cerradura (puerta o cofre) y guarda. false si no hay ninguna. Lo usarán las
        /// cerraduras cuando existan.
        /// </summary>
        public bool TrySpendKey()
        {
            if (State == null || State.keys <= 0) return false;
            State.keys--;
            Debug.Log($"[Objetos] Se gasta una llave (quedan {State.keys}).");
            run.Save();
            return true;
        }

        public int ConcealedSecretRoomsNextToPlayer =>
            MapExploration.Current != null && DuelSessions.Current == null
                ? MapExploration.Current.ConcealedSecretsNextToPlayer
                : 0;

        public int RevealSecretRoomsNextToPlayer() =>
            ConcealedSecretRoomsNextToPlayer > 0 ? MapExploration.Current.RevealSecretsNextToPlayer() : 0;

        public void ChooseDeckCardToPaint() => DeckPaintFlow.Begin();
    }
}

using System.Collections.Generic;
using Balatruc.Core.Common;
using Balatruc.Data;
using Balatruc.Rewards;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Map
{
    /// <summary>
    /// Puesto de la tienda (contenido de la sala Shop; de momento, el cubo del greybox). Con E abre ShopView.
    ///
    /// Provisional:
    ///   · La oferta sale de una pool (Pool_Tienda) con el rng de botín de la run, derivado del piso, la sala y las
    ///     renovaciones: la misma run da la misma oferta. Aún no se guarda: al recargar la partida, lo comprado
    ///     vuelve a estar a la venta (pendiente: guardar la oferta en RunState).
    ///   · Compra con garbanzos de la bolsa (GDD 9.5: sin deuda) y lo entrega ItemPickup.Offer, que pregunta si
    ///     cambia el activo.
    ///   · Los sobres salen de su propia pool (Pool_Sobres). Se pagan antes de abrirlos y se abren en Recompensa.
    /// </summary>
    public sealed class ShopStall : Interactable
    {
        [Tooltip("Lo que puede salir a la venta (Content/LootTables/Pool_Tienda).")]
        [SerializeField] private LootTable pool;
        [Tooltip("Huecos de objetos a la venta.")]
        [Min(1)] [SerializeField] private int offerCount = 3;
        [Tooltip("Sobres que pueden salir a la venta (Content/LootTables/Pool_Sobres).")]
        [SerializeField] private LootTable packPool;
        [Tooltip("Huecos de sobres a la venta.")]
        [Min(0)] [SerializeField] private int packCount = 3;
        [Tooltip("Garbanzos que cuesta renovar la oferta.")]
        [Min(0)] [SerializeField] private int rerollPrice = 5;
        [SerializeField] private LocalizedString shopPrompt = new LocalizedString("UI", "map.shop.prompt");

        private readonly List<LootDefinition> offers = new List<LootDefinition>();
        private readonly HashSet<int> sold = new HashSet<int>();
        private readonly List<BoosterPackDefinition> packs = new List<BoosterPackDefinition>();
        private int rerolls;
        private bool rolled;

        public override LocalizedString Prompt => shopPrompt;
        public override bool CanInteract => !ShopView.IsOpen;

        /// <summary>Lo que está a la venta. null = hueco vendido (IsSold) o sin nada que poner (la pool no da más).</summary>
        public IReadOnlyList<LootDefinition> Offers => offers;
        public bool IsSold(int index) => sold.Contains(index);
        public int OfferCount => offerCount;

        /// <summary>Los sobres a la venta. null = hueco vendido.</summary>
        public IReadOnlyList<BoosterPackDefinition> Packs => packs;
        public int PriceOf(BoosterPackDefinition pack) => packPool != null && pack != null ? packPool.PriceOf(pack) : 0;

        public int RerollPrice => rerollPrice;
        public static int Chickpeas => RunManager.Instance != null && RunManager.Instance.State != null ? RunManager.Instance.State.chickpeas : 0;

        public int PriceOf(LootDefinition loot) => pool != null && loot != null ? pool.PriceOf(loot) : 0;

        public override void Interact(PlayerInteractor player)
        {
            if (ShopView.IsOpen) return;
            if (!rolled) Roll();
            if (player != null) player.LockControls(true);
            ShopView.Open(this, player, () =>
            {
                if (player != null) player.LockControls(false);
            });
        }

        /// <summary>Compra el hueco <paramref name="index"/>. onDone(true) si se lo ha quedado y lo ha pagado.</summary>
        public void Buy(int index, PlayerInteractor player, System.Action<bool> onDone)
        {
            var run = RunManager.Instance;
            var loot = index >= 0 && index < offers.Count ? offers[index] : null;
            int price = PriceOf(loot);
            if (run == null || run.State == null || loot == null || run.State.chickpeas < price)
            {
                onDone?.Invoke(false);
                return;
            }

            ItemPickup.Offer(loot, player, given =>
            {
                if (given)
                {
                    run.Items.AddChickpeas(-price);
                    offers[index] = null;
                    sold.Add(index);
                    run.Save(); // GDD 10: se guarda tras las compras
                    Debug.Log($"[Tienda] Comprado {loot.DisplayName} por {price} garbanzos.");
                }
                onDone?.Invoke(given);
            });
        }

        /// <summary>
        /// Compra y abre el sobre <paramref name="index"/>. Se cobra antes de abrirlo: si se cierra el juego con el sobre
        /// a medias, no sale gratis. onDone(true) si se ha comprado.
        /// </summary>
        public void BuyPack(int index, System.Action<bool> onDone)
        {
            var run = RunManager.Instance;
            var pack = index >= 0 && index < packs.Count ? packs[index] : null;
            int price = PriceOf(pack);
            if (run == null || run.State == null || pack == null || run.State.chickpeas < price || RewardSceneLauncher.IsActive)
            {
                onDone?.Invoke(false);
                return;
            }

            run.Items.AddChickpeas(-price);
            packs[index] = null;
            run.Save(); // GDD 10: se guarda tras las compras
            Debug.Log($"[Tienda] Comprado el sobre {pack.name} por {price} garbanzos.");
            BoosterPackOpener.Open(pack, SeededRng.Derive(run.State.seed, run.State.floorIndex, RoomId, rerolls, index), _ => onDone?.Invoke(true));
        }

        /// <summary>Renueva lo que queda a la venta pagando RerollPrice. false si no llega la bolsa.</summary>
        public bool Reroll()
        {
            var run = RunManager.Instance;
            if (run == null || run.State == null || run.State.chickpeas < rerollPrice) return false;
            run.Items.AddChickpeas(-rerollPrice);
            rerolls++;
            Roll();
            run.Save();
            return true;
        }

        /// <summary>Solo depuración: llena la bolsa para probar la tienda.</summary>
        public void DebugAddChickpeas(int amount)
        {
            var run = RunManager.Instance;
            if (run != null && run.State != null) run.Items.AddChickpeas(amount);
        }

        private void Roll()
        {
            rolled = true;
            offers.Clear();
            sold.Clear();
            packs.Clear();
            var run = RunManager.Instance;
            if (pool != null && run != null && run.Seeds != null && run.State != null)
            {
                int floor = run.State.floorIndex;
                var rng = run.Seeds.Create(RngSystem.Loot, SeededRng.Derive(floor, RoomId, rerolls));
                offers.AddRange(pool.Roll(rng, offerCount, run.Items.CanAppear));
                if (packPool != null && packCount > 0)
                    foreach (var loot in packPool.Roll(rng, packCount)) // después de los objetos: no cambia su sorteo
                        if (loot is BoosterPackDefinition pack) packs.Add(pack);
            }
            while (offers.Count < offerCount) offers.Add(null);
        }

        private int RoomId => Room != null && Room.Node != null ? Room.Node.id : 0;

        /// <summary>Lo usan las herramientas de editor al montar el contenido de la tienda.</summary>
        public void SetUpPacks(LootTable shopPackPool) => packPool = shopPackPool;

        /// <summary>Lo usan las herramientas de editor al montar el contenido de la tienda.</summary>
        public void SetUp(LootTable shopPool) => pool = shopPool;
    }
}

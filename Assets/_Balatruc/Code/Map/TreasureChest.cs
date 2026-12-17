using System.Collections;
using Balatruc.Core.Common;
using Balatruc.Data;
using Balatruc.Presentation.Audio;
using Balatruc.Presentation.Hud;
using Balatruc.Rewards;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Map
{
    /// <summary>
    /// Cofre de la sala de tesoro. Con E se abre, enseña lo que hay y lo entrega (ItemPickup.Offer). El contenido sale
    /// de la pool de tesoro con el rng de botín del piso y la sala, así que al recargar toca lo mismo.
    /// La sala queda resuelta al quedárselo. Si se rechaza (cambiar de activo o de acompañante), el cofre sigue ahí.
    /// </summary>
    public sealed class TreasureChest : Interactable
    {
        [Tooltip("Lo que puede salir (Content/LootTables/Pool_CofreTesoro).")]
        [SerializeField] private LootTable pool;

        [Tooltip("Tapa: gira sobre su eje X al abrirse.")]
        [SerializeField] private Transform lid;

        [Tooltip("Grados que gira la tapa.")]
        [SerializeField] private float openAngle = -105f;

        [Tooltip("Dibujo de lo que sale del cofre.")]
        [SerializeField] private SpriteRenderer reward;

        [SerializeField] private LocalizedString openPrompt = new LocalizedString("UI", "map.chest.prompt");
        [Tooltip("{0} = nombre, {1} = descripción.")]
        [SerializeField] private LocalizedString foundMessage = new LocalizedString("UI", "map.chest.found");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");

        private const float OpenSeconds = 0.45f;
        private const float RiseSeconds = 0.5f;
        private const float RiseHeight = 0.9f;
        private const float RewardSize = 0.9f;
        private const float MessageOffset = -250f; // debajo del cofre, para que se vea lo que ha salido
        private const int SeedSalt = 31; // distinto del de la tienda y los eventos

        private Quaternion closedRotation;
        private Vector3 rewardOrigin;
        private bool busy;
        private bool lidOpen;

        private bool Resolved => Room != null && Room.Node != null && Room.Node.resolved;

        public override LocalizedString Prompt => openPrompt;
        public override bool CanInteract => !busy && !Resolved;

        private void Awake()
        {
            if (lid) closedRotation = lid.localRotation;
            if (reward)
            {
                rewardOrigin = reward.transform.localPosition;
                reward.enabled = false;
            }
        }

        // Al volver a la sala, ya abierto. En Start: MapBuilder asigna Room justo después de crear el contenido.
        private void Start()
        {
            if (Resolved) SetLid(1f);
        }

        // Si la sala se apaga a medias, que el cofre no se quede bloqueado.
        private void OnDisable() => busy = false;

        public override void Interact(PlayerInteractor player)
        {
            if (!CanInteract) return;
            busy = true;
            if (player != null) player.LockControls(true);
            StartCoroutine(OpenRoutine(player));
        }

        private IEnumerator OpenRoutine(PlayerInteractor player)
        {
            int seed = Seed();
            var loot = Roll(seed);

            if (!lidOpen)
            {
                SfxPlayer.PlayCardShuffle();
                for (float t = 0f; t < OpenSeconds; t += Time.deltaTime)
                {
                    SetLid(Mathf.SmoothStep(0f, 1f, t / OpenSeconds));
                    yield return null;
                }
                SetLid(1f);
            }

            if (loot == null) // la pool no da más
            {
                Finish(player, taken: true);
                yield break;
            }

            yield return ShowReward(loot);

            var pack = loot as BoosterPackDefinition;
            string title = pack != null ? BoosterPackOpener.NameOf(pack) : loot.DisplayName;
            string description = pack != null ? BoosterPackOpener.DescriptionOf(pack) : loot.Description;
            ConfirmDialog.Show(foundMessage.GetLocalizedString(title, description), okLabel.GetLocalizedString(), onClosed: () =>
            {
                if (pack != null) BoosterPackOpener.Open(pack, seed, _ => Finish(player, taken: true));
                else ItemPickup.Offer(loot, null, given => Finish(player, given));
            }, panelYOffset: MessageOffset);
        }

        private IEnumerator ShowReward(LootDefinition loot)
        {
            if (reward == null || loot.Icon == null) yield break;
            reward.sprite = loot.Icon;
            var size = loot.Icon.bounds.size;
            float scale = RewardSize / Mathf.Max(0.01f, Mathf.Max(size.x, size.y));
            reward.enabled = true;
            for (float t = 0f; t < RiseSeconds; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / RiseSeconds, 3f);
                reward.transform.localPosition = rewardOrigin + Vector3.up * (RiseHeight * k);
                reward.transform.localScale = Vector3.one * (scale * k);
                yield return null;
            }
            reward.transform.localPosition = rewardOrigin + Vector3.up * RiseHeight;
            reward.transform.localScale = Vector3.one * scale;
        }

        private void Finish(PlayerInteractor player, bool taken)
        {
            if (taken)
            {
                if (Room != null && Room.Node != null) Room.Node.resolved = true;
                if (RunManager.Instance != null) RunManager.Instance.Save();
                if (reward) reward.enabled = false;
            }
            busy = false;
            if (player != null) player.LockControls(false);
        }

        private void SetLid(float amount)
        {
            lidOpen = amount >= 1f;
            if (lid) lid.localRotation = Quaternion.AngleAxis(openAngle * amount, Vector3.right) * closedRotation;
        }

        private int Seed()
        {
            var state = RunManager.Instance != null ? RunManager.Instance.State : null;
            return SeededRng.Derive(SeedSalt, state != null ? state.floorIndex : 0, Room != null && Room.Node != null ? Room.Node.id : 0);
        }

        private LootDefinition Roll(int seed)
        {
            var run = RunManager.Instance;
            if (pool == null || run == null || run.State == null || run.Seeds == null) return null;
            var result = pool.Roll(run.Seeds.Create(RngSystem.Loot, seed), 1, run.Items.CanAppear);
            return result.Count > 0 ? result[0] : null;
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(LootTable treasurePool, Transform chestLid, SpriteRenderer rewardSprite)
        {
            pool = treasurePool;
            lid = chestLid;
            reward = rewardSprite;
        }
    }
}

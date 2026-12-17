using System.Collections;
using Balatruc.Data;
using Balatruc.Map;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Serialization;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Trufa, la perra, en la sala del último duelo: al hablarle se une como acompañante (GDD 8.3 y 9.4). Le da al
    /// jugador su objeto, así que en la mesa de Truc sale su carta y se puede usar su habilidad. Después se va a esperar
    /// junto a la mesa.
    /// </summary>
    public sealed class CompanionPickup : Interactable
    {
        [Tooltip("Lo que se ve del acompañante.")]
        [FormerlySerializedAs("plane")]
        [SerializeField] private GameObject visual;

        [Tooltip("Objeto acompañante que se lleva el jugador.")]
        [SerializeField] private ItemDefinition companion;

        [Tooltip("Adónde va al unirse (junto a la mesa del duelo).")]
        [SerializeField] private Transform joinPoint;

        [Tooltip("Brillo que llama la atención. Se apaga al unirse.")]
        [SerializeField] private GameObject glow;

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString pickPrompt = new LocalizedString("UI", "tutorial.companion.prompt");
        [SerializeField] private LocalizedString message = new LocalizedString("UI", "tutorial.companion.text");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");

        private const float WalkSpeed = 6f;
        private const float HopHeight = 0.35f;
        private const float HopLength = 1.1f;

        private bool taken;

        private static bool Joined => TutorialDirector.Instance != null && TutorialDirector.Instance.HasCompanion;

        public override LocalizedString Prompt => pickPrompt;
        public override bool CanInteract => !taken && !Joined;

        private void OnEnable()
        {
            taken = false;
            if (glow) glow.SetActive(!Joined);
            if (Joined) PlaceAtTable();
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!CanInteract) return;
            taken = true;
            TutorialDialog.Say(player, message.GetLocalizedString(), okLabel.GetLocalizedString(), () =>
            {
                var run = RunManager.Instance;
                if (run != null && companion != null) run.Items.Give(companion);
                if (TutorialDirector.Instance != null) TutorialDirector.Instance.JoinCompanion();
                if (glow) glow.SetActive(false);
                if (isActiveAndEnabled) StartCoroutine(GoToTable());
            });
        }

        /// <summary>A saltitos hasta la mesa.</summary>
        private IEnumerator GoToTable()
        {
            if (visual == null || joinPoint == null) yield break;
            var from = visual.transform.position;
            var to = joinPoint.position;
            float distance = Vector3.Distance(from, to);
            for (float walked = 0f; walked < distance; walked += WalkSpeed * Time.deltaTime)
            {
                float hop = Mathf.Abs(Mathf.Sin(walked / HopLength * Mathf.PI)) * HopHeight;
                visual.transform.position = Vector3.Lerp(from, to, walked / distance) + Vector3.up * hop;
                yield return null;
            }
            PlaceAtTable();
        }

        private void PlaceAtTable()
        {
            if (visual != null && joinPoint != null) visual.transform.position = joinPoint.position;
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(GameObject companionVisual, ItemDefinition item = null, Transform tablePoint = null, GameObject glowVisual = null)
        {
            visual = companionVisual;
            companion = item;
            joinPoint = tablePoint;
            glow = glowVisual;
        }
    }
}

using Balatruc.Map;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Avión de papel de la sala de práctica: al cogerlo se une la amiga estratega (acompañante, GDD 8.3).
    /// PROVISIONAL: de momento solo cambia el estado del guion (TutorialDirector.HasCompanion) y lo explica;
    /// su habilidad se usará cuando exista la mesa de Truc. Desaparece al cogerlo.
    /// </summary>
    public sealed class CompanionPickup : Interactable
    {
        [Tooltip("Avión de papel (visual).")]
        [SerializeField] private GameObject plane;

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString pickPrompt = new LocalizedString("UI", "tutorial.companion.prompt");
        [SerializeField] private LocalizedString message = new LocalizedString("UI", "tutorial.companion.text");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");

        private static bool Joined => TutorialDirector.Instance != null && TutorialDirector.Instance.HasCompanion;

        public override LocalizedString Prompt => pickPrompt;
        public override bool CanInteract => !Joined;

        private void OnEnable()
        {
            if (plane) plane.SetActive(!Joined);
        }

        public override void Interact(PlayerInteractor player)
        {
            if (Joined) return;
            if (plane) plane.SetActive(false);
            TutorialDialog.Say(player, message.GetLocalizedString(), okLabel.GetLocalizedString(), () =>
            {
                if (TutorialDirector.Instance != null) TutorialDirector.Instance.JoinCompanion();
            });
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(GameObject planeVisual) => plane = planeVisual;
    }
}

using Balatruc.Map;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Pedestal de la corona (sala de recompensa del tutorial, GDD 7.2): elegir y equipar un Rey.
    /// PROVISIONAL hasta tener los Reyes: dos opciones con su efecto en texto; el elegido se queda en el guion
    /// (TutorialDirector.ChosenKing) y no pasa a la colección (GDD 6.1). Al elegir, la sala queda resuelta.
    /// </summary>
    public sealed class KingPedestal : Interactable
    {
        [Tooltip("Corona y cartas sobre el pedestal. Se ocultan al elegir.")]
        [SerializeField] private GameObject offer;

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString pedestalPrompt = new LocalizedString("UI", "tutorial.king.prompt");
        [SerializeField] private LocalizedString message = new LocalizedString("UI", "tutorial.king.text");
        [SerializeField] private LocalizedString kingA = new LocalizedString("UI", "tutorial.king.a");
        [SerializeField] private LocalizedString kingB = new LocalizedString("UI", "tutorial.king.b");
        [Tooltip("{0} = el Rey elegido.")]
        [SerializeField] private LocalizedString chosenMessage = new LocalizedString("UI", "tutorial.king.chosen");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");

        private bool Resolved => Room != null && Room.Node != null && Room.Node.resolved;

        public override LocalizedString Prompt => pedestalPrompt;
        public override bool CanInteract => !Resolved;

        private void OnEnable()
        {
            if (offer) offer.SetActive(!Resolved);
        }

        public override void Interact(PlayerInteractor player)
        {
            if (Resolved) return;
            string a = kingA.GetLocalizedString(), b = kingB.GetLocalizedString();
            // Sin cancelación: Esc no hace nada, hay que elegir uno.
            TutorialDialog.Choose(player, message.GetLocalizedString(), new[] { a, b }, choice =>
            {
                string king = choice == 0 ? a : b;
                if (offer) offer.SetActive(false);
                if (TutorialDirector.Instance != null) TutorialDirector.Instance.ChooseKing(king);
                TutorialDialog.Say(player, chosenMessage.GetLocalizedString(king), okLabel.GetLocalizedString(), () =>
                {
                    if (Room != null && Room.Node != null && TutorialDirector.Instance != null)
                        TutorialDirector.Instance.ResolveRoom(Room.Node.id);
                });
            }, cancelIndex: -1);
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(GameObject offerVisual) => offer = offerVisual;
    }
}

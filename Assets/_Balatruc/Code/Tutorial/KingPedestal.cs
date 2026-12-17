using System.Collections.Generic;
using Balatruc.Map;
using CraftCards;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Pedestal de la corona (sala de recompensa del tutorial, GDD 7.2): elegir y equipar un Rey entre los que flotan
    /// encima. El elegido se juega en el último duelo (TutorialDirector.ChosenKing) y no pasa a la colección (GDD 6.1).
    /// Al elegir, la sala queda resuelta.
    /// </summary>
    public sealed class KingPedestal : Interactable
    {
        [Tooltip("Corona y cartas sobre el pedestal. Se ocultan al elegir.")]
        [SerializeField] private GameObject offer;

        [Tooltip("Reyes a elegir (cartas de Rey ya hechas).")]
        [SerializeField] private List<CardData> kings = new List<CardData>();

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString pedestalPrompt = new LocalizedString("UI", "tutorial.king.prompt");
        [SerializeField] private LocalizedString message = new LocalizedString("UI", "tutorial.king.text");
        [Tooltip("{0} = el Rey elegido.")]
        [SerializeField] private LocalizedString chosenMessage = new LocalizedString("UI", "tutorial.king.chosen");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");

        private bool Resolved => Room != null && Room.Node != null && Room.Node.resolved;

        public override LocalizedString Prompt => pedestalPrompt;
        public override bool CanInteract => !Resolved && kings.Count > 0;

        private void OnEnable()
        {
            if (offer) offer.SetActive(!Resolved);
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!CanInteract) return;
            var options = new string[kings.Count];
            var text = new System.Text.StringBuilder(message.GetLocalizedString());
            for (int i = 0; i < kings.Count; i++)
            {
                options[i] = ShortName(kings[i]);
                text.Append($"\n\n<b>{options[i]}</b> · {kings[i].description}");
            }

            // Sin cancelación: Esc no hace nada, hay que elegir uno.
            TutorialDialog.Choose(player, text.ToString(), options, choice =>
            {
                var king = kings[choice];
                if (offer) offer.SetActive(false);
                if (TutorialDirector.Instance != null) TutorialDirector.Instance.ChooseKing(king);
                TutorialDialog.Say(player, chosenMessage.GetLocalizedString(ShortName(king)), okLabel.GetLocalizedString(), () =>
                {
                    if (Room != null && Room.Node != null && TutorialDirector.Instance != null)
                        TutorialDirector.Instance.ResolveRoom(Room.Node.id);
                });
            }, cancelIndex: -1);
        }

        /// <summary>«Goku · Super Saiyan» → «Goku»: el nombre entero no cabe en el botón.</summary>
        private static string ShortName(CardData king) => king.cardName.Split('·')[0].Trim();

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(GameObject offerVisual) => offer = offerVisual;

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetKings(IEnumerable<CardData> cards) => kings = new List<CardData>(cards);
    }
}

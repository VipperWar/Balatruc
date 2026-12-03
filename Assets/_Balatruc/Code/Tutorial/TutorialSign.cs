using Balatruc.Map;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Carta que brilla en el aire (sala del sueño): enseña a interactuar con E. Al leerla por primera vez,
    /// la sala queda resuelta y se abre su puerta de luz. Se puede volver a leer.
    /// </summary>
    public sealed class TutorialSign : Interactable
    {
        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString readPrompt = new LocalizedString("UI", "tutorial.sign.prompt");
        [SerializeField] private LocalizedString message = new LocalizedString("UI", "tutorial.sign.text");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");

        public override LocalizedString Prompt => readPrompt;

        public override void Interact(PlayerInteractor player)
        {
            TutorialDialog.Say(player, message.GetLocalizedString(), okLabel.GetLocalizedString(), () =>
            {
                if (Room != null && Room.Node != null && TutorialDirector.Instance != null)
                    TutorialDirector.Instance.ResolveRoom(Room.Node.id);
            });
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetTexts(LocalizedString prompt, LocalizedString text)
        {
            readPrompt = prompt;
            message = text;
        }
    }
}

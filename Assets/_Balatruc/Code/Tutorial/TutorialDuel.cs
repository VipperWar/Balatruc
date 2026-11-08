using Balatruc.Map;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Duelo de sala del tutorial (sala a sala: primer duelo; los dos modos: duelo de práctica).
    /// PROVISIONAL hasta tener la mesa de Truc: un diálogo explica las reglas y deja elegir ganar o perder.
    /// Perder no penaliza (GDD 7.2): el rival sigue ahí y se repite. Al ganar, la sala queda resuelta
    /// y se avisa con DuelEvents.Won (el guion abre la puerta o, en la práctica, despierta al niño).
    /// Con Requires Companion, el duelo no empieza hasta tener a la amiga estratega.
    /// </summary>
    public sealed class TutorialDuel : Interactable
    {
        [Tooltip("Rival (marcador visual). Se oculta al ganar.")]
        [SerializeField] private GameObject rival;

        [Tooltip("Solo se puede jugar con acompañante (duelo de práctica).")]
        [SerializeField] private bool requiresCompanion;

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString duelPrompt = new LocalizedString("UI", "tutorial.duel1.prompt");
        [SerializeField] private LocalizedString rules = new LocalizedString("UI", "tutorial.duel1.text");
        [SerializeField] private LocalizedString winLabel = new LocalizedString("UI", "tutorial.duel.win");
        [SerializeField] private LocalizedString loseLabel = new LocalizedString("UI", "tutorial.duel.lose");
        [SerializeField] private LocalizedString lostMessage = new LocalizedString("UI", "tutorial.duel.lost");
        [SerializeField] private LocalizedString needCompanion = new LocalizedString("UI", "tutorial.duel2.needcompanion");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");

        private bool Resolved => Room != null && Room.Node != null && Room.Node.resolved;

        public override LocalizedString Prompt => duelPrompt;
        public override bool CanInteract => !Resolved;

        private void OnEnable()
        {
            if (rival) rival.SetActive(!Resolved);
        }

        public override void Interact(PlayerInteractor player)
        {
            if (Resolved) return;

            var director = TutorialDirector.Instance;
            if (requiresCompanion && director != null && !director.HasCompanion)
            {
                TutorialDialog.Say(player, needCompanion.GetLocalizedString(), okLabel.GetLocalizedString());
                return;
            }

            // Esc cuenta como perder: nunca se gana sin elegirlo.
            TutorialDialog.Choose(player, rules.GetLocalizedString(),
                new[] { winLabel.GetLocalizedString(), loseLabel.GetLocalizedString() },
                choice =>
                {
                    if (choice == 0) Win();
                    else Lose(player);
                },
                cancelIndex: 1);
        }

        // Aquí se conectará el resultado del duelo de Truc.
        private void Win()
        {
            if (Room == null || Room.Node == null) return;
            Room.Node.resolved = true;
            if (rival) rival.SetActive(false);
            DuelEvents.RaiseWon(Room.Node.id);
        }

        private void Lose(PlayerInteractor player)
        {
            if (Room != null && Room.Node != null) DuelEvents.RaiseLost(Room.Node.id);
            TutorialDialog.Say(player, lostMessage.GetLocalizedString(), okLabel.GetLocalizedString());
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(GameObject rivalVisual, bool companionRequired, LocalizedString prompt, LocalizedString rulesText)
        {
            rival = rivalVisual;
            requiresCompanion = companionRequired;
            duelPrompt = prompt;
            rules = rulesText;
        }
    }
}

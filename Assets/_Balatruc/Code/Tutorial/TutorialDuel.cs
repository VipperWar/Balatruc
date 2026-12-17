using System;
using System.Collections.Generic;
using Balatruc.Combat;
using Balatruc.Core.AI;
using Balatruc.Core.Map;
using Balatruc.Map;
using CraftCards;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Duelo de sala del tutorial (sala a sala: primer duelo; los dos modos: duelo de práctica).
    /// Al interactuar lanza la escena <c>PartidaCartas</c> pasándole los mazos y reyes configurados
    /// (o la baraja española por defecto).
    /// Perder no penaliza (GDD 7.2): el rival sigue ahí y se repite. Al ganar, la sala queda resuelta
    /// y se avisa con DuelEvents.Won (el guion abre la puerta o, en la práctica, despierta al niño).
    /// Con Requires Companion (el último duelo), no empieza hasta que se une Trufa; la primera vez explica antes las
    /// reglas, y se juega con el Rey elegido en la corona.
    /// </summary>
    public sealed class TutorialDuel : Interactable
    {
        [Tooltip("Rival (marcador visual). Se oculta al ganar.")]
        [SerializeField] private GameObject rival;

        [Tooltip("Solo se puede jugar con acompañante (duelo de práctica).")]
        [SerializeField] private bool requiresCompanion;

        [Header("Mazos y Reyes de la Partida (Opcional: vacío = Baraja Española)")]
        [Tooltip("Mazo y reyes del jugador para este duelo. Si se deja vacío, se usa la baraja española.")]
        [SerializeField] private ParticipantDeckConfig mazoJugador = new ParticipantDeckConfig();

        [Tooltip("Mazo y reyes del rival para este duelo. Si se deja vacío, se usa la baraja española.")]
        [SerializeField] private ParticipantDeckConfig mazoRival = new ParticipantDeckConfig();

        [Header("Dificultad de la IA")]
        [Tooltip("Dificultad fija de la IA para este duelo del tutorial.")]
        [SerializeField] private NpcDifficulty dificultadRival = NpcDifficulty.Novice;

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString duelPrompt = new LocalizedString("UI", "tutorial.duel1.prompt");
        [SerializeField] private LocalizedString rules = new LocalizedString("UI", "tutorial.duel1.text");
        [SerializeField] private LocalizedString winLabel = new LocalizedString("UI", "tutorial.duel.win");
        [SerializeField] private LocalizedString loseLabel = new LocalizedString("UI", "tutorial.duel.lose");
        [SerializeField] private LocalizedString lostMessage = new LocalizedString("UI", "tutorial.duel.lost");
        [SerializeField] private LocalizedString needCompanion = new LocalizedString("UI", "tutorial.duel2.needcompanion");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");

        private bool busy;
        private bool rulesShown;
        private bool Resolved => Room != null && Room.Node != null && Room.Node.resolved;

        public ParticipantDeckConfig MazoJugador => mazoJugador;
        public ParticipantDeckConfig MazoRival => mazoRival;

        public override LocalizedString Prompt => duelPrompt;
        public override bool CanInteract => !Resolved && !busy && !PartidaCartasLauncher.IsActive;

        private void OnEnable()
        {
            if (!PartidaCartasLauncher.IsActive)
            {
                busy = false;
            }
            if (rival) rival.SetActive(!Resolved);
        }

        public override void Interact(PlayerInteractor player)
        {
            if (Resolved || busy || PartidaCartasLauncher.IsActive) return;

            var director = TutorialDirector.Instance;
            if (requiresCompanion && director != null && !director.HasCompanion)
            {
                TutorialDialog.Say(player, needCompanion.GetLocalizedString(), okLabel.GetLocalizedString());
                return;
            }

            if (requiresCompanion && !rulesShown && rules != null && !rules.IsEmpty)
            {
                rulesShown = true;
                busy = true;
                TutorialDialog.Say(player, rules.GetLocalizedString(), okLabel.GetLocalizedString(), () => StartDuel(player));
                return;
            }

            StartDuel(player);
        }

        private void StartDuel(PlayerInteractor player)
        {
            busy = true;
            if (player != null) player.LockControls(true);

            try
            {
                // La práctica es la sala Boss del tutorial: carga y recompensa como un jefe.
                bool practice = Room != null && Room.Node != null && Room.Node.type == RoomType.Boss;
                DuelKind kind = practice ? DuelKind.Boss : DuelKind.Normal;
                string encounterKey = RunDuel.RoomKey(Room != null && Room.Node != null ? Room.Node.id : -1);
                RunDuel.Launch(
                    kind,
                    encounterKey,
                    PlayerDeck(),
                    mazoRival,
                    victoria =>
                    {
                        busy = false;
                        if (player != null) player.LockControls(false);

                        if (victoria)
                        {
                            Win();
                        }
                        else
                        {
                            Lose(player);
                        }
                    },
                    NpcPersonality.ForDifficulty(dificultadRival),
                    recompensaVictoria: DuelCardRewards.For(kind, encounterKey));
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                busy = false;
                if (player != null) player.LockControls(false);
            }
        }

        /// <summary>Permite configurar por código los mazos y reyes del jugador y del rival para este duelo.</summary>
        public void SetDecks(
            IEnumerable<CardData> cartasJugador,
            IEnumerable<CardData> reyesJugador,
            IEnumerable<CardData> cartasRival,
            IEnumerable<CardData> reyesRival)
        {
            mazoJugador = new ParticipantDeckConfig(cartasJugador, reyesJugador);
            mazoRival = new ParticipantDeckConfig(cartasRival, reyesRival);
        }

        /// <summary>El mazo configurado con el Rey de la corona, si ya se ha elegido.</summary>
        private ParticipantDeckConfig PlayerDeck()
        {
            var king = TutorialDirector.Instance != null ? TutorialDirector.Instance.ChosenKing : null;
            return king != null ? new ParticipantDeckConfig(mazoJugador.cartas, new[] { king }) : mazoJugador;
        }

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
            if (lostMessage != null && !lostMessage.IsEmpty)
            {
                TutorialDialog.Say(player, lostMessage.GetLocalizedString(), okLabel.GetLocalizedString());
            }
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

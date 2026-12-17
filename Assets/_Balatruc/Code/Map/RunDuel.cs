using System;
using Balatruc.Combat;
using Balatruc.Core.AI;
using Balatruc.Core.Map;
using Balatruc.Data;
using Balatruc.Rewards;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Único punto para lanzar un duelo de la expedición (pasillos, jefe y tutorial). Rodea a PartidaCartasLauncher
    /// con lo que la run necesita alrededor de cada duelo:
    ///   1. Recupera los usos del acompañante (RunInventory.BeginDuel) y prepara el duelo (DuelPreparation): la ventaja guardada de ese encuentro (RunState.duelBoons) y los
    ///      objetos que escuchan RunEventKind.DuelStarting. Los tantos de salida pasan a PartidaCartasSetup.
    ///      Las cartas pintadas con el Rotulador permanente (RunState.cardPaints) también van al duelo.
    ///   2. Al acabar, gasta la ventaja y cierra el duelo en la run (RunManager.ReportDuel: garbanzos, carga del
    ///      activo y sucesos para los objetos). Después avisa a quien lo lanzó, que resuelve el pasillo o la sala.
    /// En la run del tutorial, el primer duelo (DuelKind.Normal, en el pasillo o en la sala) es la partida guionizada de la
    /// abuela (PartidaCartasTutorial). El de práctica (jefe) es una partida normal.
    /// Sin run en marcha (escenas de prueba), lanza el duelo sin más.
    /// </summary>
    public static class RunDuel
    {
        public static void Launch(
            DuelKind kind,
            string encounterKey,
            ParticipantDeckConfig mazoJugador,
            ParticipantDeckConfig mazoRival,
            Action<bool> onFinished,
            NpcPersonality personalidadRival = null,
            int? semillaIA = null,
            RewardSetup recompensaVictoria = null)
        {
            var run = RunManager.Instance;
            bool inRun = run != null && run.State != null;

            var preparation = new DuelPreparation(kind);
            if (inRun)
            {
                var boon = run.FindDuelBoon(encounterKey);
                if (boon != null) preparation.AddStartScore(boon.playerStartScore, boon.rivalStartScore);
                run.Items.BeginDuel(); // el acompañante recupera sus usos
                run.Items.Raise(RunEvent.DuelStarting(preparation, run.State.floorIndex));
            }

            var setup = new PartidaCartasSetup(mazoJugador, mazoRival, won =>
            {
                if (inRun && RunManager.Instance != null)
                {
                    try
                    {
                        RunManager.Instance.ClearDuelBoon(encounterKey);
                        RunManager.Instance.ReportDuel(kind, won);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e); // que un fallo de la run no deje el duelo sin cerrar
                    }
                }
                onFinished?.Invoke(won);
            }, personalidadRival, semillaIA)
            {
                PuntosInicialesJugador = preparation.PlayerStartScore,
                PuntosInicialesRival = preparation.RivalStartScore,
                // Copia: lo que se pinte durante el duelo no cambia el mazo de este.
                CartasPintadasJugador = inRun ? new System.Collections.Generic.List<Balatruc.Core.Cards.CardPaint>(run.State.cardPaints) : null,
                RecompensaVictoria = recompensaVictoria
            };

            if (preparation.PlayerStartScore > 0 || preparation.RivalStartScore > 0)
                Debug.Log($"[RunDuel] Duelo {kind} ({encounterKey}): empieza {preparation.PlayerStartScore}–{preparation.RivalStartScore}.");

            if (inRun && run.State.tutorial && kind == DuelKind.Normal)
                PartidaCartasLauncher.LaunchTutorial(setup.OnPartidaTerminada, setup.RecompensaVictoria);
            else
                PartidaCartasLauncher.Launch(setup);
        }

        /// <summary>Clave del duelo de un pasillo, para sus ventajas guardadas.</summary>
        public static string CorridorKey(CorridorNode corridor) => corridor != null ? $"corridor:{corridor.id}" : "";

        /// <summary>Clave del duelo de una sala (jefe o tutorial), para sus ventajas guardadas.</summary>
        public static string RoomKey(int roomId) => roomId >= 0 ? $"room:{roomId}" : "";
    }
}

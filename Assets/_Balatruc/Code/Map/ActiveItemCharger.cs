using System;
using Balatruc.Core.Map;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Recarga la barra del objeto activo (RunInventory), como en The Binding of Isaac:
    ///   · Al ganar un duelo (DuelEvents.Won): 1 parte contra un rival normal y 2 contra el guardián o el jefe.
    ///   · Los activos por tiempo, con el tiempo de exploración: solo cuando ExplorationHud dice que se está explorando
    ///     (sin pausa, diálogos, opciones ni duelo).
    /// Lo monta ExplorationHud.
    /// </summary>
    public sealed class ActiveItemCharger : MonoBehaviour
    {
        private Func<bool> isExploring;

        public void SetUp(Func<bool> exploring) => isExploring = exploring;

        private void OnEnable() => DuelEvents.Won += OnDuelWon;
        private void OnDisable() => DuelEvents.Won -= OnDuelWon;

        private void Update()
        {
            var run = RunManager.Instance;
            if (run == null || run.State == null || isExploring == null || !isExploring()) return;
            run.Items.Tick(Time.deltaTime);
        }

        private static void OnDuelWon(int roomId)
        {
            var run = RunManager.Instance;
            if (run == null || run.State == null) return;
            run.Items.AddVictoryCharge(IsGuardianOrBoss(run.State.currentFloor, roomId));
        }

        private static bool IsGuardianOrBoss(FloorMap floor, int roomId)
        {
            if (floor == null || floor.rooms == null || roomId < 0 || roomId >= floor.rooms.Count) return false;
            var room = floor.Get(roomId);
            // El duelo del guardián es el pasillo que entra en la salida, así que avisa con el id de la salida.
            return room != null && (room.guardian || room.type == RoomType.Exit || room.type == RoomType.Boss);
        }
    }
}

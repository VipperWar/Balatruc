using System;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Recarga por tiempo de la barra del objeto activo (RunInventory.Tick), como en The Binding of Isaac: solo cuando
    /// ExplorationHud dice que se está explorando (sin pausa, diálogos, opciones ni duelo).
    /// La carga por victorias la da RunManager.ReportDuel al cerrar cada duelo (RunDuel).
    /// Lo monta ExplorationHud.
    /// </summary>
    public sealed class ActiveItemCharger : MonoBehaviour
    {
        private Func<bool> isExploring;

        public void SetUp(Func<bool> exploring) => isExploring = exploring;

        private void Update()
        {
            var run = RunManager.Instance;
            if (run == null || run.State == null || isExploring == null || !isExploring()) return;
            run.Items.Tick(Time.deltaTime);
        }
    }
}

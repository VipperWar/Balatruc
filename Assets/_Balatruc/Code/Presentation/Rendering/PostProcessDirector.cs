using Balatruc.Map;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.Rendering;

namespace Balatruc.Presentation.Rendering
{
    /// <summary>Ambientación de una escena de mapa.</summary>
    public enum PostProcessSector { School, Dream }

    /// <summary>
    /// Reparte los pesos de los Volumes globales de la mazmorra: el del sector de la escena siempre y, encima, el de duelo
    /// mientras el jugador está en un pasillo con el rival pendiente. El perfil base no se toca: pesa siempre 1.
    /// Los efectos se ajustan en los perfiles PP_* de Settings/Rendering; aquí solo se mezclan.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(110)] // después de CorridorCamera
    public sealed class PostProcessDirector : MonoBehaviour
    {
        private const float SpaceFade = 0.36f, DuelFade = 0.32f, ReducedFade = 0.12f;

        // El primer fotograma tras una carga es muy largo: sin tope, el fundido saltaría.
        private const float MaxStep = 0.05f;

        [SerializeField] private PostProcessSector sector;
        [SerializeField] private CorridorCamera corridorCamera;
        [SerializeField] private Volume school;
        [SerializeField] private Volume dream;
        [SerializeField] private Volume duel;

        private Camera cam;
        private CorridorController lastCorridor;
        private float duration = DuelFade;

        private void Awake()
        {
            if (corridorCamera != null) cam = corridorCamera.GetComponent<Camera>();
            Fade(1f);
        }

        private void LateUpdate()
        {
            // Durante la partida la cámara de la mazmorra está apagada: el fundido espera y se ve al volver.
            if (cam == null || !cam.isActiveAndEnabled) return;

            var corridor = corridorCamera.Corridor;
            if (corridor != lastCorridor)
            {
                lastCorridor = corridor;
                duration = SpaceFade;
            }

            float seconds = GameplaySettings.ReduceMotion ? ReducedFade : duration;
            if (Fade(Mathf.Min(Time.unscaledDeltaTime, MaxStep) / seconds)) duration = DuelFade;
        }

        // Acerca los pesos a los que tocan ahora. True si ya han llegado.
        private bool Fade(float step)
        {
            bool duelAhead = corridorCamera != null && corridorCamera.IsActive && DuelEncounters.Current != null;
            return Fade(school, sector == PostProcessSector.School, step)
                 & Fade(dream, sector == PostProcessSector.Dream, step)
                 & Fade(duel, duelAhead, step);
        }

        private static bool Fade(Volume volume, bool on, float step)
        {
            if (volume == null) return true;
            float target = on ? 1f : 0f;
            if (volume.weight != target) volume.weight = Mathf.MoveTowards(volume.weight, target, step);
            return volume.weight == target;
        }
    }
}

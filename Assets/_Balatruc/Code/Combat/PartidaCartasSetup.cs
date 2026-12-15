using System;
using System.Collections.Generic;
using Balatruc.Core.AI;
using Balatruc.Rewards;
using CraftCards;
using UnityEngine;

namespace Balatruc.Combat
{
    /// <summary>
    /// Configuración serializable del mazo (cartas jugables y reyes) de un participante (Jugador o Rival)
    /// al lanzar una partida de Truc desde la mazmorra.
    /// Si <see cref="cartas"/> es nulo o está vacío, se utiliza automáticamente la baraja española (22 cartas).
    /// Si <see cref="reyes"/> es nulo o está vacío, se utilizan los reyes españoles por defecto.
    /// </summary>
    [Serializable]
    public class ParticipantDeckConfig
    {
        [Tooltip("Cartas jugables del participante. Si se deja vacío, se usa automáticamente la baraja española (22 cartas).")]
        public List<CardData> cartas = new List<CardData>();

        [Tooltip("Reyes del participante (hasta 2 reyes). Si se deja vacío, se usan los reyes españoles por defecto.")]
        public List<CardData> reyes = new List<CardData>();

        public bool TieneCartasPersonalizadas
        {
            get
            {
                if (cartas == null || cartas.Count == 0) return false;
                for (int i = 0; i < cartas.Count; i++)
                {
                    if (cartas[i] != null) return true;
                }
                return false;
            }
        }

        public bool TieneReyesPersonalizados
        {
            get
            {
                if (reyes == null || reyes.Count == 0) return false;
                for (int i = 0; i < reyes.Count; i++)
                {
                    if (reyes[i] != null) return true;
                }
                return false;
            }
        }

        public ParticipantDeckConfig() { }

        public ParticipantDeckConfig(IEnumerable<CardData> cartasJugables, IEnumerable<CardData> reyesActivos = null)
        {
            if (cartasJugables != null)
            {
                foreach (var c in cartasJugables)
                {
                    if (c != null) cartas.Add(c);
                }
            }

            if (reyesActivos != null)
            {
                foreach (var r in reyesActivos)
                {
                    if (r != null) reyes.Add(r);
                }
            }
        }
    }

    /// <summary>
    /// Parámetros de configuración para lanzar una partida en la escena <c>PartidaCartas</c>:
    /// incluye los mazos (y reyes) del usuario y del rival, los tantos con los que empieza cada uno y el callback con
    /// el resultado (Victoria o Derrota).
    /// </summary>
    public sealed class PartidaCartasSetup
    {
        /// <summary>Mazo y reyes del usuario (si es null o sus listas están vacías, usa la baraja española).</summary>
        public ParticipantDeckConfig MazoJugador { get; set; }

        /// <summary>Mazo y reyes del rival (si es null o sus listas están vacías, usa la baraja española).</summary>
        public ParticipantDeckConfig MazoRival { get; set; }

        /// <summary>
        /// Personalidad y dificultad fija de la IA para este combate.
        /// Si es null, <see cref="PartidaCartasManager"/> usa su dificultad por defecto.
        /// </summary>
        public NpcPersonality PersonalidadRival { get; set; }

        /// <summary>Semilla opcional para la IA de este combate (si es null se genera una por partida).</summary>
        public int? SemillaIA { get; set; }

        /// <summary>
        /// Callback invocado al regresar a la mazmorra tras acabar la partida.
        /// Recibe <c>true</c> en caso de Victoria del usuario y <c>false</c> en caso de Derrota.
        /// </summary>
        public Action<bool> OnPartidaTerminada { get; set; }

        /// <summary>
        /// Tantos con los que empieza el usuario (ventajas de objetos, ver RunDuel). Se quedan como mucho a uno de
        /// ganar, para que la partida se juegue.
        /// </summary>
        public int PuntosInicialesJugador { get; set; }

        /// <summary>Tantos con los que empieza el rival.</summary>
        public int PuntosInicialesRival { get; set; }

        /// <summary>
        /// Cartas del jugador pintadas con el Rotulador permanente (RunState.cardPaints): cuentan con otro palo para el
        /// envit. Vacío o null: ninguna.
        /// </summary>
        public IReadOnlyList<Balatruc.Core.Cards.CardPaint> CartasPintadasJugador { get; set; }

        /// <summary>
        /// Recompensa opcional de cartas aleatorias / sobres que se abrirá automáticamente al ganar esta partida,
        /// transicionando directamente de <c>PartidaCartas</c> a <c>Recompensa</c> y regresando al terminar a la
        /// escena desde la que empezó la partida sin mostrar un fotograma intermedio.
        /// </summary>
        public RewardSetup RecompensaVictoria { get; set; }

        public PartidaCartasSetup(
            ParticipantDeckConfig mazoJugador = null,
            ParticipantDeckConfig mazoRival = null,
            Action<bool> onPartidaTerminada = null,
            NpcPersonality personalidadRival = null,
            int? semillaIA = null)
        {
            MazoJugador = mazoJugador;
            MazoRival = mazoRival;
            OnPartidaTerminada = onPartidaTerminada;
            PersonalidadRival = personalidadRival;
            SemillaIA = semillaIA;
        }
    }
}

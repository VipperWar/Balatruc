using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Balatruc.Core.Truc;

namespace Balatruc.Presentation.Hud
{
    /// <summary>
    /// Gestiona los tres textos de aviso y anuncio de la escena de partida de cartas:
    /// 1. Banner de Turno (arriba en el centro, rectángulo morado): muestra un texto que desaparece
    ///    más rápido que los otros diciendo que es el turno del jugador para lanzar una carta.
    /// 2. Banner de Anuncio de Ganador (centro, rectángulo verde): anuncia quién ha ganado la baza,
    ///    la mano y la partida al final de cada elemento.
    /// 3. Banner de Puntuación Final de la Mano (debajo del centro, rectángulo amarillo): muestra la
    ///    puntuación final obtenida al terminar la mano.
    /// Todos los textos, fuentes, tamaños y colores son editables desde el Inspector.
    /// </summary>
    [ExecuteAlways]
    public sealed class TurnBannerView : MonoBehaviour
    {
        [Header("Referencias de Textos en Escena (Modificables en Inspector)")]
        [Tooltip("Texto superior (rectángulo morado) que avisa brevemente cuando es el turno del jugador.")]
        [SerializeField] private TextMeshProUGUI _textoTurnoJugador;

        [Tooltip("Texto central grande (rectángulo verde) que anuncia quién ganó la baza, la mano o la partida.")]
        [SerializeField] private TextMeshProUGUI _textoAnuncioGanador;

        [Tooltip("Texto central-inferior (rectángulo amarillo) que muestra la puntuación final de la mano.")]
        [SerializeField] private TextMeshProUGUI _textoPuntuacionFinalMano;

        [Header("Tipografía y Estilo Personalizables")]
        [Tooltip("Fuente opcional para aplicar a los anuncios. Si se deja vacía, se respeta la fuente de cada TextMeshProUGUI.")]
        [SerializeField] private TMP_FontAsset _fuentePersonalizada;

        [SerializeField] private float _tamanyoFuenteTurno = 30f;
        [SerializeField] private float _tamanyoFuenteGanador = 46f;
        [SerializeField] private float _tamanyoFuentePuntuacionMano = 34f;

        [SerializeField] private Color _colorTextoTurno = new Color(0.95f, 0.85f, 1f, 1f);
        [SerializeField] private Color _colorTextoGanadorJugador = new Color(0.45f, 0.95f, 0.55f, 1f);
        [SerializeField] private Color _colorTextoGanadorRival = new Color(1f, 0.45f, 0.42f, 1f);
        [SerializeField] private Color _colorTextoEmpate = new Color(0.98f, 0.88f, 0.45f, 1f);
        [SerializeField] private Color _colorTextoPuntuacionMano = new Color(1f, 0.88f, 0.25f, 1f);

        [Header("Plantillas de Texto Modificables")]
        [Tooltip("Texto que aparece cuando le toca al jugador lanzar una carta.")]
        [SerializeField] private string _mensajeTurnoJugador = "¡Tu turno! Lanza una carta";

        [Tooltip("Plantilla cuando el jugador gana una baza. {0} = número de baza.")]
        [SerializeField] private string _formatoGanadorBazaJugador = "¡Has ganado la Baza {0}!";

        [Tooltip("Plantilla cuando el rival gana una baza. {0} = número de baza.")]
        [SerializeField] private string _formatoGanadorBazaRival = "El Rival gana la Baza {0}";

        [Tooltip("Plantilla cuando una baza queda en parda. {0} = número de baza.")]
        [SerializeField] private string _formatoBazaParda = "¡Baza {0} en Parda!";

        [Tooltip("Texto cuando el jugador gana la mano.")]
        [SerializeField] private string _mensajeGanadorManoJugador = "¡Has ganado la Mano!";

        [Tooltip("Texto cuando el rival gana la mano.")]
        [SerializeField] private string _mensajeGanadorManoRival = "El Rival ha ganado la Mano";

        [Tooltip("Sufijo que se añade al anuncio de fin de mano cuando el jugador ganó el envit.")]
        [SerializeField] private string _sufijoEnvitGanadoJugador = " · Has ganado el Envit";

        [Tooltip("Sufijo que se añade al anuncio de fin de mano cuando el rival ganó el envit.")]
        [SerializeField] private string _sufijoEnvitGanadoRival = " · El Rival ha ganado el Envit";

        [Tooltip("Texto cuando el jugador gana la partida completa.")]
        [SerializeField] private string _mensajeGanadorPartidaJugador = "¡VICTORIA! Has ganado la Partida";

        [Tooltip("Texto cuando el rival gana la partida completa.")]
        [SerializeField] private string _mensajeGanadorPartidaRival = "DERROTA — El Rival gana la Partida";

        [Tooltip("Plantilla para la puntuación de la mano (rectángulo amarillo). {0} = puntos del jugador en esta mano, {1} = puntos del rival en esta mano.")]
        [SerializeField] private string _formatoPuntuacionFinalMano = "{0} - {1}";

        [Tooltip("Orden de dibujado (Canvas sortingOrder) para que los textos siempre se muestren por encima de todas las cartas.")]
        [SerializeField] private int _ordenDibujadoTexto = 500;

        [Header("Duraciones en Pantalla (Segundos)")]
        [Tooltip("Duración breve del aviso de turno del jugador (desaparece más rápido que los otros).")]
        [SerializeField] private float _duracionAvisoTurno = 1.15f;

        [Tooltip("Duración del anuncio de ganador de baza.")]
        [SerializeField] private float _duracionAnuncioBaza = 1.6f;

        [Tooltip("Duración del anuncio de ganador de mano y de la puntuación final de la mano.")]
        [SerializeField] private float _duracionAnuncioMano = 2.4f;

        [Tooltip("Duración del anuncio de ganador de partida (0 = permanece visible hasta reiniciar).")]
        [SerializeField] private float _duracionAnuncioPartida = 0f;

        private Coroutine _corutinaTurno;
        private Coroutine _corutinaGanador;
        private Coroutine _corutinaPuntuacionMano;

        public TextMeshProUGUI TextoTurnoJugador => _textoTurnoJugador;
        public TextMeshProUGUI TextoAnuncioGanador => _textoAnuncioGanador;
        public TextMeshProUGUI TextoPuntuacionFinalMano => _textoPuntuacionFinalMano;

        private void OnEnable()
        {
            AsegurarEstructuraVisual();
            if (Application.isPlaying)
            {
                OcultarTodosInmediato();
            }
        }

        [ContextMenu("Reconstruir Textos de Anuncios")]
        public void ReconstruirEstructuraVisual()
        {
            _textoTurnoJugador = null;
            _textoAnuncioGanador = null;
            _textoPuntuacionFinalMano = null;
            AsegurarEstructuraVisual();
        }

        public void AsegurarEstructuraVisual()
        {
            AsegurarCanvasSuperiorEnContenedor();

            if (string.IsNullOrEmpty(_formatoPuntuacionFinalMano) || _formatoPuntuacionFinalMano.Contains("pts") || _formatoPuntuacionFinalMano.Contains("{2}"))
            {
                _formatoPuntuacionFinalMano = "{0} - {1}";
            }

            // 1. Rectángulo morado (arriba centro): aviso rápido de turno del jugador
            _textoTurnoJugador = CrearORecuperarTexto(
                "Banner_TurnoJugador",
                _textoTurnoJugador,
                new Vector2(0f, 395f),
                new Vector2(620f, 70f),
                _tamanyoFuenteTurno,
                _colorTextoTurno);

            // 2. Rectángulo verde (centro): anuncio de quién ganó la baza, la mano o la partida
            _textoAnuncioGanador = CrearORecuperarTexto(
                "Banner_AnuncioGanador",
                _textoAnuncioGanador,
                new Vector2(60f, 120f),
                new Vector2(1050f, 150f),
                _tamanyoFuenteGanador,
                _colorTextoGanadorJugador);

            // 3. Rectángulo amarillo (debajo del centro, encima de la mano): puntuación final de la mano ("0 - 0")
            _textoPuntuacionFinalMano = CrearORecuperarTexto(
                "Banner_PuntuacionFinalMano",
                _textoPuntuacionFinalMano,
                new Vector2(0f, -65f),
                new Vector2(560f, 95f),
                _tamanyoFuentePuntuacionMano,
                _colorTextoPuntuacionMano);
        }

        private void AsegurarCanvasSuperiorEnContenedor()
        {
            transform.SetAsLastSibling();

            if (!gameObject.TryGetComponent<Canvas>(out var overlayCanvas))
            {
                overlayCanvas = gameObject.AddComponent<Canvas>();
            }
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = _ordenDibujadoTexto;

            // Eliminar GraphicRaycaster si existiera para que los textos nunca bloqueen el ratón o las cartas
            if (gameObject.TryGetComponent<GraphicRaycaster>(out var raycaster))
            {
                raycaster.enabled = false;
            }
        }

        private TextMeshProUGUI CrearORecuperarTexto(
            string nombreObjeto,
            TextMeshProUGUI referenciaActual,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            float fontSize,
            Color colorPorDefecto)
        {
            if (referenciaActual == null)
            {
                Transform child = transform.Find(nombreObjeto);
                if (child != null)
                {
                    referenciaActual = child.GetComponentInChildren<TextMeshProUGUI>(true);
                }
            }

            if (referenciaActual == null)
            {
                GameObject contenedor = new GameObject(
                    nombreObjeto,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(CanvasGroup));
                contenedor.transform.SetParent(transform, false);

                RectTransform rt = contenedor.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = sizeDelta;
                rt.localScale = Vector3.one;

                GameObject txtObj = new GameObject(
                    "Texto",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(TextMeshProUGUI),
                    typeof(Outline));
                txtObj.transform.SetParent(contenedor.transform, false);

                RectTransform txtRt = txtObj.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = Vector2.zero;
                txtRt.offsetMax = Vector2.zero;
                txtRt.localScale = Vector3.one;

                Outline outline = txtObj.GetComponent<Outline>();
                outline.effectColor = new Color(0.01f, 0.04f, 0.07f, 0.95f);
                outline.effectDistance = new Vector2(2f, -2f);

                referenciaActual = txtObj.GetComponent<TextMeshProUGUI>();
                referenciaActual.fontSize = fontSize;
                referenciaActual.fontStyle = FontStyles.Bold;
                referenciaActual.color = colorPorDefecto;
                referenciaActual.alignment = TextAlignmentOptions.Center;
                referenciaActual.raycastTarget = false;
                referenciaActual.text = string.Empty;
            }

            if (_fuentePersonalizada != null && referenciaActual != null)
            {
                referenciaActual.font = _fuentePersonalizada;
            }

            // Asegurar que no bloquee el arrastre de cartas hacia Centro_ZonaJuego
            if (referenciaActual != null)
            {
                referenciaActual.raycastTarget = false;
                CanvasGroup cg = ObtenerOCrearCanvasGroup(referenciaActual);
                if (cg != null)
                {
                    cg.blocksRaycasts = false;
                    cg.interactable = false;
                }
            }

            return referenciaActual;
        }

        public void OcultarTodosInmediato()
        {
            if (_corutinaTurno != null) { StopCoroutine(_corutinaTurno); _corutinaTurno = null; }
            if (_corutinaGanador != null) { StopCoroutine(_corutinaGanador); _corutinaGanador = null; }
            if (_corutinaPuntuacionMano != null) { StopCoroutine(_corutinaPuntuacionMano); _corutinaPuntuacionMano = null; }

            EstablecerTextoYVisibilidad(_textoTurnoJugador, string.Empty, false);
            EstablecerTextoYVisibilidad(_textoAnuncioGanador, string.Empty, false);
            EstablecerTextoYVisibilidad(_textoPuntuacionFinalMano, string.Empty, false);
        }

        public void OcultarPuntuacionMano()
        {
            if (_corutinaPuntuacionMano != null)
            {
                StopCoroutine(_corutinaPuntuacionMano);
                _corutinaPuntuacionMano = null;
            }
            EstablecerTextoYVisibilidad(_textoPuntuacionFinalMano, string.Empty, false);
        }

        /// <summary>
        /// Muestra en el rectángulo morado superior el aviso de que es el turno del jugador para lanzar una carta.
        /// Desaparece más rápido que el resto de anuncios (<see cref="_duracionAvisoTurno"/>).
        /// </summary>
        public void MostrarAvisoTurnoJugador(string textoPersonalizado = null)
        {
            AsegurarEstructuraVisual();
            if (_textoTurnoJugador == null) return;

            string mensaje = !string.IsNullOrEmpty(textoPersonalizado) ? textoPersonalizado : _mensajeTurnoJugador;
            _textoTurnoJugador.color = _colorTextoTurno;

            if (_corutinaTurno != null)
                StopCoroutine(_corutinaTurno);

            if (Application.isPlaying && isActiveAndEnabled)
            {
                _corutinaTurno = StartCoroutine(MostrarTemporalmenteCoroutine(_textoTurnoJugador, mensaje, _duracionAvisoTurno));
            }
            else
            {
                EstablecerTextoYVisibilidad(_textoTurnoJugador, mensaje, true);
            }
        }

        /// <summary>
        /// Oculta inmediatamente el aviso de turno del jugador (por ejemplo, en cuanto lanza una carta).
        /// </summary>
        public void OcultarAvisoTurnoJugador()
        {
            if (_corutinaTurno != null)
            {
                StopCoroutine(_corutinaTurno);
                _corutinaTurno = null;
            }
            EstablecerTextoYVisibilidad(_textoTurnoJugador, string.Empty, false);
        }

        /// <summary>
        /// Anuncia en el rectángulo verde quién ha ganado la baza actual (o si ha sido parda).
        /// </summary>
        public void AnunciarResultadoBaza(TrucResult resultado, int numeroBaza1Based)
        {
            AsegurarEstructuraVisual();
            if (_textoAnuncioGanador == null) return;

            string mensaje;
            Color color;

            if (resultado.IsTie)
            {
                mensaje = string.Format(_formatoBazaParda, numeroBaza1Based);
                color = _colorTextoEmpate;
            }
            else if (resultado.Winner == ScoreBoard.Player)
            {
                mensaje = string.Format(_formatoGanadorBazaJugador, numeroBaza1Based);
                color = _colorTextoGanadorJugador;
            }
            else
            {
                mensaje = string.Format(_formatoGanadorBazaRival, numeroBaza1Based);
                color = _colorTextoGanadorRival;
            }

            MostrarAnuncioGanador(mensaje, color, _duracionAnuncioBaza);
        }

        /// <summary>
        /// Anuncia en el rectángulo verde quién ha ganado la mano (y quién ha ganado el envit si este se ha jugado)
        /// y muestra en el rectángulo amarillo la puntuación final de esta mano en formato "0 - 0".
        /// </summary>
        public void AnunciarFinDeMano(
            int ganadorMano,
            int puntosJugadorMano,
            int puntosRivalMano,
            bool envitJugado = false,
            int ganadorEnvit = -1)
        {
            AsegurarEstructuraVisual();

            string msgGanador = (ganadorMano == ScoreBoard.Player)
                ? _mensajeGanadorManoJugador
                : _mensajeGanadorManoRival;

            if (envitJugado && (ganadorEnvit == ScoreBoard.Player || ganadorEnvit == ScoreBoard.Opponent))
            {
                string sufijoEnvit = (ganadorEnvit == ScoreBoard.Player)
                    ? (!string.IsNullOrEmpty(_sufijoEnvitGanadoJugador) ? _sufijoEnvitGanadoJugador : " · Has ganado el Envit")
                    : (!string.IsNullOrEmpty(_sufijoEnvitGanadoRival) ? _sufijoEnvitGanadoRival : " · El Rival ha ganado el Envit");

                msgGanador += sufijoEnvit;
            }

            Color colorGanador = (ganadorMano == ScoreBoard.Player)
                ? _colorTextoGanadorJugador
                : _colorTextoGanadorRival;

            MostrarAnuncioGanador(msgGanador, colorGanador, _duracionAnuncioMano);
            MostrarPuntuacionFinalMano(puntosJugadorMano, puntosRivalMano, _duracionAnuncioMano);
        }

        /// <summary>
        /// Anuncia en el rectángulo verde quién ha ganado la partida completa al llegar a 15 garbanzos
        /// (incluyendo quién ganó el envit si se jugó en la última mano),
        /// y muestra en el rectángulo amarillo la puntuación final de esa mano en formato "0 - 0".
        /// </summary>
        public void AnunciarFinDePartida(
            int ganadorPartida,
            int puntosJugadorMano,
            int puntosRivalMano,
            bool envitJugado = false,
            int ganadorEnvit = -1)
        {
            AsegurarEstructuraVisual();

            string msgPartida = (ganadorPartida == ScoreBoard.Player)
                ? _mensajeGanadorPartidaJugador
                : _mensajeGanadorPartidaRival;

            if (envitJugado && (ganadorEnvit == ScoreBoard.Player || ganadorEnvit == ScoreBoard.Opponent))
            {
                string sufijoEnvit = (ganadorEnvit == ScoreBoard.Player)
                    ? (!string.IsNullOrEmpty(_sufijoEnvitGanadoJugador) ? _sufijoEnvitGanadoJugador : " · Has ganado el Envit")
                    : (!string.IsNullOrEmpty(_sufijoEnvitGanadoRival) ? _sufijoEnvitGanadoRival : " · El Rival ha ganado el Envit");

                msgPartida += sufijoEnvit;
            }

            Color colorPartida = (ganadorPartida == ScoreBoard.Player)
                ? _colorTextoGanadorJugador
                : _colorTextoGanadorRival;

            MostrarAnuncioGanador(msgPartida, colorPartida, _duracionAnuncioPartida);
            MostrarPuntuacionFinalMano(puntosJugadorMano, puntosRivalMano, _duracionAnuncioPartida);
        }

        /// <summary>
        /// Muestra brevemente en el banner central una apuesta o respuesta del rival
        /// (por ejemplo, cuando canta Envit, Torne, Truc o Retruc) para que el jugador lo vea al instante.
        /// </summary>
        public void AnunciarApuestaRival(
            PlayerAction accion,
            bool eraRespuestaEnvit,
            EnvitLevel envitPendienteAntes,
            TrucLevel trucPendienteAntes)
        {
            if (accion == null || accion.Side != ScoreBoard.Opponent || accion.Type == PlayerActionType.PlayCard)
                return;

            string mensaje;
            Color color;

            switch (accion.Type)
            {
                case PlayerActionType.CallEnvit:
                    EnvitLevel nivelEnvit = (EnvitLevel)accion.Value;
                    mensaje = nivelEnvit == EnvitLevel.Torne
                        ? "¡El Rival sube a TORNE!"
                        : "¡El Rival canta ENVIT!";
                    color = _colorTextoEmpate;
                    break;

                case PlayerActionType.CallTruc:
                    mensaje = "¡El Rival canta TRUC!";
                    color = _colorTextoGanadorRival;
                    break;

                case PlayerActionType.Raise:
                    TrucLevel nivelSubido = (TrucLevel)accion.Value;
                    mensaje = nivelSubido switch
                    {
                        TrucLevel.Retruc => "¡El Rival sube a RETRUC!",
                        TrucLevel.QuatreVal => "¡El Rival sube a QUATRE VAL!",
                        TrucLevel.JocFora => "¡El Rival canta JOC FORA!",
                        _ => "¡El Rival canta TRUC!"
                    };
                    color = _colorTextoGanadorRival;
                    break;

                case PlayerActionType.Accept:
                    if (eraRespuestaEnvit)
                    {
                        mensaje = envitPendienteAntes == EnvitLevel.Torne
                            ? "El Rival acepta el Torne (Vull)"
                            : "El Rival acepta el Envit (Vull)";
                        color = _colorTextoEmpate;
                    }
                    else
                    {
                        mensaje = "El Rival acepta (Vull)";
                        color = _colorTextoEmpate;
                    }
                    break;

                case PlayerActionType.Reject:
                    mensaje = eraRespuestaEnvit
                        ? "El Rival rechaza el Envit (No vull)"
                        : "El Rival rechaza (No vull)";
                    color = _colorTextoGanadorJugador;
                    break;

                default:
                    return;
            }

            MostrarAnuncioGanador(mensaje, color, _duracionAnuncioBaza);
        }

        /// <summary>
        /// Muestra un mensaje personalizado en el banner central (rectángulo verde).
        /// </summary>
        public void MostrarAnuncioGanador(string mensaje, Color color, float duracionSegundos)
        {
            AsegurarCanvasSuperiorEnContenedor();
            if (_textoAnuncioGanador == null) return;
            _textoAnuncioGanador.color = color;

            if (_corutinaGanador != null)
                StopCoroutine(_corutinaGanador);

            if (Application.isPlaying && isActiveAndEnabled && duracionSegundos > 0f)
            {
                _corutinaGanador = StartCoroutine(MostrarTemporalmenteCoroutine(_textoAnuncioGanador, mensaje, duracionSegundos));
            }
            else
            {
                EstablecerTextoYVisibilidad(_textoAnuncioGanador, mensaje, true);
            }
        }

        /// <summary>
        /// Muestra al final de la mano en el rectángulo amarillo la puntuación de esta mano como "0 - 0"
        /// (primer número = puntos del usuario en esta mano, segundo número = puntos del rival en esta mano).
        /// </summary>
        public void MostrarPuntuacionFinalMano(int puntosJugadorMano, int puntosRivalMano, float duracionSegundos)
        {
            AsegurarCanvasSuperiorEnContenedor();
            if (_textoPuntuacionFinalMano == null) return;

            if (_corutinaPuntuacionMano != null)
            {
                StopCoroutine(_corutinaPuntuacionMano);
                _corutinaPuntuacionMano = null;
            }

            string plantilla = string.IsNullOrEmpty(_formatoPuntuacionFinalMano) ||
                               _formatoPuntuacionFinalMano.Contains("pts") ||
                               !_formatoPuntuacionFinalMano.Contains("{1}")
                ? "{0} - {1}"
                : _formatoPuntuacionFinalMano;

            string mensaje = string.Format(plantilla, puntosJugadorMano, puntosRivalMano);
            _textoPuntuacionFinalMano.color = _colorTextoPuntuacionMano;

            if (Application.isPlaying && isActiveAndEnabled && duracionSegundos > 0f)
            {
                _corutinaPuntuacionMano = StartCoroutine(
                    MostrarTemporalmenteCoroutine(_textoPuntuacionFinalMano, mensaje, duracionSegundos));
            }
            else
            {
                EstablecerTextoYVisibilidad(_textoPuntuacionFinalMano, mensaje, true);
            }
        }

        private IEnumerator MostrarTemporalmenteCoroutine(TextMeshProUGUI tmp, string mensaje, float duracion)
        {
            if (tmp == null) yield break;

            EstablecerTextoYVisibilidad(tmp, mensaje, true);
            CanvasGroup cg = ObtenerOCrearCanvasGroup(tmp);
            if (cg != null) cg.alpha = 1f;

            float tiempoVisible = Mathf.Max(0.2f, duracion - 0.25f);
            yield return new WaitForSeconds(tiempoVisible);

            float fadeDuration = 0.25f;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                if (cg != null)
                    cg.alpha = Mathf.Clamp01(1f - (elapsed / fadeDuration));
                yield return null;
            }

            EstablecerTextoYVisibilidad(tmp, string.Empty, false);
        }

        private static void EstablecerTextoYVisibilidad(TextMeshProUGUI tmp, string texto, bool visible)
        {
            if (tmp == null) return;
            tmp.text = texto;
            CanvasGroup cg = ObtenerOCrearCanvasGroup(tmp);
            if (cg != null)
            {
                cg.alpha = visible ? 1f : 0f;
                cg.blocksRaycasts = false;
                cg.interactable = false;
            }
        }

        private static CanvasGroup ObtenerOCrearCanvasGroup(TextMeshProUGUI tmp)
        {
            if (tmp == null) return null;
            GameObject targetObj = tmp.transform.parent != null && tmp.transform.parent.name.StartsWith("Banner_")
                ? tmp.transform.parent.gameObject
                : tmp.gameObject;

            if (!targetObj.TryGetComponent<CanvasGroup>(out var cg))
            {
                cg = targetObj.AddComponent<CanvasGroup>();
            }
            return cg;
        }
    }
}

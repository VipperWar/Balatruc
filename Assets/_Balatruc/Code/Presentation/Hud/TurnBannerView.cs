using System.Collections;
using System.Text;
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

        [Tooltip("Línea adicional que se añade en su propia línea al anuncio de fin de mano/partida cuando el jugador ganó el envit.")]
        [SerializeField] private string _sufijoEnvitGanadoJugador = "Has ganado el Envit";

        [Tooltip("Línea adicional que se añade en su propia línea al anuncio de fin de mano/partida cuando el rival ganó el envit.")]
        [SerializeField] private string _sufijoEnvitGanadoRival = "El Rival ha ganado el Envit";

        [Tooltip("Texto cuando el jugador gana la partida completa.")]
        [SerializeField] private string _mensajeGanadorPartidaJugador = "¡VICTORIA! Has ganado la Partida";

        [Tooltip("Texto cuando el rival gana la partida completa.")]
        [SerializeField] private string _mensajeGanadorPartidaRival = "DERROTA — El Rival gana la Partida";

        [Tooltip("Plantilla para la puntuación de la mano (rectángulo amarillo). {0} = puntos del jugador en esta mano, {1} = puntos del rival en esta mano.")]
        [SerializeField] private string _formatoPuntuacionFinalMano = "{0} - {1}";

        [Tooltip("Orden de dibujado (Canvas sortingOrder) para que los textos siempre se muestren por encima de todas las cartas.")]
        [SerializeField] private int _ordenDibujadoTexto = 500;

        [Header("Fondo Semitransparente y Diseño")]
        [Tooltip("Color del fondo semitransparente detrás de los mensajes para mejorar su legibilidad.")]
        [SerializeField] private Color _colorFondoAnuncio = new Color(0.03f, 0.06f, 0.12f, 0.92f);

        [Tooltip("Color del borde sutil del fondo semitransparente.")]
        [SerializeField] private Color _colorBordeAnuncio = new Color(0.45f, 0.58f, 0.78f, 0.45f);

        [Tooltip("Radio de las esquinas redondeadas del fondo semitransparente (en píxeles a 1080p).")]
        [SerializeField] private int _radioEsquinasFondo = 16;

        [Tooltip("Espaciado vertical extra entre líneas cuando un anuncio contiene varios mensajes.")]
        [SerializeField] private float _espaciadoEntreLineas = 10f;

        [SerializeField] private Vector2 _paddingFondoTurno = new Vector2(36f, 14f);
        [SerializeField] private Vector2 _paddingFondoGanador = new Vector2(46f, 22f);
        [SerializeField] private Vector2 _paddingFondoPuntuacion = new Vector2(36f, 14f);
        [SerializeField] private float _anchoMaximoAnuncio = 1180f;
        [SerializeField] private float _anchoMinimoTurno = 260f;
        [SerializeField] private float _anchoMinimoGanador = 340f;
        [SerializeField] private float _anchoMinimoPuntuacion = 170f;
        [SerializeField] private float _posicionYAnuncioGanador = 120f;
        [SerializeField] private float _posicionYPuntuacionMano = -65f;
        [SerializeField] private float _separacionMinimaGanadorPuntuacion = 20f;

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

        private void Start()
        {
            AsegurarAnclajePantallaCompleta();
            AsegurarEstructuraVisual();
        }

        [ContextMenu("Reconstruir Textos de Anuncios")]
        public void ReconstruirEstructuraVisual()
        {
            AsegurarAnclajePantallaCompleta();
            _textoTurnoJugador = null;
            _textoAnuncioGanador = null;
            _textoPuntuacionFinalMano = null;
            AsegurarEstructuraVisual();
        }

        /// <summary>
        /// Garantiza que el contenedor de anuncios cuelgue del Canvas raíz y ocupe toda la pantalla
        /// (no solo <c>Zona_Juego</c>), para que todos los mensajes queden centrados respecto a la pantalla completa.
        /// </summary>
        public void AsegurarAnclajePantallaCompleta()
        {
            Canvas ownOrParentCanvas = GetComponentInParent<Canvas>();
            Canvas rootCanvas = ownOrParentCanvas != null ? ownOrParentCanvas.rootCanvas : null;
            if (rootCanvas != null && rootCanvas.transform != transform && transform.parent != rootCanvas.transform)
            {
                transform.SetParent(rootCanvas.transform, false);
            }

            if (transform is RectTransform rtContenedor)
            {
                rtContenedor.anchorMin = Vector2.zero;
                rtContenedor.anchorMax = Vector2.one;
                rtContenedor.pivot = new Vector2(0.5f, 0.5f);
                rtContenedor.anchoredPosition = Vector2.zero;
                rtContenedor.offsetMin = Vector2.zero;
                rtContenedor.offsetMax = Vector2.zero;
                rtContenedor.localScale = Vector3.one;
            }
        }

        public void AsegurarEstructuraVisual()
        {
            AsegurarCanvasSuperiorEnContenedor();

            if (string.IsNullOrEmpty(_formatoPuntuacionFinalMano) || _formatoPuntuacionFinalMano.Contains("pts") || _formatoPuntuacionFinalMano.Contains("{2}"))
            {
                _formatoPuntuacionFinalMano = "{0} - {1}";
            }

            if (!string.IsNullOrEmpty(_sufijoEnvitGanadoJugador))
            {
                _sufijoEnvitGanadoJugador = LimpiarSeparadorDeMensaje(_sufijoEnvitGanadoJugador);
            }

            if (!string.IsNullOrEmpty(_sufijoEnvitGanadoRival))
            {
                _sufijoEnvitGanadoRival = LimpiarSeparadorDeMensaje(_sufijoEnvitGanadoRival);
            }

            // 1. Rectángulo morado (arriba centro): aviso rápido de turno del jugador
            _textoTurnoJugador = CrearORecuperarTexto(
                "Banner_TurnoJugador",
                _textoTurnoJugador,
                new Vector2(0f, 395f),
                new Vector2(620f, 70f),
                _tamanyoFuenteTurno,
                _colorTextoTurno,
                _paddingFondoTurno);

            // 2. Rectángulo verde (centro): anuncio de quién ganó la baza, la mano o la partida
            _textoAnuncioGanador = CrearORecuperarTexto(
                "Banner_AnuncioGanador",
                _textoAnuncioGanador,
                new Vector2(0f, _posicionYAnuncioGanador),
                new Vector2(1050f, 150f),
                _tamanyoFuenteGanador,
                _colorTextoGanadorJugador,
                _paddingFondoGanador);

            // 3. Rectángulo amarillo (debajo del centro, encima de la mano): puntuación final de la mano ("0 - 0")
            _textoPuntuacionFinalMano = CrearORecuperarTexto(
                "Banner_PuntuacionFinalMano",
                _textoPuntuacionFinalMano,
                new Vector2(0f, _posicionYPuntuacionMano),
                new Vector2(560f, 95f),
                _tamanyoFuentePuntuacionMano,
                _colorTextoPuntuacionMano,
                _paddingFondoPuntuacion);
        }

        private void AsegurarCanvasSuperiorEnContenedor()
        {
            transform.SetAsLastSibling();

            if (transform is RectTransform rtContenedor)
            {
                rtContenedor.anchorMin = Vector2.zero;
                rtContenedor.anchorMax = Vector2.one;
                rtContenedor.pivot = new Vector2(0.5f, 0.5f);
                rtContenedor.offsetMin = Vector2.zero;
                rtContenedor.offsetMax = Vector2.zero;
                rtContenedor.localScale = Vector3.one;
            }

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
            Color colorPorDefecto,
            Vector2 padding)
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
                    typeof(CanvasGroup),
                    typeof(Image));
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

            // Asegurar estilo, fondo semitransparente, centrado en pantalla completa y que no bloquee raycasts
            if (referenciaActual != null)
            {
                referenciaActual.alignment = TextAlignmentOptions.Center;
                referenciaActual.textWrappingMode = TextWrappingModes.Normal;
                referenciaActual.overflowMode = TextOverflowModes.Overflow;
                referenciaActual.lineSpacing = _espaciadoEntreLineas;
                referenciaActual.raycastTarget = false;

                RectTransform txtRt = referenciaActual.rectTransform;
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.pivot = new Vector2(0.5f, 0.5f);
                txtRt.offsetMin = padding;
                txtRt.offsetMax = -padding;
                txtRt.localScale = Vector3.one;

                GameObject contenedor = ObtenerContenedorBanner(referenciaActual);
                if (contenedor != null)
                {
                    if (contenedor.transform is RectTransform bannerRt)
                    {
                        bannerRt.anchorMin = new Vector2(0.5f, 0.5f);
                        bannerRt.anchorMax = new Vector2(0.5f, 0.5f);
                        bannerRt.pivot = new Vector2(0.5f, 0.5f);
                        bannerRt.anchoredPosition = new Vector2(0f, anchoredPos.y);
                        bannerRt.localScale = Vector3.one;
                    }

                    AsegurarFondoSemitransparente(contenedor);
                    referenciaActual.transform.SetAsLastSibling();
                }

                CanvasGroup cg = ObtenerOCrearCanvasGroup(referenciaActual);
                if (cg != null)
                {
                    cg.blocksRaycasts = false;
                    cg.interactable = false;
                }

                bool tieneTexto = !string.IsNullOrWhiteSpace(referenciaActual.text);
                ActualizarTamanyoYFondoBanner(referenciaActual, tieneTexto);
            }

            return referenciaActual;
        }

        private void AsegurarFondoSemitransparente(GameObject contenedor)
        {
            if (contenedor == null) return;

            if (!contenedor.TryGetComponent<Image>(out var fondo))
            {
                fondo = contenedor.AddComponent<Image>();
            }
            fondo.sprite = RoundedSprite.Fill(Mathf.Max(1, _radioEsquinasFondo));
            fondo.type = Image.Type.Sliced;
            fondo.color = _colorFondoAnuncio;
            fondo.raycastTarget = false;

            Transform bordeTrans = contenedor.transform.Find("Borde");
            Image borde;
            if (bordeTrans == null)
            {
                GameObject bordeObj = new GameObject("Borde", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                bordeObj.transform.SetParent(contenedor.transform, false);
                bordeObj.transform.SetAsFirstSibling();
                borde = bordeObj.GetComponent<Image>();
            }
            else
            {
                bordeTrans.SetAsFirstSibling();
                if (!bordeTrans.TryGetComponent(out borde))
                {
                    borde = bordeTrans.gameObject.AddComponent<Image>();
                }
            }

            RectTransform bordeRt = borde.rectTransform;
            bordeRt.anchorMin = Vector2.zero;
            bordeRt.anchorMax = Vector2.one;
            bordeRt.pivot = new Vector2(0.5f, 0.5f);
            bordeRt.offsetMin = Vector2.zero;
            bordeRt.offsetMax = Vector2.zero;
            bordeRt.localScale = Vector3.one;

            borde.sprite = RoundedSprite.Frame(Mathf.Max(1, _radioEsquinasFondo), 2);
            borde.type = Image.Type.Sliced;
            borde.color = _colorBordeAnuncio;
            borde.raycastTarget = false;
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
            AsegurarAnclajePantallaCompleta();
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
        /// Oculta inmediatamente el anuncio central de ganador (p. ej., al abrir un diálogo modal de elección).
        /// </summary>
        public void OcultarAnuncioGanador()
        {
            if (_corutinaGanador != null)
            {
                StopCoroutine(_corutinaGanador);
                _corutinaGanador = null;
            }
            EstablecerTextoYVisibilidad(_textoAnuncioGanador, string.Empty, false);
        }

        /// <summary>
        /// Anuncia en el rectángulo verde quién ha ganado la baza actual (o si ha sido parda).
        /// </summary>
        public void AnunciarResultadoBaza(TrucResult resultado, int numeroBaza1Based)
        {
            AsegurarAnclajePantallaCompleta();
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

            if (!string.IsNullOrWhiteSpace(resultado.SpecialMessage))
            {
                mensaje = CombinarLineasMensaje(mensaje, $"<size=62%>{resultado.SpecialMessage.Trim()}</size>");
            }

            MostrarAnuncioGanador(mensaje, color, _duracionAnuncioBaza);
        }

        /// <summary>
        /// Anuncia en el rectángulo verde quién ha ganado la mano (y quién ha ganado el envit si este se ha jugado,
        /// siempre en su propia línea) y muestra en el rectángulo amarillo la puntuación final de esta mano en formato "0 - 0".
        /// </summary>
        public void AnunciarFinDeMano(
            int ganadorMano,
            int puntosJugadorMano,
            int puntosRivalMano,
            bool envitJugado = false,
            int ganadorEnvit = -1,
            string mensajeEspecial = null)
        {
            AsegurarAnclajePantallaCompleta();
            AsegurarEstructuraVisual();

            string msgGanador = (ganadorMano == ScoreBoard.Player)
                ? _mensajeGanadorManoJugador
                : _mensajeGanadorManoRival;

            if (envitJugado && (ganadorEnvit == ScoreBoard.Player || ganadorEnvit == ScoreBoard.Opponent))
            {
                msgGanador = CombinarLineasMensaje(msgGanador, ObtenerLineaEnvit(ganadorEnvit));
            }

            if (!string.IsNullOrWhiteSpace(mensajeEspecial))
            {
                msgGanador = CombinarLineasMensaje(msgGanador, $"<size=62%>{mensajeEspecial.Trim()}</size>");
            }

            Color colorGanador = (ganadorMano == ScoreBoard.Player)
                ? _colorTextoGanadorJugador
                : _colorTextoGanadorRival;

            MostrarAnuncioGanador(msgGanador, colorGanador, _duracionAnuncioMano);
            MostrarPuntuacionFinalMano(puntosJugadorMano, puntosRivalMano, _duracionAnuncioMano);
        }

        /// <summary>
        /// Anuncia en el rectángulo verde quién ha ganado la partida completa al llegar a 15 garbanzos
        /// (incluyendo quién ganó el envit en su propia línea si se jugó en la última mano),
        /// y muestra en el rectángulo amarillo la puntuación final de esa mano en formato "0 - 0".
        /// </summary>
        public void AnunciarFinDePartida(
            int ganadorPartida,
            int puntosJugadorMano,
            int puntosRivalMano,
            bool envitJugado = false,
            int ganadorEnvit = -1,
            string mensajeEspecial = null)
        {
            AsegurarAnclajePantallaCompleta();
            AsegurarEstructuraVisual();

            string msgPartida = (ganadorPartida == ScoreBoard.Player)
                ? _mensajeGanadorPartidaJugador
                : _mensajeGanadorPartidaRival;

            if (envitJugado && (ganadorEnvit == ScoreBoard.Player || ganadorEnvit == ScoreBoard.Opponent))
            {
                msgPartida = CombinarLineasMensaje(msgPartida, ObtenerLineaEnvit(ganadorEnvit));
            }

            if (!string.IsNullOrWhiteSpace(mensajeEspecial))
            {
                msgPartida = CombinarLineasMensaje(msgPartida, $"<size=62%>{mensajeEspecial.Trim()}</size>");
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
        /// Si contiene varios mensajes seguidos separados por delimitadores en línea, cada uno se muestra en su propia línea.
        /// </summary>
        public void MostrarAnuncioGanador(string mensaje, Color color, float duracionSegundos)
        {
            AsegurarAnclajePantallaCompleta();
            AsegurarCanvasSuperiorEnContenedor();
            if (_textoAnuncioGanador == null) return;

            string mensajeFormateado = NormalizarMensajesEnLineas(mensaje);
            _textoAnuncioGanador.color = color;

            if (_corutinaGanador != null)
                StopCoroutine(_corutinaGanador);

            if (Application.isPlaying && isActiveAndEnabled && duracionSegundos > 0f)
            {
                _corutinaGanador = StartCoroutine(MostrarTemporalmenteCoroutine(_textoAnuncioGanador, mensajeFormateado, duracionSegundos));
            }
            else
            {
                EstablecerTextoYVisibilidad(_textoAnuncioGanador, mensajeFormateado, true);
            }
        }

        /// <summary>
        /// Muestra al final de la mano en el rectángulo amarillo la puntuación de esta mano como "0 - 0"
        /// (primer número = puntos del usuario en esta mano, segundo número = puntos del rival en esta mano).
        /// </summary>
        public void MostrarPuntuacionFinalMano(int puntosJugadorMano, int puntosRivalMano, float duracionSegundos)
        {
            AsegurarAnclajePantallaCompleta();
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

        private string ObtenerLineaEnvit(int ganadorEnvit)
        {
            string raw = (ganadorEnvit == ScoreBoard.Player)
                ? (!string.IsNullOrWhiteSpace(_sufijoEnvitGanadoJugador) ? _sufijoEnvitGanadoJugador : "Has ganado el Envit")
                : (!string.IsNullOrWhiteSpace(_sufijoEnvitGanadoRival) ? _sufijoEnvitGanadoRival : "El Rival ha ganado el Envit");

            return LimpiarSeparadorDeMensaje(raw);
        }

        private static string LimpiarSeparadorDeMensaje(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
            return texto.Trim().TrimStart('·', '•', '*', '—', '–', '-', '|').Trim();
        }

        private static string CombinarLineasMensaje(params string[] mensajes)
        {
            if (mensajes == null || mensajes.Length == 0) return string.Empty;

            var sb = new StringBuilder();
            for (int i = 0; i < mensajes.Length; i++)
            {
                string linea = mensajes[i];
                if (string.IsNullOrWhiteSpace(linea)) continue;

                string trimmed = linea.Trim();
                if (!trimmed.StartsWith("<size="))
                {
                    trimmed = LimpiarSeparadorDeMensaje(trimmed);
                }

                if (string.IsNullOrEmpty(trimmed)) continue;

                if (sb.Length > 0)
                    sb.Append('\n');
                sb.Append(trimmed);
            }

            return sb.ToString();
        }

        private static string NormalizarMensajesEnLineas(string mensaje)
        {
            if (string.IsNullOrWhiteSpace(mensaje)) return string.Empty;

            string[] lineasOriginales = mensaje.Replace("\r\n", "\n").Split('\n');
            var sb = new StringBuilder(mensaje.Length + 8);

            for (int i = 0; i < lineasOriginales.Length; i++)
            {
                string linea = lineasOriginales[i].Trim();
                if (string.IsNullOrEmpty(linea)) continue;

                // Preservar subtítulos formateados de cartas especiales (ej. "<size=62%>7 Wonders · Época I...</size>")
                if (linea.StartsWith("<size="))
                {
                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append(linea);
                    continue;
                }

                string[] partes = linea.Split(new[] { " · ", " • ", " * " }, System.StringSplitOptions.RemoveEmptyEntries);
                for (int p = 0; p < partes.Length; p++)
                {
                    string parte = LimpiarSeparadorDeMensaje(partes[p]);
                    if (string.IsNullOrEmpty(parte)) continue;

                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append(parte);
                }
            }

            return sb.ToString();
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

        private void EstablecerTextoYVisibilidad(TextMeshProUGUI tmp, string texto, bool visible)
        {
            if (tmp == null) return;
            tmp.text = texto;
            bool mostrar = visible && !string.IsNullOrWhiteSpace(texto);
            ActualizarTamanyoYFondoBanner(tmp, mostrar);

            CanvasGroup cg = ObtenerOCrearCanvasGroup(tmp);
            if (cg != null)
            {
                cg.alpha = mostrar ? 1f : 0f;
                cg.blocksRaycasts = false;
                cg.interactable = false;
            }
        }

        private void ActualizarTamanyoYFondoBanner(TextMeshProUGUI tmp, bool visible)
        {
            if (tmp == null) return;

            GameObject contenedor = ObtenerContenedorBanner(tmp);
            if (contenedor == null) return;

            if (!contenedor.TryGetComponent<Image>(out var fondo))
            {
                AsegurarFondoSemitransparente(contenedor);
                contenedor.TryGetComponent(out fondo);
            }

            Transform bordeTrans = contenedor.transform.Find("Borde");
            Image borde = bordeTrans != null ? bordeTrans.GetComponent<Image>() : null;

            if (!visible || string.IsNullOrWhiteSpace(tmp.text))
            {
                if (fondo != null) fondo.enabled = false;
                if (borde != null) borde.enabled = false;
                return;
            }

            if (fondo != null)
            {
                if (fondo.sprite == null)
                    fondo.sprite = RoundedSprite.Fill(Mathf.Max(1, _radioEsquinasFondo));
                fondo.type = Image.Type.Sliced;
                fondo.color = _colorFondoAnuncio;
                fondo.raycastTarget = false;
                fondo.enabled = true;
            }

            if (borde != null)
            {
                if (borde.sprite == null)
                    borde.sprite = RoundedSprite.Frame(Mathf.Max(1, _radioEsquinasFondo), 2);
                borde.type = Image.Type.Sliced;
                borde.color = _colorBordeAnuncio;
                borde.raycastTarget = false;
                borde.enabled = _colorBordeAnuncio.a > 0.001f;
            }

            ObtenerMetricasBanner(tmp, out Vector2 padding, out float minWidth, out float maxWidth);
            tmp.rectTransform.offsetMin = padding;
            tmp.rectTransform.offsetMax = -padding;

            float maxInnerWidth = Mathf.Max(120f, maxWidth - (padding.x * 2f));
            Vector2 preferred = tmp.GetPreferredValues(tmp.text, maxInnerWidth, 0f);
            float innerWidth = Mathf.Min(Mathf.Ceil(preferred.x) + 12f, maxInnerWidth);
            float totalWidth = Mathf.Clamp(innerWidth + (padding.x * 2f), minWidth, maxWidth);
            float totalHeight = Mathf.Max(tmp.fontSize + (padding.y * 2f), Mathf.Ceil(preferred.y) + (padding.y * 2f));

            if (contenedor.transform is RectTransform bannerRt)
            {
                bannerRt.sizeDelta = new Vector2(totalWidth, totalHeight);
                bannerRt.anchoredPosition = new Vector2(0f, bannerRt.anchoredPosition.y);
            }

            if (tmp == _textoAnuncioGanador || tmp == _textoPuntuacionFinalMano)
            {
                AjustarSeparacionGanadorYPuntuacion();
            }
        }

        private void ObtenerMetricasBanner(TextMeshProUGUI tmp, out Vector2 padding, out float minWidth, out float maxWidth)
        {
            maxWidth = Mathf.Max(360f, _anchoMaximoAnuncio);
            if (tmp == _textoTurnoJugador)
            {
                padding = _paddingFondoTurno;
                minWidth = _anchoMinimoTurno;
                return;
            }

            if (tmp == _textoPuntuacionFinalMano)
            {
                padding = _paddingFondoPuntuacion;
                minWidth = _anchoMinimoPuntuacion;
                return;
            }

            padding = _paddingFondoGanador;
            minWidth = _anchoMinimoGanador;
        }

        private void AjustarSeparacionGanadorYPuntuacion()
        {
            if (_textoPuntuacionFinalMano == null) return;
            GameObject scoreCont = ObtenerContenedorBanner(_textoPuntuacionFinalMano);
            if (scoreCont == null || !(scoreCont.transform is RectTransform scoreRt)) return;

            float desiredY = _posicionYPuntuacionMano;

            if (_textoAnuncioGanador != null && !string.IsNullOrWhiteSpace(_textoAnuncioGanador.text))
            {
                GameObject winCont = ObtenerContenedorBanner(_textoAnuncioGanador);
                if (winCont != null && winCont.transform is RectTransform winRt)
                {
                    float bottomGanador = winRt.anchoredPosition.y - (winRt.sizeDelta.y * 0.5f);
                    float maxScoreCenterY = bottomGanador - _separacionMinimaGanadorPuntuacion - (scoreRt.sizeDelta.y * 0.5f);
                    desiredY = Mathf.Min(desiredY, maxScoreCenterY);
                }
            }

            scoreRt.anchoredPosition = new Vector2(0f, desiredY);
        }

        private static GameObject ObtenerContenedorBanner(TextMeshProUGUI tmp)
        {
            if (tmp == null) return null;
            return tmp.transform.parent != null && tmp.transform.parent.name.StartsWith("Banner_")
                ? tmp.transform.parent.gameObject
                : tmp.gameObject;
        }

        private static CanvasGroup ObtenerOCrearCanvasGroup(TextMeshProUGUI tmp)
        {
            if (tmp == null) return null;
            GameObject targetObj = ObtenerContenedorBanner(tmp);

            if (!targetObj.TryGetComponent<CanvasGroup>(out var cg))
            {
                cg = targetObj.AddComponent<CanvasGroup>();
            }
            return cg;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Balatruc.Core.Truc;
using Balatruc.Run;
using Balatruc.Presentation.Audio;

namespace Balatruc.Presentation.Hud
{
    /// <summary>
    /// Identifica cada botón de apuestas gestionado por <see cref="BetButtonsView"/>.
    /// </summary>
    public enum BetButtonKind
    {
        Trucar,
        Envit,
        MenVaig,
        Aceptar,
        Rechazar
    }

    /// <summary>
    /// Botones de acciones de la partida de Truc en la esquina inferior derecha:
    /// - Botón de Trucar (cambia a Retruc, Quatre val, Joc fora según nivel).
    /// - Botón de Envit con un rectángulo debajo de su mismo color y relleno transparente
    ///   mostrando el envit actual del jugador.
    /// - Botón de Me'n vaig.
    /// - Botones contextuales Vull / No vull cuando el rival propone una apuesta.
    /// Si un botón no se puede pulsar (ej. ya pasó la ventana de envit o el jugador decidió no seguir),
    /// adquiere un tinte gris y se desactiva su interacción.
    /// Siguen la escala de la interfaz (Opciones > Accesibilidad): crecen desde su esquina hasta donde caben sin tapar el
    /// panel de bazas ni la mano.
    /// </summary>
    [ExecuteAlways]
    public sealed class BetButtonsView : MonoBehaviour
    {
        [Header("Colores Propios de Cada Botón")]
        [Tooltip("Color propio del botón Trucar.")]
        [SerializeField] private Color _colorBotonTrucar = new Color(0.92f, 0.50f, 0.12f, 1f);

        [Tooltip("Color propio del botón Envit y del borde/tinte de su rectángulo inferior.")]
        [SerializeField] private Color _colorBotonEnvit = new Color(0.10f, 0.56f, 0.84f, 1f);

        [Tooltip("Color del relleno transparente del rectángulo inferior que muestra el envit actual del jugador.")]
        [SerializeField] private Color _colorRellenoInfoEnvit = new Color(0.10f, 0.56f, 0.84f, 0.24f);

        [Tooltip("Color propio del botón Me'n vaig.")]
        [SerializeField] private Color _colorBotonMenVaig = new Color(0.82f, 0.24f, 0.20f, 1f);

        [Tooltip("Color del botón Vull (Aceptar apuesta).")]
        [SerializeField] private Color _colorBotonAceptar = new Color(0.24f, 0.62f, 0.28f, 1f);

        [Tooltip("Color del botón No vull (Rechazar apuesta).")]
        [SerializeField] private Color _colorBotonRechazar = new Color(0.75f, 0.22f, 0.20f, 1f);

        [Tooltip("Tinte gris cuando un botón no se puede usar.")]
        [SerializeField] private Color _colorBotonGrisDeshabilitado = new Color(0.42f, 0.44f, 0.46f, 0.85f);

        [Tooltip("Tinte gris transparente para el rectángulo de envit cuando el envit ya no está disponible.")]
        [SerializeField] private Color _colorRellenoEnvitDeshabilitado = new Color(0.42f, 0.44f, 0.46f, 0.22f);

        [Header("Referencias UI (Auto-generadas si faltan)")]
        [SerializeField] private Button _botonTrucar;
        [SerializeField] private Image _imagenBotonTrucar;
        [SerializeField] private TextMeshProUGUI _textoBotonTrucar;

        [SerializeField] private Button _botonEnvit;
        [SerializeField] private Image _imagenBotonEnvit;
        [SerializeField] private TextMeshProUGUI _textoBotonEnvit;

        [SerializeField] private Image _fondoRectanguloValorEnvit;
        [SerializeField] private Outline _bordeRectanguloValorEnvit;
        [SerializeField] private TextMeshProUGUI _textoValorEnvitJugador;

        [SerializeField] private Button _botonMenVaig;
        [SerializeField] private Image _imagenBotonMenVaig;
        [SerializeField] private TextMeshProUGUI _textoBotonMenVaig;

        [SerializeField] private GameObject _contenedorRespuestaApuesta;
        [SerializeField] private Button _botonAceptar;
        [SerializeField] private Image _imagenBotonAceptar;
        [SerializeField] private TextMeshProUGUI _textoBotonAceptar;
        [SerializeField] private Button _botonRechazar;
        [SerializeField] private Image _imagenBotonRechazar;
        [SerializeField] private TextMeshProUGUI _textoBotonRechazar;

        public event Action OnTrucarClicked;
        public event Action OnEnvitClicked;
        public event Action OnMenVaigClicked;
        public event Action OnAceptarClicked;
        public event Action OnRechazarClicked;

        public Button BotonTrucar => _botonTrucar;
        public Button BotonEnvit => _botonEnvit;
        public Button BotonMenVaig => _botonMenVaig;
        public Button BotonAceptar => _botonAceptar;
        public Button BotonRechazar => _botonRechazar;
        public RectTransform RectanguloInfoEnvit => _fondoRectanguloValorEnvit != null ? _fondoRectanguloValorEnvit.rectTransform : null;
        public GameObject ContenedorRespuestaApuesta => _contenedorRespuestaApuesta;
        public TextMeshProUGUI TextoValorEnvitJugador => _textoValorEnvitJugador;

        /// <summary>
        /// Filtro opcional (usado por el tutorial guionizado) para restringir qué botones están habilitados.
        /// Cuando es null, se aplica el comportamiento estándar.
        /// </summary>
        public Func<BetButtonKind, bool> ButtonInteractableFilter { get; set; }

        // Caja de los botones respecto al centro del panel, a tamaño de diseño (incluye Vull / No vull, que sale debajo).
        private const float MitadAncho = 110f, Arriba = 182f, Abajo = 175f;
        // Distancia de esa caja a la esquina inferior derecha de Zona_Juego.
        private const float MargenEsquina = 45f;
        // Media anchura de la mano de tres cartas, y separación mínima con ella y con el panel de bazas.
        private const float MitadMano = 345f, Separacion = 12f;

        private float _escalaPedida, _escalaAplicada, _bajoPanelAplicado;
        private Vector2 _zonaAplicada;
        private MatchInfoPanelView _panelInfo;

        // En Update y no solo al cambiar la opción: el hueco disponible depende también de la forma de la ventana.
        private void Update()
        {
            if (Application.isPlaying) AplicarEscalaInterfaz();
        }

        private void AplicarEscalaInterfaz()
        {
            if (!(transform.parent is RectTransform zona)) return;
            var rt = (RectTransform)transform;
            float deseada = GameplaySettings.HudSize;
            if (_panelInfo == null) _panelInfo = zona.GetComponentInChildren<MatchInfoPanelView>(true);
            var info = _panelInfo != null ? (RectTransform)_panelInfo.transform : null;
            float bajoPanel = info != null ? info.rect.height - info.anchoredPosition.y : 0f; // minimizado, deja más sitio
            // La escala del objeto también se mira: PartidaCartasManager la devuelve a 1 al recolocar el HUD.
            if (deseada == _escalaPedida && zona.rect.size == _zonaAplicada && bajoPanel == _bajoPanelAplicado &&
                rt.localScale.x == _escalaAplicada) return;
            _escalaPedida = deseada;
            _zonaAplicada = zona.rect.size;
            _bajoPanelAplicado = bajoPanel;

            float escala = _escalaAplicada = EscalaQueCabe(deseada, zona.rect.size, bajoPanel);

            rt.localScale = new Vector3(escala, escala, 1f);
            rt.anchoredPosition = new Vector2(-MargenEsquina - MitadAncho * escala, MargenEsquina + Abajo * escala);
        }

        /// <summary>
        /// La escala pedida o, si no cabe, la mayor con la que los botones no tapan la mano ni el panel de bazas.
        /// </summary>
        /// <param name="zona">Tamaño de Zona_Juego.</param>
        /// <param name="bajoPanel">Distancia del borde de arriba de Zona_Juego al borde de abajo del panel de bazas.</param>
        public static float EscalaQueCabe(float deseada, Vector2 zona, float bajoPanel)
        {
            float alto = (zona.y - bajoPanel - Separacion - MargenEsquina) / (Arriba + Abajo);
            float ancho = (zona.x * 0.5f - MitadMano - Separacion - MargenEsquina) / (MitadAncho * 2f);
            return Mathf.Max(0.5f, Mathf.Min(deseada, alto, ancho));
        }

        private void OnEnable()
        {
            AsegurarEstructuraVisual();
            VincularEventosBotones();
        }

        [ContextMenu("Reconstruir Botones de Apuesta")]
        public void ReconstruirEstructuraVisual()
        {
            _botonTrucar = null;
            _botonEnvit = null;
            _botonMenVaig = null;
            _fondoRectanguloValorEnvit = null;
            _textoValorEnvitJugador = null;
            _contenedorRespuestaApuesta = null;

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }

            AsegurarEstructuraVisual();
            VincularEventosBotones();
        }

        public void AsegurarEstructuraVisual()
        {
            // 1. Botón Trucar
            CrearORecuperarBoton(
                "Boton_Trucar",
                "Trucar",
                new Vector2(0f, 150f),
                new Vector2(220f, 64f),
                _colorBotonTrucar,
                ref _botonTrucar,
                ref _imagenBotonTrucar,
                ref _textoBotonTrucar);

            // 2. Botón Envit
            CrearORecuperarBoton(
                "Boton_Envit",
                "Envit",
                new Vector2(0f, 68f),
                new Vector2(220f, 64f),
                _colorBotonEnvit,
                ref _botonEnvit,
                ref _imagenBotonEnvit,
                ref _textoBotonEnvit);

            // 3. Rectángulo debajo del botón Envit con relleno transparente y el mismo color de Envit
            Transform rectEnvitTrans = transform.Find("Rectangulo_Info_Envit");
            GameObject rectEnvitObj;
            if (rectEnvitTrans == null)
            {
                rectEnvitObj = new GameObject(
                    "Rectangulo_Info_Envit",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Outline));
                rectEnvitObj.transform.SetParent(transform, false);
            }
            else
            {
                rectEnvitObj = rectEnvitTrans.gameObject;
            }

            RectTransform rtInfoEnvit = rectEnvitObj.GetComponent<RectTransform>();
            rtInfoEnvit.anchorMin = new Vector2(0.5f, 0.5f);
            rtInfoEnvit.anchorMax = new Vector2(0.5f, 0.5f);
            rtInfoEnvit.pivot = new Vector2(0.5f, 0.5f);
            rtInfoEnvit.anchoredPosition = new Vector2(0f, 4f);
            rtInfoEnvit.sizeDelta = new Vector2(220f, 46f);
            rtInfoEnvit.localScale = Vector3.one;

            _fondoRectanguloValorEnvit = rectEnvitObj.GetComponent<Image>();
            _fondoRectanguloValorEnvit.color = _colorRellenoInfoEnvit;
            _fondoRectanguloValorEnvit.raycastTarget = false;

            _bordeRectanguloValorEnvit = rectEnvitObj.GetComponent<Outline>();
            if (_bordeRectanguloValorEnvit == null)
                _bordeRectanguloValorEnvit = rectEnvitObj.AddComponent<Outline>();
            _bordeRectanguloValorEnvit.effectColor = _colorBotonEnvit;
            _bordeRectanguloValorEnvit.effectDistance = new Vector2(2f, -2f);

            Transform txtEnvitValTrans = rectEnvitObj.transform.Find("Texto_Envit_Actual");
            GameObject txtEnvitValObj;
            if (txtEnvitValTrans == null)
            {
                txtEnvitValObj = new GameObject(
                    "Texto_Envit_Actual",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(TextMeshProUGUI));
                txtEnvitValObj.transform.SetParent(rectEnvitObj.transform, false);
            }
            else
            {
                txtEnvitValObj = txtEnvitValTrans.gameObject;
            }

            RectTransform rtTxtEnvit = txtEnvitValObj.GetComponent<RectTransform>();
            rtTxtEnvit.anchorMin = Vector2.zero;
            rtTxtEnvit.anchorMax = Vector2.one;
            rtTxtEnvit.offsetMin = Vector2.zero;
            rtTxtEnvit.offsetMax = Vector2.zero;
            rtTxtEnvit.localScale = Vector3.one;

            _textoValorEnvitJugador = txtEnvitValObj.GetComponent<TextMeshProUGUI>();
            if (string.IsNullOrEmpty(_textoValorEnvitJugador.text))
                _textoValorEnvitJugador.text = "Envit: --";
            _textoValorEnvitJugador.fontSize = 22f;
            _textoValorEnvitJugador.fontStyle = FontStyles.Bold;
            _textoValorEnvitJugador.color = Color.white;
            _textoValorEnvitJugador.alignment = TextAlignmentOptions.Center;
            _textoValorEnvitJugador.raycastTarget = false;

            // 4. Botón Me'n vaig
            CrearORecuperarBoton(
                "Boton_MenVaig",
                "M'en vaig",
                new Vector2(0f, -68f),
                new Vector2(220f, 64f),
                _colorBotonMenVaig,
                ref _botonMenVaig,
                ref _imagenBotonMenVaig,
                ref _textoBotonMenVaig);

            // 5. Contenedor opcional de respuesta cuando el rival propone apuesta (Vull / No vull)
            Transform respTrans = transform.Find("Contenedor_Respuesta_Apuesta");
            if (respTrans == null)
            {
                GameObject respObj = new GameObject("Contenedor_Respuesta_Apuesta", typeof(RectTransform));
                respObj.transform.SetParent(transform, false);
                respTrans = respObj.transform;
            }

            _contenedorRespuestaApuesta = respTrans.gameObject;
            RectTransform rtResp = _contenedorRespuestaApuesta.GetComponent<RectTransform>();
            rtResp.anchorMin = new Vector2(0.5f, 0.5f);
            rtResp.anchorMax = new Vector2(0.5f, 0.5f);
            rtResp.pivot = new Vector2(0.5f, 0.5f);
            rtResp.anchoredPosition = new Vector2(0f, -148f);
            rtResp.sizeDelta = new Vector2(220f, 54f);
            rtResp.localScale = Vector3.one;

            CrearORecuperarSubBoton(
                respTrans,
                "Boton_Vull",
                "Vull",
                new Vector2(-57f, 0f),
                new Vector2(106f, 50f),
                _colorBotonAceptar,
                ref _botonAceptar,
                ref _imagenBotonAceptar,
                ref _textoBotonAceptar);

            CrearORecuperarSubBoton(
                respTrans,
                "Boton_NoVull",
                "No vull",
                new Vector2(57f, 0f),
                new Vector2(106f, 50f),
                _colorBotonRechazar,
                ref _botonRechazar,
                ref _imagenBotonRechazar,
                ref _textoBotonRechazar);

            _contenedorRespuestaApuesta.SetActive(false);
        }

        private void CrearORecuperarBoton(
            string nombre,
            string textoPorDefecto,
            Vector2 anchoredPos,
            Vector2 size,
            Color colorBase,
            ref Button boton,
            ref Image imagen,
            ref TextMeshProUGUI texto)
        {
            CrearORecuperarSubBoton(transform, nombre, textoPorDefecto, anchoredPos, size, colorBase, ref boton, ref imagen, ref texto);
        }

        private static void CrearORecuperarSubBoton(
            Transform parent,
            string nombre,
            string textoPorDefecto,
            Vector2 anchoredPos,
            Vector2 size,
            Color colorBase,
            ref Button boton,
            ref Image imagen,
            ref TextMeshProUGUI texto)
        {
            Transform child = parent.Find(nombre);
            GameObject btnObj;
            if (child == null)
            {
                btnObj = new GameObject(
                    nombre,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Button),
                    typeof(Outline));
                btnObj.transform.SetParent(parent, false);
            }
            else
            {
                btnObj = child.gameObject;
            }

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one;

            imagen = btnObj.GetComponent<Image>();
            imagen.color = colorBase;
            imagen.raycastTarget = true;

            Outline outline = btnObj.GetComponent<Outline>();
            if (outline == null) outline = btnObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.08f, 0.12f, 0.95f);
            outline.effectDistance = new Vector2(2f, -3f);

            boton = btnObj.GetComponent<Button>();
            boton.targetGraphic = imagen;
            ColorBlock cb = boton.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = Color.white;
            boton.colors = cb;

            Transform txtTrans = btnObj.transform.Find("Texto");
            GameObject txtObj;
            if (txtTrans == null)
            {
                txtObj = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                txtObj.transform.SetParent(btnObj.transform, false);
            }
            else
            {
                txtObj = txtTrans.gameObject;
            }

            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;
            txtRt.localScale = Vector3.one;

            texto = txtObj.GetComponent<TextMeshProUGUI>();
            if (string.IsNullOrEmpty(texto.text))
                texto.text = textoPorDefecto;
            texto.fontSize = 25f;
            texto.fontStyle = FontStyles.Bold;
            texto.color = Color.white;
            texto.alignment = TextAlignmentOptions.Center;
            texto.raycastTarget = false;
        }

        private void VincularEventosBotones()
        {
            if (_botonTrucar != null)
            {
                _botonTrucar.onClick.RemoveAllListeners();
                _botonTrucar.onClick.AddListener(() => { SfxPlayer.PlayButtonClick(); OnTrucarClicked?.Invoke(); });
            }

            if (_botonEnvit != null)
            {
                _botonEnvit.onClick.RemoveAllListeners();
                _botonEnvit.onClick.AddListener(() => { SfxPlayer.PlayButtonClick(); OnEnvitClicked?.Invoke(); });
            }

            if (_botonMenVaig != null)
            {
                _botonMenVaig.onClick.RemoveAllListeners();
                _botonMenVaig.onClick.AddListener(() => { SfxPlayer.PlayButtonClick(); OnMenVaigClicked?.Invoke(); });
            }

            if (_botonAceptar != null)
            {
                _botonAceptar.onClick.RemoveAllListeners();
                _botonAceptar.onClick.AddListener(() => { SfxPlayer.PlayButtonClick(); OnAceptarClicked?.Invoke(); });
            }

            if (_botonRechazar != null)
            {
                _botonRechazar.onClick.RemoveAllListeners();
                _botonRechazar.onClick.AddListener(() => { SfxPlayer.PlayButtonClick(); OnRechazarClicked?.Invoke(); });
            }
        }

        /// <summary>
        /// Actualiza el estado visual, etiquetas, colores/tinte gris y el valor de envit actual del jugador
        /// a partir de la mano activa (<see cref="TrucHand"/>).
        /// </summary>
        public void ActualizarEstado(TrucHand hand, bool partidaTerminada, bool envitDescartadoPorJugador, bool bloquearInteraccion = false)
        {
            AsegurarEstructuraVisual();

            if (hand == null)
            {
                if (_textoValorEnvitJugador != null)
                    _textoValorEnvitJugador.text = "Envit: --";
                AplicarEstadoBoton(_botonTrucar, _imagenBotonTrucar, _textoBotonTrucar, "Trucar", _colorBotonTrucar, false);
                AplicarEstadoBoton(_botonEnvit, _imagenBotonEnvit, _textoBotonEnvit, "Envit", _colorBotonEnvit, false);
                AplicarEstadoRectanguloEnvit(false);
                AplicarEstadoBoton(_botonMenVaig, _imagenBotonMenVaig, _textoBotonMenVaig, "M'en vaig", _colorBotonMenVaig, false);
                if (_contenedorRespuestaApuesta != null) _contenedorRespuestaApuesta.SetActive(false);
                return;
            }

            // Actualizar siempre el texto del envit actual del jugador en su rectángulo inferior
            if (_textoValorEnvitJugador != null)
            {
                _textoValorEnvitJugador.text = $"Envit: {hand.PlayerEnvit}";
            }

            bool manoActiva = !partidaTerminada && !bloquearInteraccion && hand.Phase != HandPhase.Finished;
            bool turnoAccionJugador = manoActiva &&
                                      hand.Phase == HandPhase.AwaitingAction &&
                                      hand.Turn == ScoreBoard.Player;

            // Determinar si el botón de Trucar se puede pulsar y qué etiqueta muestra
            bool esperandoRespuestaTrucJugador = manoActiva &&
                                                 hand.Phase == HandPhase.AwaitingBetResponse &&
                                                 !hand.WaitingForEnvitResponse &&
                                                 hand.Bets.Responder == ScoreBoard.Player;

            TrucLevel nivelBaseParaSubir = esperandoRespuestaTrucJugador
                ? hand.Bets.PendingLevel
                : hand.Bets.Level;

            TrucLevel siguienteTruc = ObtenerSiguienteNivelTruc(nivelBaseParaSubir);
            string etiquetaTruc = ObtenerEtiquetaNivelTruc(siguienteTruc);

            bool puedeSubirDuranteRespuesta = esperandoRespuestaTrucJugador &&
                                              siguienteTruc != TrucLevel.None;

            bool puedeTrucarEnTurno = turnoAccionJugador &&
                                      hand.Bets.CanSideRaise(ScoreBoard.Player) &&
                                      siguienteTruc != TrucLevel.None;

            bool puedeTrucar = (puedeTrucarEnTurno || puedeSubirDuranteRespuesta) &&
                               (ButtonInteractableFilter == null || ButtonInteractableFilter(BetButtonKind.Trucar));

            AplicarEstadoBoton(_botonTrucar, _imagenBotonTrucar, _textoBotonTrucar, etiquetaTruc, _colorBotonTrucar, puedeTrucar);

            // Determinar si el botón de Envit se puede pulsar
            bool esperandoRespuestaEnvitJugador = manoActiva &&
                                                  hand.Phase == HandPhase.AwaitingBetResponse &&
                                                  hand.WaitingForEnvitResponse &&
                                                  hand.EnvitResponder == ScoreBoard.Player;

            bool puedeSubirTorne = esperandoRespuestaEnvitJugador && hand.PendingEnvitLevel == EnvitLevel.Envit;
            bool envitBaseDisponible = (turnoAccionJugador && hand.CanCallEnvit && !envitDescartadoPorJugador) || puedeSubirTorne;
            bool puedeCantarEnvit = envitBaseDisponible &&
                                    (ButtonInteractableFilter == null || ButtonInteractableFilter(BetButtonKind.Envit));
            string etiquetaEnvit = puedeSubirTorne ? "Torne" : "Envit";

            AplicarEstadoBoton(_botonEnvit, _imagenBotonEnvit, _textoBotonEnvit, etiquetaEnvit, _colorBotonEnvit, puedeCantarEnvit);
            AplicarEstadoRectanguloEnvit(envitBaseDisponible);

            // Determinar si el botón M'en vaig se puede pulsar
            bool puedeMenVaig = turnoAccionJugador && !hand.Bets.WaitingForResponse &&
                                (ButtonInteractableFilter == null || ButtonInteractableFilter(BetButtonKind.MenVaig));
            AplicarEstadoBoton(_botonMenVaig, _imagenBotonMenVaig, _textoBotonMenVaig, "M'en vaig", _colorBotonMenVaig, puedeMenVaig);

            // Mostrar botones Vull / No vull si el rival ha propuesto una apuesta y toca responder al jugador
            bool jugadorDebeResponderApuesta = manoActiva &&
                                               hand.Phase == HandPhase.AwaitingBetResponse &&
                                               (hand.WaitingForEnvitResponse
                                                   ? hand.EnvitResponder == ScoreBoard.Player
                                                   : hand.Bets.Responder == ScoreBoard.Player);

            if (_contenedorRespuestaApuesta != null)
            {
                _contenedorRespuestaApuesta.SetActive(jugadorDebeResponderApuesta);
            }

            if (jugadorDebeResponderApuesta)
            {
                bool puedeAceptar = ButtonInteractableFilter == null || ButtonInteractableFilter(BetButtonKind.Aceptar);
                bool puedeRechazar = ButtonInteractableFilter == null || ButtonInteractableFilter(BetButtonKind.Rechazar);
                AplicarEstadoBoton(_botonAceptar, _imagenBotonAceptar, _textoBotonAceptar, "Vull", _colorBotonAceptar, puedeAceptar);
                AplicarEstadoBoton(_botonRechazar, _imagenBotonRechazar, _textoBotonRechazar, "No vull", _colorBotonRechazar, puedeRechazar);
            }
        }

        private void AplicarEstadoBoton(
            Button boton,
            Image imagen,
            TextMeshProUGUI texto,
            string etiqueta,
            Color colorActivo,
            bool habilitado)
        {
            if (texto != null)
            {
                texto.text = etiqueta;
                texto.color = habilitado ? Color.white : new Color(0.78f, 0.78f, 0.78f, 0.9f);
            }

            if (imagen != null)
            {
                imagen.color = habilitado ? colorActivo : _colorBotonGrisDeshabilitado;
            }

            if (boton != null)
            {
                boton.interactable = habilitado;
            }
        }

        private void AplicarEstadoRectanguloEnvit(bool envitDisponible)
        {
            if (_fondoRectanguloValorEnvit != null)
            {
                _fondoRectanguloValorEnvit.color = envitDisponible
                    ? _colorRellenoInfoEnvit
                    : _colorRellenoEnvitDeshabilitado;
            }

            if (_bordeRectanguloValorEnvit != null)
            {
                _bordeRectanguloValorEnvit.effectColor = envitDisponible
                    ? _colorBotonEnvit
                    : _colorBotonGrisDeshabilitado;
            }

            if (_textoValorEnvitJugador != null)
            {
                _textoValorEnvitJugador.color = envitDisponible
                    ? Color.white
                    : new Color(0.78f, 0.78f, 0.78f, 0.9f);
            }
        }

        private static TrucLevel ObtenerSiguienteNivelTruc(TrucLevel actual) => actual switch
        {
            TrucLevel.None => TrucLevel.Truc,
            TrucLevel.Truc => TrucLevel.Retruc,
            TrucLevel.Retruc => TrucLevel.QuatreVal,
            TrucLevel.QuatreVal => TrucLevel.JocFora,
            _ => TrucLevel.None
        };

        private static string ObtenerEtiquetaNivelTruc(TrucLevel nivel) => nivel switch
        {
            TrucLevel.Truc => "Trucar",
            TrucLevel.Retruc => "Retruc",
            TrucLevel.QuatreVal => "Quatre val",
            TrucLevel.JocFora => "Joc fora",
            _ => "Trucar"
        };
    }
}

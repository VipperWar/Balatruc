using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Balatruc.Core.Truc;
using Balatruc.Presentation.Audio;
using Balatruc.Run;

namespace Balatruc.Presentation.Hud
{
    /// <summary>
    /// Categoría de una acción del rival en el historial de apuestas (para su color de acento).
    /// </summary>
    public enum RivalActionCategory
    {
        Truc,
        Envit,
        Retirada
    }

    /// <summary>
    /// Panel informativo de la partida en la esquina superior derecha de <c>Zona_Juego</c>,
    /// justo encima de los botones de apuesta. Muestra tres bloques bien diferenciados:
    /// 1. Ganador de las 3 bazas de la mano actual (3 círculos con estado y leyenda).
    /// 2. Puntos en juego en este momento para Truc y Envit.
    /// 3. Últimas acciones del rival respecto a Truc y Envit en la mano actual.
    /// Se minimiza con el botón de su esquina: queda una barra con los círculos de las bazas.
    /// Todos los colores, textos y referencias son personalizables desde el Inspector.
    /// </summary>
    [ExecuteAlways]
    public sealed class MatchInfoPanelView : MonoBehaviour
    {
        private const int TotalBazas = 3;
        private const int MaxSlotsAcciones = 4;

        private readonly struct RivalActionEntry
        {
            public readonly string Texto;
            public readonly RivalActionCategory Categoria;

            public RivalActionEntry(string texto, RivalActionCategory categoria)
            {
                Texto = texto;
                Categoria = categoria;
            }
        }

        [Header("Recursos Visuales")]
        [Tooltip("Sprite circular opcional para los indicadores de baza. Si se deja vacío, se genera un círculo nítido por código.")]
        [SerializeField] private Sprite _spriteCirculoBaza;

        [Tooltip("Fuente opcional para los textos del panel. Si se deja vacía, se usa la fuente por defecto de TMP.")]
        [SerializeField] private TMP_FontAsset _fuentePersonalizada;

        [Header("Paleta del Panel (Armonizada con la Mesa)")]
        [SerializeField] private Color _colorFondoPanel = new Color(0.08f, 0.12f, 0.21f, 0.92f);
        [SerializeField] private Color _colorBordePanel = new Color(0.28f, 0.40f, 0.58f, 0.78f);
        [SerializeField] private Color _colorSeparador = new Color(0.32f, 0.44f, 0.62f, 0.42f);
        [SerializeField] private Color _colorTituloSeccion = new Color(0.76f, 0.84f, 0.94f, 0.96f);

        [Header("Colores de Bazas")]
        [SerializeField] private Color _colorBazaPendienteRelleno = new Color(0.14f, 0.19f, 0.30f, 1f);
        [SerializeField] private Color _colorBazaPendienteBorde = new Color(0.32f, 0.42f, 0.58f, 0.88f);
        [SerializeField] private Color _colorBazaPendienteTexto = new Color(0.58f, 0.67f, 0.80f, 0.90f);

        [SerializeField] private Color _colorBazaJugadorRelleno = new Color(0.20f, 0.64f, 0.38f, 1f);
        [SerializeField] private Color _colorBazaJugadorBorde = new Color(0.45f, 0.92f, 0.62f, 1f);

        [SerializeField] private Color _colorBazaRivalRelleno = new Color(0.76f, 0.24f, 0.24f, 1f);
        [SerializeField] private Color _colorBazaRivalBorde = new Color(0.98f, 0.48f, 0.46f, 1f);

        [SerializeField] private Color _colorBazaPardaRelleno = new Color(0.80f, 0.62f, 0.18f, 1f);
        [SerializeField] private Color _colorBazaPardaBorde = new Color(1f, 0.86f, 0.42f, 1f);

        [Header("Colores de Puntos en Juego (Truc y Envit)")]
        [SerializeField] private Color _colorAcentoTruc = new Color(0.92f, 0.50f, 0.12f, 1f);
        [SerializeField] private Color _colorFondoFilaTruc = new Color(0.92f, 0.50f, 0.12f, 0.14f);
        [SerializeField] private Color _colorEtiquetaTruc = new Color(0.98f, 0.68f, 0.32f, 1f);

        [SerializeField] private Color _colorAcentoEnvit = new Color(0.10f, 0.56f, 0.84f, 1f);
        [SerializeField] private Color _colorFondoFilaEnvit = new Color(0.10f, 0.56f, 0.84f, 0.14f);
        [SerializeField] private Color _colorEtiquetaEnvit = new Color(0.38f, 0.78f, 0.98f, 1f);

        [SerializeField] private Color _colorValorActivo = new Color(0.97f, 0.98f, 1f, 1f);
        [SerializeField] private Color _colorValorInactivo = new Color(0.62f, 0.70f, 0.82f, 0.85f);
        [SerializeField] private Color _colorValorPendiente = new Color(1f, 0.88f, 0.42f, 1f);

        [Header("Colores del Historial del Rival")]
        [SerializeField] private Color _colorFondoCajaHistorial = new Color(0.05f, 0.08f, 0.15f, 0.76f);
        [SerializeField] private Color _colorFondoAccionReciente = new Color(0.15f, 0.21f, 0.34f, 0.92f);
        [SerializeField] private Color _colorFondoAccionAnterior = new Color(0.10f, 0.14f, 0.24f, 0.62f);
        [SerializeField] private Color _colorAcentoRetirada = new Color(0.82f, 0.24f, 0.20f, 1f);
        [SerializeField] private Color _colorTextoAccionReciente = new Color(0.97f, 0.98f, 1f, 1f);
        [SerializeField] private Color _colorTextoAccionAnterior = new Color(0.70f, 0.77f, 0.88f, 0.86f);
        [SerializeField] private Color _colorTextoSinAcciones = new Color(0.55f, 0.64f, 0.78f, 0.78f);

        [Header("Textos Editables")]
        [SerializeField] private string _textoTituloBazas = "BAZAS";
        [SerializeField] private string _textoTituloApuestas = "PUNTOS EN JUEGO";
        [SerializeField] private string _textoTituloAccionesRival = "ACCIONES DEL RIVAL";
        [SerializeField] private string _textoSinAccionesRival = "Sin acciones de Truc o Envit";

        [Header("Referencias UI (Auto-generadas si faltan)")]
        [SerializeField] private Image _fondoPanel;
        [SerializeField] private Outline _bordePanel;
        [SerializeField] private List<Image> _anillosBaza = new List<Image>(TotalBazas);
        [SerializeField] private List<Image> _rellenosBaza = new List<Image>(TotalBazas);
        [SerializeField] private List<TextMeshProUGUI> _textosBaza = new List<TextMeshProUGUI>(TotalBazas);
        [SerializeField] private TextMeshProUGUI _textoPuntosTruc;
        [SerializeField] private TextMeshProUGUI _textoPuntosEnvit;
        [SerializeField] private TextMeshProUGUI _textoSinAcciones;
        [SerializeField] private List<GameObject> _filasAccionesRival = new List<GameObject>(MaxSlotsAcciones);
        [SerializeField] private List<Image> _fondosAccionesRival = new List<Image>(MaxSlotsAcciones);
        [SerializeField] private List<Image> _barrasAcentoAccionesRival = new List<Image>(MaxSlotsAcciones);
        [SerializeField] private List<TextMeshProUGUI> _textosAccionesRival = new List<TextMeshProUGUI>(MaxSlotsAcciones);

        private readonly List<RivalActionEntry> _historialAccionesRival = new List<RivalActionEntry>(MaxSlotsAcciones);
        private static Sprite _circuloProceduralCache;

        // Tamaño del panel abierto y minimizado, y posición y escala de los círculos de las bazas en la barra.
        private static readonly Vector2 TamanoAbierto = new Vector2(360f, 600f), TamanoMinimizado = new Vector2(280f, 58f);
        private static readonly Vector2 BazasAbierto = new Vector2(0f, -88f), BazasEnBarra = new Vector2(-22f, -29f);
        private const float EscalaBazasEnBarra = 0.62f;
        private const string NombreBotonMinimizar = "Boton_Minimizar";

        private bool _permiteMinimizar = true;
        private GameObject _palitoVerticalBoton; // con él, el botón es un «+»; sin él, un «−»

        /// <summary>El tutorial lo quita: explica el panel y necesita que se vea entero.</summary>
        public bool PermiteMinimizar
        {
            get => _permiteMinimizar;
            set
            {
                _permiteMinimizar = value;
                AplicarMinimizado();
            }
        }

        public bool Minimizado => _permiteMinimizar && GameplaySettings.MatchInfoMinimized;

        private void OnEnable()
        {
            GameplaySettings.Changed += AplicarMinimizado;
            AsegurarEstructuraVisual();
            RefrescarHistorialVisual();
        }

        private void OnDisable() => GameplaySettings.Changed -= AplicarMinimizado;

        private static void AlternarMinimizado()
        {
            SfxPlayer.PlayButtonClick();
            GameplaySettings.MatchInfoMinimized = !GameplaySettings.MatchInfoMinimized;
        }

        // AsegurarEstructuraVisual recoloca el panel entero, así que esto va al final. En el editor se ve abierto.
        private void AplicarMinimizado()
        {
            if (!Application.isPlaying) return;
            bool minimizado = Minimizado;
            Transform boton = transform.Find(NombreBotonMinimizar);
            if (boton == null) boton = CrearBotonMinimizar();
            boton.gameObject.SetActive(_permiteMinimizar);
            _palitoVerticalBoton.SetActive(minimizado);

            ((RectTransform)transform).sizeDelta = minimizado ? TamanoMinimizado : TamanoAbierto;
            foreach (Transform hijo in transform)
            {
                if (hijo == boton) continue;
                if (hijo.name == "Contenedor_Bazas")
                {
                    float escala = minimizado ? EscalaBazasEnBarra : 1f;
                    ((RectTransform)hijo).anchoredPosition = minimizado ? BazasEnBarra : BazasAbierto;
                    hijo.localScale = new Vector3(escala, escala, 1f);
                }
                else hijo.gameObject.SetActive(!minimizado);
            }
        }

        // Se puede pulsar toda la cabecera; el cuadrado con el signo va a la derecha.
        private Transform CrearBotonMinimizar()
        {
            var zona = new GameObject(NombreBotonMinimizar, typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
            zona.transform.SetParent(transform, false);
            var rt = (RectTransform)zona.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, TamanoMinimizado.y);
            zona.GetComponent<Image>().color = Color.clear;
            zona.GetComponent<CanvasGroup>().ignoreParentGroups = true; // el resto del panel deja pasar los clics

            Image cuadro = CrearPieza("Cuadro", zona.transform, new Vector2(34f, 34f), Color.white);
            var cuadroRt = cuadro.rectTransform;
            cuadroRt.anchorMin = cuadroRt.anchorMax = new Vector2(1f, 0.5f);
            cuadroRt.anchoredPosition = new Vector2(-32f, 0f);
            CrearPieza("Horizontal", cuadro.transform, new Vector2(16f, 3f), _colorTituloSeccion);
            _palitoVerticalBoton = CrearPieza("Vertical", cuadro.transform, new Vector2(3f, 16f), _colorTituloSeccion).gameObject;

            var boton = zona.GetComponent<Button>();
            boton.targetGraphic = cuadro;
            boton.navigation = new Navigation { mode = Navigation.Mode.None }; // sin foco: Espacio e Intro no lo pulsan
            ColorBlock colores = boton.colors;
            colores.normalColor = colores.selectedColor = _colorBazaPendienteRelleno;
            colores.highlightedColor = _colorBazaPendienteBorde;
            colores.pressedColor = _colorBordePanel;
            boton.colors = colores;
            boton.onClick.AddListener(AlternarMinimizado);
            return zona.transform;
        }

        private static Image CrearPieza(string nombre, Transform padre, Vector2 tamano, Color color)
        {
            var imagen = new GameObject(nombre, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            imagen.transform.SetParent(padre, false);
            imagen.rectTransform.sizeDelta = tamano;
            imagen.color = color;
            imagen.raycastTarget = false;
            return imagen;
        }

        [ContextMenu("Reconstruir Panel de Información")]
        public void ReconstruirEstructuraVisual()
        {
            _fondoPanel = null;
            _bordePanel = null;
            _anillosBaza.Clear();
            _rellenosBaza.Clear();
            _textosBaza.Clear();
            _textoPuntosTruc = null;
            _textoPuntosEnvit = null;
            _textoSinAcciones = null;
            _filasAccionesRival.Clear();
            _fondosAccionesRival.Clear();
            _barrasAcentoAccionesRival.Clear();
            _textosAccionesRival.Clear();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }

            AsegurarEstructuraVisual();
            ActualizarDesdeMano(null);
            RefrescarHistorialVisual();
        }

        public void AsegurarEstructuraVisual()
        {
            Sprite spriteCirculo = ObtenerSpriteCirculo();

            // Fondo y borde del panel principal (sin bloquear raycasts de cartas)
            _fondoPanel = gameObject.GetComponent<Image>();
            if (_fondoPanel == null) _fondoPanel = gameObject.AddComponent<Image>();
            _fondoPanel.color = _colorFondoPanel;
            _fondoPanel.raycastTarget = false;

            _bordePanel = gameObject.GetComponent<Outline>();
            if (_bordePanel == null) _bordePanel = gameObject.AddComponent<Outline>();
            _bordePanel.effectColor = _colorBordePanel;
            _bordePanel.effectDistance = new Vector2(2f, -2f);

            CanvasGroup cg = gameObject.GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // 1. SECCIÓN SUPERIOR: BAZAS (título, 3 círculos y leyenda compacta)
            CrearOActualizarTextoCabecera(
                "Titulo_Bazas",
                _textoTituloBazas,
                new Vector2(0f, -28f),
                new Vector2(320f, 30f),
                21f,
                _colorTituloSeccion);

            AsegurarSeccionBazas(spriteCirculo);
            AsegurarLeyendaBazas(spriteCirculo);

            // Separador 1
            CrearOActualizarSeparador("Separador_Bazas_Apuestas", -172f);

            // 2. SECCIÓN CENTRAL: PUNTOS EN JUEGO (TRUC y ENVIT)
            CrearOActualizarTextoCabecera(
                "Titulo_Apuestas",
                _textoTituloApuestas,
                new Vector2(0f, -196f),
                new Vector2(320f, 24f),
                15f,
                _colorTituloSeccion);

            _textoPuntosTruc = CrearOActualizarFilaApuesta(
                "Fila_Puntos_Truc",
                "TRUC:",
                "1",
                -240f,
                _colorFondoFilaTruc,
                _colorAcentoTruc,
                _colorEtiquetaTruc);

            _textoPuntosEnvit = CrearOActualizarFilaApuesta(
                "Fila_Puntos_Envit",
                "ENVIT:",
                "0",
                -294f,
                _colorFondoFilaEnvit,
                _colorAcentoEnvit,
                _colorEtiquetaEnvit);

            // Separador 2
            CrearOActualizarSeparador("Separador_Apuestas_Rival", -334f);

            // 3. SECCIÓN INFERIOR: ÚLTIMAS ACCIONES DEL RIVAL (Truc y Envit)
            CrearOActualizarTextoCabecera(
                "Titulo_Acciones_Rival",
                _textoTituloAccionesRival,
                new Vector2(0f, -358f),
                new Vector2(320f, 24f),
                15f,
                _colorTituloSeccion);

            AsegurarSeccionHistorialRival();
            AplicarMinimizado();
        }

        /// <summary>
        /// Actualiza los indicadores de las 3 bazas y los puntos actualmente en juego
        /// para Truc y Envit a partir del estado de <paramref name="hand"/>.
        /// </summary>
        public void ActualizarDesdeMano(TrucHand hand)
        {
            AsegurarEstructuraVisual();
            ActualizarBazasVisual(hand);
            ActualizarPuntosEnJuegoVisual(hand);
            RefrescarHistorialVisual();
        }

        /// <summary>
        /// Registra en el historial una acción de Truc o Envit realizada por el rival.
        /// Debe llamarse con el estado pendiente previo a aplicar la acción para describir
        /// con exactitud a qué apuesta respondió el rival.
        /// </summary>
        public void RegistrarAccionRival(
            PlayerAction accion,
            bool eraRespuestaEnvit,
            EnvitLevel envitPendienteAntes,
            TrucLevel trucPendienteAntes)
        {
            if (accion == null || accion.Side != ScoreBoard.Opponent || accion.Type == PlayerActionType.PlayCard)
                return;

            string descripcion;
            RivalActionCategory categoria;

            switch (accion.Type)
            {
                case PlayerActionType.CallTruc:
                    descripcion = "Canta Truc";
                    categoria = RivalActionCategory.Truc;
                    break;

                case PlayerActionType.Raise:
                    TrucLevel nivelSubido = (TrucLevel)accion.Value;
                    descripcion = nivelSubido switch
                    {
                        TrucLevel.Truc => "Canta Truc",
                        TrucLevel.Retruc => "Sube a Retruc",
                        TrucLevel.QuatreVal => "Sube a Quatre val",
                        TrucLevel.JocFora => "Canta Joc fora",
                        _ => "Sube el Truc"
                    };
                    categoria = RivalActionCategory.Truc;
                    break;

                case PlayerActionType.CallEnvit:
                    EnvitLevel nivelEnvit = (EnvitLevel)accion.Value;
                    descripcion = nivelEnvit == EnvitLevel.Torne ? "Sube a Torne" : "Canta Envit";
                    categoria = RivalActionCategory.Envit;
                    break;

                case PlayerActionType.Accept:
                    if (eraRespuestaEnvit)
                    {
                        descripcion = envitPendienteAntes == EnvitLevel.Torne
                            ? "Acepta el Torne (Vull)"
                            : "Acepta el Envit (Vull)";
                        categoria = RivalActionCategory.Envit;
                    }
                    else
                    {
                        descripcion = $"Acepta {NombreNivelTrucConArticulo(trucPendienteAntes)} (Vull)";
                        categoria = RivalActionCategory.Truc;
                    }
                    break;

                case PlayerActionType.Reject:
                    if (eraRespuestaEnvit)
                    {
                        descripcion = envitPendienteAntes == EnvitLevel.Torne
                            ? "Rechaza el Torne (No vull)"
                            : "Rechaza el Envit (No vull)";
                        categoria = RivalActionCategory.Envit;
                    }
                    else
                    {
                        descripcion = $"Rechaza {NombreNivelTrucConArticulo(trucPendienteAntes)} (No vull)";
                        categoria = RivalActionCategory.Truc;
                    }
                    break;

                case PlayerActionType.Fold:
                    descripcion = "Se retira (M'en vaig)";
                    categoria = RivalActionCategory.Retirada;
                    break;

                default:
                    return;
            }

            RegistrarAccionRivalTexto(descripcion, categoria);
        }

        /// <summary>
        /// Añade una entrada textual al inicio (parte superior) del historial de acciones del rival.
        /// </summary>
        public void RegistrarAccionRivalTexto(string descripcion, RivalActionCategory categoria)
        {
            if (string.IsNullOrWhiteSpace(descripcion))
                return;

            AsegurarEstructuraVisual();

            _historialAccionesRival.Insert(0, new RivalActionEntry(descripcion.Trim(), categoria));
            while (_historialAccionesRival.Count > MaxSlotsAcciones)
            {
                _historialAccionesRival.RemoveAt(_historialAccionesRival.Count - 1);
            }

            RefrescarHistorialVisual();
        }

        /// <summary>
        /// Limpia el historial de acciones del rival (por ejemplo, al comenzar una nueva mano).
        /// </summary>
        public void LimpiarAccionesRival()
        {
            _historialAccionesRival.Clear();
            AsegurarEstructuraVisual();
            RefrescarHistorialVisual();
        }

        private void ActualizarBazasVisual(TrucHand hand)
        {
            Sprite spriteCirculo = ObtenerSpriteCirculo();
            IReadOnlyList<int> ganadores = hand != null ? hand.TrucWinners : null;

            for (int i = 0; i < TotalBazas; i++)
            {
                if (i >= _anillosBaza.Count || i >= _rellenosBaza.Count || i >= _textosBaza.Count)
                    break;

                Image anillo = _anillosBaza[i];
                Image relleno = _rellenosBaza[i];
                TextMeshProUGUI texto = _textosBaza[i];

                if (anillo != null && spriteCirculo != null && anillo.sprite != spriteCirculo)
                    anillo.sprite = spriteCirculo;
                if (relleno != null && spriteCirculo != null && relleno.sprite != spriteCirculo)
                    relleno.sprite = spriteCirculo;

                if (ganadores == null || i >= ganadores.Count)
                {
                    if (anillo != null) anillo.color = _colorBazaPendienteBorde;
                    if (relleno != null) relleno.color = _colorBazaPendienteRelleno;
                    if (texto != null)
                    {
                        texto.text = (i + 1).ToString();
                        texto.color = _colorBazaPendienteTexto;
                    }
                }
                else
                {
                    int ganador = ganadores[i];
                    if (ganador == ScoreBoard.Player)
                    {
                        if (anillo != null) anillo.color = _colorBazaJugadorBorde;
                        if (relleno != null) relleno.color = _colorBazaJugadorRelleno;
                        if (texto != null)
                        {
                            texto.text = "TÚ";
                            texto.color = Color.white;
                        }
                    }
                    else if (ganador == ScoreBoard.Opponent)
                    {
                        if (anillo != null) anillo.color = _colorBazaRivalBorde;
                        if (relleno != null) relleno.color = _colorBazaRivalRelleno;
                        if (texto != null)
                        {
                            texto.text = "RIV";
                            texto.color = Color.white;
                        }
                    }
                    else
                    {
                        // Parda (empate)
                        if (anillo != null) anillo.color = _colorBazaPardaBorde;
                        if (relleno != null) relleno.color = _colorBazaPardaRelleno;
                        if (texto != null)
                        {
                            texto.text = "=";
                            texto.color = Color.white;
                        }
                    }
                }
            }
        }

        private void ActualizarPuntosEnJuegoVisual(TrucHand hand)
        {
            if (_textoPuntosTruc != null)
            {
                if (hand == null)
                {
                    _textoPuntosTruc.text = "1";
                    _textoPuntosTruc.color = _colorValorActivo;
                }
                else if (hand.Phase == HandPhase.Finished)
                {
                    int puntosFinales = hand.PointsAwarded > 0
                        ? hand.PointsAwarded
                        : hand.Rules.PointsFor(hand.Bets.Level);
                    string sufijo = hand.Bets.Level != TrucLevel.None
                        ? $" ({NombreCortoNivelTruc(hand.Bets.Level)})"
                        : string.Empty;
                    _textoPuntosTruc.text = $"{puntosFinales}{sufijo}";
                    _textoPuntosTruc.color = _colorValorActivo;
                }
                else if (hand.Bets.WaitingForResponse)
                {
                    int aceptados = hand.Rules.PointsFor(hand.Bets.Level);
                    int propuestos = hand.Rules.PointsFor(hand.Bets.PendingLevel);
                    string nombrePendiente = NombreCortoNivelTruc(hand.Bets.PendingLevel);
                    _textoPuntosTruc.text = aceptados == propuestos
                        ? $"{propuestos} ({nombrePendiente})"
                        : $"{aceptados} -> {propuestos} ({nombrePendiente})";
                    _textoPuntosTruc.color = _colorValorPendiente;
                }
                else
                {
                    int puntosActuales = hand.Rules.PointsFor(hand.Bets.Level);
                    string sufijo = hand.Bets.Level != TrucLevel.None
                        ? $" ({NombreCortoNivelTruc(hand.Bets.Level)})"
                        : string.Empty;
                    _textoPuntosTruc.text = $"{puntosActuales}{sufijo}";
                    _textoPuntosTruc.color = _colorValorActivo;
                }
            }

            if (_textoPuntosEnvit != null)
            {
                if (hand == null)
                {
                    _textoPuntosEnvit.text = "0";
                    _textoPuntosEnvit.color = _colorValorInactivo;
                }
                else if (hand.WaitingForEnvitResponse)
                {
                    int baseRechazo = hand.EnvitLevel == EnvitLevel.None
                        ? 1
                        : hand.Rules.PointsFor(hand.EnvitLevel);
                    int propuestos = hand.Rules.PointsFor(hand.PendingEnvitLevel);
                    string nombrePendiente = hand.PendingEnvitLevel == EnvitLevel.Torne ? "Torne" : "Envit";
                    _textoPuntosEnvit.text = $"{baseRechazo} -> {propuestos} ({nombrePendiente})";
                    _textoPuntosEnvit.color = _colorValorPendiente;
                }
                else if (hand.EnvitResolved)
                {
                    string sufijo = hand.EnvitLevel switch
                    {
                        EnvitLevel.Envit => " (Envit)",
                        EnvitLevel.Torne => " (Torne)",
                        _ => string.Empty
                    };
                    _textoPuntosEnvit.text = $"{hand.EnvitPointsAwarded}{sufijo}";
                    _textoPuntosEnvit.color = _colorValorActivo;
                }
                else
                {
                    _textoPuntosEnvit.text = "0";
                    _textoPuntosEnvit.color = _colorValorInactivo;
                }
            }
        }

        private void RefrescarHistorialVisual()
        {
            bool hayAcciones = _historialAccionesRival.Count > 0;

            if (_textoSinAcciones != null)
            {
                _textoSinAcciones.text = _textoSinAccionesRival;
                _textoSinAcciones.gameObject.SetActive(!hayAcciones);
            }

            for (int i = 0; i < _filasAccionesRival.Count; i++)
            {
                GameObject fila = _filasAccionesRival[i];
                if (fila == null) continue;

                bool visible = i < _historialAccionesRival.Count;
                fila.SetActive(visible);
                if (!visible) continue;

                RivalActionEntry entrada = _historialAccionesRival[i];
                bool esReciente = (i == 0);

                if (i < _fondosAccionesRival.Count && _fondosAccionesRival[i] != null)
                {
                    _fondosAccionesRival[i].color = esReciente
                        ? _colorFondoAccionReciente
                        : _colorFondoAccionAnterior;
                }

                if (i < _barrasAcentoAccionesRival.Count && _barrasAcentoAccionesRival[i] != null)
                {
                    Color colorCat = entrada.Categoria switch
                    {
                        RivalActionCategory.Truc => _colorAcentoTruc,
                        RivalActionCategory.Envit => _colorAcentoEnvit,
                        _ => _colorAcentoRetirada
                    };
                    if (!esReciente) colorCat.a = 0.55f;
                    _barrasAcentoAccionesRival[i].color = colorCat;
                }

                if (i < _textosAccionesRival.Count && _textosAccionesRival[i] != null)
                {
                    _textosAccionesRival[i].text = entrada.Texto;
                    _textosAccionesRival[i].color = esReciente
                        ? _colorTextoAccionReciente
                        : _colorTextoAccionAnterior;
                    _textosAccionesRival[i].fontStyle = esReciente ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private void AsegurarSeccionBazas(Sprite spriteCirculo)
        {
            Transform contTrans = transform.Find("Contenedor_Bazas");
            GameObject contObj;
            if (contTrans == null)
            {
                contObj = new GameObject("Contenedor_Bazas", typeof(RectTransform));
                contObj.transform.SetParent(transform, false);
            }
            else
            {
                contObj = contTrans.gameObject;
            }

            RectTransform contRt = contObj.GetComponent<RectTransform>();
            contRt.anchorMin = new Vector2(0.5f, 1f);
            contRt.anchorMax = new Vector2(0.5f, 1f);
            contRt.pivot = new Vector2(0.5f, 0.5f);
            contRt.anchoredPosition = BazasAbierto;
            contRt.sizeDelta = new Vector2(320f, 74f);
            contRt.localScale = Vector3.one;

            _anillosBaza.Clear();
            _rellenosBaza.Clear();
            _textosBaza.Clear();

            float[] posicionesX = { -96f, 0f, 96f };

            for (int i = 0; i < TotalBazas; i++)
            {
                string nombreCirculo = $"Circulo_Baza_{i + 1}";
                Transform cTrans = contObj.transform.Find(nombreCirculo);
                GameObject cObj;
                if (cTrans == null)
                {
                    cObj = new GameObject(nombreCirculo, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    cObj.transform.SetParent(contObj.transform, false);
                }
                else
                {
                    cObj = cTrans.gameObject;
                }

                RectTransform cRt = cObj.GetComponent<RectTransform>();
                cRt.anchorMin = new Vector2(0.5f, 0.5f);
                cRt.anchorMax = new Vector2(0.5f, 0.5f);
                cRt.pivot = new Vector2(0.5f, 0.5f);
                cRt.anchoredPosition = new Vector2(posicionesX[i], 0f);
                cRt.sizeDelta = new Vector2(68f, 68f);
                cRt.localScale = Vector3.one;

                Image anillo = cObj.GetComponent<Image>();
                if (anillo == null) anillo = cObj.AddComponent<Image>();
                anillo.sprite = spriteCirculo;
                anillo.preserveAspect = true;
                anillo.raycastTarget = false;

                Transform rellenoTrans = cObj.transform.Find("Relleno");
                GameObject rellenoObj;
                if (rellenoTrans == null)
                {
                    rellenoObj = new GameObject("Relleno", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    rellenoObj.transform.SetParent(cObj.transform, false);
                }
                else
                {
                    rellenoObj = rellenoTrans.gameObject;
                }

                RectTransform rRt = rellenoObj.GetComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0.5f, 0.5f);
                rRt.anchorMax = new Vector2(0.5f, 0.5f);
                rRt.pivot = new Vector2(0.5f, 0.5f);
                rRt.anchoredPosition = Vector2.zero;
                rRt.sizeDelta = new Vector2(58f, 58f);
                rRt.localScale = Vector3.one;

                Image relleno = rellenoObj.GetComponent<Image>();
                if (relleno == null) relleno = rellenoObj.AddComponent<Image>();
                relleno.sprite = spriteCirculo;
                relleno.preserveAspect = true;
                relleno.raycastTarget = false;

                Transform txtTrans = rellenoObj.transform.Find("Texto");
                GameObject txtObj;
                if (txtTrans == null)
                {
                    txtObj = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                    txtObj.transform.SetParent(rellenoObj.transform, false);
                }
                else
                {
                    txtObj = txtTrans.gameObject;
                }

                RectTransform tRt = txtObj.GetComponent<RectTransform>();
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;
                tRt.localScale = Vector3.one;

                TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
                if (tmp == null) tmp = txtObj.AddComponent<TextMeshProUGUI>();
                AplicarFuenteSiExiste(tmp);
                tmp.fontSize = 20f;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 14f;
                tmp.fontSizeMax = 22f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;

                _anillosBaza.Add(anillo);
                _rellenosBaza.Add(relleno);
                _textosBaza.Add(tmp);
            }
        }

        private void AsegurarLeyendaBazas(Sprite spriteCirculo)
        {
            Transform leyTrans = transform.Find("Leyenda_Bazas");
            GameObject leyObj;
            if (leyTrans == null)
            {
                leyObj = new GameObject("Leyenda_Bazas", typeof(RectTransform));
                leyObj.transform.SetParent(transform, false);
            }
            else
            {
                leyObj = leyTrans.gameObject;
            }

            RectTransform leyRt = leyObj.GetComponent<RectTransform>();
            leyRt.anchorMin = new Vector2(0.5f, 1f);
            leyRt.anchorMax = new Vector2(0.5f, 1f);
            leyRt.pivot = new Vector2(0.5f, 0.5f);
            leyRt.anchoredPosition = new Vector2(0f, -144f);
            leyRt.sizeDelta = new Vector2(320f, 24f);
            leyRt.localScale = Vector3.one;

            CrearOActualizarItemLeyenda(leyObj.transform, "Item_Tu", "Tú", -104f, _colorBazaJugadorRelleno, spriteCirculo);
            CrearOActualizarItemLeyenda(leyObj.transform, "Item_Rival", "Rival", -8f, _colorBazaRivalRelleno, spriteCirculo);
            CrearOActualizarItemLeyenda(leyObj.transform, "Item_Parda", "Parda", 92f, _colorBazaPardaRelleno, spriteCirculo);
        }

        private void CrearOActualizarItemLeyenda(
            Transform parent,
            string nombre,
            string etiqueta,
            float posX,
            Color colorPunto,
            Sprite spriteCirculo)
        {
            Transform itemTrans = parent.Find(nombre);
            GameObject itemObj;
            if (itemTrans == null)
            {
                itemObj = new GameObject(nombre, typeof(RectTransform));
                itemObj.transform.SetParent(parent, false);
            }
            else
            {
                itemObj = itemTrans.gameObject;
            }

            RectTransform itemRt = itemObj.GetComponent<RectTransform>();
            itemRt.anchorMin = new Vector2(0.5f, 0.5f);
            itemRt.anchorMax = new Vector2(0.5f, 0.5f);
            itemRt.pivot = new Vector2(0.5f, 0.5f);
            itemRt.anchoredPosition = new Vector2(posX, 0f);
            itemRt.sizeDelta = new Vector2(88f, 22f);
            itemRt.localScale = Vector3.one;

            Transform dotTrans = itemObj.transform.Find("Punto");
            GameObject dotObj;
            if (dotTrans == null)
            {
                dotObj = new GameObject("Punto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                dotObj.transform.SetParent(itemObj.transform, false);
            }
            else
            {
                dotObj = dotTrans.gameObject;
            }

            RectTransform dotRt = dotObj.GetComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0f, 0.5f);
            dotRt.anchorMax = new Vector2(0f, 0.5f);
            dotRt.pivot = new Vector2(0f, 0.5f);
            dotRt.anchoredPosition = new Vector2(8f, 0f);
            dotRt.sizeDelta = new Vector2(12f, 12f);
            dotRt.localScale = Vector3.one;

            Image dotImg = dotObj.GetComponent<Image>();
            dotImg.sprite = spriteCirculo;
            dotImg.color = colorPunto;
            dotImg.preserveAspect = true;
            dotImg.raycastTarget = false;

            Transform lblTrans = itemObj.transform.Find("Texto");
            GameObject lblObj;
            if (lblTrans == null)
            {
                lblObj = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                lblObj.transform.SetParent(itemObj.transform, false);
            }
            else
            {
                lblObj = lblTrans.gameObject;
            }

            RectTransform lblRt = lblObj.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0f, 0f);
            lblRt.anchorMax = new Vector2(1f, 1f);
            lblRt.offsetMin = new Vector2(26f, 0f);
            lblRt.offsetMax = Vector2.zero;
            lblRt.localScale = Vector3.one;

            TextMeshProUGUI tmp = lblObj.GetComponent<TextMeshProUGUI>();
            AplicarFuenteSiExiste(tmp);
            tmp.text = etiqueta;
            tmp.fontSize = 14f;
            tmp.fontStyle = FontStyles.Normal;
            tmp.color = new Color(0.76f, 0.82f, 0.92f, 0.92f);
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;
        }

        private TextMeshProUGUI CrearOActualizarFilaApuesta(
            string nombreObjeto,
            string etiquetaIzquierda,
            string valorPorDefecto,
            float posY,
            Color colorFondo,
            Color colorBarraAcento,
            Color colorEtiqueta)
        {
            Transform filaTrans = transform.Find(nombreObjeto);
            GameObject filaObj;
            if (filaTrans == null)
            {
                filaObj = new GameObject(nombreObjeto, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                filaObj.transform.SetParent(transform, false);
            }
            else
            {
                filaObj = filaTrans.gameObject;
            }

            RectTransform filaRt = filaObj.GetComponent<RectTransform>();
            filaRt.anchorMin = new Vector2(0.5f, 1f);
            filaRt.anchorMax = new Vector2(0.5f, 1f);
            filaRt.pivot = new Vector2(0.5f, 0.5f);
            filaRt.anchoredPosition = new Vector2(0f, posY);
            filaRt.sizeDelta = new Vector2(320f, 44f);
            filaRt.localScale = Vector3.one;

            Image filaBg = filaObj.GetComponent<Image>();
            filaBg.color = colorFondo;
            filaBg.raycastTarget = false;

            // Barra de acento a la izquierda
            Transform acentoTrans = filaObj.transform.Find("Barra_Acento");
            GameObject acentoObj;
            if (acentoTrans == null)
            {
                acentoObj = new GameObject("Barra_Acento", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                acentoObj.transform.SetParent(filaObj.transform, false);
            }
            else
            {
                acentoObj = acentoTrans.gameObject;
            }

            RectTransform acentoRt = acentoObj.GetComponent<RectTransform>();
            acentoRt.anchorMin = new Vector2(0f, 0f);
            acentoRt.anchorMax = new Vector2(0f, 1f);
            acentoRt.pivot = new Vector2(0f, 0.5f);
            acentoRt.anchoredPosition = Vector2.zero;
            acentoRt.sizeDelta = new Vector2(6f, 0f);
            acentoRt.localScale = Vector3.one;

            Image acentoImg = acentoObj.GetComponent<Image>();
            acentoImg.color = colorBarraAcento;
            acentoImg.raycastTarget = false;

            // Etiqueta izquierda ("TRUC:" / "ENVIT:")
            Transform lblTrans = filaObj.transform.Find("Etiqueta");
            GameObject lblObj;
            if (lblTrans == null)
            {
                lblObj = new GameObject("Etiqueta", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                lblObj.transform.SetParent(filaObj.transform, false);
            }
            else
            {
                lblObj = lblTrans.gameObject;
            }

            RectTransform lblRt = lblObj.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0f, 0f);
            lblRt.anchorMax = new Vector2(0.42f, 1f);
            lblRt.offsetMin = new Vector2(18f, 0f);
            lblRt.offsetMax = Vector2.zero;
            lblRt.localScale = Vector3.one;

            TextMeshProUGUI lblTmp = lblObj.GetComponent<TextMeshProUGUI>();
            AplicarFuenteSiExiste(lblTmp);
            lblTmp.text = etiquetaIzquierda;
            lblTmp.fontSize = 21f;
            lblTmp.fontStyle = FontStyles.Bold;
            lblTmp.color = colorEtiqueta;
            lblTmp.alignment = TextAlignmentOptions.MidlineLeft;
            lblTmp.raycastTarget = false;

            // Valor derecha ("1", "2 (Truc)", "1 -> 2 (Envit)", etc.)
            Transform valTrans = filaObj.transform.Find("Valor");
            GameObject valObj;
            if (valTrans == null)
            {
                valObj = new GameObject("Valor", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                valObj.transform.SetParent(filaObj.transform, false);
            }
            else
            {
                valObj = valTrans.gameObject;
            }

            RectTransform valRt = valObj.GetComponent<RectTransform>();
            valRt.anchorMin = new Vector2(0.38f, 0f);
            valRt.anchorMax = new Vector2(1f, 1f);
            valRt.offsetMin = Vector2.zero;
            valRt.offsetMax = new Vector2(-14f, 0f);
            valRt.localScale = Vector3.one;

            TextMeshProUGUI valTmp = valObj.GetComponent<TextMeshProUGUI>();
            AplicarFuenteSiExiste(valTmp);
            if (string.IsNullOrEmpty(valTmp.text))
                valTmp.text = valorPorDefecto;
            valTmp.fontSize = 21f;
            valTmp.enableAutoSizing = true;
            valTmp.fontSizeMin = 14f;
            valTmp.fontSizeMax = 22f;
            valTmp.fontStyle = FontStyles.Bold;
            valTmp.color = _colorValorActivo;
            valTmp.alignment = TextAlignmentOptions.MidlineRight;
            valTmp.raycastTarget = false;

            return valTmp;
        }

        private void AsegurarSeccionHistorialRival()
        {
            Transform cajaTrans = transform.Find("Caja_Acciones_Rival");
            GameObject cajaObj;
            if (cajaTrans == null)
            {
                cajaObj = new GameObject("Caja_Acciones_Rival", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                cajaObj.transform.SetParent(transform, false);
            }
            else
            {
                cajaObj = cajaTrans.gameObject;
            }

            RectTransform cajaRt = cajaObj.GetComponent<RectTransform>();
            cajaRt.anchorMin = new Vector2(0.5f, 1f);
            cajaRt.anchorMax = new Vector2(0.5f, 1f);
            cajaRt.pivot = new Vector2(0.5f, 1f);
            cajaRt.anchoredPosition = new Vector2(0f, -380f);
            cajaRt.sizeDelta = new Vector2(320f, 198f);
            cajaRt.localScale = Vector3.one;

            Image cajaImg = cajaObj.GetComponent<Image>();
            cajaImg.color = _colorFondoCajaHistorial;
            cajaImg.raycastTarget = false;

            // Texto placeholder cuando aún no hay acciones del rival
            Transform vacioTrans = cajaObj.transform.Find("Texto_Sin_Acciones");
            GameObject vacioObj;
            if (vacioTrans == null)
            {
                vacioObj = new GameObject("Texto_Sin_Acciones", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                vacioObj.transform.SetParent(cajaObj.transform, false);
            }
            else
            {
                vacioObj = vacioTrans.gameObject;
            }

            RectTransform vacioRt = vacioObj.GetComponent<RectTransform>();
            vacioRt.anchorMin = Vector2.zero;
            vacioRt.anchorMax = Vector2.one;
            vacioRt.offsetMin = new Vector2(14f, 10f);
            vacioRt.offsetMax = new Vector2(-14f, -10f);
            vacioRt.localScale = Vector3.one;

            _textoSinAcciones = vacioObj.GetComponent<TextMeshProUGUI>();
            AplicarFuenteSiExiste(_textoSinAcciones);
            _textoSinAcciones.text = _textoSinAccionesRival;
            _textoSinAcciones.fontSize = 16f;
            _textoSinAcciones.fontStyle = FontStyles.Italic;
            _textoSinAcciones.color = _colorTextoSinAcciones;
            _textoSinAcciones.alignment = TextAlignmentOptions.Center;
            _textoSinAcciones.raycastTarget = false;

            // 4 filas fijas para las últimas acciones del rival (de arriba hacia abajo, más reciente arriba)
            _filasAccionesRival.Clear();
            _fondosAccionesRival.Clear();
            _barrasAcentoAccionesRival.Clear();
            _textosAccionesRival.Clear();

            const float alturaFila = 40f;
            const float separacionFilas = 6f;
            const float margenSuperior = 10f;

            for (int i = 0; i < MaxSlotsAcciones; i++)
            {
                string nombreFila = $"Accion_Rival_{i + 1}";
                Transform filaTrans = cajaObj.transform.Find(nombreFila);
                GameObject filaObj;
                if (filaTrans == null)
                {
                    filaObj = new GameObject(nombreFila, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    filaObj.transform.SetParent(cajaObj.transform, false);
                }
                else
                {
                    filaObj = filaTrans.gameObject;
                }

                float yTop = -(margenSuperior + i * (alturaFila + separacionFilas));
                RectTransform filaRt = filaObj.GetComponent<RectTransform>();
                filaRt.anchorMin = new Vector2(0.5f, 1f);
                filaRt.anchorMax = new Vector2(0.5f, 1f);
                filaRt.pivot = new Vector2(0.5f, 1f);
                filaRt.anchoredPosition = new Vector2(0f, yTop);
                filaRt.sizeDelta = new Vector2(302f, alturaFila);
                filaRt.localScale = Vector3.one;

                Image fondoFila = filaObj.GetComponent<Image>();
                if (filaTrans == null)
                    fondoFila.color = i == 0 ? _colorFondoAccionReciente : _colorFondoAccionAnterior;
                fondoFila.raycastTarget = false;

                Transform barTrans = filaObj.transform.Find("Barra_Categoria");
                GameObject barObj;
                if (barTrans == null)
                {
                    barObj = new GameObject("Barra_Categoria", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    barObj.transform.SetParent(filaObj.transform, false);
                }
                else
                {
                    barObj = barTrans.gameObject;
                }

                RectTransform barRt = barObj.GetComponent<RectTransform>();
                barRt.anchorMin = new Vector2(0f, 0f);
                barRt.anchorMax = new Vector2(0f, 1f);
                barRt.pivot = new Vector2(0f, 0.5f);
                barRt.anchoredPosition = Vector2.zero;
                barRt.sizeDelta = new Vector2(5f, 0f);
                barRt.localScale = Vector3.one;

                Image barImg = barObj.GetComponent<Image>();
                if (barTrans == null)
                    barImg.color = _colorAcentoTruc;
                barImg.raycastTarget = false;

                Transform txtTrans = filaObj.transform.Find("Texto");
                GameObject txtObj;
                if (txtTrans == null)
                {
                    txtObj = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                    txtObj.transform.SetParent(filaObj.transform, false);
                }
                else
                {
                    txtObj = txtTrans.gameObject;
                }

                RectTransform txtRt = txtObj.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(14f, 0f);
                txtRt.offsetMax = new Vector2(-10f, 0f);
                txtRt.localScale = Vector3.one;

                TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
                AplicarFuenteSiExiste(tmp);
                tmp.fontSize = 17f;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 13f;
                tmp.fontSizeMax = 18f;
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.raycastTarget = false;

                _filasAccionesRival.Add(filaObj);
                _fondosAccionesRival.Add(fondoFila);
                _barrasAcentoAccionesRival.Add(barImg);
                _textosAccionesRival.Add(tmp);
            }
        }

        private void CrearOActualizarTextoCabecera(
            string nombre,
            string texto,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            float fontSize,
            Color color)
        {
            Transform child = transform.Find(nombre);
            GameObject obj;
            if (child == null)
            {
                obj = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                obj.transform.SetParent(transform, false);
            }
            else
            {
                obj = child.gameObject;
            }

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            rt.localScale = Vector3.one;

            TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
            AplicarFuenteSiExiste(tmp);
            tmp.text = texto;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        private void CrearOActualizarSeparador(string nombre, float posY)
        {
            Transform child = transform.Find(nombre);
            GameObject obj;
            if (child == null)
            {
                obj = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                obj.transform.SetParent(transform, false);
            }
            else
            {
                obj = child.gameObject;
            }

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, posY);
            rt.sizeDelta = new Vector2(320f, 2f);
            rt.localScale = Vector3.one;

            Image img = obj.GetComponent<Image>();
            img.color = _colorSeparador;
            img.raycastTarget = false;
        }

        private void AplicarFuenteSiExiste(TextMeshProUGUI tmp)
        {
            if (_fuentePersonalizada != null && tmp != null)
            {
                tmp.font = _fuentePersonalizada;
            }
        }

        private Sprite ObtenerSpriteCirculo()
        {
            if (_spriteCirculoBaza != null)
                return _spriteCirculoBaza;

            if (_circuloProceduralCache != null)
                return _circuloProceduralCache;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ProceduralCircle_MatchInfoPanel",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            float center = (size - 1) * 0.5f;
            float radius = (size * 0.5f) - 1.5f;
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((radius - dist) * 1.25f + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            _circuloProceduralCache = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            _circuloProceduralCache.name = "ProceduralCircleSprite_MatchInfoPanel";
            _circuloProceduralCache.hideFlags = HideFlags.HideAndDontSave;

            return _circuloProceduralCache;
        }

        private static string NombreCortoNivelTruc(TrucLevel nivel) => nivel switch
        {
            TrucLevel.Truc => "Truc",
            TrucLevel.Retruc => "Retruc",
            TrucLevel.QuatreVal => "Quatre val",
            TrucLevel.JocFora => "Joc fora",
            _ => string.Empty
        };

        private static string NombreNivelTrucConArticulo(TrucLevel nivel) => nivel switch
        {
            TrucLevel.Truc => "el Truc",
            TrucLevel.Retruc => "el Retruc",
            TrucLevel.QuatreVal => "Quatre val",
            TrucLevel.JocFora => "Joc fora",
            _ => "el Truc"
        };
    }
}

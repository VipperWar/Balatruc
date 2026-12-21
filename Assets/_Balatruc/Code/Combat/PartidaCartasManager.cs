using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CraftCards;
using Balatruc.Core.AI;
using Balatruc.Core.Cards;
using Balatruc.Core.Cards.Special;
using Balatruc.Core.Common;
using Balatruc.Core.Truc;
using Balatruc.Data;
using Balatruc.Presentation.Audio;
using Balatruc.Presentation.Cards;
using Balatruc.Presentation.Hud;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
#endif

namespace Balatruc.Combat
{
    /// <summary>
    /// Controlador principal para la escena de partida de cartas de Balatruc.
    /// Administra:
    /// - 2 barajas de 22 cartas (Jugador y Rival, no visibles en pantalla).
    /// - Mano del jugador en disposición de arco en la parte central inferior del panel de juego (3 cartas aleatorias por defecto, o 'i' cartas si se indica).
    /// - 2 Reyes pasivos del jugador (Rey de Espadas y Rey de Oros, ubicados en la esquina inferior izquierda).
    /// - Rectángulo central placeholder para la zona de juego (con opción de ocultarlo).
    /// - Botones de prueba para robar 3 cartas (sin parámetros) o 6 cartas (con parámetro int).
    /// </summary>
    [ExecuteAlways]
    public class PartidaCartasManager : MonoBehaviour
    {
        public const int CARTAS_MANO_POR_DEFECTO = 3;

        [Header("Barajas Lógicas (No visibles en pantalla)")]
        [Tooltip("Gestor de la baraja del jugador (22 cartas).")]
        [SerializeField] private DeckManager _barajaJugador;

        [Tooltip("Gestor de la baraja del rival (22 cartas, sin reyes).")]
        [SerializeField] private DeckManager _barajaRival;

        [Tooltip("Cartas de la baraja española asignadas por defecto (22 naipes).")]
        [SerializeField] private List<CardData> _cartasBarajaEspanyola = new List<CardData>();

        [Header("Mano del Jugador (Centro inferior de Zona de Juego)")]
        [Tooltip("Contenedor y gestor en forma de arco de la mano del jugador.")]
        [SerializeField] private HandManager _manoJugador;

        [Tooltip("Número de cartas por defecto a robar cuando se llama al método sin parámetros.")]
        [SerializeField] private int _cartasManoPorDefecto = CARTAS_MANO_POR_DEFECTO;

        [Tooltip("Ángulo de separación (en grados) entre cartas adyacentes en el arco para 3 cartas.")]
        [SerializeField] private float _anguloSeparacionPorCarta = 10f;

        [Tooltip("Radio base del arco de la mano del jugador para 3 cartas.")]
        [SerializeField] private float _radioArcoMano = 1300f;

        [Tooltip("Escala visual de las cartas de la mano (idéntica a la de los reyes: 1.1).")]
        [SerializeField] private Vector3 _escalaCartaMano = new Vector3(1.1f, 1.1f, 1f);

        [Tooltip("Cartas actualmente en la mano del jugador.")]
        [SerializeField] private List<CardData> _cartasEnManoJugador = new List<CardData>();

        [Header("Mano del Rival (Oculta hasta jugar cartas)")]
        [Tooltip("Cartas actualmente en la mano oculta del rival (no visibles hasta que las juega).")]
        [SerializeField] private List<CardData> _cartasEnManoRival = new List<CardData>();

        [Tooltip("Sprite del reverso de la baraja española para las cartas boca abajo del rival al robar.")]
        [SerializeField] private Sprite _reversoCartaEspanyola;

        private Coroutine _corutinaAnimacionRoboRival;
        private readonly List<GameObject> _cartasAnimacionRoboRival = new List<GameObject>();

        [Header("Reyes del Jugador (Esquina inferior izquierda)")]
        [SerializeField] private CardData _reyEspadasData;
        [SerializeField] private CardData _reyOrosData;
        [SerializeField] private CardRenderer _reyEspadasRenderer;
        [SerializeField] private CardRenderer _reyOrosRenderer;

        [Header("Reyes del Rival")]
        [Tooltip("Reyes activos del rival (por defecto se inicializan con los reyes de la baraja española si no se especifican).")]
        [SerializeField] private List<CardData> _reyesRivalData = new List<CardData>();

        [Header("Zona de Juego")]
        [Tooltip("Rectángulo central (Centro_ZonaJuego) donde caen las cartas jugadas desde la mano.")]
        [SerializeField] private GameObject _placeholderCentro;

        [Tooltip("Componente DropZone del centro de la zona de juego.")]
        [SerializeField] private DropZone _zonaJuegoCentral;

        [Tooltip("Cartas actualmente jugadas en el centro de la zona de juego.")]
        [SerializeField] private List<CardData> _cartasEnZonaJuego = new List<CardData>();

        [Header("Botones de Prueba (Desactivados por defecto)")]
        [Tooltip("Si está activo, muestra la barra superior de botones de prueba. De normal permanece desactivado.")]
        [SerializeField] private bool _mostrarBotonesPrueba = false;

        [Tooltip("Botón de prueba que llama a RobarCartas() y RobarCartasRival() sin parámetros (3 cartas).")]
        [SerializeField] private Button _botonPruebaRobarPorDefecto;

        [Tooltip("Botón de prueba que llama a RobarCartas(6) y RobarCartasRival(6) para robar 6 cartas.")]
        [SerializeField] private Button _botonPruebaRobarSeis;

        [Tooltip("Botón de prueba para que el rival juegue una carta de su mano en la zona de juego.")]
        [SerializeField] private Button _botonPruebaRivalJugarCarta;

        [Header("Interfaz de Partida (HUD: Marcador, Apuestas y Anuncios)")]
        [Tooltip("Marcador visual de garbanzos (cigrons) a la izquierda de Zona_Juego.")]
        [SerializeField] private ScoreBoardView _marcadorGarbanzosView;

        [Tooltip("Botones de Trucar, Envit (con valor de envit debajo) y M'en vaig en la esquina inferior derecha.")]
        [SerializeField] private BetButtonsView _botonesApuestasView;

        [Tooltip("Textos de turno (arriba), ganador de baza/mano/partida (centro) y puntuación final de la mano (abajo-centro).")]
        [SerializeField] private TurnBannerView _anunciosPartidaView;

        [Tooltip("Panel superior derecho con las bazas ganadas, los puntos en juego (Truc/Envit) y las últimas acciones del rival.")]
        [SerializeField] private MatchInfoPanelView _panelInfoPartidaView;

        [Tooltip("Sprite del cigró (garbanzo) usado en el marcador de puntuación.")]
        [SerializeField] private Sprite _spriteCigro;

        [Header("Reglas de Partida (Truc Valencià - Core)")]
        [Tooltip("Puntos (pedres/garbanzos) necesarios para ganar la partida.")]
        [SerializeField] private int _puntosObjetivoPartida = 15;

        [Tooltip("Si está activo, el rival (IA) juega sus cartas y responde apuestas automáticamente cuando es su turno.")]
        [SerializeField] private bool _autoTurnoRival = true;

        [Tooltip("Segundos de pausa antes de que el rival ejecute su turno.")]
        [SerializeField] private float _retardoAccionRival = 0.75f;

        [Tooltip("Si está activo, al terminar una mano (y mientras nadie haya llegado a 15) se reparte automáticamente la siguiente mano.")]
        [SerializeField] private bool _autoSiguienteMano = true;

        [Tooltip("Segundos de espera al terminar una mano antes de limpiar la mesa y repartir la siguiente.")]
        [SerializeField] private float _retardoSiguienteMano = 1.6f;

        [Header("Dificultad de la IA (Fija durante toda la partida)")]
        [Tooltip("Dificultad por defecto cuando la escena se inicia directamente sin PartidaCartasSetup.")]
        [SerializeField] private NpcDifficulty _dificultadPorDefecto = NpcDifficulty.Standard;

        [Header("Modo Guionizado (Tutorial)")]
        [Tooltip("Si está activo, un controlador externo (ej. TutorialMatchController) dirige el reparto, los reyes, el rival y el cierre de partida.")]
        [SerializeField] private bool _modoGuionizadoExterno = false;

        private MatchRules _matchRules;
        private ScoreBoard _scoreBoard;
        private TrucHand _currentHand;
        private readonly int[] _exodiaProgressPorBando = new int[2];
        private readonly int[] _peonTrickWinsPorBando = new int[2];
        private readonly int[] _relojArenaRestantePorBando = new int[2];
        private readonly bool[] _relojArenaBonoListoPorBando = new bool[2];
        private readonly Suit?[] _ultimoPaloManoAnteriorPorBando = new Suit?[2];
        private CardData _reyEspadasPorDefecto;
        private CardData _reyOrosPorDefecto;
        private List<CardModel> _modelosReyesJugador;
        private List<CardModel> _modelosReyesRival;
        private bool _esperandoEleccionCarta;
        private int _eleccionCartaGeneration;
        private bool _doraemonOfrecidoEnDuelo;
        private readonly HashSet<ICardModifier> _resultadosAleatoriosAnunciados = new HashSet<ICardModifier>();
        private INpcBrain _npcBrain;
        private NpcPersonality _personalidadRivalActiva;
        private int? _semillaIaActiva;
        private int _nextOpeningSide = ScoreBoard.Player;
        private bool _envitScoredForCurrentHand;
        private bool _envitDescartadoEnManoActual;
        private int _ultimoTurnoNotificado = -1;
        private int _puntosJugadorEnManoActual;
        private int _puntosRivalEnManoActual;
        private Coroutine _corutinaTurnoRival;
        private Coroutine _corutinaSiguienteMano;
        private Coroutine _corutinaAudioReparto;
        private bool _esPrimeraManoPartida = true;
        private CardData _cartaApartadaParaSiguienteMano; // objetos (Trufa): vuelve en el próximo reparto

        // Rotulador permanente: copias de las cartas pintadas del mazo del jugador y el palo con el que cuentan para el
        // envit. Son copias para que no se pinte la misma carta del rival ni otra copia del mazo.
        private readonly Dictionary<CardData, Suit> _palosEnvitJugador = new Dictionary<CardData, Suit>();
        private readonly List<CardData> _copiasPintadas = new List<CardData>();

        public event Action<TrucHand> OnHandStateChanged;
        public event Action<ScoreBoard> OnScoreChanged;
        public event Action<TrucResult, int> OnTrucResolved;
        public event Action<int, int> OnHandFinished;
        public event Action<int> OnMatchFinished;
        public event Action<PlayerAction> OnPlayerActionApplied;

        /// <summary>
        /// Predicado opcional (usado en el tutorial guionizado) para limitar qué carta puede arrastrar y soltar el jugador.
        /// Cuando es null, cualquier carta válida de la mano puede jugarse.
        /// </summary>
        public Func<CardData, bool> FiltroCartaJugadorPermitida { get; set; }

        public bool ModoGuionizadoExterno
        {
            get => _modoGuionizadoExterno;
            set => _modoGuionizadoExterno = value;
        }

        public CardRenderer ReyEspadasRenderer => _reyEspadasRenderer;
        public CardRenderer ReyOrosRenderer => _reyOrosRenderer;
        public RectTransform ContenedorReyesRect =>
            _reyOrosRenderer != null
                ? _reyOrosRenderer.transform.parent as RectTransform
                : (_reyEspadasRenderer != null ? _reyEspadasRenderer.transform.parent as RectTransform : null);

        private static readonly string[] ElementosVisualesOcultos =
        {
            "NameText ",
            "NameText",
            "DescriptionText ",
            "DescriptionText",
            "Gem",
            "Gem Icon",
            "Frame",
            "HoloOverlay"
        };

        public DeckManager BarajaJugador => _barajaJugador;
        public DeckManager BarajaRival => _barajaRival;
        public HandManager ManoJugador => _manoJugador;
        public IReadOnlyList<CardData> CartasBarajaEspanyola => _cartasBarajaEspanyola;
        public IReadOnlyList<CardData> CartasEnManoJugador => _cartasEnManoJugador;
        public IReadOnlyList<CardData> CartasEnManoRival => _cartasEnManoRival;
        public CardData ReyEspadasData => _reyEspadasData;
        public CardData ReyOrosData => _reyOrosData;
        public IReadOnlyList<CardData> ReyesRivalData => _reyesRivalData;
        public GameObject PlaceholderCentro => _placeholderCentro;
        public DropZone ZonaJuegoCentral => _zonaJuegoCentral;
        public IReadOnlyList<CardData> CartasEnZonaJuego => _cartasEnZonaJuego;
        public MatchRules Rules => _matchRules ??= new MatchRules(_puntosObjetivoPartida > 0 ? _puntosObjetivoPartida : 15);
        public ScoreBoard ScoreBoard => _scoreBoard ??= new ScoreBoard(Rules.TargetScore);
        public TrucHand CurrentHand => _currentHand;
        public INpcBrain NpcBrain => _npcBrain ??= CrearCerebroNpc();
        public NpcPersonality PersonalidadRivalActiva => _personalidadRivalActiva ?? NpcPersonality.ForDifficulty(_dificultadPorDefecto);
        public int NextOpeningSide => _nextOpeningSide;
        public int PlayerScore => ScoreBoard.PlayerScore;
        public int OpponentScore => ScoreBoard.OpponentScore;
        public bool EsperandoEleccionCarta => _esperandoEleccionCarta;
        public ScoreBoardView MarcadorGarbanzosView => _marcadorGarbanzosView;
        public BetButtonsView BotonesApuestasView => _botonesApuestasView;
        public TurnBannerView AnunciosPartidaView => _anunciosPartidaView;
        public MatchInfoPanelView PanelInfoPartidaView => _panelInfoPartidaView;

        private void OnEnable()
        {
            VincularReferenciasMano();
            if (!_modoGuionizadoExterno)
            {
                InicializarReyes();
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                ConfigurarBotonesPruebaEnEscena();
            }
#endif

            if (!Application.isPlaying && !_modoGuionizadoExterno && _manoJugador != null)
            {
                if (_manoJugador.transform.childCount == 0)
                {
                    RobarCartas();
                }
                else
                {
                    RefrescarCartasExistentesEnMano();
                }

                if (_cartasEnManoRival.Count == 0)
                {
                    RobarCartasRival();
                }
            }
        }

        private void OnDisable()
        {
            LimpiarAnimacionRoboRival();
            CancelarCorutinasPartida();
        }

        private void Awake()
        {
            VincularReferenciasMano();
            if (!_modoGuionizadoExterno)
            {
                InicializarReyes();
            }

            if (Application.isPlaying)
            {
                if (!_modoGuionizadoExterno)
                {
                    AplicarConfiguracionPartidaSiExiste(PartidaCartasLauncher.PendingSetup);
                }
                InicializarPartidaCore();
                VincularBotonesPruebaRuntime();
                DuelCompanionSession.Attach(this); // acompañante y partida para los objetos
            }
        }

        private void Start()
        {
            VincularReferenciasMano();
            if (!_modoGuionizadoExterno)
            {
                InicializarReyes();
            }

            if (Application.isPlaying)
            {
                if (_scoreBoard == null)
                {
                    if (!_modoGuionizadoExterno)
                    {
                        AplicarConfiguracionPartidaSiExiste(PartidaCartasLauncher.PendingSetup);
                    }
                    InicializarPartidaCore();
                }
                VincularBotonesPruebaRuntime();
                if (!_modoGuionizadoExterno)
                {
                    RobarCartas();
                }
            }
            else if (!_modoGuionizadoExterno && _manoJugador != null)
            {
                if (_manoJugador.transform.childCount == 0)
                {
                    RobarCartas();
                }
                else
                {
                    RefrescarCartasExistentesEnMano();
                }

                if (_cartasEnManoRival.Count == 0)
                {
                    RobarCartasRival();
                }
            }
        }

        /// <summary>
        /// Roba la mano del jugador con 3 cartas elegidas aleatoriamente de su baraja.
        /// </summary>
        [ContextMenu("Robar Mano Jugador (3 Cartas)")]
        public void RobarCartas()
        {
            RobarCartas(_cartasManoPorDefecto > 0 ? _cartasManoPorDefecto : CARTAS_MANO_POR_DEFECTO);
        }

        /// <summary>
        /// Roba la mano del jugador con <paramref name="i"/> cartas elegidas aleatoriamente
        /// de su baraja en lugar de las 3 cartas por defecto.
        /// </summary>
        /// <param name="i">Número de cartas a robar en lugar de 3.</param>
        [ContextMenu("Robar Mano Jugador (6 Cartas - Prueba)")]
        public void RobarSeisCartasPrueba()
        {
            RobarCartas(6);
        }

        /// <summary>
        /// Roba <paramref name="i"/> cartas elegidas aleatoriamente de la baraja del jugador
        /// en lugar de las 3 cartas por defecto, colocándolas en arco sin solapes.
        /// </summary>
        /// <param name="i">Número de cartas a robar.</param>
        public void RobarCartas(int i)
        {
            if (i <= 0) return;

            CancelarCorutinasPartida();
            VincularReferenciasMano();

            if (_barajaJugador == null || _manoJugador == null)
            {
                Debug.LogWarning("[PartidaCartasManager] Falta asignar BarajaJugador o ManoJugador.");
                return;
            }

            bool rebarajo = _esPrimeraManoPartida;

            if (Application.isPlaying && ScoreBoard.IsFinished)
            {
                rebarajo = true;
                _cartaApartadaParaSiguienteMano = null;
                ScoreBoard.Reset();
                _exodiaProgressPorBando[0] = 0;
                _exodiaProgressPorBando[1] = 0;
                _peonTrickWinsPorBando[0] = 0;
                _peonTrickWinsPorBando[1] = 0;
                _relojArenaRestantePorBando[0] = 0;
                _relojArenaRestantePorBando[1] = 0;
                _relojArenaBonoListoPorBando[0] = false;
                _relojArenaBonoListoPorBando[1] = false;
                _ultimoPaloManoAnteriorPorBando[0] = null;
                _ultimoPaloManoAnteriorPorBando[1] = null;
                _doraemonOfrecidoEnDuelo = false;
                _nextOpeningSide = ScoreBoard.Player;
                _modelosReyesJugador = null;
                _modelosReyesRival = null;
                OnScoreChanged?.Invoke(ScoreBoard);
            }

            LimpiarZonaJuegoCompleta();
            LimpiarManoJugador();

            if (_barajaJugador.RemainingCards < i)
            {
                rebarajo = true;
                _barajaJugador.InitializeDeck();
            }

            List<CardInteraction> cartasRobadas = new List<CardInteraction>(i);

            for (int c = 0; c < i; c++)
            {
                CardInteraction cartaRobada;
                CardData datosCarta;

                if (c == 0 && _cartaApartadaParaSiguienteMano != null && Application.isPlaying)
                {
                    // La carta apartada por un objeto (Trufa) vuelve en lugar de una de las robadas.
                    datosCarta = _cartaApartadaParaSiguienteMano;
                    _cartaApartadaParaSiguienteMano = null;
                    cartaRobada = CrearCartaEnManoJugador(datosCarta);
                }
                else
                {
                    if (_barajaJugador.RemainingCards == 0)
                    {
                        _barajaJugador.InitializeDeck();
                    }

                    _barajaJugador.DrawCard();

                    cartaRobada = _barajaJugador.LastDrawnCard;
                    datosCarta = _barajaJugador.LastDrawnData;
                }

                if (cartaRobada != null)
                {
                    ConfigurarCartaEspanyola(cartaRobada.gameObject, datosCarta);
                    cartasRobadas.Add(cartaRobada);
                }

                if (datosCarta != null)
                {
                    _cartasEnManoJugador.Add(datosCarta);
                }
            }

            if (Application.isPlaying)
            {
                ActualizarArcoMano(snapImmediately: false);

                // Colocar cada carta robada fuera de pantalla en la parte inferior izquierda
                // para que entre con una animación fluida hacia su posición en el arco.
                Vector3 posInicialAbajoIzquierda = new Vector3(-1360f, -360f, 0f);
                Quaternion rotInicial = Quaternion.Euler(0f, 0f, 25f);

                for (int c = 0; c < cartasRobadas.Count; c++)
                {
                    CardInteraction carta = cartasRobadas[c];
                    if (carta == null) continue;

                    carta.transform.localPosition = posInicialAbajoIzquierda;
                    carta.transform.localRotation = rotInicial;
                    carta.MovementDelay = c * 0.10f;

                    Transform visuals = carta.transform.Find("Visuals");
                    if (visuals != null)
                    {
                        visuals.localPosition = Vector3.zero;
                        visuals.localRotation = Quaternion.identity;
                    }
                }

                _esPrimeraManoPartida = false;
                IniciarAudioReparto(cartasRobadas.Count, rebarajo);
            }
            else
            {
                ActualizarArcoMano(snapImmediately: true);
            }

            RobarCartasRival(i);
            InicializarManoTrucActual();
        }

        /// <summary>
        /// Alias semántico de <see cref="RobarCartas()"/>: roba 3 cartas aleatorias para la mano del jugador.
        /// </summary>
        public void RobarManoJugador()
        {
            RobarCartas();
        }

        /// <summary>
        /// Alias semántico de <see cref="RobarCartas(int)"/>: roba <paramref name="i"/> cartas aleatorias en lugar de 3.
        /// </summary>
        public void RobarManoJugador(int i)
        {
            RobarCartas(i);
        }

        /// <summary>
        /// Limpia la mano actual, baraja el mazo del jugador aleatoriamente y roba 3 cartas.
        /// </summary>
        public void ReiniciarYRobarMano()
        {
            if (_barajaJugador != null)
            {
                _barajaJugador.InitializeDeck();
            }

            RobarCartas();
        }

        /// <summary>
        /// Limpia la mano actual, baraja el mazo del jugador aleatoriamente y roba <paramref name="i"/> cartas en lugar de 3.
        /// </summary>
        public void ReiniciarYRobarMano(int i)
        {
            if (_barajaJugador != null)
            {
                _barajaJugador.InitializeDeck();
            }

            RobarCartas(i);
        }

        /// <summary>
        /// Elimina todas las cartas actuales de la mano del jugador.
        /// </summary>
        [ContextMenu("Limpiar Mano Jugador")]
        public void LimpiarManoJugador()
        {
            _cartasEnManoJugador.Clear();

            if (_manoJugador != null)
            {
                _manoJugador.ClearHand();
            }
        }

        /// <summary>
        /// Roba la mano oculta del rival con 3 cartas elegidas aleatoriamente de su propia baraja.
        /// Las cartas no se instancian en pantalla hasta que el rival las juega.
        /// </summary>
        [ContextMenu("Robar Mano Rival (3 Cartas)")]
        public void RobarCartasRival()
        {
            RobarCartasRival(_cartasManoPorDefecto > 0 ? _cartasManoPorDefecto : CARTAS_MANO_POR_DEFECTO);
        }

        /// <summary>
        /// Roba la mano oculta del rival con <paramref name="i"/> cartas elegidas aleatoriamente
        /// de su propia baraja en lugar de 3. Las cartas no aparecen en pantalla hasta que las usa.
        /// </summary>
        /// <param name="i">Número de cartas que roba el rival en lugar de 3.</param>
        [ContextMenu("Robar Mano Rival (6 Cartas - Prueba)")]
        public void RobarSeisCartasRivalPrueba()
        {
            RobarCartasRival(6);
        }

        /// <summary>
        /// Resetea todas las cartas del rival: elimina las que haya jugado en <c>Centro_ZonaJuego</c>,
        /// cancela cualquier animación de robo en curso, vacía su mano actual y devuelve las 22 cartas a su mazo.
        /// </summary>
        [ContextMenu("Resetear Cartas Rival")]
        public void ResetearCartasRival()
        {
            VincularReferenciasMano();

            LimpiarAnimacionRoboRival();
            _cartasEnManoRival.Clear();

            if (_zonaJuegoCentral != null)
            {
                _zonaJuegoCentral.ClearRivalCards();
                SincronizarCartasEnZonaJuego();
            }

            if (_barajaRival != null)
            {
                _barajaRival.InitializeDeck();
            }
        }

        /// <summary>
        /// Roba <paramref name="i"/> cartas aleatorias del mazo independiente del rival y las guarda
        /// en su mano oculta. En modo de juego muestra <paramref name="i"/> cartas boca abajo que
        /// entran desde la zona central derecha y salen diagonalmente por el centro superior de la pantalla.
        /// Antes de robar, resetea las cartas del rival (las quita de la zona de juego y las devuelve a su mazo).
        /// </summary>
        /// <param name="i">Número de cartas a robar.</param>
        public void RobarCartasRival(int i)
        {
            if (i <= 0) return;

            ResetearCartasRival();

            if (_barajaRival == null)
            {
                Debug.LogWarning("[PartidaCartasManager] Falta asignar BarajaRival.");
                return;
            }

            for (int c = 0; c < i; c++)
            {
                if (_barajaRival.RemainingCards == 0)
                {
                    _barajaRival.InitializeDeck();
                }

                CardData datosCarta = _barajaRival.DrawCardData();
                if (datosCarta != null)
                {
                    _cartasEnManoRival.Add(datosCarta);
                }
            }

            if (Application.isPlaying && isActiveAndEnabled)
            {
                _corutinaAnimacionRoboRival = StartCoroutine(AnimarRoboCartasRivalCoroutine(i));
            }
        }

        private void LimpiarAnimacionRoboRival()
        {
            if (_corutinaAnimacionRoboRival != null)
            {
                StopCoroutine(_corutinaAnimacionRoboRival);
                _corutinaAnimacionRoboRival = null;
            }

            for (int i = _cartasAnimacionRoboRival.Count - 1; i >= 0; i--)
            {
                GameObject obj = _cartasAnimacionRoboRival[i];
                if (obj != null)
                {
                    obj.SetActive(false);
                    if (Application.isPlaying)
                        Destroy(obj);
                    else
                        DestroyImmediate(obj);
                }
            }

            _cartasAnimacionRoboRival.Clear();
        }

        private IEnumerator AnimarRoboCartasRivalCoroutine(int cantidad)
        {
            if (cantidad <= 0) yield break;

            Transform contenedorZona = (_manoJugador != null && _manoJugador.transform.parent != null)
                ? _manoJugador.transform.parent
                : (_zonaJuegoCentral != null ? _zonaJuegoCentral.transform.parent : transform);

            GameObject prefab = (_barajaRival != null && _barajaRival.CardPrefab != null)
                ? _barajaRival.CardPrefab
                : (_barajaJugador != null ? _barajaJugador.CardPrefab : null);

            if (contenedorZona == null || prefab == null) yield break;

            // Posición inicial fuera de pantalla en la zona central derecha de Zona_Juego
            Vector3 posInicio = new Vector3(880f, 0f, 0f);
            // Posición final fuera de pantalla en el centro superior de Zona_Juego
            Vector3 posFin = new Vector3(0f, 720f, 0f);

            Quaternion rotInicio = Quaternion.Euler(0f, 0f, 38f);
            Quaternion rotFin = Quaternion.Euler(0f, 0f, 12f);

            for (int c = 0; c < cantidad; c++)
            {
                GameObject cartaBocaAbajo = CrearCartaBocaAbajoRival(contenedorZona, prefab, c);
                if (cartaBocaAbajo != null)
                {
                    cartaBocaAbajo.transform.localPosition = posInicio;
                    cartaBocaAbajo.transform.localRotation = rotInicio;
                    _cartasAnimacionRoboRival.Add(cartaBocaAbajo);
                }
            }

            const float retrasoEntreCartas = 0.14f;
            const float duracionViajePorCarta = 0.65f;
            float duracionTotal = ((cantidad - 1) * retrasoEntreCartas) + duracionViajePorCarta;
            float tiempoTranscurrido = 0f;

            while (tiempoTranscurrido < duracionTotal)
            {
                tiempoTranscurrido += Mathf.Min(Time.deltaTime, 0.033f);

                for (int c = 0; c < _cartasAnimacionRoboRival.Count; c++)
                {
                    GameObject cartaObj = _cartasAnimacionRoboRival[c];
                    if (cartaObj == null) continue;

                    float tiempoCarta = tiempoTranscurrido - (c * retrasoEntreCartas);
                    float t = Mathf.Clamp01(tiempoCarta / duracionViajePorCarta);

                    cartaObj.transform.localPosition = Vector3.Lerp(posInicio, posFin, t);
                    cartaObj.transform.localRotation = Quaternion.Slerp(rotInicio, rotFin, t);
                }

                yield return null;
            }

            _corutinaAnimacionRoboRival = null;
            LimpiarAnimacionRoboRival();
        }

        private GameObject CrearCartaBocaAbajoRival(Transform parent, GameObject prefab, int index)
        {
            GameObject cartaObj = Instantiate(prefab, parent);
            cartaObj.name = $"Carta_RoboRival_BocaAbajo_{index + 1}";

            Vector3 escalaReferencia = ObtenerEscalaReyReferencia();
            Vector2 tamanyoReferencia = ObtenerTamanyoReyReferencia();

            if (cartaObj.TryGetComponent<RectTransform>(out var rootRect))
            {
                rootRect.anchorMin = new Vector2(0.5f, 0.5f);
                rootRect.anchorMax = new Vector2(0.5f, 0.5f);
                rootRect.pivot = new Vector2(0.5f, 0.5f);
                rootRect.sizeDelta = tamanyoReferencia;
                rootRect.localScale = escalaReferencia;
            }

            if (cartaObj.TryGetComponent<CardInteraction>(out var interaction))
            {
                interaction.SkipSpawnAnimation = true;
                interaction.UseHandLayoutPosition = false;
                interaction.IsDraggable = false;
                interaction.IsClickable = false;
                interaction.IsHoverable = false;
                interaction.enabled = false;
            }

            if (cartaObj.TryGetComponent<GraphicRaycaster>(out var raycaster))
            {
                raycaster.enabled = false;
            }

            if (cartaObj.TryGetComponent<CanvasGroup>(out var group))
            {
                group.alpha = 1f;
                group.blocksRaycasts = false;
            }

            if (cartaObj.TryGetComponent<Canvas>(out var cardCanvas))
            {
                cardCanvas.overrideSorting = true;
                cardCanvas.sortingOrder = 25 + index;
            }

            Sprite spriteReverso = ObtenerSpriteReverso();

            Transform visuals = cartaObj.transform.Find("Visuals");
            if (visuals != null)
            {
                visuals.localPosition = Vector3.zero;
                visuals.localRotation = Quaternion.identity;
                visuals.localScale = Vector3.one;

                Transform shadow = visuals.Find("Shadow");
                if (shadow != null)
                {
                    if (shadow.TryGetComponent<RectTransform>(out var shadowRect))
                        shadowRect.anchoredPosition = new Vector2(8f, -10f);
                    if (shadow.TryGetComponent<Image>(out var shadowImg))
                        shadowImg.color = new Color(0f, 0f, 0f, 0.55f);
                }

                Transform bg = visuals.Find("Background");
                if (bg != null && bg.TryGetComponent<Image>(out var bgImg))
                {
                    bgImg.color = Color.white;
                    bgImg.raycastTarget = false;
                }

                Transform illustration = visuals.Find("Illustration");
                if (illustration != null)
                {
                    if (illustration.TryGetComponent<RectTransform>(out var artRect))
                    {
                        artRect.sizeDelta = new Vector2(89f, 128f);
                        artRect.anchoredPosition = Vector2.zero;
                    }

                    if (illustration.TryGetComponent<Image>(out var artImg))
                    {
                        if (spriteReverso != null)
                            artImg.sprite = spriteReverso;
                        artImg.color = Color.white;
                        artImg.raycastTarget = false;
                    }
                }

                for (int i = 0; i < ElementosVisualesOcultos.Length; i++)
                {
                    Transform elem = visuals.Find(ElementosVisualesOcultos[i]);
                    if (elem != null)
                    {
                        elem.gameObject.SetActive(false);
                    }
                }

                Transform statsTrim = visuals.Find("StatsContainer");
                if (statsTrim != null) statsTrim.gameObject.SetActive(false);
                Transform statsSpace = visuals.Find("StatsContainer ");
                if (statsSpace != null) statsSpace.gameObject.SetActive(false);
            }

            return cartaObj;
        }

        private Sprite ObtenerSpriteReverso()
        {
#if UNITY_EDITOR
            if (_reversoCartaEspanyola == null)
            {
                _reversoCartaEspanyola = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Balatruc/Art/Cards/espanyola/reverso.png");
                if (_reversoCartaEspanyola == null)
                {
                    _reversoCartaEspanyola = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Imagenes_Cartas/espanyola/reverso.png");
                }
            }
#endif
            return _reversoCartaEspanyola;
        }

        /// <summary>
        /// Hace que el rival juegue una carta de su mano oculta hacia <c>Centro_ZonaJuego</c>.
        /// En modo de partida activa con <see cref="TrucHand"/>, utiliza la decisión de <see cref="INpcBrain"/>
        /// y valida la jugada contra las reglas de <see cref="TrucHand"/>.
        /// La carta aparece fuera de la vista por la parte superior, entra desde arriba y cae
        /// al revés (180°), girando al derecho cuando el jugador la sobrevuela si es la carta superior.
        /// </summary>
        [ContextMenu("Rival Juega Carta")]
        public void JugarCartaRival()
        {
            VincularReferenciasMano();

            if (_cartasEnManoRival == null || _cartasEnManoRival.Count == 0)
            {
                Debug.Log("[PartidaCartasManager] El rival no tiene cartas en la mano para jugar.");
                return;
            }

            if (_zonaJuegoCentral == null)
            {
                Debug.LogWarning("[PartidaCartasManager] Falta Centro_ZonaJuego (DropZone).");
                return;
            }

            if (_currentHand != null)
            {
                if (_currentHand.Phase == HandPhase.AwaitingBetResponse &&
                    (_currentHand.WaitingForEnvitResponse
                        ? _currentHand.EnvitResponder == ScoreBoard.Opponent
                        : _currentHand.Bets.Responder == ScoreBoard.Opponent))
                {
                    EjecutarRespuestaApuestaRival();
                    return;
                }

                if (_currentHand.Phase != HandPhase.AwaitingAction || _currentHand.Turn != ScoreBoard.Opponent)
                {
                    Debug.Log("[PartidaCartasManager] No es el turno del rival para jugar carta según TrucHand.");
                    return;
                }

                int indiceDecision = ElegirIndiceCartaRivalSegunTrucHand();
                JugarCartaRivalEnIndice(indiceDecision);
                return;
            }

            int indiceAleatorio = UnityEngine.Random.Range(0, _cartasEnManoRival.Count);
            InstanciarYColocarCartaRivalEnMesa(indiceAleatorio);
        }

        private int ElegirIndiceCartaRivalSegunTrucHand()
        {
            if (_currentHand == null)
            {
                return _cartasEnManoRival.Count > 0 ? UnityEngine.Random.Range(0, _cartasEnManoRival.Count) : -1;
            }

            CardModel cartaJugadorEnBaza = (_currentHand.CurrentTrucFirstSide == ScoreBoard.Player)
                ? _currentHand.CurrentTrucFirstCard
                : null;

            PlayerAction decision = NpcBrain.Decide(
                NpcDecisionContext.FromScoreBoard(_currentHand, ScoreBoard, cartaJugadorEnBaza));
            int maxCount = Mathf.Min(_cartasEnManoRival.Count, _currentHand.GetHand(ScoreBoard.Opponent).Count);
            if (maxCount <= 0) return -1;

            int indice = (decision != null && decision.Type == PlayerActionType.PlayCard)
                ? decision.Value
                : 0;

            return Mathf.Clamp(indice, 0, maxCount - 1);
        }

        private bool JugarCartaRivalEnIndice(int indiceCarta)
        {
            if (indiceCarta < 0 || indiceCarta >= _cartasEnManoRival.Count)
                return false;

            if (_currentHand != null)
            {
                int bazasAntes = _currentHand.TrucWinners.Count;
                IReadOnlyList<CardModel> manoRivalActual = _currentHand.GetHand(ScoreBoard.Opponent);
                if (indiceCarta < manoRivalActual.Count)
                {
                    ConfigurarEleccionIaParaCarta(manoRivalActual[indiceCarta]);
                }

                bool aplicada = _currentHand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, indiceCarta));
                if (!aplicada)
                {
                    Debug.LogWarning("[PartidaCartasManager] TrucHand rechazó la jugada del rival.");
                    return false;
                }

                InstanciarYColocarCartaRivalEnMesa(indiceCarta);
                ProcesarCambioEstadoMano(bazasAntes);
                return true;
            }

            InstanciarYColocarCartaRivalEnMesa(indiceCarta);
            return true;
        }

        private void InstanciarYColocarCartaRivalEnMesa(int indiceEnManoRival)
        {
            if (indiceEnManoRival < 0 || indiceEnManoRival >= _cartasEnManoRival.Count || _zonaJuegoCentral == null)
                return;

            GameObject prefab = _barajaRival != null && _barajaRival.CardPrefab != null
                ? _barajaRival.CardPrefab
                : (_barajaJugador != null ? _barajaJugador.CardPrefab : null);

            if (prefab == null)
            {
                Debug.LogWarning("[PartidaCartasManager] No se encontró el prefab de carta para el rival.");
                return;
            }

            CardData datosCarta = _cartasEnManoRival[indiceEnManoRival];
            _cartasEnManoRival.RemoveAt(indiceEnManoRival);

            GameObject nuevaCartaObj = Instantiate(prefab, _zonaJuegoCentral.transform);
            ConfigurarCartaEspanyola(nuevaCartaObj, datosCarta, ScoreBoard.Opponent);
            nuevaCartaObj.name = $"Carta_Rival_{datosCarta.cardName}";

            CardInteraction interaction = nuevaCartaObj.GetComponent<CardInteraction>();
            if (interaction != null)
            {
                // Posición inicial fuera de la vista por la parte superior (en espacio local de Centro_ZonaJuego)
                Vector3 posicionInicialArriba = new Vector3(0f, 900f, 0f);
                // Escala inicial equivalente a la mano (1.375 * 0.8 = 1.1) antes de caer al tablero
                Vector3 escalaInicialArriba = new Vector3(1.375f, 1.375f, 1f);

                _zonaJuegoCentral.PlaceRivalCard(interaction, posicionInicialArriba, escalaInicialArriba);
                if (Application.isPlaying)
                {
                    SfxPlayer.PlayTossCard(pitch: 0.94f, pitchJitter: 0.04f);
                }
            }
        }

        /// <summary>
        /// Actualiza los parámetros del arco de la mano del jugador según el número de cartas
        /// para garantizar que estén en arco y separadas sin solapes.
        /// </summary>
        public void ActualizarArcoMano(bool snapImmediately = false)
        {
            if (_manoJugador == null) return;

            _manoJugador.ForceUpdateLayout(false);

            int cantidadCartas = _manoJugador.CardCount;
            _manoJugador.layoutType = HandLayoutType.Arc;

            float anguloPorPaso = (_anguloSeparacionPorCarta > 12f || _anguloSeparacionPorCarta < 6f)
                ? 10f
                : _anguloSeparacionPorCarta;
            float radioBase = (_radioArcoMano < 1200f) ? 1300f : _radioArcoMano;

            float radioCalculado = radioBase;
            float anguloTotal = 0f;

            if (cantidadCartas > 1)
            {
                if (cantidadCartas <= 3)
                {
                    radioCalculado = radioBase;
                    anguloTotal = (cantidadCartas - 1) * anguloPorPaso;
                }
                else
                {
                    // Para 4 o más cartas (ej. 6 cartas), ajusta el ángulo y el radio del arco
                    // para mantener todas las cartas juntas en arco dentro del panel sin solapes.
                    float pasoAngularGrados = 5f;
                    anguloTotal = (cantidadCartas - 1) * pasoAngularGrados;
                    float pasoAngularRad = pasoAngularGrados * Mathf.Deg2Rad;
                    float separacionHorizontalDeseada = 214f;
                    radioCalculado = separacionHorizontalDeseada / Mathf.Sin(pasoAngularRad);
                }
            }

            _manoJugador.Radius = radioCalculado;
            _manoJugador.CenterOffset = new Vector3(0f, -radioCalculado, 0f);
            _manoJugador.ArcAngle = anguloTotal;
            _manoJugador.ForceUpdateLayout(snapImmediately);
        }

        /// <summary>
        /// Inicializa los componentes visuales de los 2 reyes pasivos del jugador
        /// y desactiva su física de mano para que permanezcan fijos a la izquierda.
        /// </summary>
        public void InicializarReyes()
        {
            ConfigurarReyPasivo(_reyEspadasRenderer, _reyEspadasData, 0);
            ConfigurarReyPasivo(_reyOrosRenderer, _reyOrosData, 1);

            if (_reyOrosRenderer != null && _reyOrosRenderer.transform.parent is RectTransform contenedorReyes)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(contenedorReyes);
            }
        }

        private void ConfigurarReyPasivo(CardRenderer reyRenderer, CardData reyData, int slotIndex = -1)
        {
            if (reyRenderer == null) return;

            reyRenderer.FullArtSize = new Vector2(89f, 128f);
            if (reyData != null)
            {
                reyRenderer.Initialize(reyData);
            }

            if (reyRenderer.GetComponent<CardTooltipTrigger>() == null)
            {
                reyRenderer.gameObject.AddComponent<CardTooltipTrigger>();
            }

            if (slotIndex >= 0)
            {
                KingCardClickTrigger clickTrigger = reyRenderer.GetComponent<KingCardClickTrigger>();
                if (clickTrigger == null)
                {
                    clickTrigger = reyRenderer.gameObject.AddComponent<KingCardClickTrigger>();
                }
                clickTrigger.Configure(slotIndex, AlPulsarReyJugador);
            }

            CardInteraction interaction = reyRenderer.GetComponent<CardInteraction>();
            if (interaction != null)
            {
                interaction.enabled = true;
                interaction.BaseSortingOrder = 5;
                interaction.HoverSortingOrder = 10;
                interaction.ConfigureAsPassiveHoverCard();
            }

            Canvas reyCanvas = reyRenderer.GetComponent<Canvas>();
            if (reyCanvas != null)
            {
                reyCanvas.overrideSorting = true;
                reyCanvas.sortingOrder = 5;
            }

            GraphicRaycaster raycaster = reyRenderer.GetComponent<GraphicRaycaster>();
            if (raycaster != null)
            {
                raycaster.enabled = true;
            }

            CanvasGroup group = reyRenderer.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 1f;
                group.blocksRaycasts = true;
            }

            reyRenderer.transform.localRotation = Quaternion.identity;
            reyRenderer.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

            Transform visuals = reyRenderer.transform.Find("Visuals");
            if (visuals != null)
            {
                visuals.localPosition = Vector3.zero;
                visuals.localRotation = Quaternion.identity;
                visuals.localScale = Vector3.one;

                Transform bg = visuals.Find("Background");
                if (bg != null && bg.TryGetComponent<Image>(out var bgImg))
                {
                    bgImg.raycastTarget = true;
                }

                Transform art = visuals.Find("Illustration");
                if (art != null)
                {
                    if (art.TryGetComponent<RectTransform>(out var artRect))
                    {
                        artRect.sizeDelta = new Vector2(89f, 128f);
                        artRect.anchoredPosition = Vector2.zero;
                    }
                    if (art.TryGetComponent<Image>(out var artImg))
                    {
                        artImg.raycastTarget = true;
                    }
                }

                for (int i = 0; i < ElementosVisualesOcultos.Length; i++)
                {
                    Transform elem = visuals.Find(ElementosVisualesOcultos[i]);
                    if (elem != null)
                    {
                        elem.gameObject.SetActive(false);
                    }
                }
            }
        }

        /// <summary>
        /// Muestra u oculta el rectángulo rojo placeholder del centro de la zona de juego.
        /// </summary>
        public void SetPlaceholderVisible(bool visible)
        {
            if (_placeholderCentro != null)
                _placeholderCentro.SetActive(visible);
        }

        /// <summary>
        /// Aplica la configuración de mazos y reyes de ambos participantes (usuario y rival).
        /// Si en alguno de los participantes no se especifican cartas (es null o está vacío),
        /// se usa automáticamente la baraja española (<see cref="_cartasBarajaEspanyola"/>).
        /// Si no se especifican reyes, se mantienen los reyes españoles por defecto.
        /// </summary>
        public void AplicarConfiguracionPartidaSiExiste(PartidaCartasSetup setup)
        {
            _personalidadRivalActiva = setup?.PersonalidadRival ?? NpcPersonality.ForDifficulty(_dificultadPorDefecto);
            _semillaIaActiva = setup?.SemillaIA;

            CardData reyEspadasDefault = _reyEspadasData;
            CardData reyOrosDefault = _reyOrosData;
            if (_reyEspadasPorDefecto == null) _reyEspadasPorDefecto = reyEspadasDefault;
            if (_reyOrosPorDefecto == null) _reyOrosPorDefecto = reyOrosDefault;

            // 1. Mazo y reyes del Jugador (primero setup explícito; si no especifica, mazo activo guardado en PlayerCardCollection; si no, baraja española)
            ParticipantDeckConfig mazoJugador = setup?.MazoJugador;
            if (mazoJugador == null || !mazoJugador.TieneCartasPersonalizadas || !mazoJugador.TieneReyesPersonalizados)
            {
                ParticipantDeckConfig mazoGuardado = Balatruc.Deck.PlayerCardCollection.GetActiveDeckConfig();
                if (mazoGuardado != null)
                {
                    mazoJugador = new ParticipantDeckConfig(
                        (mazoJugador != null && mazoJugador.TieneCartasPersonalizadas) ? mazoJugador.cartas : mazoGuardado.cartas,
                        (mazoJugador != null && mazoJugador.TieneReyesPersonalizados) ? mazoJugador.reyes : mazoGuardado.reyes);
                }
            }
            if (mazoJugador != null && mazoJugador.TieneCartasPersonalizadas)
            {
                if (_barajaJugador != null)
                {
                    _barajaJugador.SetStartingDeck(PintarMazoJugador(mazoJugador.cartas, setup?.CartasPintadasJugador), reinitialize: true);
                }
            }
            else if (_barajaJugador != null && _cartasBarajaEspanyola != null && _cartasBarajaEspanyola.Count > 0)
            {
                _barajaJugador.SetStartingDeck(PintarMazoJugador(_cartasBarajaEspanyola, setup?.CartasPintadasJugador), reinitialize: true);
            }

            if (mazoJugador != null && mazoJugador.TieneReyesPersonalizados)
            {
                int slot = 0;
                for (int i = 0; i < mazoJugador.reyes.Count && slot < 2; i++)
                {
                    if (mazoJugador.reyes[i] != null)
                    {
                        CambiarRey(slot, mazoJugador.reyes[i]);
                        slot++;
                    }
                }
            }

            // 2. Mazo y reyes del Rival (fallback a baraja española si no se especifica)
            ParticipantDeckConfig mazoRival = setup?.MazoRival;
            if (mazoRival != null && mazoRival.TieneCartasPersonalizadas)
            {
                if (_barajaRival != null)
                {
                    _barajaRival.SetStartingDeck(mazoRival.cartas, reinitialize: true);
                }
            }
            else if (_barajaRival != null && _cartasBarajaEspanyola != null && _cartasBarajaEspanyola.Count > 0)
            {
                _barajaRival.SetStartingDeck(_cartasBarajaEspanyola, reinitialize: true);
            }

            _reyesRivalData.Clear();
            if (mazoRival != null && mazoRival.TieneReyesPersonalizados)
            {
                for (int i = 0; i < mazoRival.reyes.Count; i++)
                {
                    if (mazoRival.reyes[i] != null)
                    {
                        _reyesRivalData.Add(mazoRival.reyes[i]);
                    }
                }
            }
            else
            {
                if (reyEspadasDefault != null) _reyesRivalData.Add(reyEspadasDefault);
                if (reyOrosDefault != null) _reyesRivalData.Add(reyOrosDefault);
            }

            _modelosReyesJugador = null;
            _modelosReyesRival = null;
        }

        /// <summary>
        /// Asigna una nueva baraja al jugador en tiempo de ejecución (si es null o vacía usa la baraja española).
        /// </summary>
        public void ConfigurarBarajaJugador(IEnumerable<CardData> nuevasCartas)
        {
            List<CardData> lista = new List<CardData>();
            if (nuevasCartas != null)
            {
                foreach (var c in nuevasCartas)
                {
                    if (c != null) lista.Add(c);
                }
            }

            if (lista.Count == 0 && _cartasBarajaEspanyola != null)
            {
                lista.AddRange(_cartasBarajaEspanyola);
            }

            if (_barajaJugador != null)
            {
                _barajaJugador.SetStartingDeck(lista, reinitialize: true);
            }
        }

        /// <summary>
        /// Asigna una nueva baraja al rival en tiempo de ejecución (si es null o vacía usa la baraja española).
        /// </summary>
        public void ConfigurarBarajaRival(IEnumerable<CardData> nuevasCartas)
        {
            List<CardData> lista = new List<CardData>();
            if (nuevasCartas != null)
            {
                foreach (var c in nuevasCartas)
                {
                    if (c != null) lista.Add(c);
                }
            }

            if (lista.Count == 0 && _cartasBarajaEspanyola != null)
            {
                lista.AddRange(_cartasBarajaEspanyola);
            }

            if (_barajaRival != null)
            {
                _barajaRival.SetStartingDeck(lista, reinitialize: true);
            }
        }

        /// <summary>
        /// Cambia uno de los reyes activos del jugador.
        /// </summary>
        public void CambiarRey(int slotIndex, CardData nuevoRey)
        {
            if (slotIndex == 0)
            {
                _reyEspadasData = nuevoRey;
                ConfigurarReyPasivo(_reyEspadasRenderer, nuevoRey, 0);
            }
            else if (slotIndex == 1)
            {
                _reyOrosData = nuevoRey;
                ConfigurarReyPasivo(_reyOrosRenderer, nuevoRey, 1);
            }

            _modelosReyesJugador = null;
            if (_currentHand != null && _currentHand.Context != null)
            {
                _currentHand.Context.SetActiveKings(ScoreBoard.Player, ObtenerModelosReyesJugador());
                ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
            }
        }

        private List<CardModel> ObtenerModelosReyesJugador()
        {
            if (_modelosReyesJugador == null)
            {
                _modelosReyesJugador = new List<CardModel>(2);
                AgregarModeloReySiExiste(_modelosReyesJugador, _reyEspadasData);
                AgregarModeloReySiExiste(_modelosReyesJugador, _reyOrosData);
                for (int i = 0; i < _modelosReyesJugador.Count; i++)
                {
                    if (_modelosReyesJugador[i]?.Modifier is DoraemonPocketModifier doraemon)
                    {
                        doraemon.AutoTriggerProtectOnFirstTrick = false;
                    }
                }
            }

            return _modelosReyesJugador;
        }

        private List<CardModel> ObtenerModelosReyesRival()
        {
            if (_modelosReyesRival == null)
            {
                _modelosReyesRival = new List<CardModel>(_reyesRivalData != null ? _reyesRivalData.Count : 0);
                if (_reyesRivalData != null)
                {
                    for (int i = 0; i < _reyesRivalData.Count; i++)
                    {
                        AgregarModeloReySiExiste(_modelosReyesRival, _reyesRivalData[i]);
                    }
                }
            }

            return _modelosReyesRival;
        }

        private static void AgregarModeloReySiExiste(List<CardModel> destino, CardData reyData)
        {
            if (reyData != null && TryConvertirCardDataAModelo(reyData, out CardModel model) && model != null)
            {
                destino.Add(model);
            }
        }

        private static void EvaluarReyesAlInicioDeMano(
            IReadOnlyList<CardModel> reyes,
            IReadOnlyList<CardModel> mano,
            int side,
            TrucContext context)
        {
            if (reyes == null || context == null || context.IsKingDisabled(side))
                return;

            for (int i = 0; i < reyes.Count; i++)
            {
                if (reyes[i]?.Modifier is TragaperrasModifier tragaperras)
                {
                    tragaperras.EvaluateHandAndGrantBonus(mano, side, context);
                }
            }
        }

        private static void PrepararCartasAlInicioDeMano(IReadOnlyList<CardModel> mano)
        {
            if (mano == null) return;

            for (int i = 0; i < mano.Count; i++)
            {
                if (mano[i]?.Modifier is CamaleonSuitModifier camaleon && !camaleon.CopiedSuit.HasValue)
                {
                    CardModel bestAlly = null;
                    for (int j = 0; j < mano.Count; j++)
                    {
                        if (j == i || mano[j] == null || !mano[j].HasSuit || !mano[j].CountsForEnvit) continue;
                        if (bestAlly == null || mano[j].EnvitValue > bestAlly.EnvitValue)
                        {
                            bestAlly = mano[j];
                        }
                    }

                    if (bestAlly != null)
                    {
                        camaleon.CopySuitFrom(bestAlly);
                    }
                }
            }
        }

        private void NotificarReyesFinDeMano(int winnerSide)
        {
            NotificarJenga(ObtenerModelosReyesJugador(), winnerSide == ScoreBoard.Player);
            NotificarJenga(ObtenerModelosReyesRival(), winnerSide == ScoreBoard.Opponent);
        }

        private static void NotificarJenga(IReadOnlyList<CardModel> reyes, bool wonHand)
        {
            if (reyes == null) return;
            for (int i = 0; i < reyes.Count; i++)
            {
                if (reyes[i]?.Modifier is JengaTowerModifier jenga)
                {
                    if (wonHand) jenga.OnHandWon();
                    else jenga.OnHandLost();
                }
            }
        }

        private bool IntentarRescateReyesJugador()
        {
            if (_currentHand?.Context != null && _currentHand.Context.IsKingDisabled(ScoreBoard.Player))
                return false;

            List<CardModel> reyes = ObtenerModelosReyesJugador();
            for (int i = 0; i < reyes.Count; i++)
            {
                if (reyes[i]?.Modifier is SubaruNatsukiModifier subaru && subaru.TryReturnByDeath(ScoreBoard))
                {
                    ConsumirYReemplazarReySubaruEnCombate(reyes[i]);
                    return true;
                }
                if (reyes[i]?.Modifier is SonicRingModifier sonic && sonic.TryRescue(ScoreBoard))
                    return true;
            }

            return false;
        }

        private void ConsumirYReemplazarReySubaruEnCombate(CardModel subaruModel)
        {
            int slotIndex = EncontrarSlotReyJugadorPorId(SubaruNatsukiModifier.CardId);
            CardData reemplazo = Balatruc.Deck.PlayerCardCollection.ConsumeActiveKingAndReplace(
                SubaruNatsukiModifier.CardId,
                slotIndex);

            if (reemplazo == null)
            {
                reemplazo = ObtenerReyClasicoReemplazo(slotIndex);
            }

            if (slotIndex == 0)
            {
                _reyEspadasData = reemplazo;
                if (_reyEspadasRenderer != null)
                {
                    _reyEspadasRenderer.gameObject.SetActive(reemplazo != null);
                    if (reemplazo != null) ConfigurarReyPasivo(_reyEspadasRenderer, reemplazo, 0);
                }
            }
            else if (slotIndex == 1)
            {
                _reyOrosData = reemplazo;
                if (_reyOrosRenderer != null)
                {
                    _reyOrosRenderer.gameObject.SetActive(reemplazo != null);
                    if (reemplazo != null) ConfigurarReyPasivo(_reyOrosRenderer, reemplazo, 1);
                }
            }

            // Reemplazar solo la entrada de Subaru en _modelosReyesJugador sin reiniciar el estado del otro rey
            if (_modelosReyesJugador != null)
            {
                int modelIdx = _modelosReyesJugador.IndexOf(subaruModel);
                CardModel nuevoModelo = null;
                if (reemplazo != null && TryConvertirCardDataAModelo(reemplazo, out CardModel parsed) && parsed != null)
                {
                    if (parsed.Modifier is DoraemonPocketModifier doraemon)
                    {
                        doraemon.AutoTriggerProtectOnFirstTrick = false;
                    }
                    nuevoModelo = parsed;
                }

                if (modelIdx >= 0)
                {
                    if (nuevoModelo != null)
                        _modelosReyesJugador[modelIdx] = nuevoModelo;
                    else
                        _modelosReyesJugador.RemoveAt(modelIdx);
                }
                else if (nuevoModelo != null)
                {
                    _modelosReyesJugador.Add(nuevoModelo);
                }
            }

            if (_currentHand?.Context != null)
            {
                _currentHand.Context.SetActiveKings(ScoreBoard.Player, ObtenerModelosReyesJugador());
            }

            Debug.Log($"[PartidaCartas] Subaru Natsuki activó Retorno por la Muerte (14-14) y desapareció del mazo. Reemplazo: {(reemplazo != null ? reemplazo.cardName : "ninguno")}.");
        }

        private int EncontrarSlotReyJugadorPorId(string cardId)
        {
            if (EsReyConId(_reyEspadasData, cardId)) return 0;
            if (EsReyConId(_reyOrosData, cardId)) return 1;
            return -1;
        }

        private static bool EsReyConId(CardData data, string cardId)
        {
            if (data == null || string.IsNullOrEmpty(cardId)) return false;
            return string.Equals(data.id, cardId, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(data.name, cardId, StringComparison.OrdinalIgnoreCase);
        }

        private CardData ObtenerReyClasicoReemplazo(int slotIndex)
        {
            var catalog = Balatruc.Deck.CardDataCatalog.Instance;
            if (catalog != null && catalog.DefaultActiveKings != null && catalog.DefaultActiveKings.Count > 0)
            {
                CardData otherSlot = slotIndex == 0 ? _reyOrosData : _reyEspadasData;
                string otherKey = Balatruc.Deck.CardDataCatalog.GetCardKey(otherSlot);

                if (slotIndex >= 0 && slotIndex < catalog.DefaultActiveKings.Count && catalog.DefaultActiveKings[slotIndex] != null)
                {
                    string key = Balatruc.Deck.CardDataCatalog.GetCardKey(catalog.DefaultActiveKings[slotIndex]);
                    if (!string.Equals(key, otherKey, StringComparison.OrdinalIgnoreCase))
                        return catalog.DefaultActiveKings[slotIndex];
                }

                for (int i = 0; i < catalog.DefaultActiveKings.Count; i++)
                {
                    CardData candidate = catalog.DefaultActiveKings[i];
                    if (candidate == null) continue;
                    string key = Balatruc.Deck.CardDataCatalog.GetCardKey(candidate);
                    if (!string.Equals(key, otherKey, StringComparison.OrdinalIgnoreCase))
                        return candidate;
                }

                return catalog.DefaultActiveKings[0];
            }

            return slotIndex == 1
                ? (_reyOrosPorDefecto != null ? _reyOrosPorDefecto : _reyEspadasPorDefecto)
                : (_reyEspadasPorDefecto != null ? _reyEspadasPorDefecto : _reyOrosPorDefecto);
        }

        private void VincularReferenciasMano()
        {
#if UNITY_EDITOR
            if (_reversoCartaEspanyola == null)
            {
                _reversoCartaEspanyola = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Balatruc/Art/Cards/espanyola/reverso.png");
                if (_reversoCartaEspanyola == null)
                {
                    _reversoCartaEspanyola = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Imagenes_Cartas/espanyola/reverso.png");
                }
            }
            if (_spriteCigro == null)
            {
                _spriteCigro = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Balatruc/Art/Partida/cigro.png");
            }
#endif
            if (_manoJugador == null)
            {
                GameObject manoObj = GameObject.Find("Mano_Jugador");
                if (manoObj != null)
                {
                    _manoJugador = manoObj.GetComponent<HandManager>();
                }
            }

            if (_manoJugador != null && _manoJugador.TryGetComponent<RectTransform>(out var manoRect))
            {
                manoRect.anchorMin = new Vector2(0.5f, 0f);
                manoRect.anchorMax = new Vector2(0.5f, 0f);
                manoRect.pivot = new Vector2(0.5f, 0.5f);
                manoRect.anchoredPosition = new Vector2(0f, 210f);
                manoRect.sizeDelta = new Vector2(800f, 300f);
                manoRect.localScale = Vector3.one;
            }

            if (_barajaJugador != null && _manoJugador != null)
            {
                _barajaJugador.HandManager = _manoJugador;
            }

            if (_placeholderCentro == null && _manoJugador != null && _manoJugador.transform.parent != null)
            {
                Transform centroTrans = _manoJugador.transform.parent.Find("Centro_ZonaJuego");
                if (centroTrans == null)
                    centroTrans = _manoJugador.transform.parent.Find("Placeholder_Centro_ZonaJuego");
                if (centroTrans != null)
                    _placeholderCentro = centroTrans.gameObject;
            }

            if (_placeholderCentro != null)
            {
                if (_zonaJuegoCentral == null)
                    _zonaJuegoCentral = _placeholderCentro.GetComponent<DropZone>();
                if (_zonaJuegoCentral == null)
                    _zonaJuegoCentral = _placeholderCentro.AddComponent<DropZone>();

                _zonaJuegoCentral.DroppedCardScale = new Vector3(1.1f, 1.1f, 1f);
                _zonaJuegoCentral.CustomDropValidator = ValidarSoltarCartaJugador;
                if (_zonaJuegoCentral.OnCardDropped == null)
                    _zonaJuegoCentral.OnCardDropped = new UnityEngine.Events.UnityEvent<CardInteraction>();
                _zonaJuegoCentral.OnCardDropped.RemoveListener(AlSoltarCartaEnZonaJuego);
                _zonaJuegoCentral.OnCardDropped.AddListener(AlSoltarCartaEnZonaJuego);
            }

            if (_manoJugador != null && _manoJugador.transform.parent != null)
            {
                Transform zonaJuego = _manoJugador.transform.parent;
                Transform contenedorBotones = zonaJuego.Find("Contenedor_Botones_Prueba");
                if (contenedorBotones != null)
                {
                    if (_botonPruebaRobarPorDefecto == null)
                    {
                        Transform btn3 = contenedorBotones.Find("Boton_Prueba_RobarMano");
                        if (btn3 != null) _botonPruebaRobarPorDefecto = btn3.GetComponent<Button>();
                    }

                    if (_botonPruebaRobarSeis == null)
                    {
                        Transform btn6 = contenedorBotones.Find("Boton_Prueba_Robar6Cartas");
                        if (btn6 != null) _botonPruebaRobarSeis = btn6.GetComponent<Button>();
                    }

                    if (_botonPruebaRivalJugarCarta == null)
                    {
                        Transform btnRival = contenedorBotones.Find("Boton_Prueba_RivalJugarCarta");
                        if (btnRival != null) _botonPruebaRivalJugarCarta = btnRival.GetComponent<Button>();
                    }

                    // De normal la barra superior de botones de prueba permanece oculta y desactivada
                    if (contenedorBotones.gameObject.activeSelf != _mostrarBotonesPrueba)
                    {
                        contenedorBotones.gameObject.SetActive(_mostrarBotonesPrueba);
                    }
                }

                ConfigurarElementosHudEnEscena(zonaJuego);
            }
        }

        [ContextMenu("Crear/Actualizar HUD de Partida (Marcador, Apuestas y Anuncios)")]
        public void ConfigurarElementosHudEnEscena()
        {
            if (_manoJugador != null && _manoJugador.transform.parent != null)
            {
                ConfigurarElementosHudEnEscena(_manoJugador.transform.parent);
            }
        }

        private void ConfigurarElementosHudEnEscena(Transform zonaJuego)
        {
            if (zonaJuego == null) return;

            // 1. Rectángulo azul (izquierda de Zona_Juego): Marcador de puntuación con garbanzos (ScoreBoardView)
            Transform marcadorTrans = zonaJuego.Find("Marcador_Puntuacion_Garbanzos");
            GameObject marcadorObj;
            if (marcadorTrans == null)
            {
                marcadorObj = new GameObject("Marcador_Puntuacion_Garbanzos", typeof(RectTransform), typeof(ScoreBoardView));
                marcadorObj.transform.SetParent(zonaJuego, false);
            }
            else
            {
                marcadorObj = marcadorTrans.gameObject;
            }

            RectTransform rtMarcador = marcadorObj.GetComponent<RectTransform>();
            rtMarcador.anchorMin = new Vector2(0f, 0.5f);
            rtMarcador.anchorMax = new Vector2(0f, 0.5f);
            rtMarcador.pivot = new Vector2(0.5f, 0.5f);
            rtMarcador.anchoredPosition = new Vector2(145f, 0f);
            rtMarcador.sizeDelta = new Vector2(210f, 960f);
            rtMarcador.localScale = Vector3.one;

            _marcadorGarbanzosView = marcadorObj.GetComponent<ScoreBoardView>();
            if (_marcadorGarbanzosView == null)
                _marcadorGarbanzosView = marcadorObj.AddComponent<ScoreBoardView>();
            if (_spriteCigro != null && _marcadorGarbanzosView.SpriteCigro == null)
                _marcadorGarbanzosView.SpriteCigro = _spriteCigro;
            _marcadorGarbanzosView.AsegurarEstructuraVisual();

            // 2. Rectángulo blanco (esquina inferior derecha): Botones de Trucar, Envit (+ valor de envit debajo) y M'en vaig
            Transform botonesTrans = zonaJuego.Find("Panel_Botones_Apuestas");
            GameObject botonesObj;
            if (botonesTrans == null)
            {
                botonesObj = new GameObject("Panel_Botones_Apuestas", typeof(RectTransform), typeof(BetButtonsView));
                botonesObj.transform.SetParent(zonaJuego, false);
            }
            else
            {
                botonesObj = botonesTrans.gameObject;
            }

            RectTransform rtBotones = botonesObj.GetComponent<RectTransform>();
            rtBotones.anchorMin = new Vector2(1f, 0f);
            rtBotones.anchorMax = new Vector2(1f, 0f);
            rtBotones.pivot = new Vector2(0.5f, 0.5f);
            rtBotones.anchoredPosition = new Vector2(-155f, 220f);
            rtBotones.sizeDelta = new Vector2(250f, 380f);
            rtBotones.localScale = Vector3.one;

            _botonesApuestasView = botonesObj.GetComponent<BetButtonsView>();
            if (_botonesApuestasView == null)
                _botonesApuestasView = botonesObj.AddComponent<BetButtonsView>();
            _botonesApuestasView.AsegurarEstructuraVisual();

            _botonesApuestasView.OnTrucarClicked -= AlPulsarBotonTrucar;
            _botonesApuestasView.OnTrucarClicked += AlPulsarBotonTrucar;
            _botonesApuestasView.OnEnvitClicked -= AlPulsarBotonEnvit;
            _botonesApuestasView.OnEnvitClicked += AlPulsarBotonEnvit;
            _botonesApuestasView.OnMenVaigClicked -= AlPulsarBotonMenVaig;
            _botonesApuestasView.OnMenVaigClicked += AlPulsarBotonMenVaig;
            _botonesApuestasView.OnAceptarClicked -= AlPulsarBotonAceptar;
            _botonesApuestasView.OnAceptarClicked += AlPulsarBotonAceptar;
            _botonesApuestasView.OnRechazarClicked -= AlPulsarBotonRechazar;
            _botonesApuestasView.OnRechazarClicked += AlPulsarBotonRechazar;

            // 2b. Esquina superior derecha (encima de los botones de apuesta): Panel de bazas, puntos en juego y acciones del rival
            Transform infoTrans = zonaJuego.Find("Panel_Info_Partida");
            GameObject infoObj;
            if (infoTrans == null)
            {
                infoObj = new GameObject("Panel_Info_Partida", typeof(RectTransform), typeof(MatchInfoPanelView));
                infoObj.transform.SetParent(zonaJuego, false);
            }
            else
            {
                infoObj = infoTrans.gameObject;
            }

            RectTransform rtInfo = infoObj.GetComponent<RectTransform>();
            rtInfo.anchorMin = new Vector2(1f, 1f);
            rtInfo.anchorMax = new Vector2(1f, 1f);
            rtInfo.pivot = new Vector2(1f, 1f);
            rtInfo.anchoredPosition = new Vector2(-30f, -28f);
            rtInfo.sizeDelta = new Vector2(360f, 600f);
            rtInfo.localScale = Vector3.one;

            _panelInfoPartidaView = infoObj.GetComponent<MatchInfoPanelView>();
            if (_panelInfoPartidaView == null)
                _panelInfoPartidaView = infoObj.AddComponent<MatchInfoPanelView>();
            _panelInfoPartidaView.AsegurarEstructuraVisual();
            _panelInfoPartidaView.ActualizarDesdeMano(_currentHand);

            // 3. Rectángulos morado (turno), verde (ganador baza/mano/partida) y amarillo (puntuación final mano)
            // Cuelgan del Canvas raíz a pantalla completa (no de Zona_Juego) para centrar los mensajes en toda la pantalla.
            Canvas rootCanvas = zonaJuego.GetComponentInParent<Canvas>()?.rootCanvas;
            Transform padreAnuncios = rootCanvas != null
                ? rootCanvas.transform
                : (zonaJuego.parent != null ? zonaJuego.parent : zonaJuego);

            GameObject anunciosObj = _anunciosPartidaView != null ? _anunciosPartidaView.gameObject : null;
            if (anunciosObj == null)
            {
                Transform anunciosTrans = padreAnuncios.Find("Contenedor_Anuncios_Partida")
                    ?? zonaJuego.Find("Contenedor_Anuncios_Partida");
                if (anunciosTrans == null)
                {
                    anunciosObj = new GameObject("Contenedor_Anuncios_Partida", typeof(RectTransform), typeof(TurnBannerView));
                    anunciosObj.transform.SetParent(padreAnuncios, false);
                }
                else
                {
                    anunciosObj = anunciosTrans.gameObject;
                }
            }

            if (anunciosObj.transform.parent != padreAnuncios)
            {
                anunciosObj.transform.SetParent(padreAnuncios, false);
            }

            RectTransform rtAnuncios = anunciosObj.GetComponent<RectTransform>();
            rtAnuncios.anchorMin = Vector2.zero;
            rtAnuncios.anchorMax = Vector2.one;
            rtAnuncios.pivot = new Vector2(0.5f, 0.5f);
            rtAnuncios.anchoredPosition = Vector2.zero;
            rtAnuncios.offsetMin = Vector2.zero;
            rtAnuncios.offsetMax = Vector2.zero;
            rtAnuncios.localScale = Vector3.one;
            anunciosObj.transform.SetAsLastSibling();

            _anunciosPartidaView = anunciosObj.GetComponent<TurnBannerView>();
            if (_anunciosPartidaView == null)
                _anunciosPartidaView = anunciosObj.AddComponent<TurnBannerView>();
            _anunciosPartidaView.AsegurarAnclajePantallaCompleta();
            _anunciosPartidaView.AsegurarEstructuraVisual();
        }

        private void AlPulsarBotonTrucar()
        {
            CantarTrucJugador();
        }

        private void AlPulsarBotonEnvit()
        {
            if (_currentHand == null) return;
            if (_currentHand.Phase == HandPhase.AwaitingBetResponse &&
                _currentHand.WaitingForEnvitResponse &&
                _currentHand.EnvitResponder == ScoreBoard.Player)
            {
                SubirTorneJugador();
            }
            else
            {
                CantarEnvitJugador();
            }
        }

        private void AlPulsarBotonMenVaig()
        {
            RetirarseManoJugador();
        }

        private void AlPulsarBotonAceptar()
        {
            AceptarApuestaJugador();
        }

        private void AlPulsarBotonRechazar()
        {
            if (_currentHand != null && _currentHand.WaitingForEnvitResponse)
            {
                _envitDescartadoEnManoActual = true;
            }
            RechazarApuestaJugador();
        }

        private bool ValidarSoltarCartaJugador(CardInteraction carta)
        {
            if (carta == null || carta.IsUpsideDownInZone)
                return false;

            if (_esperandoEleccionCarta || ConfirmDialog.IsOpen)
                return false;

            if (_currentHand == null)
                return true;

            if (ScoreBoard.IsFinished)
                return false;

            if (_currentHand.Phase != HandPhase.AwaitingAction || _currentHand.Turn != ScoreBoard.Player)
                return false;

            CardRenderer renderer = carta.GetComponent<CardRenderer>();
            CardData datos = renderer != null ? renderer.Data : null;
            if (datos == null)
                return false;

            if (FiltroCartaJugadorPermitida != null && !FiltroCartaJugadorPermitida(datos))
                return false;

            int indiceEnMano = _cartasEnManoJugador.IndexOf(datos);
            return indiceEnMano >= 0 && indiceEnMano < _currentHand.GetHand(ScoreBoard.Player).Count;
        }

        private void AlSoltarCartaEnZonaJuego(CardInteraction carta)
        {
            if (carta == null) return;

            CardRenderer renderer = carta.GetComponent<CardRenderer>();
            CardData datos = renderer != null ? renderer.Data : null;

            bool esCartaJugador = !carta.IsUpsideDownInZone;
            int indiceJugado = (esCartaJugador && datos != null) ? _cartasEnManoJugador.IndexOf(datos) : -1;

            if (datos != null)
            {
                if (esCartaJugador && indiceJugado >= 0)
                {
                    _cartasEnManoJugador.RemoveAt(indiceJugado);
                }
                else if (esCartaJugador)
                {
                    _cartasEnManoJugador.Remove(datos);
                }

                if (!_cartasEnZonaJuego.Contains(datos))
                {
                    _cartasEnZonaJuego.Add(datos);
                }

                if (esCartaJugador)
                {
                    carta.gameObject.name = $"Carta_ZonaJuego_{datos.cardName}";
                }
            }

            ActualizarArcoMano(snapImmediately: false);

            if (esCartaJugador && _currentHand != null && indiceJugado >= 0)
            {
                if (_anunciosPartidaView != null)
                {
                    _anunciosPartidaView.OcultarAvisoTurnoJugador();
                }

                int bazasAntes = _currentHand.TrucWinners.Count;
                IReadOnlyList<CardModel> manoLogicaActual = _currentHand.GetHand(ScoreBoard.Player);
                CardModel cartaModeloJugada = indiceJugado < manoLogicaActual.Count ? manoLogicaActual[indiceJugado] : null;

                if (Application.isPlaying &&
                    !_modoGuionizadoExterno &&
                    IntentarAbrirEleccionAlJugar(cartaModeloJugada, indiceJugado, bazasAntes))
                {
                    SfxPlayer.PlayTossCard(pitch: 1.02f, pitchJitter: 0.04f);
                    return;
                }

                AplicarJugadaCartaJugadorEnTrucHand(indiceJugado, cartaModeloJugada, bazasAntes, reproducirSfx: true);
            }
            else if (Application.isPlaying && esCartaJugador && _currentHand == null)
            {
                SfxPlayer.PlayTossCard(pitch: 1.02f, pitchJitter: 0.04f);
            }
        }

        private void AplicarJugadaCartaJugadorEnTrucHand(int indiceJugado, CardModel cartaModeloJugada, int bazasAntes, bool reproducirSfx)
        {
            if (_currentHand == null) return;

            PlayerAction accionCarta = PlayerAction.PlayCard(ScoreBoard.Player, indiceJugado);
            if (_currentHand.TryApply(accionCarta))
            {
                if (reproducirSfx && Application.isPlaying)
                {
                    SfxPlayer.PlayTossCard(pitch: 1.02f, pitchJitter: 0.04f);
                }
                if (cartaModeloJugada != null)
                {
                    NpcBrain.ObserveCardPlayed(ScoreBoard.Player, cartaModeloJugada);
                }
                ProcesarCambioEstadoMano(bazasAntes);
                OnPlayerActionApplied?.Invoke(accionCarta);
            }
        }

        private void SincronizarCartasEnZonaJuego()
        {
            _cartasEnZonaJuego.Clear();
            if (_zonaJuegoCentral == null) return;

            var dropped = _zonaJuegoCentral.DroppedCards;
            for (int i = 0; i < dropped.Count; i++)
            {
                var card = dropped[i];
                if (card == null) continue;
                var renderer = card.GetComponent<CardRenderer>();
                if (renderer != null && renderer.Data != null)
                {
                    _cartasEnZonaJuego.Add(renderer.Data);
                }
            }
        }

        private void VincularBotonesPruebaRuntime()
        {
            if (_botonPruebaRobarPorDefecto != null)
            {
                for (int i = 0; i < _botonPruebaRobarPorDefecto.onClick.GetPersistentEventCount(); i++)
                {
                    _botonPruebaRobarPorDefecto.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
                }
                _botonPruebaRobarPorDefecto.onClick.RemoveAllListeners();
                _botonPruebaRobarPorDefecto.onClick.AddListener(RobarCartas);
            }

            if (_botonPruebaRobarSeis != null)
            {
                for (int i = 0; i < _botonPruebaRobarSeis.onClick.GetPersistentEventCount(); i++)
                {
                    _botonPruebaRobarSeis.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
                }
                _botonPruebaRobarSeis.onClick.RemoveAllListeners();
                _botonPruebaRobarSeis.onClick.AddListener(() => RobarCartas(6));
            }

            if (_botonPruebaRivalJugarCarta != null)
            {
                for (int i = 0; i < _botonPruebaRivalJugarCarta.onClick.GetPersistentEventCount(); i++)
                {
                    _botonPruebaRivalJugarCarta.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
                }
                _botonPruebaRivalJugarCarta.onClick.RemoveAllListeners();
                _botonPruebaRivalJugarCarta.onClick.AddListener(JugarCartaRival);
            }
        }

        private void RefrescarCartasExistentesEnMano()
        {
            if (_manoJugador == null) return;

            for (int i = 0; i < _manoJugador.transform.childCount; i++)
            {
                Transform child = _manoJugador.transform.GetChild(i);
                var renderer = child.GetComponent<CardRenderer>();
                CardData data = renderer != null ? renderer.Data : null;
                if (data == null && i < _cartasEnManoJugador.Count)
                {
                    data = _cartasEnManoJugador[i];
                }

                ConfigurarCartaEspanyola(child.gameObject, data);
            }

            ActualizarArcoMano(snapImmediately: true);

            if (!Application.isPlaying && _botonesApuestasView != null && _botonesApuestasView.TextoValorEnvitJugador != null)
            {
                if (_cartasEnManoJugador.Count >= 3)
                {
                    List<CardModel> previewHand = new List<CardModel>(3)
                    {
                        ModeloCartaJugador(_cartasEnManoJugador[0]),
                        ModeloCartaJugador(_cartasEnManoJugador[1]),
                        ModeloCartaJugador(_cartasEnManoJugador[2])
                    };
                    var previewContext = new TrucContext(ScoreBoard);
                    previewContext.SetActiveKings(ScoreBoard.Player, ObtenerModelosReyesJugador());
                    int envitPreview = EnvitCalculator.CalculateEffective(previewHand, ScoreBoard.Player, previewContext);
                    _botonesApuestasView.TextoValorEnvitJugador.text = $"Envit: {envitPreview}";
                }
            }
        }

        private Vector3 ObtenerEscalaReyReferencia()
        {
            if (_reyOrosRenderer != null)
            {
                return _reyOrosRenderer.transform.localScale;
            }

            if (_reyEspadasRenderer != null)
            {
                return _reyEspadasRenderer.transform.localScale;
            }

            return _escalaCartaMano;
        }

        private Vector2 ObtenerTamanyoReyReferencia()
        {
            if (_reyOrosRenderer != null && _reyOrosRenderer.TryGetComponent<RectTransform>(out var rectOros))
            {
                return rectOros.sizeDelta;
            }

            if (_reyEspadasRenderer != null && _reyEspadasRenderer.TryGetComponent<RectTransform>(out var rectEspadas))
            {
                return rectEspadas.sizeDelta;
            }

            return new Vector2(178f, 256f);
        }

        private void ConfigurarCartaEspanyola(GameObject cartaObj, CardData data, int side = ScoreBoard.Player)
        {
            if (cartaObj == null) return;

            if (data != null)
            {
                cartaObj.name = $"Carta_Mano_{data.cardName}";
            }

            Vector3 escalaReferencia = ObtenerEscalaReyReferencia();
            Vector2 tamanyoReferencia = ObtenerTamanyoReyReferencia();

            RectTransform rootRect = cartaObj.GetComponent<RectTransform>();
            if (rootRect != null)
            {
                rootRect.anchorMin = new Vector2(0.5f, 0.5f);
                rootRect.anchorMax = new Vector2(0.5f, 0.5f);
                rootRect.pivot = new Vector2(0.5f, 0.5f);
                rootRect.sizeDelta = tamanyoReferencia;
                rootRect.localScale = escalaReferencia;
            }

            CardRenderer renderer = cartaObj.GetComponent<CardRenderer>();
            if (renderer != null)
            {
                renderer.FullArtSize = new Vector2(89f, 128f);
                if (data != null)
                {
                    renderer.Initialize(data);
                }
            }

            if (cartaObj.GetComponent<CardTooltipTrigger>() == null)
            {
                cartaObj.AddComponent<CardTooltipTrigger>();
            }

            CardInteraction interaction = cartaObj.GetComponent<CardInteraction>();
            if (interaction != null)
            {
                interaction.SkipSpawnAnimation = true;
                interaction.UseHandLayoutPosition = true;
                interaction.IsDraggable = true;
                interaction.IsClickable = false;
                interaction.IsHoverable = true;
                interaction.BaseSortingOrder = 20;
                interaction.HoverSortingOrder = 30;
                if (interaction.MoveSettings != null)
                {
                    interaction.MoveSettings.moveSpeed = 8f;
                    interaction.MoveSettings.rotationSpeed = 10f;
                }
            }

            Canvas cardCanvas = cartaObj.GetComponent<Canvas>();
            if (cardCanvas != null)
            {
                cardCanvas.overrideSorting = true;
                cardCanvas.sortingOrder = 20;
            }

            Transform visuals = cartaObj.transform.Find("Visuals");
            if (visuals != null)
            {
                visuals.localPosition = Vector3.zero;
                visuals.localRotation = Quaternion.identity;
                visuals.localScale = Vector3.one;

                Transform shadow = visuals.Find("Shadow");
                if (shadow != null)
                {
                    if (shadow.TryGetComponent<RectTransform>(out var shadowRect))
                        shadowRect.anchoredPosition = new Vector2(10f, -14f);
                    if (shadow.TryGetComponent<Image>(out var shadowImg))
                        shadowImg.color = new Color(0f, 0f, 0f, 0.55f);
                }

                Transform illustration = visuals.Find("Illustration");
                if (illustration != null)
                {
                    RectTransform artRect = illustration.GetComponent<RectTransform>();
                    if (artRect != null)
                    {
                        artRect.sizeDelta = new Vector2(89f, 128f);
                        artRect.anchoredPosition = Vector2.zero;
                    }
                }

                for (int i = 0; i < ElementosVisualesOcultos.Length; i++)
                {
                    Transform elem = visuals.Find(ElementosVisualesOcultos[i]);
                    if (elem != null)
                    {
                        elem.gameObject.SetActive(false);
                    }
                }
            }

            AplicarVisualExodiaSiCorresponde(cartaObj, data, side);

            // Rotulador permanente: la carta pintada lleva el palo con el que cuenta para el envit (solo las copias
            // del mazo del jugador están en _palosEnvitJugador). Al final, con el dibujo de la carta ya colocado.
            Balatruc.Deck.PaintedSuitBadge.Apply(cartaObj,
                data != null && _palosEnvitJugador.TryGetValue(data, out Suit paloPintado) ? paloPintado : (Suit?)null);
        }

        private int ObtenerProgresoExodia(int side)
        {
            if (side < 0 || side > 1) return 0;
            return _exodiaProgressPorBando[side];
        }

        private void AplicarVisualExodiaSiCorresponde(GameObject cartaObj, CardData data, int side)
        {
            if (cartaObj == null || data == null) return;
            if (!ExodiaPieceModifier.IsExodiaId(data.id) && !ExodiaPieceModifier.IsExodiaId(data.name)) return;

            int stageIndex = ExodiaPieceModifier.ClampStageIndex(ObtenerProgresoExodia(side));
            Sprite stageSprite = CardTooltipAssets.Instance != null
                ? CardTooltipAssets.Instance.GetExodiaStageSprite(stageIndex)
                : null;
            if (stageSprite == null) return;

            Transform visuals = cartaObj.transform.Find("Visuals");
            Transform illustration = visuals != null ? visuals.Find("Illustration") : null;
            if (illustration != null && illustration.TryGetComponent<Image>(out var artImg))
            {
                artImg.sprite = stageSprite;
            }
        }

        private void RefrescarVisualesExodiaEnMano()
        {
            if (_manoJugador == null) return;
            for (int i = 0; i < _manoJugador.transform.childCount; i++)
            {
                Transform child = _manoJugador.transform.GetChild(i);
                if (child == null) continue;
                if (child.TryGetComponent<CardRenderer>(out var renderer) && renderer.Data != null)
                {
                    AplicarVisualExodiaSiCorresponde(child.gameObject, renderer.Data, ScoreBoard.Player);
                }
            }
        }

        // ---------------------------------------------------------------------
        // LÓGICA DE PARTIDA Y REGLAS DEL TRUC (Balatruc.Core)
        // ---------------------------------------------------------------------

        /// <summary>
        /// Reinicia la partida completa: resetea el marcador a 0, devuelve al jugador la salida inicial
        /// y reparte la primera mano de 3 cartas.
        /// </summary>
        [ContextMenu("Reiniciar Partida Completa")]
        public void ReiniciarPartidaCompleta()
        {
            CancelarCorutinasPartida();
            InicializarPartidaCore();
            if (_barajaJugador != null) _barajaJugador.InitializeDeck();
            if (_barajaRival != null) _barajaRival.InitializeDeck();
            RobarCartas();
        }

        private INpcBrain CrearCerebroNpc()
        {
            NpcPersonality personalidad = PersonalidadRivalActiva;
            int semilla = _semillaIaActiva ?? Environment.TickCount ^ GetInstanceID();
            return new HeuristicNpcBrain(personalidad, new SeededRng(semilla));
        }

        private void InicializarPartidaCore()
        {
            int objetivo = _puntosObjetivoPartida > 0 ? _puntosObjetivoPartida : 15;
            _matchRules = new MatchRules(objetivo);
            _scoreBoard = new ScoreBoard(objetivo);
            _exodiaProgressPorBando[0] = 0;
            _exodiaProgressPorBando[1] = 0;
            _peonTrickWinsPorBando[0] = 0;
            _peonTrickWinsPorBando[1] = 0;
            _relojArenaRestantePorBando[0] = 0;
            _relojArenaRestantePorBando[1] = 0;
            _relojArenaBonoListoPorBando[0] = false;
            _relojArenaBonoListoPorBando[1] = false;
            _ultimoPaloManoAnteriorPorBando[0] = null;
            _ultimoPaloManoAnteriorPorBando[1] = null;
            _doraemonOfrecidoEnDuelo = false;
            _npcBrain = CrearCerebroNpc();
            _nextOpeningSide = ScoreBoard.Player;
            _envitScoredForCurrentHand = false;
            _envitDescartadoEnManoActual = false;
            _ultimoTurnoNotificado = -1;
            _esPrimeraManoPartida = true;
            _cartaApartadaParaSiguienteMano = null;
            AplicarPuntosIniciales(Application.isPlaying ? PartidaCartasLauncher.PendingSetup : null);

            if (_marcadorGarbanzosView != null)
                _marcadorGarbanzosView.ActualizarDesdeScoreBoard(_scoreBoard);

            if (_panelInfoPartidaView != null)
            {
                _panelInfoPartidaView.LimpiarAccionesRival();
                _panelInfoPartidaView.ActualizarDesdeMano(null);
            }

            OnScoreChanged?.Invoke(_scoreBoard);
        }

        // ------------------------------------------------------------------ Apartar una carta (objetos)

        /// <summary>¿Hay una carta apartada esperando al próximo reparto?</summary>
        public bool HayCartaApartadaParaSiguienteMano => _cartaApartadaParaSiguienteMano != null;

        /// <summary>
        /// ¿Se puede apartar ahora una carta del jugador? Le toca jugar carta, no hay ya una apartada y nada se
        /// está arrastrando.
        /// </summary>
        public bool PuedeApartarCartaJugador =>
            Application.isPlaying &&
            _currentHand != null &&
            !ScoreBoard.IsFinished &&
            !_esperandoEleccionCarta &&
            _cartaApartadaParaSiguienteMano == null &&
            _currentHand.Phase == HandPhase.AwaitingAction &&
            _currentHand.Turn == ScoreBoard.Player &&
            _barajaJugador != null &&
            _manoJugador != null &&
            !_manoJugador.IsAnyCardDragging;

        /// <summary>
        /// Objetos (Trufa): aparta la carta <paramref name="indice"/> de la mano del jugador (el índice de
        /// CurrentHand.GetHand(Player)). En su lugar roba otra del mazo, para seguir con tres; la apartada vuelve en el
        /// próximo reparto, en lugar de una de las robadas. Si la partida acaba antes, se pierde. false si no se puede.
        /// </summary>
        public bool ApartarCartaJugadorParaSiguienteMano(int indice)
        {
            if (!PuedeApartarCartaJugador) return false;
            if (indice < 0 || indice >= _cartasEnManoJugador.Count ||
                indice >= _currentHand.GetHand(ScoreBoard.Player).Count) return false;

            CardData apartada = _cartasEnManoJugador[indice];
            if (_barajaJugador.RemainingCards == 0) _barajaJugador.InitializeDeck();
            CardData nueva = _barajaJugador.DrawCardData();
            if (apartada == null || nueva == null) return false;
            CardModel modeloNueva = ModeloCartaJugador(nueva);
            SincronizarEstadoPeonEnCarta(modeloNueva, ScoreBoard.Player);
            if (!_currentHand.TryReplaceCard(ScoreBoard.Player, indice, modeloNueva)) return false;

            _cartasEnManoJugador[indice] = nueva;
            _cartaApartadaParaSiguienteMano = apartada;
            PrepararCartasAlInicioDeMano(_currentHand.GetHand(ScoreBoard.Player));

            CardInteraction vistaApartada = BuscarCartaEnManoJugador(apartada);
            if (vistaApartada != null)
            {
                // Fuera de la mano antes de destruirla: al recolocar el arco, la mano vuelve a registrar a sus hijos.
                _manoJugador.RemoveCard(vistaApartada);
                vistaApartada.gameObject.SetActive(false);
                vistaApartada.transform.SetParent(null, false);
                Destroy(vistaApartada.gameObject);
            }

            CardInteraction vistaNueva = CrearCartaEnManoJugador(nueva);
            if (vistaNueva != null)
            {
                ConfigurarCartaEspanyola(vistaNueva.gameObject, nueva);
                vistaNueva.transform.localPosition = new Vector3(-1360f, -360f, 0f); // entra como en el reparto
                vistaNueva.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            }

            ActualizarArcoMano(snapImmediately: false);
            ActualizarPermisosArrastreManoJugador();
            ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
            SfxPlayer.PlayDealCard();
            OnHandStateChanged?.Invoke(_currentHand);

            if (Application.isPlaying &&
                !_modoGuionizadoExterno &&
                _currentHand.CanCallEnvit &&
                modeloNueva.Modifier is EdwardElricModifier edwardNuevo)
            {
                AbrirEleccionEdwardElricIndividual(edwardNuevo, onComplete: null);
            }
            return true;
        }

        /// <summary>Crea en la mano del jugador la vista de una carta concreta (no robada del mazo).</summary>
        private CardInteraction CrearCartaEnManoJugador(CardData datos)
        {
            if (_barajaJugador == null || _manoJugador == null || _barajaJugador.CardPrefab == null || datos == null)
                return null;

            GameObject carta = Instantiate(_barajaJugador.CardPrefab, _manoJugador.transform);
            CardRenderer renderer = carta.GetComponent<CardRenderer>();
            if (renderer != null) renderer.Initialize(datos);
            CardInteraction interaction = carta.GetComponent<CardInteraction>();
            if (interaction != null) _manoJugador.RegisterCard(interaction);
            return interaction;
        }

        /// <summary>
        /// Tantos con los que empieza cada lado (PartidaCartasSetup.PuntosIniciales*, ventajas de objetos). Se quedan
        /// como mucho a uno del objetivo: con ventaja, la partida se sigue jugando.
        /// </summary>
        private void AplicarPuntosIniciales(PartidaCartasSetup setup)
        {
            if (setup == null || _scoreBoard == null) return;
            int maximo = _scoreBoard.Target - 1;
            int jugador = Mathf.Clamp(setup.PuntosInicialesJugador, 0, maximo);
            int rival = Mathf.Clamp(setup.PuntosInicialesRival, 0, maximo);
            if (jugador > 0) _scoreBoard.Add(ScoreBoard.Player, jugador);
            if (rival > 0) _scoreBoard.Add(ScoreBoard.Opponent, rival);
        }

        private void CancelarCorutinasPartida()
        {
            _eleccionCartaGeneration++;
            if (_esperandoEleccionCarta)
            {
                _esperandoEleccionCarta = false;
                if (Application.isPlaying)
                {
                    ConfirmDialog.CloseCurrent();
                }
            }

            if (_corutinaTurnoRival != null)
            {
                StopCoroutine(_corutinaTurnoRival);
                _corutinaTurnoRival = null;
            }

            if (_corutinaSiguienteMano != null)
            {
                StopCoroutine(_corutinaSiguienteMano);
                _corutinaSiguienteMano = null;
            }

            if (_corutinaAudioReparto != null)
            {
                StopCoroutine(_corutinaAudioReparto);
                _corutinaAudioReparto = null;
            }
        }

        private void IniciarAudioReparto(int cantidadCartas, bool rebarajo)
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            if (_corutinaAudioReparto != null)
            {
                StopCoroutine(_corutinaAudioReparto);
                _corutinaAudioReparto = null;
            }
            _corutinaAudioReparto = StartCoroutine(AudioRepartoCoroutine(cantidadCartas, rebarajo));
        }

        private IEnumerator AudioRepartoCoroutine(int cantidadCartas, bool rebarajo)
        {
            if (rebarajo)
            {
                SfxPlayer.PlayCardShuffle();
                yield return new WaitForSeconds(0.18f);
            }

            for (int c = 0; c < cantidadCartas; c++)
            {
                SfxPlayer.PlayDealCard(pitch: 0.97f + c * 0.03f, pitchJitter: 0.02f);
                if (c + 1 < cantidadCartas)
                {
                    yield return new WaitForSeconds(0.10f);
                }
            }

            _corutinaAudioReparto = null;
        }

        private static void ReproducirAudioFinMano(int ganador)
        {
            if (!Application.isPlaying) return;
            if (ganador == ScoreBoard.Player) SfxPlayer.PlayHandVictory();
            else SfxPlayer.PlayHandDefeat();
        }

        private static void ReproducirAudioFinPartida(int ganador)
        {
            if (!Application.isPlaying) return;
            if (ganador == ScoreBoard.Player) SfxPlayer.PlayMatchVictory();
            else SfxPlayer.PlayMatchDefeat();
        }

        /// <summary>
        /// Elimina todas las cartas jugadas (tanto del jugador como del rival) de <c>Centro_ZonaJuego</c>.
        /// </summary>
        public void LimpiarZonaJuegoCompleta()
        {
            _cartasEnZonaJuego.Clear();
            if (_zonaJuegoCentral != null)
            {
                _zonaJuegoCentral.ClearZone(destroyCards: true);

                for (int i = _zonaJuegoCentral.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = _zonaJuegoCentral.transform.GetChild(i);
                    if (child == null) continue;
                    if (child.GetComponent<CardInteraction>() != null)
                    {
                        child.gameObject.SetActive(false);
                        child.SetParent(null, false);
                        if (Application.isPlaying)
                            Destroy(child.gameObject);
                        else
                            DestroyImmediate(child.gameObject);
                    }
                }
            }
        }

        private void InicializarManoTrucActual()
        {
            _envitScoredForCurrentHand = false;
            _envitDescartadoEnManoActual = false;
            _ultimoTurnoNotificado = -1;
            _puntosJugadorEnManoActual = 0;
            _puntosRivalEnManoActual = 0;
            _resultadosAleatoriosAnunciados.Clear();

            if (_anunciosPartidaView != null)
            {
                _anunciosPartidaView.OcultarPuntuacionMano();
            }

            if (_panelInfoPartidaView != null)
            {
                _panelInfoPartidaView.LimpiarAccionesRival();
            }

            if (_cartasEnManoJugador.Count < 3 || _cartasEnManoRival.Count < 3)
            {
                _currentHand = null;
                ActualizarPermisosArrastreManoJugador();
                ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
                return;
            }

            List<CardModel> manoLogicaJugador = new List<CardModel>(3);
            List<CardModel> manoLogicaRival = new List<CardModel>(3);

            for (int i = 0; i < 3; i++)
            {
                manoLogicaJugador.Add(ModeloCartaJugador(_cartasEnManoJugador[i]));
                manoLogicaRival.Add(ConvertirCardDataAModelo(_cartasEnManoRival[i]));
            }

            int manoActual = _nextOpeningSide;
            _nextOpeningSide = 1 - _nextOpeningSide;

            var context = new TrucContext(ScoreBoard);
            context.SetExodiaProgress(ScoreBoard.Player, _exodiaProgressPorBando[ScoreBoard.Player]);
            context.SetExodiaProgress(ScoreBoard.Opponent, _exodiaProgressPorBando[ScoreBoard.Opponent]);
            context.SetLastHandLastSuit(ScoreBoard.Player, _ultimoPaloManoAnteriorPorBando[ScoreBoard.Player]);
            context.SetLastHandLastSuit(ScoreBoard.Opponent, _ultimoPaloManoAnteriorPorBando[ScoreBoard.Opponent]);
            List<CardModel> reyesJugador = ObtenerModelosReyesJugador();
            List<CardModel> reyesRival = ObtenerModelosReyesRival();
            context.SetActiveKings(ScoreBoard.Player, reyesJugador);
            context.SetActiveKings(ScoreBoard.Opponent, reyesRival);

            EvaluarReyesAlInicioDeMano(reyesJugador, manoLogicaJugador, ScoreBoard.Player, context);
            EvaluarReyesAlInicioDeMano(reyesRival, manoLogicaRival, ScoreBoard.Opponent, context);
            context.SetHourglassState(
                ScoreBoard.Player,
                _relojArenaRestantePorBando[ScoreBoard.Player],
                _relojArenaBonoListoPorBando[ScoreBoard.Player],
                RelojArenaModifier.CompletionBonus);
            context.SetHourglassState(
                ScoreBoard.Opponent,
                _relojArenaRestantePorBando[ScoreBoard.Opponent],
                _relojArenaBonoListoPorBando[ScoreBoard.Opponent],
                RelojArenaModifier.CompletionBonus);
            PrepararCartasAlInicioDeMano(manoLogicaJugador);
            PrepararCartasAlInicioDeMano(manoLogicaRival);
            SincronizarEstadoPeonEnMano(manoLogicaJugador, ScoreBoard.Player);
            SincronizarEstadoPeonEnMano(manoLogicaRival, ScoreBoard.Opponent);

            _currentHand = new TrucHand(
                manoLogicaJugador,
                manoLogicaRival,
                manoActual,
                Rules,
                context);

            ConfigurarEdwardElricRivalAlInicioDeMano(manoLogicaRival);

            if (Application.isPlaying && !_modoGuionizadoExterno && IniciarEleccionesInicioDeMano())
            {
                return;
            }

            ActualizarPermisosArrastreManoJugador();
            ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: true);
            OnHandStateChanged?.Invoke(_currentHand);

            if (Application.isPlaying)
            {
                EvaluarTurnoAutomaticoRival();
            }
        }

        /// <summary>
        /// Carta lógica de una carta del jugador: como <see cref="ConvertirCardDataAModelo"/>, con el palo del envit
        /// pintado si es una de sus cartas pintadas (Rotulador permanente).
        /// </summary>
        private CardModel ModeloCartaJugador(CardData data)
        {
            CardModel model = ConvertirCardDataAModelo(data);
            return data != null && _palosEnvitJugador.TryGetValue(data, out Suit palo) ? model.WithEnvitSuit(palo) : model;
        }

        /// <summary>
        /// Mazo del jugador con sus cartas pintadas (Rotulador permanente) cambiadas por copias que cuentan con su palo
        /// pintado para el envit. Sin cartas pintadas devuelve el mismo mazo.
        /// </summary>
        private List<CardData> PintarMazoJugador(List<CardData> mazo, IReadOnlyList<CardPaint> pintadas)
        {
            LiberarCopiasPintadas();
            if (mazo == null || pintadas == null || pintadas.Count == 0) return mazo;

            var claves = new List<string>(mazo.Count);
            for (int i = 0; i < mazo.Count; i++) claves.Add(Balatruc.Deck.CardDataCatalog.GetCardKey(mazo[i]));
            Dictionary<int, Suit> posiciones = CardPaints.PaintedSlots(claves, pintadas);
            if (posiciones.Count == 0) return mazo;

            var resultado = new List<CardData>(mazo);
            foreach (var pintada in posiciones)
            {
                CardData original = mazo[pintada.Key];
                if (!TryConvertirCardDataAModelo(original, out CardModel modelo) || !modelo.HasSuit || !modelo.CountsForEnvit) continue;
                CardData copia = Instantiate(original);
                copia.name = original.name;
                _copiasPintadas.Add(copia);
                _palosEnvitJugador[copia] = pintada.Value;
                resultado[pintada.Key] = copia;
                Debug.Log($"[PartidaCartas] {original.cardName} cuenta como {pintada.Value} para el envit (Rotulador permanente).");
            }
            return resultado;
        }

        private void LiberarCopiasPintadas()
        {
            for (int i = 0; i < _copiasPintadas.Count; i++)
            {
                if (_copiasPintadas[i] != null) Destroy(_copiasPintadas[i]);
            }
            _copiasPintadas.Clear();
            _palosEnvitJugador.Clear();
        }

        private void OnDestroy()
        {
            if (Application.isPlaying) LiberarCopiasPintadas();
        }

        /// <summary>
        /// Convierte un <see cref="CardData"/> de la baraja española en su <see cref="CardModel"/> lógico de Core.
        /// </summary>
        public static CardModel ConvertirCardDataAModelo(CardData data)
        {
            if (TryConvertirCardDataAModelo(data, out CardModel model))
            {
                return model;
            }

            return new CardModel(Suit.Oros, 4);
        }

        public static bool TryConvertirCardDataAModelo(CardData data, out CardModel model)
        {
            model = null;
            if (data == null) return false;

            if (!string.IsNullOrWhiteSpace(data.id) && SpecialCardCatalog.TryGet(data.id, out CardModel specialById))
            {
                model = specialById;
                return true;
            }

            if (!string.IsNullOrWhiteSpace(data.name) && SpecialCardCatalog.TryGet(data.name, out CardModel specialByName))
            {
                model = specialByName;
                return true;
            }

            string rawName = !string.IsNullOrWhiteSpace(data.cardName) ? data.cardName.Trim() : data.name.Trim();
            string[] parts = rawName.Split('_');
            if (parts.Length >= 2)
            {
                if (TryParseNumeroCarta(parts[0], out int numero) && TryParsePaloCarta(parts[1], out Suit palo))
                {
                    if (numero >= 1 && numero <= 7 && numero != 2)
                    {
                        model = new CardModel(palo, numero);
                        return true;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(data.description))
            {
                string[] lines = data.description.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                int parsedNum = -1;
                Suit parsedSuit = Suit.Oros;
                bool hasSuit = false;

                for (int i = 0; i < lines.Length; i++)
                {
                    string token = lines[i].Trim();
                    if (parsedNum < 0 && TryParseNumeroCarta(token, out int n) && n >= 1 && n <= 7 && n != 2)
                        parsedNum = n;
                    if (!hasSuit && TryParsePaloCarta(token, out Suit s))
                    {
                        parsedSuit = s;
                        hasSuit = true;
                    }
                }

                if (parsedNum >= 1 && hasSuit)
                {
                    model = new CardModel(parsedSuit, parsedNum);
                    return true;
                }
            }

            return false;
        }

        private static bool TryParseNumeroCarta(string texto, out int numero)
        {
            numero = 0;
            if (string.IsNullOrWhiteSpace(texto)) return false;

            string clean = texto.Trim();
            if (string.Equals(clean, "As", StringComparison.OrdinalIgnoreCase))
            {
                numero = 1;
                return true;
            }

            return int.TryParse(clean, out numero);
        }

        private static bool TryParsePaloCarta(string texto, out Suit palo)
        {
            palo = Suit.Oros;
            if (string.IsNullOrWhiteSpace(texto)) return false;

            string clean = texto.Trim().ToLowerInvariant();
            if (clean.Contains("oro")) { palo = Suit.Oros; return true; }
            if (clean.Contains("copa")) { palo = Suit.Copas; return true; }
            if (clean.Contains("espad") || clean.Contains("esapad")) { palo = Suit.Espadas; return true; }
            if (clean.Contains("basto")) { palo = Suit.Bastos; return true; }
            return false;
        }

        /// <summary>
        /// Ejecuta una acción del jugador o del rival sobre <see cref="CurrentHand"/> y actualiza el estado del combate.
        /// </summary>
        public bool IntentarAplicarAccion(PlayerAction accion)
        {
            if (_currentHand == null || accion == null || ScoreBoard.IsFinished)
                return false;

            if (_esperandoEleccionCarta && accion.Side == ScoreBoard.Player)
                return false;

            int bazasAntes = _currentHand.TrucWinners.Count;
            bool eraRespuestaEnvit = _currentHand.WaitingForEnvitResponse;
            EnvitLevel envitPendienteAntes = _currentHand.PendingEnvitLevel;
            TrucLevel trucPendienteAntes = _currentHand.Bets.PendingLevel;

            bool exito = _currentHand.TryApply(accion);
            if (!exito)
                return false;

            if (accion.Side == ScoreBoard.Opponent && accion.Type != PlayerActionType.PlayCard)
            {
                if (_panelInfoPartidaView != null)
                {
                    _panelInfoPartidaView.RegistrarAccionRival(
                        accion,
                        eraRespuestaEnvit,
                        envitPendienteAntes,
                        trucPendienteAntes);
                }

                if (_anunciosPartidaView != null && _currentHand.Phase != HandPhase.Finished)
                {
                    _anunciosPartidaView.AnunciarApuestaRival(
                        accion,
                        eraRespuestaEnvit,
                        envitPendienteAntes,
                        trucPendienteAntes);
                }
            }

            ProcesarCambioEstadoMano(bazasAntes);
            if (accion.Side == ScoreBoard.Player)
            {
                OnPlayerActionApplied?.Invoke(accion);
            }
            return true;
        }

        public bool CantarEnvitJugador() =>
            IntentarAplicarAccion(PlayerAction.CallEnvit(ScoreBoard.Player, EnvitLevel.Envit));

        public bool SubirTorneJugador() =>
            IntentarAplicarAccion(PlayerAction.CallEnvit(ScoreBoard.Player, EnvitLevel.Torne));

        public bool CantarTrucJugador()
        {
            if (_currentHand == null) return false;

            if (_currentHand.Phase == HandPhase.AwaitingBetResponse &&
                !_currentHand.WaitingForEnvitResponse &&
                _currentHand.Bets.Responder == ScoreBoard.Player)
            {
                TrucLevel siguienteEnRespuesta = ObtenerSiguienteNivelTruc(_currentHand.Bets.PendingLevel);
                return siguienteEnRespuesta != TrucLevel.None &&
                       IntentarAplicarAccion(PlayerAction.Raise(ScoreBoard.Player, (int)siguienteEnRespuesta));
            }

            if (_currentHand.Bets.Level == TrucLevel.None)
                return IntentarAplicarAccion(PlayerAction.CallTruc(ScoreBoard.Player));

            TrucLevel siguiente = ObtenerSiguienteNivelTruc(_currentHand.Bets.Level);
            return siguiente != TrucLevel.None &&
                   IntentarAplicarAccion(PlayerAction.Raise(ScoreBoard.Player, (int)siguiente));
        }

        public bool SubirTrucJugador(TrucLevel nivel) =>
            IntentarAplicarAccion(PlayerAction.Raise(ScoreBoard.Player, (int)nivel));

        public bool AceptarApuestaJugador() =>
            IntentarAplicarAccion(PlayerAction.Accept(ScoreBoard.Player));

        public bool RechazarApuestaJugador() =>
            IntentarAplicarAccion(PlayerAction.Reject(ScoreBoard.Player));

        public bool RetirarseManoJugador() =>
            IntentarAplicarAccion(PlayerAction.Fold(ScoreBoard.Player));

        public static TrucLevel ObtenerSiguienteNivelTruc(TrucLevel actual) => actual switch
        {
            TrucLevel.None => TrucLevel.Truc,
            TrucLevel.Truc => TrucLevel.Retruc,
            TrucLevel.Retruc => TrucLevel.QuatreVal,
            TrucLevel.QuatreVal => TrucLevel.JocFora,
            _ => TrucLevel.None
        };

        private void ProcesarCambioEstadoMano(int bazasAntes)
        {
            if (_currentHand == null) return;

            bool huboBazaResuelta = _currentHand.TrucWinners.Count > bazasAntes;
            if (huboBazaResuelta)
            {
                if (_currentHand.Context != null)
                {
                    int prevPlayerExodia = _exodiaProgressPorBando[ScoreBoard.Player];
                    _exodiaProgressPorBando[ScoreBoard.Player] = _currentHand.Context.GetExodiaPieceCount(ScoreBoard.Player);
                    _exodiaProgressPorBando[ScoreBoard.Opponent] = _currentHand.Context.GetExodiaPieceCount(ScoreBoard.Opponent);
                    if (_exodiaProgressPorBando[ScoreBoard.Player] != prevPlayerExodia)
                    {
                        RefrescarVisualesExodiaEnMano();
                    }

                    ActualizarProgresoPeonDesdeContexto(ScoreBoard.Player);
                    ActualizarProgresoPeonDesdeContexto(ScoreBoard.Opponent);
                }

                int indiceBaza = _currentHand.TrucWinners.Count - 1;
                if (_anunciosPartidaView != null && _currentHand.Phase != HandPhase.Finished)
                {
                    _anunciosPartidaView.AnunciarResultadoBaza(_currentHand.LastTruc, indiceBaza + 1);
                }
                OnTrucResolved?.Invoke(_currentHand.LastTruc, indiceBaza);
            }

            if (_currentHand.Phase == HandPhase.Finished)
            {
                if (_currentHand.Context != null)
                {
                    Suit? lastPlayerSuit = _currentHand.Context.GetLastHandLastSuit(ScoreBoard.Player);
                    Suit? lastOppSuit = _currentHand.Context.GetLastHandLastSuit(ScoreBoard.Opponent);
                    if (lastPlayerSuit.HasValue) _ultimoPaloManoAnteriorPorBando[ScoreBoard.Player] = lastPlayerSuit;
                    if (lastOppSuit.HasValue) _ultimoPaloManoAnteriorPorBando[ScoreBoard.Opponent] = lastOppSuit;

                    _relojArenaRestantePorBando[ScoreBoard.Player] = _currentHand.Context.GetHourglassRemaining(ScoreBoard.Player);
                    _relojArenaRestantePorBando[ScoreBoard.Opponent] = _currentHand.Context.GetHourglassRemaining(ScoreBoard.Opponent);
                    _relojArenaBonoListoPorBando[ScoreBoard.Player] = _currentHand.Context.HasHourglassBonusReady(ScoreBoard.Player);
                    _relojArenaBonoListoPorBando[ScoreBoard.Opponent] = _currentHand.Context.HasHourglassBonusReady(ScoreBoard.Opponent);
                }
                NotificarReyesFinDeMano(_currentHand.Winner);
                NpcBrain.ObserveHandFinished(_currentHand);

                // Puntuar respetando el orden oficial: primero Envit, después Truc (si el Envit
                // ya decide la partida al llegar al objetivo, el Truc no se suma).
                HandScoreSummary resumenPuntuacion = ScoreBoard.ApplyHand(
                    _currentHand,
                    includeEnvit: !_envitScoredForCurrentHand);

                if (_currentHand.EnvitResolved)
                {
                    _envitScoredForCurrentHand = true;
                }

                _puntosJugadorEnManoActual += resumenPuntuacion.PointsFor(ScoreBoard.Player);
                _puntosRivalEnManoActual += resumenPuntuacion.PointsFor(ScoreBoard.Opponent);

                bool huboCambiosMarcador = resumenPuntuacion.EnvitPointsApplied > 0 ||
                                           resumenPuntuacion.TrucPointsApplied > 0 ||
                                           (_currentHand.LastTruc.InstantMatchOver && ScoreBoard.IsFinished);

                if (huboCambiosMarcador)
                {
                    if (_marcadorGarbanzosView != null)
                        _marcadorGarbanzosView.ActualizarDesdeScoreBoard(ScoreBoard);
                    OnScoreChanged?.Invoke(ScoreBoard);
                }

                bool huboRescateRey = false;
                if (ScoreBoard.IsFinished && ScoreBoard.Winner == ScoreBoard.Opponent)
                {
                    if (IntentarRescateReyesJugador())
                    {
                        huboRescateRey = true;
                        if (_marcadorGarbanzosView != null)
                            _marcadorGarbanzosView.ActualizarDesdeScoreBoard(ScoreBoard);
                        OnScoreChanged?.Invoke(ScoreBoard);
                    }
                }

                ActualizarPermisosArrastreManoJugador();
                ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
                OnHandStateChanged?.Invoke(_currentHand);
                OnHandFinished?.Invoke(_currentHand.Winner, _currentHand.PointsAwarded);

                if (ScoreBoard.IsFinished)
                {
                    int ganadorFinal = ScoreBoard.Winner;
                    int ptsJug = _puntosJugadorEnManoActual;
                    int ptsRiv = _puntosRivalEnManoActual;
                    bool envitRes = _currentHand.EnvitResolved;
                    int envitWin = _currentHand.EnvitWinner;
                    string msgEspecial = _currentHand.LastTruc.SpecialMessage;

                    Action cerrarPartida = () =>
                    {
                        ReproducirAudioFinPartida(ganadorFinal);
                        if (_anunciosPartidaView != null)
                        {
                            _anunciosPartidaView.AnunciarFinDePartida(
                                ganadorFinal,
                                ptsJug,
                                ptsRiv,
                                envitRes,
                                envitWin,
                                msgEspecial);
                        }
                        OnMatchFinished?.Invoke(ganadorFinal);

                        if (Application.isPlaying && !_modoGuionizadoExterno && PartidaCartasLauncher.IsActive)
                        {
                            PartidaCartasLauncher.CompleteMatch(ganadorFinal == ScoreBoard.Player);
                        }
                    };

                    if (!IntentarMostrarResultadoAleatorioBazaYContinuar(cerrarPartida, huboRescateRey))
                    {
                        cerrarPartida();
                    }
                }
                else
                {
                    int ganadorMano = _currentHand.Winner;
                    int ptsJug = _puntosJugadorEnManoActual;
                    int ptsRiv = _puntosRivalEnManoActual;
                    bool envitRes = _currentHand.EnvitResolved;
                    int envitWin = _currentHand.EnvitWinner;
                    string msgEspecial = _currentHand.LastTruc.SpecialMessage;
                    if (huboRescateRey)
                    {
                        const string avisoRescate = "¡Tu Rey pasivo evitó la derrota del duelo!";
                        msgEspecial = string.IsNullOrWhiteSpace(msgEspecial)
                            ? avisoRescate
                            : $"{msgEspecial}\n{avisoRescate}";
                    }

                    Action cerrarManoYContinuar = () =>
                    {
                        ReproducirAudioFinMano(ganadorMano);
                        if (_anunciosPartidaView != null)
                        {
                            _anunciosPartidaView.AnunciarFinDeMano(
                                ganadorMano,
                                ptsJug,
                                ptsRiv,
                                envitRes,
                                envitWin,
                                msgEspecial);
                        }

                        if (Application.isPlaying && _autoSiguienteMano && !_modoGuionizadoExterno && isActiveAndEnabled)
                        {
                            if (_corutinaSiguienteMano != null)
                                StopCoroutine(_corutinaSiguienteMano);
                            _corutinaSiguienteMano = StartCoroutine(RepartirSiguienteManoTrasPausaCoroutine());
                        }
                    };

                    if (!IntentarMostrarResultadoAleatorioBazaYContinuar(cerrarManoYContinuar, huboRescateRey))
                    {
                        cerrarManoYContinuar();
                    }
                }
                return;
            }

            ActualizarPermisosArrastreManoJugador();
            ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: true);
            OnHandStateChanged?.Invoke(_currentHand);

            if (ScoreBoard.IsFinished)
            {
                ReproducirAudioFinPartida(ScoreBoard.Winner);
                if (_anunciosPartidaView != null)
                {
                    _anunciosPartidaView.AnunciarFinDePartida(
                        ScoreBoard.Winner,
                        _puntosJugadorEnManoActual,
                        _puntosRivalEnManoActual,
                        _currentHand.EnvitResolved,
                        _currentHand.EnvitWinner,
                        _currentHand.LastTruc.SpecialMessage);
                }
                OnMatchFinished?.Invoke(ScoreBoard.Winner);

                Action finalizarDuelo = () =>
                {
                    if (Application.isPlaying && !_modoGuionizadoExterno && PartidaCartasLauncher.IsActive)
                    {
                        PartidaCartasLauncher.CompleteMatch(ScoreBoard.Winner == ScoreBoard.Player);
                    }
                };

                if (!IntentarMostrarResultadoAleatorioBazaYContinuar(finalizarDuelo))
                {
                    finalizarDuelo();
                }
                return;
            }

            if (Application.isPlaying)
            {
                if (!IntentarMostrarResultadoAleatorioBazaYContinuar(EvaluarTurnoAutomaticoRival))
                {
                    EvaluarTurnoAutomaticoRival();
                }
            }
        }

        private void ActualizarHudPartida(bool mostrarAvisoTurnoSiCorresponde)
        {
            if (_marcadorGarbanzosView != null)
            {
                _marcadorGarbanzosView.ActualizarDesdeScoreBoard(ScoreBoard);
            }

            if (_botonesApuestasView != null)
            {
                _botonesApuestasView.ActualizarEstado(_currentHand, ScoreBoard.IsFinished, _envitDescartadoEnManoActual, _esperandoEleccionCarta);
            }

            if (_panelInfoPartidaView != null)
            {
                _panelInfoPartidaView.ActualizarDesdeMano(_currentHand);
            }

            if (_anunciosPartidaView != null && _currentHand != null && !ScoreBoard.IsFinished)
            {
                bool esTurnoLanzarJugador = _currentHand.Phase == HandPhase.AwaitingAction &&
                                            _currentHand.Turn == ScoreBoard.Player;

                if (esTurnoLanzarJugador)
                {
                    if (mostrarAvisoTurnoSiCorresponde && Application.isPlaying && _ultimoTurnoNotificado != ScoreBoard.Player)
                    {
                        _ultimoTurnoNotificado = ScoreBoard.Player;
                        _anunciosPartidaView.MostrarAvisoTurnoJugador();
                    }
                }
                else
                {
                    _ultimoTurnoNotificado = _currentHand.Turn;
                    _anunciosPartidaView.OcultarAvisoTurnoJugador();
                }
            }
        }

        private void ActualizarPermisosArrastreManoJugador()
        {
            if (_manoJugador == null) return;

            bool puedeJugarCarta = !_esperandoEleccionCarta &&
                (_currentHand == null ||
                 (!ScoreBoard.IsFinished &&
                  _currentHand.Phase == HandPhase.AwaitingAction &&
                  _currentHand.Turn == ScoreBoard.Player));

            int cartasLogicas = _currentHand != null
                ? _currentHand.GetHand(ScoreBoard.Player).Count
                : int.MaxValue;

            for (int i = 0; i < _manoJugador.transform.childCount; i++)
            {
                Transform child = _manoJugador.transform.GetChild(i);
                if (child == null) continue;
                CardInteraction interaction = child.GetComponent<CardInteraction>();
                if (interaction != null && !interaction.IsDragging)
                {
                    bool permitidaPorFiltro = true;
                    if (FiltroCartaJugadorPermitida != null)
                    {
                        CardRenderer renderer = child.GetComponent<CardRenderer>();
                        permitidaPorFiltro = renderer != null && renderer.Data != null && FiltroCartaJugadorPermitida(renderer.Data);
                    }

                    interaction.IsDraggable = puedeJugarCarta && (i < cartasLogicas) && permitidaPorFiltro;
                }
            }
        }

        private void EvaluarTurnoAutomaticoRival()
        {
            if (!_autoTurnoRival || _modoGuionizadoExterno || _esperandoEleccionCarta || !isActiveAndEnabled || _currentHand == null || ScoreBoard.IsFinished)
                return;

            bool tocaResponderApuestaRival = _currentHand.Phase == HandPhase.AwaitingBetResponse &&
                (_currentHand.WaitingForEnvitResponse
                    ? _currentHand.EnvitResponder == ScoreBoard.Opponent
                    : _currentHand.Bets.Responder == ScoreBoard.Opponent);

            bool tocaJugarCartaRival = _currentHand.Phase == HandPhase.AwaitingAction &&
                _currentHand.Turn == ScoreBoard.Opponent;

            if (tocaResponderApuestaRival || tocaJugarCartaRival)
            {
                if (_corutinaTurnoRival != null)
                    StopCoroutine(_corutinaTurnoRival);
                _corutinaTurnoRival = StartCoroutine(EjecutarTurnoRivalTrasPausaCoroutine());
            }
            else if (_corutinaTurnoRival != null)
            {
                StopCoroutine(_corutinaTurnoRival);
                _corutinaTurnoRival = null;
            }
        }

        private IEnumerator EjecutarTurnoRivalTrasPausaCoroutine()
        {
            float espera = Mathf.Max(0.15f, _retardoAccionRival);
            if (_corutinaAnimacionRoboRival != null)
            {
                espera = Mathf.Max(espera, 0.95f);
            }

            yield return new WaitForSeconds(espera);
            _corutinaTurnoRival = null;

            if (_currentHand == null || ScoreBoard.IsFinished)
                yield break;

            if (_currentHand.Phase == HandPhase.AwaitingBetResponse)
            {
                bool rivalResponde = _currentHand.WaitingForEnvitResponse
                    ? _currentHand.EnvitResponder == ScoreBoard.Opponent
                    : _currentHand.Bets.Responder == ScoreBoard.Opponent;

                if (rivalResponde)
                {
                    EjecutarRespuestaApuestaRival();
                }
                yield break;
            }

            if (_currentHand.Phase == HandPhase.AwaitingAction && _currentHand.Turn == ScoreBoard.Opponent)
            {
                CardModel cartaJugadorEnBaza = (_currentHand.CurrentTrucFirstSide == ScoreBoard.Player)
                    ? _currentHand.CurrentTrucFirstCard
                    : null;

                PlayerAction decision = NpcBrain.Decide(
                    NpcDecisionContext.FromScoreBoard(_currentHand, ScoreBoard, cartaJugadorEnBaza));
                if (decision != null && decision.Type != PlayerActionType.PlayCard)
                {
                    IntentarAplicarAccion(decision);
                    yield break;
                }

                int maxCount = Mathf.Min(_cartasEnManoRival.Count, _currentHand.GetHand(ScoreBoard.Opponent).Count);
                if (maxCount > 0)
                {
                    int indice = (decision != null && decision.Type == PlayerActionType.PlayCard)
                        ? Mathf.Clamp(decision.Value, 0, maxCount - 1)
                        : 0;
                    JugarCartaRivalEnIndice(indice);
                }
            }
        }

        private void EjecutarRespuestaApuestaRival()
        {
            if (_currentHand == null || _currentHand.Phase != HandPhase.AwaitingBetResponse)
                return;

            CardModel cartaJugadorEnBaza = (_currentHand.CurrentTrucFirstSide == ScoreBoard.Player)
                ? _currentHand.CurrentTrucFirstCard
                : null;

            PlayerAction decision = NpcBrain.Decide(
                NpcDecisionContext.FromScoreBoard(_currentHand, ScoreBoard, cartaJugadorEnBaza));
            if (decision == null)
            {
                decision = PlayerAction.Accept(ScoreBoard.Opponent);
            }

            IntentarAplicarAccion(decision);
        }

        private IEnumerator RepartirSiguienteManoTrasPausaCoroutine()
        {
            yield return new WaitForSeconds(Mathf.Max(0.4f, _retardoSiguienteMano));
            _corutinaSiguienteMano = null;

            if (_currentHand != null && _currentHand.Phase == HandPhase.Finished && !ScoreBoard.IsFinished)
            {
                RobarCartas();
            }
        }

        // ---------------------------------------------------------------------
        // ELECCIÓN DE EFECTOS DE CARTAS Y REYES (D20, EDWARD, REINA, PEÓN, FAKER, DORAEMON)
        // ---------------------------------------------------------------------

        private const float CardChoiceDialogYOffset = 185f;

        private void SincronizarEstadoPeonEnMano(IReadOnlyList<CardModel> mano, int side)
        {
            if (mano == null || side < 0 || side > 1) return;
            for (int i = 0; i < mano.Count; i++)
            {
                SincronizarEstadoPeonEnCarta(mano[i], side);
            }
        }

        private void SincronizarEstadoPeonEnCarta(CardModel carta, int side)
        {
            if (side < 0 || side > 1) return;
            if (carta?.Modifier is PeonAjedrezModifier peon)
            {
                peon.SetTrickWinsInDuel(_peonTrickWinsPorBando[side]);
            }
        }

        private void ActualizarProgresoPeonDesdeContexto(int side)
        {
            if (_currentHand?.Context == null || side < 0 || side > 1) return;

            int maxWins = _peonTrickWinsPorBando[side];
            IReadOnlyList<CardModel> jugadas = _currentHand.Context.GetPlayedCards(side);
            for (int i = 0; i < jugadas.Count; i++)
            {
                if (jugadas[i]?.Modifier is PeonAjedrezModifier peon && peon.TrickWinsInDuel > maxWins)
                {
                    maxWins = peon.TrickWinsInDuel;
                }
            }

            if (maxWins != _peonTrickWinsPorBando[side])
            {
                _peonTrickWinsPorBando[side] = maxWins;
                SincronizarEstadoPeonEnMano(_currentHand.GetHand(side), side);
            }
        }

        private bool IniciarEleccionesInicioDeMano()
        {
            if (_currentHand == null) return false;

            var pendientes = new Queue<Action<Action>>();

            IReadOnlyList<CardModel> manoJugador = _currentHand.GetHand(ScoreBoard.Player);
            for (int i = 0; i < manoJugador.Count; i++)
            {
                if (manoJugador[i]?.Modifier is EdwardElricModifier edward)
                {
                    EdwardElricModifier edRef = edward;
                    pendientes.Enqueue(next => AbrirEleccionEdwardElricIndividual(edRef, next));
                }
            }

            if (!_doraemonOfrecidoEnDuelo &&
                _currentHand.Turn == ScoreBoard.Player &&
                (_currentHand.Context == null || !_currentHand.Context.IsKingDisabled(ScoreBoard.Player)))
            {
                DoraemonPocketModifier doraemon = BuscarDoraemonDisponibleJugador();
                if (doraemon != null)
                {
                    _doraemonOfrecidoEnDuelo = true;
                    DoraemonPocketModifier doraemonRef = doraemon;
                    pendientes.Enqueue(next => AbrirEleccionDoraemon(doraemonRef, "Guardar para\nmás tarde", next));
                }
            }

            if (pendientes.Count == 0)
            {
                return false;
            }

            int gen = ++_eleccionCartaGeneration;
            _esperandoEleccionCarta = true;
            _anunciosPartidaView?.OcultarAvisoTurnoJugador();
            _anunciosPartidaView?.OcultarAnuncioGanador();
            ActualizarPermisosArrastreManoJugador();
            ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
            OnHandStateChanged?.Invoke(_currentHand);

            void EjecutarSiguiente()
            {
                if (gen != _eleccionCartaGeneration || _currentHand == null) return;

                if (pendientes.Count > 0)
                {
                    Action<Action> paso = pendientes.Dequeue();
                    paso(EjecutarSiguiente);
                    return;
                }

                _esperandoEleccionCarta = false;
                ActualizarPermisosArrastreManoJugador();
                ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: true);
                OnHandStateChanged?.Invoke(_currentHand);
                EvaluarTurnoAutomaticoRival();
            }

            EjecutarSiguiente();
            return true;
        }

        private void AbrirEleccionEdwardElricIndividual(EdwardElricModifier edward, Action onComplete)
        {
            if (edward == null || _currentHand == null)
            {
                onComplete?.Invoke();
                return;
            }

            bool gestionPropia = onComplete == null;
            int gen = gestionPropia ? ++_eleccionCartaGeneration : _eleccionCartaGeneration;
            if (gestionPropia)
            {
                _esperandoEleccionCarta = true;
                _anunciosPartidaView?.OcultarAvisoTurnoJugador();
                _anunciosPartidaView?.OcultarAnuncioGanador();
                ActualizarPermisosArrastreManoJugador();
                ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
            }

            EquivalentExchangeMode modoOriginal = edward.Mode;
            edward.Mode = EquivalentExchangeMode.BoostEnvitReducePower;
            int envitConBono = _currentHand.PlayerEnvit;
            edward.Mode = EquivalentExchangeMode.BoostPowerReduceEnvit;
            int envitConPenalizacion = _currentHand.PlayerEnvit;
            edward.Mode = modoOriginal;

            string mensaje = "Edward Elric · Intercambio equivalente\nAntes del Envit, elige el efecto para esta mano:";

            string[] opciones =
            {
                $"+2 Envit ({envitConBono})\n-1 nivel",
                $"+1 nivel\n-2 Envit ({envitConPenalizacion})"
            };

            ConfirmDialog.Choose(mensaje, opciones, idx =>
            {
                if (gen != _eleccionCartaGeneration || _currentHand == null) return;

                edward.Mode = idx == 0
                    ? EquivalentExchangeMode.BoostEnvitReducePower
                    : EquivalentExchangeMode.BoostPowerReduceEnvit;

                if (gestionPropia)
                {
                    _esperandoEleccionCarta = false;
                    ActualizarPermisosArrastreManoJugador();
                    ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
                    OnHandStateChanged?.Invoke(_currentHand);
                    EvaluarTurnoAutomaticoRival();
                }
                else
                {
                    ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
                    onComplete?.Invoke();
                }
            }, cancelIndex: -1, dimBackground: false, panelYOffset: CardChoiceDialogYOffset);
        }

        private bool CartaJugadorSilenciadaPorPikachu()
        {
            if (_currentHand == null) return false;
            if (_currentHand.Context != null && _currentHand.Context.IsNextCardSilenced(ScoreBoard.Player))
                return true;

            if (_currentHand.CurrentTrucFirstSide == ScoreBoard.Opponent &&
                _currentHand.CurrentTrucFirstCard?.Modifier is PikachuShockModifier &&
                (_currentHand.Context == null || !_currentHand.Context.IsNextCardSilenced(ScoreBoard.Opponent)))
            {
                return true;
            }

            return false;
        }

        private bool IntentarAbrirEleccionAlJugar(CardModel cartaModeloJugada, int indiceJugado, int bazasAntes)
        {
            if (cartaModeloJugada?.Modifier == null || _currentHand == null)
                return false;

            if (CartaJugadorSilenciadaPorPikachu())
                return false;

            string mensaje = null;
            string[] opciones = null;
            Action<int> aplicarEleccion = null;

            if (cartaModeloJugada.Modifier is DadoD20Modifier dado)
            {
                mensaje = "Dado de veinte caras · Tirada decisiva\nElige cómo jugar esta carta:";
                opciones = new[]
                {
                    "Subir 1 nivel\nseguro (+1)",
                    "Lanzar d20\n(-1 / +1 / +3)"
                };
                aplicarEleccion = idx => dado.UseSafeBonus = (idx == 0);
            }
            else if (cartaModeloJugada.Modifier is ReinaAjedrezModifier reina)
            {
                mensaje = "Reina de ajedrez · Libertad de movimiento\nElige el efecto para esta jugada:";
                opciones = new[]
                {
                    "Subir 1 nivel\n(esta baza)",
                    "Escudo frente\na bajadas",
                    "Siguiente carta\n+1 nivel"
                };
                aplicarEleccion = idx =>
                {
                    reina.Mode = idx switch
                    {
                        1 => ChessQueenMode.ShieldPenalty,
                        2 => ChessQueenMode.AssistNextCard,
                        _ => ChessQueenMode.BoostSelf
                    };
                };
            }
            else if (cartaModeloJugada.Modifier is PeonAjedrezModifier peon && peon.IsPromoted)
            {
                mensaje = "Peón de ajedrez · Coronación\nTu Peón está coronado. Elige su efecto:";
                opciones = new[]
                {
                    "Subir 1 nivel\n(esta baza)",
                    "Escudo frente\na bajadas"
                };
                aplicarEleccion = idx =>
                {
                    peon.PromotionChoice = idx == 1
                        ? PawnPromotionChoice.PenaltyShield
                        : PawnPromotionChoice.BonusPower;
                };
            }
            else if (cartaModeloJugada.Modifier is FakerReadModifier faker && _currentHand.CurrentTrucFirstCard == null)
            {
                mensaje = "Faker · Lectura perfecta\nAbres la baza. Predice el palo de la carta rival (+2 niveles si aciertas):";
                Suit[] allSuits = SuitExtensions.All;
                opciones = new string[allSuits.Length];
                for (int s = 0; s < allSuits.Length; s++)
                {
                    opciones[s] = allSuits[s].DisplayName();
                }
                aplicarEleccion = idx =>
                {
                    Suit palo = (idx >= 0 && idx < allSuits.Length) ? allSuits[idx] : Suit.Oros;
                    faker.SetPrediction(palo);
                };
            }

            if (aplicarEleccion == null)
                return false;

            int gen = ++_eleccionCartaGeneration;
            _esperandoEleccionCarta = true;
            _anunciosPartidaView?.OcultarAvisoTurnoJugador();
            _anunciosPartidaView?.OcultarAnuncioGanador();
            ActualizarPermisosArrastreManoJugador();
            ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);

            ConfirmDialog.Choose(mensaje, opciones, idx =>
            {
                if (gen != _eleccionCartaGeneration || _currentHand == null) return;

                aplicarEleccion(idx);

                if (cartaModeloJugada.Modifier is DadoD20Modifier dadoElegido && !dadoElegido.UseSafeBonus)
                {
                    int tirada = dadoElegido.RollNow(_currentHand.Context?.Rng);
                    _resultadosAleatoriosAnunciados.Add(dadoElegido);
                    ConfirmDialog.Show(
                        $"Dado de veinte caras · Tirada d20\n{DadoD20Modifier.FormatRollSummary(tirada)}",
                        "Vale",
                        onClosed: () =>
                        {
                            if (gen != _eleccionCartaGeneration || _currentHand == null) return;
                            _esperandoEleccionCarta = false;
                            AplicarJugadaCartaJugadorEnTrucHand(indiceJugado, cartaModeloJugada, bazasAntes, reproducirSfx: false);
                        },
                        dimBackground: false,
                        panelYOffset: CardChoiceDialogYOffset);
                    return;
                }

                _esperandoEleccionCarta = false;
                AplicarJugadaCartaJugadorEnTrucHand(indiceJugado, cartaModeloJugada, bazasAntes, reproducirSfx: false);
            }, cancelIndex: -1, dimBackground: false, panelYOffset: CardChoiceDialogYOffset);

            return true;
        }

        private bool IntentarMostrarResultadoAleatorioBazaYContinuar(Action onContinue, bool huboRescateRey = false)
        {
            if (!Application.isPlaying || _modoGuionizadoExterno || _currentHand?.Context == null)
                return false;

            string aviso = ConstruirAvisoResultadoAleatorioBaza(huboRescateRey);
            if (string.IsNullOrEmpty(aviso))
                return false;

            int gen = ++_eleccionCartaGeneration;
            _esperandoEleccionCarta = true;
            _anunciosPartidaView?.OcultarAvisoTurnoJugador();
            ActualizarPermisosArrastreManoJugador();
            ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);

            ConfirmDialog.Show(
                aviso,
                "Vale",
                onClosed: () =>
                {
                    if (gen != _eleccionCartaGeneration) return;
                    _esperandoEleccionCarta = false;
                    ActualizarPermisosArrastreManoJugador();
                    ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
                    onContinue?.Invoke();
                },
                dimBackground: false,
                panelYOffset: CardChoiceDialogYOffset);

            return true;
        }

        private string ConstruirAvisoResultadoAleatorioBaza(bool huboRescateRey = false)
        {
            if (_currentHand?.Context == null) return null;

            var lineas = new List<string>(2);
            RecogerResultadosAleatoriosDeBando(ScoreBoard.Player, lineas, huboRescateRey);
            RecogerResultadosAleatoriosDeBando(ScoreBoard.Opponent, lineas, huboRescateRey);

            return lineas.Count > 0 ? string.Join("\n\n", lineas) : null;
        }

        private void RecogerResultadosAleatoriosDeBando(int side, List<string> destino, bool huboRescateRey)
        {
            IReadOnlyList<CardModel> jugadas = _currentHand.Context.GetPlayedCards(side);
            if (jugadas == null) return;

            bool esJugador = side == ScoreBoard.Player;
            for (int i = 0; i < jugadas.Count; i++)
            {
                ICardModifier mod = jugadas[i]?.Modifier;
                if (mod == null || _resultadosAleatoriosAnunciados.Contains(mod)) continue;

                if (mod is DadoD20Modifier dado && !dado.UseSafeBonus && dado.LastRoll > 0)
                {
                    _resultadosAleatoriosAnunciados.Add(mod);
                    string quien = esJugador ? "Dado de veinte caras · Tirada d20" : "Dado de veinte caras (Rival) · Tirada d20";
                    destino.Add($"{quien}\n{DadoD20Modifier.FormatRollSummary(dado.LastRoll)}");
                }
                else if (mod is CoinFlipModifier moneda && moneda.LastFlipWasCara.HasValue)
                {
                    _resultadosAleatoriosAnunciados.Add(mod);
                    bool cara = moneda.LastFlipWasCara.Value;
                    string resultadoTexto = esJugador
                        ? (cara ? "¡Ha salido CARA! Ganas esta mano al instante." : "Ha salido CRUZ. Pierdes esta mano al instante.")
                        : (cara ? "El rival sacó CARA. Gana esta mano al instante." : "El rival sacó CRUZ. ¡Ganas esta mano al instante!");
                    if (huboRescateRey)
                    {
                        resultadoTexto += "\n¡Tu Rey pasivo evitó la derrota del duelo!";
                    }
                    destino.Add($"El 50/50 · Lanzamiento de moneda\n{resultadoTexto}");
                }
            }
        }

        private DoraemonPocketModifier BuscarDoraemonDisponibleJugador()
        {
            List<CardModel> reyes = ObtenerModelosReyesJugador();
            for (int i = 0; i < reyes.Count; i++)
            {
                if (reyes[i]?.Modifier is DoraemonPocketModifier doraemon && doraemon.IsAvailableThisDuel)
                {
                    return doraemon;
                }
            }
            return null;
        }

        private CardModel ObtenerModeloReyJugadorEnSlot(int slotIndex)
        {
            CardData targetData = slotIndex == 0 ? _reyEspadasData : (slotIndex == 1 ? _reyOrosData : null);
            if (targetData == null) return null;

            List<CardModel> reyes = ObtenerModelosReyesJugador();
            for (int i = 0; i < reyes.Count; i++)
            {
                CardModel rey = reyes[i];
                if (rey == null) continue;
                if (!string.IsNullOrWhiteSpace(targetData.id) &&
                    string.Equals(rey.Id, targetData.id, StringComparison.OrdinalIgnoreCase))
                {
                    return rey;
                }
                if (!string.IsNullOrWhiteSpace(targetData.name) &&
                    string.Equals(rey.Id, targetData.name, StringComparison.OrdinalIgnoreCase))
                {
                    return rey;
                }
            }

            return slotIndex >= 0 && slotIndex < reyes.Count ? reyes[slotIndex] : null;
        }

        private void AlPulsarReyJugador(int slotIndex)
        {
            if (!Application.isPlaying || _modoGuionizadoExterno || _currentHand == null || ScoreBoard.IsFinished)
                return;
            if (_esperandoEleccionCarta || ConfirmDialog.IsOpen || ConfirmDialog.ClosedThisFrame)
                return;
            if (_currentHand.Phase != HandPhase.AwaitingAction || _currentHand.Turn != ScoreBoard.Player)
                return;
            if (_currentHand.Context != null && _currentHand.Context.IsKingDisabled(ScoreBoard.Player))
                return;

            CardModel rey = ObtenerModeloReyJugadorEnSlot(slotIndex);
            if (rey?.Modifier == null) return;

            if (rey.Modifier is DoraemonPocketModifier doraemon && doraemon.IsAvailableThisDuel)
            {
                SfxPlayer.PlayButtonClick();
                int gen = ++_eleccionCartaGeneration;
                _esperandoEleccionCarta = true;
                _anunciosPartidaView?.OcultarAvisoTurnoJugador();
                _anunciosPartidaView?.OcultarAnuncioGanador();
                ActualizarPermisosArrastreManoJugador();
                ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);

                AbrirEleccionDoraemon(doraemon, "Cancelar", () =>
                {
                    if (gen != _eleccionCartaGeneration || _currentHand == null) return;
                    _esperandoEleccionCarta = false;
                    ActualizarPermisosArrastreManoJugador();
                    ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
                    OnHandStateChanged?.Invoke(_currentHand);
                });
                return;
            }

            if (rey.Modifier is JengaTowerModifier jenga && jenga.CurrentBlocks >= JengaTowerModifier.BlocksToCashOut)
            {
                SfxPlayer.PlayButtonClick();
                int gen = ++_eleccionCartaGeneration;
                _esperandoEleccionCarta = true;
                _anunciosPartidaView?.OcultarAvisoTurnoJugador();
                ActualizarPermisosArrastreManoJugador();
                ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);

                ConfirmDialog.Ask(
                    $"Jenga · Una planta más\nTienes {jenga.CurrentBlocks} bloques apilados. ¿Cobrar la torre para subir 2 niveles a tu próxima carta?",
                    "Cobrar (+2)",
                    "Guardar",
                    onYes: () =>
                    {
                        if (gen != _eleccionCartaGeneration || _currentHand == null) return;
                        if (jenga.TryCashOut(ScoreBoard.Player, _currentHand.Context))
                        {
                            _anunciosPartidaView?.MostrarAvisoTurnoJugador("Jenga: próxima carta +2 niveles");
                        }
                    },
                    onClosed: () =>
                    {
                        if (gen != _eleccionCartaGeneration || _currentHand == null) return;
                        _esperandoEleccionCarta = false;
                        ActualizarPermisosArrastreManoJugador();
                        ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
                        OnHandStateChanged?.Invoke(_currentHand);
                    },
                    dimBackground: false,
                    panelYOffset: CardChoiceDialogYOffset);
            }
        }

        private void AbrirEleccionDoraemon(DoraemonPocketModifier doraemon, string cancelarLabel, Action onComplete)
        {
            if (doraemon == null || !doraemon.IsAvailableThisDuel || _currentHand == null)
            {
                onComplete?.Invoke();
                return;
            }

            int gen = _eleccionCartaGeneration;
            string mensaje = "Doraemon · Bolsillo de herramientas\nElige una herramienta (1 vez por duelo):";
            string[] opciones =
            {
                "Robar 1 carta\nextra",
                "Revelar carta\nrival",
                "Escudo 1ª carta\n(sin bajadas)",
                cancelarLabel
            };

            ConfirmDialog.Choose(mensaje, opciones, idx =>
            {
                if (gen != _eleccionCartaGeneration || _currentHand == null) return;

                if (idx == 0)
                {
                    EjecutarDoraemonRobarCartaExtra(doraemon, gen, onComplete);
                    return;
                }

                if (idx == 1)
                {
                    doraemon.UseGadget(ScoreBoard.Player, _currentHand.Context, DoraemonGadget.RevealOpponentCard);
                    string cartaRivalTexto = ObtenerTextoSiguienteCartaRival();
                    ConfirmDialog.Show(
                        $"Bolsillo de Doraemon · Visión rival\nLa siguiente carta que jugará el rival es:\n{cartaRivalTexto}",
                        "Vale",
                        onClosed: () =>
                        {
                            if (gen != _eleccionCartaGeneration || _currentHand == null) return;
                            onComplete?.Invoke();
                        },
                        dimBackground: false,
                        panelYOffset: CardChoiceDialogYOffset);
                    return;
                }

                if (idx == 2)
                {
                    doraemon.UseGadget(ScoreBoard.Player, _currentHand.Context, DoraemonGadget.ProtectFirstCard);
                    _anunciosPartidaView?.MostrarAvisoTurnoJugador("Doraemon: escudo frente a bajadas activo");
                    onComplete?.Invoke();
                    return;
                }

                // Guardar para más tarde / Cancelar
                onComplete?.Invoke();
            }, cancelIndex: 3, dimBackground: false, panelYOffset: CardChoiceDialogYOffset);
        }

        private void EjecutarDoraemonRobarCartaExtra(DoraemonPocketModifier doraemon, int gen, Action onComplete)
        {
            if (_barajaJugador == null || _currentHand == null)
            {
                onComplete?.Invoke();
                return;
            }

            doraemon.UseGadget(ScoreBoard.Player, _currentHand.Context, DoraemonGadget.SwapCard);

            if (_barajaJugador.RemainingCards == 0)
            {
                _barajaJugador.InitializeDeck();
            }

            CardData cartaExtra = _barajaJugador.DrawCardData();
            if (cartaExtra == null)
            {
                onComplete?.Invoke();
                return;
            }

            CardModel modeloExtra = ModeloCartaJugador(cartaExtra);
            IReadOnlyList<CardModel> manoActual = _currentHand.GetHand(ScoreBoard.Player);
            int count = Mathf.Min(_cartasEnManoJugador.Count, manoActual.Count);
            if (count <= 0)
            {
                onComplete?.Invoke();
                return;
            }

            string[] opciones = new string[count + 1];
            for (int i = 0; i < count; i++)
            {
                opciones[i] = $"Cambiar\n{CardNames.Short(manoActual[i])}";
            }
            opciones[count] = "Descartar\nrobada";

            string mensaje = $"Bolsillo de Doraemon · Carta extra\nHas robado: {CardNames.Short(modeloExtra)}\nElige qué carta de tu mano sustituir:";
            ConfirmDialog.Choose(mensaje, opciones, idx =>
            {
                if (gen != _eleccionCartaGeneration || _currentHand == null) return;

                if (idx >= 0 && idx < count && ReemplazarCartaEnManoJugador(idx, cartaExtra, out CardModel modeloInsertado))
                {
                    if (_currentHand.CanCallEnvit && modeloInsertado?.Modifier is EdwardElricModifier edwardNuevo)
                    {
                        AbrirEleccionEdwardElricIndividual(edwardNuevo, onComplete);
                        return;
                    }
                }

                onComplete?.Invoke();
            }, cancelIndex: count, dimBackground: false, panelYOffset: CardChoiceDialogYOffset);
        }

        private bool ReemplazarCartaEnManoJugador(int indice, CardData nueva, out CardModel modeloNueva)
        {
            modeloNueva = null;
            if (_currentHand == null || _manoJugador == null || nueva == null) return false;
            if (indice < 0 || indice >= _cartasEnManoJugador.Count || indice >= _currentHand.GetHand(ScoreBoard.Player).Count)
                return false;

            CardData anterior = _cartasEnManoJugador[indice];
            modeloNueva = ModeloCartaJugador(nueva);
            SincronizarEstadoPeonEnCarta(modeloNueva, ScoreBoard.Player);

            if (!_currentHand.TryReplaceCard(ScoreBoard.Player, indice, modeloNueva))
                return false;

            _cartasEnManoJugador[indice] = nueva;
            PrepararCartasAlInicioDeMano(_currentHand.GetHand(ScoreBoard.Player));

            CardInteraction vistaAnterior = BuscarCartaEnManoJugador(anterior);
            if (vistaAnterior != null)
            {
                _manoJugador.RemoveCard(vistaAnterior);
                vistaAnterior.gameObject.SetActive(false);
                vistaAnterior.transform.SetParent(null, false);
                Destroy(vistaAnterior.gameObject);
            }

            CardInteraction vistaNueva = CrearCartaEnManoJugador(nueva);
            if (vistaNueva != null)
            {
                ConfigurarCartaEspanyola(vistaNueva.gameObject, nueva);
                vistaNueva.transform.localPosition = new Vector3(-1360f, -360f, 0f);
                vistaNueva.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            }

            ActualizarArcoMano(snapImmediately: false);
            ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
            SfxPlayer.PlayDealCard();
            OnHandStateChanged?.Invoke(_currentHand);
            return true;
        }

        private string ObtenerTextoSiguienteCartaRival()
        {
            if (_currentHand == null) return "desconocida";
            IReadOnlyList<CardModel> manoRival = _currentHand.GetHand(ScoreBoard.Opponent);
            if (manoRival == null || manoRival.Count == 0) return "sin cartas en mano";

            int indice = ElegirIndiceCartaRivalSegunTrucHand();
            if (indice < 0 || indice >= manoRival.Count) indice = 0;
            return CardNames.Short(manoRival[indice]);
        }

        private void ConfigurarEdwardElricRivalAlInicioDeMano(IReadOnlyList<CardModel> manoRival)
        {
            if (manoRival == null || _currentHand == null) return;
            for (int i = 0; i < manoRival.Count; i++)
            {
                if (manoRival[i]?.Modifier is EdwardElricModifier edward)
                {
                    edward.Mode = EquivalentExchangeMode.BoostEnvitReducePower;
                    int envitConBono = _currentHand.OpponentEnvit;
                    edward.Mode = envitConBono >= 24
                        ? EquivalentExchangeMode.BoostEnvitReducePower
                        : EquivalentExchangeMode.BoostPowerReduceEnvit;
                }
            }
        }

        private void ConfigurarEleccionIaParaCarta(CardModel cartaRival)
        {
            if (cartaRival?.Modifier == null || _currentHand == null) return;

            TrucContext ctx = _currentHand.Context;
            CardModel cartaJugadorEnMesa = _currentHand.CurrentTrucFirstSide == ScoreBoard.Player
                ? _currentHand.CurrentTrucFirstCard
                : null;

            if (cartaRival.Modifier is DadoD20Modifier dado)
            {
                if (cartaJugadorEnMesa != null)
                {
                    int poderSeguro = TrucPowerTable.GetPower(cartaRival) + 10;
                    int poderJugador = TrucPowerTable.GetPower(cartaJugadorEnMesa);
                    dado.UseSafeBonus = poderSeguro >= poderJugador;
                }
                else
                {
                    dado.UseSafeBonus = ScoreBoard.OpponentScore >= ScoreBoard.PlayerScore;
                }
            }
            else if (cartaRival.Modifier is ReinaAjedrezModifier reina)
            {
                if (ctx != null && ctx.GetPendingPowerPenalty(ScoreBoard.Opponent) > 0)
                {
                    reina.Mode = ChessQueenMode.ShieldPenalty;
                }
                else if (cartaJugadorEnMesa != null &&
                         TrucPowerTable.GetPower(cartaRival) + ReinaAjedrezModifier.BonusPower < TrucPowerTable.GetPower(cartaJugadorEnMesa))
                {
                    reina.Mode = ChessQueenMode.AssistNextCard;
                }
                else
                {
                    reina.Mode = ChessQueenMode.BoostSelf;
                }
            }
            else if (cartaRival.Modifier is PeonAjedrezModifier peon && peon.IsPromoted)
            {
                peon.PromotionChoice = (ctx != null && ctx.GetPendingPowerPenalty(ScoreBoard.Opponent) > 0)
                    ? PawnPromotionChoice.PenaltyShield
                    : PawnPromotionChoice.BonusPower;
            }
            else if (cartaRival.Modifier is FakerReadModifier faker && _currentHand.CurrentTrucFirstCard == null)
            {
                Suit[] allSuits = SuitExtensions.All;
                int roll = ctx?.Rng != null ? ctx.Rng.Next(allSuits.Length) : UnityEngine.Random.Range(0, allSuits.Length);
                faker.SetPrediction(allSuits[roll]);
            }
        }

        // ---------------------------------------------------------------------
        // API DE CONTROL GUIONIZADO (TUTORIAL)
        // ---------------------------------------------------------------------

        /// <summary>
        /// Reinicia marcador, estado de partida y mesa sin repartir cartas automáticamente.
        /// </summary>
        public void ReiniciarEstadoCoreSinRepartir()
        {
            CancelarCorutinasPartida();
            LimpiarAnimacionRoboRival();
            LimpiarZonaJuegoCompleta();
            LimpiarManoJugador();
            _cartasEnManoRival.Clear();
            InicializarPartidaCore();
            _currentHand = null;
            if (_anunciosPartidaView != null) _anunciosPartidaView.OcultarTodosInmediato();
            ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
        }

        /// <summary>
        /// Elimina y oculta todos los Reyes (jugador y rival) para comenzar una partida puramente clásica.
        /// </summary>
        public void OcultarYVaciarReyes()
        {
            _reyEspadasData = null;
            _reyOrosData = null;
            _reyesRivalData.Clear();
            _modelosReyesJugador = new List<CardModel>();
            _modelosReyesRival = new List<CardModel>();

            if (_reyEspadasRenderer != null) _reyEspadasRenderer.gameObject.SetActive(false);
            if (_reyOrosRenderer != null) _reyOrosRenderer.gameObject.SetActive(false);

            if (_currentHand != null && _currentHand.Context != null)
            {
                _currentHand.Context.SetActiveKings(ScoreBoard.Player, _modelosReyesJugador);
                _currentHand.Context.SetActiveKings(ScoreBoard.Opponent, _modelosReyesRival);
                ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
            }
        }

        /// <summary>
        /// Asigna y muestra (o oculta) uno de los 2 Reyes pasivos del jugador en directo.
        /// slotIndex 0 = primer hueco (arriba/izquierda), slotIndex 1 = segundo hueco.
        /// </summary>
        public void EstablecerReyJugador(int slotIndex, CardData reyData, bool visible = true)
        {
            CardRenderer renderer = slotIndex == 0 ? _reyEspadasRenderer : _reyOrosRenderer;
            if (renderer != null)
            {
                Transform contenedor = renderer.transform.parent;
                if (contenedor != null && visible && reyData != null && !contenedor.gameObject.activeSelf)
                {
                    contenedor.gameObject.SetActive(true);
                }
                renderer.gameObject.SetActive(visible && reyData != null);
            }

            CambiarRey(slotIndex, reyData);

            if (renderer != null && renderer.transform.parent is RectTransform contRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(contRect);
            }
        }

        /// <summary>
        /// Reparte exactamente las 3 cartas indicadas al jugador y al rival, abriendo el bando <paramref name="openingSide"/>.
        /// </summary>
        public void RepartirManoGuionizada(
            IReadOnlyList<CardData> manoJugador,
            IReadOnlyList<CardData> manoRival,
            int openingSide)
        {
            if (manoJugador == null || manoJugador.Count < 3 || manoRival == null || manoRival.Count < 3)
            {
                Debug.LogWarning("[PartidaCartasManager] RepartirManoGuionizada requiere 3 cartas para jugador y 3 para rival.");
                return;
            }

            CancelarCorutinasPartida();
            VincularReferenciasMano();

            if (_manoJugador == null)
            {
                Debug.LogWarning("[PartidaCartasManager] Falta asignar ManoJugador.");
                return;
            }

            GameObject prefab = (_barajaJugador != null && _barajaJugador.CardPrefab != null)
                ? _barajaJugador.CardPrefab
                : (_barajaRival != null ? _barajaRival.CardPrefab : null);

            if (prefab == null)
            {
                Debug.LogWarning("[PartidaCartasManager] No se encontró el prefab de carta en las barajas.");
                return;
            }

            LimpiarZonaJuegoCompleta();
            LimpiarManoJugador();
            LimpiarAnimacionRoboRival();
            _cartasEnManoRival.Clear();

            List<CardInteraction> cartasInstanciadas = new List<CardInteraction>(manoJugador.Count);

            for (int c = 0; c < manoJugador.Count; c++)
            {
                CardData datosCarta = manoJugador[c];
                if (datosCarta == null) continue;

                GameObject nuevaCarta = Instantiate(prefab, _manoJugador.transform);
                CardInteraction interaction = nuevaCarta.GetComponent<CardInteraction>();
                if (interaction != null)
                {
                    _manoJugador.RegisterCard(interaction);
                }

                ConfigurarCartaEspanyola(nuevaCarta, datosCarta);
                _cartasEnManoJugador.Add(datosCarta);
                if (interaction != null) cartasInstanciadas.Add(interaction);
            }

            if (Application.isPlaying)
            {
                ActualizarArcoMano(snapImmediately: false);

                Vector3 posInicialAbajoIzquierda = new Vector3(-1360f, -360f, 0f);
                Quaternion rotInicial = Quaternion.Euler(0f, 0f, 25f);

                for (int c = 0; c < cartasInstanciadas.Count; c++)
                {
                    CardInteraction carta = cartasInstanciadas[c];
                    if (carta == null) continue;

                    carta.transform.localPosition = posInicialAbajoIzquierda;
                    carta.transform.localRotation = rotInicial;
                    carta.MovementDelay = c * 0.10f;

                    Transform visuals = carta.transform.Find("Visuals");
                    if (visuals != null)
                    {
                        visuals.localPosition = Vector3.zero;
                        visuals.localRotation = Quaternion.identity;
                    }
                }

                bool rebarajo = _esPrimeraManoPartida;
                _esPrimeraManoPartida = false;
                IniciarAudioReparto(cartasInstanciadas.Count, rebarajo);
            }
            else
            {
                ActualizarArcoMano(snapImmediately: true);
            }

            for (int c = 0; c < manoRival.Count; c++)
            {
                if (manoRival[c] != null) _cartasEnManoRival.Add(manoRival[c]);
            }

            if (Application.isPlaying && isActiveAndEnabled)
            {
                _corutinaAnimacionRoboRival = StartCoroutine(AnimarRoboCartasRivalCoroutine(_cartasEnManoRival.Count));
            }

            _nextOpeningSide = openingSide;
            InicializarManoTrucActual();
        }

        /// <summary>
        /// Hace que el rival juegue una carta específica de su mano oculta.
        /// </summary>
        public bool EjecutarCartaRivalGuionizada(CardData carta)
        {
            if (carta == null) return false;
            int idx = _cartasEnManoRival.IndexOf(carta);
            if (idx < 0)
            {
                for (int i = 0; i < _cartasEnManoRival.Count; i++)
                {
                    if (_cartasEnManoRival[i] != null &&
                        (string.Equals(_cartasEnManoRival[i].id, carta.id, StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(_cartasEnManoRival[i].name, carta.name, StringComparison.OrdinalIgnoreCase)))
                    {
                        idx = i;
                        break;
                    }
                }
            }

            return idx >= 0 && JugarCartaRivalEnIndice(idx);
        }

        /// <summary>
        /// Hace que el rival ejecute una acción de apuesta o respuesta guionizada.
        /// </summary>
        public bool EjecutarAccionRivalGuionizada(PlayerAction accion)
        {
            return IntentarAplicarAccion(accion);
        }

        /// <summary>
        /// Recalcula permisos de arrastre de mano y estado de los botones del HUD (útil al cambiar filtros del tutorial).
        /// </summary>
        public void RefrescarPermisosYHud()
        {
            ActualizarPermisosArrastreManoJugador();
            ActualizarHudPartida(mostrarAvisoTurnoSiCorresponde: false);
        }

        /// <summary>
        /// Busca en la mano visual del jugador el componente <see cref="CardInteraction"/> asociado a <paramref name="data"/>.
        /// </summary>
        public CardInteraction BuscarCartaEnManoJugador(CardData data)
        {
            if (_manoJugador == null || data == null) return null;

            CardInteraction fallback = null;
            for (int i = 0; i < _manoJugador.transform.childCount; i++)
            {
                Transform child = _manoJugador.transform.GetChild(i);
                if (child == null) continue;
                CardRenderer renderer = child.GetComponent<CardRenderer>();
                if (renderer == null || renderer.Data == null) continue;

                if (renderer.Data == data)
                    return child.GetComponent<CardInteraction>();

                if (fallback == null &&
                    (string.Equals(renderer.Data.id, data.id, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(renderer.Data.name, data.name, StringComparison.OrdinalIgnoreCase)))
                {
                    fallback = child.GetComponent<CardInteraction>();
                }
            }

            return fallback;
        }

        /// <summary>
        /// Devuelve la carta superior actual en <c>Centro_ZonaJuego</c> (por ejemplo, la última carta jugada por el rival).
        /// </summary>
        public CardInteraction ObtenerCartaSuperiorEnMesa()
        {
            if (_zonaJuegoCentral == null || _zonaJuegoCentral.DroppedCards == null || _zonaJuegoCentral.DroppedCards.Count == 0)
                return null;

            for (int i = _zonaJuegoCentral.DroppedCards.Count - 1; i >= 0; i--)
            {
                if (_zonaJuegoCentral.DroppedCards[i] != null)
                    return _zonaJuegoCentral.DroppedCards[i];
            }

            return null;
        }

#if UNITY_EDITOR
        [ContextMenu("Crear/Actualizar Botones de Prueba")]
        public void ConfigurarBotonesPruebaEnEscena()
        {
            if (_manoJugador == null || _manoJugador.transform.parent == null) return;

            Transform zonaJuego = _manoJugador.transform.parent;
            Transform contenedor = zonaJuego.Find("Contenedor_Botones_Prueba");
            if (!_mostrarBotonesPrueba)
            {
                if (contenedor != null)
                {
                    contenedor.gameObject.SetActive(false);
                }
                return;
            }

            if (contenedor == null)
            {
                GameObject contObj = new GameObject("Contenedor_Botones_Prueba", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                contObj.transform.SetParent(zonaJuego, false);
                contenedor = contObj.transform;
            }
            contenedor.gameObject.SetActive(true);

            RectTransform contRect = contenedor.GetComponent<RectTransform>();
            contRect.anchorMin = new Vector2(0.5f, 1f);
            contRect.anchorMax = new Vector2(0.5f, 1f);
            contRect.pivot = new Vector2(0.5f, 1f);
            contRect.anchoredPosition = new Vector2(0f, -24f);
            contRect.sizeDelta = new Vector2(860f, 56f);
            contRect.localScale = Vector3.one;

            HorizontalLayoutGroup layout = contenedor.GetComponent<HorizontalLayoutGroup>();
            if (layout != null)
            {
                layout.spacing = 20f;
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
            }

            _botonPruebaRobarPorDefecto = CrearOActualizarBotonPrueba(
                contenedor,
                "Boton_Prueba_RobarMano",
                "Robar Mano (3)",
                new Color(0.16f, 0.48f, 0.32f, 1f));

            _botonPruebaRobarSeis = CrearOActualizarBotonPrueba(
                contenedor,
                "Boton_Prueba_Robar6Cartas",
                "Robar 6 Cartas",
                new Color(0.22f, 0.36f, 0.62f, 1f));

            _botonPruebaRivalJugarCarta = CrearOActualizarBotonPrueba(
                contenedor,
                "Boton_Prueba_RivalJugarCarta",
                "Rival Juega Carta",
                new Color(0.68f, 0.24f, 0.24f, 1f));

            if (_botonPruebaRobarPorDefecto != null)
            {
                while (_botonPruebaRobarPorDefecto.onClick.GetPersistentEventCount() > 0)
                {
                    UnityEventTools.RemovePersistentListener(_botonPruebaRobarPorDefecto.onClick, 0);
                }
                UnityEventTools.AddVoidPersistentListener(_botonPruebaRobarPorDefecto.onClick, RobarCartas);
                UnityEventTools.AddVoidPersistentListener(_botonPruebaRobarPorDefecto.onClick, RobarCartasRival);
                EditorUtility.SetDirty(_botonPruebaRobarPorDefecto);
            }

            if (_botonPruebaRobarSeis != null)
            {
                while (_botonPruebaRobarSeis.onClick.GetPersistentEventCount() > 0)
                {
                    UnityEventTools.RemovePersistentListener(_botonPruebaRobarSeis.onClick, 0);
                }
                UnityEventTools.AddIntPersistentListener(_botonPruebaRobarSeis.onClick, RobarCartas, 6);
                UnityEventTools.AddIntPersistentListener(_botonPruebaRobarSeis.onClick, RobarCartasRival, 6);
                EditorUtility.SetDirty(_botonPruebaRobarSeis);
            }

            if (_botonPruebaRivalJugarCarta != null)
            {
                while (_botonPruebaRivalJugarCarta.onClick.GetPersistentEventCount() > 0)
                {
                    UnityEventTools.RemovePersistentListener(_botonPruebaRivalJugarCarta.onClick, 0);
                }
                UnityEventTools.AddVoidPersistentListener(_botonPruebaRivalJugarCarta.onClick, JugarCartaRival);
                EditorUtility.SetDirty(_botonPruebaRivalJugarCarta);
            }

            EditorUtility.SetDirty(this);
        }

        private static Button CrearOActualizarBotonPrueba(Transform parent, string nombre, string texto, Color colorFondo)
        {
            Transform btnTrans = parent.Find(nombre);
            GameObject btnObj;
            if (btnTrans == null)
            {
                btnObj = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                btnObj.transform.SetParent(parent, false);
            }
            else
            {
                btnObj = btnTrans.gameObject;
            }

            RectTransform btnRect = btnObj.GetComponent<RectTransform>();
            btnRect.localScale = Vector3.one;
            btnRect.sizeDelta = new Vector2(260f, 52f);

            Image img = btnObj.GetComponent<Image>();
            img.color = colorFondo;
            img.raycastTarget = true;

            Button btn = btnObj.GetComponent<Button>();
            btn.targetGraphic = img;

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

            RectTransform txtRect = txtObj.GetComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;
            txtRect.localScale = Vector3.one;

            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.text = texto;
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            return btn;
        }
#endif
    }
}
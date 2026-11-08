using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CraftCards;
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

        [Header("Zona de Juego")]
        [Tooltip("Rectángulo central (Centro_ZonaJuego) donde caen las cartas jugadas desde la mano.")]
        [SerializeField] private GameObject _placeholderCentro;

        [Tooltip("Componente DropZone del centro de la zona de juego.")]
        [SerializeField] private DropZone _zonaJuegoCentral;

        [Tooltip("Cartas actualmente jugadas en el centro de la zona de juego.")]
        [SerializeField] private List<CardData> _cartasEnZonaJuego = new List<CardData>();

        [Header("Botones de Prueba")]
        [Tooltip("Botón de prueba que llama a RobarCartas() y RobarCartasRival() sin parámetros (3 cartas).")]
        [SerializeField] private Button _botonPruebaRobarPorDefecto;

        [Tooltip("Botón de prueba que llama a RobarCartas(6) y RobarCartasRival(6) para robar 6 cartas.")]
        [SerializeField] private Button _botonPruebaRobarSeis;

        [Tooltip("Botón de prueba para que el rival juegue una carta de su mano en la zona de juego.")]
        [SerializeField] private Button _botonPruebaRivalJugarCarta;

        private static readonly string[] ElementosVisualesOcultos =
        {
            "NameText ",
            "NameText",
            "DescriptionText ",
            "DescriptionText",
            "Gem",
            "Gem Icon",
            "Frame",
            "HoloOverlay",
            "StatsContainer ",
            "StatsContainer"
        };

        public DeckManager BarajaJugador => _barajaJugador;
        public DeckManager BarajaRival => _barajaRival;
        public HandManager ManoJugador => _manoJugador;
        public IReadOnlyList<CardData> CartasBarajaEspanyola => _cartasBarajaEspanyola;
        public IReadOnlyList<CardData> CartasEnManoJugador => _cartasEnManoJugador;
        public IReadOnlyList<CardData> CartasEnManoRival => _cartasEnManoRival;
        public CardData ReyEspadasData => _reyEspadasData;
        public CardData ReyOrosData => _reyOrosData;
        public GameObject PlaceholderCentro => _placeholderCentro;
        public DropZone ZonaJuegoCentral => _zonaJuegoCentral;
        public IReadOnlyList<CardData> CartasEnZonaJuego => _cartasEnZonaJuego;

        private void OnEnable()
        {
            VincularReferenciasMano();
            InicializarReyes();

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                ConfigurarBotonesPruebaEnEscena();
            }
#endif

            if (!Application.isPlaying && _manoJugador != null)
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
        }

        private void Awake()
        {
            VincularReferenciasMano();
            InicializarReyes();

            if (Application.isPlaying)
            {
                VincularBotonesPruebaRuntime();
            }
        }

        private void Start()
        {
            VincularReferenciasMano();
            InicializarReyes();

            if (Application.isPlaying)
            {
                VincularBotonesPruebaRuntime();
                RobarCartas();
            }
            else if (_manoJugador != null)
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

            VincularReferenciasMano();

            if (_barajaJugador == null || _manoJugador == null)
            {
                Debug.LogWarning("[PartidaCartasManager] Falta asignar BarajaJugador o ManoJugador.");
                return;
            }

            LimpiarManoJugador();

            if (_barajaJugador.RemainingCards < i)
            {
                _barajaJugador.InitializeDeck();
            }

            List<CardInteraction> cartasRobadas = new List<CardInteraction>(i);

            for (int c = 0; c < i; c++)
            {
                if (_barajaJugador.RemainingCards == 0)
                {
                    _barajaJugador.InitializeDeck();
                }

                _barajaJugador.DrawCard();

                CardInteraction cartaRobada = _barajaJugador.LastDrawnCard;
                CardData datosCarta = _barajaJugador.LastDrawnData;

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
            }
            else
            {
                ActualizarArcoMano(snapImmediately: true);
            }

            RobarCartasRival(i);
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
            }

            return cartaObj;
        }

        private Sprite ObtenerSpriteReverso()
        {
#if UNITY_EDITOR
            if (_reversoCartaEspanyola == null)
            {
                _reversoCartaEspanyola = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Imagenes_Cartas/espanyola/reverso.png");
            }
#endif
            return _reversoCartaEspanyola;
        }

        /// <summary>
        /// Hace que el rival juegue una carta de su mano oculta hacia <c>Centro_ZonaJuego</c>.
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

            GameObject prefab = _barajaRival != null && _barajaRival.CardPrefab != null
                ? _barajaRival.CardPrefab
                : (_barajaJugador != null ? _barajaJugador.CardPrefab : null);

            if (prefab == null)
            {
                Debug.LogWarning("[PartidaCartasManager] No se encontró el prefab de carta para el rival.");
                return;
            }

            int indiceAleatorio = Random.Range(0, _cartasEnManoRival.Count);
            CardData datosCarta = _cartasEnManoRival[indiceAleatorio];
            _cartasEnManoRival.RemoveAt(indiceAleatorio);

            GameObject nuevaCartaObj = Instantiate(prefab, _zonaJuegoCentral.transform);
            ConfigurarCartaEspanyola(nuevaCartaObj, datosCarta);
            nuevaCartaObj.name = $"Carta_Rival_{datosCarta.cardName}";

            CardInteraction interaction = nuevaCartaObj.GetComponent<CardInteraction>();
            if (interaction != null)
            {
                // Posición inicial fuera de la vista por la parte superior (en espacio local de Centro_ZonaJuego)
                Vector3 posicionInicialArriba = new Vector3(0f, 900f, 0f);
                // Escala inicial equivalente a la mano (1.375 * 0.8 = 1.1) antes de caer al tablero
                Vector3 escalaInicialArriba = new Vector3(1.375f, 1.375f, 1f);

                _zonaJuegoCentral.PlaceRivalCard(interaction, posicionInicialArriba, escalaInicialArriba);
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
            ConfigurarReyPasivo(_reyEspadasRenderer, _reyEspadasData);
            ConfigurarReyPasivo(_reyOrosRenderer, _reyOrosData);

            if (_reyOrosRenderer != null && _reyOrosRenderer.transform.parent is RectTransform contenedorReyes)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(contenedorReyes);
            }
        }

        private void ConfigurarReyPasivo(CardRenderer reyRenderer, CardData reyData)
        {
            if (reyRenderer == null) return;

            reyRenderer.FullArtSize = new Vector2(89f, 128f);
            if (reyData != null)
            {
                reyRenderer.Initialize(reyData);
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
                if (art != null && art.TryGetComponent<Image>(out var artImg))
                {
                    artImg.raycastTarget = true;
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
        /// Asigna una nueva baraja al jugador en tiempo de ejecución.
        /// </summary>
        public void ConfigurarBarajaJugador(IEnumerable<CardData> nuevasCartas)
        {
            _cartasBarajaEspanyola.Clear();
            if (nuevasCartas != null)
                _cartasBarajaEspanyola.AddRange(nuevasCartas);

            if (_barajaJugador != null)
            {
                _barajaJugador.InitializeDeck();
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
                if (_reyEspadasRenderer != null)
                    _reyEspadasRenderer.Initialize(nuevoRey);
            }
            else if (slotIndex == 1)
            {
                _reyOrosData = nuevoRey;
                if (_reyOrosRenderer != null)
                    _reyOrosRenderer.Initialize(nuevoRey);
            }
        }

        private void VincularReferenciasMano()
        {
#if UNITY_EDITOR
            if (_reversoCartaEspanyola == null)
            {
                _reversoCartaEspanyola = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Imagenes_Cartas/espanyola/reverso.png");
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
                if (_zonaJuegoCentral.OnCardDropped == null)
                    _zonaJuegoCentral.OnCardDropped = new UnityEngine.Events.UnityEvent<CardInteraction>();
                _zonaJuegoCentral.OnCardDropped.RemoveListener(AlSoltarCartaEnZonaJuego);
                _zonaJuegoCentral.OnCardDropped.AddListener(AlSoltarCartaEnZonaJuego);
            }

            if (_manoJugador != null && _manoJugador.transform.parent != null)
            {
                Transform contenedorBotones = _manoJugador.transform.parent.Find("Contenedor_Botones_Prueba");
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
                }
            }
        }

        private void AlSoltarCartaEnZonaJuego(CardInteraction carta)
        {
            if (carta == null) return;

            CardRenderer renderer = carta.GetComponent<CardRenderer>();
            CardData datos = renderer != null ? renderer.Data : null;
            if (datos != null)
            {
                _cartasEnManoJugador.Remove(datos);
                if (!_cartasEnZonaJuego.Contains(datos))
                {
                    _cartasEnZonaJuego.Add(datos);
                }

                if (!carta.IsUpsideDownInZone)
                {
                    carta.gameObject.name = $"Carta_ZonaJuego_{datos.cardName}";
                }
            }

            ActualizarArcoMano(snapImmediately: false);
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

        private void ConfigurarCartaEspanyola(GameObject cartaObj, CardData data)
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
        }

#if UNITY_EDITOR
        [ContextMenu("Crear/Actualizar Botones de Prueba")]
        public void ConfigurarBotonesPruebaEnEscena()
        {
            if (_manoJugador == null || _manoJugador.transform.parent == null) return;

            Transform zonaJuego = _manoJugador.transform.parent;
            Transform contenedor = zonaJuego.Find("Contenedor_Botones_Prueba");
            if (contenedor == null)
            {
                GameObject contObj = new GameObject("Contenedor_Botones_Prueba", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                contObj.transform.SetParent(zonaJuego, false);
                contenedor = contObj.transform;
            }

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

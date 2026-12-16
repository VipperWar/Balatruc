using System;
using System.Collections;
using System.Collections.Generic;
using Balatruc.Combat;
using Balatruc.Core.Truc;
using Balatruc.Deck;
using Balatruc.Presentation.Audio;
using Balatruc.Presentation.Cards;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using CraftCards;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Controlador de la partida tutorial guionizada de 7 manos (0 → 15 garbanzos) sobre <see cref="PartidaCartasManager"/>.
    /// La rival es la Abuela, que enseña con cariño a su nieto:
    /// - Bloque 1 (Manos 1–2): Truc Valencià clásico (todas sus reglas) + UI del combate (solo cartas españolas, sin Reyes).
    /// - Bloque 2 (Manos 3–4): Tácticas simples (umbrales de apuesta, No vull, M'en vaig y Farol).
    /// - Bloque 3 (Manos 5–7): Fórmula Balatruc (cartas especiales, inspección de fichas propias y del rival, Reyes pasivos y apilamiento).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class TutorialMatchController : MonoBehaviour
    {
        [Header("Referencias de Escena")]
        [SerializeField] private PartidaCartasManager _matchManager;
        [SerializeField] private TutorialMatchOverlayView _overlay;

        [Header("Ajustes del Guion")]
        [SerializeField] private string _nombreRival = "Abuela";
        [SerializeField] private float _pausaAccionRival = 0.75f;
        [SerializeField] private float _pausaTrasReparto = 0.85f;
        [SerializeField] private float _pausaFinMano = 1.65f;

        private PlayerAction _lastPlayerAction;
        private bool _waitingForPlayerAction;
        private bool _skipRequested;
        private Coroutine _scriptCoroutine;

        /// <summary>Nombre de la escena previa desde la que se entró al tutorial (para volver si no se lanzó de forma aditiva).</summary>
        public static string ReturnSceneName { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ReturnSceneName = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneReturnTracker()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        private static void OnActiveSceneChanged(Scene previous, Scene current)
        {
            if (current.name == PartidaCartasLauncher.TUTORIAL_SCENE_NAME &&
                previous.IsValid() &&
                !string.IsNullOrEmpty(previous.name) &&
                previous.name != PartidaCartasLauncher.TUTORIAL_SCENE_NAME)
            {
                ReturnSceneName = previous.name;
            }
        }

        // Cartas resueltas del catálogo (españolas, especiales y Reyes)
        private CardData _asEspadas;
        private CardData _asBastos;
        private CardData _sieteEspadas;
        private CardData _sieteOros;
        private CardData _sieteCopas;
        private CardData _sieteBastos;
        private CardData _tresEspadas;
        private CardData _tresOros;
        private CardData _tresCopas;
        private CardData _tresBastos;
        private CardData _seisEspadas;
        private CardData _seisOros;
        private CardData _seisCopas;
        private CardData _seisBastos;
        private CardData _cincoEspadas;
        private CardData _cincoOros;
        private CardData _cincoCopas;
        private CardData _cincoBastos;
        private CardData _cuatroOros;
        private CardData _cuatroCopas;
        private CardData _cuatroBastos;

        private CardData _spcUsainBolt;
        private CardData _spcUnoReverse;
        private CardData _spcAlonso;
        private CardData _spcAlcaraz;
        private CardData _spcJordan;

        private CardData _kingMuhammadAli;
        private CardData _kingMagnusCarlsen;

        private void Awake()
        {
            if (_matchManager == null)
                _matchManager = FindFirstObjectByType<PartidaCartasManager>();

            if (_matchManager != null)
            {
                _matchManager.ModoGuionizadoExterno = true;
            }

            if (_overlay == null)
            {
                _overlay = FindFirstObjectByType<TutorialMatchOverlayView>();
                if (_overlay == null)
                {
                    GameObject overlayObj = new GameObject("TutorialMatchOverlay");
                    _overlay = overlayObj.AddComponent<TutorialMatchOverlayView>();
                }
            }
        }

        private void OnEnable()
        {
            if (_matchManager != null)
            {
                _matchManager.OnPlayerActionApplied -= HandlePlayerActionApplied;
                _matchManager.OnPlayerActionApplied += HandlePlayerActionApplied;
            }
        }

        private void OnDisable()
        {
            if (_matchManager != null)
            {
                _matchManager.OnPlayerActionApplied -= HandlePlayerActionApplied;
                _matchManager.FiltroCartaJugadorPermitida = null;
                if (_matchManager.BotonesApuestasView != null)
                {
                    _matchManager.BotonesApuestasView.ButtonInteractableFilter = null;
                }
            }
        }

        private void Start()
        {
            if (_matchManager == null)
            {
                Debug.LogError("[TutorialMatchController] No se encontró PartidaCartasManager en la escena.");
                return;
            }

            _matchManager.ModoGuionizadoExterno = true;
            if (_matchManager.PanelInfoPartidaView != null) _matchManager.PanelInfoPartidaView.PermiteMinimizar = false;
            _overlay.SetSpeakerName(_nombreRival);

            if (!CargarCartasDelGuion())
            {
                Debug.LogError("[TutorialMatchController] Faltan cartas en CardDataCatalog. Revisa Resources/CardDataCatalog.asset.");
                return;
            }

            _scriptCoroutine = StartCoroutine(EjecutarPartidaTutorialCoroutine());
        }

        // ------------------------------------------------------------------
        // FLUJO COMPLETO DE LAS 7 MANOS GUIONIZADAS
        // ------------------------------------------------------------------

        private IEnumerator EjecutarPartidaTutorialCoroutine()
        {
            // Preparación inicial: mesa limpia, 0-0, SIN Reyes ni cartas especiales
            _skipRequested = false;
            _matchManager.ReiniciarEstadoCoreSinRepartir();
            _matchManager.OcultarYVaciarReyes();
            BloquearTodaInteraccionJugador();

            yield return null; // Dejar que el layout de UI se asiente 1 frame

            // =================================================================
            // BLOQUE 1 · TRUC VALENCIÀ CLÁSICO + UI DEL COMBATE
            // =================================================================
            yield return EjecutarMano1_BasesYUi();
            if (_skipRequested) yield break;

            yield return EjecutarMano2_EnvitTorneYTruc();
            if (_skipRequested) yield break;

            // =================================================================
            // BLOQUE 2 · TÁCTICAS SIMPLES (UMBRALES, RETIRARSE Y FAROL)
            // =================================================================
            yield return EjecutarMano3_UmbralesYRetirarse();
            if (_skipRequested) yield break;

            yield return EjecutarMano4_ElFarol();
            if (_skipRequested) yield break;

            // =================================================================
            // BLOQUE 3 · LA FÓRMULA BALATRUC (ESPECIALES, FICHAS, REYES Y COMBOS)
            // =================================================================
            yield return EjecutarMano5_CartasEspecialesEInspeccion();
            if (_skipRequested) yield break;

            yield return EjecutarMano6_ReyesPasivos();
            if (_skipRequested) yield break;

            yield return EjecutarMano7_ApilamientoYVictoriaFinal();
            if (_skipRequested) yield break;

            yield return FinalizarTutorialConVictoria();
        }

        // ------------------------------------------------------------------
        // MANO 1 · UI del combate, 3 bazas, jerarquía y Parda (0-0 -> 1-0)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano1_BasesYUi()
        {
            yield return _overlay.ShowMessageAndWait(
                "¡Ay, cariño! Qué alegría verte por fin sentado a la mesa con la abuela. Vamos a echar una partidita tranquila para que aprendas a jugar al Truc como toda la vida.",
                "¡Vamos allá! ▸");

            yield return _overlay.ShowMessageAndWait(
                "Empezaremos solo con nuestra baraja española clásica, despacito y sin líos. Primero déjame que te enseñe dónde está cada cosa en la mesa.",
                "Continuar ▸");

            // Tour de la UI del combate
            yield return _overlay.ShowMessageAndWait(
                "A la izquierda tienes el marcador de 15 garbanzos. Los azules de abajo son los tuyos y los rojos de arriba son los míos. ¡El primero en reunir 15 garbanzos gana la partida!",
                "Continuar ▸",
                focusTarget: _matchManager.MarcadorGarbanzosView != null
                    ? _matchManager.MarcadorGarbanzosView.GetComponent<RectTransform>()
                    : null,
                showArrow: true,
                padding: new Vector2(14f, 14f));

            yield return _overlay.ShowMessageAndWait(
                "Aquí arriba a la derecha verás cómo va la mano: los 3 círculos de las bazas, cuántos garbanzos hay en juego en el Truc y el Envit, y lo último que he cantado yo.",
                "Continuar ▸",
                focusTarget: _matchManager.PanelInfoPartidaView != null
                    ? _matchManager.PanelInfoPartidaView.GetComponent<RectTransform>()
                    : null,
                showArrow: true,
                padding: new Vector2(12f, 12f));

            // Repartir Mano 1 (Jugador es mano)
            _overlay.HideAll();
            _matchManager.RepartirManoGuionizada(
                new[] { _asEspadas, _seisCopas, _cuatroOros },
                new[] { _sieteOros, _seisBastos, _cincoEspadas },
                ScoreBoard.Player);
            BloquearTodaInteraccionJugador();
            yield return new WaitForSeconds(_pausaTrasReparto);

            yield return _overlay.ShowMessageAndWait(
                "En cada mano repartimos 3 cartas y jugamos al mejor de 3 bazas: quien gana 2 bazas se lleva la mano. Como sales primero esta vez, decimos que tú eres «mano».",
                "Continuar ▸",
                focusTarget: _matchManager.ManoJugador != null
                    ? _matchManager.ManoJugador.GetComponent<RectTransform>()
                    : null,
                showArrow: true,
                padding: new Vector2(20f, 14f));

            yield return _overlay.ShowMessageAndWait(
                "Acuérdate del orden de fuerza del Truc, de mayor a menor: As de Espadas, As de Bastos, 7 de Espadas, 7 de Oros, los Treses, 7 de Copas y Bastos, Seises, Cincos y Cuatros.",
                "Continuar ▸");

            // Baza 1: Jugador juega As de Espadas -> Rival 7 de Oros (Gana Jugador)
            yield return EsperarCartaJugador(
                _asEspadas,
                "¡Mira qué suerte tienes, tesoro! Te ha tocado el As de Espadas, la carta más fuerte del Truc. Arrástralo al centro del tapete para abrir la primera baza.",
                "Arrastra el As de Espadas al centro");

            yield return EjecutarCartaRivalConDialogo(
                _sieteOros,
                "Yo pongo mi 7 de Oros... ¡pero contra el As de Espadas no hay nada que hacer! Muy bien, cielo.");

            yield return _overlay.ShowMessageAndWait(
                "¿Ves? El primer círculo se ha puesto verde porque has ganado la 1.ª baza. Y en el Truc, quien gana una baza vuelve a salir primero en la siguiente.",
                "Continuar ▸",
                focusTarget: _matchManager.PanelInfoPartidaView != null
                    ? _matchManager.PanelInfoPartidaView.GetComponent<RectTransform>()
                    : null,
                showArrow: true);

            // Baza 2: Jugador juega 6 de Copas -> Rival 6 de Bastos (Parda!)
            yield return EsperarCartaJugador(
                _seisCopas,
                "Ahora prueba a lanzar tu 6 de Copas al centro.",
                "Arrastra el 6 de Copas al centro");

            yield return EjecutarCartaRivalConDialogo(
                _seisBastos,
                "¡Mira tú por dónde! Yo también tengo un 6. Como ambos valen lo mismo, hacemos una «Parda», que es un empate.");

            yield return _overlay.ShowMessageAndWait(
                "Quédate con esta regla de oro, nieto: cuando hay una Parda y la mano queda empatada en bazas, ¡gana quien se llevó la primera baza sin empatar! Por eso ganar la 1.ª vale tanto.",
                "Continuar ▸");

            // Baza 3: Jugador juega 4 de Oros -> Rival 5 de Espadas (Rival gana baza 3, pero Jugador gana la mano por 1.ª baza!)
            yield return EsperarCartaJugador(
                _cuatroOros,
                "Lanza tu última carta, el 4 de Oros, y verás cómo funciona esa regla.",
                "Arrastra el 4 de Oros al centro");

            yield return EjecutarCartaRivalConDialogo(
                _cincoEspadas,
                "Mi 5 gana esta última baza... ¡pero como tú ganaste la primera y empatamos la segunda, la mano es tuya! Te llevas tu primer garbanzo.");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        // ------------------------------------------------------------------
        // MANO 2 · Envit, Torne, Truc y Vull (1-0 -> 6-0)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano2_EnvitTorneYTruc()
        {
            yield return _overlay.ShowMessageAndWait(
                "¡Así me gusta! Ya tienes 1 garbanzo. Pero si solo sumáramos de uno en uno nos darían las uvas... Ahora te voy a enseñar las apuestas: el Envit y el Truc.",
                "Continuar ▸");

            _overlay.HideAll();
            _matchManager.RepartirManoGuionizada(
                new[] { _sieteCopas, _seisCopas, _tresOros },
                new[] { _sieteBastos, _cincoBastos, _asBastos },
                ScoreBoard.Opponent);
            BloquearTodaInteraccionJugador();
            yield return new WaitForSeconds(_pausaTrasReparto);

            // Rival abre Baza 1 con 7 de Bastos
            yield return EjecutarCartaRivalConDialogo(
                _sieteBastos,
                "En cada mano nos turnamos para ser «mano». Ahora salgo yo con mi 7 de Bastos.");

            // Explicar el cuadro de Envit y cómo se calcula
            yield return _overlay.ShowMessageAndWait(
                "Antes de cerrar la 1.ª baza se puede cantar «Envit». Si tienes dos cartas del mismo palo, sumas 20 más sus números (el As vale 1). Si no repites palo, cuenta solo tu número más alto.",
                "Continuar ▸",
                focusTarget: _matchManager.BotonesApuestasView != null
                    ? _matchManager.BotonesApuestasView.RectanguloInfoEnvit
                    : null,
                showArrow: true,
                padding: new Vector2(14f, 14f));

            yield return _overlay.ShowMessageAndWait(
                "Con tu 7 y tu 6 de Copas sumas 20 + 7 + 6 = 33, ¡el máximo del Truc clásico! Y no hace falta hacer cuentas de cabeza: ese recuadro azul siempre te lo calcula.",
                "Continuar ▸",
                focusTarget: _matchManager.BotonesApuestasView != null
                    ? _matchManager.BotonesApuestasView.RectanguloInfoEnvit
                    : null,
                showArrow: true,
                padding: new Vector2(14f, 14f));

            // Jugador canta Envit
            yield return EsperarBotonJugador(
                BetButtonKind.Envit,
                "¡Con 33 hay que aprovechar! Pulsa el botón azul «Envit» para apostar 2 garbanzos extra.",
                "Pulsa el botón Envit");

            // Rival sube a Torne (3 pts)
            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.CallEnvit(ScoreBoard.Opponent, EnvitLevel.Torne),
                "¡Uy, la abuela también lleva muy buenas cartas de Bastos! Te subo la apuesta a «Torne» por 3 garbanzos.");

            // Jugador acepta con Vull
            yield return EsperarBotonJugador(
                BetButtonKind.Aceptar,
                "Cuando te suben una apuesta aparecen «Vull» (aceptar) y «No vull» (rechazar). Con 33 no puedes perder (y si empatáramos, ganaría quien es mano). ¡Dale a «Vull»!",
                "Pulsa Vull para aceptar el Torne");

            yield return _overlay.ShowMessageAndWait(
                "¡Genial! El Envit ya ha quedado cerrado y se puntuará al terminar la mano, siempre antes que el Truc por si alguien llega a 15 con él. Ahora seguimos jugando las bazas.",
                "Continuar ▸");

            // Baza 1: Jugador gana con 3 de Oros sobre 7 de Bastos
            yield return EsperarCartaJugador(
                _tresOros,
                "Suelta tu 3 de Oros para llevarte esta primera baza.",
                "Arrastra el 3 de Oros al centro");

            yield return new WaitForSeconds(0.55f);

            // Baza 2: Cantar Truc!
            yield return _overlay.ShowMessageAndWait(
                "Ahora viene la apuesta del Truc, que decide cuánto vale ganar la mano: sin cantar vale 1 garbanzo; «Truc» vale 2; «Retruc» vale 3; «Quatre val» y «Joc fora» valen 4. Y nunca puedes subir tu propia apuesta, siempre responde el otro.",
                "Continuar ▸",
                focusTarget: _matchManager.BotonesApuestasView != null && _matchManager.BotonesApuestasView.BotonTrucar != null
                    ? _matchManager.BotonesApuestasView.BotonTrucar.GetComponent<RectTransform>()
                    : null,
                showArrow: true);

            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "Ya has ganado la primera baza y llevas buenas cartas. ¡Prueba a pulsar «Trucar» para subir la mano a 2 garbanzos!",
                "Pulsa el botón Trucar");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Accept(ScoreBoard.Opponent),
                "¡Vull! Acepto tu Truc, cielo. Veamos quién se lleva la mano.");

            // Jugador tira 7 de Copas -> Rival tira As de Bastos (gana Rival Baza 2)
            yield return EsperarCartaJugador(
                _sieteCopas,
                "Lanza tu 7 de Copas.",
                "Arrastra el 7 de Copas al centro");

            yield return EjecutarCartaRivalConDialogo(
                _asBastos,
                "¡Ajá! Aquí saca la abuela el As de Bastos. Me llevo la segunda baza.");

            // Baza 3: Rival tira 5 de Bastos -> Jugador remata con 6 de Copas
            yield return EjecutarCartaRivalConDialogo(
                _cincoBastos,
                "Solo me queda este 5 de Bastos... ay, que me parece que me vas a pillar.");

            yield return EsperarCartaJugador(
                _seisCopas,
                "¡Tu 6 de Copas supera mi 5! Lánzalo para llevarte la mano y los 3 garbanzos del Torne.",
                "Arrastra el 6 de Copas al centro");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        // ------------------------------------------------------------------
        // MANO 3 · Tácticas simples A: Umbrales, No vull y M'en vaig (6-0 -> 6-2)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano3_UmbralesYRetirarse()
        {
            yield return _overlay.ShowMessageAndWait(
                "¡Olé, 6 garbanzos ya! Ahora que conoces las reglas, déjame darte unos consejitos de abuela para apostar con cabeza y no caer en trampas.",
                "Continuar ▸");

            _overlay.HideAll();
            _matchManager.RepartirManoGuionizada(
                new[] { _cuatroBastos, _cincoOros, _seisEspadas },
                new[] { _sieteEspadas, _asEspadas, _tresCopas },
                ScoreBoard.Player);
            BloquearTodaInteraccionJugador();
            yield return new WaitForSeconds(_pausaTrasReparto);

            yield return _overlay.ShowMessageAndWait(
                "Apúntate esta guía para el Envit: con menos de 25 rara vez compensa apostar; entre 26 y 28 es zona dudosa (mejor si eres mano); y de 29 a 33 ya tienes una mano muy sólida.",
                "Continuar ▸",
                focusTarget: _matchManager.BotonesApuestasView != null
                    ? _matchManager.BotonesApuestasView.RectanguloInfoEnvit
                    : null,
                showArrow: true,
                padding: new Vector2(14f, 14f));

            yield return _overlay.ShowMessageAndWait(
                "Hoy te ha tocado un Envit de 6 y cartas muy bajitas (4, 5 y 6). En días así lo más inteligente es no arriesgar. Suelta el 4 de Bastos sin cantar nada.",
                "Continuar ▸");

            // Baza 1: Jugador juega 4 de Bastos -> Rival canta Envit -> Jugador pulsa No vull
            yield return EsperarCartaJugador(
                _cuatroBastos,
                "Arrastra tu 4 de Bastos al centro.",
                "Arrastra el 4 de Bastos al centro");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.CallEnvit(ScoreBoard.Opponent, EnvitLevel.Envit),
                "¡Envit! Yo sí tengo dos Espadas muy majas.");

            yield return EsperarBotonJugador(
                BetButtonKind.Rechazar,
                "Con 6 de Envit perderías seguro 2 garbanzos. Si pulsas «No vull», solo me cedes 1 garbanzo y ahorras el otro. ¡Haz la prueba!",
                "Pulsa No vull para rechazar el Envit");

            // Rival gana Baza 1 con 7 de Espadas y abre Baza 2 con As de Espadas
            yield return EjecutarCartaRivalConDialogo(
                _sieteEspadas,
                "Bien pensado, cariño. Ahora gano esta baza con mi 7 de Espadas...");

            yield return EjecutarCartaRivalConDialogo(
                _asEspadas,
                "...y abro la segunda con el As de Espadas. ¡Menuda mano me ha dado la suerte!");

            // Jugador se retira con M'en vaig
            yield return EsperarBotonJugador(
                BetButtonKind.MenVaig,
                "Aquí ya no puedes remontar. Si ves una mano perdida, pulsa el botón rojo «M'en vaig» para retirarte a tiempo sin regalar más garbanzos.",
                "Pulsa M'en vaig para retirarte");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        // ------------------------------------------------------------------
        // MANO 4 · Tácticas simples B: El Farol (6-2 -> 7-2)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano4_ElFarol()
        {
            yield return _overlay.ShowMessageAndWait(
                "¡Muy listo! La abuela solo ha rascado 2 garbanzos. Pero en el Truc no solo ganan las cartas buenas... ¡también gana la picardía! Vamos a practicar un «farol».",
                "Continuar ▸");

            _overlay.HideAll();
            _matchManager.RepartirManoGuionizada(
                new[] { _sieteEspadas, _cuatroCopas, _cincoBastos },
                new[] { _seisOros, _sieteCopas, _tresBastos },
                ScoreBoard.Opponent);
            BloquearTodaInteraccionJugador();
            yield return new WaitForSeconds(_pausaTrasReparto);

            // Baza 1: Rival tira 6 de Oros -> Jugador gana con 7 de Espadas
            yield return EjecutarCartaRivalConDialogo(
                _seisOros,
                "Salgo yo con un 6 de Oros para tantear el terreno.");

            yield return EsperarCartaJugador(
                _sieteEspadas,
                "Gana esta primera baza con tu 7 de Espadas. Recuerda: llevar la 1.ª baza mete mucho respeto al rival.",
                "Arrastra el 7 de Espadas al centro");

            yield return new WaitForSeconds(0.55f);

            // Ahora solo le quedan un 4 y un 5 -> Farol!
            yield return _overlay.ShowMessageAndWait(
                "Fíjate en tu mano: solo te quedan un 4 y un 5. Si juegas normal, probablemente pierdas... ¡pero yo NO veo tus cartas! Como has ganado la primera, pensaré que escondes un As o un 3.",
                "Continuar ▸");

            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "¡Pónme cara seria y tírate un farol, travieso! Pulsa «Trucar» como si fueras invencible.",
                "Pulsa Trucar para farolear");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Reject(ScoreBoard.Opponent),
                "Uy, uy, qué seguro cantas Truc después de ganar la primera... Seguro que guardas un As. ¡No vull, me retiro!");

            yield return _overlay.ShowMessageAndWait(
                "¡Jajaja, me has engañado bien! Te llevas 1 garbanzo sin tener cartas altas. Eso sí, no abuses del farol o tus rivales acabarán calándote.",
                "Continuar ▸");

            yield return new WaitForSeconds(0.7f);
        }

        // ------------------------------------------------------------------
        // MANO 5 · Cartas especiales + Inspeccionar cartas propias y del rival (7-2 -> 9-2)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano5_CartasEspecialesEInspeccion()
        {
            yield return _overlay.ShowMessageAndWait(
                "Ay, corazón, ya dominas el Truc de toda la vida como un campeón. Pero ahora viene esa novedad que os habéis inventado los niños hace poco para el juego...",
                "Continuar ▸");

            yield return _overlay.ShowMessageAndWait(
                "¡Estas cartas tan raras que metéis en la baraja! No sé ni de dónde las sacáis, de deportes o de otros juegos de colores, pero qué imaginación tenéis los chicos. ¡Rompen los límites del Truc normal y dan una alegría tremenda!",
                "¡A verlas! ▸");

            _overlay.HideAll();
            _matchManager.RepartirManoGuionizada(
                new[] { _spcUsainBolt, _seisOros, _spcUnoReverse },
                new[] { _cuatroCopas, _spcAlcaraz, _asEspadas },
                ScoreBoard.Player);
            BloquearTodaInteraccionJugador();
            yield return new WaitForSeconds(_pausaTrasReparto);

            // Inspeccionar TU carta especial (Usain Bolt)
            CardInteraction boltCard = _matchManager.BuscarCartaEnManoJugador(_spcUsainBolt);
            yield return EsperarInspeccionCarta(
                boltCard,
                "¡Estos niños y sus cosas nuevas! Como cada carta rara hace algo distinto, puedes consultar su ficha cuando quieras: haz clic derecho sobre «Usain Bolt» (o deja el ratón 2 segundos encima).",
                "Haz clic derecho (o mantén el ratón 2 s) sobre Usain Bolt",
                "¡Qué invento más apañado! Arriba ves la escalera de fuerza, a la izquierda qué hace la carta, y en «EFECTO AHORA» ya marca +1 porque sales primero en la 1.ª baza. ¡Un 4 que corre como un 5!");

            // Baza 1: Usain Bolt (50+10 = 60) vence a 4 de Copas (50)
            yield return EsperarCartaJugador(
                _spcUsainBolt,
                "Prueba a lanzar a Usain Bolt al centro. En el Truc normal dos 4 empatarían... ¡mira qué pasa ahora!",
                "Arrastra a Usain Bolt al centro");

            yield return EjecutarCartaRivalConDialogo(
                _cuatroCopas,
                "¡Ay, mi pobre 4 de Copas! Tu corredor le ha adelantado por la derecha. ¡Qué ocurrencia más simpática!");

            // Baza 2: Jugador 6 de Oros (70) -> Rival juega carta especial Carlos Alcaraz (70+10 = 80)
            yield return EsperarCartaJugador(
                _seisOros,
                "Ahora juega tu 6 de Oros normal. ¡Que la abuela también se ha animado a meter una de vuestras cartas modernas!",
                "Arrastra el 6 de Oros al centro");

            yield return EjecutarCartaRivalConDialogo(
                _spcAlcaraz,
                "¡Toma! Este muchacho tan majete del tenis que me prestaste... ¡y mi 6 acaba de vencer a tu 6!");

            // Inspeccionar la CARTA DEL RIVAL en el centro (se endereza al pasar el ratón)
            CardInteraction cartaRivalEnMesa = _matchManager.ObtenerCartaSuperiorEnMesa();
            yield return EsperarInspeccionCarta(
                cartaRivalEnMesa,
                "¿Te preguntas cómo ha vencido mi 6 al tuyo? Las cartas que lanzo caen del revés, pero si pasas el ratón sobre mi carta del centro se gira y con clic derecho (o 2 s) ves qué hace. ¡Pruébalo!",
                "Pasa el ratón por la carta del centro y haz clic derecho (o 2 s)",
                "¡Ahí lo tienes! Carlos Alcaraz sube +1 nivel cuando se juega en segundo lugar. Acuérdate siempre de revisar las cartas raras que lancen tus rivales.");

            // Baza 3: Rival abre con As de Espadas (100) -> Jugador inspecciona UNO Reverse -> Trucar -> UNO Reverse vence al As!
            yield return EjecutarCartaRivalConDialogo(
                _asEspadas,
                "Empatados a una baza... ¡Aquí va mi As de Espadas! En mis tiempos esto ya estaría sentenciado, cielo.");

            CardInteraction unoCard = _matchManager.BuscarCartaEnManoJugador(_spcUnoReverse);
            yield return EsperarInspeccionCarta(
                unoCard,
                "Pero espera... ¿qué es esa carta amarilla con flechas que te queda? Ábrele la ficha para ver qué invento os habéis traído esta vez.",
                "Haz clic derecho (o mantén el ratón 2 s) sobre UNO Reverse",
                "¡Madre mía, qué creatividad tenéis! «UNO Reverse» invierte la baza para que gane la carta más débil. Como su nivel base es 0, ¡vence incluso a mi As de Espadas!");

            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "¡Con esa sorpresa en la manga, aprovecha y cántame Truc antes de lanzarla!",
                "Pulsa el botón Trucar");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Accept(ScoreBoard.Opponent),
                "¡Vull! Con un As de Espadas en la mesa la abuela nunca se echa atrás...");

            yield return EsperarCartaJugador(
                _spcUnoReverse,
                "¡Ahora sí, cariño! Lanza «UNO Reverse» y dale la vuelta a las reglas del Truc.",
                "Arrastra UNO Reverse al centro");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        // ------------------------------------------------------------------
        // MANO 6 · Los Reyes pasivos interfieren en la partida (9-2 -> 11-2)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano6_ReyesPasivos()
        {
            yield return _overlay.ShowMessageAndWait(
                "¡Qué risa me ha dado esa carta de las flechas, nieto mío! Oye, qué bien le sientan estas ideas nuevas al Truc. Y aún falta otra genialidad vuestra: los Reyes.",
                "Continuar ▸");

            yield return _overlay.ShowMessageAndWait(
                "Antes los Reyes ni se usaban en el Truc, pero a los chavales se os ha ocurrido poner hasta dos Reyes aquí a la izquierda como amuletos pasivos que ayudan durante toda la partida. ¡Toma tu primer Rey!",
                "Recibir Rey ▸");

            // Entregar el 1.er Rey (Muhammad Ali) con animación pop-in
            _overlay.HideAll();
            _matchManager.EstablecerReyJugador(0, _kingMuhammadAli, visible: true);
            if (_matchManager.ReyEspadasRenderer != null)
            {
                yield return AnimarAparicionRey(_matchManager.ReyEspadasRenderer.transform);
            }

            // Repartir Mano 6 (3 cartas españolas clásicas para mostrar que el Rey potencia incluso cartas normales)
            // Con la escala uniforme de 10 puntos por nivel:
            // Baza 1: Abuela 5 Espadas (60) > 4 Copas (50) -> activa Muhammad Ali (+1 nivel = +10)
            // Baza 2: Abuela 3 Oros (90) vs 3 Bastos (90 + 10 = 100, nivel de un 7 de Oros!) -> gana Jugador
            // Baza 3: Jugador 7 Oros (100) > Abuela 7 Copas (80) -> gana mano Jugador
            _matchManager.RepartirManoGuionizada(
                new[] { _cuatroCopas, _tresBastos, _sieteOros },
                new[] { _cincoEspadas, _tresOros, _sieteCopas },
                ScoreBoard.Opponent);
            BloquearTodaInteraccionJugador();
            yield return new WaitForSeconds(_pausaTrasReparto);

            // Inspeccionar a Muhammad Ali
            CardInteraction reyAliInteraction = _matchManager.ReyEspadasRenderer != null
                ? _matchManager.ReyEspadasRenderer.GetComponent<CardInteraction>()
                : null;
            yield return EsperarInspeccionCarta(
                reyAliInteraction,
                "No sé muy bien de qué campeonato han sacado a este señor tan fuerte, pero mira qué bien pintado está. Haz clic derecho (o espera 2 s) sobre tu nuevo Rey para leer qué hace.",
                "Inspecciona a tu Rey Muhammad Ali (clic derecho o 2 s)",
                "¿Ves la franja dorada de «REY»? Los Reyes no se lanzan al centro: te acompañan siempre. Cada vez que pierdas una baza, Muhammad Ali subirá +1 nivel exacto a tu siguiente carta.");

            // Baza 1: Rival abre con 5 de Espadas -> Jugador pierde con 4 de Copas para activar a Muhammad Ali
            yield return EjecutarCartaRivalConDialogo(
                _cincoEspadas,
                "Vamos a probarlo juntos: salgo yo con mi 5 de Espadas.");

            yield return EsperarCartaJugador(
                _cuatroCopas,
                "Lanza tu 4 de Copas para perder esta primera baza a propósito y despertar el efecto de Muhammad Ali.",
                "Arrastra el 4 de Copas al centro");

            yield return new WaitForSeconds(0.55f);

            // Baza 2: Rival abre con 3 de Oros (90) -> Jugador inspecciona 3 de Bastos (90 + 10 = 100, nivel de 7 de Oros!)
            yield return EjecutarCartaRivalConDialogo(
                _tresOros,
                "Me llevo la primera y ahora pongo un 3 de Oros, una carta bien fuerte.");

            CardInteraction tresBastosCard = _matchManager.BuscarCartaEnManoJugador(_tresBastos);
            yield return EsperarInspeccionCarta(
                tresBastosCard,
                "Normalmente tu 3 empataría en Parda contra mi 3... pero mira la ficha de tu 3 de Bastos ahora que Muhammad Ali está activo.",
                "Inspecciona tu 3 de Bastos (clic derecho o 2 s)",
                "¡Qué maravilla! En «EFECTO AHORA» ves +1 de Muhammad Ali. Incluso una carta española normal sube un escalón entero gracias a tu Rey: ¡ahora tu 3 vale como un 7 de Oros y vence a mi 3!");

            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "¡Aprovecha el empujón de tu Rey y canta Truc para ganar 2 garbanzos!",
                "Pulsa el botón Trucar");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Accept(ScoreBoard.Opponent),
                "¡Vull! A ver si ese boxeador tan simpático hace que tu 3 supere al mío.");

            yield return EsperarCartaJugador(
                _tresBastos,
                "Lanza tu 3 de Bastos potenciado al centro.",
                "Arrastra el 3 de Bastos al centro");

            yield return new WaitForSeconds(0.55f);

            // Baza 3: Jugador remata con 7 de Oros (100) > Rival 7 de Copas (80)
            yield return EsperarCartaJugador(
                _sieteOros,
                "¡Lo venció de sobra! Ahora remata la mano con tu 7 de Oros.",
                "Arrastra el 7 de Oros al centro");

            yield return EjecutarCartaRivalConDialogo(
                _sieteCopas,
                "Mi 7 de Copas ya no puede con tu 7 de Oros. ¡Otros 2 garbanzos para ti, cariño!");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        // ------------------------------------------------------------------
        // MANO 7 · Gran Final: Apilar 2 Cartas + 2 Reyes y Quatre val (11-2 -> 15-2!)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano7_ApilamientoYVictoriaFinal()
        {
            yield return _overlay.ShowMessageAndWait(
                "¡11 garbanzos ya! Solo te faltan 4 para ganar a la abuela. Y para el broche final me han contado tus amigos el truco más ingenioso de todos: ¡apilar varios efectos a la vez!",
                "Continuar ▸");

            yield return _overlay.ShowMessageAndWait(
                "Puedes llevar hasta dos Reyes juntos y combinarlos con tus cartas especiales. Toma este segundo Rey, un chaval muy listo del ajedrez según dicen, y vamos a ver qué pasa cuando todo se suma.",
                "Recibir 2.º Rey ▸");

            // Entregar el 2.º Rey (Magnus Carlsen) con animación pop-in
            _overlay.HideAll();
            _matchManager.EstablecerReyJugador(1, _kingMagnusCarlsen, visible: true);
            if (_matchManager.ReyOrosRenderer != null)
            {
                yield return AnimarAparicionRey(_matchManager.ReyOrosRenderer.transform);
            }

            // Repartir Mano 7 con escala uniforme (10 pts/nivel):
            // Baza 1: Alonso (0) pierde vs 5 Copas (60) -> carga Bono pendiente (+1) y Muhammad Ali (+1)
            // Baza 2: Abuela 7 de Oros (100) vs Carlos Alcaraz (6 Bastos = 70 + 10 Alcaraz + 10 Alonso + 10 Ali + 5 Carlsen = 105 > 100!)
            // Baza 3: Jordan (7 Bastos = 80 + 20 en 3.ª baza + 5 Carlsen = 105) > Abuela 3 Espadas (90)
            _matchManager.RepartirManoGuionizada(
                new[] { _spcAlonso, _spcAlcaraz, _spcJordan },
                new[] { _cincoCopas, _sieteOros, _tresEspadas },
                ScoreBoard.Player);
            BloquearTodaInteraccionJugador();
            yield return new WaitForSeconds(_pausaTrasReparto);

            // Inspeccionar a Magnus Carlsen
            CardInteraction reyCarlsenInteraction = _matchManager.ReyOrosRenderer != null
                ? _matchManager.ReyOrosRenderer.GetComponent<CardInteraction>()
                : null;
            yield return EsperarInspeccionCarta(
                reyCarlsenInteraction,
                "Primero echa un vistazo a tu segundo Rey, Magnus Carlsen, para ver cómo te ayuda.",
                "Inspecciona a tu Rey Magnus Carlsen (clic derecho o 2 s)",
                "Si el rival lanza un 7 o una carta superior, Magnus Carlsen te da +0,5 niveles. Ese medio nivel es oro puro, porque hace que ganes los empates en vez de quedar en Parda. ¡Ahora verás qué ocurre al juntar tus dos Reyes con dos cartas especiales!");

            // Baza 1: Fernando Alonso sacrifica Baza 1 -> carga +1 (Alonso) Y +1 (Muhammad Ali)!
            CardInteraction alonsoCard = _matchManager.BuscarCartaEnManoJugador(_spcAlonso);
            yield return EsperarInspeccionCarta(
                alonsoCard,
                "Mira primero a «Fernando Alonso»: estos chicos meten hasta coches de carreras, ¡qué arte tienen! Abre su ficha.",
                "Inspecciona a Fernando Alonso (clic derecho o 2 s)",
                "Si lo juegas en la 1.ª baza, pierde esa baza a cambio de dar +1 nivel a tu siguiente carta... ¡y al perder la baza, también despertará a Muhammad Ali! Dos bonos de un tiro.");

            yield return EsperarCartaJugador(
                _spcAlonso,
                "Lanza a Fernando Alonso al centro para preparar la gran jugada.",
                "Arrastra a Fernando Alonso al centro");

            yield return EjecutarCartaRivalConDialogo(
                _cincoCopas,
                "Yo gano la primera baza con un 5 de Copas. ¡A ver qué estás tramando, nieto!");

            // Baza 2: Rival abre con 7 DE OROS (100) -> Jugador inspecciona CARLOS ALCARAZ (70 + 35 = 105 > 100!)
            yield return EjecutarCartaRivalConDialogo(
                _sieteOros,
                "¡Ahí va mi 7 de Oros, una de las cartas bravas del Truc! A ver si de verdad logras superarlo con lo que llevas...");

            CardInteraction alcarazCard = _matchManager.BuscarCartaEnManoJugador(_spcAlcaraz);
            yield return EsperarInspeccionCarta(
                alcarazCard,
                "¡Atención! Tu Carlos Alcaraz es solo un humilde 6 de Bastos... pero ábrele la ficha ahora mismo y mira el recuadro «EFECTO AHORA».",
                "Inspecciona a Carlos Alcaraz (clic derecho o 2 s)",
                "¡Madre mía, mira ese +3,5! Se han apilado Alcaraz (+1), el bono de Alonso (+1), Muhammad Ali (+1) y Magnus Carlsen (+0,5). Con los tres niveles enteros empatarías al 7 de Oros, pero ese +0,5 hace que ganes el empate y te lleves la baza.");

            // Escalada completa hasta Quatre val (4 garbanzos para ganar 11 -> 15!)
            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "Te faltan 4 garbanzos para llegar a 15. ¡Vamos a subir la apuesta hasta «Quatre val»! Empieza pulsando «Trucar».",
                "Pulsa el botón Trucar");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Raise(ScoreBoard.Opponent, (int)TrucLevel.Retruc),
                "¡Uy, qué valiente! Pues la abuela te responde «Retruc» por 3 garbanzos.");

            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "Mira cómo el botón naranja ahora dice «Quatre val» (4 garbanzos). ¡Púlsalo para jugarte la victoria final!",
                "Pulsa Quatre val para subir a 4 garbanzos");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Accept(ScoreBoard.Opponent),
                "¡Vull! A ver si ese 6 apilado de verdad tumba a mi 7 de Oros...");

            yield return EsperarCartaJugador(
                _spcAlcaraz,
                "¡Adelante, tesoro! Lanza a Carlos Alcaraz al centro y haz historia.",
                "Arrastra a Carlos Alcaraz al centro");

            yield return new WaitForSeconds(0.65f);

            yield return _overlay.ShowMessageAndWait(
                "¡Pero bueno, lo ha vencido de verdad! Un 6 ganando al 7 de Oros gracias al medio nivel extra de Magnus Carlsen... ¡Qué creatividad tan maravillosa tenéis los niños con estas combinaciones!",
                "Continuar ▸");

            // Baza 3: 1-1 decisiva -> Michael Jordan (80 + 20 en 3.ª baza + 5 Magnus Carlsen = 105 > 3 Espadas 90!)
            CardInteraction jordanCard = _matchManager.BuscarCartaEnManoJugador(_spcJordan);
            yield return EsperarInspeccionCarta(
                jordanCard,
                "Queda la 3.ª baza decisiva. Mira la ficha de tu última carta, «Michael Jordan», para ver cómo se enciende justo en el último turno.",
                "Inspecciona a Michael Jordan (clic derecho o 2 s)",
                "¡+2 niveles en la tercera baza! Con eso tu 7 de Bastos sube dos escalones hasta el nivel del 7 de Oros.");

            yield return EsperarCartaJugador(
                _spcJordan,
                "¡Lanza a Michael Jordan para encestar el último tiro y llevarte los 4 garbanzos!",
                "Arrastra a Michael Jordan al centro");

            yield return EjecutarCartaRivalConDialogo(
                _tresEspadas,
                "Pongo mi 3 de Espadas... ¡y ni con esas te paro! ¡Qué jugada más bonita, cariño!");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        private IEnumerator FinalizarTutorialConVictoria()
        {
            BloquearTodaInteraccionJugador();
            GameplaySettings.TutorialCompleted = true;

            yield return _overlay.ShowMessageAndWait(
                "¡Quince garbanzos! ¡Me has ganado con todas las de la ley, nieto mío! Qué orgullosa estoy de ti: ya dominas el Truc de la abuela y todas esas cartas y Reyes nuevos tan creativos que os habéis inventado.",
                "¡Gracias, abuela! ▸",
                focusTarget: _matchManager.MarcadorGarbanzosView != null
                    ? _matchManager.MarcadorGarbanzosView.GetComponent<RectTransform>()
                    : null,
                showArrow: false);

            int eleccion = 0;
            yield return _overlay.ShowChoiceAndWait(
                "¿Quieres acabar ya el tutorial y volver a donde estabas, o prefieres repetirlo para repasar?",
                primaryLabel: "Acabar tutorial",
                secondaryLabel: "Repetir tutorial",
                onChoice: c => eleccion = c);

            if (eleccion == 1)
            {
                _overlay.HideAll();
                _scriptCoroutine = StartCoroutine(EjecutarPartidaTutorialCoroutine());
                yield break;
            }

            SalirYVolverAEscenaAnterior();
        }

        // ------------------------------------------------------------------
        // UTILIDADES DE PASOS INTERACTIVOS
        // ------------------------------------------------------------------

        private IEnumerator EsperarCartaJugador(CardData cartaObjetivo, string mensajeAbuela, string pista)
        {
            CardInteraction cardInteraction = _matchManager.BuscarCartaEnManoJugador(cartaObjetivo);
            RectTransform cardRect = cardInteraction != null ? cardInteraction.GetComponent<RectTransform>() : null;
            RectTransform dropRect = _matchManager.ZonaJuegoCentral != null
                ? _matchManager.ZonaJuegoCentral.GetComponent<RectTransform>()
                : null;

            // Permitir SOLO esta carta y bloquear todos los botones de apuesta
            _matchManager.FiltroCartaJugadorPermitida = data => EsMismaCarta(data, cartaObjetivo);
            if (_matchManager.BotonesApuestasView != null)
            {
                _matchManager.BotonesApuestasView.ButtonInteractableFilter = _ => false;
            }
            _matchManager.RefrescarPermisosYHud();

            _overlay.ShowActionPrompt(
                mensajeAbuela,
                pista,
                focusTarget: cardRect,
                showArrow: true,
                padding: new Vector2(18f, 22f),
                draggableCard: cardInteraction,
                dropTargetWhileDragging: dropRect);

            yield return EsperarAccionJugadorDeTipo(PlayerActionType.PlayCard);

            CardTooltipView.HideAll();
            BloquearTodaInteraccionJugador();
            _overlay.ClearFocus();
        }

        private IEnumerator EsperarBotonJugador(BetButtonKind botonObjetivo, string mensajeAbuela, string pista)
        {
            // Bloquear cartas y permitir SOLO el botón indicado
            _matchManager.FiltroCartaJugadorPermitida = _ => false;
            if (_matchManager.BotonesApuestasView != null)
            {
                _matchManager.BotonesApuestasView.ButtonInteractableFilter = b => b == botonObjetivo;
            }
            _matchManager.RefrescarPermisosYHud();

            RectTransform btnRect = ObtenerRectBotonApuesta(botonObjetivo);

            _overlay.ShowActionPrompt(
                mensajeAbuela,
                pista,
                focusTarget: btnRect,
                showArrow: true,
                padding: new Vector2(16f, 14f));

            yield return EsperarAccionJugadorParaBoton(botonObjetivo);

            BloquearTodaInteraccionJugador();
            _overlay.ClearFocus();
        }

        private IEnumerator EsperarInspeccionCarta(
            CardInteraction cardInteraction,
            string mensajePedirInspeccion,
            string pista,
            string mensajeTrasAbrirFicha)
        {
            BloquearTodaInteraccionJugador();

            if (cardInteraction == null)
            {
                yield return _overlay.ShowMessageAndWait(mensajeTrasAbrirFicha, "Continuar ▸");
                yield break;
            }

            CardTooltipTrigger trigger = cardInteraction.GetComponent<CardTooltipTrigger>();
            if (trigger == null)
            {
                trigger = cardInteraction.gameObject.AddComponent<CardTooltipTrigger>();
            }

            RectTransform focusRect = cardInteraction.GetComponent<RectTransform>();
            Transform illustration = cardInteraction.transform.Find("Visuals/Illustration");
            if (illustration is RectTransform artRect)
            {
                focusRect = artRect;
            }

            _overlay.ShowActionPrompt(
                mensajePedirInspeccion,
                pista,
                focusTarget: focusRect,
                showArrow: true,
                padding: new Vector2(26f, 26f));

            // Esperar a que el jugador abra el tooltip de esta carta (clic derecho o 2 s de hover)
            while (!CardTooltipView.IsShowingFor(trigger))
            {
                if (_skipRequested) yield break;
                yield return null;
            }

            // Dar un breve instante para que el jugador perciba la ficha recién abierta
            yield return new WaitForSecondsRealtime(0.4f);

            // Mostrar explicación de la Abuela sobre la ficha manteniendo el foco en la carta
            yield return _overlay.ShowMessageAndWait(
                mensajeTrasAbrirFicha,
                "Entendido ▸",
                focusTarget: focusRect,
                dimBackground: true,
                showArrow: false,
                padding: new Vector2(26f, 26f));

            CardTooltipView.HideAll();
            _overlay.ClearFocus();
        }

        private IEnumerator EjecutarCartaRivalConDialogo(CardData cartaRival, string comentarioAbuela)
        {
            BloquearTodaInteraccionJugador();
            _overlay.HideAll();

            yield return new WaitForSeconds(Mathf.Min(0.45f, _pausaAccionRival));
            if (_skipRequested) yield break;

            if (!_matchManager.EjecutarCartaRivalGuionizada(cartaRival))
            {
                Debug.LogWarning($"[TutorialMatchController] No se pudo jugar la carta rival '{cartaRival?.name}'.");
            }

            // Dejar que la carta caiga sobre el tapete antes de mostrar el bocadillo con Continuar
            yield return new WaitForSeconds(0.55f);
            if (_skipRequested) yield break;

            if (!string.IsNullOrEmpty(comentarioAbuela))
            {
                yield return _overlay.ShowMessageAndWait(
                    comentarioAbuela,
                    "Continuar ▸",
                    focusTarget: null,
                    dimBackground: false,
                    showArrow: false);
            }
        }

        private IEnumerator EjecutarApuestaRivalConDialogo(PlayerAction accionRival, string comentarioAbuela)
        {
            BloquearTodaInteraccionJugador();
            _overlay.HideAll();

            yield return new WaitForSeconds(Mathf.Min(0.45f, _pausaAccionRival));
            if (_skipRequested) yield break;

            if (!_matchManager.EjecutarAccionRivalGuionizada(accionRival))
            {
                Debug.LogWarning($"[TutorialMatchController] No se pudo aplicar la acción rival '{accionRival?.Type}'.");
            }

            // Dejar que aparezca el anuncio de apuesta en el HUD antes de esperar a que el jugador lea
            yield return new WaitForSeconds(0.45f);
            if (_skipRequested) yield break;

            if (!string.IsNullOrEmpty(comentarioAbuela))
            {
                yield return _overlay.ShowMessageAndWait(
                    comentarioAbuela,
                    "Continuar ▸",
                    focusTarget: null,
                    dimBackground: false,
                    showArrow: false);
            }
        }

        private IEnumerator EsperarAccionJugadorDeTipo(PlayerActionType tipoEsperado)
        {
            _lastPlayerAction = null;
            _waitingForPlayerAction = true;

            while (true)
            {
                if (_skipRequested)
                {
                    _waitingForPlayerAction = false;
                    yield break;
                }

                if (_lastPlayerAction != null && _lastPlayerAction.Type == tipoEsperado)
                {
                    _waitingForPlayerAction = false;
                    _lastPlayerAction = null;
                    yield break;
                }

                yield return null;
            }
        }

        private IEnumerator EsperarAccionJugadorParaBoton(BetButtonKind boton)
        {
            _lastPlayerAction = null;
            _waitingForPlayerAction = true;

            while (true)
            {
                if (_skipRequested)
                {
                    _waitingForPlayerAction = false;
                    yield break;
                }

                if (_lastPlayerAction != null && CoincideAccionConBoton(_lastPlayerAction.Type, boton))
                {
                    _waitingForPlayerAction = false;
                    _lastPlayerAction = null;
                    yield break;
                }

                yield return null;
            }
        }

        private static bool CoincideAccionConBoton(PlayerActionType tipo, BetButtonKind boton) => boton switch
        {
            BetButtonKind.Trucar => tipo == PlayerActionType.CallTruc || tipo == PlayerActionType.Raise,
            BetButtonKind.Envit => tipo == PlayerActionType.CallEnvit,
            BetButtonKind.MenVaig => tipo == PlayerActionType.Fold,
            BetButtonKind.Aceptar => tipo == PlayerActionType.Accept,
            BetButtonKind.Rechazar => tipo == PlayerActionType.Reject,
            _ => false
        };

        private void HandlePlayerActionApplied(PlayerAction action)
        {
            if (_waitingForPlayerAction && action != null && action.Side == ScoreBoard.Player)
            {
                _lastPlayerAction = action;
            }
        }

        private void BloquearTodaInteraccionJugador()
        {
            if (_matchManager == null) return;
            _matchManager.FiltroCartaJugadorPermitida = _ => false;
            if (_matchManager.BotonesApuestasView != null)
            {
                _matchManager.BotonesApuestasView.ButtonInteractableFilter = _ => false;
            }
            _matchManager.RefrescarPermisosYHud();
        }

        private RectTransform ObtenerRectBotonApuesta(BetButtonKind boton)
        {
            BetButtonsView view = _matchManager != null ? _matchManager.BotonesApuestasView : null;
            if (view == null) return null;

            return boton switch
            {
                BetButtonKind.Trucar => view.BotonTrucar != null ? view.BotonTrucar.GetComponent<RectTransform>() : null,
                BetButtonKind.Envit => view.BotonEnvit != null ? view.BotonEnvit.GetComponent<RectTransform>() : null,
                BetButtonKind.MenVaig => view.BotonMenVaig != null ? view.BotonMenVaig.GetComponent<RectTransform>() : null,
                BetButtonKind.Aceptar => view.BotonAceptar != null ? view.BotonAceptar.GetComponent<RectTransform>() : null,
                BetButtonKind.Rechazar => view.BotonRechazar != null ? view.BotonRechazar.GetComponent<RectTransform>() : null,
                _ => null
            };
        }

        private IEnumerator AnimarAparicionRey(Transform reyTransform)
        {
            if (reyTransform == null) yield break;

            SfxPlayer.PlayDealCard();

            Vector3 destino = new Vector3(1.1f, 1.1f, 1f);
            Vector3 pico = new Vector3(1.32f, 1.32f, 1f);
            reyTransform.localScale = Vector3.zero;

            float t = 0f;
            const float fase1 = 0.28f;
            while (t < fase1)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / fase1));
                reyTransform.localScale = Vector3.Lerp(Vector3.zero, pico, p);
                yield return null;
            }

            t = 0f;
            const float fase2 = 0.18f;
            while (t < fase2)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / fase2));
                reyTransform.localScale = Vector3.Lerp(pico, destino, p);
                yield return null;
            }

            reyTransform.localScale = destino;
        }

        private void SalirYVolverAEscenaAnterior()
        {
            _skipRequested = true;
            if (_scriptCoroutine != null)
            {
                StopCoroutine(_scriptCoroutine);
                _scriptCoroutine = null;
            }

            CardTooltipView.HideAll();
            _overlay.HideAll();
            BloquearTodaInteraccionJugador();

            if (PartidaCartasLauncher.IsActive)
            {
                PartidaCartasLauncher.CompleteMatch(true, 0.2f);
                return;
            }

            if (!string.IsNullOrEmpty(ReturnSceneName) &&
                ReturnSceneName != PartidaCartasLauncher.TUTORIAL_SCENE_NAME)
            {
                string destino = ReturnSceneName;
                ReturnSceneName = null;
                SceneManager.LoadScene(destino);
                return;
            }

            if (Bootstrapper.Instance != null)
            {
                Bootstrapper.Instance.FinishTutorial();
                return;
            }

            if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                SceneManager.LoadScene("MainMenu");
            }
        }

        // ------------------------------------------------------------------
        // CARGA DE CARTAS DEL GUION DESDE CardDataCatalog
        // ------------------------------------------------------------------

        private bool CargarCartasDelGuion()
        {
            _asEspadas = BuscarCarta("As_Espadas");
            _asBastos = BuscarCarta("As_Bastos");
            _sieteEspadas = BuscarCarta("7_Espadas");
            _sieteOros = BuscarCarta("7_Oros");
            _sieteCopas = BuscarCarta("7_Copas");
            _sieteBastos = BuscarCarta("7_Bastos");
            _tresEspadas = BuscarCarta("3_Espadas");
            _tresOros = BuscarCarta("3_Oros");
            _tresCopas = BuscarCarta("3_Copas");
            _tresBastos = BuscarCarta("3_Bastos");
            _seisEspadas = BuscarCarta("6_Espadas");
            _seisOros = BuscarCarta("6_Oros");
            _seisCopas = BuscarCarta("6_Copas");
            _seisBastos = BuscarCarta("6_Bastos");
            _cincoEspadas = BuscarCarta("5_Espadas");
            _cincoOros = BuscarCarta("5_Oros");
            _cincoCopas = BuscarCarta("5_Copas");
            _cincoBastos = BuscarCarta("5_Bastos");
            _cuatroOros = BuscarCarta("4_Oros");
            _cuatroCopas = BuscarCarta("4_Copas");
            _cuatroBastos = BuscarCarta("4_Bastos");

            _spcUsainBolt = BuscarCarta("DEP_BOLT_START");
            _spcUnoReverse = BuscarCarta("SPC_UNO_REVERSE");
            _spcAlonso = BuscarCarta("DEP_ALONSO_PITSTOP");
            _spcAlcaraz = BuscarCarta("DEP_ALCARAZ_RETURN");
            _spcJordan = BuscarCarta("DEP_JORDAN_CLUTCH");

            _kingMuhammadAli = BuscarCarta("KING_MUHAMMAD_ALI");
            _kingMagnusCarlsen = BuscarCarta("KING_MAGNUS_CARLSEN");

            CardData[] requeridas =
            {
                _asEspadas, _asBastos, _sieteEspadas, _sieteOros, _sieteCopas, _sieteBastos,
                _tresEspadas, _tresOros, _tresCopas, _tresBastos, _seisEspadas, _seisOros, _seisCopas, _seisBastos,
                _cincoEspadas, _cincoOros, _cincoCopas, _cincoBastos, _cuatroOros, _cuatroCopas, _cuatroBastos,
                _spcUsainBolt, _spcUnoReverse, _spcAlonso, _spcAlcaraz, _spcJordan,
                _kingMuhammadAli, _kingMagnusCarlsen
            };

            for (int i = 0; i < requeridas.Length; i++)
            {
                if (requeridas[i] == null) return false;
            }

            return true;
        }

        private CardData BuscarCarta(string clave)
        {
            CardDataCatalog catalog = CardDataCatalog.Instance;
            if (catalog != null)
            {
                CardData found = catalog.Find(clave);
                if (found != null) return found;
            }

            if (_matchManager != null && _matchManager.CartasBarajaEspanyola != null)
            {
                for (int i = 0; i < _matchManager.CartasBarajaEspanyola.Count; i++)
                {
                    CardData c = _matchManager.CartasBarajaEspanyola[i];
                    if (c != null &&
                        (string.Equals(c.name, clave, StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(c.id, clave, StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(c.cardName, clave, StringComparison.OrdinalIgnoreCase)))
                    {
                        return c;
                    }
                }
            }

            Debug.LogError($"[TutorialMatchController] No se encontró la carta '{clave}' en CardDataCatalog.");
            return null;
        }

        private static bool EsMismaCarta(CardData a, CardData b)
        {
            if (a == null || b == null) return false;
            if (a == b) return true;
            if (!string.IsNullOrEmpty(a.id) && string.Equals(a.id, b.id, StringComparison.OrdinalIgnoreCase))
                return true;
            return string.Equals(a.name, b.name, StringComparison.OrdinalIgnoreCase);
        }
    }
}

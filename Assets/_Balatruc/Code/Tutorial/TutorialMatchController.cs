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
    /// Los textos están en la tabla UI (tutorial.match.*). Aquí van solo sus claves, sin ese prefijo: TutorialMatchOverlayView
    /// busca el texto en el idioma del juego.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class TutorialMatchController : MonoBehaviour
    {
        [Header("Referencias de Escena")]
        [SerializeField] private PartidaCartasManager _matchManager;
        [SerializeField] private TutorialMatchOverlayView _overlay;

        [Header("Ajustes del Guion")]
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
                "1.welcome",
                "1.welcome.ok");

            yield return _overlay.ShowMessageAndWait(
                "1.classic",
                "continue");

            // Tour de la UI del combate
            yield return _overlay.ShowMessageAndWait(
                "1.score",
                "continue",
                focusTarget: _matchManager.MarcadorGarbanzosView != null
                    ? _matchManager.MarcadorGarbanzosView.GetComponent<RectTransform>()
                    : null,
                showArrow: true,
                padding: new Vector2(14f, 14f));

            yield return _overlay.ShowMessageAndWait(
                "1.panel",
                "continue",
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
                "1.hand",
                "continue",
                focusTarget: _matchManager.ManoJugador != null
                    ? _matchManager.ManoJugador.GetComponent<RectTransform>()
                    : null,
                showArrow: true,
                padding: new Vector2(20f, 14f));

            yield return _overlay.ShowMessageAndWait(
                "1.order",
                "continue");

            // Baza 1: Jugador juega As de Espadas -> Rival 7 de Oros (Gana Jugador)
            yield return EsperarCartaJugador(
                _asEspadas,
                "1.ace",
                "1.ace.hint");

            yield return EjecutarCartaRivalConDialogo(
                _sieteOros,
                "1.ace.reply");

            yield return _overlay.ShowMessageAndWait(
                "1.lead",
                "continue",
                focusTarget: _matchManager.PanelInfoPartidaView != null
                    ? _matchManager.PanelInfoPartidaView.GetComponent<RectTransform>()
                    : null,
                showArrow: true);

            // Baza 2: Jugador juega 6 de Copas -> Rival 6 de Bastos (Parda!)
            yield return EsperarCartaJugador(
                _seisCopas,
                "1.six",
                "1.six.hint");

            yield return EjecutarCartaRivalConDialogo(
                _seisBastos,
                "1.six.reply");

            yield return _overlay.ShowMessageAndWait(
                "1.parda",
                "continue");

            // Baza 3: Jugador juega 4 de Oros -> Rival 5 de Espadas (Rival gana baza 3, pero Jugador gana la mano por 1.ª baza!)
            yield return EsperarCartaJugador(
                _cuatroOros,
                "1.four",
                "1.four.hint");

            yield return EjecutarCartaRivalConDialogo(
                _cincoEspadas,
                "1.four.reply");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        // ------------------------------------------------------------------
        // MANO 2 · Envit, Torne, Truc y Vull (1-0 -> 6-0)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano2_EnvitTorneYTruc()
        {
            yield return _overlay.ShowMessageAndWait(
                "2.intro",
                "continue");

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
                "2.seven.rival");

            // Explicar el cuadro de Envit y cómo se calcula
            yield return _overlay.ShowMessageAndWait(
                "2.envit",
                "continue",
                focusTarget: _matchManager.BotonesApuestasView != null
                    ? _matchManager.BotonesApuestasView.RectanguloInfoEnvit
                    : null,
                showArrow: true,
                padding: new Vector2(14f, 14f));

            yield return _overlay.ShowMessageAndWait(
                "2.envit.sum",
                "continue",
                focusTarget: _matchManager.BotonesApuestasView != null
                    ? _matchManager.BotonesApuestasView.RectanguloInfoEnvit
                    : null,
                showArrow: true,
                padding: new Vector2(14f, 14f));

            // Jugador canta Envit
            yield return EsperarBotonJugador(
                BetButtonKind.Envit,
                "2.envit.call",
                "2.envit.hint");

            // Rival sube a Torne (3 pts)
            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.CallEnvit(ScoreBoard.Opponent, EnvitLevel.Torne),
                "2.torne");

            // Jugador acepta con Vull
            yield return EsperarBotonJugador(
                BetButtonKind.Aceptar,
                "2.vull",
                "2.vull.hint");

            yield return _overlay.ShowMessageAndWait(
                "2.envit.closed",
                "continue");

            // Baza 1: Jugador gana con 3 de Oros sobre 7 de Bastos
            yield return EsperarCartaJugador(
                _tresOros,
                "2.three",
                "2.three.hint");

            yield return new WaitForSeconds(0.55f);

            // Baza 2: Cantar Truc!
            yield return _overlay.ShowMessageAndWait(
                "2.truc",
                "continue",
                focusTarget: _matchManager.BotonesApuestasView != null && _matchManager.BotonesApuestasView.BotonTrucar != null
                    ? _matchManager.BotonesApuestasView.BotonTrucar.GetComponent<RectTransform>()
                    : null,
                showArrow: true);

            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "2.truc.call",
                "trucar.hint");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Accept(ScoreBoard.Opponent),
                "2.truc.reply");

            // Jugador tira 7 de Copas -> Rival tira As de Bastos (gana Rival Baza 2)
            yield return EsperarCartaJugador(
                _sieteCopas,
                "2.seven",
                "2.seven.hint");

            yield return EjecutarCartaRivalConDialogo(
                _asBastos,
                "2.seven.reply");

            // Baza 3: Rival tira 5 de Bastos -> Jugador remata con 6 de Copas
            yield return EjecutarCartaRivalConDialogo(
                _cincoBastos,
                "2.five.rival");

            yield return EsperarCartaJugador(
                _seisCopas,
                "2.six",
                "1.six.hint");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        // ------------------------------------------------------------------
        // MANO 3 · Tácticas simples A: Umbrales, No vull y M'en vaig (6-0 -> 6-2)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano3_UmbralesYRetirarse()
        {
            yield return _overlay.ShowMessageAndWait(
                "3.intro",
                "continue");

            _overlay.HideAll();
            _matchManager.RepartirManoGuionizada(
                new[] { _cuatroBastos, _cincoOros, _seisEspadas },
                new[] { _sieteEspadas, _asEspadas, _tresCopas },
                ScoreBoard.Player);
            BloquearTodaInteraccionJugador();
            yield return new WaitForSeconds(_pausaTrasReparto);

            yield return _overlay.ShowMessageAndWait(
                "3.guide",
                "continue",
                focusTarget: _matchManager.BotonesApuestasView != null
                    ? _matchManager.BotonesApuestasView.RectanguloInfoEnvit
                    : null,
                showArrow: true,
                padding: new Vector2(14f, 14f));

            yield return _overlay.ShowMessageAndWait(
                "3.low",
                "continue");

            // Baza 1: Jugador juega 4 de Bastos -> Rival canta Envit -> Jugador pulsa No vull
            yield return EsperarCartaJugador(
                _cuatroBastos,
                "3.four",
                "3.four.hint");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.CallEnvit(ScoreBoard.Opponent, EnvitLevel.Envit),
                "3.envit.rival");

            yield return EsperarBotonJugador(
                BetButtonKind.Rechazar,
                "3.reject",
                "3.reject.hint");

            // Rival gana Baza 1 con 7 de Espadas y abre Baza 2 con As de Espadas
            yield return EjecutarCartaRivalConDialogo(
                _sieteEspadas,
                "3.seven.rival");

            yield return EjecutarCartaRivalConDialogo(
                _asEspadas,
                "3.ace.rival");

            // Jugador se retira con M'en vaig
            yield return EsperarBotonJugador(
                BetButtonKind.MenVaig,
                "3.fold",
                "3.fold.hint");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        // ------------------------------------------------------------------
        // MANO 4 · Tácticas simples B: El Farol (6-2 -> 7-2)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano4_ElFarol()
        {
            yield return _overlay.ShowMessageAndWait(
                "4.intro",
                "continue");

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
                "4.six.rival");

            yield return EsperarCartaJugador(
                _sieteEspadas,
                "4.seven",
                "4.seven.hint");

            yield return new WaitForSeconds(0.55f);

            // Ahora solo le quedan un 4 y un 5 -> Farol!
            yield return _overlay.ShowMessageAndWait(
                "4.bluff",
                "continue");

            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "4.bluff.call",
                "4.bluff.hint");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Reject(ScoreBoard.Opponent),
                "4.bluff.reply");

            yield return _overlay.ShowMessageAndWait(
                "4.end",
                "continue");

            yield return new WaitForSeconds(0.7f);
        }

        // ------------------------------------------------------------------
        // MANO 5 · Cartas especiales + Inspeccionar cartas propias y del rival (7-2 -> 9-2)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano5_CartasEspecialesEInspeccion()
        {
            yield return _overlay.ShowMessageAndWait(
                "5.intro",
                "continue");

            yield return _overlay.ShowMessageAndWait(
                "5.special",
                "5.special.ok");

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
                "5.bolt",
                "5.bolt.inspect",
                "5.bolt.sheet");

            // Baza 1: Usain Bolt (50+10 = 60) vence a 4 de Copas (50)
            yield return EsperarCartaJugador(
                _spcUsainBolt,
                "5.bolt.play",
                "5.bolt.hint");

            yield return EjecutarCartaRivalConDialogo(
                _cuatroCopas,
                "5.bolt.reply");

            // Baza 2: Jugador 6 de Oros (70) -> Rival juega carta especial Carlos Alcaraz (70+10 = 80)
            yield return EsperarCartaJugador(
                _seisOros,
                "5.six",
                "5.six.hint");

            yield return EjecutarCartaRivalConDialogo(
                _spcAlcaraz,
                "5.six.reply");

            // Inspeccionar la CARTA DEL RIVAL en el centro (se endereza al pasar el ratón)
            CardInteraction cartaRivalEnMesa = _matchManager.ObtenerCartaSuperiorEnMesa();
            yield return EsperarInspeccionCarta(
                cartaRivalEnMesa,
                "5.rival",
                "5.rival.inspect",
                "5.rival.sheet");

            // Baza 3: Rival abre con As de Espadas (100) -> Jugador inspecciona UNO Reverse -> Trucar -> UNO Reverse vence al As!
            yield return EjecutarCartaRivalConDialogo(
                _asEspadas,
                "5.ace.rival");

            CardInteraction unoCard = _matchManager.BuscarCartaEnManoJugador(_spcUnoReverse);
            yield return EsperarInspeccionCarta(
                unoCard,
                "5.uno",
                "5.uno.inspect",
                "5.uno.sheet");

            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "5.uno.truc",
                "trucar.hint");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Accept(ScoreBoard.Opponent),
                "5.uno.truc.reply");

            yield return EsperarCartaJugador(
                _spcUnoReverse,
                "5.uno.play",
                "5.uno.hint");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        // ------------------------------------------------------------------
        // MANO 6 · Los Reyes pasivos interfieren en la partida (9-2 -> 11-2)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano6_ReyesPasivos()
        {
            yield return _overlay.ShowMessageAndWait(
                "6.intro",
                "continue");

            yield return _overlay.ShowMessageAndWait(
                "6.kings",
                "6.kings.ok");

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
                "6.ali",
                "6.ali.inspect",
                "6.ali.sheet");

            // Baza 1: Rival abre con 5 de Espadas -> Jugador pierde con 4 de Copas para activar a Muhammad Ali
            yield return EjecutarCartaRivalConDialogo(
                _cincoEspadas,
                "6.five.rival");

            yield return EsperarCartaJugador(
                _cuatroCopas,
                "6.four",
                "6.four.hint");

            yield return new WaitForSeconds(0.55f);

            // Baza 2: Rival abre con 3 de Oros (90) -> Jugador inspecciona 3 de Bastos (90 + 10 = 100, nivel de 7 de Oros!)
            yield return EjecutarCartaRivalConDialogo(
                _tresOros,
                "6.three.rival");

            CardInteraction tresBastosCard = _matchManager.BuscarCartaEnManoJugador(_tresBastos);
            yield return EsperarInspeccionCarta(
                tresBastosCard,
                "6.three",
                "6.three.inspect",
                "6.three.sheet");

            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "6.truc",
                "trucar.hint");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Accept(ScoreBoard.Opponent),
                "6.truc.reply");

            yield return EsperarCartaJugador(
                _tresBastos,
                "6.three.play",
                "6.three.hint");

            yield return new WaitForSeconds(0.55f);

            // Baza 3: Jugador remata con 7 de Oros (100) > Rival 7 de Copas (80)
            yield return EsperarCartaJugador(
                _sieteOros,
                "6.seven",
                "6.seven.hint");

            yield return EjecutarCartaRivalConDialogo(
                _sieteCopas,
                "6.seven.reply");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        // ------------------------------------------------------------------
        // MANO 7 · Gran Final: Apilar 2 Cartas + 2 Reyes y Quatre val (11-2 -> 15-2!)
        // ------------------------------------------------------------------
        private IEnumerator EjecutarMano7_ApilamientoYVictoriaFinal()
        {
            yield return _overlay.ShowMessageAndWait(
                "7.intro",
                "continue");

            yield return _overlay.ShowMessageAndWait(
                "7.kings",
                "7.kings.ok");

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
                "7.carlsen",
                "7.carlsen.inspect",
                "7.carlsen.sheet");

            // Baza 1: Fernando Alonso sacrifica Baza 1 -> carga +1 (Alonso) Y +1 (Muhammad Ali)!
            CardInteraction alonsoCard = _matchManager.BuscarCartaEnManoJugador(_spcAlonso);
            yield return EsperarInspeccionCarta(
                alonsoCard,
                "7.alonso",
                "7.alonso.inspect",
                "7.alonso.sheet");

            yield return EsperarCartaJugador(
                _spcAlonso,
                "7.alonso.play",
                "7.alonso.hint");

            yield return EjecutarCartaRivalConDialogo(
                _cincoCopas,
                "7.alonso.reply");

            // Baza 2: Rival abre con 7 DE OROS (100) -> Jugador inspecciona CARLOS ALCARAZ (70 + 35 = 105 > 100!)
            yield return EjecutarCartaRivalConDialogo(
                _sieteOros,
                "7.seven.rival");

            CardInteraction alcarazCard = _matchManager.BuscarCartaEnManoJugador(_spcAlcaraz);
            yield return EsperarInspeccionCarta(
                alcarazCard,
                "7.alcaraz",
                "7.alcaraz.inspect",
                "7.alcaraz.sheet");

            // Escalada completa hasta Quatre val (4 garbanzos para ganar 11 -> 15!)
            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "7.raise",
                "trucar.hint");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Raise(ScoreBoard.Opponent, (int)TrucLevel.Retruc),
                "7.raise.reply");

            yield return EsperarBotonJugador(
                BetButtonKind.Trucar,
                "7.quatre",
                "7.quatre.hint");

            yield return EjecutarApuestaRivalConDialogo(
                PlayerAction.Accept(ScoreBoard.Opponent),
                "7.quatre.reply");

            yield return EsperarCartaJugador(
                _spcAlcaraz,
                "7.alcaraz.play",
                "7.alcaraz.hint");

            yield return new WaitForSeconds(0.65f);

            yield return _overlay.ShowMessageAndWait(
                "7.alcaraz.win",
                "continue");

            // Baza 3: 1-1 decisiva -> Michael Jordan (80 + 20 en 3.ª baza + 5 Magnus Carlsen = 105 > 3 Espadas 90!)
            CardInteraction jordanCard = _matchManager.BuscarCartaEnManoJugador(_spcJordan);
            yield return EsperarInspeccionCarta(
                jordanCard,
                "7.jordan",
                "7.jordan.inspect",
                "7.jordan.sheet");

            yield return EsperarCartaJugador(
                _spcJordan,
                "7.jordan.play",
                "7.jordan.hint");

            yield return EjecutarCartaRivalConDialogo(
                _tresEspadas,
                "7.jordan.reply");

            yield return new WaitForSeconds(_pausaFinMano);
        }

        private IEnumerator FinalizarTutorialConVictoria()
        {
            BloquearTodaInteraccionJugador();
            GameplaySettings.TutorialCompleted = true;

            yield return _overlay.ShowMessageAndWait(
                "end.win",
                "end.win.ok",
                focusTarget: _matchManager.MarcadorGarbanzosView != null
                    ? _matchManager.MarcadorGarbanzosView.GetComponent<RectTransform>()
                    : null,
                showArrow: false);

            int eleccion = 0;
            yield return _overlay.ShowChoiceAndWait(
                "end.choice",
                primaryLabel: "end.finish",
                secondaryLabel: "end.repeat",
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
                yield return _overlay.ShowMessageAndWait(mensajeTrasAbrirFicha, "continue");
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
                "understood",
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
                    "continue",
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
                    "continue",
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

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Balatruc.Core.Truc;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Balatruc.Presentation.Hud
{
    /// <summary>
    /// Marcador visual de pedres (cigrons / garbanzos) para la partida de Truc.
    /// Muestra la puntuación del rival en la mitad superior (dos columnas verticales y el cigró 15 debajo)
    /// y la del jugador en la mitad inferior (dos columnas verticales y el cigró 15 encima).
    /// </summary>
    [ExecuteAlways]
    public sealed class ScoreBoardView : MonoBehaviour
    {
        public const int PuntosMaximosPorDefecto = 15;

        [Header("Recursos Visuales")]
        [Tooltip("Sprite del cigró (garbanzo) usado para representar cada punto.")]
        [SerializeField] private Sprite _spriteCigro;

        [Header("Colores / Tintes")]
        [Tooltip("Ligero tinte azul para los garbanzos conseguidos por el jugador.")]
        [SerializeField] private Color _colorActivoJugador = new Color(0.65f, 0.85f, 1f, 1f);

        [Tooltip("Ligero tinte rojo para los garbanzos conseguidos por el rival.")]
        [SerializeField] private Color _colorActivoRival = new Color(1f, 0.65f, 0.65f, 1f);

        [Tooltip("Tinte negro/oscuro para los garbanzos que todavía no se han conseguido.")]
        [SerializeField] private Color _colorInactivo = new Color(0.08f, 0.08f, 0.08f, 0.92f);

        [Header("Disposición y Tamaño")]
        [SerializeField] private Vector2 _tamanyoCigro = new Vector2(46f, 46f);
        [SerializeField] private Vector2 _tamanyoCigroFinal = new Vector2(54f, 54f);
        [SerializeField] private float _separacionHorizontalColumnas = 76f;
        [SerializeField] private float _pasoVerticalFilas = 52f;
        [SerializeField] private float _distanciaVerticalMitades = 95f;

        [Header("Instancias de Garbanzos (Auto-generadas)")]
        [SerializeField] private List<Image> _cigronsJugador = new List<Image>(PuntosMaximosPorDefecto);
        [SerializeField] private List<Image> _cigronsRival = new List<Image>(PuntosMaximosPorDefecto);

        private int _puntosJugadorActuales;
        private int _puntosRivalActuales;

        public Sprite SpriteCigro
        {
            get => _spriteCigro;
            set
            {
                _spriteCigro = value;
                AplicarSpritesYColores();
            }
        }

        private void OnEnable()
        {
            AsegurarEstructuraVisual();
            ActualizarPuntuacion(_puntosJugadorActuales, _puntosRivalActuales);
        }

        /// <summary>
        /// Actualiza el marcador visual a partir del <see cref="ScoreBoard"/> de la partida.
        /// </summary>
        public void ActualizarDesdeScoreBoard(ScoreBoard scoreBoard)
        {
            if (scoreBoard == null)
            {
                ActualizarPuntuacion(0, 0);
                return;
            }

            ActualizarPuntuacion(scoreBoard.PlayerScore, scoreBoard.OpponentScore);
        }

        /// <summary>
        /// Actualiza los tintes de los 15 garbanzos del jugador y los 15 del rival según sus puntuaciones actuales.
        /// </summary>
        public void ActualizarPuntuacion(int puntosJugador, int puntosRival)
        {
            _puntosJugadorActuales = Mathf.Clamp(puntosJugador, 0, PuntosMaximosPorDefecto);
            _puntosRivalActuales = Mathf.Clamp(puntosRival, 0, PuntosMaximosPorDefecto);

            AsegurarEstructuraVisual();
            AplicarSpritesYColores();
        }

        [ContextMenu("Reconstruir Garbanzos Marcador")]
        public void ReconstruirEstructuraVisual()
        {
            _cigronsJugador.Clear();
            _cigronsRival.Clear();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }

            AsegurarEstructuraVisual();
            AplicarSpritesYColores();
        }

        public void AsegurarEstructuraVisual()
        {
#if UNITY_EDITOR
            if (_spriteCigro == null)
            {
                _spriteCigro = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Balatruc/Art/Partida/cigro.png");
            }
#endif
            LimpiarReferenciasNulas(_cigronsJugador);
            LimpiarReferenciasNulas(_cigronsRival);

            if (_cigronsJugador.Count == PuntosMaximosPorDefecto && _cigronsRival.Count == PuntosMaximosPorDefecto)
            {
                PosicionarGarbanzos();
                return;
            }

            // Buscar si ya existen en la jerarquía
            Transform contRival = transform.Find("Seccion_Puntos_Rival");
            if (contRival == null)
            {
                GameObject objRival = new GameObject("Seccion_Puntos_Rival", typeof(RectTransform));
                objRival.transform.SetParent(transform, false);
                contRival = objRival.transform;
            }

            Transform contJugador = transform.Find("Seccion_Puntos_Jugador");
            if (contJugador == null)
            {
                GameObject objJug = new GameObject("Seccion_Puntos_Jugador", typeof(RectTransform));
                objJug.transform.SetParent(transform, false);
                contJugador = objJug.transform;
            }

            ConfigurarRectSeccion(contRival.GetComponent<RectTransform>());
            ConfigurarRectSeccion(contJugador.GetComponent<RectTransform>());

            AsegurarListaImagenes(contRival, "Cigro_Rival", _cigronsRival);
            AsegurarListaImagenes(contJugador, "Cigro_Jugador", _cigronsJugador);

            PosicionarGarbanzos();
        }

        private static void ConfigurarRectSeccion(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private void AsegurarListaImagenes(Transform contenedor, string prefijo, List<Image> lista)
        {
            lista.Clear();
            for (int i = 0; i < PuntosMaximosPorDefecto; i++)
            {
                string nombre = $"{prefijo}_{i + 1:00}";
                Transform child = contenedor.Find(nombre);
                GameObject obj;
                if (child == null)
                {
                    obj = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    obj.transform.SetParent(contenedor, false);
                }
                else
                {
                    obj = child.gameObject;
                }

                Image img = obj.GetComponent<Image>();
                if (img == null) img = obj.AddComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                if (_spriteCigro != null) img.sprite = _spriteCigro;

                lista.Add(img);
            }
        }

        private void PosicionarGarbanzos()
        {
            float halfX = _separacionHorizontalColumnas * 0.5f;

            // JUGADOR (Mitad inferior):
            // Dos columnas verticales de 7 garbanzos (de abajo hacia arriba) y el garbanzo 15 encima en el centro.
            float baseBottomYJugador = -_distanciaVerticalMitades - (7f * _pasoVerticalFilas);
            for (int i = 0; i < _cigronsJugador.Count; i++)
            {
                Image img = _cigronsJugador[i];
                if (img == null) continue;
                RectTransform rt = img.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.localScale = Vector3.one;

                if (i < 14)
                {
                    int col = i / 7; // 0 = izquierda, 1 = derecha
                    int row = i % 7; // 0..6 de abajo hacia arriba
                    float x = (col == 0) ? -halfX : halfX;
                    float y = baseBottomYJugador + (row * _pasoVerticalFilas);
                    rt.anchoredPosition = new Vector2(x, y);
                    rt.sizeDelta = _tamanyoCigro;
                }
                else
                {
                    // Garbanzo 15 encima de las dos columnas del jugador
                    float yFinal = baseBottomYJugador + (7f * _pasoVerticalFilas) + (_pasoVerticalFilas * 0.15f);
                    rt.anchoredPosition = new Vector2(0f, yFinal);
                    rt.sizeDelta = _tamanyoCigroFinal;
                }
            }

            // RIVAL (Mitad superior):
            // Dos columnas verticales de 7 garbanzos (de arriba hacia abajo) y el garbanzo 15 debajo en el centro.
            float baseTopYRival = _distanciaVerticalMitades + (7f * _pasoVerticalFilas);
            for (int i = 0; i < _cigronsRival.Count; i++)
            {
                Image img = _cigronsRival[i];
                if (img == null) continue;
                RectTransform rt = img.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.localScale = Vector3.one;

                if (i < 14)
                {
                    int col = i / 7; // 0 = izquierda, 1 = derecha
                    int row = i % 7; // 0..6 de arriba hacia abajo
                    float x = (col == 0) ? -halfX : halfX;
                    float y = baseTopYRival - (row * _pasoVerticalFilas);
                    rt.anchoredPosition = new Vector2(x, y);
                    rt.sizeDelta = _tamanyoCigro;
                }
                else
                {
                    // Garbanzo 15 debajo de las dos columnas del rival
                    float yFinal = baseTopYRival - (7f * _pasoVerticalFilas) - (_pasoVerticalFilas * 0.15f);
                    rt.anchoredPosition = new Vector2(0f, yFinal);
                    rt.sizeDelta = _tamanyoCigroFinal;
                }
            }
        }

        private void AplicarSpritesYColores()
        {
            for (int i = 0; i < _cigronsJugador.Count; i++)
            {
                Image img = _cigronsJugador[i];
                if (img == null) continue;
                if (_spriteCigro != null && img.sprite != _spriteCigro)
                    img.sprite = _spriteCigro;
                img.color = (i < _puntosJugadorActuales) ? _colorActivoJugador : _colorInactivo;
            }

            for (int i = 0; i < _cigronsRival.Count; i++)
            {
                Image img = _cigronsRival[i];
                if (img == null) continue;
                if (_spriteCigro != null && img.sprite != _spriteCigro)
                    img.sprite = _spriteCigro;
                img.color = (i < _puntosRivalActuales) ? _colorActivoRival : _colorInactivo;
            }
        }

        private static void LimpiarReferenciasNulas(List<Image> lista)
        {
            for (int i = lista.Count - 1; i >= 0; i--)
            {
                if (lista[i] == null)
                    lista.RemoveAt(i);
            }
        }
    }
}

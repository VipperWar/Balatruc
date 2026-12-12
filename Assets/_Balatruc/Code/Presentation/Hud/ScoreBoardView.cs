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
    /// Cada garbanzo tiene siempre un borde de silueta azul (jugador) o rojo (rival), más grueso cuando está activo.
    /// </summary>
    [ExecuteAlways]
    public sealed class ScoreBoardView : MonoBehaviour
    {
        public const int PuntosMaximosPorDefecto = 15;

        private const int BorderCanvasSize = 128;
        private const int BorderInnerSize = 104;
        private const float BorderScaleRatio = (float)BorderCanvasSize / BorderInnerSize;

        [Header("Recursos Visuales")]
        [Tooltip("Sprite del cigró (garbanzo) usado para representar cada punto.")]
        [SerializeField] private Sprite _spriteCigro;

        [Header("Colores / Tintes")]
        [Tooltip("Ligero tinte azul para los garbanzos conseguidos por el jugador.")]
        [SerializeField] private Color _colorActivoJugador = new Color(0.65f, 0.85f, 1f, 1f);

        [Tooltip("Ligero tinte rojo para los garbanzos conseguidos por el rival.")]
        [SerializeField] private Color _colorActivoRival = new Color(1f, 0.65f, 0.65f, 1f);

        [Tooltip("Tinte oscuro más claro para los garbanzos que todavía no se han conseguido.")]
        [SerializeField] private Color _colorInactivo = new Color(0.28f, 0.28f, 0.30f, 0.95f);

        [Header("Bordes de Silueta (Siempre visibles, más gruesos al activarse)")]
        [Tooltip("Color del borde azul de los garbanzos del jugador.")]
        [SerializeField] private Color _colorBordeJugador = new Color(0.18f, 0.58f, 1f, 1f);

        [Tooltip("Color del borde rojo de los garbanzos del rival.")]
        [SerializeField] private Color _colorBordeRival = new Color(0.95f, 0.24f, 0.24f, 1f);

        [Tooltip("Grosor del borde (en píxeles de textura base 128) cuando el garbanzo todavía está inactivo.")]
        [SerializeField] [Range(1.5f, 10f)] private float _grosorBordeInactivo = 4.5f;

        [Tooltip("Grosor del borde (en píxeles de textura base 128) cuando el garbanzo está activo/conseguido.")]
        [SerializeField] [Range(2.5f, 11.5f)] private float _grosorBordeActivo = 9.0f;

        [Header("Disposición y Tamaño")]
        [SerializeField] private Vector2 _tamanyoCigro = new Vector2(46f, 46f);
        [SerializeField] private Vector2 _tamanyoCigroFinal = new Vector2(54f, 54f);
        [SerializeField] private float _separacionHorizontalColumnas = 76f;
        [SerializeField] private float _pasoVerticalFilas = 52f;
        [SerializeField] private float _distanciaVerticalMitades = 95f;

        [Header("Instancias de Garbanzos (Auto-generadas)")]
        [SerializeField] private List<Image> _cigronsJugador = new List<Image>(PuntosMaximosPorDefecto);
        [SerializeField] private List<Image> _cigronsRival = new List<Image>(PuntosMaximosPorDefecto);
        [SerializeField] private List<Image> _bordesJugador = new List<Image>(PuntosMaximosPorDefecto);
        [SerializeField] private List<Image> _bordesRival = new List<Image>(PuntosMaximosPorDefecto);

        private int _puntosJugadorActuales;
        private int _puntosRivalActuales;

        private static Sprite _cachedSourceSprite;
        private static float _cachedRadiusThin = -1f;
        private static float _cachedRadiusThick = -1f;
        private static Sprite _spriteBordeFino;
        private static Sprite _spriteBordeGrueso;

        public Sprite SpriteCigro
        {
            get => _spriteCigro;
            set
            {
                _spriteCigro = value;
                AplicarSpritesYColores();
            }
        }

        public Color ColorInactivo
        {
            get => _colorInactivo;
            set
            {
                _colorInactivo = value;
                AplicarSpritesYColores();
            }
        }

        private void OnEnable()
        {
            AsegurarEstructuraVisual();
            ActualizarPuntuacion(_puntosJugadorActuales, _puntosRivalActuales);
        }

        private void OnValidate()
        {
            if (_grosorBordeActivo < _grosorBordeInactivo)
                _grosorBordeActivo = _grosorBordeInactivo + 1.5f;

            if (isActiveAndEnabled && _cigronsJugador.Count == PuntosMaximosPorDefecto)
            {
                AplicarSpritesYColores();
            }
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
        /// Actualiza los tintes y el grosor de los bordes de los 15 garbanzos del jugador y los 15 del rival.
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
            _bordesJugador.Clear();
            _bordesRival.Clear();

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
            LimpiarReferenciasNulas(_bordesJugador);
            LimpiarReferenciasNulas(_bordesRival);

            bool estructuraCompleta =
                _cigronsJugador.Count == PuntosMaximosPorDefecto &&
                _cigronsRival.Count == PuntosMaximosPorDefecto &&
                _bordesJugador.Count == PuntosMaximosPorDefecto &&
                _bordesRival.Count == PuntosMaximosPorDefecto;

            if (estructuraCompleta)
            {
                PosicionarGarbanzos();
                return;
            }

            // Buscar o crear las dos mitades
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

            // Contenedores de bordes (siempre primer hijo para dibujarse DETRÁS de cada garbanzo)
            Transform contBordesRival = AsegurarContenedorBordes(contRival, "Bordes_Rival");
            Transform contBordesJugador = AsegurarContenedorBordes(contJugador, "Bordes_Jugador");

            AsegurarListaImagenes(contBordesRival, "Borde_Rival", _bordesRival, asignarSpriteCigro: false);
            AsegurarListaImagenes(contBordesJugador, "Borde_Jugador", _bordesJugador, asignarSpriteCigro: false);

            AsegurarListaImagenes(contRival, "Cigro_Rival", _cigronsRival, asignarSpriteCigro: true);
            AsegurarListaImagenes(contJugador, "Cigro_Jugador", _cigronsJugador, asignarSpriteCigro: true);

            PosicionarGarbanzos();
        }

        private static Transform AsegurarContenedorBordes(Transform seccion, string nombre)
        {
            Transform cont = seccion.Find(nombre);
            if (cont == null)
            {
                GameObject obj = new GameObject(nombre, typeof(RectTransform));
                obj.transform.SetParent(seccion, false);
                cont = obj.transform;
            }

            cont.SetAsFirstSibling();
            ConfigurarRectSeccion(cont.GetComponent<RectTransform>());
            return cont;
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

        private void AsegurarListaImagenes(Transform contenedor, string prefijo, List<Image> lista, bool asignarSpriteCigro)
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
                if (asignarSpriteCigro && _spriteCigro != null) img.sprite = _spriteCigro;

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
                Vector2 pos;
                Vector2 size;
                if (i < 14)
                {
                    int col = i / 7; // 0 = izquierda, 1 = derecha
                    int row = i % 7; // 0..6 de abajo hacia arriba
                    float x = (col == 0) ? -halfX : halfX;
                    float y = baseBottomYJugador + (row * _pasoVerticalFilas);
                    pos = new Vector2(x, y);
                    size = _tamanyoCigro;
                }
                else
                {
                    float yFinal = baseBottomYJugador + (7f * _pasoVerticalFilas) + (_pasoVerticalFilas * 0.15f);
                    pos = new Vector2(0f, yFinal);
                    size = _tamanyoCigroFinal;
                }

                AplicarRectCentered(_cigronsJugador[i], pos, size);
                if (i < _bordesJugador.Count)
                {
                    AplicarRectCentered(_bordesJugador[i], pos, size * BorderScaleRatio);
                }
            }

            // RIVAL (Mitad superior):
            // Dos columnas verticales de 7 garbanzos (de arriba hacia abajo) y el garbanzo 15 debajo en el centro.
            float baseTopYRival = _distanciaVerticalMitades + (7f * _pasoVerticalFilas);
            for (int i = 0; i < _cigronsRival.Count; i++)
            {
                Vector2 pos;
                Vector2 size;
                if (i < 14)
                {
                    int col = i / 7; // 0 = izquierda, 1 = derecha
                    int row = i % 7; // 0..6 de arriba hacia abajo
                    float x = (col == 0) ? -halfX : halfX;
                    float y = baseTopYRival - (row * _pasoVerticalFilas);
                    pos = new Vector2(x, y);
                    size = _tamanyoCigro;
                }
                else
                {
                    float yFinal = baseTopYRival - (7f * _pasoVerticalFilas) - (_pasoVerticalFilas * 0.15f);
                    pos = new Vector2(0f, yFinal);
                    size = _tamanyoCigroFinal;
                }

                AplicarRectCentered(_cigronsRival[i], pos, size);
                if (i < _bordesRival.Count)
                {
                    AplicarRectCentered(_bordesRival[i], pos, size * BorderScaleRatio);
                }
            }
        }

        private static void AplicarRectCentered(Image img, Vector2 pos, Vector2 size)
        {
            if (img == null) return;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private void AplicarSpritesYColores()
        {
            AsegurarSpritesBordeSilueta();

            Color bordeJugadorInactivo = _colorBordeJugador;
            bordeJugadorInactivo.a = Mathf.Min(_colorBordeJugador.a, 0.88f);

            Color bordeRivalInactivo = _colorBordeRival;
            bordeRivalInactivo.a = Mathf.Min(_colorBordeRival.a, 0.88f);

            for (int i = 0; i < _cigronsJugador.Count; i++)
            {
                bool activo = i < _puntosJugadorActuales;
                Image img = _cigronsJugador[i];
                if (img != null)
                {
                    if (_spriteCigro != null && img.sprite != _spriteCigro)
                        img.sprite = _spriteCigro;
                    img.color = activo ? _colorActivoJugador : _colorInactivo;
                }

                if (i < _bordesJugador.Count && _bordesJugador[i] != null)
                {
                    Image borde = _bordesJugador[i];
                    Sprite spriteBorde = activo ? _spriteBordeGrueso : _spriteBordeFino;
                    if (spriteBorde != null && borde.sprite != spriteBorde)
                        borde.sprite = spriteBorde;
                    borde.color = activo ? _colorBordeJugador : bordeJugadorInactivo;
                    borde.enabled = spriteBorde != null;
                }
            }

            for (int i = 0; i < _cigronsRival.Count; i++)
            {
                bool activo = i < _puntosRivalActuales;
                Image img = _cigronsRival[i];
                if (img != null)
                {
                    if (_spriteCigro != null && img.sprite != _spriteCigro)
                        img.sprite = _spriteCigro;
                    img.color = activo ? _colorActivoRival : _colorInactivo;
                }

                if (i < _bordesRival.Count && _bordesRival[i] != null)
                {
                    Image borde = _bordesRival[i];
                    Sprite spriteBorde = activo ? _spriteBordeGrueso : _spriteBordeFino;
                    if (spriteBorde != null && borde.sprite != spriteBorde)
                        borde.sprite = spriteBorde;
                    borde.color = activo ? _colorBordeRival : bordeRivalInactivo;
                    borde.enabled = spriteBorde != null;
                }
            }
        }

        // ------------------------------------------------------------------
        // GENERACIÓN PROCEDURAL DE SILUETA DILATADA (BORDE FINO Y BORDE GRUESO)
        // ------------------------------------------------------------------

        private void AsegurarSpritesBordeSilueta()
        {
            if (_spriteCigro == null || _spriteCigro.texture == null)
                return;

            bool needsRebuild =
                _cachedSourceSprite != _spriteCigro ||
                _spriteBordeFino == null ||
                _spriteBordeGrueso == null ||
                !Mathf.Approximately(_cachedRadiusThin, _grosorBordeInactivo) ||
                !Mathf.Approximately(_cachedRadiusThick, _grosorBordeActivo);

            if (!needsRebuild)
                return;

            float[] alphaMask = ExtraerMascaraAlfaConMargen(_spriteCigro);
            if (alphaMask == null)
                return;

            _spriteBordeFino = CrearSpriteSiluetaDilatada(alphaMask, _grosorBordeInactivo);
            _spriteBordeGrueso = CrearSpriteSiluetaDilatada(alphaMask, _grosorBordeActivo);
            _cachedSourceSprite = _spriteCigro;
            _cachedRadiusThin = _grosorBordeInactivo;
            _cachedRadiusThick = _grosorBordeActivo;
        }

        private static float[] ExtraerMascaraAlfaConMargen(Sprite source)
        {
            Texture2D srcTex = source.texture;
            if (srcTex == null) return null;

            RenderTexture rt = RenderTexture.GetTemporary(BorderInnerSize, BorderInnerSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            RenderTexture previous = RenderTexture.active;
            Texture2D readable = null;

            try
            {
                Graphics.Blit(srcTex, rt);
                RenderTexture.active = rt;

                readable = new Texture2D(BorderInnerSize, BorderInnerSize, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, BorderInnerSize, BorderInnerSize), 0, 0);
                readable.Apply();

                Color32[] pixels = readable.GetPixels32();
                float[] paddedMask = new float[BorderCanvasSize * BorderCanvasSize];
                int pad = (BorderCanvasSize - BorderInnerSize) / 2;

                for (int y = 0; y < BorderInnerSize; y++)
                {
                    int dstRow = (y + pad) * BorderCanvasSize + pad;
                    int srcRow = y * BorderInnerSize;
                    for (int x = 0; x < BorderInnerSize; x++)
                    {
                        paddedMask[dstRow + x] = pixels[srcRow + x].a / 255f;
                    }
                }

                return paddedMask;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                if (readable != null)
                {
                    if (Application.isPlaying)
                        Destroy(readable);
                    else
                        DestroyImmediate(readable);
                }
            }
        }

        private static Sprite CrearSpriteSiluetaDilatada(float[] alphaMask, float radius)
        {
            int size = BorderCanvasSize;
            int ceilR = Mathf.Clamp(Mathf.CeilToInt(radius + 1f), 1, (BorderCanvasSize - BorderInnerSize) / 2);
            float maxDistSq = (radius + 1f) * (radius + 1f);

            Color32[] outPixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                int yMin = Mathf.Max(0, y - ceilR);
                int yMax = Mathf.Min(size - 1, y + ceilR);

                for (int x = 0; x < size; x++)
                {
                    int idx = y * size + x;
                    if (alphaMask[idx] >= 0.5f)
                    {
                        outPixels[idx] = new Color32(255, 255, 255, 255);
                        continue;
                    }

                    int xMin = Mathf.Max(0, x - ceilR);
                    int xMax = Mathf.Min(size - 1, x + ceilR);
                    float bestDistSq = float.MaxValue;

                    for (int sy = yMin; sy <= yMax; sy++)
                    {
                        int dy = sy - y;
                        int dy2 = dy * dy;
                        int rowOffset = sy * size;

                        for (int sx = xMin; sx <= xMax; sx++)
                        {
                            if (alphaMask[rowOffset + sx] < 0.35f) continue;

                            int dx = sx - x;
                            float d2 = dx * dx + dy2;
                            if (d2 < bestDistSq)
                            {
                                bestDistSq = d2;
                            }
                        }
                    }

                    if (bestDistSq <= maxDistSq)
                    {
                        float dist = Mathf.Sqrt(bestDistSq);
                        float edgeAlpha = Mathf.Clamp01(radius + 0.85f - dist);
                        byte a = (byte)Mathf.RoundToInt(edgeAlpha * 255f);
                        outPixels[idx] = new Color32(255, 255, 255, a);
                    }
                    else
                    {
                        outPixels[idx] = new Color32(255, 255, 255, 0);
                    }
                }
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.DontSave;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(outPixels);
            tex.Apply();

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sp.hideFlags = HideFlags.DontSave;
            return sp;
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

using System;
using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Ajustes de las nubes del sueño, compartidos por todas las islas y pasillos (los lee DreamCloudField).
    /// Se cambian en el inspector, también en Play: las nubes se vuelven a colocar al momento y el cambio se queda
    /// (es un asset). La herramienta del sueño solo rellena los materiales: no pisa lo que se ajuste aquí.
    /// Asset: Art/Environment/Dream/DreamCloudSettings.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Balatruc/Tutorial/Ajustes de nubes", fileName = "DreamCloudSettings")]
    public sealed class DreamCloudSettings : ScriptableObject
    {
        /// <summary>Algún valor ha cambiado en el inspector.</summary>
        public static event Action<DreamCloudSettings> Changed;

        [Tooltip("Un material por textura de nube. Los rellena Balatruc > Tutorial > Crear o actualizar el sueño.")]
        public Material[] materials = Array.Empty<Material>();

        [Tooltip("Las mismas nubes a 128 px: estiradas se ven desenfocadas (las lejanas). Los rellena la herramienta.")]
        public Material[] blurredMaterials = Array.Empty<Material>();

        [Tooltip("Nubes del marco (Textures/CloudsFrame): siluetas oscuras a contraluz con el desenfoque y el color ya " +
                 "hechos en Blender. Las usan los planos de delante con «Frame». Los rellena la herramienta.")]
        public Material[] frameMaterials = Array.Empty<Material>();

        [Tooltip("Material de la bruma del mar de nubes (degradado). Lo rellena la herramienta.")]
        public Material hazeMaterial;

        [Tooltip("Cambia la colocación al azar de todas las nubes.")]
        public int seed;

        [Header("Salas: nubes lejanas alrededor de la isla")]
        [Tooltip("Nubes por isla. Solo se colocan en el vacío que la isla deja en pantalla.")]
        [Range(0, 300)] public int roomCount = 70;

        [Tooltip("Ancho mínimo y máximo de cada nube, en metros.")]
        public Vector2 roomWidth = new Vector2(2.5f, 6f);

        [Tooltip("Hasta dónde llegan más allá del borde de la isla, en metros de pantalla.")]
        [Min(1f)] public float roomSpread = 14f;

        [Tooltip("Profundidad mínima y máxima por detrás y por debajo de la isla, en metros.")]
        public Vector2 roomDepth = new Vector2(25f, 60f);

        [Tooltip("Cada nube toma un color al azar entre estos dos.")]
        [ColorUsage(false, true)] public Color roomColorA = new Color(0.55f, 0.6f, 0.8f);
        [ColorUsage(false, true)] public Color roomColorB = new Color(0.85f, 0.8f, 0.95f);

        [Tooltip("Opacidad mínima y máxima (0–1).")]
        public Vector2 roomAlpha = new Vector2(0.6f, 0.9f);

        [Tooltip("Usar las nubes desenfocadas (se leen más lejanas).")]
        public bool roomBlurred;

        [Header("Pasillos: mar de nubes por capas")]
        [Tooltip("Capas del mar, de la más cercana a la más lejana. Con la cámara de pasillo en perspectiva (mira hacia " +
                 "abajo) cada capa más lejana sale más arriba en pantalla, más pequeña y más tenue: así se lee la profundidad. " +
                 "Z es la distancia por detrás del centro del puente (el puente ocupa de −3 a 3).")]
        public SeaLayer[] corridorSeaLayers =
        {
            new SeaLayer("Cerca", z: 5f, top: -0.6f, width: new Vector2(10f, 15f), per10m: 3f, lightColors: true,
                         color: Color.white, blurred: false, drift: 0.12f, veil: 0f, veilTop: 0f, veilFade: 4f),
            new SeaLayer("Media", z: 16f, top: -3.5f, width: new Vector2(13f, 19f), per10m: 2f, lightColors: false,
                         color: new Color(0.9f, 0.87f, 0.98f), blurred: true, drift: -0.08f, veil: 0.45f, veilTop: -4.5f, veilFade: 6f),
            new SeaLayer("Honda", z: 32f, top: -6.5f, width: new Vector2(17f, 25f), per10m: 1.5f, lightColors: false,
                         color: new Color(0.84f, 0.81f, 0.95f), blurred: true, drift: 0.05f, veil: 0.6f, veilTop: -8f, veilFade: 8f),
            new SeaLayer("Abismo", z: 55f, top: -10f, width: new Vector2(24f, 34f), per10m: 1f, lightColors: false,
                         color: new Color(0.8f, 0.77f, 0.92f), blurred: true, drift: -0.03f, veil: 1f, veilTop: -12f, veilFade: 10f),
        };

        [Tooltip("Tamaño de todas las nubes del mar (multiplica el ancho de cada capa).")]
        [Range(0.25f, 3f)] public float corridorSeaSize = 1f;

        [Tooltip("Color de los velos de bruma que hay detrás de cada capa.")]
        [ColorUsage(false, true)] public Color corridorHazeColor = new Color(0.74f, 0.71f, 0.87f);

        [Tooltip("Solo con cámara ortográfica: paralaje del mar (negativo = primer plano). En perspectiva no se usa.")]
        [Range(-0.5f, 0f)] public float corridorSeaParallax = -0.12f;

        [Header("Pasillos: nubes delante del puente (marco)")]
        [Tooltip("Planos de nubes entre el puente y la cámara, del más lejano al más cercano. Se colocan en pantalla " +
                 "(alturas de 0 = borde de abajo a 1 = borde de arriba), así que no tapan el puente. El más cercano, oscuro, " +
                 "hace de marco. Solo con la cámara de pasillo en perspectiva.")]
        public FrontLayer[] corridorFrontLayers =
        {
            new FrontLayer("Lila", distance: 14f, bottomTops: new Vector2(0.18f, 0.23f), bottomPerScreen: 2f,
                           topBottoms: new Vector2(0.9f, 1f), topPerScreen: 0f, width: new Vector2(0.3f, 0.5f),
                           color: new Color(0.8f, 0.74f, 0.92f, 0.75f), blurred: false, drift: 0.05f),
            new FrontLayer("Marco", distance: 7f, bottomTops: new Vector2(0.14f, 0.2f), bottomPerScreen: 3f,
                           topBottoms: new Vector2(0.84f, 0.93f), topPerScreen: 0.35f, width: new Vector2(0.45f, 0.7f),
                           color: Color.white, blurred: false, drift: 0f, frame: true),
        };

        [Tooltip("Cuerpo del marco: un degradado del color de las nubes del marco, delante de su parte de abajo, que baja muy por " +
                 "debajo de la pantalla. Sin zoom apenas se ve; al alejar, el marco se queda atrás y encoge (no va pegado " +
                 "a la cámara) y lo que asoma por debajo es este cuerpo en vez del vacío. Alfa 0 = sin cuerpo.")]
        [ColorUsage(true, false)] public Color corridorFrameFillColor = new Color(0.13f, 0.1f, 0.25f, 1f);

        [Tooltip("Altura en pantalla (sin zoom) donde empieza el cuerpo del marco, transparente (0 = borde de abajo). " +
                 "Con 0 no se ve sin zoom; si sube mucho, tapa la parte de arriba de las nubes del marco y se ve su borde recto.")]
        [Range(-0.5f, 0.5f)] public float corridorFrameFillTop = 0f;

        [Tooltip("Cuánto tarda en volverse opaco desde su borde de arriba, en altos de pantalla.")]
        [Range(0.02f, 0.5f)] public float corridorFrameFillFade = 0.08f;

        [Header("Pasillos: nubes del fondo (con paralaje)")]
        [Tooltip("Nubes por cada 10 m de la capa del fondo (mide 1,8 veces el pasillo).")]
        [Range(0f, 10f)] public float corridorBackgroundPer10m = 1.6f;

        [Tooltip("Ancho mínimo y máximo de cada nube, en metros.")]
        public Vector2 corridorBackgroundWidth = new Vector2(9f, 15f);

        [Tooltip("Usar las nubes desenfocadas en el fondo (se leen más lejanas).")]
        public bool corridorBackgroundBlurred = true;

        [Header("Colores claros (pasillos)")]
        [Tooltip("Las nubes del fondo y de la primera fila del mar los usan por turnos.")]
        [ColorUsage(false, true)] public Color[] lightColors = { new Color(0.95f, 0.9f, 1f), new Color(1f, 0.92f, 0.95f), new Color(0.8f, 0.78f, 0.95f) };

        /// <summary>Una capa del mar de nubes de los pasillos.</summary>
        [Serializable]
        public sealed class SeaLayer
        {
            [Tooltip("Solo para reconocerla en el inspector.")]
            public string name;

            [Tooltip("Distancia por detrás del centro del puente, en metros (negativo = por delante).")]
            public float z;

            [Tooltip("Altura del borde de arriba de las nubes (el suelo del puente está en 0).")]
            public float top;

            [Tooltip("Ancho mínimo y máximo de cada nube, en metros. Las lejanas se ven más pequeñas: conviene más ancho.")]
            public Vector2 width;

            [Tooltip("Nubes por cada 10 m. La capa es más ancha cuanto más lejos está (la vista se abre con la distancia).")]
            [Range(0f, 10f)] public float per10m;

            [Tooltip("Usar los colores claros por turnos en vez del color de la capa.")]
            public bool lightColors;

            [Tooltip("Color de las nubes de la capa (más cerca del de la bruma cuanto más lejos).")]
            [ColorUsage(true, true)] public Color color;

            [Tooltip("Nubes desenfocadas (texturas a 128 px): se leen más lejanas.")]
            public bool blurred;

            [Tooltip("Deriva horizontal en m/s (el signo es el sentido). Más lenta cuanto más lejos.")]
            [Range(-1f, 1f)] public float drift;

            [Tooltip("Opacidad del velo de bruma justo detrás de esta capa: tapa las capas de detrás por debajo de su borde. " +
                     "0 = sin velo. La última capa debería tener 1 para que no se vea el fondo vacío.")]
            [Range(0f, 1f)] public float veil;

            [Tooltip("Altura a la que empieza el velo (por encima no tapa nada).")]
            public float veilTop;

            [Tooltip("Metros que tarda el velo en pasar de transparente a su opacidad.")]
            [Min(0.5f)] public float veilFade;

            public SeaLayer() { }

            public SeaLayer(string name, float z, float top, Vector2 width, float per10m, bool lightColors, Color color,
                            bool blurred, float drift, float veil, float veilTop, float veilFade)
            {
                this.name = name;
                this.z = z;
                this.top = top;
                this.width = width;
                this.per10m = per10m;
                this.lightColors = lightColors;
                this.color = color;
                this.blurred = blurred;
                this.drift = drift;
                this.veil = veil;
                this.veilTop = veilTop;
                this.veilFade = veilFade;
            }
        }

        /// <summary>Un plano de nubes entre el puente y la cámara de pasillo (colocado en pantalla).</summary>
        [Serializable]
        public sealed class FrontLayer
        {
            [Tooltip("Solo para reconocerlo en el inspector.")]
            public string name;

            [Tooltip("Distancia a la cámara sin zoom, en metros (el puente está a unos 23).")]
            [Min(0.5f)] public float distance;

            [Tooltip("Nubes de abajo: altura en pantalla de su borde de arriba (0 = abajo del todo, 1 = arriba). El " +
                     "borde de delante del puente está hacia 0,22: por debajo de eso no lo tapan.")]
            public Vector2 bottomTops;

            [Tooltip("Nubes de abajo por cada ancho de pantalla.")]
            [Range(0f, 8f)] public float bottomPerScreen;

            [Tooltip("Nubes de arriba (cuelgan del borde de arriba): altura en pantalla de su borde de abajo.")]
            public Vector2 topBottoms;

            [Tooltip("Nubes de arriba por cada ancho de pantalla (0 = ninguna; menos de 1 = solo de vez en cuando).")]
            [Range(0f, 8f)] public float topPerScreen;

            [Tooltip("Ancho mínimo y máximo de cada nube, en anchos de pantalla.")]
            public Vector2 width;

            [Tooltip("Color de las nubes (el alfa las hace más transparentes).")]
            [ColorUsage(true, true)] public Color color;

            [Tooltip("Nubes desenfocadas: fuera de foco, como un primer plano muy cercano.")]
            public bool blurred;

            [Tooltip("Usa las nubes del marco (frameMaterials) en vez de las normales. Ya traen su color y su " +
                     "desenfoque: el color de arriba en blanco y «Blurred» desactivado.")]
            public bool frame;

            [Tooltip("Deriva horizontal en m/s (el signo es el sentido).")]
            [Range(-1f, 1f)] public float drift;

            public FrontLayer() { }

            public FrontLayer(string name, float distance, Vector2 bottomTops, float bottomPerScreen, Vector2 topBottoms,
                              float topPerScreen, Vector2 width, Color color, bool blurred, float drift, bool frame = false)
            {
                this.frame = frame;
                this.name = name;
                this.distance = distance;
                this.bottomTops = bottomTops;
                this.bottomPerScreen = bottomPerScreen;
                this.topBottoms = topBottoms;
                this.topPerScreen = topPerScreen;
                this.width = width;
                this.color = color;
                this.blurred = blurred;
                this.drift = drift;
            }
        }

        /// <summary>Sube con cada cambio: DreamCloudField recoloca si lo que tiene es de una versión anterior.</summary>
        [NonSerialized] public int Version;

        private void OnValidate()
        {
            Version++;
            Changed?.Invoke(this);
        }
    }
}

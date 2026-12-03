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

        [Header("Pasillos: mar de nubes bajo el puente")]
        [Tooltip("Nubes de cada una de las tres filas por cada 10 m de pasillo (el mar sobresale 12 m por cada lado).")]
        [Range(0f, 10f)] public float corridorSeaPer10m = 2f;

        [Tooltip("Tamaño de las nubes del mar (1 = 8–18 m de ancho según la fila).")]
        [Range(0.25f, 3f)] public float corridorSeaSize = 1f;

        [Tooltip("Color de la segunda fila (la primera usa los colores claros) y de la tercera, la más honda.")]
        [ColorUsage(false, true)] public Color corridorSeaMid = new Color(0.75f, 0.72f, 0.88f);
        [ColorUsage(false, true)] public Color corridorSeaDeep = new Color(0.56f, 0.56f, 0.73f);

        [Header("Pasillos: disimular el mar de nubes")]
        [Tooltip("Opacidad de la bruma de delante, que hunde la parte de abajo de las nubes (0 = sin ella).")]
        [Range(0f, 1f)] public float corridorFrontHaze = 0.85f;

        [Tooltip("Altura (m) a la que empieza la bruma de delante: por encima no tapa nada. El suelo del puente está en 0.")]
        public float corridorFrontHazeTop = -1f;

        [Tooltip("Metros que tarda la bruma de delante en pasar de transparente a su opacidad.")]
        [Min(0.5f)] public float corridorFrontHazeFade = 4f;

        [Tooltip("Color de las dos brumas del mar (la de delante; la de detrás usa el de su material).")]
        [ColorUsage(false, true)] public Color corridorHazeColor = new Color(0.52f, 0.53f, 0.7f);

        [Tooltip("Filas del mar con las nubes desenfocadas, empezando por la más honda (0 = ninguna, 3 = todas).")]
        [Range(0, 3)] public int corridorSeaBlurredRows = 2;

        [Tooltip("Deriva horizontal de la primera fila, en m/s. Cada fila va en sentido contrario y más despacio que la de encima.")]
        [Range(0f, 1f)] public float corridorSeaDrift = 0.12f;

        [Tooltip("Paralaje del mar: negativo = primer plano (al andar se desplaza más que el puente). 0 = pegado al pasillo.")]
        [Range(-0.5f, 0f)] public float corridorSeaParallax = -0.12f;

        [Header("Pasillos: nubes del fondo (con paralaje)")]
        [Tooltip("Nubes por cada 10 m de la capa del fondo (mide 1,8 veces el pasillo).")]
        [Range(0f, 10f)] public float corridorBackgroundPer10m = 1.6f;

        [Tooltip("Ancho mínimo y máximo de cada nube, en metros.")]
        public Vector2 corridorBackgroundWidth = new Vector2(9f, 15f);

        [Header("Colores claros (pasillos)")]
        [Tooltip("Las nubes del fondo y de la primera fila del mar los usan por turnos.")]
        [ColorUsage(false, true)] public Color[] lightColors = { new Color(0.95f, 0.9f, 1f), new Color(1f, 0.92f, 0.95f), new Color(0.8f, 0.78f, 0.95f) };

        /// <summary>Sube con cada cambio: DreamCloudField recoloca si lo que tiene es de una versión anterior.</summary>
        [NonSerialized] public int Version;

        private void OnValidate()
        {
            Version++;
            Changed?.Invoke(this);
        }
    }
}

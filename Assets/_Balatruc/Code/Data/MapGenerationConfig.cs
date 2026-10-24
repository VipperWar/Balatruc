using Balatruc.Core.Map;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Asset con los parámetros del generador de pisos (tamaño, ramas, sala secreta y reglas por tipo de sala).
    /// Uno por sector si queréis variar las reglas. La lógica está en Core (MapGenerator).
    /// </summary>
    [CreateAssetMenu(fileName = "MapGenerationConfig", menuName = "Balatruc/Mapa/Configuración del generador")]
    public sealed class MapGenerationConfig : ScriptableObject
    {
        [SerializeField] private MapGenerationSettings settings = new MapGenerationSettings();

        public MapGenerationSettings Settings => settings;
    }
}

using Balatruc.Core.Cards;
using UnityEngine;

namespace Balatruc.Presentation.Cards
{
    /// <summary>
    /// Configuración de sprites de palos usada por la ventana de ayuda de cartas (<see cref="CardTooltipView"/>).
    /// Vive en <c>Assets/_Balatruc/Resources/CardTooltipAssets.asset</c>.
    /// </summary>
    [CreateAssetMenu(fileName = "CardTooltipAssets", menuName = "Balatruc/Cartas/Assets de Tooltip")]
    public sealed class CardTooltipAssets : ScriptableObject
    {
        public const string ResourcePath = "CardTooltipAssets";

        [Header("Palos de la baraja española")]
        [SerializeField] private Sprite logoOros;
        [SerializeField] private Sprite logoCopas;
        [SerializeField] private Sprite logoEspadas;
        [SerializeField] private Sprite logoBastos;

        [Header("Palos especiales")]
        [SerializeField] private Sprite logoDeportes;
        [SerializeField] private Sprite logoJuegosMesa;
        [UnityEngine.Serialization.FormerlySerializedAs("logoTgcAnime")]
        [SerializeField] private Sprite logoAnime;
        [SerializeField] private Sprite logoCriaturas;
        [SerializeField] private Sprite logoVideojuegos;
        [SerializeField] private Sprite logoJuegosAzar;

        [Header("Fases visuales de Exodia El Prohibido (Pierna Izq -> Pierna Der -> Brazo Izq -> Brazo Der -> Cabeza)")]
        [SerializeField] private Sprite[] exodiaStageSprites = new Sprite[5];

        private static CardTooltipAssets _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _loaded = null;

        public static CardTooltipAssets Instance
        {
            get
            {
                if (_loaded == null) _loaded = Resources.Load<CardTooltipAssets>(ResourcePath);
                return _loaded;
            }
        }

        public Sprite LogoOros => logoOros;
        public Sprite LogoCopas => logoCopas;
        public Sprite LogoEspadas => logoEspadas;
        public Sprite LogoBastos => logoBastos;

        public Sprite GetSuitSprite(Suit suit)
        {
            Sprite candidate = suit switch
            {
                Suit.Oros => logoOros,
                Suit.Copas => logoCopas,
                Suit.Espadas => logoEspadas,
                Suit.Bastos => logoBastos,
                Suit.Anime => logoAnime,
                Suit.Deportes => logoDeportes,
                Suit.Criaturas => logoCriaturas,
                Suit.JuegosMesa => logoJuegosMesa,
                _ => logoEspadas
            };
            return candidate != null ? candidate : logoEspadas;
        }

        public Sprite GetSpecialFamilySprite(CardFamily family)
        {
            Sprite candidate = family switch
            {
                CardFamily.Deportes => logoDeportes,
                CardFamily.JuegosMesa => logoJuegosMesa,
                CardFamily.Anime => logoAnime,
                CardFamily.Criaturas => logoCriaturas,
                CardFamily.Videojuegos => logoVideojuegos,
                CardFamily.JuegosAzar => logoJuegosAzar,
                _ => logoEspadas
            };

            return candidate != null ? candidate : logoEspadas;
        }

        public void SetLogos(
            Sprite oros,
            Sprite copas,
            Sprite espadas,
            Sprite bastos,
            Sprite deportes = null,
            Sprite juegosMesa = null,
            Sprite anime = null,
            Sprite criaturas = null,
            Sprite videojuegos = null,
            Sprite juegosAzar = null)
        {
            logoOros = oros;
            logoCopas = copas;
            logoEspadas = espadas;
            logoBastos = bastos;

            logoDeportes = deportes != null ? deportes : espadas;
            logoJuegosMesa = juegosMesa != null ? juegosMesa : espadas;
            logoAnime = anime != null ? anime : espadas;
            logoCriaturas = criaturas != null ? criaturas : espadas;
            logoVideojuegos = videojuegos != null ? videojuegos : espadas;
            logoJuegosAzar = juegosAzar != null ? juegosAzar : espadas;
        }

        public Sprite GetExodiaStageSprite(int stageIndex)
        {
            if (exodiaStageSprites == null || exodiaStageSprites.Length == 0) return null;
            int clamped = Mathf.Clamp(stageIndex, 0, exodiaStageSprites.Length - 1);
            return exodiaStageSprites[clamped];
        }

        public void SetExodiaStageSprites(Sprite leftLeg, Sprite rightLeg, Sprite leftArm, Sprite rightArm, Sprite head)
        {
            exodiaStageSprites = new[] { leftLeg, rightLeg, leftArm, rightArm, head };
        }
    }
}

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

        [Header("Palos especiales (placeholder: espada hasta tener los logos finales)")]
        [SerializeField] private Sprite logoDeportes;
        [SerializeField] private Sprite logoJuegosMesa;
        [SerializeField] private Sprite logoTgcAnime;
        [SerializeField] private Sprite logoCriaturas;
        [SerializeField] private Sprite logoVideojuegos;
        [SerializeField] private Sprite logoJuegosAzar;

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
            return suit switch
            {
                Suit.Oros => logoOros,
                Suit.Copas => logoCopas,
                Suit.Espadas => logoEspadas,
                Suit.Bastos => logoBastos,
                _ => logoEspadas
            };
        }

        public Sprite GetSpecialFamilySprite(CardFamily family)
        {
            Sprite candidate = family switch
            {
                CardFamily.Deportes => logoDeportes,
                CardFamily.JuegosMesa => logoJuegosMesa,
                CardFamily.TGCAnime => logoTgcAnime,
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
            Sprite tgcAnime = null,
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
            logoTgcAnime = tgcAnime != null ? tgcAnime : espadas;
            logoCriaturas = criaturas != null ? criaturas : espadas;
            logoVideojuegos = videojuegos != null ? videojuegos : espadas;
            logoJuegosAzar = juegosAzar != null ? juegosAzar : espadas;
        }
    }
}

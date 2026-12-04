using UnityEngine;
using UnityEngine.EventSystems;

namespace Balatruc.Deck
{
    /// <summary>
    /// Coloca temporalmente la carta como último hermano al pasar el ratón por encima dentro de un desplegable
    /// con <c>RectMask2D</c>, evitando que necesite <c>Canvas.overrideSorting</c> (que rompería el recorte del scroll).
    /// </summary>
    public sealed class DrawerCardHoverOrder : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData eventData)
        {
            transform.SetAsLastSibling();
        }
    }
}

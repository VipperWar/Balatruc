using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Balatruc.Combat
{
    /// <summary>
    /// Detecta clics izquierdos sobre una carta de Rey pasivo en la mesa de Truc
    /// (por ejemplo, Doraemon o Jenga) sin interferir con el tooltip por clic derecho ni el hover.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KingCardClickTrigger : MonoBehaviour, IPointerClickHandler
    {
        private int _slotIndex;
        private Action<int> _onLeftClick;

        public void Configure(int slotIndex, Action<int> onLeftClick)
        {
            _slotIndex = slotIndex;
            _onLeftClick = onLeftClick;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
                return;

            _onLeftClick?.Invoke(_slotIndex);
        }
    }
}

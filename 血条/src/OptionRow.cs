using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SilkHealthBars
{
    // Native menu selection, cursor animations and audio, without a MenuSetting that writes game preferences.
    internal sealed class OptionRow : MenuSelectable, ISubmitHandler, IPointerClickHandler, IScrollHandler
    {
        internal Action<int> Change;
        internal Text Label, Value;

        void Step(int delta)
        {
            if (!IsActive() || !IsInteractable()) return;
            Change(delta);
            if (uiAudioPlayer) uiAudioPlayer.PlaySlider();
        }

        public override void OnMove(AxisEventData data)
        {
            if (data.moveDir == MoveDirection.Left || data.moveDir == MoveDirection.Right)
            {
                Step(data.moveDir == MoveDirection.Left ? -1 : 1);
                data.Use();
            }
            else base.OnMove(data);
        }

        public void OnSubmit(BaseEventData data) => Step(1);
        public void OnPointerClick(PointerEventData data)
        {
            bool left = data.button == PointerEventData.InputButton.Right ||
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)leftCursor.transform, data.position, data.pressEventCamera);
            Step(left ? -1 : 1);
        }

        public void OnScroll(PointerEventData data)
        {
            if (Mathf.Abs(data.scrollDelta.y) > .01f) Step(data.scrollDelta.y > 0 ? 1 : -1);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PenguinQuarry
{
    public sealed class QuarryButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Action click, doubleClick, press;
        public Action<PointerEventData> hold, release;
        Graphic surface;
        Color normal;
        bool over;
        internal bool wheelDuringPress;

        public void Paint(Color color)
        {
            if (!surface) surface = GetComponent<Graphic>();
            normal = color;
            surface.color = over && normal.a>0 ? Color.Lerp(normal, QuarryUI.White, .13f) : normal;
        }

        public void OnPointerEnter(PointerEventData data) { over = true; Paint(normal); }
        public void OnPointerExit(PointerEventData data) { over = false; Paint(normal); release?.Invoke(data); }
        // A quick flick can release before the input module dispatches its first drag.
        internal static bool WasDragged(PointerEventData data)
        {
            float threshold = EventSystem.current ? Mathf.Max(1, EventSystem.current.pixelDragThreshold) : 10;
            return data.dragging || (data.position - data.pressPosition).sqrMagnitude >= threshold * threshold;
        }

        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            if (wheelDuringPress) return;
            if (data.pointerDrag && data.pointerDrag.GetComponentInParent<ScrollRect>() && WasDragged(data)) return;
            if (doubleClick != null && data.pointerDrag && data.pointerDrag.TryGetComponent<QuarryTreeView>(out var tree))
            {
                tree.Tap(this, data);
                return;
            }
            if (doubleClick != null && data.clickCount > 0 && data.clickCount % 2 == 0)
                doubleClick();
            else click?.Invoke();
        }
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            wheelDuringPress = false;
            press?.Invoke();
            hold?.Invoke(data);
        }
        public void OnPointerUp(PointerEventData data) => release?.Invoke(data);
        void OnDisable() { over = false; if (surface) Paint(normal); release?.Invoke(null); }
    }

    sealed class QuarryListScroll : ScrollRect
    {
        public override void OnInitializePotentialDrag(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && velocity.y != 0)
            {
                data.eligibleForClick = false;
                data.useDragThreshold = false;
            }
            base.OnInitializePotentialDrag(data);
        }

        public override void OnBeginDrag(PointerEventData data)
        {
            // ScrollRect normally discards the first movement when establishing its origin.
            var position = data.position;
            if (!data.useDragThreshold) data.position = data.pressPosition;
            base.OnBeginDrag(data);
            data.position = position;
        }
    }

    sealed class QuarryListWheel : MonoBehaviour, IScrollHandler, IInitializePotentialDragHandler
    {
        public ScrollRect forwardTo;

        public void OnInitializePotentialDrag(PointerEventData data)
        {
            if (forwardTo && data.button == PointerEventData.InputButton.Left) forwardTo.StopMovement();
        }

        public void OnScroll(PointerEventData data)
        {
            // A wheel tick need not move the pointer, so Unity can still send a click on release.
            var target = data.pointerClick ? data.pointerClick : data.pointerPress;
            if (target && target.TryGetComponent<QuarryButton>(out var button))
                button.wheelDuringPress = true;

            // The rail is a sibling of the viewport. Only it needs to forward wheel events.
            if (forwardTo) forwardTo.OnScroll(data);
        }
    }
}
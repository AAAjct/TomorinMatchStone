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

        public void Paint(Color color)
        {
            if (!surface) surface = GetComponent<Graphic>();
            normal = color;
            surface.color = over && normal.a>0 ? Color.Lerp(normal, QuarryUI.White, .13f) : normal;
        }

        public void OnPointerEnter(PointerEventData data) { over = true; Paint(normal); }
        public void OnPointerExit(PointerEventData data) { over = false; Paint(normal); release?.Invoke(data); }
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            if (doubleClick != null && data is UnityEngine.InputSystem.UI.ExtendedPointerEventData touch &&
                touch.device is UnityEngine.InputSystem.Touchscreen && data.pointerDrag &&
                data.pointerDrag.TryGetComponent<QuarryTreeView>(out var tree))
            {
                tree.Tap(this);
                return;
            }
            if (doubleClick != null && data.clickCount > 0 && data.clickCount % 2 == 0)
                doubleClick();
            else click?.Invoke();
        }
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            press?.Invoke();
            hold?.Invoke(data);
        }
        public void OnPointerUp(PointerEventData data) => release?.Invoke(data);
        void OnDisable() { over = false; if (surface) Paint(normal); release?.Invoke(null); }
    }
}
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PenguinQuarry
{
    public sealed class QuarryButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Action click, rightClick, press, release;
        public Action<bool> hover;
        Graphic surface;
        Color normal;
        bool over;

        public void Paint(Color color)
        {
            if (!surface) surface = GetComponent<Graphic>();
            normal = color;
            surface.color = over && normal.a>0 ? Color.Lerp(normal, QuarryUI.White, .13f) : normal;
        }

        public void OnPointerEnter(PointerEventData data) { over = true; Paint(normal); hover?.Invoke(true); }
        public void OnPointerExit(PointerEventData data) { over = false; Paint(normal); hover?.Invoke(false); release?.Invoke(); }
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) click?.Invoke();
            else if (data.button == PointerEventData.InputButton.Right && !data.dragging) rightClick?.Invoke();
        }
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) press?.Invoke();
        }
        public void OnPointerUp(PointerEventData data) => release?.Invoke();
        void OnDisable() { over = false; if (surface) Paint(normal); release?.Invoke(); }
    }
}
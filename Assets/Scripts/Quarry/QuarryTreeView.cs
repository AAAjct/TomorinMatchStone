using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PenguinQuarry
{
    public sealed class QuarryTreeView : MonoBehaviour, IDragHandler, IEndDragHandler, IScrollHandler, IPointerClickHandler, IInitializePotentialDragHandler
    {
        public RectTransform map;
        RectTransform View => (RectTransform)transform;
        float Zoom => map.localScale.x;

        Vector2 Local(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(View,screen,null,out var p);
            return p;
        }

        const float PanDuration=.32f;
        Vector2 panStart,panEnd;
        float panUntil;
        const float GlideDuration=.24f;
        Vector2 dragVelocity;
        float lastDragTime;
        bool gliding, resumeDrag;

        public void StopPan()
        {
            panUntil=0;
            gliding=false;
        }

        public void PanTo(Vector2 point)
        {
            gliding=false;
            dragVelocity=Vector2.zero;
            zoomUntil=0;
            panStart=map.anchoredPosition;
            panEnd=View.rect.center-point*Zoom;
            panUntil=Time.unscaledTime+PanDuration;
        }

        public void Focus(Vector2 point)
        {
            StopPan();
            zoomUntil=0;
            map.anchoredPosition=View.rect.center-point*Zoom;
            Clamp();
        }

        public Vector2 minPoint,maxPoint;
        public System.Action onViewChanged;

        public void Clamp()
        {
            var c=View.rect.center;
            map.anchoredPosition=Vector2.Min(c-minPoint*Zoom,
                Vector2.Max(c-maxPoint*Zoom,map.anchoredPosition));
            onViewChanged?.Invoke();
        }

        // Only track presses routed to this view, not the sidebar or modal overlays.
        readonly List<TouchControl> fingers=new List<TouchControl>(2);
        bool pinching, dragged;
        float distance, lastTapTime;
        Vector2 pinchCenter;
        TouchControl remainingFinger;
        Vector2 remainingPosition;
        QuarryButton lastTap;

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left) return;
            resumeDrag=gliding;
            dragged=resumeDrag;
            if(resumeDrag)
            {
                StopPan();
                lastTap=null;
                e.eligibleForClick=false;
                e.useDragThreshold=false;
            }
            dragVelocity=Vector2.zero;
            if(!(e is ExtendedPointerEventData pointer) || !(pointer.device is Touchscreen screen)) return;
            foreach(var finger in screen.touches)
            {
                if(finger.touchId.ReadValue()!=pointer.touchId || fingers.Contains(finger)) continue;
                fingers.Add(finger);
                if(fingers.Count>=2)
                {
                    lastTap=null;
                    StopPan();
                    zoomUntil=0;
                    pinching=true;
                    dragged=true;
                    e.eligibleForClick=false;
                    remainingFinger=null;
                    // Seed the pinch at contact, before either finger can move again.
                    distance=0;
                    if(fingers.Count==2) ReadPinch();
                }
                break;
            }
        }

        void LateUpdate()
        {
            if(panUntil>0)
            {
                float u=Mathf.Clamp01((panUntil-Time.unscaledTime)/(gliding?GlideDuration:PanDuration));
                float t=gliding?1-u*u*u:Mathf.SmoothStep(0,1,1-u);
                map.anchoredPosition=Vector2.Lerp(panStart,panEnd,t);
                if(u<=0) StopPan();
                Clamp();
            }
            if(zoomUntil>0)
            {
                float remaining=Mathf.Clamp01((zoomUntil-Time.unscaledTime)/ZoomDuration);
                if(remaining<=0) zoomUntil=0;
                SetZoom(Mathf.Lerp(zoomTarget,zoomStart,remaining*remaining*remaining),zoomPivot,zoomPivot);
            }
            if(fingers.Count==0) return;
            for(int i=fingers.Count-1;i>=0;i--)
                if(!fingers[i].device.added || !fingers[i].press.isPressed) fingers.RemoveAt(i);

            // Keep ownership until all fingers lift so UI drag and click events cannot fire twice.
            if(fingers.Count==0) pinching=false;
            if(pinching && fingers.Count==1)
            {
                var finger=fingers[0];
                var position=Local(finger.position.ReadValue());
                if(remainingFinger==finger && position!=remainingPosition)
                {
                    map.anchoredPosition+=position-remainingPosition;
                    Clamp();
                }
                remainingFinger=finger;
                remainingPosition=position;
            }
            else remainingFinger=null;
            if(fingers.Count!=2)
            {
                distance=0;
                return;
            }
            ReadPinch();
        }

        void ReadPinch()
        {
            var a=Local(fingers[0].position.ReadValue());
            var b=Local(fingers[1].position.ReadValue());
            UpdatePinch(a,b);
        }

        void UpdatePinch(Vector2 a,Vector2 b)
        {
            var center=(a+b)*.5f;
            float span=Vector2.Distance(a,b);
            // Keep the same map point between both fingers as their midpoint moves.
            if(distance>1 && span>1 && (span!=distance || center!=pinchCenter))
                SetZoom(Mathf.Clamp(Zoom*span/distance,.25f,1.6f),pinchCenter,center);
            pinchCenter=center;
            distance=span;
        }

        public void Tap(QuarryButton node,PointerEventData e)
        {
            if(pinching || dragged || QuarryButton.WasDragged(e))
            {
                lastTap=null;
                return;
            }
            float now=Time.unscaledTime;
            bool touch=e is ExtendedPointerEventData pointer && pointer.pointerType==UIPointerType.Touch;
            if(lastTap==node && now-lastTapTime<=.35f && (touch || e.clickCount>1))
            {
                lastTap=null;
                node.doubleClick();
                return;
            }
            lastTap=node;
            lastTapTime=now;
            node.click?.Invoke();
        }

        public void OnPointerClick(PointerEventData e)
        {
            lastTap=null;
        }

        public void OnDrag(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left) return;
            // Keep the drag latched through release, even if the pointer returns to its start.
            dragged=true;
            e.eligibleForClick=false;
            lastTap=null;
            if(pinching) return;
            StopPan();
            var cursor=Local(e.position);
            // Keep the grabbed map point under the mouse throughout the wheel animation.
            if(e is ExtendedPointerEventData pointer && pointer.pointerType==UIPointerType.Touch)
                zoomUntil=0;
            else if(zoomUntil>0) zoomPivot=cursor;
            var before=map.anchoredPosition;
            // Ignore movement from before the press that stopped the glide.
            map.anchoredPosition+=cursor-Local(resumeDrag ? e.pressPosition : e.position-e.delta);
            resumeDrag=false;
            Clamp();
            float dt=Mathf.Max(Time.unscaledDeltaTime,1f/240);
            var velocity=(map.anchoredPosition-before)/dt;
            if(Time.unscaledTime-lastDragTime>.08f) dragVelocity=Vector2.zero;
            dragVelocity=Vector2.Lerp(dragVelocity,velocity,1-Mathf.Exp(-35*dt));
            lastDragTime=Time.unscaledTime;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if(pinching || e.button!=PointerEventData.InputButton.Left) return;
            float idle=Mathf.Max(0,Time.unscaledTime-lastDragTime-Time.unscaledDeltaTime);
            var velocity=dragVelocity*Mathf.Clamp01(1-idle/.08f);
            dragVelocity=Vector2.zero;
            if(velocity.sqrMagnitude<25*25 || zoomUntil>0 || panUntil>0) return;
            // Cubic ease-out starts at the release speed; limit fast flicks to a short glide.
            panStart=map.anchoredPosition;
            panEnd=panStart+Vector2.ClampMagnitude(velocity,1400)*(GlideDuration/3);
            gliding=true;
            panUntil=Time.unscaledTime+GlideDuration;
        }

        const float ZoomDuration=.2f;
        float zoomStart,zoomTarget,zoomUntil;
        Vector2 zoomPivot;

        public void OnScroll(PointerEventData e)
        {
            if(pinching || e.scrollDelta.y==0) return;
            lastTap=null;
            if(e.pointerDrag==gameObject)
            {
                dragged=true;
                e.eligibleForClick=false;
            }
            ZoomTo(Mathf.Pow(1.14f,Mathf.Clamp(e.scrollDelta.y,-1,1)),Local(e.position));
        }

        public void Step(float factor) => ZoomTo(factor,View.rect.center);

        void ZoomTo(float factor,Vector2 pivot)
        {
            if(pinching || factor==1) return;
            // Accumulate rapid wheel ticks without jumping to the previous target.
            float target=Mathf.Clamp((zoomUntil>0?zoomTarget:Zoom)*factor,.25f,1.6f);
            if(zoomUntil>0 && target==zoomTarget)
            {
                zoomPivot=pivot;
                return;
            }
            StopPan();
            zoomStart=Zoom;
            zoomTarget=target;
            zoomPivot=pivot;
            zoomUntil=Time.unscaledTime+ZoomDuration;
        }

        void SetZoom(float next,Vector2 previousPivot,Vector2 pivot)
        {
            map.anchoredPosition=pivot+(map.anchoredPosition-previousPivot)*(next/Zoom);
            map.localScale=Vector3.one*next;
            Clamp();
        }
    }
}

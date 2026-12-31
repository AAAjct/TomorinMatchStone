#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;
using DG.Tweening;
using UnityEngine;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        DesktopAward desktopAward;

        bool ShowDesktopAward(RectTransform card)
        {
            try
            {
                desktopAward=new DesktopAward();
                desktopAward.Open(card);
                card.gameObject.SetActive(false);
                awardTween=DOTween.Sequence().SetUpdate(true)
                    .Append(DOVirtual.Float(0,1,.46f,desktopAward.Draw).SetEase(Ease.InOutSine))
                    .AppendInterval(2f)
                    .Append(DOVirtual.Float(1,0,.46f,desktopAward.Draw).SetEase(Ease.InOutSine))
                    .SetAutoKill(true).OnKill(ReleaseAward);
#if UNITY_EDITOR_WIN
                // The editor can stop advancing game frames while the native window stays visible.
                awardTween.Pause();
                awardStart=-1;
                UnityEditor.EditorApplication.update+=TickDesktopAward;
#endif
                return true;
            }
            catch(Exception e)
            {
                Debug.LogWarning("Desktop notification: "+e.Message);
                desktopAward?.Dispose();
                desktopAward=null;
                card.gameObject.SetActive(true);
                return false;
            }
        }

#if UNITY_EDITOR_WIN
        double awardStart;
        void TickDesktopAward()
        {
            if(!UnityEditor.EditorApplication.isPlaying || !this || awardTween==null || !awardTween.IsActive())
            {
                ResetNotices();
                return;
            }
            double now=UnityEditor.EditorApplication.timeSinceStartup;
            if(awardStart<0) awardStart=now;
            float elapsed=(float)(now-awardStart);
            if(elapsed>=awardTween.Duration()) awardTween.Kill(true);
            else awardTween.Goto(elapsed,false);
        }
#endif

        // Bake the same uGUI card once so desktop text uses the exact game font and icons.
        sealed class DesktopAward : IDisposable
        {
            int W,H;
            [StructLayout(LayoutKind.Sequential)] struct Point { public int x,y; }
            [StructLayout(LayoutKind.Sequential)] struct Bounds { public int left,top,right,bottom; }
            [StructLayout(LayoutKind.Sequential)] struct Monitor { public int size; public Bounds rect,work; public int flags; }
            [StructLayout(LayoutKind.Sequential)] struct Blend { public byte op,flags,opacity,format; }
            [StructLayout(LayoutKind.Sequential)] struct BitmapInfo
            {
                public int size,width,height;
                public short planes,bits;
                public int compression,bytes,x,y,colors,important;
            }
            [DllImport("user32")] static extern IntPtr GetActiveWindow();
            [DllImport("user32")] static extern IntPtr MonitorFromWindow(IntPtr window,int flags);
            [DllImport("user32")] static extern bool GetMonitorInfoW(IntPtr monitor,ref Monitor info);
            [DllImport("user32",CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowExW(uint style,string cls,string title,uint flags,int x,int y,int w,int h,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr param);
            [DllImport("user32")] static extern bool PostMessageW(IntPtr hwnd,uint message,IntPtr wParam,IntPtr lParam);
            [DllImport("user32")] static extern bool DestroyWindow(IntPtr hwnd);
            [DllImport("user32")] static extern bool ShowWindow(IntPtr hwnd,int command);
            [DllImport("user32")] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr screen,ref Point at,ref Point size,IntPtr dc,ref Point source,int key,ref Blend blend,int flags);
            [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
            [DllImport("gdi32")] static extern IntPtr CreateDIBSection(IntPtr dc,ref BitmapInfo info,int usage,out IntPtr bits,IntPtr section,int offset);
            [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
            [DllImport("gdi32")] static extern bool DeleteObject(IntPtr obj);
            [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
            IntPtr window,dc,bitmap,old;
            Bounds work;

            public void Open(RectTransform card)
            {
                var monitor=new Monitor { size=Marshal.SizeOf<Monitor>() };
                if(!GetMonitorInfoW(MonitorFromWindow(GetActiveWindow(),2),ref monitor)) throw new InvalidOperationException("monitor");
                work=monitor.work;
                W=Mathf.RoundToInt(card.sizeDelta.x*.75f);
                H=Mathf.RoundToInt(card.sizeDelta.y*.75f);
                var pixels=RenderCard(card);
                dc=CreateCompatibleDC(IntPtr.Zero);
                var info=new BitmapInfo { size=40,width=W,height=H,planes=1,bits=32 };
                bitmap=CreateDIBSection(dc,ref info,0,out var bits,IntPtr.Zero,0);
                if(dc==IntPtr.Zero || bitmap==IntPtr.Zero) throw new InvalidOperationException("bitmap");
                Marshal.Copy(pixels,0,bits,pixels.Length);
                old=SelectObject(dc,bitmap);
                // Layered, topmost, click-through, no taskbar entry and no focus activation.
                window=CreateWindowExW(0x080800A8,"STATIC","QuarryAward",0x80000000,0,0,W,H,
                    IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
                if(window==IntPtr.Zero || !Paint(0)) throw new InvalidOperationException("window");
                ShowWindow(window,8); // SW_SHOWNA: never activate or restore the game.
            }

            public void Draw(float progress) => Paint(progress);
            bool Paint(float progress)
            {
                var pos=new Point { x=work.right-W,y=work.bottom-H+Mathf.RoundToInt((1-progress)*36) };
                var size=new Point { x=W,y=H };
                var source=new Point();
                var blend=new Blend { opacity=(byte)Mathf.RoundToInt(progress*255) };
                return UpdateLayeredWindow(window,IntPtr.Zero,ref pos,ref size,dc,ref source,0,ref blend,2);
            }

            byte[] RenderCard(RectTransform card)
            {
                var parent=card.parent;
                var holder=new GameObject("Award Canvas",typeof(Canvas)) { hideFlags=HideFlags.HideAndDontSave };
                var camera=new GameObject("Award Camera",typeof(Camera)) { hideFlags=HideFlags.HideAndDontSave }.GetComponent<Camera>();
                var rt=RenderTexture.GetTemporary(W,H,24);
                var previous=RenderTexture.active;
                var texture=new Texture2D(W,H,TextureFormat.RGBA32,false);
                try
                {
                    camera.enabled=false;
                    camera.orthographic=true;
                    camera.transform.position=new Vector3(0,0,-1000);
                    camera.farClipPlane=10;
                    camera.clearFlags=CameraClearFlags.SolidColor;
                    camera.backgroundColor=QuarryUI.Ink;
                    camera.targetTexture=rt;
                    var canvas=holder.GetComponent<Canvas>();
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera=camera;
                    canvas.planeDistance=1;
                    canvas.scaleFactor=.75f;
                    card.SetParent(holder.transform,false);
                    card.anchoredPosition=Vector2.zero;
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    RenderTexture.active=rt;
                    texture.ReadPixels(new Rect(0,0,W,H),0,0,false);
                    var pixels=texture.GetRawTextureData();
                    for(int i=0;i<pixels.Length;i+=4)
                        (pixels[i],pixels[i+2])=(pixels[i+2],pixels[i]);
                    return pixels;
                }
                finally
                {
                    card.SetParent(parent,false);
                    holder.SetActive(false);
                    camera.targetTexture=null;
                    RenderTexture.active=previous;
                    RenderTexture.ReleaseTemporary(rt);
                    Destroy(texture);
                    Destroy(holder);
                    Destroy(camera.gameObject);
                }
            }

            public void Dispose()
            {
                if(window!=IntPtr.Zero)
                {
                    if(!DestroyWindow(window)) PostMessageW(window,0x0010,IntPtr.Zero,IntPtr.Zero);
                }
                if(old!=IntPtr.Zero) SelectObject(dc,old);
                if(bitmap!=IntPtr.Zero) DeleteObject(bitmap);
                if(dc!=IntPtr.Zero) DeleteDC(dc);
                window=dc=bitmap=old=IntPtr.Zero;
            }
        }
    }
}
#endif

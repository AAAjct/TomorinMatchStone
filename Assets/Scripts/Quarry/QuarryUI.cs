using System;
using UnityEngine;
using UnityEngine.UI;

namespace PenguinQuarry
{
    // Top-left coordinates, measured on a 900-unit high playfield.
    public sealed class QuarryUI : IDisposable
    {
        public static readonly Color Ink = Hex("202530"), Panel = Hex("243C40"), Blue = Hex("3E5A59"),
            Steel = Hex("64817B"), White = Hex("FFF8E5"), Pale = Hex("CBDBCB"), Gold = Hex("FFCB70"),
            Cyan = Hex("98E2DC"), Brown = Hex("492D24"), Green = Hex("AFE19D"), Clear = new Color(0,0,0,0);
        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Ink;
        readonly Font font;
        public readonly Sprite playIcon, pauseIcon, sliderKnob;
        readonly Sprite muted, quiet, medium, loud;
        public Sprite SpeakerIcon(int volume) => volume<=0 ? muted : volume<=33 ? quiet : volume<=66 ? medium : loud;
        readonly Texture2D atlas;
        public readonly Sprite talentCircle;
        public readonly Texture2D itemIcons=Resources.Load<Texture2D>("QuarryNavItems");
        public static readonly Rect MushroomUV=new Rect(0,0,.5f,1), IceUV=new Rect(.5f,0,.5f,1);
        readonly Sprite portraitShape, bevel, oval, star, map, upgrade, restart, trash;

        public QuarryUI(Font font, Texture2D atlas)
        {
            this.font = font;
            this.atlas = atlas;
            bevel = Pixel(24, (x,y) =>
            {
                int d = Mathf.Min(Mathf.Min(x,23-x), Mathf.Min(y,23-y));
                int corner = Mathf.Min(x,23-x) + Mathf.Min(y,23-y);
                if (corner < 6) return Clear;
                if (d < 2 || corner < 9) return Ink;
                if (y < 5) return Hex("BDAFA5");
                return Color.white;
            }, 10);
            portraitShape = Pixel(144,(x,y) =>
            {
                float dx=Mathf.Max(0,Mathf.Abs(x-71.5f)-48);
                float dy=Mathf.Max(0,Mathf.Abs(y-71.5f)-48);
                return new Color(1,1,1,Mathf.Clamp01((25-Mathf.Sqrt(dx*dx+dy*dy))*.5f));
            });
            portraitShape.texture.filterMode=FilterMode.Bilinear;
            oval = Pixel(64,(x,y) => (new Vector2(x-31.5f,y-31.5f)).sqrMagnitude < 992 ? Color.white : Clear);
            talentCircle=Pixel(256,(x,y)=>
            {
                float radius=new Vector2(x-127.5f,y-127.5f).magnitude;
                return new Color(1,1,1,Mathf.Clamp01(128-radius));
            },smooth:true);
            star = Glyph((x,y) => Mathf.Sqrt(Mathf.Abs(x))+Mathf.Sqrt(Mathf.Abs(y)) <= 1);
            playIcon=Pixel(32,(x,y)=>x>=4 && x<=30-Mathf.Abs(y-15.5f)*1.72f ? Color.white : Clear);
            pauseIcon=Pixel(32,(x,y)=>y>=1 && y<=30 && ((x>=4 && x<=12) || (x>=19 && x<=27)) ? Color.white : Clear);
            sliderKnob=Pixel(64,(x,y)=>
            {
                float radius=new Vector2(x-31.5f,y-31.5f).magnitude;
                return new Color(1,1,1,Mathf.Clamp01((31.5f-radius)*.5f));
            },smooth:true);
            Sprite Speaker(int level) => Pixel(64,(x,y)=>
            {
                float dy=Mathf.Abs(y-31.5f);
                bool cone=x>=3 && x<=30 && dy<=Mathf.Max(10,x-6);
                float dx=Mathf.Abs(x-48);
                bool cross=dx<=10 && dy<=10 && Mathf.Abs(dx-dy)<4;
                float r=new Vector2(x-25,dy).magnitude;
                bool waves=x-25>dy && (Mathf.Abs(r-15)<2.5f ||
                    (level>=2 && Mathf.Abs(r-25)<2.5f) || (level>=3 && Mathf.Abs(r-35)<2.5f));
                return new Color(1,1,1,cone || (level==0 ? cross : waves) ? 1 : 0);
            },smooth:true);
            muted=Speaker(0);
            quiet=Speaker(1);
            medium=Speaker(2);
            loud=Speaker(3);
            trash=Glyph((x,y) => (Mathf.Abs(x)<.76f && Mathf.Abs(y-.61f)<.09f) ||
                (Mathf.Abs(x)<.28f && y>.68f && y<.88f) ||
                (Mathf.Abs(x)<.61f && y<.4f && y>-.89f &&
                    (Mathf.Abs(x)>.44f || y<-.71f || (Mathf.Abs(Mathf.Abs(x)-.16f)<.07f && y>-.55f))));
            restart=Glyph((x,y) =>
            {
                float r=Mathf.Sqrt(x*x+y*y);
                return (r>.57f && r<.8f && (x>0 || y<0 || y>.43f)) ||
                    (x>-.9f && y>.15f && y<x+1.7f && x+y<.09f);
            });
            upgrade=Glyph((x,y) => (Mathf.Abs(x)<.3f && y>-.93f && y<.13f) ||
                (y>-.02f && Mathf.Abs(x)<.95f-y));
            map=Glyph((x,y) =>
            {
                float fold=Mathf.PingPong((x+.9f)/.6f,1)*.32f-.16f;
                return Mathf.Abs(x)<.91f && Mathf.Abs(y-fold)<.76f &&
                    (Mathf.Abs(y-fold)>.59f || Mathf.Abs(x)>.75f || Mathf.Abs(Mathf.Abs(x)-.3f)<.075f);
            });
        }

        static Sprite Glyph(Func<float,float,bool> inside) =>
            Pixel(128,(x,y) => inside((x-63.5f)/64,(y-63.5f)/64) ? Color.white : Clear,smooth:true);
        static Sprite Pixel(int size, Func<int,int,Color> sample, int border = 0, bool smooth = false)
        {
            var t = new Texture2D(size,size,TextureFormat.RGBA32,smooth) { filterMode = smooth ? FilterMode.Trilinear : FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) t.SetPixel(x,y,sample(x,y));
            t.Apply(smooth,true);
            return Sprite.Create(t,new Rect(0,0,size,size), Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*border);
        }

        public void Dispose()
        {
            foreach (var s in new[]{ portraitShape, bevel, oval, star, map, upgrade, restart, trash, talentCircle, playIcon, pauseIcon, muted, quiet, medium, loud, sliderKnob })
            {
                if(Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(s.texture);
                    UnityEngine.Object.Destroy(s);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(s.texture);
                    UnityEngine.Object.DestroyImmediate(s);
                }
            }
        }

        public static RectTransform Area(Transform parent,string name,float x,float y,float w,float h)
        {
            var rt = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
#if UNITY_EDITOR
            if(!Application.isPlaying) rt.gameObject.hideFlags=HideFlags.DontSave;
#endif
            rt.SetParent(parent,false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0,1);
            rt.anchoredPosition = new Vector2(x,-y);
            rt.sizeDelta = new Vector2(w,h);
            return rt;
        }

        public static void Pivot(RectTransform rt,float x,float y)
        {
            var p = new Vector2(x,y);
            rt.anchoredPosition += (p - rt.pivot)*rt.sizeDelta;
            rt.pivot = p;
        }

        public Image Box(Transform root,float x,float y,float w,float h,Color tint,string style = "")
        {
            var o = Area(root,style == "" ? "Line" : style,x,y,w,h).gameObject.AddComponent<Image>();
            o.raycastTarget = false;
            o.color = tint;
            o.sprite = style switch { "Portrait" => portraitShape, "Frame" => bevel, "Shadow" => oval, "Star" => star, "Map" => map, "Upgrade" => upgrade, "Restart" => restart, "Trash" => trash, _ => null };
            if (style == "Frame") o.type = Image.Type.Sliced;
            return o;
        }

        public RawImage Art(Transform root,Texture2D t,float x,float y,float w,float h)
        {
            var art = Area(root,t.name=="自定义" ? "Custom Artwork" : t.name,x,y,w,h).gameObject.AddComponent<RawImage>();
            art.raycastTarget = false;
            art.texture = t;
            return art;
        }

        public void Item(Transform root,Rect uv,float x,float y,float size) =>
            Art(root,itemIcons,x,y,size,size).uvRect=uv;

        public RawImage Icon(Transform root,int index,float x,float y,float size,bool flip=false)
        {
            // Keep the notification and its text usable if the scene atlas is unavailable.
            if (!atlas)
            {
                var fallback = Art(root,itemIcons,x,y,size,size);
                fallback.uvRect = index%2==0 ? MushroomUV : IceUV;
                return fallback;
            }
            var icon = Art(root,atlas,x,y,size,size);
            icon.uvRect = new Rect((index%3 + (flip ? 1 : 0))/3f,index<3?.5f:0,(flip?-1:1)/3f,.5f);
            return icon;
        }

        public Text Label(Transform root,string value,float x,float y,float w,float h,int size,Color tint,
            TextAnchor align=TextAnchor.MiddleCenter)
        {
            var t = Area(root,value.Length == 0 ? "Value" : "Label",x,y,w,h).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = tint;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = value;
            return t;
        }

        public static QuarryButton Bind(Graphic target,Action click)
        {
            target.raycastTarget = true;
            var b = target.gameObject.AddComponent<QuarryButton>();
            b.click = click;
            b.Paint(target.color);
            return b;
        }
    }
}
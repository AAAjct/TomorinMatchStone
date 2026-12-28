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
        public readonly Font Medium = Resources.Load<Font>("QuarryMedium");
        readonly Font heavy = Resources.Load<Font>("QuarryHeavy");
        readonly Font display = Resources.Load<Font>("QuarryPixel");
        readonly Texture2D atlas;
        readonly Sprite bevel, oval, star, gear, sound, map, upgrade;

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
            oval = Pixel(64,(x,y) => (new Vector2(x-31.5f,y-31.5f)).sqrMagnitude < 992 ? Color.white : Clear);
            star = Pattern("....#....","....#....","...###...","..#####..","#########","..#####..","...###...","....#....","....#....");
            upgrade = Pattern("....#....","...###...","..#####..",".#######.","#########","...###...","...###...","...###...","...###...");
            map = Pattern("....#.......#","..####....###","###.#######.#","#...#..###..#","#...#...#...#","#...#...#...#","#...#...#...#","#...#...#...#","#...#...#...#","#..###..#...#","#.#######.###","###....####..","#.......#....");
            gear = Pattern(".....###.....","..#.#####.#..",".###########.","..#########..",".####...####.","####.....####","####.....####","####.....####",".####...####.","..#########..",".###########.","..#.#####.#..",".....###.....");
            sound = Pattern("......#......",".....##...#..","....###....#.","...####..#..#","#######...#.#","#######...#.#","#######...#.#","#######...#.#","#######...#.#","...####..#..#","....###....#.",".....##...#..","......#......");
        }

        static Sprite Pattern(params string[] lines) =>
            Pixel(lines.Length, (x,y) => lines[lines.Length-1-y][x] == '#' ? Color.white : Clear);
        static Sprite Pixel(int size, Func<int,int,Color> sample, int border = 0)
        {
            var t = new Texture2D(size,size,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) t.SetPixel(x,y,sample(x,y));
            t.Apply(false,true);
            return Sprite.Create(t,new Rect(0,0,size,size), Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*border);
        }

        public void Dispose()
        {
            foreach (var s in new[]{ bevel, oval, star, gear, sound, map, upgrade })
            {
                UnityEngine.Object.Destroy(s.texture);
                UnityEngine.Object.Destroy(s);
            }
        }

        public static RectTransform Area(Transform parent,string name,float x,float y,float w,float h)
        {
            var rt = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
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
            o.sprite = style switch { "Frame" => bevel, "Shadow" => oval, "Star" => star, "Settings" => gear, "Sound" => sound, "Map" => map, "Upgrade" => upgrade, _ => null };
            if (style == "Frame") o.type = Image.Type.Sliced;
            return o;
        }

        public RawImage Art(Transform root,Texture2D t,float x,float y,float w,float h)
        {
            var art = Area(root,t.name,x,y,w,h).gameObject.AddComponent<RawImage>();
            art.raycastTarget = false;
            art.texture = t;
            return art;
        }

        public RawImage Icon(Transform root,int index,float x,float y,float size,bool flip=false)
        {
            var icon = Art(root,atlas,x,y,size,size);
            icon.uvRect = new Rect((index%3 + (flip ? 1 : 0))/3f,index<3?.5f:0,(flip?-1:1)/3f,.5f);
            return icon;
        }

        public Text Label(Transform root,string value,float x,float y,float w,float h,int size,Color tint,
            TextAnchor align=TextAnchor.MiddleCenter,int outline=0,bool emphasis=false)
        {
            var t = Area(root,value.Length == 0 ? "Value" : value,x,y,w,h).gameObject.AddComponent<Text>();
            t.font = (outline>0 || emphasis) && heavy ? heavy : size>=30 && display ? display : font;
            if (t.font==display)
                foreach (char ch in value)
                    if (!display.HasCharacter(ch)) { t.font=font; break; }
            t.fontSize = size;
            t.color = tint;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = value;
            if (outline > 0)
            {
                var line = t.gameObject.AddComponent<Outline>();
                line.effectDistance = new Vector2(outline,-outline);
                line.effectColor = Ink;
                // Outline already supplies four offset copies; do not duplicate all five for animated text.
                if (value.Length>0)
                {
                    var shadow = t.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = Ink;
                    shadow.effectDistance = new Vector2(0,-Mathf.Ceil(outline*.85f));
                }
            }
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
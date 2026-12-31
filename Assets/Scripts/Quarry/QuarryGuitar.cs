using UnityEngine;
using UnityEngine.UI;
using static PenguinQuarry.QuarryUI;

namespace PenguinQuarry
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QuarryGuitar : MaskableGraphic
    {
        // Horizontal slices: height, tail edge, neck edge.
        static readonly Vector3[] Body={
            new(-27,12,22),new(-25,6,28),new(-21,2,35),new(-18,1,43),
            new(-17,0,56),new(-15,0,60),new(-13,0,61),new(-11,0,56),
            new(-9,0,55),new(-6,1,57),new(0,2,62),new(6,4,63),
            new(9,5,62),new(11,6,63),new(13,7,67),new(14,8,73),
            new(16,9,74),new(18,10,72),
            new(18,10,42),new(21,13,36),new(24,18,30),new(25,22,26),
            new(18,42,72),new(20,51,69),new(22,59,63)
        };
        static readonly Vector3[] Guard={
            new(-23,13,21),new(-21,10,26),new(-18,9,32),new(-15,10,41),
            new(-14,12,52),new(-12,21,54),new(-10,24,51),new(-6,26,50),
            new(0,25,51),new(8,25,58),new(11,26,58),new(13,28,57),new(14,34,52)
        };

        public Texture2D custom;
        public override Texture mainTexture => custom ? custom : base.mainTexture;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(custom)
            {
                var r=rectTransform.rect;
                mesh.AddVert(r.min,Color.white,Vector2.zero);
                mesh.AddVert(new Vector2(r.xMin,r.yMax),Color.white,Vector2.up);
                mesh.AddVert(r.max,Color.white,Vector2.one);
                mesh.AddVert(new Vector2(r.xMax,r.yMin),Color.white,Vector2.right);
                mesh.AddTriangle(0,1,2);
                mesh.AddTriangle(0,2,3);
                return;
            }
            float end=rectTransform.rect.width, nut=end-23;
            var mintShade=Hex("609E90");
            var mintLight=Hex("BDEBD2");
            var hardware=Hex("516067");
            var ivory=Hex("FFF4DF");
            var chrome=Hex("CBD3D5");
            void Band(float left,float right,float y,float topLeft,float topRight,float top,Color bottomTint,Color topTint)
            {
                int i=mesh.currentVertCount;
                mesh.AddVert(new Vector2(left,y),bottomTint,Vector2.zero);
                mesh.AddVert(new Vector2(topLeft,top),topTint,Vector2.zero);
                mesh.AddVert(new Vector2(topRight,top),topTint,Vector2.zero);
                mesh.AddVert(new Vector2(right,y),bottomTint,Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2);
                mesh.AddTriangle(i,i+2,i+3);
            }
            void Bar(float x,float right,float y,float h,Color tint) =>
                Band(x,right,y-h,x,right,y+h,tint,tint);
            void Shell(Vector3[] slices,float scale,Color shade,Color light)
            {
                float dx=36*(1-scale);
                for (int i=1;i<slices.Length;i++)
                {
                    if (slices[i].x<=slices[i-1].x) continue;
                    var a=slices[i-1]*scale;
                    var b=slices[i]*scale;
                    Band(dx+a.y,dx+a.z,a.x,dx+b.y,dx+b.z,b.x,
                        Color.Lerp(shade,light,Mathf.InverseLerp(-27,25,a.x)),
                        Color.Lerp(shade,light,Mathf.InverseLerp(-27,25,b.x)));
                }
            }
            // Broad shapes stay legible when the entire instrument is only 100 pixels wide.
            Shell(Body,1,mintShade,mintLight);
            Shell(Guard,.93f,ivory,ivory);
            Bar(17,22,0,9,hardware);
            Bar(27,34,0,8,hardware);
            Bar(41,48,0,8,hardware);
            Bar(15,20,-16,2.5f,hardware);
            Bar(24,29,-14,2.5f,hardware);

            Band(50,nut,-8,50,nut,8,mintShade,mintLight);
            Bar(50,nut,0,5.5f,Hex("76564B"));
            Bar(19,nut,0,1.25f,Hex("E8CDA3"));
            for (float x=nut-15;x>54;x-=22) Bar(x,x+3,3.5f,1.5f,ivory);

            Band(nut,end,-10,nut,end,10,mintShade,mintLight);
            for (int i=0;i<3;i++)
            {
                float x=nut+3+i*7;
                Bar(x,x+4,11,2,chrome);
                Bar(x,x+4,-11,2,chrome);
            }
        }
    }
}

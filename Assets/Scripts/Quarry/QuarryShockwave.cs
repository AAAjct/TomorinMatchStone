using UnityEngine;
using UnityEngine.UI;

namespace PenguinQuarry
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QuarryShockwave : MaskableGraphic
    {
        internal enum Pattern { Burst, Cross, Drill, Gems, Vent }
        internal Pattern pattern;
        static readonly Vector2[] Directions=MakeDirections();
        static Vector2[] MakeDirections()
        {
            var rays=new Vector2[49];
            for(int i=0;i<rays.Length;i++)
            {
                float angle=i*Mathf.PI/24;
                rays[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            }
            return rays;
        }
        float progress, radius;
        public void Draw(float t,float size,Color tint)
        {
            progress=t;
            radius=size;
            color=tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float t=progress;
            float radiusNow=radius*(1-Mathf.Pow(1-t,3));
            Color rim=Color.Lerp(QuarryUI.White,color,t*1.8f);
            rim.a=(1-t)*.92f;
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
            {
                int n=mesh.currentVertCount;
                mesh.AddVert(a,tint,Vector2.zero);
                mesh.AddVert(b,tint,Vector2.zero);
                mesh.AddVert(c,tint,Vector2.zero);
                mesh.AddVert(d,tint,Vector2.zero);
                mesh.AddTriangle(n,n+1,n+2);
                mesh.AddTriangle(n,n+2,n+3);
            }
            float inner=Mathf.Max(0,radiusNow-14*(1-t));
            for(int i=0;i<Directions.Length-1;i++)
            {
                Vector2 a=Directions[i], b=Directions[i+1];
                Quad(a*inner,a*radiusNow,b*radiusNow,b*inner,rim);
                if (i%3!=0) continue;
                float len=radiusNow*(.86f+.05f*(i%7));
                // Keep the impact silhouette readable even when several tools pay out together.
                float width=i%5+4;
                float tailRatio=.32f+.62f*t;
                switch (pattern)
                {
                    case Pattern.Cross:
                        len*=.68f+.96f*Mathf.Pow(Mathf.Abs(2*a.x*a.y),8);
                        break;
                    case Pattern.Drill:
                        len*=.54f+1.24f*Mathf.Pow(Mathf.Abs(a.x),6);
                        break;
                    case Pattern.Gems:
                        tailRatio=.88f;
                        width*=1.65f;
                        break;
                    case Pattern.Vent:
                        len*=.76f+.64f*Mathf.Max(0,a.y);
                        width*=1.4f;
                        break;
                }
                Vector2 side=new Vector2(-a.y,a.x)*(1-t)*width;
                Vector2 tip=a*len;
                Vector2 tail=tip*tailRatio;
                Color c=i%2==0?color:QuarryUI.White;
                c.a=1-t;
                Quad(tail,tip-side,tip+a*26*(1-t),tip+side,c);
            }
        }
    }
}
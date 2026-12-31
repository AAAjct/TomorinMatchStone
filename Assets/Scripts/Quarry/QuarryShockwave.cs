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
            float fade=1-t;
            float reach=radius*(1-fade*fade*fade);
            Color rim=color;
            rim.a=.62f*Mathf.SmoothStep(0,1,t/.16f)*Mathf.SmoothStep(0,1,fade);
            Color edge=rim;
            edge.a=0;
            float feather=Mathf.Min(reach,2+4*fade);
            for(int i=0;i<Directions.Length;i++)
            {
                Vector2 a=Directions[i];
                int n=mesh.currentVertCount;
                mesh.AddVert(a*(reach-feather),edge,Vector2.zero);
                mesh.AddVert(a*reach,rim,Vector2.zero);
                mesh.AddVert(a*(reach+feather),edge,Vector2.zero);
                if (i==0 || (i%12<2 && pattern!=Pattern.Gems)) continue;
                for(int j=n;j<n+2;j++)
                {
                    mesh.AddTriangle(j-3,j-2,j+1);
                    mesh.AddTriangle(j-3,j+1,j);
                }
            }

            // Double-ended crystal facets: quick white core, coloured tip and a fading tail.
            Color hot=Color.Lerp(color,Color.white,.8f);
            hot.a=Mathf.Clamp01(fade*1.7f);
            Color tip=color;
            tip.a=fade;
            for(int i=0;i<48;i+=pattern==Pattern.Burst?6:3)
            {
                Vector2 a=Directions[i];
                float length=pattern switch
                {
                    Pattern.Cross => i%12==0 ? .8f : 1.36f,
                    Pattern.Drill => .8f+.62f*Mathf.Pow(a.x,6),
                    Pattern.Gems => 1.18f,
                    Pattern.Vent => .84f+.54f*Mathf.Max(0,a.y),
                    _ => i%12==0 ? 1.2f : .76f
                };
                bool major=i%6==0;
                float size=radius*fade*(major?.36f:.17f);
                Vector2 center=a*(reach*length*(major?1:.73f)+size*.56f);
                Vector2 width=new Vector2(-a.y,a.x)*size*(pattern==Pattern.Gems?.36f:.17f);
                int n=mesh.currentVertCount;
                mesh.AddVert(center-a*size,edge,Vector2.zero);
                mesh.AddVert(center+width,hot,Vector2.zero);
                mesh.AddVert(center+a*size,tip,Vector2.zero);
                mesh.AddVert(center-width,hot,Vector2.zero);
                mesh.AddTriangle(n,n+1,n+3);
                mesh.AddTriangle(n+1,n+2,n+3);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace PenguinQuarry
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QuarrySpray : MaskableGraphic
    {
        struct Drop
        {
            public float delay, radius, lifetime;
            public Vector2 velocity;
        }

        const int CoreCount=24;
        readonly Drop[] drops=new Drop[CoreCount+32];
        static readonly Vector2 Origin=new(366,-526);
        static readonly Color32 White=new(255,255,252,255);
        static readonly Color32 Rim=new(166,203,217,205);
        const float Gravity=2850;
        float age=-1;
        public bool Active => age>=0;

        public void Fire(System.Random rng)
        {
            float speed=950+rng.Next(110);
            float drift=-365-rng.Next(95);
            for (int i=0;i<drops.Length;i++)
            {
                // Close spacing at the nozzle, then velocity differences pull the pulse apart.
                bool core=i<CoreCount;
                float phase=core ? i/(CoreCount-1f) : (float)rng.NextDouble();
                float spread=core ? 1 : 4;
                float pressure=1-.38f*phase*phase;
                var v=new Vector2(drift+spread*rng.Next(-68,66),speed+spread*rng.Next(-65,50))*pressure;
                drops[i]=new Drop {
                    delay=phase*.165f,
                    velocity=v,
                    radius=core ? rng.Next(8,14)*pressure : rng.Next(2,7),
                    lifetime=(v.y+Mathf.Sqrt(v.y*v.y+2*Gravity*140))/Gravity
                };
            }
            age=0;
            SetVerticesDirty();
        }

        public void Tick(float dt,bool visible)
        {
            if (!Active) return;
            age+=dt;
            if (!visible || age>=1.1f) age=-1;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!Active) return;
            for (int i=0;i<drops.Length;i++)
            {
                var d=drops[i];
                float t=age-d.delay;
                if (t<0 || t>=d.lifetime) continue;
                // Horizontal drag keeps the descending beads inside the park.
                float drag=1+1.65f*t;
                Vector2 p=Origin+new Vector2(d.velocity.x*t/drag,d.velocity.y*t-.5f*Gravity*t*t);
                Vector2 v=new(d.velocity.x/(drag*drag),d.velocity.y-Gravity*t);
                float r=d.radius*Mathf.SmoothStep(1,0,(t/d.lifetime-.78f)/.22f);
                if (i<CoreCount) r*=Mathf.Lerp(1,.46f,Mathf.SmoothStep(0,1,(t-.08f)/.22f));
                Vector2 axis=v.normalized;
                Vector2 side=new(-axis.y,axis.x);
                float stretch=1+Mathf.Min(.72f,v.sqrMagnitude*.00000065f);
                int start=mesh.currentVertCount;
                mesh.AddVert(p+Vector2.up*r*.19f,White,Vector2.zero);
                for (int j=0;j<12;j++)
                {
                    float a=j*Mathf.PI/6;
                    Vector2 edge=axis*(Mathf.Cos(a)*stretch)+side*Mathf.Sin(a);
                    mesh.AddVert(p+edge*r,edge.y<-.24f ? Rim : White,Vector2.zero);
                    mesh.AddTriangle(start,start+1+(j+1)%12,start+1+j);
                }
            }
        }
    }
}
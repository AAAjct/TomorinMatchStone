using UnityEngine;
using static PenguinQuarry.QuarryUI;
using static PenguinQuarry.QuarryRun;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        // One atlas for the cartoon ore chips and the soft light behind a real star crystal.
        Texture2D oreTiles;
        QuarryParticles starLight, starDrops;
        const int FlightCount=12, TrailCount=8;
        const float FlightTime=.78f;
        struct Flight { public Vector2 origin; public float start; }
        readonly Flight[] flights=new Flight[FlightCount];
        int flying;
        static readonly Rect LightUV=new Rect(5f/6,0,1f/6,1);

        void MakeOreEffects()
        {
            oreTiles=Resources.Load<Texture2D>("QuarryOreChips");
            loot=QuarryParticles.Create(field,"Flying ore",2*LootCount+MaxOreSparks+1,oreTiles);
            // Both overlays sit above the shop but below dialogs. Neither participates in raycasts.
            starLight=QuarryParticles.Create(root,"Crystal light",FlightCount*(TrailCount+2),oreTiles);
            starDrops=QuarryParticles.Create(root,"Inspiration mushrooms",FlightCount,ui.itemIcons);
            flying=0;
        }

        static readonly Color[] OreColors={White,Green,Hex("D6A5FF"),Gold,Hex("FF755D")};
        static readonly Color[] OreGlow={Clear,Hex("26EB891C"),Hex("B166FF30"),Hex("FFBA2842"),Hex("FF3D2C52")};
        static Rect OreTile(int tier) => new Rect(tier/6f,0,1f/6,1);
        static readonly string[] OreLabels=System.Array.ConvertAll(Ores,
            ore=>ore.name+" ×"+ore.value.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture));

        // A single bounded burst survives subsequent strikes, even when the shockwave restarts.
        const int MaxOreSparks=18;
        int oreBurstTier;
        float oreBurstAt;
        Vector2 oreOrigin;

        void StartOreBurst(Vector2 pos,int tier)
        {
            if (oreBurstTier>tier && clock-oreBurstAt<.42f) return;
            oreOrigin=new Vector2(pos.x,-pos.y);
            oreBurstTier=tier;
            oreBurstAt=clock;
            if (region!=0 && tier>=3) sound.RichOre(tier==4);
        }

        void DrawOreBurst()
        {
            if (oreBurstTier==0) return;
            int tier=oreBurstTier;
            float t=(clock-oreBurstAt)/(.2f+.08f*tier);
            if (t>=1) { oreBurstTier=0; return; }
            float fade=1-t;
            Color glow=OreGlow[tier];
            glow.a*=fade*Mathf.SmoothStep(0,1,t/.14f);
            loot.Add(oreOrigin,56+tier*32,0,glow,LightUV);
            int count=(tier-1)*4;
            for (int i=0;i<count;i++)
            {
                float angle=i*(Mathf.PI*2/count)+t*.42f;
                float r=(1-fade*fade)*(tier*39+15)*(i%2==0?1:.68f);
                if (region==0) r*=.4f*actors.localScale.x;
                var p=oreOrigin+new Vector2(Mathf.Cos(angle)*r,Mathf.Sin(angle)*r-(region==0?0:85*t*t));
                loot.Add(p,(19+5*tier)*fade,angle,Color.white,OreTile(tier));
            }
        }

        void FlyCrystal(Vector2 pos)
        {
            // 12 hits/s * .78s = at most 10 in flight at the pick cap.
            if (flying==FlightCount) { LandCrystal(); return; }
            flights[flying++]=new Flight { origin=new Vector2(pos.x,-pos.y),start=clock };
        }

        void ClearFlights()
        {
            flying=0;
            starDrops.Clear();
            starLight.Clear();
        }

        static Vector2 FlightPoint(Vector2 start,Vector2 end,float t)
        {
            // Fast pop, a short hang, then accelerate into the live icon position.
            float pop=Mathf.Clamp01(t/.32f);
            float fly=Mathf.Clamp01((t-.30f)/.70f);
            float u=fly*fly*(1.6f-.6f*fly);
            float lift=Mathf.Clamp(-start.y-424,36,128);
            var peak=start+new Vector2(pop*84,pop*(2-pop)*lift);
            return Vector2.Lerp(peak,end,u)+new Vector2(0,116*u*(1-u));
        }

        void AnimateFlights()
        {
            if (flying==0) return;
            starDrops.Clear();
            starLight.Clear();
            var space=starDrops.rectTransform;
            Vector2 target=space.InverseTransformPoint(crystalIcon.position);
            Vector2 offset=space.InverseTransformPoint(world.position);
            for (int i=flying-1;i>=0;i--)
            {
                var f=flights[i];
                f.origin*=field.localScale.x;
                float t=(clock-f.start)/FlightTime;
                if (t>=1)
                {
                    flights[i]=flights[--flying];
                    LandCrystal();
                    continue;
                }
                Vector2 p=offset+FlightPoint(f.origin,target-offset,t);
                float size=(44+66*Mathf.Clamp01(t*5)-48*Mathf.SmoothStep(0,1,(t-.32f)/.68f))
                    *Mathf.Max(.68f,1-.055f*(flying-1));
                if (region==0)
                    size*=1.22f+.22f*(1-Mathf.SmoothStep(0,1,(t-.20f)/.16f));
                for(int j=1;j<=TrailCount;j++)
                {
                    float back=t-j*.017f;
                    if (back<0) break;
                    var tail=offset+FlightPoint(f.origin,target-offset,back);
                    float fade=1-j*.1f;
                    if (j%2==0)
                        starLight.Add(tail+new Vector2(0,j%4==0?9:-11),22*fade,0,new Color(1,.95f,.58f,.46f*fade),LightUV);
                    else
                        starLight.Add(tail,size*.92f*fade,0,new Color(.15f,.94f,1,.34f*fade),LightUV);
                }
                starLight.Add(p,size*1.65f,0,new Color(.18f,.85f,1,.32f),LightUV);
                starLight.Add(p,size*1.46f,0,new Color(1,.95f,.58f,.36f),LightUV);
                starDrops.Add(p,size,Mathf.Sin(t*6.28f)*.27f,Color.white,MushroomUV);
            }
        }
    }
}

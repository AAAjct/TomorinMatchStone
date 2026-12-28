using UnityEngine;
using UnityEngine.UI;
using static PenguinQuarry.QuarryUI;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        QuarryShockwave ring;
        RectTransform headline;
        Text eventName, payout;
        QuarryParticles rubble;
        readonly Vector2[] flight=new Vector2[8];
        readonly float[] sizes=new float[8];
        Vector2 epicenter;
        Color strikeColor;
        float age=2, headlineStart;
        bool huge;

        void MakeImpact()
        {
            ring=Area(world,"Impact",0,0,640,640).gameObject.AddComponent<QuarryShockwave>();
            Pivot(ring.rectTransform,.5f,.5f);
            ring.raycastTarget=false;
            rubble=QuarryParticles.Create(world,"Fragments",flight.Length,ore);
            headline=Area(world,"Burst text",343,245,492,112);
            Pivot(headline,.5f,.5f);
            eventName=ui.Label(headline,"",0,0,492,45,27,White,TextAnchor.MiddleCenter,2);
            payout=ui.Label(headline,"",0,36,492,72,52,Gold,TextAnchor.MiddleCenter,4);
            Pivot(payout.rectTransform,.5f,.5f);
            EndImpact();
        }

        void StartImpact(Vector2 pos,Color tint,bool big)
        {
            age=0;
            huge=big;
            strikeColor=tint;
            epicenter=new Vector2(pos.x,-pos.y);
            ring.enabled=true;
            ring.rectTransform.anchoredPosition=epicenter;
            for (int i=0;i<flight.Length;i+=big?1:2)
            {
                float angle=(i+.25f)*Mathf.PI*2/flight.Length;
                flight[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)-.18f)*Random.Range(255,555);
                sizes[i]=Random.Range(.34f,.94f);
            }
        }

        void EndImpact()
        {
            age=2;
            ring.enabled=false;
            rubble.Clear();
        }

        float AnimateImpact(float dt)
        {
            if (age>1) return 0;
            age+=Mathf.Min(dt,.05f);
            if (age>=1) { EndImpact(); return 0; }

            // Hold only the striking pose; UI, puzzle input and timers keep running.
            float t=Mathf.Max(0,age-(huge?.052f:.03f));
            float force=huge?1:.64f;
            float shock=force*Mathf.Exp(-10*t);
            if (t<.36f) ring.Draw(t/.36f,huge?122:82,strikeColor);
            else ring.enabled=false;
            rubble.Clear();
            for(int i=0;i<flight.Length;i+=huge?1:2)
            {
                float life=.33f+.28f*sizes[i];
                if (t>=life) continue;
                var pos=epicenter+flight[i]*((t+.04f)*force)+Vector2.down*(790*t*t);
                rubble.Add(pos,48*sizes[i]*force*(1-t/life),(i*51+t*(i%2==0?540:-460))*Mathf.Deg2Rad,
                    Color.white,new Rect(.22f+i%4*.11f,.32f+i%3*.095f,.12f,.16f));
            }
            return shock;
        }

        void ShowPractice(bool perfect)
        {
            headline.gameObject.SetActive(true);
            headline.anchoredPosition=new Vector2(170,-337);
            headline.localScale=Vector3.one*.7f;
            eventName.text="试玩";
            eventName.color=White;
            eventName.fontSize=25;
            payout.text=perfect?"丰收！":"成功！";
            payout.fontSize=52;
            headlineStart=Time.unscaledTime;
            ShowHeadline();
        }

        // The payout is presentation only: never credit the running sum a second time.
        const float TotalHold=.95f, TotalFade=.35f;
        double miningTotal;
        int miningHits, shownOre;
        float oreAt;

        void ResetMiningTotal()
        {
            miningTotal=0;
            miningHits=shownOre=0;
            oreBurstTier=0;
            headline.gameObject.SetActive(false);
        }

        void AddMiningTotal(QuarryRun.Harvest hit)
        {
            if (Time.unscaledTime-headlineStart>=TotalHold+TotalFade) ResetMiningTotal();
            if (miningHits==0)
            {
                headline.gameObject.SetActive(true);
                // Keep puzzle boards clear; never launch individual payout labels.
                headline.anchoredPosition=region==0 ? new Vector2(580,-290) : new Vector2(170,-337);
                headline.localScale=Vector3.one*(region==0?1:.64f);
                headline.localRotation=Quaternion.identity;
                eventName.fontSize=25;
            }
            miningTotal+=hit.Total;
            miningHits++;
            headlineStart=Time.unscaledTime;
            // A following common hit must not erase a rare find after a single frame.
            if (hit.ore>=shownOre || headlineStart-oreAt>=.65f)
            {
                shownOre=hit.ore;
                oreAt=headlineStart;
            }
            eventName.color=White;
            string feature=hit.echoed ? "回响 ×2" : run.GuaranteedOre ? "下次必出紫晶+" :
                run.oreEcho ? "下次翻倍" : run.ironStreak>0 ? "铁矿 "+run.ironStreak+"/5" : "";
            eventName.text=miningHits+" 连击    "+OreLabels[shownOre]+"    "+feature;
            payout.text="+"+QuarryRun.Number(miningTotal);
            FitLabel(eventName,440);
            payout.fontSize=62;
            FitLabel(payout,300);
            ShowHeadline();
        }

        void ShowHeadline()
        {
            float elapsed=Time.unscaledTime-headlineStart;
            if (elapsed>=TotalHold+TotalFade) { ResetMiningTotal(); return; }
            float grow=1-Mathf.Exp(-Mathf.Max(0,miningHits-1)*.09f);
            payout.color=Gold;
            payout.rectTransform.localScale=Vector3.one*(1+.32f*grow);
            payout.rectTransform.anchoredPosition=new Vector2(246,-76-5*grow);
            float opacity=1-Mathf.SmoothStep(0,1,(elapsed-TotalHold)/TotalFade);
            eventName.canvasRenderer.SetAlpha(opacity);
            payout.canvasRenderer.SetAlpha(opacity);
        }
    }
}

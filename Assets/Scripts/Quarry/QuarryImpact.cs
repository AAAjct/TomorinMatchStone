using DG.Tweening;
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
        bool huge, heavyPayout;

        RectTransform hitSurface;
        const int HitSlots=6; // Half a second of labels at 12 hits/s.
        readonly Text[] hitLabels=new Text[HitSlots];
        readonly Tween[] hitFlights=new Tween[HitSlots];
        static readonly string[] RockWords={"碎石！","开岩！","精准！","破石！","再来！"};
        Tween totalPulse;
        int ImpactTier => miningHits>=30 ? 3 : miningHits>=15 ? 2 : miningHits>=5 ? 1 : 0;
        Vector2 impactDirection;
        int hitSlot,rockWord;
        Vector2 rockRest;

        void MakeImpact()
        {
            ring=Area(world,"Shockwave",0,0,640,640).gameObject.AddComponent<QuarryShockwave>();
            Pivot(ring.rectTransform,.5f,.5f);
            ring.raycastTarget=false;
            rubble=QuarryParticles.Create(world,"Ore Fragments",flight.Length,ore);
            headline=Area(world,"Combo Summary",343,245,492,112);
            Pivot(headline,.5f,.5f);
            eventName=ui.Label(headline,"",0,0,492,45,27,White,TextAnchor.MiddleCenter);
            payout=ui.Label(headline,"",0,36,492,72,52,Gold,TextAnchor.MiddleCenter);
            Pivot(payout.rectTransform,.5f,.5f);
            hitSlot=0;
            rockRest=boulder.anchoredPosition;
            hitSurface=Area(world,"Floating Rewards",0,0,920,900);
            for(int i=0;i<hitLabels.Length;i++) hitLabels[i]=ImpactLabel(hitSurface);
            OutlineText(eventName);
            OutlineText(payout);
            EndImpact();
        }

        Text ImpactLabel(Transform parent)
        {
            var label=ui.Label(parent,"",0,0,320,66,35,White,TextAnchor.MiddleCenter);
            Pivot(label.rectTransform,.5f,.5f);
            label.alignByGeometry=true;
            OutlineText(label);
            return label;
        }

        static void OutlineText(Text label)
        {
            var outline=label.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color(.09f,.06f,.14f,.95f);
            outline.effectDistance=new Vector2(1.7f,-1.7f);
        }

        Vector2 RockPoint(Vector2 at) => MiningPoint(at+new Vector2(338,300));

        void ParkHit(Vector2 pos,QuarryRun.Harvest hit,bool big)
        {
            bool rare=hit.ore>=2;
            bool burst=hit.critical || hit.harvest || hit.released || hit.ignited;
            string word=hit.crystal ? "" : hit.brain ? "鬼脑 ×"+(1+hit.brainStacks) :
                rare ? QuarryRun.Ores[hit.ore].name+"！" :
                hit.critical ? "重击！" : hit.released || hit.ignited ? "爆发！" :
                hit.harvest ? "丰收！" : hit.pierced ? "穿透！" : hit.surge ? "共鸣！" :
                hit.echoed ? "回响！" : hit.delivery>0 ? "满载！" : hit.assist>0 ? "助力！" :
                hit.ore==1 ? "翡翠！" : RockWords[rockWord++%RockWords.Length];
            int i=hitSlot;
            hitSlot=(hitSlot+1)%HitSlots;
            hitFlights[i]?.Kill();
            int tier=ImpactTier;
            float side=i%2==0 ? 1 : -1;
            float lane=(i/2+miningHits/HitSlots)%3;
            // Convert the world-space UI point back to the scaled actor canvas.
            Vector2 origin=(new Vector2(pos.x,-pos.y)-actors.anchoredPosition)/actors.localScale.x;
            float angle=Random.Range(0f,360f);
            impactDirection=new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad));

            var label=hitLabels[i];
            Color ink=hit.crystal ? Gold : rare || hit.ore==1 ? OreColors[hit.ore] : burst || big ? Gold : White;
            label.fontSize=big ? 38 : 30;
            label.text=(hit.crystal ? "+" : word+" +")+(hit.crystal ? QuarryRun.Number(hit.Total) : run.StoneNumber(hit.Total));
            FitLabel(label,211);
            label.enabled=true;
            var rt=label.rectTransform;
            float dx=Mathf.Clamp(origin.x+side*(78+lane*64+Random.Range(-26f,26f)),245,765)-origin.x;
            float rise=Random.Range(176f,222f)-lane*47+9*tier;
            float duration=big ? .49f : .44f;
            void Fly(float t)
            {
                float open=1-Mathf.Pow(1-Mathf.Clamp01(t*3),3);
                float fade=Mathf.SmoothStep(0,1,(t-.62f)/.38f);
                rt.anchoredPosition=origin+new Vector2(dx*(.72f*open+.28f*t),18+rise*(.34f*open+.66f*t)+18*Mathf.Sin(t*Mathf.PI));
                rt.localRotation=Quaternion.Euler(0,0,side*(11-15*open+5*t));
                rt.localScale=Vector3.one*(.52f+.48f*open+.16f*Mathf.Sin(open*Mathf.PI)-.18f*fade);
                label.color=Color.Lerp(White,ink,open);
                label.canvasRenderer.SetAlpha(1-fade);
                if(t>=1) label.enabled=false;
            }
            Fly(0);
            hitFlights[i]=DOVirtual.Float(0,1,duration,Fly).SetEase(Ease.Linear)
                .SetUpdate(true).SetLink(label.gameObject);
        }

        void AnimateParkHit()
        {
            float pulse=Mathf.SmoothStep(0,1,age/.04f)-Mathf.SmoothStep(0,1,(age-.04f)/.13f);
            boulder.anchoredPosition=rockRest+impactDirection*pulse*(huge?5:3);
        }

        void StartImpact(Vector2 pos,Color tint,bool big)
        {
            age=0;
            huge=big;
            strikeColor=tint;
            epicenter=new Vector2(pos.x,-pos.y);
            ring.enabled=true;
            ring.rectTransform.anchoredPosition=epicenter;
            ring.rectTransform.localScale=Vector3.one;
            ring.rectTransform.localRotation=Quaternion.identity;
            if (region==0)
            {
                ring.pattern=QuarryShockwave.Pattern.Burst;
                return;
            }
            for (int i=0;i<flight.Length;i+=big?1:2)
            {
                float angle=(i+.25f)*Mathf.PI*2/flight.Length;
                flight[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)-.18f)*Random.Range(255,555);
                sizes[i]=Random.Range(.34f,.94f);
            }
        }

        void EndImpact()
        {
            boulder.anchoredPosition=rockRest;
            foreach (var tween in hitFlights) tween?.Kill();
            foreach (var label in hitLabels) label.enabled=false;
            age=2;
            ring.enabled=false;
            rubble.Clear();
        }

        float AnimateImpact(float dt)
        {
            if (age>1) return 0;
            age+=Mathf.Min(dt,.05f);
            if (age>=1) { EndImpact(); return 0; }

            if (region==0)
            {
                AnimateParkHit();
                float duration=huge ? .24f : .18f;
                if (age<duration) ring.Draw(age/duration,(huge?84:56)*actors.localScale.x,strikeColor);
                else ring.enabled=false;
                return 0;
            }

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
            headline.SetParent(world,false);
            headline.anchoredPosition=new Vector2(170,-337);
            headline.localScale=Vector3.one*.7f;
            eventName.text="试玩";
            eventName.color=White;
            eventName.fontSize=25;
            payout.text=perfect?"丰收！":"成功！";
            heavyPayout=perfect;
            payout.fontSize=52;
            headlineStart=Time.unscaledTime;
            PulseTotal();
            ShowHeadline();
        }

        // The payout is presentation only: never credit the running sum a second time.
        const float TotalHold=.95f, TotalFade=.35f;
        double miningTotal;
        int miningHits, shownOre;
        float oreAt;

        void ResetMiningTotal()
        {
            totalPulse?.Kill();
            payout.rectTransform.localScale=Vector3.one;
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
                headline.SetParent(region==0 ? hitSurface : world,false);
                headline.anchoredPosition=region==0 ? new Vector2(570,-610) : new Vector2(170,-337);
                headline.localScale=Vector3.one*(region==0?.63f:.64f);
                headline.localRotation=Quaternion.identity;
                eventName.fontSize=25;
            }
            miningTotal+=hit.Total;
            miningHits++;
            heavyPayout=hit.crystal || hit.brain || hit.critical || hit.ore>=2 || hit.ignited || hit.released;
            headlineStart=Time.unscaledTime;
            // A following common hit must not erase a rare find after a single frame.
            if (hit.ore>=shownOre || headlineStart-oreAt>=.65f)
            {
                shownOre=hit.ore;
                oreAt=headlineStart;
            }
            eventName.color=region==0 && miningHits>=5 ? Gold : White;
            string feature=hit.extraCrystals>0 ? "灵感菇 +"+(1+hit.extraCrystals) : hit.resonanceLayers>0 ? "共鸣 ×"+hit.resonanceLayers : hit.brain ? "鬼脑 ×"+(1+hit.brainStacks) : hit.echoed ? "回响 ×2" : run.GuaranteedOre ? "下次必出紫晶+" :
                run.oreEcho ? "下次翻倍" : run.ironStreak>0 ? "铁矿 "+run.ironStreak+"/5" : "";
            eventName.fontSize=27;
            eventName.text=miningHits+" 连击    "+OreLabels[shownOre]+"    "+feature;
            payout.text="+"+run.StoneNumber(miningTotal);
            FitLabel(eventName,440);
            payout.fontSize=62;
            FitLabel(payout,300);
            PulseTotal();
        }

        void PulseTotal()
        {
            totalPulse?.Kill();
            var rt=payout.rectTransform;
            rt.localScale=Vector3.one;
            totalPulse=rt.DOScale(heavyPayout?1.075f:1.045f,.06f)
                .SetEase(Ease.OutSine).SetLoops(2,LoopType.Yoyo)
                .SetUpdate(true).SetLink(payout.gameObject);
        }

        void ShowHeadline()
        {
            float elapsed=Time.unscaledTime-headlineStart;
            if (elapsed>=TotalHold+TotalFade) { ResetMiningTotal(); return; }
            float opacity=1-Mathf.SmoothStep(0,1,(elapsed-TotalHold)/TotalFade);
            eventName.canvasRenderer.SetAlpha(opacity);
            payout.canvasRenderer.SetAlpha(opacity);
        }
    }
}

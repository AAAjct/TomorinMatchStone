using UnityEngine;
using UnityEngine.UI;
using static PenguinQuarry.QuarryUI;
using static PenguinQuarry.QuarryRun;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        int practiceStep;
        bool trialFired;
        readonly Text[] skillNames=new Text[4], skillCounts=new Text[4];
        readonly Image[] chargeBars=new Image[4];
        // Only assume bonuses guaranteed before play. Unknown puzzle outcomes are
        // collected by Resolve and automatically carried to the next action.
        int Ready => Practice ? (trialFired?0:1<<(practiceStep%4)) :
            run.NextEffects(region==5 || (region==0 && run.combo==4) || (region==2 && (chain+1)%3==0));
        int Automatic => run.Chain(Ready);
        static readonly string[] Actions={"重击","磁吸","穿透","喷发"};
        static readonly string[,] Uses={
            {"范围碎岩","吸走散矿","打穿整排","引爆半面矿脉"},
            {"范围配对","吸出配对","整排配对","大范围配对"},
            {"震落邻道","隔道吸晶","横扫整排","引爆晶雨"},
            {"范围爆破","优先吸蓝晶","打穿整排","引爆全部火种"},
            {"范围锁灯","吸亮暗灯","整排锁灯","大范围锁灯"},
            {"连走两段","吸完单行路","直线贯通","星轨连锁"}
        };

        // Action feedback lives on the board so payout effects can't overwrite it.
        readonly QuarryShockwave[] waves=new QuarryShockwave[4];
        readonly Image[] beams=new Image[2];
        readonly QuarryShockwave[] aftershocks=new QuarryShockwave[4];
        int shockCount;
        bool nova;
        readonly float[] delay=new float[4];
        float skillAge=1;

        void MakeActionEffects()
        {
            for(int i=0;i<4;i++)
            {
                if(i==2) continue;
                var wave=Area(world,Actions[i],0,0,500,500).gameObject.AddComponent<QuarryShockwave>();
                Pivot(wave.rectTransform,.5f,.5f);
                wave.raycastTarget=false;
                wave.enabled=false;
                wave.pattern=i==3?QuarryShockwave.Pattern.Vent:i==1?QuarryShockwave.Pattern.Gems:QuarryShockwave.Pattern.Cross;
                waves[i]=wave;
            }
            for(int i=0;i<aftershocks.Length;i++)
            {
                var wave=Area(world,"Aftershock",0,0,440,440).gameObject.AddComponent<QuarryShockwave>();
                Pivot(wave.rectTransform,.5f,.5f);
                wave.enabled=wave.raycastTarget=false;
                aftershocks[i]=wave;
            }
            for(int i=0;i<2;i++)
            {
                var bar=ui.Box(world,0,0,434,16,Cyan);
                Pivot(bar.rectTransform,.5f,.5f);
                bar.rectTransform.localRotation=Quaternion.Euler(0,0,i*90);
                ui.Box(bar.transform,0,5,434,6,White);
                beams[i]=bar;
                bar.gameObject.SetActive(false);
            }
        }

        // Gameplay resolves immediately. Stagger only the feedback, in trigger order.
        void PlayAction(int ready,Vector2 pos)
        {
            skillAge=0;
            int seen=0, count=0;
            string label="";
            for(int i=0;i<4;i++) delay[i]=2;
            while(ready!=0)
            {
                for(int i=0;i<4;i++)
                {
                    if((ready&(1<<i))==0) continue;
                    delay[i]=.07f*count++;
                    label+=(label.Length==0?"":" → ")+Actions[i];
                    if(i!=2) waves[i].rectTransform.anchoredPosition=new Vector2(338+pos.x,-300-pos.y);
                }
                seen|=ready;
                ready=run.FollowUp(seen);
            }
            // Only puzzle grids need a row/column guide. Mining already highlights the broken veins.
            if (region!=0)
            {
                beams[0].rectTransform.anchoredPosition=new Vector2(578,-300-pos.y);
                beams[1].rectTransform.anchoredPosition=new Vector2(338+pos.x,-510);
            }
            nova=run.Nova(seen);
            shockCount=nova || run.Meteor(seen)?4:(seen&Hammer)!=0 && run.ranks[32]>0?1:0;
            for(int i=0;i<aftershocks.Length;i++)
            {
                var wave=aftershocks[i];
                wave.enabled=false;
                if(i>=shockCount) continue;
                wave.pattern=nova?QuarryShockwave.Pattern.Vent:QuarryShockwave.Pattern.Cross;
                wave.rectTransform.anchoredPosition=shockCount==1 ? new Vector2(818-pos.x,-720+pos.y) :
                    new Vector2(440+274*(i%2),-410-200*(i/2));
            }
            if(count>1) Toast(nova?Talents[46]:run.Meteor(seen)?Talents[44]:label);
            AnimateAction(0);
        }

        void AnimateAction(float dt)
        {
            if(skillAge>=1) return;
            skillAge=Mathf.Min(1,skillAge+dt);
            for(int i=0;i<4;i++)
            {
                if(i==2) continue;
                float t=(skillAge-delay[i])/.34f;
                waves[i].enabled=t>=0 && t<1;
                if(waves[i].enabled)
                    waves[i].Draw(i==1?1-t:t,i==3?213:137,BranchColor[GearBranches[i]]);
            }
            float beamTime=(skillAge-delay[2])/.34f;
            for(int i=0;i<2;i++)
            {
                bool on=region!=0 && beamTime>=0 && beamTime<1 &&
                    (i==0 || (run.ranks[6]>0 && region!=2 && region!=5));
                beams[i].gameObject.SetActive(on);
                if(on)
                    beams[i].rectTransform.localScale=new Vector3((i==0?1:.72f)*Mathf.Min(1,.3f+6*beamTime),
                        1.8f*(1-beamTime)*(1-beamTime),1);
            }
            for(int i=0;i<shockCount;i++)
            {
                float t=(skillAge-.1f-i*.045f)/.31f;
                aftershocks[i].enabled=t>=0 && t<1;
                if(aftershocks[i].enabled) aftershocks[i].Draw(t,nova?194:110,nova?Cyan:Gold);
            }
            if(skillAge>=.56f) skillAge=1;
        }

        void MakeActions()
        {
            var strip=Area(stage,"Tools",19,83,710,77);
            ui.Box(strip,376,7,2,60,Steel);
            streak=ui.Label(strip,"",390,-1,312,76,22,White,TextAnchor.MiddleRight);
            streak.font=ui.Medium;
            for(int i=0;i<4;i++)
            {
                int x=9+91*i;
                skillNames[i]=ui.Label(strip,Actions[i],x,-2,74,33,24,White,emphasis:true);
                skillCounts[i]=ui.Label(strip,"",x,29,74,30,21,Pale);
                skillCounts[i].font=ui.Medium;
                ui.Box(strip,x+8,61,58,5,Ink);
                chargeBars[i]=ui.Box(strip,x+8,61,0,5,BranchColor[GearBranches[i]]);
            }
        }

        void RefreshActions()
        {
            int ready=Ready, all=run.Chain(ready);
            for(int i=0;i<4;i++)
            {
                int bit=1<<i;
                bool owned=Practice || i==0 || run.levels[i]>0;
                bool on=(all&bit)!=0;
                var tint=BranchColor[GearBranches[i]];
                skillNames[i].color=!owned?Pale:on?tint:White;
                skillCounts[i].color=on?White:Hex("DFEAE2");
                skillCounts[i].text=!owned?"未买":on?((ready&bit)==0?"连锁":"就绪"):Practice?"—":i switch
                {
                    0 => run.strikes%run.Interval+"/"+run.Interval,
                    1 => run.crates+"/4",
                    2 => run.depth+"/4",
                    _ => Mathf.FloorToInt(100*Mathf.Clamp01(run.heat/run.HeatGoal))+"%"
                };
                float fill=i switch
                {
                    0 => run.strikes%run.Interval/(float)run.Interval,
                    1 => run.crates/4f,
                    2 => run.depth/4f,
                    _ => run.heat/run.HeatGoal
                };
                chargeBars[i].rectTransform.sizeDelta=new Vector2(58*(on?1:!owned || Practice?0:Mathf.Clamp01(fill)),5);
            }
        }

        string EffectName(int i)
        {
            if(i==0 && region==5) return "连走"+(2+run.ranks[1])+"段";
            if(i==2 && run.ranks[6]>0 && region!=2 && region!=5) return "贯穿行列";
            if(i==3 && run.ranks[11]>0) return region==5?"完成星轨":region==2?"全屏晶雨":"全清";
            return Uses[region,i];
        }

        int Cast(Vector2 pos)
        {
            int ready=Ready;
            if(ready==0) return 0;
            int mask=run.Chain(ready);
            if(Practice) { practiceStep++; trialFired=true; }
            else run.Fire(mask);
            PlayAction(ready,pos);
            Burst(pos+new Vector2(338,300),true);
            sound.Strike(true);
            if (region!=0) RefreshActions();
            return mask;
        }

        // One union per move. Overlapping hits never collect the same tile twice.
        int Footprint(int origin,int w,int h,int skills,int live,int priority=0)
        {
            if(run.Nova(skills)) return live;
            int area=1<<origin;
            if((skills&Hammer)!=0)
            {
                if(run.ranks[32]>0) area|=Cross(w*h-1-origin,w,h);
                if((skills&Beam)!=0 && run.ranks[40]>0)
                {
                    int first=origin/w*w;
                    area|=Cross(first,w,h)|Cross(first+w-1,w,h);
                }
                if(run.Meteor(skills))
                    area|=Cross(0,w,h)|Cross(w-1,w,h)|Cross(w*(h-1),w,h)|Cross(w*h-1,w,h);
            }
            for(int j=0;j<w*h;j++)
            {
                int x=Mathf.Abs(j%w-origin%w), y=Mathf.Abs(j/w-origin/w);
                if(((skills&Hammer)!=0 && ((x<=1 && y<=1) || (run.ranks[1]>0 && x+y<=2))) ||
                   ((skills&Beam)!=0 && (y==0 || (run.ranks[6]>0 && x==0) || (run.ranks[33]>0 && x==y))) ||
                   ((skills&Erupt)!=0 && (run.ranks[11]>0 || ((x+y)&1)==0)))
                    area|=1<<j;
            }
            if((skills&Magnet)!=0)
            {
                int left=(2+run.ranks[13])*(1+run.ranks[15]);
                for(int pass=0;pass<2;pass++)
                {
                    int candidates=live & ~area & (pass==0?priority:live);
                    while(left>0 && candidates!=0)
                    {
                        int target=candidates & -candidates;
                        area|=target;
                        if(run.ranks[35]>0) area|=Cross(CountBits(target-1),w,h);
                        candidates&=~area;
                        left--;
                    }
                }
            }
            if(run.Sweep(skills) && CountBits(live & ~area)<=5) return live;
            return area & live;
        }

        static int CountBits(int bits)
        {
            int n=0;
            for(;bits!=0;bits&=bits-1) n++;
            return n;
        }
    }
}
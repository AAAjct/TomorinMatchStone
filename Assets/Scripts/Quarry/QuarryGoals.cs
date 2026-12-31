using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using static PenguinQuarry.QuarryUI;

namespace PenguinQuarry
{
    public sealed partial class QuarryRun
    {
        // Stable bit positions in the save. Append new goals rather than reordering.
        internal static readonly (string name,string hint,int icon,Func<QuarryRun,bool> met)[] Awards={
            ("初观配石","第一次打开\n企鹅配石游戏。",4,r=>true),
            ("开工啦","完成第一次配石。",0,r=>r.Hits>=1),
            ("破层而出","突破第一层。",2,r=>r.Layers>=1),
            ("百炼成石","累计配石 100 次。",1,r=>r.Hits>=100),
            ("再来一轮","完成第一次转生。",3,r=>r.rebirths>0),
            ("千锤百炼","累计配石 1000 次。",5,r=>r.Hits>=1000)
        };
        internal const int StoneTask=0, MushroomTask=1, HeavyTask=2, FrenzyTask=3, MiningTask=4, RhythmTask=5, UpgradeTask=6;
        const int StudyTask=7, ToolsTask=8, RecruitTask=9, GoldTask=10, IgniteTask=11,
            GatherTask=12, BandTask=13, TalentTask=14, ReserveTask=15, RosterTask=16,
            DepthTask=17, BrainTask=18, CrewTask=19, ResonanceTask=20, GlobalTask=21,
            TreeTask=22, MasterTask=23;
        const int StoneReward=50, MushroomReward=3;
        bool Claimed(int task) => (claimed&(1<<task))!=0;

        internal static readonly (string hint,int target,string reward,Func<QuarryRun,long> progress)[] Tasks={
            ("累计配石",10,$"+{StoneReward} 块石头",r=>r.Hits),
            ("突破层数",2,$"+{MushroomReward} 个灵感菇",r=>r.Layers),
            ("累计配石",150,"永久重击收益 ×1.5",r=>r.Hits),
            ("突破层数",6,"永久狂热时间 +2 秒",r=>r.Layers),
            ("累计转生",1,"永久配石收益 ×1.25",r=>r.rebirths),
            ("累计配石",1500,"永久重击间隔减少 1 次",r=>r.Hits),
            ("突破层数",AutoUpgradeLayer,"永久解锁自动升级 · 石头够就升级",r=>r.Layers),
            ("天赋总等级",5,"+5 个灵感菇",r=>r.TalentRanks),
            ("本轮升级不同工具",6,"永久大丰收收益 ×1.2",r=>CountOwned(r.levels)),
            ("招募不同成员",5,"永久乐队产量 ×1.5",r=>CountOwned(r.members)),
            ("挖到黄金或赤霞石",1,"永久黄金收益 +50%",r=>r.Observed(GoldTask)),
            ("触发狂热",1,"永久狂热所需进度减少 4 点",r=>r.Observed(IgniteTask)),
            ("本轮挖到灵感菇",30,"永久灵感菇随机掉落概率 ×1.5",r=>r.minedCrystals),
            ("集齐一支乐队",1,"+2 个冰冰冰",r=>r.HasBand()?1:0),
            ("天赋总等级",50,"永久狂热期间配石收益 ×1.3",r=>r.TalentRanks),
            ("转生天赋总等级",5,"每次转生多得 5 个灵感菇",r=>r.GlobalLevels()),
            ("集齐全部成员",25,"永久乐队产量 ×2",r=>CountOwned(r.members)),
            ("深挖加成百分比",50,"永久离线收益 ×1.5",r=>r.depthPercent),
            ("鬼脑翻倍概率百分比",100,"永久连击第 5 下收益 ×1.5",r=>r.BrainChance),
            ("招募总人数",100,"+5 个冰冰冰",r=>r.CrewCount),
            ("触发矿石共振",1,"永久赤霞石收益 +100%",r=>r.Observed(ResonanceTask)),
            ("升满全部转生天赋",20,"永久每层多得 2 个灵感菇",r=>r.GlobalLevels()),
            ("点满天赋树",1,"永久配石收益 ×1.5",r=>r.TreeFull?1:0),
            ("本轮六种工具都升到",100,"永久配石和乐队产量 ×1.4",r=>r.LowestTool())
        };

        // Keep short-lived strike events until CheckGoals runs, even on multi-hit frames.
        [NonSerialized] int observed;
        int Observed(int task) => (observed&(1<<task))!=0?1:0;
        void ObserveStrike(Harvest hit)
        {
            if(hit.ore>=3) observed|=1<<GoldTask;
            if(hit.ignited) observed|=1<<IgniteTask;
            if(hit.resonanceLayers>0) observed|=1<<ResonanceTask;
        }

        static int CountOwned(int[] values)
        {
            int count=0;
            foreach(int n in values) if(n>0) count++;
            return count;
        }

        bool HasBand()
        {
            for(int i=0;i<members.Length;i+=BandSize)
            {
                int j=0;
                while(j<BandSize && members[i+j]>0) j++;
                if(j==BandSize) return true;
            }
            return false;
        }

        int GlobalLevels()
        {
            int sum=0;
            foreach(int n in globalRanks) sum+=n;
            return sum;
        }

        int LowestTool()
        {
            int min=levels[0];
            foreach(int n in levels) min=Math.Min(min,n);
            return min;
        }
        // Display order is independent of the saved bit positions.
        internal static readonly int[] TaskOrder={
            StoneTask, IgniteTask, MushroomTask, GoldTask, StudyTask, ToolsTask, HeavyTask,
            RecruitTask, FrenzyTask, BandTask, MiningTask, UpgradeTask, RhythmTask, GatherTask,
            ReserveTask, TalentTask, RosterTask, DepthTask, BrainTask, CrewTask,
            ResonanceTask, GlobalTask, TreeTask, MasterTask
        };
        const int AutoUpgradeLayer=10;
        public bool AutoUpgradeUnlocked => Layers>=AutoUpgradeLayer;

        long Hits => previousStrikes+strikes;
        int Layers => Math.Max(bestLayer,cleared);

        internal int CheckGoals()
        {
            int before=achievements;
            for(int i=0;i<Awards.Length;i++)
                if((achievements&(1<<i))==0 && Awards[i].met(this)) achievements|=1<<i;
            for(int i=0;i<Tasks.Length;i++)
                if((challenges&(1<<i))==0 && Tasks[i].progress(this)>=Tasks[i].target)
                {
                    challenges|=1<<i;
                    if(i==UpgradeTask) claimed|=1<<i;
                }
            return achievements & ~before;
        }

        internal bool ClaimTask(int i)
        {
            if((uint)i>=Tasks.Length || (challenges & ~claimed & (1<<i))==0) return false;
            claimed|=1<<i;
            if(i==StoneTask) Add(ref stones,ref balanceCarry,StoneReward);
            else if(i==MushroomTask) AddMushrooms(MushroomReward);
            else if(i==StudyTask) AddMushrooms(5);
            else if(i==BandTask) souls+=2;
            else if(i==CrewTask) souls+=5;
            return true;
        }
    }

    public sealed partial class QuarryGame
    {
        readonly Queue<int> pendingAwards=new();
        Sequence awardTween;
        CanvasGroup awardFade;
        float awardStartTime;
        RectTransform awardCard, goalDialog;
        bool taskView;
        readonly Text[] taskLabels=new Text[QuarryRun.Tasks.Length];
        readonly RectTransform[] taskBars=new RectTransform[QuarryRun.Tasks.Length];
        readonly long[] taskCounts=new long[QuarryRun.Tasks.Length];

        void UpdateTaskProgress()
        {
            for(int i=0;i<taskLabels.Length;i++)
            {
                var t=QuarryRun.Tasks[i];
                long n=(run.challenges&(1<<i))!=0?t.target:Math.Min(t.target,t.progress(run));
                if(taskCounts[i]==n) continue;
                taskCounts[i]=n;
                taskLabels[i].text=t.hint+"    "+n+" / "+t.target;
                taskBars[i].sizeDelta=new Vector2(385f*n/t.target,6);
            }
        }

        Text challengeLabel;
        Image challengeDot;

        void Goals(bool tasks,bool tap=true)
        {
            taskView=tasks;
            float offset=tap ? 0 : ListOffset();
            var p=Open(tasks?"挑战":"成就",744,tasks?867:758,tap);
            goalDialog=dialog;
            int count=tasks?QuarryRun.Tasks.Length:QuarryRun.Awards.Length;
            int height=tasks?756:647;
            p=PanelList(p,tasks?"Challenges":"Achievements",26,80,692,height,count*109-7,offset);
            for(int i=0;i<count;i++)
            {
                int index=i, bit=1<<i;
                var row=ui.Box(p,0,i*109,692,102,Ink,"Frame").rectTransform;
                if(!tasks)
                {
                    var a=QuarryRun.Awards[i];
                    bool won=(run.achievements&bit)!=0;
                    ui.Icon(row,a.icon,18,17,68).color=won?White:Steel;
                    ui.Label(row,a.name,105,9,400,43,26,won?Gold:Pale,TextAnchor.MiddleLeft);
                    ui.Label(row,a.hint.Replace("\n",""),105,50,450,38,21,Pale,TextAnchor.MiddleLeft);
                    ui.Label(row,won?"已解锁":"未解锁",542,0,134,102,21,won?Green:Steel);
                    continue;
                }
                var t=QuarryRun.Tasks[i];
                bool done=(run.challenges&bit)!=0, taken=(run.claimed&bit)!=0;
                taskCounts[i]=-1;
                if(i==QuarryRun.UpgradeTask) ui.Box(row,24,24,54,54,done?Gold:Cyan,"Upgrade");
                else ui.Icon(row,i%6,17,17,68);
                taskLabels[i]=ui.Label(row,"",98,8,410,37,23,White,TextAnchor.MiddleLeft);
                ui.Label(row,t.reward,98,43,410,32,19,Gold,TextAnchor.MiddleLeft);
                ui.Box(row,98,81,385,6,Blue);
                taskBars[i]=ui.Box(row,98,81,0,6,Green).rectTransform;
                var status=ui.Label(row,taken?(i==QuarryRun.UpgradeTask?"已解锁":"已领取"):"进行中",522,0,144,102,22,taken?Green:Pale);
                if(!done || taken) continue;
                status.enabled=false;
                QuarryButton claim=null;
                claim=Button(row,522,21,144,60,Gold,()=>
                {
                    if(!run.ClaimTask(index)) return;
                    Save();
                    Refresh();
                    sound.Claim();
                    FloatClaim(row,t.reward);
                    claim.gameObject.SetActive(false);
                    status.text="已领取";
                    status.color=Green;
                    status.enabled=true;
                    SortTasks();
                });
                ui.Label(claim.transform,"领取",0,0,144,55,22,Brown);
            }
            if(tasks) { UpdateTaskProgress(); SortTasks(); }
        }

        void SortTasks()
        {
            int ready=run.challenges & ~run.claimed;
            challengeDot.enabled=ready!=0;
            int slot=0;
            for(int pass=0;pass<3;pass++)
                foreach(int i in QuarryRun.TaskOrder)
                {
                    int bit=1<<i;
                    int group=(ready&bit)!=0?0:(run.claimed&bit)==0?1:2;
                    if(group!=pass) continue;
                    var row=(RectTransform)taskLabels[i].transform.parent;
                    row.anchoredPosition=new Vector2(0,-slot++*109);
                }
        }

        void FloatClaim(RectTransform row,string reward)
        {
            // Keep payouts independent of rows that move immediately after collection.
            var label=ui.Label(root,reward,0,0,390,52,30,Gold);
            label.raycastTarget=false;
            OutlineText(label);
            var rt=label.rectTransform;
            Pivot(rt,.5f,.5f);
            rt.position=row.TransformPoint(new Vector3(425,-38,0));
            rt.localScale=dialog.localScale;
            float scale=dialog.localScale.x;
            DOTween.Sequence().SetUpdate(true).SetLink(label.gameObject)
                .Append(rt.DOAnchorPosY(rt.anchoredPosition.y+100*scale,.78f).SetEase(Ease.OutQuad))
                .Join(rt.DOAnchorPosX(rt.anchoredPosition.x-UnityEngine.Random.Range(38,125)*scale,.78f))
                .Insert(.38f,label.DOFade(0,.4f))
                .OnComplete(()=>Destroy(label.gameObject));
        }

        void UpdateGoals()
        {
            int before=run.challenges, added=run.CheckGoals();
            if(added!=0 || before!=run.challenges)
            {
                for(int i=0;i<QuarryRun.Awards.Length;i++)
                    if((added&(1<<i))!=0) pendingAwards.Enqueue(i);
                Save();
            }
            challengeDot.enabled=(run.challenges & ~run.claimed)!=0;
            if(goalDialog && dialog==goalDialog)
            {
                if(taskView ? before!=run.challenges : added!=0) Goals(taskView,false);
                else if(taskView) UpdateTaskProgress();
            }
            if(awardCard || pendingAwards.Count==0) return;
            int index=pendingAwards.Dequeue();
            MakeAwardCard(index);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(!ShowDesktopAward(awardCard))
#endif
                BeginAwardFade();
            sound.Discover();
        }

        void MakeAwardCard(int index)
        {
            var a=QuarryRun.Awards[index];
            const int width=320, height=140;
            var card=awardCard=ui.Box(root,0,0,width,height,Gold,"Frame").rectTransform;
            card.name="Achievement Popup";
            card.anchorMin=card.anchorMax=card.pivot=Vector2.right;
            awardFade=card.gameObject.AddComponent<CanvasGroup>();
            awardFade.blocksRaycasts=false;
            awardFade.interactable=false;
            var body=ui.Box(card,5,5,-10,-10,Panel,"Frame").rectTransform;
            body.anchorMin=Vector2.zero;
            body.anchorMax=Vector2.one;
            ui.Box(card,14,height/2-42,84,84,Ink,"Frame");
            ui.Icon(card,a.icon,22,height/2-34,68);
            ui.Label(card,a.name,112,13,width-126,44,28,Gold,TextAnchor.MiddleLeft);
            var hint=ui.Label(card,a.hint,112,56,width-126,height-70,21,White,TextAnchor.MiddleLeft);
            hint.horizontalOverflow=HorizontalWrapMode.Wrap;
        }

        void BeginAwardFade()
        {
            awardCard.localScale=Vector3.one*.75f;
            awardStartTime=Time.unscaledTime;
            AnimateAward(0);
        }

        void LateUpdate()
        {
            if(!awardCard || awardTween!=null) return;
            AnimateAward(Time.unscaledTime-awardStartTime);
        }

        void AnimateAward(float elapsed)
        {
            const float fade=.46f, duration=2f+2*fade;
            if(elapsed>=duration)
            {
                ReleaseAward();
                return;
            }
            float t=Mathf.Clamp01(Mathf.Min(elapsed,duration-elapsed)/fade);
            float opacity=.5f-.5f*Mathf.Cos(t*Mathf.PI);
            awardFade.alpha=opacity;
            awardCard.anchoredPosition=new Vector2(0,Mathf.Lerp(-36,0,opacity));
            if(awardCard.GetSiblingIndex()!=root.childCount-1) awardCard.SetAsLastSibling();
        }

        void OnDisable() => ResetNotices();

        void ResetNotices()
        {
            pendingAwards.Clear();
            if(awardTween!=null && awardTween.IsActive()) awardTween.Kill();
            ReleaseAward();
        }

        void ReleaseAward()
        {
#if UNITY_EDITOR_WIN
            UnityEditor.EditorApplication.update-=TickDesktopAward;
#endif
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            desktopAward?.Dispose();
            desktopAward=null;
#endif
            awardTween=null;
            awardFade=null;
            if(awardCard)
            {
                awardCard.gameObject.SetActive(false);
                if(Application.isPlaying) Destroy(awardCard.gameObject);
                else DestroyImmediate(awardCard.gameObject);
            }
            awardCard=null;
        }
    }
}

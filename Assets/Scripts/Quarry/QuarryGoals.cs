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
        internal static readonly (string hint,int target,int reward,Func<QuarryRun,long> progress)[] Tasks={
            ("累计配石",10,50,r=>r.Hits),
            ("突破层数",2,200,r=>r.Layers),
            ("累计配石",150,500,r=>r.Hits),
            ("突破层数",6,1500,r=>r.Layers),
            ("累计转生",1,3000,r=>r.rebirths),
            ("累计配石",1500,8000,r=>r.Hits),
            ("突破层数",AutoUpgradeLayer,0,r=>r.Layers)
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
                if(Tasks[i].progress(this)>=Tasks[i].target)
                {
                    challenges|=1<<i;
                    if(Tasks[i].reward==0) claimed|=1<<i;
                }
            return achievements & ~before;
        }

        internal bool ClaimTask(int i)
        {
            if((challenges & ~claimed & (1<<i))==0) return false;
            claimed|=1<<i;
            Add(ref stones,ref balanceCarry,Tasks[i].reward);
            return true;
        }
    }

    public sealed partial class QuarryGame
    {
        readonly Queue<int> pendingAwards=new();
        Sequence awardTween;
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
            var p=Open(tasks?"挑战":"成就",744,tasks?867:758,tap);
            goalDialog=dialog;
            for(int i=0;i<(tasks?QuarryRun.Tasks.Length:QuarryRun.Awards.Length);i++)
            {
                int index=i, bit=1<<i;
                var row=ui.Box(p,26,80+i*109,692,102,Ink,"Frame").rectTransform;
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
                if(t.reward==0) ui.Box(row,24,24,54,54,done?Gold:Cyan,"Upgrade");
                else ui.Icon(row,i,17,17,68);
                taskLabels[i]=ui.Label(row,"",98,8,410,37,23,White,TextAnchor.MiddleLeft);
                ui.Label(row,t.reward==0?"永久解锁自动升级 · 石头够就升级":"奖励  "+t.reward+" 块石头",98,43,410,32,19,Gold,TextAnchor.MiddleLeft);
                ui.Box(row,98,81,385,6,Blue);
                taskBars[i]=ui.Box(row,98,81,0,6,Green).rectTransform;
                var status=ui.Label(row,taken?(t.reward==0?"已解锁":"已领取"):"进行中",522,0,144,102,22,taken?Green:Pale);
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
            for(int pass=0;pass<2;pass++)
                for(int i=0;i<taskLabels.Length;i++)
                {
                    if(((ready&(1<<i))!=0)!=(pass==0)) continue;
                    var row=(RectTransform)taskLabels[i].transform.parent;
                    row.anchoredPosition=new Vector2(26,-80-slot++*109);
                }
        }

        void FloatClaim(RectTransform row,int amount)
        {
            // Keep payouts independent of rows that move immediately after collection.
            var label=ui.Label(root,"+"+amount+" 块石头",0,0,260,52,30,Gold);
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
            if(awardTween!=null) { if(awardCard && awardCard.gameObject.activeSelf) awardCard.SetAsLastSibling(); return; }
            if(pendingAwards.Count==0) return;
            sound.Discover();
            var a=QuarryRun.Awards[pendingAwards.Dequeue()];
            const int width=320, height=140;
            var card=awardCard=ui.Box(root,0,0,width,height,Gold,"Frame").rectTransform;
            card.name="成就解锁";
            card.anchorMin=card.anchorMax=card.pivot=Vector2.right;
            var fade=card.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts=false;
            fade.alpha=1;
            var body=ui.Box(card,5,5,-10,-10,Panel,"Frame").rectTransform;
            body.anchorMin=Vector2.zero;
            body.anchorMax=Vector2.one;
            ui.Box(card,14,height/2-42,84,84,Ink,"Frame");
            ui.Icon(card,a.icon,22,height/2-34,68);
            ui.Label(card,a.name,112,13,width-126,44,28,Gold,TextAnchor.MiddleLeft);
            var hint=ui.Label(card,a.hint,112,56,width-126,height-70,21,White,TextAnchor.MiddleLeft);
            hint.horizontalOverflow=HorizontalWrapMode.Wrap;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(ShowDesktopAward(card)) return;
#endif
            card.localScale=Vector3.one*.75f;
            card.anchoredPosition=new Vector2(0,-36);
            fade.alpha=0;
            awardTween=DOTween.Sequence().SetUpdate(true)
                .Append(card.DOAnchorPosY(0,.46f).SetEase(Ease.InOutSine)).Join(fade.DOFade(1,.46f).SetEase(Ease.InOutSine))
                .AppendInterval(2f)
                .Append(card.DOAnchorPosY(-36,.46f).SetEase(Ease.InOutSine)).Join(fade.DOFade(0,.46f).SetEase(Ease.InOutSine))
                .SetAutoKill(true).OnKill(ReleaseAward);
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
            if(awardCard)
            {
                if(Application.isPlaying) Destroy(awardCard.gameObject);
                else DestroyImmediate(awardCard.gameObject);
            }
            awardCard=null;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;
using static PenguinQuarry.QuarryRun;
using static PenguinQuarry.QuarryUI;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        static readonly string[] BandLogos={"mygo","avemujica","roselia","afterglow","poppinparty"};
        readonly Texture2D[] portraits=new Texture2D[Bands.Length*BandSize];
        readonly RawImage[] portraitViews=new RawImage[BandSize];

        // Individually framed on the 352 x 670 originals, measured from the top left.
        // UVs keep the full portraits intact and avoid a second set of textures.
        static readonly Rect[] HeadFrames={
            Head(67,12,223),
            Head(59,18,229),
            Head(38,12,252),
            Head(59,15,238),
            Head(70,15,229),
            Head(41,15,270),
            Head(70,6,252),
            Head(47,18,273),
            Head(70,21,229),
            Head(59,18,235),
            Head(21,0,282),
            Head(12,0,285),
            Head(21,3,270),
            Head(0,0,352),
            Head(0,0,352),
            Head(35,9,249),
            Head(56,15,252),
            Head(29,15,249),
            Head(53,9,293),
            Head(50,0,270),
            Head(0,3,293),
            Head(53,3,264),
            Head(0,15,320),
            Head(41,6,267),
            Head(29,9,323),
        };
        static Rect Head(int x,int y,int side) =>
            new Rect(x/352f,1-(y+side)/670f,side/352f,side/670f);

        void LoadPortraits()
        {
            Array.Clear(portraits,0,portraits.Length);
            foreach(var art in Resources.LoadAll<Texture2D>("BandArt/Portraits"))
            {
                string key=art.name;
                if(key.Length>3 && key[2]=='_' && int.TryParse(key.Substring(0,2),out int slot)
                    && slot>0 && slot<=portraits.Length) portraits[slot-1]=art;
            }
        }

        readonly Image[] bandMarks=new Image[Bands.Length];
        static readonly string[] BandColors={"62C7E8","F28C99","C4A2FA","FFAE72","F89DD2"};
        Text bandBalance, bandHint;
        readonly Text[] memberNames=new Text[BandSize],
            memberEffects=new Text[BandSize], memberPrices=new Text[BandSize], memberCounts=new Text[BandSize], bandModes=new Text[4];
        readonly QuarryButton[] recruitButtons=new QuarryButton[BandSize];
        RectTransform industryDialog;
        int recruitBatch=1;
        int drawnBand=-1, drawnBalance, drawnMode;
        double drawnRate;
        bool drawnUnlock;
        float nextIndustry;
        string RateLabel(double n) => n<10000?n.ToString("0.##"):run.StoneNumber(n);

        void IndustryPanel()
        {
            var panel=Open("招募乐队",920,786);
            industryDialog=dialog;
            drawnBand=-1;
            for(int i=0;i<Bands.Length;i++)
            {
                int group=i;
                var tab=Button(panel,24+176*i,82,168,60,Paper,()=>
                {
                    run.band=group;
                    sound.Tap();
                    DrawIndustry();
                    Save();
                });
                tab.name="Band "+(i+1);
                var logo=Resources.Load<Texture2D>("BandArt/"+BandLogos[i]);
                float scale=Mathf.Min(148f/logo.width,44f/logo.height);
                float w=logo.width*scale, h=logo.height*scale;
                ui.Art(tab.transform,logo,(168-w)/2,(54-h)/2,w,h);
                bandMarks[i]=ui.Box(tab.transform,6,52,156,6,Hex(BandColors[i]));
                bandMarks[i].raycastTarget=false;
            }
            bandBalance=ui.Label(panel,"",26,148,868,42,24,Gold);
            bandHint=ui.Label(panel,"",26,190,868,36,19,Pale);
            var members=PanelList(panel,"Members",24,234,872,454,BandSize*92-6);
            for(int j=0;j<BandSize;j++)
            {
                int role=j;
                var row=ui.Box(members,0,92*j,872,86,Paper,"Frame").rectTransform;
                var rim=ui.Box(row,11,7,72,72,Hex("846D59"),"Portrait");
                var inset=ui.Box(rim.transform,3,3,66,66,Hex("E1D3BF"),"Portrait");
                inset.gameObject.AddComponent<Mask>();
                var image=portraitViews[j]=Area(inset.transform,"Portrait",0,0,66,66).gameObject.AddComponent<RawImage>();
                image.raycastTarget=false;
                memberNames[j]=ui.Label(row,"",96,0,128,86,23,Color.black,TextAnchor.MiddleLeft);
                memberCounts[j]=ui.Label(row,"",232,6,404,36,22,Note,TextAnchor.MiddleLeft);
                memberEffects[j]=ui.Label(row,"",232,43,404,36,19,Print,TextAnchor.MiddleLeft);
                var buy=recruitButtons[j]=Button(row,648,9,210,68,Upgrade,()=>RecruitMember(role));
                memberPrices[j]=ui.Label(buy.transform,"",4,0,202,66,20,White);
            }
            string[] names={"1x","10x","最大","自动招募"};
            for(int i=0;i<names.Length;i++)
            {
                int mode=Quantities[i];
                var button=Button(panel,24,702,210,62,Blue,()=>
                {
                    if(mode==AutoQuantity && !run.AutoUpgradeUnlocked) return;
                    run.autoRecruit=mode==AutoQuantity;
                    recruitBatch=run.autoRecruit?1:mode;
                    sound.Tap();
                    DrawIndustry();
                    Save();
                });
                bandModes[i]=ui.Label(button.transform,names[i],0,0,210,60,24,White);
            }
            DrawIndustry();
        }

        int RecruitCount(int id) => run.autoRecruit?1:recruitBatch==0?Math.Max(1,run.MaxRecruits(id)):recruitBatch;

        void RecruitMember(int role)
        {
            int id=run.band*BandSize+role;
            int count=RecruitCount(id);
            if(!run.Recruit(id,count))
            {
                sound.Toggle();
                Toast("还差 "+Number(run.RecruitPrice(id,count)-run.Crystals)+" 个灵感菇");
                return;
            }
            sound.Buy();
            RefreshCrystals();
            DrawIndustry();
            Save();
        }

        static string MemberEffect(QuarryRun state,int id,int count,string color=null)
        {
            double p=state.MemberPercent(id,count);
            string Value(string text) => color==null?text:$"<color=#{color}><b>{text}</b></color>";
            return id switch
            {
                2 => $"配石速度 {Value($"+{p:0.##}%")}（溢出转收益）",
                12 => $"每层增产 {Value($"{p:0.###}%")}（上限 {50*p:0.##}%）",
                14 => $"狂热时长 {Value($"+{p:0.##}%")}（溢出转收益）",
                22 => $"工具价格 {Value($"-{100*(1-state.ToolFactor(count)):0.###}%")}",
                _ => $"{Members[id].effect} {Value($"+{p:0.##}%")}"
            };
        }

        void DrawIndustry()
        {
            double rate=run.FacilityRate();
            if(!dialog || industryDialog!=dialog) return;
            int group=run.band, first=group*BandSize;
            int mode=run.autoRecruit?AutoQuantity:recruitBatch;
            if(drawnBand==group && drawnMode==mode && drawnRate==rate &&
                drawnBalance==run.Crystals && drawnUnlock==run.AutoUpgradeUnlocked) return;
            drawnBand=group;
            drawnMode=mode;
            drawnBalance=run.Crystals;
            drawnUnlock=run.AutoUpgradeUnlocked;
            drawnRate=rate;
            for(int i=0;i<Bands.Length;i++)
            {
                bandMarks[i].enabled=i==group;
            }
            Fit(bandBalance,$"灵感菇  {Number(run.Crystals)} 个     <color=#91F4CB>全部乐队  +{RateLabel(rate)} 石头/秒</color>",24,17);
            bandHint.text=run.autoRecruit?"优先招募所有乐队中招募次数最少的成员。开启自动加点时，天赋全部满级后再招募。":
                "每招一人总产量 +0.5%。同一人每招 10 次涨价 1 个灵感菇，第 11 次起专属效果递减。";
            for(int j=0;j<BandSize;j++)
            {
                int id=first+j, count=RecruitCount(id);
                long cost=run.RecruitPrice(id,count);
                var image=portraitViews[j];
                var portrait=portraits[id];
                image.texture=portrait;
                image.enabled=portrait;
                image.uvRect=HeadFrames[id];
                Fit(memberNames[j],Members[id].name,23,16);
                int owned=run.members[id];
                string current=MemberEffect(run,id,owned,owned>0?"00634E":"615E59");
                const string quantity="35658C";
                Fit(memberCounts[j],$"<color=#{quantity}>已招募 ×{Number(owned)}</color>    {current}",21,14);
                string next=MemberEffect(run,id,owned+count,"A33708");
                Fit(memberEffects[j],$"招募后：{next}",19,14);
                bool can=cost<=run.Crystals;
                recruitButtons[j].Paint(can?Upgrade:Unavailable);
                memberPrices[j].color=can?White:Shortfall;
                string price=$"{Number(cost)} 个灵感菇";
                if(can) price=$"<color=#FFED97>{price}</color>";
                Fit(memberPrices[j],$"招募 ×{Number(count)}\n{price}",20,14);
            }
            int visible=run.AutoUpgradeUnlocked?4:3;
            float step=880f/visible;
            for(int i=0;i<bandModes.Length;i++)
            {
                var text=bandModes[i];
                var rect=(RectTransform)text.transform.parent;
                rect.gameObject.SetActive(i<visible);
                rect.anchoredPosition=new Vector2(24+i*step,-702);
                rect.sizeDelta=text.rectTransform.sizeDelta=new Vector2(step-8,62);
                bool selected=Quantities[i]==mode;
                rect.GetComponent<QuarryButton>().Paint(selected?Panel:Blue);
                text.color=selected?Gold:White;
            }
        }

    }
}

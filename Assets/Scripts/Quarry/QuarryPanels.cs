using System;
using UnityEngine;
using UnityEngine.UI;
using static PenguinQuarry.QuarryRun;
using static PenguinQuarry.QuarryUI;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        readonly Text[] levels = new Text[Tools.Length], prices = new Text[Tools.Length], increments = new Text[Tools.Length];
        readonly RectTransform[] rows = new RectTransform[Tools.Length];
        readonly QuarryButton[] upgrades = new QuarryButton[Tools.Length];
        readonly RawImage[] arrows = new RawImage[Tools.Length];
        readonly RawImage[] priceIcons = new RawImage[Tools.Length];
        readonly bool[] affordable = new bool[Tools.Length];
        static readonly string[] ToolHints = {
            "每次配石多得石头", "层数越高，石头越多", "增加动态翻倍爆石",
            "保底提前，还能多拿菇", "配石间隔更短", "稀有矿石更多，还能升阶"
        };
        readonly Text[] amounts = new Text[Tools.Length];
        static readonly int[] GearBranches = { 0,3,1,2,4 };
        static readonly Color Paper = Hex("F6E9CB"), Print = Hex("42352F"), Note = Hex("57483C"),
            Jade = Hex("195541"), Rule = Hex("D7BC93"), Upgrade = Hex("13754E"),
            Unavailable = Hex("D6D4CA"), Shortfall = Hex("873B26");
        static readonly int[] ShopOrder = { 0,Handle,Refill,Brain,Luck,Cup };
        readonly int[] previewCount = new int[Tools.Length];
        Text cupStatus;
        const int AutoQuantity=-1;
        static readonly int[] Quantities={1,10,0,AutoQuantity};
        readonly QuarryButton[] quantityButtons=new QuarryButton[Quantities.Length];
        readonly Text[] quantityLabels=new Text[Quantities.Length];

        int pressedQuantity=-1;
        void PaintQuantity(int index)
        {
            bool pressed=pressedQuantity==index;
            bool chosen=(run.autoUpgrade && run.AutoUpgradeUnlocked ? AutoQuantity : quantity)==Quantities[index];
            quantityButtons[index].Paint(pressed?Steel:chosen?Panel:Blue);
            quantityLabels[index].color=chosen?Gold:White;
        }

        RectTransform crystalIcon;
        float crystalAt=-1;
        RectTransform dialog;
        QuarryButton talentButton;

        QuarryButton Button(Transform parent,float x,float y,float w,float h,Color tint,Action click)
        {
            return Bind(ui.Box(parent,x,y,w,h,tint,"Frame"),click);
        }

        RectTransform shopHeader, shopBorder;

        void SelectQuantity(int value)
        {
            bool automatic=value==AutoQuantity;
            if(automatic && !run.AutoUpgradeUnlocked) return;
            quantity=automatic?1:value;
            bool changed=run.autoUpgrade!=automatic;
            run.autoUpgrade=automatic;
            RefreshShop();
            if(changed) Save();
        }

        void LayoutQuantities()
        {
            bool unlocked=run.AutoUpgradeUnlocked;
            quantityButtons[Quantities.Length-1].gameObject.SetActive(unlocked);
            float step=unlocked?120:160;
            for(int i=0;i<Quantities.Length;i++)
            {
                var rect=(RectTransform)quantityButtons[i].transform;
                rect.anchoredPosition=new Vector2(31+i*step,-16);
                rect.sizeDelta=quantityLabels[i].rectTransform.sizeDelta=new Vector2(step-8,66);
            }
        }

        float LayoutShop(int columns,float height,float navWidth)
        {
            bool stacked=columns>1;
            float w=stacked?columns*486+14:Side;
            float scale=stacked?(width-navWidth)/w:1;
            float h=stacked?112+112*(ShopOrder.Length/columns):height;
            float top=stacked?height-h*scale:0;
            shop.localScale=Vector3.one*scale;
            shop.anchoredPosition=new Vector2(stacked?navWidth:width-Side,-top);
            shop.sizeDelta=new Vector2(w,h);
            shopHeader.anchoredPosition=new Vector2((w-Side)*.5f,0);
            shopBorder.localRotation=Quaternion.Euler(0,0,stacked?90:0);
            shopBorder.sizeDelta=new Vector2(12,stacked?w:h);
            for(int slot=0;slot<ShopOrder.Length;slot++)
            {
                var rt=rows[ShopOrder[slot]];
                float y=stacked?112+slot/columns*112:104+(slot+.5f)*(h-104)/ShopOrder.Length-54;
                rt.anchoredPosition=new Vector2(stacked?14+slot%columns*486:31,-y);
            }
            return stacked?top:height;
        }

        void MakeShop()
        {
            quantity=run.autoUpgrade?1:0;
            shop = Area(root,"Tool Shop",0,0,Side,900);
            // Do not rebuild the store rows with every flying chip.
            var shopCanvas=shop.gameObject.AddComponent<Canvas>();
            shopCanvas.overridePixelPerfect=true;
            shopCanvas.pixelPerfect=true;
            shop.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var background=ui.Box(shop,0,0,0,0,Paper).rectTransform;
            background.name="Shop Background";
            background.anchorMin=Vector2.zero;
            background.anchorMax=Vector2.one;
            var band=ui.Box(shop,0,0,0,98,Panel).rectTransform;
            band.name="Header Background";
            band.anchorMax=Vector2.one;
            var seam=ui.Box(shop,0,94,0,5,Gold).rectTransform;
            seam.name="Top Divider";
            seam.anchorMax=Vector2.one;
            shopBorder=ui.Box(shop,0,0,12,900,Ink).rectTransform;
            shopBorder.name="Shop Border";
            var trim=ui.Box(shopBorder,3,0,4,0,Hex("C59456")).rectTransform;
            trim.anchorMin=Vector2.zero;
            trim=ui.Box(shopBorder,7,0,2,0,Hex("805B46")).rectTransform;
            trim.anchorMin=Vector2.zero;
            shopHeader=Area(shop,"Purchase Quantity",0,0,Side,104);

            workshopSheet=Resources.Load<Texture2D>("QuarryWorkshop");
            var shopIcons=Resources.Load<Texture2D>("QuarryShop");
            // Six tools in save order, then the price stone and upgrade arrow.
            RawImage ShopIcon(Transform parent,int tile,int x,int y,int size)
            {
                var icon=ui.Art(parent,shopIcons,x,y,size,size);
                icon.uvRect=new Rect(tile/8f,0,1f/8,1);
                return icon;
            }
            for(int index=0;index<Quantities.Length;index++)
            {
                int slot=index;
                int value=Quantities[index];
                string caption=value==AutoQuantity?"自动升级":value==0?"最多":value+"x";
                var buy=quantityButtons[slot]=Button(shopHeader,31+index*160,16,152,66,Blue,() =>
                {
                    sound.Tap();
                    SelectQuantity(value);
                });
                buy.name="Quantity "+(slot+1);
                quantityLabels[slot]=ui.Label(buy.transform,caption,0,-2,152,66,value==AutoQuantity?22:25,White);
                buy.press=()=>{ pressedQuantity=slot; PaintQuantity(slot); };
                buy.release=_=>
                {
                    if(pressedQuantity!=slot) return;
                    pressedQuantity=-1;
                    if(buy && quantityLabels[slot]) PaintQuantity(slot);
                };
            }
            for (int slot=0;slot<ShopOrder.Length;slot++)
            {
                int i=ShopOrder[slot];
                var frame = ui.Box(shop,20,0,472,108,Paper);
                frame.raycastTarget = true;
                var row = rows[i] = frame.rectTransform;
                row.name="Tool "+(i+1);
                ui.Box(row,0,106,472,2,Rule);
                if(i==0) ui.Art(row,Resources.Load<Texture2D>("QuarryGesture"),2,17,72,72);
                else ShopIcon(row,i,2,17,72);
                ui.Label(row,Tools[i],80,0,113,43,27,Print,TextAnchor.MiddleLeft);
                levels[i] = ui.Label(row,"",193,6,108,34,20,Note,TextAnchor.MiddleLeft);
                increments[i] = ui.Label(row,"",80,38,220,33,22,Jade,TextAnchor.MiddleLeft);
                var hint=ui.Label(row,ToolHints[i],80,70,220,30,20,Note,TextAnchor.MiddleLeft);
                if (i==Refill)
                {
                    hint.horizontalOverflow=HorizontalWrapMode.Wrap;
                    hint.verticalOverflow=VerticalWrapMode.Truncate;
                    increments[i].horizontalOverflow=HorizontalWrapMode.Wrap;
                    increments[i].verticalOverflow=VerticalWrapMode.Truncate;
                }
                if (i==Cup) cupStatus=hint;
                levels[i].name="Level";
                increments[i].name="Upgrade Gain";
                hint.name="Effect Description";
                upgrades[i] = Button(row,304,10,168,86,Unavailable,() => Purchase(i));
                var tag = upgrades[i].transform;
                tag.name="Upgrade Button";
                arrows[i] = ShopIcon(tag,7,14,13,22);
                arrows[i].color=Gold;
                amounts[i] = ui.Label(tag,"",12,5,144,37,23,Print);
                priceIcons[i] = ShopIcon(tag,6,14,42,34);
                prices[i] = ui.Label(tag,"",48,39,111,40,22,Print);
                amounts[i].name="Available Quantity";
                prices[i].name="Price";
            }
            layerNotice=ui.Label(world,"",0,0,460,48,24,Cyan,TextAnchor.MiddleCenter);
            Pivot(layerNotice.rectTransform,.5f,.5f);
            layerNotice.name="Breakthrough Notice";
            layerNotice.enabled=false;
        }

        RectTransform navigation;
        bool navigationOpen;
        float navigationProgress;
        Text[] navigationLabels;
        RectTransform[] navigationRows;

        void MakeNavigation()
        {
            var background=ui.Box(root,0,0,88,900,Panel);
            background.raycastTarget=true;
            navigation=background.rectTransform;
            navigation.name="Navigation";
            navigation.gameObject.AddComponent<RectMask2D>();
            var edge=ui.Box(navigation,0,0,3,0,Hex("C59456")).rectTransform;
            edge.name="Navigation Border";
            edge.anchorMin=Vector2.right;
            edge.anchorMax=edge.pivot=Vector2.one;

            LoadPortraits();
            var icons=Resources.Load<Texture2D>("QuarryNavigation");
            var extraIcons=Resources.Load<Texture2D>("QuarryNavExtra");
            var rows=new System.Collections.Generic.List<RectTransform>();
            RectTransform Entry(string name,Action action,int slot,Texture2D sheet=null,int size=50)
            {
                var surface=ui.Box(navigation,8,0,-16,0,Panel);
                var atlas=sheet?sheet:icons;
                float tile=(float)atlas.height/atlas.width;
                ui.Art(surface.transform,atlas,36-size*.5f,36-size*.5f,size,size).uvRect=new Rect(slot*tile,0,tile,1);
                var row=surface.rectTransform;
                Bind(surface,action);
                row.name=name;
                rows.Add(row);
                return row;
            }

            Entry("Toggle Navigation",() =>
            {
                navigationOpen=!navigationOpen;
                sound.Tap();
            },0);
            var talent=Entry("Talent Tree",TalentsPanel,0,ui.itemIcons);
            talentButton=talent.GetComponent<QuarryButton>();
            crystalIcon=(RectTransform)talent.GetChild(0);
            Pivot(crystalIcon,.5f,.5f);
            var talentLabel=ui.Label(talent,"天赋树",78,0,150,72,25,White,TextAnchor.MiddleLeft);
            pointCount=ui.Label(talent,"",10,-6,58,18,18,Gold,TextAnchor.MiddleRight);
            OutlineText(pointCount);
            var plants=Entry("Recruitment",IndustryPanel,0,Resources.Load<Texture2D>("BandArt/RecruitIcon"),60);
            var facilityLabel=ui.Label(plants,"招募",78,0,150,72,25,White,TextAnchor.MiddleLeft);
            var rebirth=Entry("Rebirth",RebirthPanel,1,ui.itemIcons);
            var rebirthLabel=ui.Label(rebirth,"转生",78,0,150,72,24,White,TextAnchor.MiddleLeft);
            rebirthDot=ui.Box(rebirth,48,9,16,16,Hex("FF454D"),"Shadow");
            rebirthDot.raycastTarget=false;
            rebirthDot.enabled=run.RebirthGain>0;
            var musicRow=Entry("Music Box",MusicBox,4);
            var musicLabel=ui.Label(musicRow,"音乐盒",78,0,150,72,25,White,TextAnchor.MiddleLeft);
            Text Extra(string name,string title,Action click,int slot) =>
                ui.Label(Entry(name,click,slot,extraIcons),title,78,0,150,72,25,White,TextAnchor.MiddleLeft);
            var awards=Extra("Achievements","成就",()=>Goals(false),1);
            challengeLabel=Extra("Challenges","挑战",()=>Goals(true),2);
            challengeDot=ui.Box(challengeLabel.transform.parent,48,9,16,16,Hex("FF454D"),"Shadow");
            challengeDot.raycastTarget=false;
            challengeDot.enabled=(run.challenges & ~run.claimed)!=0;
            var skins=Extra("Customization","自定义",()=>Skins(),3);
            var settings=Entry("Settings",Settings,5);
            var settingsLabel=ui.Label(settings,"设置",78,0,150,72,25,White,TextAnchor.MiddleLeft);
            navigationLabels=new[]{talentLabel,facilityLabel,rebirthLabel,musicLabel,awards,challengeLabel,skins,settingsLabel};
            navigationRows=rows.ToArray();
            foreach(var row in navigationRows)
                foreach(RectTransform child in row)
                {
                    child.anchorMin=new Vector2(child.anchorMin.x,.5f);
                    child.anchorMax=new Vector2(child.anchorMax.x,.5f);
                    child.anchoredPosition+=Vector2.up*36;
                }
            SpaceNavigation();
        }

        void SpaceNavigation()
        {
            int visible=0;
            foreach(var row in navigationRows) if(row.gameObject.activeSelf) visible++;
            int index=0;
            foreach(var row in navigationRows)
            {
                if(!row.gameObject.activeSelf) continue;
                row.anchorMax=new Vector2(1,1-index/(float)visible);
                index++;
                row.anchorMin=new Vector2(0,1-index/(float)visible);
            }
        }

        float LayoutNavigation(float height,bool portrait)
        {
            float scale=portrait?1.5f:1;
            float w=Mathf.SmoothStep(88,252,navigationProgress);
            navigation.localScale=Vector3.one*scale;
            navigation.sizeDelta=new Vector2(w,height/scale);
            float alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,1,navigationProgress));
            foreach(var label in navigationLabels) label.canvasRenderer.SetAlpha(alpha);
            return w*scale;
        }

        RectTransform luckHint;
        Text luckState, afterHeader;
        readonly Text[] currentOdds=new Text[Ores.Length], nextOdds=new Text[Ores.Length], oreValues=new Text[Ores.Length];

        RectTransform unlockNotice;
        CanvasGroup unlockFade;
        RectTransform unlockedIcon;
        Text unlockedTitle, unlockedSpend;
        float unlockedAt;
        RectTransform noticeDialog;

        void MakeUnlockNotice()
        {
            unlockNotice=ui.Box(root,0,0,480,126,Gold,"Frame").rectTransform;
            unlockNotice.anchorMin=unlockNotice.anchorMax=new Vector2(.5f,1);
            unlockNotice.pivot=Vector2.one*.5f;
            unlockFade=unlockNotice.gameObject.AddComponent<CanvasGroup>();
            unlockFade.blocksRaycasts=false;
            ui.Box(unlockNotice,6,6,468,114,Panel,"Frame");
            ui.Box(unlockNotice,21,17,92,92,Ink,"Frame");
            unlockedIcon=Area(unlockNotice,"TalentIcon",27,23,80,80);
            unlockedTitle=ui.Label(unlockNotice,"",132,16,320,46,29,Gold,TextAnchor.MiddleLeft);
            ui.Item(unlockNotice,MushroomUV,128,65,40);
            unlockedSpend=ui.Label(unlockNotice,"",174,64,275,42,23,White,TextAnchor.MiddleLeft);
            unlockNotice.gameObject.SetActive(false);
        }

        void FinishUnlock(int id,int spent)
        {
            Refresh();
            saveAt=Mathf.Min(saveAt,Time.unscaledTime+1f);

            ShowUnlockNotice(id,spent);
        }

        void ShowUnlockNotice(int id,int spent)
        {
            noticeDialog=dialog;
            unlockNotice.SetAsLastSibling();
            foreach(Transform child in unlockedIcon) Destroy(child.gameObject);
            TalentIcon(unlockedIcon,id,0,0,80);
            Fit(unlockedTitle,"已解锁  "+Caption(id),29,20);
            unlockedSpend.text="消耗 "+spent+" 个灵感菇";
            unlockedAt=Time.unscaledTime;
            unlockNotice.gameObject.SetActive(true);
            AnimateUnlockNotice();
        }

        void AnimateUnlockNotice()
        {
            float age=Time.unscaledTime-unlockedAt;
            if(!ReferenceEquals(dialog,noticeDialog) || age>=2.5f) unlockNotice.gameObject.SetActive(false);
            else unlockFade.alpha=PopPose(unlockNotice,new Vector2(0,-119),age,2.5f,24,.12f);
        }

        void MakeLuckHint(Transform panel)
        {
            luckHint=Area(panel,"Ore Drop Rates",144,285,468,292);
            luckHint.localScale=Vector3.one*1.35f;
            ui.Box(luckHint,0,0,468,292,Panel,"Frame");
            ui.Label(luckHint,"大吉他",20,9,120,36,23,Gold,TextAnchor.MiddleLeft);
            luckState=ui.Label(luckHint,"",126,9,322,36,17,White,TextAnchor.MiddleRight);
            ui.Label(luckHint,"矿石",24,48,104,30,17,Pale,TextAnchor.MiddleLeft);
            ui.Label(luckHint,"当前掉率",132,48,106,30,17,Pale);
            afterHeader=ui.Label(luckHint,"升级后",240,48,112,30,17,Green);
            ui.Label(luckHint,"平均倍率",352,48,100,30,17,Gold);
            ui.Box(luckHint,16,80,436,2,Steel);
            for(int i=0;i<Ores.Length;i++)
            {
                int y=85+i*39;
                if(i%2==1) ui.Box(luckHint,12,y,444,39,Ink);
                ui.Art(luckHint,oreTiles,19,y+1,36,36).uvRect=OreTile(i);
                ui.Label(luckHint,Ores[i].name,61,y,74,39,19,OreColors[i],TextAnchor.MiddleLeft);
                currentOdds[i]=ui.Label(luckHint,"",132,y,106,39,19,White);
                nextOdds[i]=ui.Label(luckHint,"",240,y,112,39,19,Green);
                oreValues[i]=ui.Label(luckHint,"",352,y,100,39,20,Gold);
            }
            int count=run.Quantity(Luck,quantity);
            long nextLift=Overflow(Luck,run.levels[Luck]+count);
            string state=(run.GuaranteedOre?"保底 ":"")+(run.EchoReady?"回响 ":"");
            Fit(luckState,state+$"升阶 {run.LiftChance}%"+(count>0?$" → {nextLift}%":""),17,12);
            afterHeader.text=count==0?"已满级":"升 "+count+" 级后";
            for(int i=0;i<Ores.Length;i++)
            {
                double now=run.DropPercent(i), next=run.DropPercent(i,count);
                currentOdds[i].text=$"{now:0.##}%";
                nextOdds[i].text=count==0?"–":$"{next:0.##}%";
                nextOdds[i].color=next>now?Green:Pale;
                double mult=run.OreMultiplier(i), after=run.OreMultiplier(i,count);
                Fit(oreValues[i],i==4 && after!=mult?$"{mult:0.##}→{after:0.##}":$"×{mult:0.##}",20,11);
            }
        }

        RectTransform toolHint;
        Text toolTitle, toolAction, toolAfter, toolState, toolNote;
        readonly Text[,] toolCells=new Text[4,4];

        void MakeToolHint(Transform panel)
        {
            toolHint=Area(panel,"Tool Income",106,285,524,290);
            toolHint.localScale=Vector3.one*1.35f;
            ui.Box(toolHint,0,0,524,290,Panel,"Frame");
            toolTitle=ui.Label(toolHint,"",19,8,172,35,23,Gold,TextAnchor.MiddleLeft);
            toolState=ui.Label(toolHint,"",196,10,308,32,17,Pale,TextAnchor.MiddleRight);
            toolAction=ui.Label(toolHint,"",20,44,484,30,18,White,TextAnchor.MiddleLeft);
            ui.Label(toolHint,"当前",150,79,110,29,17,Pale);
            toolAfter=ui.Label(toolHint,"",265,79,120,29,17,Green);
            ui.Label(toolHint,"增减",389,79,119,29,17,Gold);
            ui.Box(toolHint,16,110,492,2,Steel);
            for(int r=0;r<4;r++)
            {
                int y=115+r*34;
                if(r==3) ui.Box(toolHint,12,y,500,34,Ink);
                toolCells[r,0]=ui.Label(toolHint,"",20,y,128,34,17,r==3?Gold:Pale,TextAnchor.MiddleLeft);
                for(int c=1;c<=3;c++)
                    toolCells[r,c]=ui.Label(toolHint,"",149+(c-1)*121,y,114,34,18,c==1?White:c==2?Green:Gold);
            }
            toolNote=ui.Label(toolHint,"",20,254,484,29,16,Pale,TextAnchor.MiddleLeft);
        }

        (double mean,double stored,double special) ToolHit(int id,int extra,float elapsed)
        {
            var sample=run.PreviewTool(id,extra);
            int remaining=region==0 && oreLeft!=0 ? oreLeft : (1<<VeinCount)-1;
            int mask=sample.Chain(sample.NextEffects(sample.combo==4));
            int hits=Footprint(ClosestVein(KeyStrike,remaining),5,3,mask,remaining);
            return sample.PreviewHit(id,elapsed,sample.combo==4 || hits==remaining,MiningQuality(hits));
        }

        void UpdateToolHint(int id)
        {
            int count=run.Quantity(id,quantity);
            float elapsed=region!=0 || lastTap<0 ? 1 : Mathf.Max(.01f,clock-lastReward);
            var a=ToolHit(id,0,elapsed);
            var b=count==0?a:ToolHit(id,count,elapsed);
            toolTitle.text=Tools[id];
            toolAfter.text=count==0?"已满级":"升 "+Number(count)+" 级后";
            toolState.text="已计入天赋"+(run.frenzy>0?"  ·  狂热":"")+(run.GuaranteedOre?"  ·  保底":"")+(run.EchoReady?"  ·  回响":"");
            string action=id switch
            {
                0=>$"每配石 {run.Interval} 次重击一次。串力越大，其他工具也能多挖石头。",
                Handle=>"前 16 级每级快 10%，之后提高配石收益。每秒最多配 12 次。",
                Refill=>"每级每层多得 1% 石头，从第 1 层算起。",
                Brain=>"前 15 级每级加 3%，之后每级加 2%。每满 100% 多拿一倍。",
                _=>"前 10 级每级提前 5 次保底，之后每级加 2% 多拿菇概率。"
            };
            Fit(toolAction,action,18,14);
            void Row(int r,string name,double before,double after,string unit="",bool stones=false)
            {
                string Format(double value) => (value<10000?value.ToString("0.##"):stones ? run.StoneNumber(value) : Number(value))+unit;
                toolCells[r,0].text=name;
                Fit(toolCells[r,1],Format(before),18,12);
                Fit(toolCells[r,2],count==0?"–":Format(after),18,12);
                double delta=Math.Round(after-before,2);
                Fit(toolCells[r,3],count==0?"–":(delta>0?"+":delta<0?"-":"")+Format(Math.Abs(delta)),18,12);
            }
            var next=run.PreviewTool(id,count);
            switch(id)
            {
                case Refill:
                    Row(0,"本层加成",run.RefillBonus,next.RefillBonus,"%");
                    Row(1,"每层增加",run.RefillPerLayer,next.RefillPerLayer,"%");
                    Row(2,"满载产量",a.special,b.special,stones:true);
                    break;
                case Brain:
                    Row(0,"暴击概率",run.BrainChance,next.BrainChance,"%");
                    Row(1,"平均倍率",1+run.BrainChance*.01,1+next.BrainChance*.01,"倍");
                    Row(2,"整排可得",a.special,b.special,stones:true);
                    break;
                case Cup:
                    Row(0,"灵感菇保底",CrystalLimit(run.levels[Cup]),CrystalLimit(next.levels[Cup]),"次");
                    Row(1,"多拿菇概率",run.CupChance,next.CupChance,"%");
                    Row(2,"储备产量",a.stored,b.stored,stones:true);
                    break;
                default:
                    Row(0,id==Handle?"速度":"串力",run.Stat(id),next.Stat(id),id==Handle?"%":"");
                    Row(1,"每秒次数上限",run.TapRate(),next.TapRate());
                    Row(2,id==Handle?"最快间隔":"重击可得",id==Handle?1000/run.TapRate():a.special,id==Handle?1000/next.TapRate():b.special,id==Handle?"ms":"",stones:id!=Handle);
                    break;
            }
            Row(3,"下次平均可得",Math.Round(a.mean),Math.Round(b.mean),stones:true);
            Fit(toolNote,id==Brain ? "例：151% 必得 2 倍，另有 51% 机会拿 3 倍。" : id==Cup ? $"最多还需 {run.UntilCrystal} 次。每满 100% 多拿 1 个，不足部分按概率算。" : id==Refill ? "前 12 级提高每层加成。通常每 4 次配石另有满载奖励。" : "串力越大，再升级时多得的石头越少。平均数已算上不同矿石的差别。",16,13);
        }

        void RefreshShop(bool previewOnly=false)
        {
            shopDirty=false;
            shopAt=clock+.2f;
            if(!previewOnly)
            {
                LayoutQuantities();
                for(int i=0;i<Quantities.Length;i++) PaintQuantity(i);
            }
            for (int i=0;i<Tools.Length;i++)
            {
                int count = run.Quantity(i,quantity);
                double cost = run.Cost(i,count);
                bool max=count==0;
                bool can = !max && !Practice && run.CanPay(cost);
                if (previewOnly && i!=Handle && i!=Luck && previewCount[i]==count && affordable[i]==can)
                    continue;
                previewCount[i]=count;
                affordable[i]=can;
                Fit(levels[i],Number(run.levels[i])+" 级",20,15);
                bool overflow=Overflow(i,run.levels[i]+count)>0;
                string Value(int n) => i switch
                {
                    Refill=>BaseLevel(i,run.levels[i]+n)+"%",
                    Brain=>BrainPercent(run.levels[i]+n)+"%",
                    Cup or Luck when overflow=>Overflow(i,run.levels[i]+n)+"%",
                    Cup=>CrystalLimit(run.levels[i]+n)+"次",
                    Luck=>BaseLevel(i,run.levels[i]+n)+"%",
                    Handle=>run.Speed(0,n).ToString("0.##")+"%",
                    _=>Number(run.Stat(0,n))
                };
                string stat=i switch {Refill=>"每层 +",Brain=>"暴击 ",
                    Cup=>overflow?"多拿菇 ":"保底 ",
                    Luck=>overflow?"升阶 ":"稀有 +",Handle=>"速度 ",_=>"串力 "};
                string gain=stat+Value(0);
                double mastery=Mastery(i,run.levels[i]);
                double nextMastery=Mastery(i,run.levels[i]+count);
                if(nextMastery>0)
                {
                    if(mastery==0) gain=stat+Value(count)+$" · 配石 +{nextMastery:0.##}%";
                    else if(nextMastery-mastery<.001 && !max) gain=$"配石 +{mastery:0.##}% · +{nextMastery-mastery:0.#E+0}%";
                    else gain=$"配石 +{mastery:0.###}% → +{nextMastery:0.###}%";
                }
                else if(!max) gain+=i==0 && Value(count)==Value(0) ? " +"+Number(run.Stat(0,count)-run.Stat(0)) : " → "+Value(count);
                Fit(increments[i],gain,22,15);
                upgrades[i].Paint(can ? Upgrade : Unavailable);
                arrows[i].enabled = can;
                priceIcons[i].enabled = prices[i].enabled = !max;
                var status=amounts[i];
                status.rectTransform.anchoredPosition=new Vector2(can?38:12,max?-22:-5);
                status.rectTransform.sizeDelta=new Vector2(can?120:144,37);
                status.color = can ? White : max || Practice ? Print : Shortfall;
                if (max || Practice) Fit(status,max?"已满级":"试玩中",21,16);
                else if (can) Fit(status,"可升 "+Number(count)+" 级",23,15);
                else Fit(status,"升级费用",21,15);
                if (!max) Fit(prices[i],run.StoneNumber(cost),22,15);
                prices[i].color = can ? White : Hex("51534E");
            }
            RefreshCrystals();
        }

        void RefreshCrystals()
        {
            int count=run.Crystals;
            Fit(pointCount,Number(count),18,12);
        }

        void CollectCrystal(Vector2 pos)
        {
            // Resolve already credited this drop. Flying and landing are visual only.
            RefreshCrystals();
            saveAt=Mathf.Min(saveAt,Time.unscaledTime+1f);
            FlyCrystal(pos);
            sound.Star();
        }

        void LandCrystal()
        {
            crystalAt=Time.unscaledTime;
            AnimateCrystal();
            sound.Star(true);
        }

        void AnimateCrystal()
        {
            float t=Time.unscaledTime-crystalAt;
            float bump=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.28f));
            crystalIcon.localScale=Vector3.one*(1+.12f*bump);
            pointCount.canvasRenderer.SetColor(Color.Lerp(Color.white,Gold,bump));
            if (t>=.28f) crystalAt=-1;
        }

        void Purchase(int i)
        {
            if (Practice) { Toast("回到已解锁的矿区才能买"); return; }
            var amount = run.Quantity(i,quantity);
            if(amount==0) return;
            if (run.Buy(i,quantity))
            {
                Save();
                sound.Buy();
                Toast(Tools[i] + "  +" + Number(amount) + " 级");
                Refresh();
            }
            else { sound.Tap(); Toast("还差 " + run.StoneNumber(run.Cost(i,amount)-run.stones) + " 块石头"); }
        }

        float ListOffset()
        {
            var scroll=dialog ? dialog.GetComponentInChildren<ScrollRect>() : null;
            return scroll ? scroll.content.anchoredPosition.y : 0;
        }

        RectTransform PanelList(Transform parent,string name,int x,int y,int w,int height,int contentHeight,
            float offset=0,int railWidth=36)
        {
            // Even a list that fits needs a drag target to cancel button taps on swipes.
            bool overflow=contentHeight>height;
            var view=ui.Box(parent,x,y,w,height,overflow?Ink:Clear);
            view.raycastTarget=true;
            view.gameObject.AddComponent<RectMask2D>();
            var scroll=view.gameObject.AddComponent<QuarryListScroll>();
            scroll.viewport=view.rectTransform;
            scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity=70;
            view.gameObject.AddComponent<QuarryListWheel>();
            offset=Mathf.Clamp(offset,0,Mathf.Max(0,contentHeight-height));
            scroll.content=Area(view.transform,name,0,-offset,w,Mathf.Max(height,contentHeight));
            if(!overflow) return scroll.content;

            var rail=ui.Box(parent,x+w+6-railWidth/2,y,railWidth,height,Clear);
            rail.raycastTarget=true;
            rail.gameObject.AddComponent<QuarryListWheel>().forwardTo=scroll;
            ui.Box(rail.transform,railWidth/2-2,0,4,height,Ink);
            var thumb=Area(rail.transform,"Handle",0,0,0,0);
            var stripe=ui.Box(thumb,0,0,8,0,Cyan).rectTransform;
            stripe.anchorMin=new Vector2(.5f,0);
            stripe.anchorMax=new Vector2(.5f,1);
            stripe.pivot=new Vector2(.5f,1);
            var bar=rail.gameObject.AddComponent<Scrollbar>();
            bar.navigation=new Navigation { mode=Navigation.Mode.None };
            bar.transition=Selectable.Transition.None;
            bar.handleRect=thumb;
            bar.direction=Scrollbar.Direction.BottomToTop;
            bar.SetValueWithoutNotify(1-offset/(contentHeight-height));
            scroll.verticalScrollbar=bar;
            scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll.content;
        }

        RectTransform Open(string title,float w,float h,bool playTap=true)
        {
            miningHold=null;
            pendingTap=null;
            var previous = dialog;
            dialog = Area(root,"Modal",0,0,0,0);
            dialog.anchorMin=dialog.anchorMax=Vector2.one*.5f;
            // Keep the pressed target alive when a live panel refreshes before pointer-up.
            if (previous && previous.name=="Modal")
                previous.GetChild(0).SetParent(dialog,false);
            else
            {
                var shade = ui.Box(dialog,-5000,-5000,10000,10000,Hex("091328B8"));
                shade.raycastTarget = true;
                var dismiss = shade.gameObject.AddComponent<UnityEngine.UI.Button>();
                dismiss.transition = Selectable.Transition.None;
                dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
                dismiss.onClick.AddListener(Close);
            }
            if (previous) { previous.gameObject.SetActive(false); Destroy(previous.gameObject); }

            var frame = ui.Box(dialog,-w/2,-h/2,w,h,Panel,"Frame");
            frame.raycastTarget = true;
            var panel = frame.rectTransform;
            ui.Label(panel,title,0,16,w,52,32,Gold);
            var close = Button(panel,w-68,18,47,47,Blue,Close);
            ui.Label(close.transform,"×",0,-3,47,47,31,White);
            Layout();
            if(playTap) sound.Slide();
            return panel;
        }

        void Close()
        {
            sound.Slide();
            if (dialog) Destroy(dialog.gameObject);
            dialog = null;
            Save();
            Refresh();
        }

        void ActionButton(Transform panel,string label,float x,float y,float w,Action callback,bool main=false)
        {
            var b = Button(panel,x,y,w,60,main ? Gold : Blue,callback);
            ui.Label(b.transform,label,0,0,w,55,22,main ? Brown : White);
        }

        RectTransform rebirthDialog, confirmRebirthDialog;
        string RebirthPreview()
        {
            long gain=run.DepthGain(run.cleared);
            return $"本轮已过 {run.cleared} 层   深挖永久倍率  ×{1+.01*run.depthPercent:0.##} → ×{1+.01*(run.depthPercent+gain):0.##}";
        }

        void RebirthPanel()
        {
            bool refresh=dialog && dialog==rebirthDialog;
            float offset=refresh ? ListOffset() : 0;
            var panel=Open("转生",740,880,!refresh);
            rebirthDialog=dialog;
            Fit(ui.Label(panel,"",28,76,684,42,25,White),$"石头永久增产：{run.GlobalBonus}% → {run.Rebirth().GlobalBonus}%",25,18);
            Fit(ui.Label(panel,"",24,119,692,42,23,Green),RebirthPreview(),23,16);
            Fit(ui.Label(panel,"",24,161,692,36,20,Pale),
                run.rebirths==0 ? "首次转生送 5%。从第 7 层起，每层再加 1%，每 6 层提高一档。" :
                "只过 6 层仅得冰冰冰。第 7～12 层每层加 1%，第 13～18 层每层加 2%，以此类推。",20,15);
            var wallet=ui.Box(panel,28,212,684,104,Ink,"Frame").transform;
            ui.Item(wallet,IceUV,22,26,48);
            Fit(ui.Label(wallet,"",86,4,280,52,30,Cyan,TextAnchor.MiddleLeft),"冰冰冰  "+Number(run.souls),30,18);
            Fit(ui.Label(wallet,"",368,4,292,52,27,Green,TextAnchor.MiddleRight),"转生可得 "+Number(run.RebirthGain)+" 个",27,18);
            int milestone=(run.cleared/6+1)*6;
            Fit(ui.Label(wallet,"",12,52,660,40,22,Pale),
                $"深挖加成：现在转生 +{run.DepthGain(run.cleared)}%   过完第 {milestone} 层转生 +{run.DepthGain(milestone)}%",22,16);
            string[] effects={"每级多得 10% 石头","每级开局多 2 个灵感菇","每级升级工具少花 4% 石头",$"离线收益：平时的 {run.OfflinePercent:0.##}%"};
            var globalIcons=Resources.Load<Texture2D>("QuarryGlobal");
            var globalList=PanelList(panel,"GlobalTalents",28,332,684,410,GlobalTalents.Length*104-6,offset);
            for(int i=0;i<GlobalTalents.Length;i++)
            {
                int id=i, rank=run.globalRanks[id];
                var row=ui.Box(globalList,0,i*104,684,98,Paper,"Frame").transform;
                if(id==1) ui.Item(row,MushroomUV,14,12,74);
                else if(id==2) WorkshopIcon(row,12,14,12,74);
                else ui.Art(row,globalIcons,14,12,74,74).uvRect=new Rect(id==0?0f:.5f,0,.5f,1);
                ui.Label(row,GlobalTalents[id]+"   "+rank+" / "+GlobalCap,102,6,365,44,27,Print,TextAnchor.MiddleLeft);
                ui.Label(row,effects[id],102,46,385,43,21,Note,TextAnchor.MiddleLeft);
                if(rank==GlobalCap || rank>=run.souls)
                    ui.Label(row,rank==GlobalCap?"已满级":"需 "+(rank+1)+" 个",486,14,184,70,24,rank==GlobalCap?Jade:Shortfall);
                else
                    ActionButton(row,"升级 · "+(rank+1)+" 个",486,18,182,()=>
                    {
                        if(!run.LearnGlobal(id)) return;
                        sound.Tap();
                        Save();
                        Refresh();
                        RebirthPanel();
                    },true);
            }
            ui.Label(panel,"从第 1 层重来，保留所有天赋等级和乐队成员招募次数。",0,748,740,42,22,Pale);
            if(run.RebirthGain>0)
                ActionButton(panel,"转生",36,796,668,ConfirmRebirth,true);
            else ui.Label(panel,"过完第 6 层就能转生",36,796,668,68,25,Gold);
        }

        void ConfirmRebirth()
        {
            var panel=Open("确认转生？",880,764,!dialog || dialog!=confirmRebirthDialog);
            confirmRebirthDialog=dialog;
            var preview=run.Rebirth();
            var reward=ui.Box(panel,28,80,824,132,Ink,"Frame").transform;
            ui.Item(reward,IceUV,20,14,48);
            Fit(ui.Label(reward,"",80,0,288,76,27,Cyan,TextAnchor.MiddleLeft),
                "冰冰冰  +"+Number(run.RebirthGain),27,18);
            Fit(ui.Label(reward,"",368,0,432,76,24,Gold,TextAnchor.MiddleRight),
                $"永久增产  {run.GlobalBonus}% → {preview.GlobalBonus}%",24,17);

            Fit(ui.Label(reward,"",16,74,792,44,24,Green),RebirthPreview(),24,16);

            void Column(int x,string title,Color accent,params string[] rows)
            {
                var box=ui.Box(panel,x,230,404,370,Ink,"Frame").transform;
                ui.Label(box,title,0,8,404,52,28,accent);
                ui.Box(box,20,64,364,2,Blue);
                var list=PanelList(box,"Changes",20,76,370,281,rows.Length*47-1,railWidth:16);
                for(int i=0;i<rows.Length;i++)
                {
                    int y=i*47;
                    ui.Box(list,0,y+19,8,8,accent);
                    Fit(ui.Label(list,"",20,y,350,46,22,i==0?accent:White,TextAnchor.MiddleLeft),rows[i],22,17);
                }
            }
            Column(28,"本次重置",Hex("FFAB91"),
                "回到第 1 层，矿区重新解锁",
                "石头余额与本轮产量",
                "所有工具等级",
                "剩余灵感菇",
                "灵感菇掉落保底进度",
                "充能、连击、狂热与储备");
            Column(448,"永久保留",Green,
                "乐队成员及各自的招募次数",
                "所有天赋等级（含全局天赋）",
                "冰冰冰、转生次数与永久增产",
                "成就、挑战与领奖记录",
                "最高层数与累计配石次数",
                "自动化开关、音效与天赋树视角");
            Fit(ui.Label(panel,"",28,606,824,54,23,Green),
                $"保留 {run.TalentRanks} 级天赋，成员无需重新招募。开局灵感菇：{preview.Crystals} 个",23,18);
            ActionButton(panel,"返回",28,676,404,RebirthPanel);
            ActionButton(panel,"确认转生",448,676,404,()=>
            {
                var next=run.Rebirth();
                if(ReferenceEquals(next,run)) return;
                StartRun(next);
                sound.Claim();
                Save();
                RebirthPanel();
            },true);
        }

        GameObject autoMark;

        void ToggleAutoMine()
        {
            run.autoMine=!run.autoMine;
            if (autoMark) autoMark.SetActive(run.autoMine);
            else if (!dialog) Toast(run.autoMine ? "自动配石已开启" : "自动配石已关闭");
            sound.Toggle();
            Save();
        }

        const string OrientationKey="Quarry.ScreenOrientation";
        static bool MobileScreen => Application.platform==RuntimePlatform.Android ||
                                    Application.platform==RuntimePlatform.IPhonePlayer;

        static ScreenOrientation SavedOrientation =>
            (ScreenOrientation)PlayerPrefs.GetInt(OrientationKey,(int)ScreenOrientation.AutoRotation);

        void OrientationButtons(Transform panel)
        {
            var modes=new[] { ScreenOrientation.Portrait, ScreenOrientation.PortraitUpsideDown,
                ScreenOrientation.LandscapeLeft, ScreenOrientation.LandscapeRight, ScreenOrientation.AutoRotation };
            var names=new[] { "正竖屏", "反竖屏", "左横屏", "右横屏", "自动旋转" };
            var labels=new Text[modes.Length];

            void ShowMode(ScreenOrientation mode)
            {
                for(int i=0;i<modes.Length;i++)
                    labels[i].color=modes[i]==mode ? Gold : White;
            }

            void SetMode(ScreenOrientation mode)
            {
                Screen.orientation=mode;
                PlayerPrefs.SetInt(OrientationKey,(int)mode);
                PlayerPrefs.Save();
                ShowMode(mode);
            }

            for(int i=0;i<modes.Length;i++)
            {
                var mode=modes[i];
                var button=Button(panel,34+i*120,377,112,58,Blue,()=>SetMode(mode));
                labels[i]=ui.Label(button.transform,names[i],0,0,112,58,24,White);
            }
            ShowMode(SavedOrientation);
        }

        void Settings()
        {
            int bottom=MobileScreen ? 447 : 377;
            var panel = Open("设置",660,bottom+83);
            var toggle = Button(panel,100,90,460,58,Blue,null);
            ui.Box(toggle.transform,20,11,36,36,White);
            ui.Box(toggle.transform,23,14,30,30,Ink);
            var mark=ui.Box(toggle.transform,20,11,36,36,Cyan);
            ui.Box(mark.transform,8,14,14,6,Ink).rectTransform.localRotation=Quaternion.Euler(0,0,-45);
            ui.Box(mark.transform,10,24,24,6,Ink).rectTransform.localRotation=Quaternion.Euler(0,0,48);
            autoMark=mark.gameObject;
            autoMark.SetActive(run.autoMine);
            toggle.click=ToggleAutoMine;
            ui.Label(toggle.transform,"自动配石(W)",64,0,332,58,24,White);
            var units=Button(panel,100,159,460,58,Blue,null);
            string UnitText() => run.scientificStones ? "石头单位：科学计数（1e8）" : "石头单位：常用（1亿）";
            var unitLabel=ui.Label(units.transform,UnitText(),0,0,460,58,24,White);
            units.click=()=>{
                run.scientificStones=!run.scientificStones;
                unitLabel.text=UnitText();
                Refresh();
                Save();
            };
            VolumeBar(panel,229,true);
            VolumeBar(panel,299,false);
            if(MobileScreen) OrientationButtons(panel);
            ActionButton(panel,"重新开始",44,bottom,274,ConfirmRestart);
#if UNITY_WEBGL && !UNITY_EDITOR
            ActionButton(panel,"保存并返回",342,bottom,274,Close);
#else
            ActionButton(panel,"保存并退出",342,bottom,274,Quit);
#endif
        }

        void ConfirmRestart()
        {
            var panel = Open("清空全部存档？",660,196);
            ui.Label(panel,"所有进度都会清空，转生奖励\n和已学的天赋也会消失。",22,90,380,64,21,White);
            ActionButton(panel,"确认重开",418,92,208,Restart,true);
        }

        void Restart()
        {
            StartRun(new QuarryRun { autoMine=run.autoMine, scientificStones=run.scientificStones });
        }

        void StartRun(QuarryRun next)
        {
            recruitBatch=1;
            incomeWindow.Clear();
            if(next.rebirths==0) ResetNotices();
            run=next;
            nextAuto=clock;
            ramQueued=sprayPending=false;
            EnterZone(0);
            toastUntil = 0;
            layerNotice.enabled=false;
            crystalAt=-1;
            unlockNotice.gameObject.SetActive(false);
            ClearFlights();
            pointCount.canvasRenderer.SetColor(Color.white);
            crystalIcon.localScale=Vector3.one;
            quantity = run.autoUpgrade?1:0;
            swing = 0;
            EndImpact();
            Array.Clear(lives,0,lives.Length);
            Array.Clear(arrival,0,arrival.Length);
            chips.Clear();
            loot.Clear();
            Close();
        }

        void Quit()
        {
            Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
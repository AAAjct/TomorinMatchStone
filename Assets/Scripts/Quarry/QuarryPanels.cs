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
        readonly QuarryButton[] rows = new QuarryButton[Tools.Length];
        readonly Image[] coins = new Image[Tools.Length], arrows = new Image[Tools.Length];
        readonly RawImage[] priceIcons = new RawImage[Tools.Length];
        readonly bool[] affordable = new bool[Tools.Length];
        readonly Text[] toolTips = new Text[Tools.Length], amounts = new Text[Tools.Length];
        static readonly int[] GearBranches = { 0,3,1,2,4 };
        static readonly string[] YieldLabels = { "每镐", "每格", "每镐加", "每镐存" };
        static readonly Color Paper = Hex("F6E9CB"), Print = Hex("42352F"), Note = Hex("57483C"),
            Jade = Hex("195541"), Rule = Hex("D7BC93"), Upgrade = Hex("13754E"),
            Unavailable = Hex("D6D4CA"), Shortfall = Hex("873B26");
        static readonly int[] ShopOrder = { 0,Handle,Luck,1,2,3 };
        readonly int[] previewCount = new int[Tools.Length];
        RawImage luckIcon;
        Text bulk, crystalBonus;
        RectTransform crystalIcon;
        float crystalAt;
        int crystalBurst;
        RectTransform dialog;
        QuarryButton talentButton;
        Image talentDot;
        RectTransform pinCard;
        Text pinName, pinState, pinCrystals, pinLayer;

        QuarryButton Button(Transform parent,float x,float y,float w,float h,Color tint,Action click)
        {
            return Bind(ui.Box(parent,x,y,w,h,tint,"Frame"),click);
        }

        RectTransform shopHeader, shopBorder;

        float LayoutShop(int columns,float height)
        {
            bool stacked=columns>1;
            float w=stacked?columns*486+14:Side;
            float scale=stacked?width/w:1;
            float h=stacked?112+112*(ShopOrder.Length/columns):height;
            float top=stacked?height-h*scale:0;
            shop.localScale=Vector3.one*scale;
            shop.anchoredPosition=new Vector2(stacked?0:width-Side,-top);
            shop.sizeDelta=new Vector2(w,h);
            shopHeader.anchoredPosition=new Vector2(stacked?(w-986)*.5f:0,0);
            shopBorder.localRotation=Quaternion.Euler(0,0,stacked?90:0);
            shopBorder.sizeDelta=new Vector2(12,stacked?w:h);
            for(int slot=0;slot<=ShopOrder.Length;slot++)
            {
                bool talent=slot==ShopOrder.Length;
                var button=talent?talentButton:rows[ShopOrder[slot]];
                var rt=(RectTransform)button.transform;
                // In a grid the talent button shares the header, leaving six equal tool cells.
                if(stacked && talent)
                {
                    rt.anchoredPosition=new Vector2((w-986)*.5f+510,-4);
                    continue;
                }
                float y=stacked?112+slot/columns*112:104+slot*(h-230)/ShopOrder.Length;
                rt.anchoredPosition=new Vector2(stacked?14+slot%columns*486:31,-y);
            }
            var lucky=(RectTransform)rows[Luck].transform;
            // A root sibling keeps crystal flights behind the text without an extra raycaster.
            luckHint.localScale=shop.localScale;
            luckHint.anchoredPosition=shop.anchoredPosition+scale*(stacked
                ? new Vector2(Mathf.Min(lucky.anchoredPosition.x,w-luckHint.rect.width-10),luckHint.rect.height+10)
                : new Vector2(-luckHint.rect.width-10,lucky.anchoredPosition.y-74));
            toolStacked=stacked;
            if (hoverTool>=0) PlaceToolHint();
            return stacked?top:height;
        }

        RectTransform talentContent;
        void MakeShop()
        {
            shop = Area(root,"Workshop",0,0,Side,900);
            // Do not rebuild the store rows with every flying chip.
            var shopCanvas=shop.gameObject.AddComponent<Canvas>();
            shopCanvas.overridePixelPerfect=true;
            shopCanvas.pixelPerfect=true;
            shop.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var background=ui.Box(shop,0,0,0,0,Paper).rectTransform;
            background.anchorMin=Vector2.zero;
            background.anchorMax=Vector2.one;
            var band=ui.Box(shop,0,0,0,98,Panel).rectTransform;
            band.anchorMax=Vector2.one;
            var seam=ui.Box(shop,0,94,0,5,Gold).rectTransform;
            seam.anchorMax=Vector2.one;
            shopBorder=ui.Box(shop,0,0,12,900,Ink).rectTransform;
            var trim=ui.Box(shopBorder,3,0,4,0,Hex("C59456")).rectTransform;
            trim.anchorMin=Vector2.zero;
            trim=ui.Box(shopBorder,7,0,2,0,Hex("805B46")).rectTransform;
            trim.anchorMin=Vector2.zero;
            shopHeader=Area(shop,"Workshop header",0,0,Side,104);

            ui.Icon(shopHeader,0,28,24,53,true);
            ui.Icon(shopHeader,0,28,24,53);
            ui.Label(shopHeader,"采石工坊",90,15,150,69,34,White,TextAnchor.MiddleLeft,emphasis:true);
            var buy = Button(shopHeader,366,24,140,54,Blue,() =>
            {
                quantity = quantity == 0 ? 1 : quantity == 1 ? 10 : 0;
                sound.Tap();
                Refresh();
            });
            bulk = ui.Label(buy.transform,"",0,-2,140,54,23,Gold);
            var guide=Button(shopHeader,257,24,99,54,Blue,Guide);
            ui.Label(guide.transform,"说明",0,-2,99,54,23,White);
            for (int slot=0;slot<ShopOrder.Length;slot++)
            {
                int i=ShopOrder[slot];
                rows[i] = Bind(ui.Box(shop,20,0,472,108,Paper),() => Purchase(i));
                var row = rows[i].transform;
                ui.Box(row,0,106,472,2,Rule);
                if (i==Handle)
                {
                    ui.Icon(row,0,0,16,76,true).color=Hex("9DC5FF");
                    ui.Box(row,49,18,17,17,Hex("CE7C28"),"Star");
                }
                else if(i==Luck)
                {
                    luckIcon=ui.Art(row,items,4,18,70,70);
                    luckIcon.uvRect=OreTile(1);
                    ui.Box(row,52,13,20,20,Gold,"Star");
                }
                else ui.Icon(row,i,0,16,76);
                ui.Label(row,Tools[i],80,0,113,43,27,Print,TextAnchor.MiddleLeft,emphasis:true);
                levels[i] = ui.Label(row,"",193,6,108,34,20,Note,TextAnchor.MiddleLeft);
                levels[i].font=ui.Medium;
                increments[i] = ui.Label(row,"",80,38,220,33,22,Jade,TextAnchor.MiddleLeft);
                toolTips[i]=ui.Label(row,"",80,70,220,30,20,Note,TextAnchor.MiddleLeft);
                toolTips[i].font=ui.Medium;
                coins[i] = ui.Box(row,304,10,168,86,Unavailable,"Frame");
                var tag = coins[i].transform;
                arrows[i] = ui.Box(tag,14,13,22,22,Gold,"Upgrade");
                amounts[i] = ui.Label(tag,"",12,5,144,37,23,Print,emphasis:true);
                priceIcons[i] = ui.Icon(tag,5,14,42,34);
                prices[i] = ui.Label(tag,"",48,39,111,40,22,Print);
            }
            // One non-interactive tag, positioned below the winning tool icon.
            bestTool=-1;
            bestTag=ui.Box(shop,0,0,70,28,Upgrade).rectTransform;
            ui.Label(bestTag,"推荐",0,-1,70,28,19,White);
            bestTag.gameObject.SetActive(false);
            talentButton = Button(shop,31,0,472,102,Panel,()=>
            {
                pinCard.gameObject.SetActive(false);
                TalentsPanel();
            });
            talentButton.rightClick=()=>
            {
                int target=pinned;
                if(dialog || target<0 || !TryBuyPinned(out int spent)) return;
                FinishUnlock(target,spent);
            };
            talentContent=Area(talentButton.transform,"Talent entry",0,0,472,102);
            talentDot=ui.Box(talentButton.transform,441,7,24,24,Ink,"Shadow");
            ui.Box(talentDot.transform,3,3,18,18,Hex("FF414D"),"Shadow");
            talentDot.gameObject.SetActive(false);
            crystalIcon=ui.Icon(talentContent,4,14,5,86).rectTransform;
            Pivot(crystalIcon,.5f,.5f);
            crystalBonus=ui.Label(talentContent,"",209,26,96,46,18,Gold);
            Pivot(crystalBonus.rectTransform,.5f,.5f);
            crystalBonus.enabled=false;
            ui.Label(talentContent,"天赋树",107,24,100,48,30,White,TextAnchor.MiddleLeft,emphasis:true);
            pointCount = ui.Label(talentContent,"",308,25,137,48,20,White,TextAnchor.MiddleRight);
            // The card follows both shop layouts and never intercepts pointer events.
            pinCard=ui.Box(talentButton.transform,26,-148,420,138,Panel,"Frame").rectTransform;
            ui.Box(pinCard,12,12,5,114,Gold);
            pinName=ui.Label(pinCard,"",32,10,210,36,24,White,TextAnchor.MiddleLeft);
            pinState=ui.Label(pinCard,"",242,12,154,32,18,Cyan,TextAnchor.MiddleRight);
            ui.Box(pinCard,32,51,364,2,Steel);
            pinCrystals=ui.Label(pinCard,"",32,58,364,32,20,Gold,TextAnchor.MiddleLeft);
            pinLayer=ui.Label(pinCard,"",32,91,364,32,20,Gold,TextAnchor.MiddleLeft);
            pinCard.gameObject.SetActive(false);
            talentButton.hover=over=>
            {
                pinCard.gameObject.SetActive(over && pinned>=0 && !dialog);
                if(pinCard.gameObject.activeSelf) RefreshCrystals();
            };
            layerNotice=ui.Label(world,"",0,0,460,48,24,Cyan,TextAnchor.MiddleCenter,2);
            Pivot(layerNotice.rectTransform,.5f,.5f);
            layerNotice.enabled=false;
        }

        RectTransform luckHint;
        Text luckState, afterHeader;
        readonly Text[] currentOdds=new Text[Ores.Length], nextOdds=new Text[Ores.Length], oreValues=new Text[Ores.Length];
        (int fortune,int count,bool pity,bool echo) lastHint;

        RectTransform unlockNotice;
        CanvasGroup unlockFade;
        RawImage unlockedIcon;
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
            unlockedIcon=ui.Art(unlockNotice,items,27,23,80,80);
            unlockedTitle=ui.Label(unlockNotice,"",132,16,320,46,29,Gold,TextAnchor.MiddleLeft);
            ui.Icon(unlockNotice,4,128,65,40);
            unlockedSpend=ui.Label(unlockNotice,"",174,64,275,42,23,White,TextAnchor.MiddleLeft);
            unlockNotice.gameObject.SetActive(false);
        }

        void FinishUnlock(int id,int spent)
        {
            if(pinned>=0 && run.ranks[pinned]>0) pinned=-1;
            BuildRoute(pinned);
            Refresh();
            saveAt=Mathf.Min(saveAt,Time.unscaledTime+1f);

            LoadTalentSheets();
            noticeDialog=dialog;
            unlockNotice.SetAsLastSibling();
            unlockedIcon.texture=TalentTexture(id);
            unlockedIcon.uvRect=TalentUV(id);
            Fit(unlockedTitle,"已解锁  "+Talents[id],29,20);
            unlockedSpend.text="消耗 "+spent+" 颗星晶";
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

        void MakeLuckHint()
        {
            // Non-interactive graphics only: the pointer stays on the actual upgrade row.
            luckHint=Area(root,"Luck tooltip",0,0,468,292);
            ui.Box(luckHint,0,0,468,292,Panel,"Frame");
            ui.Label(luckHint,"幸运值",20,9,120,36,23,Gold,TextAnchor.MiddleLeft);
            luckState=ui.Label(luckHint,"",126,9,322,36,17,White,TextAnchor.MiddleRight);
            ui.Label(luckHint,"矿石",24,48,104,30,17,Pale,TextAnchor.MiddleLeft);
            ui.Label(luckHint,"当前掉率",132,48,106,30,17,Pale);
            afterHeader=ui.Label(luckHint,"升级后",240,48,112,30,17,Green);
            ui.Label(luckHint,"收益倍率",352,48,100,30,17,Gold);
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
            luckHint.gameObject.SetActive(false);
            rows[Luck].hover=over=>
            {
                luckHint.gameObject.SetActive(over && !dialog);
                if (over && !dialog) UpdateLuckHint(true);
            };
        }

        void UpdateLuckHint(bool force=false)
        {
            if (dialog || !rows[Luck].isActiveAndEnabled)
            {
                luckHint.gameObject.SetActive(false);
                return;
            }
            int count=run.Quantity(Luck,quantity);
            var state=(run.Fortune(),count,run.GuaranteedOre,run.EchoReady);
            if (!force && state==lastHint) return;
            lastHint=state;
            luckState.text="已计入天赋"+(run.GuaranteedOre?"  ·  保底":"")+(run.EchoReady?"  ·  回响 ×2":"");
            afterHeader.text=count==0?"已满级":"升 "+count+" 级后";
            for(int i=0;i<Ores.Length;i++)
            {
                double now=run.DropPercent(i), next=run.DropPercent(i,count);
                currentOdds[i].text=$"{now:0.##}%";
                nextOdds[i].text=count==0?"–":$"{next:0.##}%";
                nextOdds[i].color=next>now?Green:Pale;
                oreValues[i].text=$"×{run.OreMultiplier(i):0.##}";
            }
        }

        int hoverTool=-1;
        bool toolStacked;
        RectTransform toolHint;
        Text toolTitle, toolAction, toolAfter, toolState, toolNote;
        readonly Text[,] toolCells=new Text[4,4];
        (long strike,int count,int tempo,bool hot) toolStamp;

        void MakeToolHint()
        {
            toolHint=Area(root,"Tool comparison",0,0,524,290);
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
            toolHint.gameObject.SetActive(false);
            for(int i=0;i<rows.Length;i++)
            {
                if(i==Luck) continue;
                int id=i;
                rows[id].hover=over=>
                {
                    if(!over && hoverTool!=id) return;
                    hoverTool=over && !dialog ? id : -1;
                    toolHint.gameObject.SetActive(hoverTool>=0);
                    if(hoverTool<0) return;
                    PlaceToolHint();
                    UpdateToolHint(true);
                };
            }
        }

        void PlaceToolHint()
        {
            var row=(RectTransform)rows[hoverTool].transform;
            var size=toolHint.sizeDelta;
            float x=Mathf.Clamp(row.anchoredPosition.x-26,10,shop.rect.width-size.x-10);
            float y=Mathf.Clamp(-row.anchoredPosition.y-90,shop.rect.height*.5f-46,shop.rect.height-size.y-10);
            toolHint.localScale=shop.localScale;
            toolHint.anchoredPosition=shop.anchoredPosition+shop.localScale.x*(toolStacked
                ? new Vector2(x,size.y+10) : new Vector2(-size.x-10,-y));
        }

        (double mean,double stored,double special) ToolHit(int id,int extra,float elapsed)
        {
            var sample=run.PreviewTool(id,extra);
            int remaining=region==0 && oreLeft!=0 ? oreLeft : (1<<VeinCount)-1;
            int mask=sample.Chain(sample.NextEffects(sample.combo==4));
            int hits=Footprint(ClosestVein(KeyStrike,remaining),5,3,mask,remaining);
            return sample.PreviewHit(id,elapsed,sample.combo==4 || hits==remaining,MiningQuality(hits));
        }

        void UpdateToolHint(bool force=false)
        {
            int id=hoverTool;
            if(dialog || !rows[id].isActiveAndEnabled)
            {
                hoverTool=-1;
                toolHint.gameObject.SetActive(false);
                return;
            }
            int count=run.Quantity(id,quantity);
            float elapsed=region!=0 || lastTap<0 ? 1 : Mathf.Max(.01f,clock-lastReward);
            int tempo=run.TempoBonus(elapsed);
            var stamp=(run.strikes,count,tempo,run.frenzy>0);
            if(!force && stamp==toolStamp) return;
            toolStamp=stamp;
            var a=ToolHit(id,0,elapsed);
            var b=count==0?a:ToolHit(id,count,elapsed);
            toolTitle.text=Tools[id];
            toolAfter.text=count==0?"已满级":"升 "+Number(count)+" 级后";
            toolState.text="已计入天赋"+(run.frenzy>0?"  ·  狂热":"")+(run.GuaranteedOre?"  ·  保底":"")+(run.EchoReady?"  ·  回响":"");
            string action=id switch
            {
                0=>$"每镐直接出石，每 {run.Interval} 镐重击一次。升级还可提高连点上限。",
                Handle=>"提高所有工具的产量，加快挥镐动作，不提高连点上限。",
                1=>$"每镐装车，满 4 格交货。已装 {run.crates} 格，只提高新装的产量。",
                2=>$"每镐额外出石，每钻 4 层穿透一次。当前钻进 {run.depth}/4。",
                _=>"平时存石，狂热时直接出石，首次另收已有存量的 1.5 倍。"
            };
            Fit(toolAction,action,18,14);
            void Row(int r,string name,double before,double after,string unit="")
            {
                string Format(double value) => (value<10000?value.ToString("0.##"):Number(value))+unit;
                toolCells[r,0].text=name;
                Fit(toolCells[r,1],Format(before),18,12);
                Fit(toolCells[r,2],count==0?"–":Format(after),18,12);
                double delta=Math.Round(after-before,2);
                Fit(toolCells[r,3],count==0?"–":(delta>0?"+":delta<0?"-":"")+Format(Math.Abs(delta)),18,12);
            }
            Row(0,id==Handle?"镐速":UnitsPerTool[id],run.Stat(id),run.Stat(id,count),id==Handle?"%":"");
            if(id==0) Row(1,"每秒镐数上限",run.TapRate(),run.TapRate(count));
            else if(id==1 || id==3) Row(1,id==1?"每格装车":"平时每镐存石",a.stored,b.stored);
            else if(id==2) Row(1,"穿透倍率",run.Pierce,run.Pierce);
            else Row(1,"每秒镐数上限",run.TapRate(),run.TapRate());
            Row(2,id switch {0=>"重击镐力",1=>"新装四格交货",2=>"穿透出石",3=>"狂热每镐",_=>"基础挥镐用时"},a.special,b.special,id==Handle?"ms":"");
            Row(3,"下镐平均收益",a.mean,b.mean);
            Fit(toolNote,"按青石山谷空格采石，最后一行计入掉率和矿石倍率。",16,13);
        }

        RectTransform bestTag;
        int bestTool=-1;

        void RecommendUpgrade()
        {
            int winner=-1;
            double baseline=0, best=0, bestCost=0;
            for(int i=0;i<Tools.Length;i++)
            {
                if(!affordable[i]) continue;
                int count=previewCount[i];
                double price=run.Cost(i,count);
                if(count<=0 || price<=0 || price>run.stones) continue;
                if(baseline==0) baseline=ForecastProduction(0,0);
                double score=(ForecastProduction(i,count)-baseline)/price;
                if(score>best || (score==best && score>0 && price<bestCost))
                {
                    winner=i;
                    best=score;
                    bestCost=price;
                }
            }
            if(winner==bestTool) return;
            bestTool=winner;
            bestTag.gameObject.SetActive(winner>=0);
            if(winner<0) return;
            bestTag.SetParent(rows[winner].transform,false);
            bestTag.anchoredPosition=new Vector2(3,-76);
        }

        // Same ten seconds of sustained key strikes for every offer, at its own tap cap.
        // Keep the layer fixed; value unshipped ore once so a near-full cart cannot skew the result.
        double ForecastProduction(int tool,int count)
        {
            var sim=run.PreviewTool(tool,count);
            int taps=(int)Math.Round(10*sim.TapRate());
            float dt=10f/taps;
            int live=region==0?oreLeft:0;
            var odds=new OreForecast(sim);
            double value=0;
            for(int n=0;n<taps;n++)
            {
                if(live==0) live=(1<<VeinCount)-1;
                sim.frenzy=Mathf.Max(0,sim.frenzy-dt);
                int mask=sim.Chain(sim.NextEffects(sim.combo==4));
                if(mask!=0) sim.Fire(mask);
                int hits=Footprint(ClosestVein(KeyStrike,live),5,3,mask,live);
                live&=~hits;
                var hit=sim.ForecastStrike(dt,sim.combo==4 || live==0,MiningQuality(hits));
                value+=odds.Settle(hit);
            }
            return value+sim.BankedValue*odds.BaseMultiplier;
        }

        void RefreshShop(bool previewOnly=false)
        {
            shopDirty=false;
            shopAt=clock+.2f;
            toolTips[1].text=run.levels[1]>0 ? "已装 "+run.crates+" / 4 格" : "装满四格就交货";
            Fit(toolTips[2],run.levels[2]>0 ? "钻进 "+run.depth+"/4    穿透 ×"+run.Pierce : "钻满四层时穿透",20,16);
            Fit(toolTips[3],run.frenzy>0 && run.levels[3]>0 ? "狂热中，直接出石 ×"+run.Rage :
                run.reserve>0 ? "已存 "+Number(run.reserve)+"，可领 1.5 倍" : "狂热时领 1.5 倍",20,16);
            toolTips[Luck].text="紫晶及以上掉率";
            toolTips[Handle].text="每级加 10% 镐速";
            bulk.text = quantity == 0 ? "买最多" : "买 "+quantity+" 级";
            for (int i=0;i<Tools.Length;i++)
            {
                int count = run.Quantity(i,quantity);
                double cost = run.Cost(i,count);
                bool max=run.Maxed(i);
                bool can = !max && !Practice && run.stones >= cost;
                // The shortfall changes even while the affordable quantity stays at one.
                if (!can && !max && !Practice)
                    Fit(amounts[i],"还差 "+Number(Math.Ceiling(cost-run.stones)),21,15);
                if (previewOnly && i!=Handle && previewCount[i]==count && affordable[i]==can)
                    continue;
                previewCount[i]=count;
                affordable[i]=can;
                if (i==0)
                {
                    double current=run.TapRate(), next=run.TapRate(count);
                    Fit(toolTips[0],next>current ? $"每秒 {current:0.#} → {next:0.#} 镐" :
                        $"每秒最多 {current:0.#} 镐",20,16);
                }
                Fit(levels[i],Number(run.levels[i])+(i==Handle?" / "+HandleCap:i==Luck?" / "+LuckCap:"")+" 级",20,15);
                string unit=i==Handle?"%":"";
                string gain=i==Luck ? $"掉率 {run.RareWeight()/10}%" : (i==Handle?"镐速":YieldLabels[i])+" "+Number(run.Stat(i))+unit;
                if (!max)
                {
                    string next=i==Luck ? $"{run.RareWeight(count)/10}%" : Number(run.Stat(i,count))+unit;
                    // Small upgrades can round to the same abbreviated total.
                    gain+=i<Handle && next==Number(run.Stat(i))
                        ? "  +"+Number(run.Stat(i,count)-run.Stat(i)) : " → "+next;
                }
                Fit(increments[i],gain,22,15);
                coins[i].color = can ? Upgrade : Unavailable;
                arrows[i].enabled = can;
                priceIcons[i].enabled = prices[i].enabled = !max;
                var status=amounts[i];
                status.rectTransform.anchoredPosition=new Vector2(can?38:12,max?-22:-5);
                status.rectTransform.sizeDelta=new Vector2(can?120:144,37);
                status.color = can ? White : max || Practice ? Print : Shortfall;
                if (max || Practice) Fit(status,max?"已满级":"试玩中",21,16);
                else if (can) Fit(status,"可升 "+Number(count)+" 级",23,15);
                if (!max) Fit(prices[i],Number(cost),22,15);
                prices[i].color = can ? White : Hex("51534E");
            }
            RecommendUpgrade();
            if (luckHint.gameObject.activeSelf) UpdateLuckHint(!previewOnly);
            if (hoverTool>=0) UpdateToolHint(!previewOnly);
            RefreshCrystals();
        }

        void RefreshCrystals()
        {
            int count=run.Crystals;
            int cost=pinned<0?0:RemainingCost();
            bool ready=CanUnlockPinned(cost,count);
            talentDot.gameObject.SetActive(ready);
            if(pinCard.gameObject.activeSelf)
            {
                if(dialog || pinned<0) pinCard.gameObject.SetActive(false);
                else
                {
                    bool learned=run.ranks[pinned]>0;
                    int layer=RequiredLayers(pinned);
                    pinName.text=Talents[pinned];
                    pinState.text=learned?"已解锁":"右键一键解锁";
                    pinState.color=learned || ready?Green:Pale;
                    pinCrystals.text=cost>count?"还差 "+(cost-count)+" 颗星晶":"星晶已满足";
                    pinCrystals.color=cost>count?Gold:Green;
                    pinLayer.text=layer==0?"无需突破矿层":run.cleared<layer?"需突破第 "+layer+" 层":"已突破第 "+layer+" 层";
                    pinLayer.color=run.cleared<layer?Gold:Green;
                }
            }
            Fit(pointCount,"星晶   "+Number(count),23,16);
            talentButton.Paint(count>0 ? Jade : Panel);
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
            crystalBurst=crystalBonus.enabled ? crystalBurst+1 : 1;
            crystalAt=Time.unscaledTime;
            crystalBonus.text="星晶 +"+crystalBurst;
            crystalBonus.enabled=true;
            AnimateCrystal();
            sound.Star(true);
        }

        void AnimateCrystal()
        {
            float t=Time.unscaledTime-crystalAt;
            float bump=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.28f));
            crystalIcon.localScale=Vector3.one*(1+.28f*bump);
            pointCount.canvasRenderer.SetColor(Color.Lerp(Color.white,Gold,bump));
            crystalBonus.rectTransform.localScale=Vector3.one*(1+.15f*bump);
            crystalBonus.canvasRenderer.SetAlpha(1-Mathf.SmoothStep(0,1,(t-.85f)/.35f));
            if (t>=1.2f) crystalBonus.enabled=false;
        }

        void Purchase(int i)
        {
            if (Practice) { Toast("回到已解锁的矿区才能买"); return; }
            if (run.Maxed(i)) { Toast(Tools[i]+"已满级"); return; }
            var amount = run.Quantity(i,quantity);
            if (run.Buy(i,quantity))
            {
                sound.Buy();
                Toast(Tools[i] + "  +" + Number(amount) + " 级");
                Refresh();
            }
            else { sound.Tap(); Toast("还差 " + Number(run.Cost(i,amount)-run.stones) + " 块石头"); }
        }

        void ToggleSound()
        {
            sound.Muted = run.muted = !run.muted;
            sound.Tap();
            muteLine.enabled = run.muted;
            Save();
        }

        RectTransform Open(string title,float w,float h)
        {
            if (dialog) Destroy(dialog.gameObject);
            dialog = Area(root,"Modal",0,0,0,0);
            dialog.anchorMin=dialog.anchorMax=Vector2.one*.5f;
            var shade = ui.Box(dialog,-5000,-5000,10000,10000,Hex("091328B8"));
            shade.raycastTarget = true;
            var panel = ui.Box(dialog,-w/2,-h/2,w,h,Panel,"Frame").rectTransform;
            ui.Label(panel,title,0,16,w,52,32,Gold);
            var close = Button(panel,w-68,18,47,47,Blue,Close);
            ui.Label(close.transform,"×",0,-3,47,47,31,White);
            Layout();
            sound.Tap();
            return panel;
        }

        void Close()
        {
            sound.Tap();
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

        void Settings()
        {
            var panel = Open("企鹅寻石    设置",660,350);
            ui.Label(panel,"共挖到 " + Number(run.total) + " 块石头    挥镐 " + Number(run.strikes) + " 次" +
                "\n丰收  " + run.spots + " 次    ·    全区加成  +" + (run.Bonus-100) + "%",10,76,640,95,22,Cyan);
            ActionButton(panel,"保存并返回主菜单",44,260,572,()=>
            {
                Save();
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            },true);
            ActionButton(panel,"重新开始",44,184,274,ConfirmRestart);
            ActionButton(panel,"保存并退出",342,184,274,Quit);
        }

        void ConfirmRestart()
        {
            var panel = Open("重新开始？",660,196);
            ui.Label(panel,"这会清空本机的采石进度和天赋。",22,90,380,64,21,White);
            ActionButton(panel,"确认重开",418,92,208,Restart,true);
        }

        void Restart()
        {
            pinned=-1;
            run = new QuarryRun { muted = run.muted };
            EnterZone(0);
            toastUntil = 0;
            layerNotice.enabled=false;
            crystalBonus.enabled=false;
            unlockNotice.gameObject.SetActive(false);
            ClearFlights();
            pointCount.canvasRenderer.SetColor(Color.white);
            crystalIcon.localScale=Vector3.one;
            quantity = 0;
            swing = 0;
            EndImpact();
            Array.Clear(lives,0,lives.Length);
            Array.Clear(arrival,0,arrival.Length);
            chips.Clear();
            loot.Clear();
            meter.sizeDelta = new Vector2(0,10);
            Close();
        }

        void Victory()
        {
            var panel = Open("找到了！",630,545);
            ui.Art(panel,minato,164,85,164,204);
            ui.Icon(panel,4,298,125,154);
            ui.Label(panel,"挖到第 36 层，凑企鹅终于找到了星海之心。",0,310,630,55,23,White);
            ui.Label(panel,"累计石头 " + Number(run.total) + "    ·    丰收 " + run.spots + " 次",0,368,630,50,20,Cyan);
            ActionButton(panel,"重新开始",195,440,240,ConfirmRestart);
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
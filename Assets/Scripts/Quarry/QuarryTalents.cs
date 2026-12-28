using UnityEngine;
using UnityEngine.UI;
using static PenguinQuarry.QuarryRun;
using static PenguinQuarry.QuarryUI;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        static readonly Color[] BranchColor = { Gold, Cyan, Hex("FF9980"), Green, Hex("9DC5FF"), Hex("E3AAFF"), Hex("FF91BB"), Hex("ACEFBF") };
        static readonly int[] BranchIcon = { 0,2,3,1,0,4,3,1 };

        static readonly string[] Captions = {
            "镐力提升","扩大爆破","重击提速","重击磁吸",
            "钻力提升","蓄力延长","十字穿透","共振追击",
            "狂热延长","狂热增幅","快速升温","喷发清场",
            "升级折扣","扩容磁吸","丰收装车","双倍磁吸",
            "镐速提升","连点增产","五击增产","五击重锤",
            "丰收增产","丰收升温","丰收强击","丰收共振",
            "热量增幅","重击升温","狂热加速","重击喷发",
            "满载增产","穿透升温","交货追击","磁吸穿透",
            "镜像爆破","斜向穿透","喷发重击","磁吸扩散",
            "重击穿透","喷发磁吸","丰收追击","磁吸喷发",
            "两端爆破","追击穿透","五击喷发","磁吸重击",
            "陨星雨","连锁回响","超新星","余矿全收",
            "幸运加成","铁矿增产","紫晶保底","晶簇增幅","熔金增产","赤霞回响"
        };
        static readonly int[] OreIcons={1,0,2,2,3,4};
        static Color Accent(int id) => id>=OreStart ? OreColors[OreIcons[id-OreStart]] : id<FusionStart?BranchColor[id/4]:id<40?Cyan:id<44?BranchColor[5]:Gold;
        readonly bool[] route=new bool[Caps.Length];
        Texture2D talentSheet, fusionSheet;
        int pinned
        {
            get => run.pinnedTalent-1;
            set => run.pinnedTalent=value+1;
        }
        void Guide()
        {
            var panel=Open("工具怎么用",920,800);
            ui.Label(panel,"工坊标的是基础产量。镐速越快、连击越多，实际挖到的石头就越多。",0,72,920,42,19,Pale);
            string[] text={
                "每 "+run.Interval+" 镐有一次重击，挖出平时的 "+run.Critical+" 倍。\n镐头亮了就能再敲。升级后，最快每秒能敲 12 次。",
                "敲一下装一格，装满四格就交货，还能吸走散矿。\n点出黄金列车能多吸一倍，钻车联动还能顺带穿透。",
                "钻机每镐都能多挖一些。每钻四层，钻机这一下的产量是平时的 "+run.Pierce+" 倍。\n深钻能打穿一行一列。共振让接下来两次多挖 30%，穿透还会带上重击。",
                "平时挖的先存着。进入狂热后，第一镐领回 1.5 倍存量，之后直接收取。\n进入狂热后，下一镐会喷发。熔岩重锤能让狂热中的重击也触发喷发。",
                "换上更快的镐柄，所有工具都能多挖石头。每级加 10% 镐速，最多 16 级。\n点出雷霆五连后，连敲的第五镐一定是重击，还会炸开一片。"
            };
            for(int i=0;i<GearBranches.Length;i++)
            {
                int b=GearBranches[i];
                int y=119+i*107;
                if (i>0) ui.Box(panel,44,y-2,832,2,Steel);
                ui.Icon(panel,BranchIcon[b],52,y+9,79,i==Handle);
                ui.Label(panel,Tools[i]+"       "+UnitsPerTool[i]+" "+Number(run.Stat(i))+(i==Handle?"%":"    "+Actions[i]+"："+EffectName(i)),
                    148,y+6,709,35,20,BranchColor[b],TextAnchor.MiddleLeft);
                ui.Label(panel,text[i],148,y+32,709,62,18,White,TextAnchor.MiddleLeft);
            }
            string extra=run.GuaranteedOre?"下一次保底紫晶及以上":run.oreEcho?"下一次收益翻倍":"每次采石只出一种矿石，星晶另算";
            ui.Label(panel,$"幸运值 {run.Fortune()}  ·  紫晶及以上 {run.RareWeight()/10}%  ·  {extra}",0,654,920,39,19,White);
            for (int i=0;i<Ores.Length;i++)
            {
                int x=36+i*171;
                ui.Box(panel,x,696,164,80,Ink,"Frame");
                ui.Art(panel,oreTiles,x+7,714,44,44).uvRect=OreTile(i);
                var label=ui.Label(panel,"",x+46,705,111,34,18,OreColors[i]);
                Fit(label,OreLabels[i]+(run.OreBonus(i)>0?" +"+run.OreBonus(i)+"%":""),18,12);
                string odds=(run.OreWeight(i)/10.0).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture);
                ui.Label(panel,odds+"%",x+46,737,111,28,17,Pale);
            }
        }

        void LoadTalentSheets()
        {
            if(!talentSheet) talentSheet=Resources.Load<Texture2D>("QuarryTalents");
            if(!fusionSheet) fusionSheet=Resources.Load<Texture2D>("QuarryFusion");
        }

        Texture2D TalentTexture(int id) => id>=OreStart?oreTiles:id<FusionStart?talentSheet:fusionSheet;
        static Rect TalentUV(int id) => id>=OreStart ? OreTile(OreIcons[id-OreStart]) : id<FusionStart ?
            new Rect(id%8/8f,1-(1+id/8)/4f,1f/8,1f/4) :
            new Rect(id%8/8f,1-(1+(id-FusionStart)/8)/2f,1f/8,.5f);


        static readonly string[] Categories={"挥镐","钻机","狂热","矿车","矿石","技能联动","终极联动"};
        static readonly int[][] Pages={
            new[]{0,1,2,3,16,17,18,19}, new[]{4,5,6,7,20,21,22,23},
            new[]{8,9,10,11,24,25,26,27}, new[]{12,13,14,15,28,29,30,31},
            new[]{48,49,50,51,52,53}, new[]{32,33,34,35,36,37,38,39},
            new[]{40,41,42,43,44,45,46,47}
        };

        void TalentsPanel()
        {
            LoadTalentSheets();
            OpenTalentPage(pinned<0?0:pinned);
        }

        void OpenTalentPage(int id)
        {
            ShowTalent(Open("天赋树",940,810),id);
        }

        void TalentOverview(int current)
        {
            // The game canvas is at least 1320 x 900. Use its full width, not the narrow detail scale.
            var panel=Open("天赋全图",1296,854);
            dialog.name="TalentOverview";
            dialog.localScale=Vector3.one;
            ui.Icon(panel,4,25,16,49);
            ui.Label(panel,"星晶  "+Number(run.Crystals),80,15,272,52,25,Cyan,TextAnchor.MiddleLeft);
            var back=Button(panel,1047,16,157,52,Blue,()=>OpenTalentPage(current));
            ui.Label(back.transform,"返回",0,0,157,48,24,White);
            int crystals=run.Crystals;
            for(int col=0;col<Pages.Length;col++)
            {
                int x=21+col*180;
                ui.Label(panel,Categories[col],x,79,174,46,24,Gold);
                int row=0;
                foreach(int skill in Pages[col])
                {
                    int rank=run.ranks[skill], cap=Caps[skill];
                    bool available=run.Unlocked(skill), ready=available && rank<cap && crystals>0;
                    var cell=Button(panel,x,132+row++*88,174,83,ready?Upgrade:Ink,()=>OpenTalentPage(skill)).transform;
                    ui.Label(cell,Captions[skill],3,0,168,48,32,White,emphasis:true);
                    ui.Art(cell,TalentTexture(skill),20,44,31,31).uvRect=TalentUV(skill);
                    string state=rank==cap?"已满级":!available?"未解锁":rank+" / "+cap;
                    ui.Label(cell,state,50,40,87,36,20,ready?White:Pale).font=ui.Medium;
                    if(ready) ui.Box(cell,134,48,21,21,Gold,"Upgrade");
                }
            }
        }

        void ShowTalent(RectTransform panel,int id,bool confirming=false)
        {
            var old=panel.Find("Talents");
            if(old)
            {
                old.gameObject.SetActive(false);
                old.SetParent(null,false);
                Destroy(old.gameObject);
            }
            var page=Area(panel,"Talents",0,0,940,810);
            int category=System.Array.FindIndex(Pages,ids=>System.Array.IndexOf(ids,id)>=0);
            ui.Icon(page,4,24,18,46);
            ui.Label(page,"星晶  "+Number(run.Crystals),75,18,235,46,25,Cyan,TextAnchor.MiddleLeft);
            var overview=Button(page,674,16,164,52,Blue,()=>TalentOverview(id));
            ui.Label(overview.transform,"查看全图",0,0,164,48,24,White);
            for(int i=0;i<Pages.Length;i++)
            {
                int first=Pages[i][0];
                int x=26+i*128;
                Button(page,x,83,120,52,Blue,()=>ShowTalent(panel,first));
                ui.Label(page,Categories[i],x,83,120,49,24,White);
                if(category==i) ui.Box(page,x+16,132,88,4,Gold);
            }
            foreach(int skill in Pages[category])
            {
                int y=154+System.Array.IndexOf(Pages[category],skill)*69;
                int rank=run.ranks[skill];
                var row=Button(page,26,y,416,64,Ink,()=>ShowTalent(panel,skill));
                if(skill==id) ui.Box(row.transform,4,8,5,48,Gold);
                ui.Art(row.transform,TalentTexture(skill),16,7,48,48).uvRect=TalentUV(skill);
                ui.Label(row.transform,Captions[skill],72,0,127,61,28,White,TextAnchor.MiddleLeft,emphasis:true);
                ui.Label(row.transform,rank+" / "+Caps[skill],196,0,77,61,22,Pale).font=ui.Medium;
                bool full=rank>=Caps[skill], ready=run.Unlocked(skill);
                string state=full?"已满级":!ready?"未解锁":run.Crystals==0?"星晶不足":rank>0?"可升级":"可学习";
                ui.Label(row.transform,state,278,0,128,61,22,full?Gold:ready && run.Crystals>0?Green:Pale);
            }

            var card=ui.Box(page,462,154,450,547,Ink,"Frame").rectTransform;
            ui.Art(card,TalentTexture(id),26,24,76,76).uvRect=TalentUV(id);
            ui.Label(card,Captions[id],119,12,309,54,34,Accent(id),TextAnchor.MiddleLeft,emphasis:true);
            ui.Label(card,Talents[id]+"    "+run.ranks[id]+" / "+Caps[id]+" 级",119,64,305,36,22,Pale,TextAnchor.MiddleLeft).font=ui.Medium;
            ui.Box(card,26,119,398,2,Blue);
            var description=ui.Label(card,"",26,124,398,96,22,White,TextAnchor.MiddleLeft);
            Fit(description,TalentDescription(id),22,19);
            bool learned=run.ranks[id]>0, max=run.ranks[id]>=Caps[id];
            bool direct=run.Unlocked(id);
            BuildRoute(id);
            int price=max?0:direct?1:RemainingCost();
            int next=-1;
            for(int i=0;i<id;i++)
                if(route[i] && run.ranks[i]==0) { next=i; break; }
            BuildRoute(pinned);
            int layer=RequiredLayers(id);
            string need=max?"已满级":direct?"每升一级消耗 1 颗星晶":"";
            if(!direct)
            {
                if(id<FusionStart && id%4==3)
                {
                    int invested=run.ranks[id-3]+run.ranks[id-2]+run.ranks[id-1];
                    need="前三项各学至少 1 级，共投入 5 点\n当前已投入 "+invested+" 点";
                    if(next<0) next=run.ranks[id-3]<Caps[id-3]?id-3:id-2;
                }
                else if(id>=FusionStart && id<OreStart)
                    need="先学："+Captions[Parents[id-FusionStart,0]]+" 和 "+Captions[Parents[id-FusionStart,1]];
                else if(next>=0) need="先学："+Captions[next];
                if(run.cleared<layer) need+="\n还需突破第 "+layer+" 层";
            }
            ui.Label(card,need,26,220,398,72,21,Pale,TextAnchor.MiddleLeft);
            if(next>=0)
                ActionButton(card,"查看前置  ·  "+Captions[next],26,298,398,()=>ShowTalent(panel,next));
            else if(!max)
                ui.Label(card,"采石和突破矿层都能获得星晶",26,298,398,60,21,Pale);
            if(!max)
            {
                bool enough=run.Crystals>=price && run.cleared>=layer;
                string buy=direct?(learned?"升级":"学习"):"连同前置一起学";
                if(run.Crystals<price) buy="还差 "+(price-run.Crystals)+" 颗星晶";
                else if(run.cleared<layer) buy="需突破第 "+layer+" 层";
                else buy+="  ·  "+price+" 颗星晶";
                if(enough)
                    ActionButton(card,buy,26,378,398,()=>
                    {
                        int before=run.Crystals;
                        BuildRoute(id);
                        bool success=direct?run.Learn(id):run.LearnRoute(id,route,price);
                        if(success) sound.Buy();
                        if(success && !learned)
                            FinishUnlock(id,before-run.Crystals);
                        else
                        {
                            BuildRoute(pinned);
                            Refresh();
                        }
                        ShowTalent(panel,id);
                    },true);
                else ui.Label(card,buy,26,378,398,60,22,Gold);
                if(!learned)
                    ActionButton(card,pinned==id?"取消追踪":"追踪这个目标",26,457,398,()=>
                    {
                        pinned=pinned==id?-1:id;
                        BuildRoute(pinned);
                        Refresh();
                        ShowTalent(panel,id);
                    });
            }
            if(confirming)
            {
                ui.Label(page,"清空全部天赋，返还星晶？",26,724,416,60,21,Gold);
                ActionButton(page,"取消",462,724,180,()=>ShowTalent(panel,id));
                ActionButton(page,"确认重置",660,724,252,()=>
                {
                    run.Refund();
                    Refresh();
                    ShowTalent(panel,id);
                },true);
            }
            else
            {
                string hint=pinned>=0?"正在追踪："+Captions[pinned]+"  ·  回到工坊右键天赋树可一键学习":"新手先学「镐力提升」，每镐都能多挖石头。";
                var note=ui.Label(page,"",30,724,660,60,21,Pale,TextAnchor.MiddleLeft);
                Fit(note,hint,21,17);
                ActionButton(page,"免费重置",708,724,204,()=>ShowTalent(panel,id,true));
            }
        }

        string TalentDescription(int id)
        {
            int level=run.ranks[id];
            string Scale(string unit,double step,string suffix="%")
            {
                string value=unit+" +"+(level*step).ToString("0.##")+suffix;
                return level>=Caps[id]?value:value+"  →  +"+((level+1)*step).ToString("0.##")+suffix;
            }
            return id switch
            {
                0 => Scale("精铁镐的镐力",18),
                1 => Scale("重击倍率",1,"")+"\n首次解锁后扩大爆破范围。",
                2 => "每 "+run.Interval+" 次采掘触发重击。"+(level<2?"\n升级后每 "+(run.Interval-1)+" 次触发。":""),
                3 => "重击引发磁吸，额外装车一格、钻进一层。\n需要对应的矿车和钻机。",
                4 => Scale("钻机的钻力",20),
                5 => Scale("钻力",10)+"\n"+Scale("蓄力上限",2," 秒"),
                6 => Scale("穿透倍率",.5,"")+"\n首次解锁后，穿透整排时再贯穿一列。",
                7 => "穿透后两次采掘增产 30%。\n共振期间再次穿透，追加重击。",
                8 => Scale("狂热时长",1," 秒")+"\n"+Scale("矿场储量",8),
                9 => Scale("狂热倍率",.25,""),
                10 => "进入狂热需要 "+run.HeatGoal+" 点热量。"+(level<3?"\n升级后只需 "+(run.HeatGoal-3)+" 点。":""),
                11 => "突破矿层立即进入狂热。\n喷发席卷全场，星轨可直接连到终点。",
                12 => Scale("工坊升级折扣",3),
                13 => Scale("运力",25)+"\n"+Scale("磁吸范围",1," 格"),
                14 => "丰收多装一格，翻牌展示时间延长。\n点灯和星轨更早出现提示。",
                15 => "满载收益提高 50%。\n磁吸额外收取的格数翻倍。",
                16 => Scale("镐速",8),
                17 => Scale("连点增产上限",10),
                18 => Scale("第五击增产",15),
                19 => "每次第五击必定触发重击。\n可继续触发开山和熔岩重锤。",
                20 => Scale("丰收时的产量",12),
                21 => Scale("丰收额外热量",25),
                22 => Scale("丰收时的镐力",40),
                23 => "每次丰收后进入共振。\n接下来两次采掘增产 30%。",
                24 => Scale("获得的热量",10),
                25 => Scale("每次重击热量",1," 点"),
                26 => Scale("狂热时的镐速",15),
                27 => "狂热期间重击倍率 +2。\n建成地下矿场后，重击还会引发喷发。",
                28 => Scale("满载收益",12),
                29 => Scale("每次穿透热量",1," 点"),
                30 => "矿车满载交货时，追加一次镐力收益。",
                31 => "满载时钻机必穿透。\n磁吸也会带动钻机打穿整排。",
                48 => Scale("额外幸运值",2,"")+"\n每点提升高阶矿掉率 1 个百分点。",
                49 => Scale("铁矿收益",20),
                51 => Scale("紫晶及以上收益",20),
                _ => Effects[id]
            };
        }

        int RemainingCost()
        {
            // The route is a set, including the target and any shared prerequisites.
            int total=0;
            for(int i=0;i<route.Length;i++)
            {
                if(!route[i] || run.ranks[i]>0) continue;
                total++;
                if(i>=FusionStart || i%4!=3) continue;
                // Count the first rank of each mandatory node before filling the five-point gate.
                int invested=0;
                for(int j=i-3;j<i;j++) invested+=Mathf.Max(1,run.ranks[j]);
                total+=Mathf.Max(0,5-invested);
            }
            return total;
        }

        // The HUD can purchase a restored pin before the graph has ever been opened.
        bool TryBuyPinned(out int cost)
        {
            BuildRoute(pinned);
            cost=RemainingCost();
            if(!CanUnlockPinned(cost,run.Crystals) || !run.LearnRoute(pinned,route,cost)) return false;
            sound.Buy();
            return true;
        }

        bool CanUnlockPinned(int cost,int crystals) =>
            pinned>=0 && run.ranks[pinned]==0 && cost>0 &&
            crystals>=cost && run.cleared>=RequiredLayers(pinned);

        readonly (int from,int to)[] talentEdges=TalentEdges();

        static (int,int)[] TalentEdges()
        {
            var edges=new System.Collections.Generic.List<(int,int)>();
            for(int root=0;root<FusionStart;root+=4)
            {
                edges.Add((root<16?-1:root-16,root));
                edges.Add((root,root+1));
                edges.Add((root,root+2));
                edges.Add((root+1,root+3));
                edges.Add((root+2,root+3));
            }
            for(int i=0;i<Parents.GetLength(0);i++)
                for(int j=0;j<2;j++)
                    edges.Add((Parents[i,j],FusionStart+i));
            for(int i=0;i<OreParents.Length;i++)
                edges.Add((OreParents[i],OreStart+i));
            return edges.ToArray();
        }

        void BuildRoute(int target)
        {
            System.Array.Clear(route,0,route.Length);
            if(target<0) return;
            route[target]=true;
            for(int i=talentEdges.Length-1;i>=0;i--)
            {
                var (from,to)=talentEdges[i];
                if(route[to] && from>=0) route[from]=true;
            }
        }
    }
}

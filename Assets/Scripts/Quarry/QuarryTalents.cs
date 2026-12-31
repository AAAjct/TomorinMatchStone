using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using static PenguinQuarry.QuarryRun;
using static PenguinQuarry.QuarryUI;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        static readonly Color[] BranchColor = { Gold, Cyan, Hex("FF9980"), Green, Hex("9DC5FF"), Hex("E3AAFF"), Hex("FF91BB"), Hex("ACEFBF") };

        static readonly string[] Captions = {
            "配石增产","爆破扩散","更快炸开","重击加速满载",
            "鬼脑增产","开钻多得","多钻一列","钻后增产",
            "多赚一会","狂热多得","更快进狂热","喷发清场",
            "升级打折","满载多得","丰收加速满载","吸矿翻倍",
            "配石更快","连点多得","第五下多得","第五下炸开",
            "丰收多得","丰收攒狂热","丰收重砸","丰收余劲",
            "狂热加速","重击攒狂热","狂热配更快","炸开会喷发",
            "满载多赚","开钻攒狂热","满载加成","满载就开钻",
            "对面也炸开","斜着也能钻","喷发再砸","连着吸矿",
            "炸开就开钻","喷发就吸矿","丰收后炸开","吸矿会喷发",
            "两头一起炸","丰收后开钻","第五下喷发","吸矿再砸",
            "四角一起炸","再来一次","全场清空","余下全收",
            "多出紫晶","铁矿多赚","不再全是铁","紫晶多赚",
            "黄金多赚","下次翻倍",
        };
        static readonly int[] OreIcons={1,0,2,2,3,4};
        internal static string Caption(int id) => id>=RhythmStart ? MiningTalents[id-RhythmStart].name : id<MemberStart ? (id<BandStart?Captions[id]:Bands[id-BandStart]) : Members[id-MemberStart].name;
        static Color Accent(int id) => id>=RhythmStart ? (id<RhythmStart+4?Gold:Cyan) : id>=BandStart ? BranchColor[TalentBand(id)] : id>=OreStart ? OreColors[OreIcons[id-OreStart]] : id<FusionStart?BranchColor[id/4]:id<40?BranchColor[id%8]:id<44?BranchColor[5]:Gold;
        static Color TalentFill(int id)
        {
            Color.RGBToHSV(Accent(id),out float hue,out float saturation,out _);
            return Color.HSVToRGB(hue,Mathf.Min(.78f,saturation*2.4f),.39f);
        }

        Texture2D workshopSheet;
        void Guide()
        {
            var panel=Open("配石说明",920,800);
            MakeToolHint(panel);
            MakeLuckHint(panel);
            string[] text={
                $"按住矿石或空格持续配石。每配石 {run.Interval} 次重击一次，串力变成 {run.Critical} 倍。\n在公园打开“天赋树”，每升一级消耗 1 个灵感菇。学会前置天赋后，就会解锁下一段分支。",
                "前 12 级，每级每层多得 1% 石头。升到 2 级后，第 5 层每次多得 10%。\n通常每 4 次配石另有满载奖励。",
                "前 15 级每级加 3% 暴击概率，之后每级加 2%。每满 100% 多拿一倍。\n不足 100% 的部分仍有机会再多拿一倍。通常每 4 次开钻清掉一排。",
                "首个灵感菇最多 5 次。10 级后每级加 2% 多拿菇概率，每满 100% 多拿 1 个。\n天赋树全满后，每个额外掉落的菇还会多存一次储备，狂热时发放。",
                "前 16 级每级快 10%，之后提高配石收益。配石越快，每次拿的石头也越多。\n串力和速度都能让你配得更快。不管手动还是自动，每秒最多配 12 次。"
            };
            var title=ui.Label(panel,"",30,156,860,44,25,Gold);
            var details=ui.Label(panel,"",30,202,860,64,20,White);
            void Show(int id)
            {
                toolHint.gameObject.SetActive(id!=Luck);
                luckHint.gameObject.SetActive(id==Luck);
                if(id==Luck)
                {
                    title.text=$"吉他长度 {run.GuitarLength}%  ·  紫晶及以上基础掉率 {run.RareWeight()/10}%";
                    details.text="前 20 级每级加 1% 稀有掉率，之后每级加 1% 升阶概率。\n每满 100% 必升一阶，余下按概率再升。超过赤霞石后，每阶共鸣多得 50%。";
                    return;
                }
                title.text=Tools[id]+(id==Handle?"":"   ·   "+Actions[id]+"："+EffectName(id));
                details.text=text[id];
                UpdateToolHint(id);
            }
            for(int i=0;i<Tools.Length;i++)
            {
                int id=ShopOrder[i];
                var tab=Button(panel,28+i*145,82,138,60,Blue,()=>Show(id));
                ui.Label(tab.transform,Tools[id],0,-2,138,60,22,White);
            }
            Show(0);
        }
        // 8 x 8 atlas: talents 0–53, tools in save-slot order, workshop and tree.
        const int ToolStart=54;
        RawImage WorkshopIcon(Transform parent,int tile,float x,float y,float size)
        {
            var icon=ui.Art(parent,workshopSheet,x,y,size,size);
            icon.uvRect=new Rect(tile%8/8f,1-(tile/8+1)/8f,1f/8,1f/8);
            return icon;
        }

        QuarryTreeView tree;
        readonly QuarryButton[] nodes=new QuarryButton[Caps.Length];
        readonly Text[] treeLevels=new Text[Caps.Length];
        readonly Image[] treeArrows=new Image[Caps.Length];
        readonly CanvasGroup[] links=new CanvasGroup[Caps.Length];
        Image selection;
        Text progressHint, autoTalentLabel;
        bool hasAvailableTalent;
        Text treeBalance;
        const int TalentWidth=354, TalentBody=TalentWidth-36;
        RectTransform talentPanel,details;

        readonly bool[] folded=new bool[Caps.Length];

        // Diagonals: mining. Horizontal: ore and Popipa. Vertical: four band fans.
        static Vector2 TalentPoint(int id)
        {
            if(id>=RhythmStart)
            {
                int index=id-RhythmStart;
                return new Vector2(0,(index<4?1:-1)*(540+200*(index%4)));
            }
            if(id>=BandStart)
            {
                int bandId=TalentBand(id);
                int slot=(id-MemberStart)%BandSize;
                if(bandId==4)
                    return id<MemberStart ? new Vector2(430,0) :
                        new Vector2(830+300*(slot%3),slot<3?95:-95);
                int side=bandId%2==0?-1:1, up=bandId<2?1:-1;
                return id<MemberStart ? new Vector2(side*185,up*330) :
                    new Vector2(side*(300+slot*280),up*1240);
            }
            if(id==OreStart) return new Vector2(-430,0);
            if(id>=49) return new Vector2(-830-300*(id<51?id-49:id-51),id<51?95:-95);
            // Follow the prerequisite chain: later upgrades are not in ID order.
            int rootId=id,depth=0;
            bool outer=false;
            while(TalentParent[rootId]>=0)
            {
                if(rootId>=16 && rootId<32) outer=true;
                rootId=TalentParent[rootId];
                depth++;
            }
            int sx=rootId==0 || rootId==8 ? -1 : 1, sy=rootId<8 ? 1 : -1;
            if(depth==0) return new Vector2(sx*530,sy*300);
            int row=(depth-1)/3, col=(depth-1)%3;
            if(row%2!=0) col=2-col;
            return new Vector2(sx*((outer?530:830)+300*col),sy*((outer?760:280)+160*row));
        }

        void MakeTalentLink(int id)
        {
            var link=Area(tree.map,"Branch",0,0,0,0);
            links[id]=link.gameObject.AddComponent<CanvasGroup>();
            links[id].blocksRaycasts=false;
            link.SetAsFirstSibling();
            linkLengths[id]=0;
            int parent=TalentParent[id];
            var a=parent<0?Vector2.zero:TalentPoint(parent);
            var b=TalentPoint(id);
            var color=Color.Lerp(Blue,Accent(id),.58f);
            void Segment(Vector2 from,Vector2 to)
            {
                var delta=to-from;
                float length=delta.magnitude;
                if(length<1) return;
                linkLengths[id]+=length;
                var line=ui.Box(link,from.x,-from.y-3,length,6,color).rectTransform;
                Pivot(line,0,.5f);
                line.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            }
            if(id>=MemberStart && id<RhythmStart && TalentBand(id)<4)
            {
                // Turn above the outer mining lane, clear of every card.
                float y=Mathf.Sign(b.y)*1150;
                Segment(a,new Vector2(a.x,y));
                Segment(new Vector2(a.x,y),new Vector2(b.x,y));
                Segment(new Vector2(b.x,y),b);
            }
            else Segment(a,b);
        }

        void TalentIcon(Transform parent,int id,int x,int y,int size)
        {
            if(id>=RhythmStart)
            {
                WorkshopIcon(parent,MiningTalents[id-RhythmStart].icon,x,y,size);
                return;
            }
            if(id>=BandStart)
            {
                int slot=id<MemberStart ? TalentBand(id)*BandSize : id-MemberStart;
                if(portraits[slot])
                {
                    ui.Art(parent,portraits[slot],x,y,size,size).uvRect=HeadFrames[slot];
                    return;
                }
            }
            WorkshopIcon(parent,id<BandStart?id:ToolStart+Luck,x,y,size);
        }

        const float BranchDuration=.26f, BranchStep=.13f;
        readonly float[] linkLengths=new float[Caps.Length];
        readonly float[] branchProgress=new float[Caps.Length];
        readonly bool[] branchShown=new bool[Caps.Length];
        readonly Tween[] branchTweens=new Tween[Caps.Length];

        void PaintBranch(int id,CanvasGroup card,float progress)
        {
            branchProgress[id]=progress;
            var link=links[id];
            float draw=Mathf.SmoothStep(0,1,progress/.58f);
            float remaining=linkLengths[id]*draw;
            // All segments grow along their local X axis, including rotated elbows.
            var path=link.transform;
            for(int i=0;i<path.childCount;i++)
            {
                var segment=(RectTransform)path.GetChild(i);
                float length=segment.sizeDelta.x;
                segment.localScale=new Vector3(draw>=1?1:Mathf.Clamp01(remaining/length),1,1);
                remaining-=length;
            }
            link.alpha=draw;
            float reveal=Mathf.InverseLerp(.24f,1,progress);
            card.alpha=Mathf.SmoothStep(0,1,reveal);
            card.transform.localScale=Vector3.one*Mathf.Lerp(.84f,1,1-(1-reveal)*(1-reveal));
        }

        void TweenBranch(int id,float delay)
        {
            branchTweens[id]?.Kill();
            var node=nodes[id].gameObject;
            var line=links[id].gameObject;
            if(!node.TryGetComponent<CanvasGroup>(out var card)) card=node.AddComponent<CanvasGroup>();
            bool show=branchShown[id];
            float from=branchProgress[id], to=show?1:0;
            void Finish()
            {
                PaintBranch(id,card,to);
                card.blocksRaycasts=show;
                node.SetActive(show);
                line.SetActive(show);
            }
            if(from==to) { Finish(); return; }
            card.blocksRaycasts=false;
            PaintBranch(id,card,from);
            node.SetActive(true);
            line.SetActive(true);
            branchTweens[id]=DOVirtual.Float(from,to,BranchDuration*Mathf.Abs(to-from),p=>PaintBranch(id,card,p))
                .SetEase(Ease.Linear).SetDelay(delay).SetUpdate(true).SetLink(tree.gameObject)
                .OnComplete(Finish).OnKill(()=>branchTweens[id]=null);
        }

        void AnimateBranches(System.Span<float> delay)
        {
            // Parents precede children. Retract the longest visible path first.
            for(int i=delay.Length-1;i>=0;i--)
            {
                if(delay[i]<0 || branchShown[i]) continue;
                int parent=TalentParent[i];
                if(parent>=0 && delay[parent]>=0)
                    delay[parent]=Mathf.Max(delay[parent],delay[i]+Mathf.Max(0,branchProgress[i]*BranchDuration-BranchStep));
            }
            for(int i=0;i<delay.Length;i++)
            {
                if(delay[i]<0) continue;
                int parent=TalentParent[i];
                if(branchShown[i] && parent>=0 && delay[parent]>=0)
                    delay[i]=delay[parent]+Mathf.Max(0,BranchStep-branchProgress[parent]*BranchDuration);
                if(i>=MemberStart && i<RhythmStart && TalentBand(i)<4 && (branchProgress[i]==0 || branchProgress[i]==1))
                {
                    int slot=(i-MemberStart)%BandSize;
                    delay[i]+=.045f*(branchShown[i]?slot:BandSize-1-slot);
                }
                TweenBranch(i,delay[i]);
            }
        }

        void RememberTreeView()
        {
            run.treeZoom=tree.map.localScale.x;
            var focus=(((RectTransform)tree.transform).rect.center-tree.map.anchoredPosition)/run.treeZoom;
            run.treeFocusX=focus.x;
            run.treeFocusY=focus.y;
        }

        RectTransform treeTools,autoTalentButton;
        void LayoutTree()
        {
            bool tall=root.rect.height>root.rect.width*1.25f;
            float scale=tall?width/840:1;
            dialog.localScale=Vector3.one*scale;
            dialog.sizeDelta=root.rect.size*(1/scale-1);
            treeTools.anchoredPosition=new Vector2(tall?-685:-530,tall?-86:-12);
            autoTalentButton.anchoredPosition=new Vector2(tall?-214:-730,-12);
            int top=tall?160:84;
            var view=(RectTransform)tree.transform;
            view.anchoredPosition=new Vector2(0,-top);
            view.sizeDelta=new Vector2(-TalentWidth,-top);
            talentPanel.anchoredPosition=new Vector2(-TalentWidth,-top);
            talentPanel.sizeDelta=new Vector2(TalentWidth,-top);
            if(run.treeZoom<=0)
            {
                var size=view.rect.size;
                tree.map.localScale=Vector3.one*Mathf.Clamp(Mathf.Min(size.x/1440,size.y/920),.25f,1);
                tree.Focus(Vector2.zero);
            }
            else
            {
                tree.map.localScale=Vector3.one*run.treeZoom;
                tree.Focus(new Vector2(run.treeFocusX,run.treeFocusY));
            }
        }

        void TalentsPanel()
        {
            if(region!=0) return;
            sound.Tap();
            dialog=Area(root,"TalentTree",0,0,0,0);
            dialog.anchorMin=Vector2.zero;
            dialog.anchorMax=Vector2.one;
            var bg=ui.Box(dialog,0,0,0,0,Panel);
            bg.rectTransform.anchorMin=Vector2.zero;
            bg.rectTransform.anchorMax=Vector2.one;
            bg.raycastTarget=true;
            var view=ui.Box(dialog,0,84,-TalentWidth,-84,Hex("14272C"));
            view.rectTransform.anchorMin=Vector2.zero;
            view.rectTransform.anchorMax=Vector2.one;
            view.raycastTarget=true;
            view.gameObject.AddComponent<RectMask2D>();
            tree=view.gameObject.AddComponent<QuarryTreeView>();
            var sidebar=ui.Box(dialog,-TalentWidth,84,TalentWidth,-84,Ink);
            sidebar.raycastTarget=true;
            talentPanel=sidebar.rectTransform;
            talentPanel.name="TalentPanel";
            talentPanel.anchorMin=Vector2.right;
            talentPanel.anchorMax=Vector2.one;
            ui.Box(talentPanel,0,0,3,0,Blue).rectTransform.anchorMin=Vector2.zero;
            tree.map=Area(view.transform,"Progression",0,0,0,0);
            ui.Box(tree.map,-100,-100,200,200,Gold).sprite=ui.talentCircle;
            ui.Box(tree.map,-94,-94,188,188,Ink).sprite=ui.talentCircle;
            var portrait=skins[3]?skins[3]:minato;
            // Center Minato's visible silhouette, excluding uneven transparent padding.
            var uv=portrait==minato ? new Rect(0,0,1003f/1024,1506f/1536) : new Rect(0,0,1,1);
            var size=new Vector2(portrait.width*uv.width,portrait.height*uv.height);
            size*=Mathf.Min(96/size.x,144/size.y);
            ui.Art(tree.map,portrait,-size.x/2,-size.y/2,size.x,size.y).uvRect=uv;
            selection=ui.Box(tree.map,-130,-63,260,126,Gold,"Frame");
            progressHint=ui.Label(talentPanel,"",12,142,TalentWidth-24,96,21,Pale);
            progressHint.horizontalOverflow=HorizontalWrapMode.Wrap;
            foreach(var tween in branchTweens) tween?.Kill();
            System.Array.Clear(nodes,0,nodes.Length);
            System.Array.Clear(links,0,links.Length);
            selectedTalent=run.treeSelection-1;
            ui.Label(dialog,"天赋树",16,12,156,60,34,Gold);
            ui.Item(dialog,MushroomUV,184,18,46);
            treeBalance=ui.Label(dialog,"",242,12,240,60,25,Cyan,TextAnchor.MiddleLeft);
            var toggle=Button(dialog,0,12,190,60,Blue,()=>
            {
                if(!run.AutoUpgradeUnlocked) return;
                sound.Toggle();
                run.autoTalent=!run.autoTalent;
                RefreshAutoTalent();
                Save();
            });
            autoTalentButton=(RectTransform)toggle.transform;
            autoTalentButton.anchorMin=autoTalentButton.anchorMax=Vector2.one;
            autoTalentLabel=ui.Label(toggle.transform,"",0,0,190,60,22,White);
            var tools=treeTools=Area(dialog,"Tools",-530,12,530,60);
            tools.anchorMin=tools.anchorMax=Vector2.one;
            ActionButton(tools,"-",0,0,64,()=>{ sound.Toggle(); tree.Step(1/1.2f); });
            ActionButton(tools,"+",74,0,64,()=>{ sound.Toggle(); tree.Step(1.2f); });
            ActionButton(tools,"回到中心",148,0,150,()=>tree.PanTo(Vector2.zero));
            ActionButton(tools,"定位",308,0,124,FocusCurrent);
            ActionButton(tools,"×",442,0,64,Close);
            details=null;
            RefreshTree(initial:true);
            LayoutTree();
            tree.onViewChanged=RememberTreeView;
            RememberTreeView();
        }

        void MakeTalentNode(int i)
        {
            MakeTalentLink(i);
            var accent=Accent(i);
            var node=nodes[i]=Button(tree.map,-122,0,244,110,accent,()=>{ sound.Toggle(); ShowTalent(i); });
            var rect=(RectTransform)node.transform;
            rect.pivot=new Vector2(.5f,.5f);
            rect.anchoredPosition=TalentPoint(i);
            node.doubleClick=()=>
            {
                if(run.ranks[i]>=Caps[i] && System.Array.IndexOf(TalentParent,i)>=0) ToggleBranch(i);
                else if(selectedTalent==i && CanUpgradeTalent(i)) BuyTalent(i);
                else ShowTalent(i);
            };
            node.name="Talent "+(i+1);
            ui.Box(node.transform,5,5,234,100,TalentFill(i),"Frame");
            ui.Box(node.transform,14,15,78,80,Color.Lerp(Ink,accent,.12f),"Frame");
            TalentIcon(node.transform,i,20,21,68);
            Fit(ui.Label(node.transform,"",104,9,128,48,32,White),Caption(i),32,14);
            treeLevels[i]=ui.Label(node.transform,"",104,54,128,42,22,Pale);
            treeArrows[i]=ui.Box(node.transform,64,68,30,30,Gold,"Upgrade");
        }

        bool CanUpgradeTalent(int id) => run.Revealed(id) && run.ranks[id]<Caps[id] && run.Crystals>0;


        void RefreshAutoTalent()
        {
            autoTalentButton.gameObject.SetActive(run.AutoUpgradeUnlocked);
            autoTalentLabel.text=run.autoTalent?"自动加点：开":"自动加点：关";
        }

        void FocusCurrent()
        {
            if(selectedTalent>=0) tree.PanTo(TalentPoint(selectedTalent));
        }

        int selectedTalent;

        bool HiddenByFold(int id)
        {
            for(int p=TalentParent[id];p>=0;p=TalentParent[p])
                if(folded[p]) return true;
            return false;
        }

        void ToggleBranch(int id)
        {
            sound.Toggle();
            tree.StopPan();
            folded[id]=!folded[id];
            RefreshTree();
            ShowTalent(id);
            if(!folded[id]) RevealChildren(id);
        }

        void RevealChildren(int id)
        {
            var view=((RectTransform)tree.transform).rect;
            float zoom=tree.map.localScale.x;
            var center=(view.center-tree.map.anchoredPosition)/zoom;
            var space=Vector2.Max(Vector2.zero,view.size/(2*zoom)-new Vector2(140,75));
            var lo=Vector2.positiveInfinity;
            var hi=Vector2.negativeInfinity;
            for(int i=0;i<nodes.Length;i++)
            {
                if(TalentParent[i]!=id || !nodes[i] || !nodes[i].gameObject.activeSelf) continue;
                var point=TalentPoint(i);
                lo=Vector2.Min(lo,point);
                hi=Vector2.Max(hi,point);
            }
            // Keep the parent in view only when it fits alongside the new cards.
            var parent=TalentPoint(id);
            float Include(float p,float min,float max,float half) =>
                Mathf.Max(p,max)-Mathf.Min(p,min)<=2*half ? p : Mathf.Clamp(p,min,max);
            var anchor=new Vector2(Include(parent.x,lo.x,hi.x,space.x),Include(parent.y,lo.y,hi.y,space.y));
            lo=Vector2.Min(lo,anchor);
            hi=Vector2.Max(hi,anchor);
            float FitAxis(float current,float min,float max,float half) =>
                max-min>2*half ? (min+max)/2 : Mathf.Clamp(current,max-half,min+half);
            var target=new Vector2(FitAxis(center.x,lo.x,hi.x,space.x),FitAxis(center.y,lo.y,hi.y,space.y));
            if(target!=center) tree.PanTo(target);
        }

        void RefreshTree(bool initial=false,bool rankChanged=false)
        {
            RefreshAutoTalent();
            treeBalance.text="灵感菇  "+Number(run.Crystals)+" 个";
            hasAvailableTalent=false;
            System.Span<float> delay=stackalloc float[Caps.Length];
            delay.Fill(-1);
            tree.minPoint=tree.maxPoint=Vector2.zero;
            for(int i=0;i<Caps.Length;i++)
            {
                if(!run.Revealed(i)) continue;
                // Folding must not clamp the camera to a smaller map mid-transition.
                var point=TalentPoint(i);
                tree.minPoint=Vector2.Min(tree.minPoint,point);
                tree.maxPoint=Vector2.Max(tree.maxPoint,point);
                bool visible=!HiddenByFold(i);
                if(!nodes[i])
                {
                    if(!visible) continue;
                    MakeTalentNode(i);
                    branchShown[i]=initial;
                    branchProgress[i]=initial?1:0;
                }
                if(branchShown[i]!=visible)
                {
                    branchShown[i]=visible;
                    delay[i]=0;
                }
                if(!visible) continue;
                bool full=run.ranks[i]>=Caps[i];
                if(!full) hasAvailableTalent=true;
                nodes[i].Paint(full?Color.Lerp(Accent(i),Ink,.48f):Accent(i));
                treeArrows[i].enabled=CanUpgradeTalent(i);
                treeLevels[i].text=full?"已满级":run.ranks[i]==0?"学习":run.ranks[i]+" / "+Caps[i];
                treeLevels[i].color=full?Gold:treeArrows[i].enabled?White:Pale;
            }
            AnimateBranches(delay);
            tree.Clamp();
            if(selectedTalent<0 || selectedTalent>=nodes.Length || !nodes[selectedTalent] || !branchShown[selectedTalent]) ShowTalent(-1);
            else if(rankChanged || !details || canSpend!=(run.Crystals>0))
                ShowTalent(selectedTalent);
        }

        bool canSpend;

        void PositionSelection() => selection.rectTransform.anchoredPosition=
            TalentPoint(selectedTalent)+new Vector2(-130,63);

        void ShowTalent(int id)
        {
            if(details)
            {
                details.gameObject.SetActive(false);
                if(Application.isPlaying) Destroy(details.gameObject);
                else DestroyImmediate(details.gameObject);
            }
            canSpend=run.Crystals>0;
            selectedTalent=id;
            run.treeSelection=id+1;
            selection.enabled=id>=0;
            progressHint.enabled=id<0;
            progressHint.text=!hasAvailableTalent?"全部天赋已满级":"学会前置天赋，解锁下一段分支\n每升一级消耗 1 个灵感菇";
            if(id<0)
            {
                details=null;
                return;
            }
            PositionSelection();
            var card=details=Area(talentPanel,"TalentDetails",0,16,0,-16);
            card.anchorMin=Vector2.zero;
            card.anchorMax=Vector2.one;
            TalentIcon(card,id,18,24,70);
            Fit(ui.Label(card,"",100,12,TalentWidth-110,54,32,Accent(id),TextAnchor.MiddleLeft),Caption(id),32,18);
            ui.Label(card,run.ranks[id]+" / "+Caps[id]+" 级",100,64,124,36,22,Pale,TextAnchor.MiddleLeft);
            if(run.ranks[id]>0 && System.Array.IndexOf(TalentParent,id)>=0)
            {
                var toggle=Button(card,224,61,114,46,Blue,()=>ToggleBranch(id));
                ui.Label(toggle.transform,folded[id]?"展开分支":"收起分支",0,0,114,46,21,White);
            }
            ui.Box(card,18,119,TalentBody,2,Blue);
            var description=ui.Label(card,"",18,125,TalentBody,88,20,White,TextAnchor.MiddleLeft);
            bool learned=run.ranks[id]>0, max=run.ranks[id]>=Caps[id];
            description.horizontalOverflow=HorizontalWrapMode.Wrap;
            if(id>=RhythmStart)
            {
                var talent=MiningTalents[id-RhythmStart];
                description.text=talent.trigger+"，每级石头产量 +"+talent.percent+"%。"+
                    (id<RhythmStart+4?"每 5 次配石为一轮。":"");
                int rank=run.ranks[id];
                ui.Label(card,"现在  +"+rank*talent.percent+"%",10,252,TalentWidth-20,42,22,White);
                if(!max) ui.Label(card,"升级后  +"+(rank+1)*talent.percent+"%",10,296,TalentWidth-20,42,22,Green);
            }
            else if(id<BandStart)
            {
                description.text=TalentHelp[id];
                ShowComparison(card,id,max?0:1);
            }
            else
            {
                description.text=id>=MemberStart ? $"{Bands[TalentBand(id)]}\n招募后，每级让个人加成提高 20%。" :
                    "每级让这支乐队所有成员的个人加成提高 10%。";
                int member=id-MemberStart;
                int count=member<0?0:run.members[member];
                string Example(QuarryRun state) => member<0 ? $"全员加成 +{10*state.ranks[id]}%" :
                    MemberEffect(state,member,Mathf.Max(1,count));
                ui.Label(card,member<0?"乐队效果":count==0?"按招募 1 次计算":"已招募 ×"+Number(count),12,216,TalentWidth-24,34,20,Pale);
                Fit(ui.Label(card,"",10,252,TalentWidth-20,42,22,White),"现在  "+Example(run),22,14);
                if(!max) Fit(ui.Label(card,"",10,296,TalentWidth-20,42,22,Green),"升级后  "+Example(TalentSample(id,1)),22,14);
            }
            int y=16;
            var actions=Area(card,"Actions",0,0,TalentWidth,0);
            actions.anchorMin=actions.anchorMax=Vector2.zero;
            ui.Box(actions,18,0,TalentBody,2,Blue);
            if(max || !canSpend)
                ui.Label(actions,max?"已满级":"还差 1 个灵感菇",18,y,TalentBody,60,22,Gold);
            else
                ActionButton(actions,(learned?"升级":"学习")+"  ·  1 个灵感菇",18,y,TalentBody,()=>BuyTalent(id),true);
            y+=72;
            actions.sizeDelta=new Vector2(TalentWidth,y+14);
            actions.anchoredPosition=new Vector2(0,y+14);
        }

        void BuyTalent(int id)
        {
            bool learned=run.ranks[id]>0;
            if(!run.Learn(id)) return;
            sound.Talent();
            if(!learned) FinishUnlock(id,1);
            else Refresh();
            RefreshTree(rankChanged:true);
            if(!learned && System.Array.IndexOf(TalentParent,id)>=0) RevealChildren(id);
        }

        QuarryRun TalentSample(int id,int price)
        {
            var sample=new QuarryRun {
                levels=(int[])run.levels.Clone(), ranks=(int[])run.ranks.Clone(),
                cleared=run.cleared
            };
            if(price>0) sample.ranks[id]++;
            return sample;
        }

        string TalentExample(QuarryRun s,int id,int tool,out double? stones)
        {
            stones=null;
            for(int i=1;i<=3;i++)
                if((tool & (1<<i))!=0) s.levels[i]=Mathf.Max(1,s.levels[i]);
            switch(id)
            {
                case 2: return "每砸 "+s.Interval+" 下炸一次";
                case 8: stones=s.Stat(3); return "狂热 "+s.Duration.ToString("0.##")+" 秒";
                case 10: return "狂热所需进度："+s.HeatGoal+" 点";
                case 12: stones=s.Cost(0,10); return "";
                case 14: return "满载进度 +"+(s.Scout?2:1)+"/4";
                case 48: return "每 100 次平均 "+(s.RareWeight()/10)+" 次";
                case 50: return (s.ranks[50]>0?100:s.RareWeight()/10)+"%";
            }

            // Full 5 x 3 valley, one fixed spot. Trigger the event described on the card.
            if(id is 1 or 3 or 25 or 27 or 32 or 36 or 40 or 44) s.strikes=s.Interval-1;
            if(id is 6 or 29 or 33 or 40 or 44) s.depth=3;
            if(id is 9 or 11 or 26 or 27 or 34 or 37 or 43) s.frenzy=s.Duration;
            if(id is 18 or 19 or 20 or 21 or 22 or 42) s.combo=4;
            if(id is 7 or 23) s.resonance=s.ranks[id]>0?2:0;
            if(id is 38 or 41) s.pursuit=s.ranks[38]>0;
            if(id is 13 or 15 or 28 or 30 or 31 or 35 or 39 or 43)
            {
                // Fill the first three slots with the same equipment, not saved cargo.
                for(int i=0;i<3;i++) s.ForecastStrike(1,false,1);
            }
            // A cart filling on a normal drilling turn would hide the bonus of talent 31.
            if(id==31) s.depth=0;
            for(int i=0;i<4;i++) s.spent[i]=s.Stock(i);
            if(id is 11 or 34 or 37) s.spent[3]--;
            if(id==45 && s.ranks[45]>0) s.echo=Hammer|Beam;
            if(id==46) s.echo=Erupt|Hammer|Beam;
            if(id==47) s.echo=Magnet|Beam;
            bool fifth=s.combo==4;
            int mask=s.Chain(s.NextEffects(fifth));
            int live=(1<<VeinCount)-1;
            int hits=FootprintFor(s,1,5,3,mask,live,0);
            float seconds=id==17?(float)(1/s.TapRate()):1;
            var hit=s.ForecastStrike(seconds,fifth || hits==live,MiningQuality(hits));
            if(id is 21 or 24 or 25 or 29) return "狂热进度 +"+(100*s.heat/s.HeatGoal).ToString("0.##")+"%";
            hit.ore=id==51?2:id==52?3:0;
            hit.oreBonus=s.OreBonus(hit.ore);
            hit.echoed=id==53 && s.ranks[53]>0;
            stones=hit.Total;
            if((id>=32 && id<48) || id is 1 or 3 or 6 or 11 or 13 or 15 or 19 or 27 or 31)
                return "砸碎 "+CountBits(hits)+" 格";
            return "";
        }

        void ShowComparison(RectTransform card,int id,int price)
        {
            const int cart=1<<1, drill=1<<2, mine=1<<3;
            int tool=id switch {
                3 or 31 or 47 => cart|drill,
                13 or 14 or 15 or 28 or 30 or 35 or 43 => cart,
                4 or 5 or 6 or 7 or 29 or 33 or 36 or 40 or 41 or 44 or 45 => drill,
                8 or 11 or 27 or 34 or 42 => mine,
                37 or 39 => cart|mine,
                46 => drill|mine,
                _=>0
            };
            var before=TalentSample(id,0);
            var after=price>0?TalentSample(id,price):null;
            string example=TalentExamples[id];
            string missing="";
            for(int i=1;i<=3;i++)
                if((tool & (1<<i))!=0 && run.levels[i]==0)
                    missing+=(missing.Length==0?"":"、")+Tools[i];
            if(missing.Length>0) example+=" · "+missing+"按1级";
            var title=ui.Label(card,"",12,216,TalentWidth-24,34,20,Pale);
            Fit(title,example,20,15);
            string current=TalentExample(before,id,tool,out var oldStones);
            double? newStones=null;
            string upgraded=after==null?null:TalentExample(after,id,tool,out newStones);
            string green=ColorUtility.ToHtmlStringRGB(Green);
            string Gain(string text) => $"<color=#{green}>{text}</color>";
            void Line(string text,int y,int size)
            {
                var label=ui.Label(card,"",10,y,TalentWidth-20,42,size,White);
                label.supportRichText=true;
                Fit(label,text,size,15);
            }

            if(oldStones.HasValue)
            {
                string amount=run.StoneNumber(oldStones.Value)+"块";
                if(newStones.HasValue)
                {
                    // Subtract before formatting: the displayed 万/亿 values are abbreviated.
                    double change=newStones.Value-oldStones.Value;
                    string delta=id==12 && change<0?"少花"+run.StoneNumber(-change):
                        (change>=0?"+":"-")+run.StoneNumber(System.Math.Abs(change));
                    string result=run.StoneNumber(newStones.Value)+"块 ("+delta+"块)";
                    amount+=" → "+(change<0 && id!=12?result:Gain(result));
                }
                else amount="现在 "+amount;
                string note=current;
                if(current.Length>0 && upgraded!=null && current!=upgraded) note+=" → "+Gain(upgraded);
                Line(amount,note.Length==0 && after!=null?272:252,26);
                if(note.Length>0) Line(note,296,20);
                return;
            }
            Line((after==null?"现在":"升级前")+"  "+current,252,22);
            if(after!=null) Line(Gain("升级后  "+upgraded),296,22);
        }

        static readonly string[] TalentExamples={
            "平时配出铁矿","炸开铁矿时","炸开一片石头","炸开铁矿时",
            "平时配出铁矿","平时配出铁矿","开钻时配出铁矿","钻完一排后再配出铁矿",
            "平时每次存下的石头","狂热时配出铁矿","进入狂热","喷发时配出铁矿",
            "配石串力连升 10 级要花的石头","满载时配出铁矿","大丰收时","满载时配出铁矿",
            "平时配出铁矿","最快连点时配出铁矿","第五下配出铁矿","第五下配出铁矿",
            "第五下配出铁矿","第五下大丰收","第五下配出铁矿","大丰收后再配出铁矿",
            "平时配一次矿","炸开石头时","狂热时配出铁矿","狂热时炸开铁矿",
            "满载时配出铁矿","开钻时","满载时配出铁矿","满载时配出铁矿",
            "炸开铁矿时","开钻时配出铁矿","喷发时配出铁矿","满载吸矿时",
            "炸开铁矿时","喷发时配出铁矿","大丰收后再配出铁矿","满载吸矿时",
            "炸开和开钻一起配出铁矿","大丰收后再配出铁矿","第五下配出铁矿","狂热时满载吸矿",
            "炸开和开钻一起配出铁矿","炸开和开钻后再配出铁矿","喷发、炸开和开钻配出铁矿","吸矿和开钻一起配出铁矿",
            "配出紫晶或更高","平时配出铁矿","连出五次铁矿后配出紫晶或更高",
            "平时配出紫晶","平时配出黄金","配出黄金后再配出铁矿"
        };


        static readonly string[] TalentHelp={
            "凑企鹅前倾配石时，每次都能多得石头，不用连配。",
            "第一次学会时，能炸开更大一片。再升级，炸开时配出的石头更多。",
            "每升一级，就能少配一次矿，更快炸开一片石头。",
            "重击时额外吸矿。满载和开钻的进度各多算一次。",
            "解锁鬼脑后，每次配石都能从鬼脑多拿石头。",
            "提高鬼脑每次配石额外给的石头数量。",
            "开钻时收益更高。第 1 级还能多清一列。",
            "开钻后两次配石多得石头。期间再开钻，还会炸开一片石头。",
            "狂热延长 1 秒。圣杯平时也能多存石头，进入狂热时一起发放。",
            "狂热期间，每次配石都能多得石头。",
            "配石时更容易进入狂热，进入后每次配石都能多得石头。",
            "突破矿层就能进入狂热。喷发时清空全场。",
            "升级工具时，花的石头更少。",
            "每次配石积累的石头更多，吸矿时也能多吸一格。",
            "大丰收时，满载的进度多算一次。",
            "满载的奖励提高 50%，吸矿格数翻倍。",
            "配石更快，所有工具每次都能多得石头。",
            "连点越快，每次配出的石头越多。",
            "连配五下，第五下能多得石头。",
            "连着配五下，第五下一定会炸开一片石头。",
            "连配五下或清空全场就有大丰收。每次大丰收都能多得石头。",
            "大丰收时，狂热进度涨得更快。",
            "大丰收时，只有配石本身增产，其他工具不加。",
            "大丰收后，接下来两次配石都能多得石头。",
            "每次配石都能更快进入狂热。",
            "重击时额外增加狂热进度。",
            "狂热期间，配石更快。",
            "狂热期间，重击能多得石头，还会触发喷发。",
            "每级让满载奖励提高 12%。",
            "开钻清掉一排时，额外增加狂热进度。",
            "满载触发时，额外加一次基础配石串力。",
            "满载或吸矿时，同时开钻清掉一排。",
            "重击炸开石头时，对面也会炸出一个十字。",
            "开钻时，还会沿两条斜线一起钻。",
            "喷发时，还能再炸开一片石头。",
            "吸矿时，连旁边的矿石也一起收走。",
            "重击炸开石头时，还会开钻清掉一排。",
            "喷发时，还会自动吸矿。",
            "大丰收后再配一次，必定炸开一片石头。",
            "满载或吸矿时，同时触发喷发。",
            "重击和开钻同时触发时，这一排的两头都会炸开。",
            "大丰收后再配一次矿，会开钻清掉一排。",
            "连着配五下，第五下会触发喷发。",
            "狂热期间，每次吸矿都会炸开一片石头。",
            "重击炸开石头时，若同时开钻，四个角都会炸开。",
            "一下带出两种或更多技能，下一次配石就会再发动一次这些技能。",
            "喷发时，若还有两种技能一起发动，就能一次清空全场。",
            "吸矿时还有其他技能一起发动，余下五格以内就能全收。",
            "配出紫晶、黄金和赤霞石的机会更多。",
            "配出铁矿时，这一下多得石头。",
            "连着配出五次铁矿，下一次最少也能配出紫晶。",
            "配出紫晶、黄金或赤霞石，都能得到更多石头。",
            "配出黄金或赤霞石，多得基础收益的一半。",
            "配出黄金或赤霞石后，下一次配石能得到双倍石头。",
        };
    }
}

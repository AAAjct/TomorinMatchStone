using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static PenguinQuarry.QuarryRun;
using static PenguinQuarry.QuarryUI;
using Random = UnityEngine.Random;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        static readonly string[] Modes = { "连镐碎岩", "琥珀配对", "溪谷接晶", "连锁爆破", "紫晶点灯", "星轨一笔画" };
        bool Practice => !run.CanMine(region);
        int region, round;
        RectTransform board, play;
        Text boardTitle;
        float restartAt, hintAt;

        void Map()
        {
            var panel = Open("矿区地图",900,536);
            for (int i=0;i<6;i++)
            {
                int id=i;
                int x=38+i%3*278, y=88+i/3*213;
                Transform card=i==region ? ui.Box(panel,x,y,266,201,Steel,"Frame").transform :
                    Button(panel,x,y,266,201,Blue,()=>{ EnterZone(id); Close(); }).transform;
                var art = ui.Art(card,regions,8,7,250,111);
                art.uvRect = Tile(i,true);
                ui.Label(card,Regions[i],0,65,266,46,28,White,TextAnchor.MiddleCenter,2);
                ui.Label(card,Modes[i],0,118,266,40,22,White);
                bool unlocked=run.CanMine(i);
                string tag = unlocked ? (i==region ? "当前矿区" : "去这里") :
                    "第 "+(i*6+1)+" 层解锁  ·  "+(i==region ? "试玩中" : "可试玩");
                ui.Label(card,tag,0,154,266,36,18,!unlocked?Pale:i==region?Gold:Green);
            }
        }

        static Rect Tile(int i,bool preview=false)
        {
            float h = preview ? .355f : .5f;
            return new Rect(i%3/3f,(i<3?.75f:.25f)-h/2,1f/3,h);
        }

        void EnterZone(int id)
        {
            if (play) { play.gameObject.SetActive(false); Destroy(play.gameObject); }
            EndImpact();
            ResetMiningTotal();
            foreach(var mote in motes) mote.gameObject.SetActive(id!=0);
            AnimateAction(1);
            practiceStep=0;
            trialFired=false;
            miningHold=null;
            region=id;
            if (run.CanMine(id)) run.selectedZone=id+1;
            round=0;
            lastReward=clock;
            lastTap=-1;
            lastTempo=0;
            restartAt=0;
            toastUntil=0;
            message.enabled=false;
            var bg=landscape.GetComponent<RawImage>();
            bg.texture=id==0 ? valley : regions;
            bg.uvRect=id==0 ? new Rect(0,0,1,1) : Tile(id);
            boulder.gameObject.SetActive(id==0);
            play=Area(board,Modes[id],0,0,480,390);
            if (id!=0)
            {
                ui.Box(play,0,0,480,390,Panel,"Frame");
                boardTitle=ui.Label(play,Modes[id],8,3,464,47,22,Gold);
            }
            if (id==0)
            {
                ResetVeins();
                var target=Bind(ui.Box(play,-145,0,630,390,Clear),null);
                target.press=()=>
                {
                    Mine(LocalPointer());
                    if (Pointer.current is Mouse)
                    {
                        miningHold=(RectTransform)target.transform;
                        repeatAt=clock+.25f;
                    }
                };
                target.release=()=>miningHold=null;
            }
            if (id==1) MakeCards();
            if (id==2) MakeRiver();
            if (id==3) MakeBlast();
            if (id==4) MakeLights();
            if (id==5) MakeStars();
            NewRound();
        }

        void NewRound()
        {
            restartAt=0;
            round++;
            hintAt=clock+(run.Scout?2:6);
            switch(region)
            {

                case 1: Shuffle(); break;
                case 2: Drop(); break;
                case 3: Scatter(); break;
                case 4: Scramble(); break;
                case 5: Constellation(); break;
            }
        }

        void TickZone(float dt)
        {
            if (run.Seal && !Practice) return;
            if (restartAt>0)
            {
                if (clock>=restartAt) NewRound();
                return;
            }
            switch(region)
            {
                case 0:
                    if (miningHold) RepeatMining();
                    if (Keyboard.current?.spaceKey.wasPressedThisFrame==true) Mine(KeyStrike);
                    break;
                case 1:
                    if (hideAt>0 && clock>=hideAt) Cover();
                    break;
                case 2: River(dt); break;
                case 3: Detonate(); break;
                case 4:
                    if (clock>hintAt) HintLamp();
                    break;
                case 5:
                    if (clock>hintAt) HintStar();
                    Trace();
                    break;
            }
        }

        // 1. Resolve on press, even if the previous swing has not recovered.
        const int VeinCount=15;
        int oreLeft;
        static Vector2 Vein(int i) => new Vector2(109+62*(i%5),151+58*(i/5));
        void ResetVeins()
        {
            oreLeft=(1<<VeinCount)-1;
        }
        RectTransform miningHold;
        float repeatAt;

        void RepeatMining()
        {
            var mouse=Mouse.current;
            if (mouse==null || !mouse.leftButton.isPressed ||
                !RectTransformUtility.RectangleContainsScreenPoint(miningHold,mouse.position.ReadValue()))
            {
                miningHold=null;
                return;
            }
            // The first repeat distinguishes a hold from a click. TryTap gates every swing.
            if (clock>=repeatAt) Mine(LocalPointer());
        }

        static readonly Vector2 KeyStrike=new Vector2(182,192);
        static int ClosestVein(Vector2 at,int remaining)
        {
            int target=0;
            float best=float.MaxValue;
            for(int i=0;i<VeinCount;i++)
            {
                if((remaining&(1<<i))==0) continue;
                float dist=(at-Vein(i)).sqrMagnitude;
                if(dist<best) { best=dist; target=i; }
            }
            return target;
        }

        static double MiningQuality(int hits) => 1+.035*(CountBits(hits)-1);
        float lastTap=-1;
        void Mine(Vector2 at)
        {
            // Reject before spending a skill, changing ore, playing effects or accruing heat.
            if (dialog || region!=0 || run.Seal || !run.TryTap(clock)) return;
            at.x=Mathf.Clamp(at.x,80,370);
            at.y=Mathf.Clamp(at.y,108,302);
            if(oreLeft==0) ResetVeins();
            int target=ClosestVein(at,oreLeft);
            int powers=Cast(Vein(target));
            int hits=Footprint(target,5,3,powers,oreLeft);
            for(int i=0;i<VeinCount;i++)
            {
                if((hits&(1<<i))==0) continue;
                Burst(Vein(i)+new Vector2(338,300),false);
            }
            oreLeft&=~hits;
            Reward(MiningQuality(hits),run.combo==4 || oreLeft==0,at);
        }

        // 2. Matching pairs. Mismatches stay visible briefly, then turn back over.
        readonly int[] deck=new int[12];
        readonly QuarryButton[] cards=new QuarryButton[12];
        readonly RawImage[] faces=new RawImage[12];
        readonly Text[] backs=new Text[12];
        int first, second, pairs, tries, cardCount;
        float hideAt;
        void MakeCards()
        {
            for (int i=0;i<12;i++)
            {
                int index=i;
                cards[i]=Button(play,22+110*(i%4),51+109*(i/4),102,101,Blue,()=>Flip(index));
                faces[i]=ui.Icon(cards[i].transform,0,11,9,80);
                backs[i]=ui.Label(cards[i].transform,"?",0,0,102,95,37,Gold);
            }
        }
        void Shuffle()
        {
            first=second=-1;
            tries=pairs=0;
            cardCount=(round+run.cleared)%3==0 ? 8 : 12;
            for (int i=0;i<cardCount;i++)
            {
                int j=Random.Range(0,i+1);
                deck[i]=deck[j]; deck[j]=i/2;
            }
            for (int i=0;i<12;i++)
            {
                cards[i].gameObject.SetActive(i<cardCount);
                if (i>=cardCount) continue;
                var rt=(RectTransform)cards[i].transform;
                rt.anchoredPosition=new Vector2(22+110*(i%4),-(cardCount==8?98:51)-109*(i/4));
                faces[i].uvRect=new Rect(deck[i]%3/3f,deck[i]<3?.5f:0,1f/3,.5f);
                Face(i,true);
            }
            boardTitle.text="琥珀配对  ·  "+cardCount/2+" 对";
            hideAt=clock+(run.Scout?3:1.65f);
        }
        void Face(int i,bool open)
        {
            faces[i].enabled=open;
            backs[i].enabled=!open;
            cards[i].Paint(open?Hex("1E6370"):Blue);
        }
        void Cover()
        {
            if (first<0) for(int i=0;i<cardCount;i++) Face(i,false);
            else { Face(first,false); Face(second,false); }
            hideAt=0;
            first=second=-1;
            boardTitle.text="配对   "+pairs+" / "+cardCount/2;
        }
        void Flip(int i)
        {
            if (restartAt>0 || hideAt>0 || faces[i].enabled) return;
            if(Automatic!=0)
            {
                int hidden=0;
                for(int j=0;j<cardCount;j++) if(!faces[j].enabled || j==first) hidden|=1<<j;
                Vector2 pos=new Vector2(73+110*(i%4),(cardCount==8?148:101)+109*(i/4));
                int selected=Footprint(i,4,cardCount/4,Cast(pos),hidden);
                if(first>=0) selected|=1<<first;
                int symbols=0;
                for(int j=0;j<cardCount;j++) if((selected&(1<<j))!=0) symbols|=1<<deck[j];
                for(int j=0;j<cardCount;j++)
                {
                    if((hidden&(1<<j))==0 || (symbols&(1<<deck[j]))==0) continue;
                    Face(j,true);
                    Burst(new Vector2(411+110*(j%4),(cardCount==8?448:401)+109*(j/4)),false);
                }
                first=-1;
                int found=CountBits(symbols);
                pairs+=found;
                tries++;
                FinishPair(pos,found);
                return;
            }
            Face(i,true);
            if (first<0) { first=i; sound.Tap(); return; }
            tries++;
            if (deck[i]!=deck[first])
            {
                second=i; hideAt=clock+.73f;
                boardTitle.text="配对   "+pairs+" / "+cardCount/2;
                sound.Tap();
                return;
            }
            first=-1;
            pairs++;
            FinishPair(new Vector2(73+110*(i%4),(cardCount==8?148:101)+109*(i/4)),1);
        }

        void FinishPair(Vector2 pos,int found)
        {
            bool complete=pairs==cardCount/2;
            boardTitle.text=complete?"全部配对！":"配对   "+pairs+" / "+cardCount/2;
            if (complete) restartAt=clock+.9f;
            Reward((complete?1.65:1.1)+.09*(found-1),complete || tries<=pairs+1,pos);
        }

        // 3. Move a cart between the lanes. Input is required for every catch.
        RectTransform cart, crystal;
        readonly RawImage[] stream=new RawImage[5];
        int initialLane;
        float laneX, fall;
        int lane, cartLane, chain;
        void MakeRiver()
        {
            for (int i=0;i<5;i++)
            {
                int id=i;
                Bind(ui.Box(play,16+90*i,59,89,301,i%2==0?Blue:Hex("224566"),"Frame"),()=>cartLane=id);
            }
            ui.Box(play,18,341,444,6,Steel);
            for(int i=0;i<5;i++) stream[i]=ui.Icon(play,4,0,0,46);
            crystal=ui.Icon(play,4,0,0,62).rectTransform;
            cart=ui.Icon(play,1,0,274,94).rectTransform;
            lane=cartLane=2;
            laneX=240;
            chain=0;
        }
        void Drop()
        {
            initialLane=cartLane;
            lane=(cartLane+Random.Range(1,5))%5;
            crystal.gameObject.SetActive(true);
            fall=0;
            boardTitle.text="溪谷接晶  ·  已接住 "+chain+" 颗";
        }
        void River(float dt)
        {
            var key=Keyboard.current;
            if (key?.leftArrowKey.wasPressedThisFrame==true || key?.aKey.wasPressedThisFrame==true) cartLane=Mathf.Max(0,cartLane-1);
            else if (key?.rightArrowKey.wasPressedThisFrame==true || key?.dKey.wasPressedThisFrame==true) cartLane=Mathf.Min(4,cartLane+1);
            else if (Pointer.current!=null && Pointer.current.delta.ReadValue().sqrMagnitude>.1f)
            {
                var pos=LocalPointer();
                if (pos.x>=15 && pos.x<=465 && pos.y>=45 && pos.y<=385) cartLane=(int)Mathf.Clamp((pos.x-15)/90,0,4);
            }
            laneX=Mathf.MoveTowards(laneX,60+cartLane*90,dt*650);
            cart.anchoredPosition=new Vector2(laneX-47,-274);
            int effects=Automatic;
            fall=Mathf.Min(1,fall+dt*((effects&Erupt)!=0?1.8f:.54f));
            float x=60+90*lane;
            crystal.anchoredPosition=new Vector2(x-31,-55-fall*219);
            int range=(effects&Magnet)!=0?(2+run.ranks[13])*(1+run.ranks[15]):(effects&Hammer)!=0?1+Mathf.Min(run.ranks[1],1):0;
            if((effects&(Erupt|Beam))!=0) range=4;
            int sweep=Footprint(lane,5,1,effects,31);
            for(int i=0;i<5;i++)
            {
                stream[i].enabled=i!=lane && (sweep&(1<<i))!=0;
                stream[i].rectTransform.anchoredPosition=new Vector2(37+90*i,-62-fall*219);
            }
            if(fall<1 || cartLane==initialLane || (Mathf.Abs(cartLane-lane)>range && (sweep&(1<<cartLane))==0) ||
               Mathf.Abs(60+cartLane*90-laneX)>6) return;
            var hit=new Vector2(x,286);
            int skills=Cast(hit);
            crystal.gameObject.SetActive(false);
            for(int i=0;i<5;i++)
            {
                if(!stream[i].enabled) continue;
                stream[i].enabled=false;
                Launch(new Vector2(398+90*i,586),false,true);
            }
            if((skills&Erupt)!=0) chain+=2;
            chain++;
            bool haul=chain%3==0 || (skills&Erupt)!=0;
            boardTitle.text=haul?"满车！  三连收获":"接住了！";
            restartAt=clock+.48f;
            Reward((haul?1.68:1)+.07*(CountBits(sweep)-1),haul,hit);
        }

        Vector2 LocalPointer()
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board,Pointer.current.position.ReadValue(),null,out var p);
            return new Vector2(p.x,-p.y);
        }
    }
}
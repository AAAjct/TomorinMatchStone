using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using static PenguinQuarry.QuarryUI;
using static PenguinQuarry.QuarryRun;
using Random = UnityEngine.Random;

namespace PenguinQuarry
{
    public sealed partial class QuarryGame
    {
        // 4. Place up to three charges. Every orange core detonates its own cross.
        readonly QuarryButton[] rocks=new QuarryButton[20];
        readonly int[] deposits=new int[20];
        readonly RawImage[] shards=new RawImage[20];
        readonly Image[] cores=new Image[20];
        readonly int[] order=new int[20];
        int charges, length, exploded, chainCores;
        float detonateAt;
        void MakeBlast()
        {
            for (int i=0;i<20;i++)
            {
                int index=i;
                rocks[i]=Button(play,25+87*(i%5),53+81*(i/5),80,75,Blue,()=>Blast(index));
                shards[i]=ui.Icon(rocks[i].transform,4,9,4,62);
                cores[i]=ui.Box(rocks[i].transform,17,14,46,46,Gold,"Star");
            }
        }
        void Scatter()
        {
            charges=3;
            length=exploded=0;
            for (int i=0;i<20;i++) deposits[i]=Random.value<.42f ? 2 : 1;
            for (int i=0;i<4;i++) deposits[i*5+Random.Range(0,5)]=3;
            for (int i=0;i<20;i++)
            {
                rocks[i].Paint(deposits[i]==3 ? Hex("AA432D") : Blue);
                shards[i].enabled=deposits[i]!=3;
                cores[i].enabled=deposits[i]==3;
                shards[i].uvRect=new Rect(deposits[i]==1?2f/3:1f/3,0,1f/3,.5f);
            }
            boardTitle.text="剩余 3 炮";
        }
        static int Cross(int i,int width,int height)
        {
            int mask=1<<i;
            if (i%width!=0) mask|=1<<(i-1);
            if (i%width!=width-1) mask|=1<<(i+1);
            if (i>=width) mask|=1<<(i-width);
            if (i<width*(height-1)) mask|=1<<(i+width);
            return mask;
        }
        void Blast(int index)
        {
            if (restartAt>0 || length>0 || deposits[index]==0) return;
            charges--;
            chainCores=0;
            int live=0, blue=0, coresMask=0;
            for(int i=0;i<20;i++)
            {
                if(deposits[i]!=0) live|=1<<i;
                if(deposits[i]==2) blue|=1<<i;
                if(deposits[i]==3) coresMask|=1<<i;
            }
            int skills=Cast(new Vector2(65+87*(index%5),90+81*(index/5)));
            int visited=0, wave=Cross(index,5,4)|Footprint(index,5,4,skills,live & ~Cross(index,5,4),blue);
            if((skills&Erupt)!=0) wave|=coresMask;
            while (wave!=0)
            {
                int next=0;
                for (int i=0;i<20;i++)
                {
                    if ((wave & (1<<i))==0 || deposits[i]==0) continue;
                    visited|=1<<i;
                    order[length++]=i;
                    if (deposits[i]==3) { chainCores++; next|=Cross(i,5,4); }
                }
                wave=next & ~visited;
            }
            detonateAt=clock;
            exploded=0;
        }

        void Detonate()
        {
            if (clock<detonateAt || length==0) return;
            int i=order[exploded++];
            detonateAt=clock+(length>9?.038f:.065f);
            var pos=new Vector2(65+87*(i%5),90+81*(i/5));
            Burst(pos+new Vector2(338,300),deposits[i]==3);
            sound.Strike(deposits[i]==3);
            shards[i].enabled=cores[i].enabled=false;
            rocks[i].Paint(Ink);
            boardTitle.text="连锁爆破  ×"+exploded;
            if (exploded<length) return;
            int weight=0;
            for(int j=0;j<length;j++) { weight+=deposits[order[j]]; deposits[order[j]]=0; }
            bool clear=System.Array.TrueForAll(deposits,x=>x==0);
            bool great=weight>=10 || clear;
            double multiplier=.5+.063*weight+(clear?.8:0);
            length=0;
            boardTitle.text=clear?"全清！  满矿暴击":chainCores+" 重连锁  ·  剩余 "+charges+" 炮";
            if (clear || charges==0) restartAt=clock+.85f;
            Reward(multiplier,great,pos);
        }

        // 5. Generate backwards from a solved board; the XOR difference is also a solution.
        readonly QuarryButton[] lamps=new QuarryButton[9];
        readonly Image[] lights=new Image[9];
        int lit, solution, moves, targetMoves, locked;
        void MakeLights()
        {
            for (int i=0;i<9;i++)
            {
                int index=i;
                lamps[i]=Button(play,73+(i%3)*114,56+(i/3)*107,106,99,Blue,()=>Toggle(index));
                lights[i]=ui.Box(lamps[i].transform,25,20,56,56,Gold,"Star");
            }
        }
        void Scramble()
        {
            lit=511;
            locked=solution=moves=0;
            targetMoves=2+(round+run.cleared)%4;
            for (int n=0;n<targetMoves;n++)
            {
                int index;
                do index=Random.Range(0,9); while((solution&(1<<index))!=0);
                solution|=1<<index;
                lit^=Cross(index,3,3);
            }
            PaintLamps();
        }
        void PaintLamps()
        {
            for(int i=0;i<9;i++)
            {
                bool on=(lit & (1<<i))!=0;
                lamps[i].Paint((locked&(1<<i))!=0?Hex("14777D"):on?Hex("864DB5"):Blue);
                lights[i].color=on?White:Steel;
            }
            boardTitle.text="紫晶共鸣  ·  "+moves+" 步  /  目标 "+targetMoves+" 步";
        }
        void HintLamp()
        {
            for (int i=0;i<9;i++)
                if ((solution & (1<<i))!=0 && (Cross(i,3,3)&~locked)!=0)
                {
                    lamps[i].Paint(Hex("B97822"));
                    hintAt=float.PositiveInfinity;
                    return;
                }
        }
        void Toggle(int i)
        {
            if (restartAt>0) return;
            int effects=Automatic;
            if(effects!=0)
            {
                // Locked lamps ignore future toggles. The old solution still solves the unlocked subset.
                int area=Footprint(i,3,3,effects,511 & ~locked,511^lit);
                if(area==0) return;
                Cast(new Vector2(126+114*(i%3),105+107*(i/3)));
                locked|=area;
                for(int j=0;j<9;j++) if((area&(1<<j))!=0)
                    Burst(new Vector2(464+114*(j%3),405+107*(j/3)),false);
            }
            else
            {
                solution^=1<<i;
                lit^=Cross(i,3,3);
            }
            moves++;
            lit|=locked;
            PaintLamps();
            sound.Tap();
            hintAt=clock+(run.Scout?1.1f:3.5f);
            if (lit!=511) return;
            restartAt=clock+1;
            bool great=moves<=targetMoves;
            boardTitle.text=locked!=0?"锁灯完成！  九星齐鸣":great?"最短解！  九星齐鸣":"九星齐鸣！";
            Reward(great?1.42:1.05,great,new Vector2(240,197));
        }

        // 6. Each template is a complete walk, not a required order. Other Euler trails also win.
        static readonly int[][] Patterns = {
            new[]{6,3,0,1,2,5,8,7,6,4,8},
            new[]{6,3,1,5,8,7,6,4,8},
            new[]{4,0,3,6,4,2,5,8,4},
            new[]{1,0,3,4,5,8,7,4,1,2,5},
            new[]{0,1,2,5,4,3,0,4,8,7,6,3},
            new[]{7,6,3,1,5,8,7,4,3,0,1}
        };
        readonly Image[] wires=new Image[14], stars=new Image[9];
        readonly QuarryButton[] pins=new QuarryButton[9];
        readonly int[] edges=new int[14], history=new int[14];
        int used, current, depth, edgeCount, lastPin;
        void MakeStars()
        {
            for (int i=0;i<wires.Length;i++)
            {
                wires[i]=ui.Box(play,0,0,0,7,Steel);
                Pivot(wires[i].rectTransform,0,.5f);
            }
            for(int i=0;i<9;i++)
            {
                int index=i;
                Vector2 pos=Pin(i);
                // Trace and a click share the press; release must not undo an extended route.
                pins[i]=Bind(ui.Box(play,pos.x-28,pos.y-28,56,56,Blue,"Shadow"),null);
                pins[i].press=()=>TouchPin(index);
                stars[i]=ui.Box(pins[i].transform,9,9,38,38,White,"Star");
            }
        }
        static Vector2 Pin(int i) => new Vector2(81+159*(i%3),93+119*(i/3));
        void Constellation()
        {
            int[] path=Patterns[(round-1+run.cleared)%Patterns.Length];
            bool mirror=Random.value<.5f, flip=Random.value<.5f;
            int Id(int v) => (mirror?2-v%3:v%3)+3*(flip?2-v/3:v/3);
            current=Id(path[0]);
            used=depth=0;
            edgeCount=path.Length-1;
            int visible=0;
            lastPin=-1;
            for(int i=0;i<wires.Length;i++)
            {
                wires[i].enabled=i<edgeCount;
                if (i>=edgeCount) continue;
                int a=Id(path[i]), b=Id(path[i+1]);
                edges[i]=(1<<a)|(1<<b);
                visible|=edges[i];
                var rt=wires[i].rectTransform;
                var diff=Pin(b)-Pin(a);
                rt.anchoredPosition=new Vector2(Pin(a).x,-Pin(a).y);
                rt.sizeDelta=new Vector2(diff.magnitude,7);
                rt.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(diff.y,diff.x)*Mathf.Rad2Deg);
            }
            for (int i=0;i<9;i++) pins[i].gameObject.SetActive((visible&(1<<i))!=0);
            PaintStars();
        }
        void PaintStars()
        {
            for (int i=0;i<edgeCount;i++) wires[i].color=(used&(1<<i))!=0?Cyan:Steel;
            for (int i=0;i<9;i++)
            {
                pins[i].Paint(i==current?Gold:Blue);
                stars[i].color=i==current?Brown:White;
            }
            boardTitle.text="星轨 "+depth+" / "+edgeCount;
            hintAt=clock+(run.Scout?1.2f:4);
        }

        int Other(int i,int node)
        {
            int bit=edges[i]^(1<<node), target=0;
            while (bit>1) { bit>>=1; target++; }
            return target;
        }

        int FindPath(int node,int seen)
        {
            if (seen==(1<<edgeCount)-1) return edgeCount;
            for (int i=0;i<edgeCount;i++)
                if ((seen&(1<<i))==0 && (edges[i]&(1<<node))!=0 &&
                    FindPath(Other(i,node),seen|(1<<i))>=0) return i;
            return -1;
        }
        void HintStar()
        {
            int next=FindPath(current,used);
            if (next==edgeCount) return;
            int edge=next<0?history[depth-1]:next;
            pins[Other(edge,current)].Paint(Hex("228566"));
            if(next<0) boardTitle.text="星轨中断";
            hintAt=float.PositiveInfinity;
        }

        void Visit(int node)
        {
            if (node==current || restartAt>0) return;
            int edge=(1<<node)|(1<<current);
            for(int i=0;i<edgeCount;i++)
            {
                if (edges[i]!=edge) continue;
                if ((used&(1<<i))!=0)
                {
                    if (depth==0 || history[depth-1]!=i) return;
                    depth--;
                }
                else history[depth++]=i;
                int from=current;
                bool forward=(used&(1<<i))==0;
                used^=1<<i;
                current=node;
                if(forward && Automatic!=0 && depth<edgeCount && FindPath(current,used)>=0)
                    ExtendPath(from,Cast(Pin(node)));
                PaintStars();
                sound.Tap();
                if (depth==edgeCount)
                {
                    boardTitle.text="星图完成！";
                    restartAt=clock+1;
                    Reward(1.26,true,Pin(current));
                }
                return;
            }
        }
        void ExtendPath(int from,int skills)
        {
            int startDepth=depth;
            int reach=(skills&Hammer)!=0?2+run.ActiveRanks[1]:0;
            if((skills&Erupt)!=0) reach+=run.ActiveRanks[11]>0?edgeCount:5;
            if((skills&Magnet)!=0) reach+=(1+run.ActiveRanks[13])*(1+run.ActiveRanks[15]);
            bool beam=(skills&Beam)!=0;
            int bends=run.ActiveRanks[6]+2*run.ActiveRanks[33];
            if((skills&Hammer)!=0)
            {
                reach+=2*run.ActiveRanks[32];
                if(beam) reach+=3*run.ActiveRanks[40]+6*run.ActiveRanks[44];
            }
            if((skills&Magnet)!=0) reach+=2*run.ActiveRanks[35];
            if(run.Nova(skills)) reach=edgeCount;
            while(depth<edgeCount)
            {
                int next=FindPath(current,used);
                if(next<0) break;
                int target=Other(next,current);
                bool straight=Pin(current)-Pin(from)==Pin(target)-Pin(current);
                int options=0;
                for(int j=0;j<edgeCount;j++)
                    if((used&(1<<j))==0 && (edges[j]&(1<<current))!=0) options++;
                if(beam && (straight || bends>0 || depth==startDepth))
                {
                    if(!straight && bends>0) bends--;
                }
                else if((skills&Magnet)==0 || options!=1)
                {
                    if(run.Sweep(skills) && edgeCount-depth<=5) reach=edgeCount;
                    if(reach==0) break;
                    reach--;
                }
                history[depth++]=next;
                used|=1<<next;
                from=current;
                current=target;
                Burst(Pin(current)+new Vector2(338,300),false);
            }
        }

        void TouchPin(int i)
        {
            if (i==lastPin) return;
            lastPin=i;
            Visit(i);
        }

        void Trace()
        {
            if (Pointer.current==null || !Pointer.current.press.isPressed) { lastPin=-1; return; }
            Vector2 pos=LocalPointer();
            for (int i=0;i<9;i++)
                if (i!=lastPin && (pos-Pin(i)).sqrMagnitude<32*32)
                {
                    TouchPin(i);
                    return;
                }
        }
    }
}
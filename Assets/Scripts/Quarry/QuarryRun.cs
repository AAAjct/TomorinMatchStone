using System;
using System.Globalization;

namespace PenguinQuarry
{
    [Serializable]
    public sealed class QuarryRun
    {
        public static readonly string[] Regions = { "青石山谷", "琥珀林地", "翡翠溪谷", "赤霞岩壁", "紫晶峰顶", "星海之心" };
        public static readonly string[] Tools = { "精铁镐", "运石矿车", "采石钻机", "地下矿场", "疾风镐柄", "幸运值" };
        public static readonly string[] Talents = {
            "锻钢", "重锤", "快攻", "开山",
            "合金钻头", "蓄势", "深钻", "共振",
            "余温", "沸腾", "引燃", "燎原",
            "精算", "扩厢", "勘探", "黄金列车",
            "轻装", "追风", "乘势", "雷霆五连",
            "丰饶", "火花", "慧眼", "晶簇回响",
            "鼓风", "迸火", "红刃", "熔岩重锤",
            "货仓", "地热", "卸矿", "钻车联动",
            "镜像爆破", "棱光斜钻", "熔岩回震", "磁力扩散",
            "破岩钻头", "火山虹吸", "疾风追击", "满载点火",
            "两端爆破", "双星追钻", "第五日冕", "磁暴重锤",
            "陨星雨", "双生回响", "超新星", "黄金环线",
            "寻脉", "精炼铁矿", "否极泰来", "晶簇增幅", "熔金", "赤霞回响"
        };
        public static readonly string[] Effects = {
            "镐力 +18%", "倍率+1 · 扩大爆破", "重击间隔减 1 次", "重击引磁吸并助推",
            "钻力 +20%", "钻力+10% 蓄力+2秒", "倍率+0.5 · 贯穿行列", "穿透共振 · 追重击",
            "狂热 +1秒 储量 +8%", "狂热倍率 +0.25", "热量需求减 3", "破层狂热 · 喷发全清",
            "升级费用减 3%", "运力+25% · 多吸1格", "丰收多装一格，送提示", "满载+50% · 双倍吸",
            "镐速 +8%", "连点增益上限 +10%", "第五击增产 +15%", "第五镐必重击并爆破",
            "丰收增产 +12%", "丰收热量 +25%", "丰收镐力 +40%", "丰收后两击共振",
            "热量 +10%", "重击热量 +1", "狂热镐速 +15%", "狂热重击+2并喷发",
            "满载收益 +12%", "穿透热量 +1", "交货追加一倍镐力", "满载或磁吸引穿透",
            "重击时，对称位置再炸出十字。\n星轨额外延伸两段。",
            "穿透同时扫过两条对角线。\n星轨可额外转弯两次。",
            "喷发的冲击波会追加一次重击。", "磁吸抓到的矿石会吸走相邻格。\n星轨磁吸可再走两段。",
            "重击同时启动钻机，穿透整排。", "喷发同时启动矿车，吸取散矿。",
            "丰收后的下一次采掘追加重击。", "满载或磁吸引发地下矿场喷发。",
            "重击与穿透联动时，整排两端爆破。\n星轨额外延伸三段。",
            "丰收后的追击同时启动钻机。", "第五击自动引发地下矿场喷发。", "狂热中磁吸落下时追加重击。",
            "重击与穿透联动时，四角落下陨星。\n星轨额外延伸六段。",
            "同一击触发两种以上技能，下一击\n重放整条连锁。回响不再产生回响。",
            "喷发连同另外两种技能一起触发时，\n冲击波扫清全场。",
            "磁吸与其他技能联动后，若余下\n不超过五格或五段星轨，全部收走。",
            "每级额外获得 2 点幸运值。","每级铁矿收益 +20%。",
            "连续挖到 5 次铁矿后，\n下一次必出紫晶或更高阶矿石。",
            "每级紫晶及以上矿石收益 +20%。","黄金和赤霞石收益再加 50%。",
            "挖到黄金或赤霞石后，\n下一次采石收益翻倍。"
        };
        public static readonly int[] Caps = { 5,3,2,1, 5,3,4,1, 5,3,3,1, 4,3,1,1,
            4,3,3,1, 4,3,3,1, 4,2,3,1, 4,2,3,1,
            1,1,1,1, 1,1,1,1, 1,1,1,1, 1,1,1,1, 3,2,1, 3,1,1 };
        public const int FusionStart=32;
        public static readonly int[,] Parents = {
            {2,17}, {6,21}, {10,25}, {14,29},
            {0,4}, {8,12}, {16,20}, {24,28},
            {2,36}, {21,38}, {10,37}, {29,39},
            {32,40}, {33,41}, {34,42}, {35,43}
        };
        public const int OreStart=48;
        public static readonly int[] OreParents={0,48,49,8,51,52};
        public static int RequiredLayers(int id) => id>=OreStart?0:id>=44?22:id>=40?12:0;
        public static readonly string[] UnitsPerTool = { "镐力", "运力", "钻力", "储量", "镐速" };
        static readonly int[] Prices = { 8, 400, 12000, 350000 };
        static readonly int[] Steps = { 4, 40, 640, 5500 };
        static readonly int[] Yields = { 5, 11, 35, 326 };
        // Cumulative production milestones. Buying equipment never erases progress.
        static readonly double[] Goals = {
            1200, 2.80e5, 7.5e6, 5.20e7, 2.25e8, 6.70e8,
            1.75e9, 3.81e9, 7.29e9, 1.27e10, 2.04e10, 3.26e10,
            5.18e10, 7.71e10, 1.09e11, 1.49e11, 2.01e11, 2.64e11,
            3.41e11, 4.32e11, 5.40e11, 6.71e11, 8.23e11, 1.00e12,
            1.20e12, 1.45e12, 1.74e12, 2.06e12, 2.42e12, 2.84e12,
            3.30e12, 3.83e12, 4.40e12, 5.05e12, 5.77e12, 6.57e12
        };

        public double stones, total;
        public long strikes;
        // Total mined, not the balance. Spending and refunds never reset the guarantee.
        public int minedCrystals, dryHits;
        public int UntilCrystal => (minedCrystals==0 ? 5 : 30)-dryHits;
        static readonly Random drops=new Random();
        public int cleared, spots, combo;
        public double ChainBonus => combo==5 ? 1.8 + .15*ranks[18] : 1 + .06*combo;
        public float frenzy;
        public int[] levels = new int[Tools.Length], ranks = new int[Caps.Length];
        public float heat;
        public int crates, depth, resonance;
        public double cargo, reserve;
        // Track empty slots, so an existing save starts with its unlocked actions ready.
        public int[] spent=new int[4];
        public const int Hammer=1, Magnet=2, Beam=4, Erupt=8;
        // A puzzle may take several inputs. Remember procs until its single payout.
        public int fired, echo;
        public bool pursuit;
        public bool Nova(int mask) => ranks[46]>0 && (mask&Erupt)!=0 &&
            (mask&7) is 3 or 5 or 6 or 7;
        public bool Sweep(int mask) => ranks[47]>0 && (mask&Magnet)!=0 && mask!=Magnet;
        public bool Meteor(int mask) => ranks[44]>0 && (mask&(Hammer|Beam))==(Hammer|Beam);
        public int Stock(int i) => (levels[i]>=20?2:i==0 || levels[i]>0?1:0) - spent[i];

        // Preview and settlement use the same thresholds. Bonuses that depend on the
        // outcome (e.g. clearing the board) can instead be banked for the next move.
        int Triggers(bool perfect,out int load,out int advance)
        {
            bool critical=(strikes+1)%Interval==0 || (combo==4 && ranks[19]>0);
            int assist=critical ? ranks[3] : 0;
            load=1+assist+(Scout && perfect?1:0);
            advance=1+(perfect?1:0)+assist;
            bool full=levels[1]>0 && crates+load>=4;
            bool pierce=levels[2]>0 && (depth+advance>=4 || (full && ranks[31]>0));
            return (critical?Hammer:0) | (full?Magnet:0) | (pierce?Beam:0);
        }

        public int NextEffects(bool perfect)
        {
            if(Seal || fired!=0) return 0;
            int mask=Triggers(perfect,out _,out _) | echo;
            if(pursuit) mask|=Hammer | (ranks[41]>0 && levels[2]>0 ? Beam : 0);
            if(ranks[42]>0 && combo==4 && levels[3]>0) mask|=Erupt;
            for(int i=0;i<4;i++) if(Stock(i)>0) mask|=1<<i;
            return mask;
        }

        // Only new bits can start another wave, even for a closed talent loop.
        public int FollowUp(int mask)
        {
            int next=0;
            if((mask&Hammer)!=0 && ranks[3]>0 && levels[1]>0) next|=Magnet;
            if((mask&Magnet)!=0 && ranks[31]>0 && levels[2]>0) next|=Beam;
            if((mask&Beam)!=0 && ranks[7]>0 && resonance>0) next|=Hammer;
            if((mask&Hammer)!=0 && ranks[27]>0 && frenzy>0 && levels[3]>0) next|=Erupt;
            if((mask&Erupt)!=0 && ranks[34]>0) next|=Hammer;
            if((mask&Hammer)!=0 && ranks[36]>0 && levels[2]>0) next|=Beam;
            if((mask&Erupt)!=0 && ranks[37]>0 && levels[1]>0) next|=Magnet;
            if((mask&Magnet)!=0 && ranks[39]>0 && levels[3]>0) next|=Erupt;
            if((mask&Magnet)!=0 && ranks[43]>0 && frenzy>0) next|=Hammer;
            return next & ~mask;
        }

        public int Chain(int mask)
        {
            int next;
            while((next=FollowUp(mask))!=0) mask|=next;
            return mask;
        }

        public void Fire(int mask)
        {
            // A replay consumes its charge and cannot schedule itself again.
            echo=echo==0 && ranks[45]>0 && (mask&(mask-1))!=0 ? mask : 0;
            pursuit=false;
            fired=mask;
            for(int i=0;i<4;i++) if((mask&(1<<i))!=0 && Stock(i)>0) spent[i]++;
        }

        void Recharge(int i)
        {
            if((fired&(1<<i))==0 && spent[i]>0) spent[i]--;
        }

        // One ore per paid action, not per particle or tile. The UI uses this same table.
        public static readonly (string name,int perThousand,double value)[] Ores = {
            ("铁矿",700,1), ("翡翠",200,1.5), ("紫晶",70,2), ("黄金",25,4), ("赤霞石",5,10)
        };

        public int ironStreak;
        public bool oreEcho;
        public bool GuaranteedOre => ranks[50]>0 && ironStreak>=5;
        static readonly int[] LuckWeights={-15,5,6,3,1};
        public int Fortune(int extra=0) => Math.Min(LuckCap,levels[Luck]+extra)+2*ranks[48];
        public int OreWeight(int tier,int extra=0) => Ores[tier].perThousand+LuckWeights[tier]*Fortune(extra);
        public int RareWeight(int extra=0) => 1000-OreWeight(0,extra)-OreWeight(1,extra);
        public int OreBonus(int tier) => tier==0?20*ranks[49]:
            tier<2?0:20*ranks[51]+(tier>=3?50*ranks[52]:0);

        // Keep high tiers at the low end. A guarantee draws only from that same interval.
        internal int OreFromRoll(int roll)
        {
            for (int i=Ores.Length-1;i>0;i--)
            {
                roll-=OreWeight(i);
                if (roll<0) return i;
            }
            return 0;
        }

        int RollRange(int extra=0) => GuaranteedOre ? RareWeight(extra) : 1000;
        public double DropPercent(int tier,int extra=0) =>
            GuaranteedOre && tier<2 ? 0 : 100.0*OreWeight(tier,extra)/RollRange(extra);

        public bool EchoReady => oreEcho && ranks[53]>0;
        static double OrePercent(int tier,int bonus,bool echoed) =>
            Ores[tier].value*(100+bonus)*(echoed?2:1);
        public double OreMultiplier(int tier) => OrePercent(tier,OreBonus(tier),EchoReady)/100;

        void ResolveOre(ref Harvest hit)
        {
            hit.ore=OreFromRoll(drops.Next(RollRange()));
            hit.oreBonus=OreBonus(hit.ore);
            hit.echoed=EchoReady;
            oreEcho=ranks[53]>0 && hit.ore>=3;
            ironStreak=ranks[50]>0 && hit.ore==0 ? ironStreak+1 : 0;
        }

        // Probability mass for consecutive iron hits. Echo is a subset of the zero-streak
        // state, since only gold/red can arm it. No random samples or per-strike allocations.
        internal struct OreForecast
        {
            readonly QuarryRun sim;
            readonly double iron,rare,rich;
            double one,two,three,four,five,echoChance;
            public readonly double BaseMultiplier;

            public OreForecast(QuarryRun source)
            {
                this=default;
                sim=source;
                iron=source.ranks[50]>0 ? source.OreWeight(0)/1000.0 : 0;
                rare=source.RareWeight()/1000.0;
                rich=source.ranks[53]>0 ? (source.OreWeight(3)+source.OreWeight(4))/1000.0 : 0;
                echoChance=source.EchoReady?1:0;
                if(iron>0)
                {
                    switch(source.ironStreak)
                    {
                        case 1: one=1; break;
                        case 2: two=1; break;
                        case 3: three=1; break;
                        case 4: four=1; break;
                        case 5: five=1; break;
                    }
                }
                for(int i=0;i<Ores.Length;i++)
                    BaseMultiplier+=source.OreWeight(i)*OrePercent(i,source.OreBonus(i),false)/100000;
            }

            public double Settle(Harvest hit)
            {
                double value=0;
                for(int i=0;i<Ores.Length;i++)
                {
                    hit.ore=i;
                    hit.oreBonus=sim.OreBonus(i);
                    double weight=sim.OreWeight(i)/1000.0;
                    double chance=weight*(1-five+(i>=2?five/rare:0));
                    hit.echoed=false;
                    value+=hit.Total*(chance-weight*echoChance);
                    if(echoChance>0)
                    {
                        hit.echoed=true;
                        value+=hit.Total*weight*echoChance;
                    }
                }
                echoChance=rich*(1-five+five/rare);
                double zero=1-one-two-three-four-five;
                five=four*iron;
                four=three*iron;
                three=two*iron;
                two=one*iron;
                one=zero*iron;
                return value;
            }
        }

        public struct Harvest
        {
            public double pick, delivery, drill, eruption;
            public bool critical, pierced, ignited, surge, released, crystal;
            public int ore, oreBonus;
            public bool echoed;
            public double Total => Math.Ceiling((pick + delivery + drill + eruption)*OrePercent(ore,oreBonus,echoed)/100);
        }
        public bool muted;
        // One-based so the default in older saves means "resume the furthest unlocked region".
        public int selectedZone;
        // One-based like selectedZone: older saves and new games have no pin.
        public int pinnedTalent;
        public bool CanMine(int id) => id>=0 && id<=Region;
        public int ResumeZone => CanMine(selectedZone-1) ? selectedZone-1 : Region;

        public bool Won => cleared >= Goals.Length;
        public int Region => Math.Min(cleared / 6, Regions.Length - 1);
        // Anchor the new curve to the current layer for saves from before skill actions.
        public int pacingStart;
        double Milestone(int i) => Goals[i]*(10.0+9*Math.Max(0,i+1-Math.Max(1,pacingStart)))/10;
        public double Next => Milestone(Math.Min(cleared, Goals.Length-1));
        public double Previous => cleared==0 ? 0 : Milestone(cleared-1);
        public bool Seal => !Won && total >= Next;
        public bool Migrate()
        {
            if(pinnedTalent<0 || pinnedTalent>Caps.Length) pinnedTalent=0;
            if(pacingStart==0) pacingStart=cleared+1;
            if(spent==null || spent.Length!=4) spent=new int[4];
            bool changed = levels?.Length != Tools.Length || ranks?.Length != Caps.Length;
            if (changed)
            {
                Array.Resize(ref levels,Tools.Length);
                Array.Resize(ref ranks,Caps.Length);
            }
            return changed && cleared>0;
        }

        public int Crystals
        {
            get
            {
                int points = Earned(cleared)+minedCrystals;
                foreach (int rank in ranks) points -= rank;
                return points;
            }
        }
        static int Earned(int layers) => layers + 2*(layers/6);
        public int NextCrystals => Earned(cleared+1)-Earned(cleared);
        public int Bonus => 100 + 5*cleared;
        public int Critical => 3 + ranks[1] + (frenzy>0 ? 2*ranks[27] : 0);
        public int Interval => 8 - ranks[2];
        public int Duration => 9 + ranks[8];
        public int HeatGoal => 38 - 3*ranks[10];
        public bool Scout => ranks[14] > 0;
        public double Rage => 3+.25*ranks[9];
        public double Pierce => 3+.5*ranks[6];

        public const int Handle = 4, HandleCap = 16, Luck = 5, LuckCap = 20;
        public bool Maxed(int i) => i==Handle && levels[i]>=HandleCap || i==Luck && levels[i]>=LuckCap;
        // Pick upgrades taper off; the handle is the dedicated speed upgrade.
        public int Speed(int pickExtra=0,int handleExtra=0)
        {
            double lv=levels[0]+(double)pickExtra;
            return 100+(int)(45*lv/(lv+12))+10*(levels[Handle]+handleExtra)
                +8*ranks[16]+(frenzy>0 ? 15*ranks[26] : 0);
        }
        // The pick gates real inputs; the handle still improves yield and recovery.
        public double TapRate(int extra=0) =>
            Math.Min(12,4+Math.Floor(8*Math.Log(1.0+levels[0]+extra,2)+1e-8)/10);

        [NonSerialized] double nextTap, tapInterval;
        public bool TryTap(double now)
        {
            if (now<nextTap) return false;
            // Carry at most one frame of rounding error, never a backlog of idle hits.
            tapInterval=1/TapRate();
            nextTap=(now-nextTap<1.0/60 ? nextTap : now)+tapInterval;
            return true;
        }
        public float TapReady(double now) => now>=nextTap ? 1 : (float)Math.Max(0,1-(nextTap-now)/tapInterval);

        public int TempoBonus(float seconds) =>
            (int)Math.Round((30+10*ranks[17])*Math.Clamp((.55f-seconds)/.41f,0,1));

        public double Stat(int i,int extra=0)
        {
            if (i==Luck) return Fortune(extra);
            if (i==Handle) return Speed(0,extra);
            double scale = i switch
            {
                0 => 1+.18*ranks[0],
                1 => 1+.25*ranks[13],
                2 => 1+.20*ranks[4]+.10*ranks[5],
                _ => 1+.08*ranks[8]
            };
            double value=(levels[i]+extra)*(double)Yields[i]+(i==0?1:0);
            return Math.Ceiling(value*scale*Bonus/100);
        }

        // Each root forks into two independent talents, then both paths meet at the capstone.
        public bool Unlocked(int i) => i>=OreStart ? ranks[OreParents[i-OreStart]]>0 : i>=FusionStart ?
            cleared>=RequiredLayers(i) && ranks[Parents[i-FusionStart,0]]>0 && ranks[Parents[i-FusionStart,1]]>0 :
            (i%4) switch
        {
            0 => i<16 || ranks[i-16]>0,
            1 or 2 => ranks[i-i%4] > 0,
            _ => ranks[i-1]>0 && ranks[i-2]>0 && ranks[i-1]+ranks[i-2]+ranks[i-3]>=5
        };

        public bool Learn(int i)
        {
            if (!Unlocked(i) || Crystals <= 0 || ranks[i] >= Caps[i]) return false;
            ranks[i]++;
            return true;
        }

        public bool LearnRoute(int target,bool[] route,int expectedCost)
        {
            if(target<0 || !route[target] || ranks[target]>0 || expectedCost<=0 || Crystals<expectedCost)
                return false;

            // Learn only mutates ranks. Stage the whole purchase before committing any points.
            var plan=(QuarryRun)MemberwiseClone();
            plan.ranks=(int[])ranks.Clone();
            // All prerequisite IDs precede their children, including the fusion tiers.
            for(int i=0;i<=target;i++)
            {
                if(!route[i] || plan.ranks[i]>0) continue;
                if(i<FusionStart && i%4==3)
                {
                    // Both forks already have a rank. Fill only the missing investment, root first.
                    for(int j=i-3;j<i && !plan.Unlocked(i);j++)
                        while(!plan.Unlocked(i) && plan.Learn(j)) { }
                }
                if(!plan.Learn(i)) return false;
            }
            if(Crystals-plan.Crystals!=expectedCost) return false;
            plan.ranks.CopyTo(ranks,0);
            return true;
        }

        public void Refund()
        {
            Array.Clear(ranks,0,ranks.Length);
            ironStreak=0;
            oreEcho=false;
            echo=0;
            pursuit=false;
        }

        // Preview runs the same production step on an isolated copy. Never roll drops,
        // spend charges or modify the real streak, cargo, heat or guaranteed rewards.
        internal QuarryRun PreviewTool(int tool,int extra)
        {
            var copy=(QuarryRun)MemberwiseClone();
            copy.levels=(int[])levels.Clone();
            copy.levels[tool]+=extra;
            copy.spent=(int[])spent.Clone();
            return copy;
        }

        internal (double mean,double stored,double special) PreviewHit(int tool,float elapsed,bool perfect,double quality)
        {
            Harvest hit=Produce(elapsed,perfect,quality,true,out double active,out double workRate);
            double mean=0;
            for(int i=0;i<Ores.Length;i++)
            {
                hit.ore=i;
                hit.oreBonus=OreBonus(i);
                hit.echoed=EchoReady;
                mean+=hit.Total*DropPercent(i)/100;
            }
            double stored=tool==1 ? Stat(1)*active : tool==3 ? Stat(3)*workRate : 0;
            double special=tool switch
            {
                0=>Math.Ceiling(Stat(0)*active*Critical*(perfect?1+.4*ranks[22]:1)),
                1=>Math.Ceiling(stored*4*DeliveryFactor),
                2=>Math.Ceiling(Stat(2)*active*Pierce),
                3=>Math.Ceiling(stored*Rage),
                _=>31000.0/Speed()
            };
            return (mean,stored,special);
        }

        double DeliveryFactor => 1+.5*ranks[15]+.12*ranks[28];

        Harvest Produce(float seconds,bool perfect,double quality,bool manual,out double active,out double workRate)
        {
            Harvest h=default;
            // A click is a full hit, not the time since the last hit. Puzzles still bank effort.
            double effort=manual ? 1+TempoBonus(seconds)*.01 : Math.Min(seconds,12+2*ranks[5])*4.55;
            int triggers=Triggers(perfect,out int load,out int advance);
            combo=combo%5+1;
            strikes++;
            h.critical=(triggers&Hammer)!=0;
            h.pierced=(triggers&Beam)!=0;
            if (perfect) spots++;
            pursuit=perfect && ranks[38]>0;
            bool full=(triggers&Magnet)!=0;
            if (levels[2]>0) depth=(depth+advance)%4;
            if (frenzy<=0)
            {
                double gain=effort/4.55*Speed()*.01*(perfect?1.3+.25*ranks[21]:1);
                if (h.critical) gain+=ranks[25];
                if (h.pierced) gain+=ranks[29];
                heat+=(float)(gain*(1+.10*ranks[24]));
                if (heat>=HeatGoal)
                {
                    heat=0;
                    frenzy=Duration;
                    h.ignited=true;
                }
            }

            h.surge=resonance>0;
            if (h.surge) resonance--;
            if ((h.pierced && ranks[7]>0) || (perfect && ranks[23]>0)) resonance=2;
            double work=effort*Speed()*.01*ChainBonus*quality*(h.surge?1.3:1)*(perfect?1+.12*ranks[20]:1);
            workRate=work;
            active=work*(frenzy>0?Rage:1);
            double pickFactor=(h.critical?Critical:1)*(perfect?1+.4*ranks[22]:1);
            h.pick=Math.Ceiling(Stat(0)*active*(pickFactor+(full?ranks[30]:0)));

            // Value accrues at the equipment level at the time of extraction, never retroactively.
            if (levels[1]>0)
            {
                cargo+=Stat(1)*active*load;
                crates+=load;
                if (full)
                {
                    h.delivery=Math.Ceiling(cargo*DeliveryFactor);
                    crates=0;
                    cargo=0;
                }
            }
            if (levels[2]>0)
                h.drill=Math.Ceiling(Stat(2)*active*(h.pierced?Pierce:1));
            if (levels[3]>0)
            {
                if (frenzy>0)
                {
                    h.released=reserve>0;
                    h.eruption=Math.Ceiling(Stat(3)*active+reserve*1.5);
                    reserve=0;
                }
                else reserve+=Stat(3)*work;
            }
            return h;
        }

        void FinishSkills(Harvest h)
        {
            if(h.critical) Recharge(0);
            if(h.delivery>0) Recharge(1);
            if(h.pierced) Recharge(2);
            // Ignition happens at settlement; its eruption is for the next action.
            fired&=~Erupt;
            if(h.ignited && levels[3]>0) Recharge(3);
            fired=0;
        }

        // Only called on a preview copy. Advance production, not the save or either RNG.
        internal Harvest ForecastStrike(float seconds,bool perfect,double quality)
        {
            var hit=Produce(seconds,perfect,quality,true,out _,out _);
            FinishSkills(hit);
            return hit;
        }

        internal double BankedValue => cargo*DeliveryFactor+reserve*1.5;

        // Resolve one deliberate move, never a frame tick. Long absences give no extra credit.
        public Harvest Resolve(float seconds, bool perfect, double quality, bool manual=false)
        {
            if (Seal || quality<=0 || seconds<=0) return default;
            Harvest h=Produce(seconds,perfect,quality,manual,out _,out _);
            FinishSkills(h);
            // Star crystals are independent of the ore multiplier.
            ResolveOre(ref h);
            int chance=perfect || h.critical || combo==5 ? 6 : 2;
            h.crystal=UntilCrystal<=1 || drops.Next(100)<chance;
            if (h.crystal)
            {
                minedCrystals++;
                dryHits=0;
            }
            else dryHits++;
            total+=h.Total;
            stones+=h.Total;
            return h;
        }

        public bool BreakLayer()
        {
            if (!Seal) return false;
            if(pacingStart==0) pacingStart=1;
            cleared++;
            if (ranks[11]>0) { frenzy = Duration; if(levels[3]>0) Recharge(3); }
            return true;
        }

        // Both intercept and slope are discounted; bulk prices equal the sum of single purchases.
        double Price(int i) => Prices[i]*(100-3*ranks[12])/100.0;
        double Step(int i) => Steps[i]*(100-3*ranks[12])/100.0;
        public double Cost(int i,int count) =>
            // Round the cumulative price, not each level. Splitting a purchase never changes the total.
            Math.Ceiling(TotalPrice(i, levels[i]+count)) - Math.Ceiling(TotalPrice(i, levels[i]));

        double TotalPrice(int i, int n) => i==Luck
            ? 100*(Math.Pow(3,n)-1)*(100-3*ranks[12])/100
            : i==Handle
            ? 30*(Math.Pow(3,n)-1)*(100-3*ranks[12])/100
            : n * (Price(i) + Step(i)*(n-1)*.5);

        // A zero quantity buys the largest affordable arithmetic series.
        public int Quantity(int i,int quantity)
        {
            if (i==Handle || i==Luck)
            {
                int left=(i==Handle?HandleCap:LuckCap)-levels[i];
                if (quantity>0) return Math.Min(left,quantity);
                while (left>1 && Cost(i,left)>stones) left--;
                return left;
            }
            if (quantity > 0) return quantity;
            double b = Price(i) + Step(i)*(levels[i]-.5);
            int n = (int)Math.Floor((Math.Sqrt(b*b + 2*Step(i)*stones)-b) / Step(i));
            if (Cost(i,n+1) <= stones) n++;
            if (n>0 && Cost(i,n) > stones) n--;
            return Math.Max(1,n);
        }

        public bool Buy(int i,int quantity)
        {
            int count = Quantity(i, quantity);
            double cost = Cost(i, count);
            if (count<=0 || cost > stones) return false;
            stones -= cost;
            levels[i] += count;
            return true;
        }

        static readonly string[] Units = { "", "万", "亿", "万亿", "京" };
        public static string Number(double v)
        {
            if (v >= 1e20) return v.ToString("0.##E+0", CultureInfo.InvariantCulture);
            int n = 0;
            while (v >= 10000 && n < Units.Length - 1) { v /= 10000; n++; }
            if (n == 0) return Math.Floor(v).ToString("N0", CultureInfo.InvariantCulture);
            return (Math.Floor(v * 100) / 100).ToString("0.##", CultureInfo.InvariantCulture) + Units[n];
        }
    }
}
using System;
using System.Globalization;

namespace PenguinQuarry
{
    [Serializable]
    #if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed partial class QuarryRun
    {
        public static readonly string[] Regions = { "咕嘎公园", "琥珀林地", "翡翠溪谷", "赤霞岩壁", "紫晶峰顶", "星海之心" };
        public static readonly string[] Tools = { "配石串力", "多配多得", "鬼脑", "圣杯", "配石速度", "大吉他" };
        public static readonly string[] Talents = {
            "前倾", "重砸", "快攻", "开山",
            "合金钻头", "蓄势", "深钻", "共振",
            "余温", "沸腾", "引燃", "燎原",
            "精算", "扩厢", "勘探", "黄金列车",
            "轻装", "追风", "乘势", "雷霆五连",
            "丰饶", "火花", "慧眼", "晶簇回响",
            "鼓风", "迸火", "疾冲", "熔岩重砸",
            "货仓", "地热", "卸矿", "钻车联动",
            "镜像爆破", "棱光斜钻", "熔岩回震", "磁力扩散",
            "破岩钻头", "火山虹吸", "疾风追击", "满载点火",
            "两端爆破", "双星追钻", "第五日冕", "磁暴重砸",
            "陨星雨", "双生回响", "超新星", "黄金环线",
            "寻脉", "精炼铁矿", "否极泰来", "晶簇增幅", "熔金", "赤霞回响"
        };
        public static readonly string[] Effects = {
            "串力 +18%", "倍率+1 · 扩大爆破", "重击间隔减 1 次", "重击引磁吸并助推",
            "钻力 +20%", "钻力+10%", "倍率+0.5 · 贯穿行列", "穿透共振 · 追重击",
            "狂热 +1秒 储量 +8%", "狂热倍率 +0.25", "狂热所需进度减 3", "破层狂热 · 喷发全清",
            "升级费用减 3%", "满载积累+25% · 多吸1格", "丰收多算一次满载进度", "满载奖励+50% · 双倍吸",
            "配石速度 +8%", "连点增益上限 +10%", "第五击增产 +15%", "第五下必重击并爆破",
            "丰收增产 +12%", "丰收时狂热进度 +25%", "丰收串力 +40%", "丰收后两击共振",
            "狂热进度 +10%", "重击时狂热进度 +1", "狂热配石速度 +15%", "狂热重击+2并喷发",
            "满载奖励 +12%", "开钻时狂热进度 +1", "满载追加一倍串力", "满载或吸矿引穿透",
            "重击时，对称位置再炸出十字。",
            "穿透同时扫过两条对角线。",
            "喷发的冲击波会追加一次重击。", "磁吸抓到的矿石会吸走相邻格。",
            "重击时开钻清掉一排。", "喷发同时自动吸矿。",
            "丰收后的下一次配石追加重击。", "满载或吸矿触发喷发。",
            "重击与穿透联动时，整排两端爆破。",
            "丰收后再配一次就会开钻。", "第五击自动触发喷发。", "狂热中磁吸落下时追加重击。",
            "重击与穿透联动时，四角落下陨星。",
            "同一击触发两种以上技能，下一击\n重放整条连锁。回响不再产生回响。",
            "喷发连同另外两种技能一起触发时，\n冲击波扫清全场。",
            "磁吸与其他技能联动后，若余下\n不超过五格，全部收走。",
            "每级紫晶及以上掉率 +2%。","每级铁矿收益 +20%。",
            "连续配出 5 次铁矿后，\n下一次必出紫晶或更高阶矿石。",
            "每级紫晶及以上矿石收益 +20%。","黄金和赤霞石收益再加 50%。",
            "配出黄金或赤霞石后，\n下一次配石拿双倍石头。"
        };
        public static readonly int[] Caps = { 5,3,2,1, 5,3,4,1, 5,3,3,1, 4,3,1,1,
            4,3,3,1, 4,3,3,1, 4,2,3,1, 4,2,3,1,
            1,1,1,1, 1,1,1,1, 1,1,1,1, 1,1,1,1, 3,2,1, 3,1,1,
            2,2,2,2,2, // Band rehearsals
            3,3,3,3,3, 3,3,3,3,3, 3,3,3,3,3, 3,3,3,3,3, 3,3,3,3,3,
            3,3,3,2, 3,3,3,2 };
        public const int BandStart=54, MemberStart=59, RhythmStart=84;
        public static readonly (string name,string trigger,int percent,int icon)[] MiningTalents={
            ("起手有礼","每轮第 1 次配石",8,0),
            ("趁热再配","每轮第 2 次配石",8,17),
            ("渐入佳境","每轮第 3、4 次配石",5,16),
            ("压轴好矿","每轮第 5 次配石",12,19),
            ("重击奖赏","触发重击时",10,1),
            ("满筐而归","大丰收时",8,20),
            ("共振增产","共振生效时",10,7),
            ("狂热采集","狂热期间",12,9)
        };
        public static int TalentBand(int id) => id<MemberStart?id-BandStart:(id-MemberStart)/BandSize;
        public const int FusionStart=32;
        public const int OreStart=48;
        // Indexed by save ID. Parents precede children; -1 connects to Minato.
        public static readonly int[] TalentParent={
            -1,0,1,2,   -1,4,5,6,   -1,8,9,10,   -1,12,13,14,
            0,16,17,18, 4,20,21,22, 8,24,25,26, 12,28,29,30,
            3,7,11,15, 32,27,23,35, 36,38,19,39, 40,41,34,43,
            -1,48,49,48,51,52,
            -1,-1,-1,-1,-1,
            54,54,54,54,54, 55,55,55,55,55, 56,56,56,56,56, 57,57,57,57,57,
            58,79,80,58,82,
            -1,84,85,86, -1,88,89,90
        };
        // Save slots keep their original order. The shop displays speed second.
        public const int Refill=1, Brain=2, Cup=3, Handle=4, Luck=5;
        // The first tool keeps its original cubic price and uncapped power.
        static readonly int[] Specialization={0,12,15,10,16,20};
        public static int BaseLevel(int tool,int level) => tool==0?level:Math.Min(level,Specialization[tool]);

        public static long Overflow(int tool,int level) =>
            (level-BaseLevel(tool,level))*(tool switch { Brain or Cup=>2L, Luck=>1L, _=>0L });
        public static long BrainPercent(int level) => 3*BaseLevel(Brain,level)+Overflow(Brain,level);
        public long CupChance => Overflow(Cup,levels[Cup]);
        public long LiftChance => Overflow(Luck,levels[Luck]);
        int RollStacks(long percent) => (int)(percent/100)+(percent%100>0 && drops.Next(100)<percent%100?1:0);

        // Only refill and speed retain the shared production bonus.
        public static double Mastery(int tool,int level)
        {
            if(tool!=Refill && tool!=Handle) return 0;
            int extra=level-BaseLevel(tool,level);
            return extra<=0?0:1.5*Math.Log(1+extra/3.0,2);
        }

        double MiningBonus()
        {
            double bonus=GlobalBonus+SharedPercent(CrewCount)+Perk(0)+SpeedOverflow;
            for(int i=1;i<Tools.Length;i++) bonus+=Mastery(i,levels[i]);
            return bonus;
        }
        static readonly int[] Prices={8,400,12000,350000,60,200};
        public int crystalSpent;
        // Ranks inherited at rebirth have already been paid for.
        public int inheritedRanks;
        public int TalentRanks
        {
            get
            {
                int sum=0;
                foreach(int rank in ranks) sum+=rank;
                return sum;
            }
        }

        public static int CrystalLimit(int level) => 300-5*BaseLevel(Cup,level);
        public int RefillPerLayer => BaseLevel(Refill,levels[Refill]);
        public int RefillBonus => RefillPerLayer*(cleared+1);
        public long BrainChance => BrainPercent(levels[Brain]);
        public int GuitarLength => 100+4*BaseLevel(Luck,levels[Luck]);
        static readonly int[] Yields = { 5, 11, 35, 326 };
        // Cumulative production milestones. Buying equipment never erases progress.
        static readonly double[] LegacyGoals = {
            1200, 2.80e5, 7.5e6, 5.20e7, 2.25e8, 6.70e8,
            1.75e9, 3.81e9, 7.29e9, 1.27e10, 2.04e10, 3.26e10,
            5.18e10, 7.71e10, 1.09e11, 1.49e11, 2.01e11, 2.64e11,
            3.41e11, 4.32e11, 5.40e11, 6.71e11, 8.23e11, 1.00e12,
            1.20e12, 1.45e12, 1.74e12, 2.06e12, 2.42e12, 2.84e12,
            3.30e12, 3.83e12, 4.40e12, 5.05e12, 5.77e12, 6.57e12
        };

        public double stones, total;
        public long strikes;
        public int achievements, challenges, claimed;
        public long previousStrikes;
        public int bestLayer;
        // Total mined, not the balance. Spending and refunds never reset the guarantee.
        public int minedCrystals, dryHits;
        public int UntilCrystal => Math.Max(1,(minedCrystals==0 ? 5 : CrystalLimit(levels[Cup]))-dryHits);
        static readonly Random drops=new Random();
        public int cleared, spots, combo;
        public double ChainBonus => combo==5 ? 1.8 + .15*ActiveRanks[18] : 1 + .06*combo;
        public float frenzy;
        public int[] levels = new int[Tools.Length], ranks = new int[Caps.Length];
        // Keep saved ranks and point accounting independent of the current map.
        static readonly int[] NoTalents = new int[Caps.Length];
        [NonSerialized] bool outsideMine;
        public ReadOnlySpan<int> ActiveRanks => outsideMine ? NoTalents : ranks;

        public void SetRegion(int id)
        {
            outsideMine=id!=0;
            if (!outsideMine) return;
            echo=resonance=ironStreak=0;
            pursuit=oreEcho=false;
        }

        public float heat;
        public int crates, depth, resonance;
        public double cargo, reserve;
        // Track empty slots, so an existing save starts with its unlocked actions ready.
        public int[] spent=new int[4];
        public const int Hammer=1, Magnet=2, Beam=4, Erupt=8;
        // A puzzle may take several inputs. Remember procs until its single payout.
        public int fired, echo;
        public bool pursuit;
        public bool Nova(int mask) => ActiveRanks[46]>0 && (mask&Erupt)!=0 &&
            (mask&7) is 3 or 5 or 6 or 7;
        public bool Sweep(int mask) => ActiveRanks[47]>0 && (mask&Magnet)!=0 && mask!=Magnet;
        public bool Meteor(int mask) => ActiveRanks[44]>0 && (mask&(Hammer|Beam))==(Hammer|Beam);
        public int Stock(int i) => (BaseLevel(i,levels[i])>=20?2:i==0 || levels[i]>0?1:0) - spent[i];

        // Preview and settlement use the same thresholds. Bonuses that depend on the
        // outcome (e.g. clearing the board) can instead be banked for the next move.
        int Triggers(bool perfect,out int load,out int advance)
        {
            bool critical=(strikes+1)%Interval==0 || (combo==4 && ActiveRanks[19]>0);
            int assist=critical ? ActiveRanks[3] : 0;
            load=1+assist+(Scout && perfect?1:0);
            advance=1+(perfect?1:0)+assist;
            bool full=levels[1]>0 && crates+load>=4;
            bool pierce=levels[2]>0 && (depth+advance>=4 || (full && ActiveRanks[31]>0));
            return (critical?Hammer:0) | (full?Magnet:0) | (pierce?Beam:0);
        }

        public int NextEffects(bool perfect)
        {
            if(Seal || fired!=0) return 0;
            int mask=Triggers(perfect,out _,out _) | echo;
            if(pursuit) mask|=Hammer | (ActiveRanks[41]>0 && levels[2]>0 ? Beam : 0);
            if(ActiveRanks[42]>0 && combo==4 && levels[3]>0) mask|=Erupt;
            for(int i=0;i<4;i++) if(Stock(i)>0) mask|=1<<i;
            return mask;
        }

        // Only new bits can start another wave, even for a closed talent loop.
        public int FollowUp(int mask)
        {
            int next=0;
            if((mask&Hammer)!=0 && ActiveRanks[3]>0 && levels[1]>0) next|=Magnet;
            if((mask&Magnet)!=0 && ActiveRanks[31]>0 && levels[2]>0) next|=Beam;
            if((mask&Beam)!=0 && ActiveRanks[7]>0 && resonance>0) next|=Hammer;
            if((mask&Hammer)!=0 && ActiveRanks[27]>0 && frenzy>0 && levels[3]>0) next|=Erupt;
            if((mask&Erupt)!=0 && ActiveRanks[34]>0) next|=Hammer;
            if((mask&Hammer)!=0 && ActiveRanks[36]>0 && levels[2]>0) next|=Beam;
            if((mask&Erupt)!=0 && ActiveRanks[37]>0 && levels[1]>0) next|=Magnet;
            if((mask&Magnet)!=0 && ActiveRanks[39]>0 && levels[3]>0) next|=Erupt;
            if((mask&Magnet)!=0 && ActiveRanks[43]>0 && frenzy>0) next|=Hammer;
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
            echo=echo==0 && ActiveRanks[45]>0 && (mask&(mask-1))!=0 ? mask : 0;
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
        public bool GuaranteedOre => ActiveRanks[50]>0 && ironStreak>=5;
        static readonly int[] LuckWeights={-10,0,6,3,1};
        public int Fortune(int extra=0) => BaseLevel(Luck,levels[Luck]+extra)+2*ActiveRanks[48];
        public int OreWeight(int tier,int extra=0)
        {
            // Shift 0.1 percentage points per guitar level from amethyst to gold.
            int gold=BaseLevel(Luck,levels[Luck]+extra);
            return Ores[tier].perThousand+LuckWeights[tier]*Fortune(extra)+(tier==3?gold:tier==2?-gold:0);
        }
        public int RareWeight(int extra=0) => 1000-OreWeight(0,extra)-OreWeight(1,extra);
        public double OreBonus(int tier) => tier switch
        {
            0 => 20*ActiveRanks[49]+Perk(16),
            1 => Perk(8),
            2 => 20*ActiveRanks[51]+Perk(6),
            3 => 20*ActiveRanks[51]+50*ActiveRanks[52]+Perk(11),
            _ => 20*ActiveRanks[51]+50*ActiveRanks[52]+Perk(18)
        };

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
        // Draw the base ore (including pity) before applying whole and fractional lifts.
        static int Promoted(int tier,int lifts) => Math.Min(Ores.Length-1,tier+lifts);
        static int BeyondTop(int tier,int lifts) => Math.Max(0,tier+lifts-(Ores.Length-1));

        public double DropPercent(int tier,int extra=0) => OreOdds(tier,extra,false);
        public double OreMultiplier(int tier,int extra=0) => OreOdds(tier,extra,true);
        double OreOdds(int tier,int extra,bool multiplier)
        {
            long chance=Overflow(Luck,levels[Luck]+extra);
            double mass=0,value=0;
            for(int i=GuaranteedOre?2:0;i<Ores.Length;i++)
            for(int j=0;j<2;j++)
            {
                int lifts=(int)(chance/100)+j;
                if(Promoted(i,lifts)!=tier) continue;
                double weight=OreWeight(i,extra)*(j==0?100-chance%100:chance%100);
                mass+=weight;
                value+=weight*(1+.5*BeyondTop(i,lifts));
            }
            if(!multiplier) return mass/RollRange(extra);
            return OrePercent(tier,OreBonus(tier),EchoReady)/100*(mass>0?value/mass:1);
        }

        public bool EchoReady => oreEcho && ActiveRanks[53]>0;
        static double OrePercent(int tier,double bonus,bool echoed) =>
            Ores[tier].value*(100+bonus)*(echoed?2:1);
        void ApplyOre(ref Harvest hit,int tier,int lifts)
        {
            hit.ore=Promoted(tier,lifts);
            hit.oreBonus=OreBonus(hit.ore);
            hit.resonanceLayers=BeyondTop(tier,lifts);
        }

        void ResolveOre(ref Harvest hit)
        {
            ApplyOre(ref hit,OreFromRoll(drops.Next(RollRange())),RollStacks(LiftChance));
            hit.echoed=EchoReady;
            oreEcho=ActiveRanks[53]>0 && hit.ore>=3;
            ironStreak=ActiveRanks[50]>0 && hit.ore==0 ? ironStreak+1 : 0;
        }

        // Probability mass for consecutive iron hits. Echo is a subset of the zero-streak
        // state, since only gold/red can arm it. No random samples or per-strike allocations.
        internal struct OreForecast
        {
            readonly QuarryRun sim;
            double iron,rich,guaranteedRich;
            double one,two,three,four,five,echoChance;
            public OreForecast(QuarryRun source)
            {
                this=default;
                sim=source;
                UpdateOdds();
                echoChance=source.EchoReady?1:0;
                if(source.ActiveRanks[50]>0)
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
            }

            void UpdateOdds()
            {
                double lift=sim.LiftChance;
                iron=sim.ActiveRanks[50]>0 ? sim.OreWeight(0)/1000.0*Math.Max(0,1-lift/100) : 0;
                double rare=sim.RareWeight()/1000.0;
                rich=guaranteedRich=0;
                if(sim.ActiveRanks[53]==0) return;
                for(int i=0;i<Ores.Length;i++)
                {
                    double p=sim.OreWeight(i)/1000.0*Math.Clamp(1+lift/100-(3-i),0,1);
                    rich+=p;
                    if(i>=2) guaranteedRich+=p/rare;
                }
            }


            public double Settle(Harvest hit)
            {
                double value=sim.ExpectedOre(hit,five,echoChance);
                echoChance=rich*(1-five)+guaranteedRich*five;
                double zero=1-one-two-three-four-five;
                five=four*iron;
                four=three*iron;
                three=two*iron;
                two=one*iron;
                one=zero*iron;
                return value;
            }
        }

        double ExpectedOre(Harvest hit,double pity,double echo)
        {
            double value=0, rare=RareWeight()/1000.0;
            long lift=LiftChance;
            for(int i=0;i<Ores.Length;i++)
            for(int j=0;j<=(lift%100==0?0:1);j++)
            {
                ApplyOre(ref hit,i,(int)(lift/100)+j);
                double weight=OreWeight(i)/100000.0*(j==0?100-lift%100:lift%100);
                double chance=weight*(1-pity+(i>=2?pity/rare:0));
                hit.echoed=false;
                value+=hit.Total*(chance-weight*echo);
                if(echo>0)
                {
                    hit.echoed=true;
                    value+=hit.Total*weight*echo;
                }
            }
            return value*(1+BrainChance*.01);
        }

        public struct Harvest
        {
            public double pick, delivery, drill, eruption, assist;
            public bool harvest, critical, pierced, ignited, surge, released, crystal;
            public int ore;
            public double oreBonus;
            public bool echoed;
            public int brainStacks, resonanceLayers, extraCrystals;
            public bool brain => brainStacks>0;
            public double scale;
            // Equipment and combat procs share diminishing returns. Ore and explicit
            // doubling bonuses apply afterwards, so a double is still worth twice as much.
            public int refillPercent;
            public double Total
            {
                get
                {
                    double stones=Math.Round(Math.Pow(pick+delivery+drill+eruption,.14)*scale*
                        OrePercent(ore,oreBonus,echoed)/100*(1+.5*resonanceLayers),MidpointRounding.AwayFromZero)+(critical?2:harvest?1:0);
                    if(refillPercent>0) stones+=Math.Ceiling(stones*refillPercent/100);
                    return stones*(1+brainStacks)+assist;
                }
            }
        }
        public bool muted, autoMine;
        public bool AutoActive => autoMine;
        public double assistRemainder;
        public int treeSelection; // Save ID + 1; zero means no selection, including older saves.
        public float treeZoom, treeFocusX, treeFocusY;
        // One-based so the default in older saves means "resume the furthest unlocked region".
        public int selectedZone;
        // One-based like selectedZone: older saves and new games have no pin.
        public bool CanMine(int id) => id>=0 && id<=Region;
        public int ResumeZone => CanMine(selectedZone-1) ? selectedZone-1 : Region;

        public int Region => Math.Min(cleared / 6, Regions.Length - 1);
        public int pacingStart;
        public int economyVersion;
        public double progressOffset;
        static double Goal(int layer)
        {
            double z=layer/6.0;
            return Math.Round(10000*z*z*(1+59*z*z));
        }

        static double OldGoal(int layer)
        {
            double zone=layer/6.0;
            return Math.Round(10000*zone*zone*Math.Pow(Math.Clamp(zone,1,6),2));
        }
        public double Next => progressOffset+Goal(cleared+1);
        public double Previous => progressOffset+Goal(cleared);
        public bool Seal => total>Next || (total==Next && totalCarry>=0);

        void MigrateProgress()
        {
            // Map the fraction of the old layer, without converting a balance or granting free clears.
            double Old(int layer) => layer==0 ? 0 : LegacyGoals[layer-1]*(1+.9*Math.Max(0,layer-Math.Max(1,pacingStart)));
            if(cleared>=LegacyGoals.Length) progressOffset=total-Goal(cleared);
            else if(total>0)
            {
                double fraction=Math.Clamp((total-Old(cleared))/(Old(cleared+1)-Old(cleared)),0,1);
                progressOffset=total-Goal(cleared)-fraction*(Goal(cleared+1)-Goal(cleared));
            }
            economyVersion=1;
        }

        public bool Migrate(bool restoreLegacyBalance=false)
        {
            if(economyVersion==0) MigrateProgress();
            else if(economyVersion==1)
            {
                double old=OldGoal(cleared);
                double part=Math.Clamp((total-progressOffset-old)/(OldGoal(cleared+1)-old),0,1);
                progressOffset=total-Goal(cleared)-part*(Goal(cleared+1)-Goal(cleared));
            }
            if(economyVersion<3)
            {
                // Old souls were lifetime base rewards; only unspent dust joins the wallet.
                baseSoulsEarned=souls;
                souls+=stardust;
                stardust=0;
                economyVersion=3;
            }
            if(globalRanks?.Length!=GlobalTalents.Length) Array.Resize(ref globalRanks,GlobalTalents.Length);
            if(spent==null || spent.Length!=4) spent=new int[4];
            bool resetTree=ranks!=null && ranks.Length<=BandStart;
            if (levels?.Length != Tools.Length || ranks?.Length != Caps.Length)
            {
                Array.Resize(ref levels,Tools.Length);
                Array.Resize(ref ranks,Caps.Length);
            }
            MigrateBands();
            if(economyVersion<4)
            {
                // Reimburse legacy linear prices only once, never on a mastery save.
                for(int i=1;i<=3;i++)
                {
                    int n=levels[i], cap=Specialization[i];
                    if(n<=cap) continue;
                    double step=i==1?40:i==2?640:5500;
                    stones+=(n-cap)*(Prices[i]+step*(n+cap-1.0)/2)*(100-3*ranks[12])/100;
                    levels[i]=cap;
                }
                economyVersion=4;
            }
            if(economyVersion<5)
            {
                // Bank the old peak multiplier once; future resets pay for depth, not count.
                depthPercent=11L*rebirths;
                economyVersion=5;
            }
            // Calculate legacy balances only after refunding the old talent tree.
            if(resetTree)
            {
                Array.Clear(ranks,0,ranks.Length);
                inheritedRanks=0;
                treeSelection=0;
                treeZoom=treeFocusX=treeFocusY=0;
            }
            if(restoreLegacyBalance)
                Crystals=(int)Math.Clamp((long)Earned(cleared)+2*globalRanks[1]+minedCrystals-crystalSpent
                    -(TalentRanks-inheritedRanks),0,int.MaxValue);
            stones=Math.Round(stones,MidpointRounding.AwayFromZero);
            total=Math.Round(total,MidpointRounding.AwayFromZero);
            return resetTree && cleared>0;
        }

        public static readonly string[] GlobalTalents={"星海之力","灵感菇储备","工具精算","离线开采"};
        public const int GlobalCap=5;
        public int[] globalRanks=new int[GlobalTalents.Length];
        public int rebirths, souls, ascensions, prestige, baseSoulsEarned;
        public int stardust; // Legacy saves only.
        int BaseSoulGain => cleared/6;
        public int RebirthGain => BaseSoulGain+BonusSoulGain;
        public int RebirthBonus => (int)(15*Math.Sqrt(baseSoulsEarned));
        public int PermanentBonus => (int)(5*Math.Sqrt(prestige))+10*globalRanks[0];
        public int GlobalBonus => PermanentBonus+RebirthBonus;
        public long depthPercent;
        public long DepthGain(int layers)
        {
            if(layers<6) return 0;
            // Layers 7–12 pay 1 point each, 13–18 pay 2, and so on.
            long extra=layers-6, groups=extra/6;
            return (rebirths==0?5:0)+3*groups*(groups+1)+(extra%6)*(groups+1);
        }

        public double OfflinePercent => OfflineEfficiency(globalRanks[3]);
        public double OfflineEfficiency(int rank) => (25+10*rank)*(1+.01*Perk(23));
        public const int AscensionLayer=18;
        int BonusSoulGain => cleared<AscensionLayer ? 0 : BaseSoulGain-2+baseSoulsEarned/3;

        public bool LearnGlobal(int id)
        {
            if((uint)id>=globalRanks.Length || globalRanks[id]>=GlobalCap || souls<=globalRanks[id]) return false;
            globalRanks[id]++;
            if(id==1) AddMushrooms(2);
            souls-=globalRanks[id];
            return true;
        }

        public QuarryRun Rebirth()
        {
            if(RebirthGain<=0) return this;
            int extra=BonusSoulGain;
            // The first six layers still pay ice, but only fund permanent growth once.
            int permanentSouls=BaseSoulGain-(rebirths==0?0:1);
            return new QuarryRun {
                achievements=achievements, challenges=challenges, claimed=claimed,
                previousStrikes=previousStrikes+strikes, bestLayer=Math.Max(bestLayer,cleared),
                economyVersion=5, muted=muted, autoMine=autoMine, autoUpgrade=autoUpgrade,
                treeSelection=treeSelection, autoTalent=autoTalent, treeZoom=treeZoom, treeFocusX=treeFocusX, treeFocusY=treeFocusY,
                members=(int[])members.Clone(), band=band, autoRecruit=autoRecruit,
                rebirths=rebirths+1, souls=souls+RebirthGain,
                depthPercent=depthPercent+DepthGain(cleared),
                baseSoulsEarned=baseSoulsEarned+permanentSouls, ascensions=ascensions+(extra>0?1:0), prestige=prestige+extra,
                ranks=(int[])ranks.Clone(), inheritedRanks=TalentRanks,
                globalRanks=(int[])globalRanks.Clone(), Crystals=2*globalRanks[1]
            };
        }

        public bool TreeFull
        {
            get
            {
                for(int i=0;i<Caps.Length;i++) if(ranks[i]<Caps[i]) return false;
                return true;
            }
        }
        public int Crystals;
        void AddMushrooms(int count) => Crystals=(int)Math.Min(int.MaxValue,(long)Crystals+count);

        static int Earned(int layers) => layers + 2*(layers/6);
        public int NextCrystals => Earned(cleared+1)-Earned(cleared);
        public int Bonus => 100+5*Math.Min(cleared,36)+(int)(15*Math.Sqrt(Math.Max(0,cleared-36)));
        public int Critical => 3 + ActiveRanks[1] + (frenzy>0 ? 2*ActiveRanks[27] : 0);
        public int Interval => 8 - ActiveRanks[2];
        public float Duration => (float)((9+ActiveRanks[8])*(1+.01*Math.Min(100,Perk(14))));
        double DurationOverflow => Math.Max(0,Perk(14)-100);
        public int HeatGoal => 38 - 3*ActiveRanks[10];
        public bool Scout => ActiveRanks[14] > 0;
        public double Rage => 3+.25*ActiveRanks[9];
        public double Pierce => 3+.5*ActiveRanks[6];

        // Pick upgrades taper off; the handle is the dedicated speed upgrade.
        public double Speed(int pickExtra=0,int handleExtra=0)
        {
            double lv=levels[0]+(double)pickExtra;
            int speed=100+(int)(45*lv/(lv+12))+10*BaseLevel(Handle,levels[Handle]+handleExtra)
                +8*ActiveRanks[16]+(frenzy>0 ? 15*ActiveRanks[26] : 0);
            return speed;
        }
        // The pick gates real inputs; the handle still improves yield and recovery.
        double BaseTapRate(int extra=0,int speedExtra=0) =>
            Math.Min(12,3+.25*BaseLevel(Handle,levels[Handle]+speedExtra)+Math.Floor(3*Math.Log(1.0+levels[0]+extra,2)+1e-8)/10);

        public double TapRate(int extra=0,int speedExtra=0) =>
            Math.Min(12,BaseTapRate(extra,speedExtra)*(1+.01*Perk(2)));
        double SpeedOverflow => Math.Max(0,Perk(2)-100*(12/BaseTapRate()-1));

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
            (int)Math.Round((30+10*ActiveRanks[17])*Math.Clamp((.55f-seconds)/.41f,0,1));

        public double Stat(int i,int extra=0)
        {
            if (i==Luck) return Fortune(extra);
            if (i==Handle) return Speed(0,extra);
            double scale = i switch
            {
                0 => 1+.18*ActiveRanks[0],
                1 => 1+.25*ActiveRanks[13],
                2 => 1+.20*ActiveRanks[4]+.10*ActiveRanks[5],
                _ => 1+.08*ActiveRanks[8]
            };
            // Auxiliary equipment scales with the pick after its workshop unlock.
            int level=BaseLevel(i,levels[i]+extra);
            double value=level*(double)Yields[i]+(i==0?1:0);
            if(i>0 && level>0) value+=(double)levels[0]*level*.12;
            if(i==2) scale+=.01*Perk(21);
            return Math.Ceiling(value*scale*Bonus/100);
        }

        // Keep previously learned talents available in saves with a missing parent.
        public bool Revealed(int i) => ranks[i]>0 || TalentParent[i]<0 || ranks[TalentParent[i]]>0;

        public bool autoTalent;

        public bool TryAutoTalent()
        {
            if(!autoTalent || outsideMine || !AutoUpgradeUnlocked || Crystals<=0) return false;
            int best=-1;
            for(int i=0;i<Caps.Length;i++)
                if(ranks[i]<Caps[i] && Revealed(i) && (best<0 || ranks[i]<ranks[best]))
                    best=i;
            return best>=0 && Learn(best);
        }

        public bool Learn(int i)
        {
            if (outsideMine || !Revealed(i) || Crystals <= 0 || ranks[i] >= Caps[i]) return false;
            Crystals--;
            ranks[i]++;
            return true;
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
            double mean=ExpectedOre(hit,GuaranteedOre?1:0,EchoReady?1:0);
            double stored=tool==1 ? Stat(1)*active : tool==3 ? Stat(3)*workRate : 0;
            double special=tool switch
            {
                0=>Math.Ceiling(Stat(0)*active*Critical*(perfect?1+.4*ActiveRanks[22]:1)),
                1=>Math.Ceiling(stored*4*DeliveryFactor),
                2=>Math.Ceiling(Stat(2)*active*Pierce),
                3=>Math.Ceiling(stored*Rage),
                _=>31000.0/Speed()
            };
            return (mean,stored,special);
        }

        double DeliveryFactor => 1+.5*ActiveRanks[15]+.12*ActiveRanks[28]+.01*Perk(3);
        double DepthScale
        {
            get
            {
                double depthBonus=Math.Clamp(cleared/6.0,1,6);
                return (.5+.025*Math.Min(20,cleared))*depthBonus*depthBonus*(1+.01*depthPercent);
            }
        }

        Harvest Produce(float seconds,bool perfect,double quality,bool manual,out double active,out double workRate)
        {
            Harvest h=default;
            h.scale=DepthScale*(1+.01*MiningBonus());
            // A click is a full hit, not the time since the last hit. Puzzles still bank effort.
            double effort=manual ? 1+TempoBonus(seconds)*.01 : Math.Min(seconds,12)*4.55;
            int triggers=Triggers(perfect,out int load,out int advance);
            combo=combo%5+1;
            h.refillPercent=RefillBonus;
            strikes++;
            h.critical=(triggers&Hammer)!=0;
            h.harvest=perfect;
            h.pierced=(triggers&Beam)!=0;
            if (perfect) spots++;
            pursuit=perfect && ActiveRanks[38]>0;
            bool full=(triggers&Magnet)!=0;
            if (levels[2]>0) depth=(depth+advance)%4;
            if (frenzy<=0)
            {
                double gain=effort/4.55*Speed()*.01*(perfect?1.3+.25*ActiveRanks[21]:1);
                if (h.critical) gain+=ActiveRanks[25];
                if (h.pierced) gain+=ActiveRanks[29];
                heat+=(float)(gain*(1+.10*ActiveRanks[24])*(1+.01*Perk(4)));
                if (heat>=HeatGoal)
                {
                    heat=0;
                    frenzy=Duration;
                    h.ignited=true;
                }
            }

            h.surge=resonance>0;
            if (h.surge) resonance--;
            if ((h.pierced && ActiveRanks[7]>0) || (perfect && ActiveRanks[23]>0)) resonance=2;
            double work=effort*Speed()*.01*ChainBonus*quality*(h.surge?1.3:1)*(perfect?1+.12*ActiveRanks[20]:1);
            workRate=work;
            active=work*(frenzy>0?Rage:1);
            double pickFactor=(h.critical?Critical:1)*(perfect?1+.4*ActiveRanks[22]:1);
            h.pick=Math.Ceiling(Stat(0)*active*(pickFactor+(full?ActiveRanks[30]:0)));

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
            // Forecast and live strikes both pass through here.
            double bonus=combo==1?Perk(17):combo==5?Perk(19):0;
            if(h.critical) bonus+=Perk(1);
            if(combo==3) bonus+=Perk(5);
            if(frenzy>0) bonus+=Perk(10)+DurationOverflow;
            if(perfect) bonus+=Perk(15);
            double Extra(int slot) => MiningTalents[slot].percent*ActiveRanks[RhythmStart+slot];
            bonus+=Extra(combo switch { 1=>0, 2=>1, 5=>3, _=>2 });
            if(h.critical) bonus+=Extra(4);
            if(perfect) bonus+=Extra(5);
            if(h.surge) bonus+=Extra(6);
            if(frenzy>0) bonus+=Extra(7);
            h.scale*=1+.01*bonus;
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

        // Forecast one bounded sample regardless of absence length. Don't spend real boosts,
        // tap cooldowns, guarantees or puzzle progress; passive income only pays stones.
        public double IdleRate()
        {
            var sample=PreviewTool(0,0);
            sample.SetRegion(0);
            sample.crates=sample.combo=sample.depth=sample.resonance=0;
            sample.cargo=sample.reserve=sample.frenzy=sample.heat=0;
            sample.oreEcho=false;
            sample.ironStreak=0;
            double value=0, elapsed=0;
            var ores=new OreForecast(sample);
            const int count=120;
            for(int i=0;i<count;i++)
            {
                float dt=(float)(1/sample.TapRate());
                elapsed+=dt;
                sample.frenzy=Math.Max(0,sample.frenzy-dt);
                var hit=sample.ForecastStrike(dt,sample.combo==4,1);
                value+=ores.Settle(hit);
            }
            return value/elapsed;
        }

        public long savedUtcTicks;
        public double idleRemainder;
        public double SettleIdle(long now,bool offline)
        {
            long start=savedUtcTicks;
            if(now<=start) return 0;
            savedUtcTicks=now;
            if(start<=0) return 0;
            double seconds=(now-start)/(double)TimeSpan.TicksPerSecond;
            if(offline) seconds*=OfflinePercent*.01;
            double production=ProducePlants(seconds);
            if(!offline && !autoMine) return production;
            double amount=idleRemainder+seconds*IdleRate();
            double earned=Math.Floor(amount);
            idleRemainder=amount-earned;
            Credit(earned);
            return earned+production;
        }

        public double MushroomChance(bool enhanced) =>
            Math.Min(1,(enhanced?.006:.002)*(1+.01*Perk(9)));

        // Resolve one deliberate move, never a frame tick.
        public Harvest Resolve(float seconds, bool perfect, double quality, bool manual=false, bool assisted=false)
        {
            if (Seal || quality<=0 || seconds<=0) return default;
            Harvest h=Produce(seconds,perfect,quality,manual,out _,out double work);
            FinishSkills(h);
            // Star crystals are independent of the ore multiplier.
            ResolveOre(ref h);
            h.brainStacks=RollStacks(BrainChance);
            h.crystal=UntilCrystal<=1 || drops.NextDouble()<MushroomChance(perfect || h.critical || combo==5);
            if (h.crystal)
            {
                h.extraCrystals=RollStacks(CupChance);
                AddMushrooms(1+h.extraCrystals);
                minedCrystals=(int)Math.Min(int.MaxValue,(long)minedCrystals+1+h.extraCrystals);
                if(h.extraCrystals>0 && TreeFull) reserve+=Stat(Cup)*work*h.extraCrystals;
                dryHits=0;
            }
            else dryHits++;
            // Assistance applies only to stones.
            if (assisted)
            {
                double extra=h.Total*.25+assistRemainder;
                h.assist=Math.Floor(extra);
                assistRemainder=extra-h.assist;
            }
            Credit(h.Total);
            return h;
        }

        public bool BreakLayer()
        {
            if (!Seal) return false;
            AddMushrooms(NextCrystals);
            cleared++;
            if (ActiveRanks[11]>0) { frenzy = Duration; if(levels[3]>0) Recharge(3); }
            return true;
        }

        // Price the cumulative curve so bulk and single purchases round identically.
        public double Cost(int i,int count) =>
            Math.Ceiling(TotalPrice(i,levels[i]+count))-Math.Ceiling(TotalPrice(i,levels[i]));

        double TotalPrice(int i,int n)
        {
            double raw;
            if(i==0) raw=n*(8+2.0*(n-1)+(n-1.0)*(n-1)/25);
            else
            {
                int level=BaseLevel(i,n);
                double growth=Math.Pow(2.2,level);
                raw=Math.Round(Prices[i]*(growth-1)/1.2,5);
                // Match the next exponential price, then use a cubic total to avoid overflow.
                double k=n-level;
                if(k>0)
                {
                    // Keep the entry price; make whole stacks reachable without flattening late costs.
                    double x=k-1;
                    double curve=i is Brain or Cup or Luck ? 1+.06*x+.001*x*x : 1+.35*x+.05*x*x;
                    raw+=Prices[i]*growth*k*curve;
                }
            }
            double discounted=raw*(100-3*ActiveRanks[12]-4*globalRanks[2])/100*ToolFactor(members[22]);
            return Math.Max(n,Math.Round(discounted,6));
        }

        public int Quantity(int i,int quantity)
        {
            int remaining=int.MaxValue-levels[i];
            if(quantity>0) return Math.Min(remaining,quantity);
            if(remaining<2) return remaining;
            // Keep a one-level quote when nothing is affordable.
            int low=1, high=2;
            while(high<remaining && CanPay(Cost(i,high)))
            {
                low=high;
                high=(int)Math.Min(remaining,2L*high);
            }
            while(low<high)
            {
                int mid=low+(high-low+1)/2;
                if(CanPay(Cost(i,mid))) low=mid;
                else high=mid-1;
            }
            return low;
        }

        public bool autoUpgrade;
        public bool TryAutoUpgrade()
        {
            if(!autoUpgrade || !AutoUpgradeUnlocked) return false;
            // Give each tool one turn, buying expensive eligible levels before cheaper ones shrink the budget.
            Span<double> prices=stackalloc double[Tools.Length];
            for(int i=0;i<prices.Length;i++)
                prices[i]=levels[i]==int.MaxValue ? 0 : Cost(i,1);

            bool changed=false;
            while(true)
            {
                int best=-1;
                for(int i=0;i<prices.Length;i++)
                    if(prices[i]>0 && CanPay(prices[i]) && (best<0 || prices[i]>prices[best]))
                        best=i;
                if(best<0) return changed;
                prices[best]=0;
                changed|=Buy(best,1);
            }
        }

        public bool Buy(int i,int quantity)
        {
            int count = Quantity(i, quantity);
            double cost = Cost(i, count);
            if (count<=0 || cost<=0 || !double.IsFinite(cost) || !CanPay(cost)) return false;
            Add(ref stones,ref balanceCarry,-cost);
            levels[i] += count;
            return true;
        }

        public static string Number(double v) => v>=1e12 ? v.ToString("0.###E+0",CultureInfo.InvariantCulture) :
            v>=1e8 ? (v/1e8).ToString("0.##")+"亿" :
            v>=1e6 ? (v/1e4).ToString("0.##")+"万" : v.ToString("#,0", CultureInfo.InvariantCulture);
    }
}
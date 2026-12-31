using System;

namespace PenguinQuarry
{
    public sealed partial class QuarryRun
    {
        public static readonly string[] Bands={"MyGO!!!!!","Ave Mujica","Roselia","Afterglow","Poppin'Party"};
        public const int BandSize=5;
        public int[] members=new int[Bands.Length*BandSize];
        public int band;
        public bool autoRecruit;
        public double fraction, balanceCarry, totalCarry;
        // Legacy facilities retain their base production until the next rebirth.
        public int[] plants;
        public double research, legacyRate;

        // Preserve small integer payouts even when the high part is above 2^53.
        static void Add(ref double value,ref double carry,double delta)
        {
            double next=value+delta;
            carry+=Math.Abs(value)>=Math.Abs(delta)?(value-next)+delta:(delta-next)+value;
            value=next+carry;
            carry-=value-next;
        }

        void Credit(double amount)
        {
            Add(ref stones,ref balanceCarry,amount);
            Add(ref total,ref totalCarry,amount);
        }

        public bool CanPay(double amount) => amount<stones || (amount==stones && balanceCarry>=0);

        void MigrateBands()
        {
            if(members?.Length!=Bands.Length*BandSize) Array.Resize(ref members,Bands.Length*BandSize);
            band=Math.Clamp(band,0,Bands.Length-1);
            if(plants==null || plants.Length==0) return;
            Array.Resize(ref plants,8);
            double[] output={.25,2,18,180,2500,38000,56e4,8e6};
            for(int i=0;i<plants.Length;i++)
            {
                int n=plants[i];
                double mult=n<10?1:n<25?2:n<50?4:n<100?12:60*Math.Pow(2,n/100-1);
                if(i==1) mult*=(levels[Refill]>=5?1.2:1)*(1+.1*Math.Min(5,plants[2]/5));
                if(i==2 && levels[Brain]>=5) mult*=1.2;
                if(i==3 && levels[Cup]>=3) mult*=1.25;
                if(i<7 && research>=7*(45*60+23.25*3600*.25))
                    mult*=1+.05*Math.Min(20,plants[i+1]);
                legacyRate+=n*output[i]*mult;
            }
            plants=null;
        }

        // Every ten copies raises the next unit price by one crystal.
        static long RecruitmentTotal(long n) => (n/10)*(n/10+1)*5+n%10*(n/10+1);
        public long RecruitPrice(int id,int count) =>
            RecruitmentTotal((long)members[id]+count)-RecruitmentTotal(members[id]);

        public int MaxRecruits(int id)
        {
            int lo=0,hi=Math.Min(Crystals,int.MaxValue-members[id]);
            while(lo<hi)
            {
                int mid=lo+(int)(((long)hi-lo+1)/2);
                if(RecruitPrice(id,mid)<=Crystals) lo=mid; else hi=mid-1;
            }
            return lo;
        }

        public bool Recruit(int id,int count)
        {
            if((uint)id>=members.Length || count<1 || count>int.MaxValue-members[id]) return false;
            long cost=RecruitPrice(id,count);
            if(cost>Crystals) return false;
            Crystals-=(int)cost;
            crystalSpent=(int)Math.Min(int.MaxValue,crystalSpent+cost);
            members[id]+=count;
            return true;
        }

        public bool TryAutoRecruit()
        {
            if(!autoRecruit || !AutoUpgradeUnlocked || Crystals<=0 || (autoTalent && !TreeFull)) return false;

            int lowest=int.MaxValue;
            foreach(int count in members) lowest=Math.Min(lowest,count);
            if(lowest==int.MaxValue) return false;

            // Visit all bands before the next slot so small balances are shared across bands.
            bool changed=false;
            for(int slot=0;slot<BandSize;slot++)
                for(int group=0;group<Bands.Length;group++)
                {
                    int id=group*BandSize+slot;
                    if(members[id]!=lowest) continue;
                    if(!Recruit(id,1)) return changed;
                    changed=true;
                }
            return changed;
        }

        // Portrait numbers and save slots share this order. Append, never reorder.
        public static readonly (string name,string effect,double percent)[] Members={
            ("高松灯","配石收益",3),
            ("要乐奈","重击收益",20),
            ("千早爱音","配石速度",2),
            ("长崎素世","满载奖励",15),
            ("椎名立希","狂热进度增长速度",6),
            ("三角初华","连击第 3 下收益",15),
            ("若叶睦","紫晶收益",25),
            ("丰川祥子","全部乐队产量",5),
            ("八幡海铃","翡翠收益",12),
            ("祐天寺若麦","灵感菇随机掉率",5),
            ("凑友希那","狂热期间配石收益",10),
            ("冰川纱夜","黄金收益",50),
            ("白金燐子","每通关一层总产量",0.2),
            ("今井莉莎","全部乐队产量",2),
            ("宇田川亚子","狂热时长",3),
            ("美竹兰","大丰收收益",15),
            ("青叶摩卡","铁矿收益",6),
            ("羽泽鸫","连击第 1 下收益",18),
            ("上原绯玛丽","赤霞石收益",150),
            ("宇田川巴","连击第 5 下收益",20),
            ("户山香澄","全部石头产量",1.5),
            ("花园多惠","鬼脑额外产量",20),
            ("市谷有咲","工具价格",1.5),
            ("牛込里美","离线收益",8),
            ("山吹沙绫","全部乐队产量",1),
        };

        // Only the copies inside each tier receive its reduced weight.
        public static double EffectiveCopies(int n) => n<=10?n:n<=25?10+(n-10)*.75:
            n<=50?21.25+(n-25)*.50:n<=100?33.75+(n-50)*.30:48.75+(n-100)*.15;

        public double MemberPercent(int id,int count)
        {
            int bonus=10*ActiveRanks[BandStart+id/BandSize]+20*ActiveRanks[MemberStart+id];
            return Members[id].percent*EffectiveCopies(count)*(1+.01*bonus);
        }
        double Perk(int id) => MemberPercent(id,members[id]);

        int CrewCount
        {
            get
            {
                int sum=0;
                foreach(int count in members) sum+=count;
                return sum;
            }
        }

        double SharedPercent(int count) => .5*count+Perk(20)+Math.Min(50,cleared)*Perk(12);

        // A reciprocal price curve gives 1.5% off the first copy, never a free level.
        public double ToolFactor(int count)
        {
            double p=Members[22].percent;
            return (100-p)/(100-p+MemberPercent(22,count));
        }

        public double FacilityRate()
        {
            int count=CrewCount;
            if(count==0 && legacyRate==0) return 0;
            // Each member produces 5% of steady pick throughput. No timed procs or IdleRate simulation.
            double basis=DepthScale*Math.Pow(Stat(0),.14)*BaseTapRate();
            double rate=legacyRate+.05*count*basis;
            return rate*(1+.01*(GlobalBonus+SharedPercent(count)+Perk(7)+Perk(13)+Perk(24)));
        }

        public double ProducePlants(double seconds)
        {
            double rate=FacilityRate();
            if(rate<=0 || seconds<=0) return 0;
            double earned=fraction+seconds*rate;
            double whole=Math.Floor(earned);
            fraction=earned-whole;
            Credit(whole);
            return whole;
        }

    }
}

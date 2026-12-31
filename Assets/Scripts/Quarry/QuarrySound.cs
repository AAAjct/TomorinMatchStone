using System;
using UnityEngine;

namespace PenguinQuarry
{
    [Serializable]
    public sealed class QuarrySound : IDisposable
    {
        AudioSource effects, bass;
        AudioClip impact, stoneHit, rewardSoft, rewardBright;
        AudioClip[] stoneHits;
        static readonly int[] StrikeOrder={0,1,3,2,1,0,2,3,1,2,0,3};
        int strikeIndex;
        float nextStrike, nextCue;
        float lastReward=-1, denseUntil;
        bool Dense => Time.unscaledTime<denseUntil;
        AudioClip tap, buy, claim, slide, toggle;

        static AudioClip Load(string name) => Resources.Load<AudioClip>("Quarry/" + name);

        public QuarrySound(GameObject owner)
        {
            RestoreClips();
            effects = owner.AddComponent<AudioSource>();
            bass = owner.AddComponent<AudioSource>();
            bass.playOnAwake=false;
            effects.playOnAwake = false;
        }

        // Generated clips may be unloaded while scripts reload, even if the sources survive.
        public void RestoreClips()
        {
            if (stoneHits==null || stoneHits.Length!=4)
                stoneHits=new AudioClip[4];
            for (int i=0;i<stoneHits.Length;i++)
                if (!stoneHits[i]) stoneHits[i]=Load("StoneClack"+(i+1));
            if (!impact) impact=Thump(false);
            if (!stoneHit) stoneHit=Thump(true);
            if (!rewardSoft) rewardSoft=Load("JadeSoft");
            if (!rewardBright) rewardBright=Load("JadeBright");
            if (!tap) tap=Load("Button");
            if (!claim) claim=Load("UIReward");
            if (!slide) slide=Load("UISlide");
            if (!toggle) toggle=Load("UIToggle");
            if (!buy) buy=Load("Coin");
        }

        public float Volume
        {
            set
            {
                effects.mute=bass.mute=false;
                effects.volume=bass.volume=value;
            }
        }
        // The canvas can be disabled while a panel callback is still running.
        void PlayEffect(AudioClip clip,float volume)
        {
            if (effects && effects.isActiveAndEnabled) effects.PlayOneShot(clip,volume);
        }

        public void Claim() => PlayEffect(claim,.33f);
        public void Slide() => PlayEffect(slide,.23f);
        public void Toggle() => PlayEffect(toggle,.28f);
        public void Tap() => PlayEffect(tap,.45f);
        public void Talent() => PlayEffect(rewardBright,.12f);
        public void Buy() => PlayEffect(buy,.45f);

        public void Strike(bool heavy)
        {
            float now=Time.unscaledTime;
            if (now<nextStrike || !bass || !bass.isActiveAndEnabled) return;
            nextStrike=now+(Dense?.32f:.25f);
            if (Dense) bass.PlayOneShot(impact,(heavy?.17f:.12f)*.62f);
            else bass.PlayOneShot(stoneHit,heavy?.18f:.145f);
        }

        void Cue(bool bright)
        {
            float now=Time.unscaledTime;
            if (now<nextCue) return;
            // At most one reward per burst, even when several events land together.
            nextCue=now+(Dense?.85f:.6f);
            PlayEffect(bright ? rewardBright : rewardSoft,Dense?.036f:.058f);
        }

        public void Reward(int region, bool heavy, bool perfect)
        {
            float now=Time.unscaledTime;
            if (now-lastReward<.15f) denseUntil=now+.3f;
            lastReward=now;
            if (region==0)
            {
                // 76 ms samples fit between strikes at the 12 Hz cap.
                var clip=stoneHits[StrikeOrder[strikeIndex]];
                strikeIndex=(strikeIndex+1)%StrikeOrder.Length;
                PlayEffect(clip ? clip : stoneHit,(heavy?.21f:.17f)*(Dense?.62f:1f));
            }
            if (perfect) Cue(true);
            else if (region!=0 && region!=3) Cue(heavy);
        }

        public void RichOre(bool jackpot) => Cue(jackpot);
        public void Star(bool landed=false) => Cue(landed);
        public void Discover() => Cue(true);

        // One short, rounded knock without debris or rebounds.
        static AudioClip Thump(bool crisp)
        {
            const int rate=32000;
            var samples=new float[rate/5];
            for (int i=0;i<samples.Length;i++)
            {
                double t=i/(double)rate;
                double phase=2*Math.PI*(155*t+1.4*(1-Math.Exp(-45*t)));
                double envelope=Math.Min(1,t*100)*Math.Exp(-25*t)*Math.Min(1,(samples.Length-i)/320.0);
                double hit=Math.Sin(phase)*envelope;
                // A short stone contact stays audible above the music on small speakers.
                if (crisp)
                    hit+=Math.Min(1,t*1400)*Math.Exp(-115*t)*
                        (.36*Math.Sin(2*Math.PI*1020*t)+.23*Math.Sin(2*Math.PI*2370*t));
                samples[i]=(float)hit;
            }
            var clip=AudioClip.Create(crisp?"Stone hit":"Rock impact",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(impact);
            UnityEngine.Object.Destroy(stoneHit);
            UnityEngine.Object.Destroy(bass);
            UnityEngine.Object.Destroy(effects);
        }
    }
}
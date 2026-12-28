using System;
using UnityEngine;

namespace PenguinQuarry
{
    public sealed class QuarrySound : IDisposable
    {
        readonly AudioSource music, effects, bass;
        readonly AudioClip impact=Thump();
        readonly AudioClip starRise=Chime(false), starLand=Chime(true);
        float nextStrike, nextCue;
        readonly AudioClip crystal = Load("Crystal"), glint = Load("Glint");
        readonly AudioClip tap = Load("Button"), buy = Load("Coin"), discover = Load("Discover");

        static AudioClip Load(string name) => Resources.Load<AudioClip>("Quarry/" + name);

        public QuarrySound(GameObject owner, bool muted = false)
        {
            music = owner.AddComponent<AudioSource>();
            effects = owner.AddComponent<AudioSource>();
            bass = owner.AddComponent<AudioSource>();
            bass.playOnAwake=false;
            music.playOnAwake = effects.playOnAwake = false;
            music.volume = .32f;
            music.loop = true;
            music.clip = Load("SunlitValley");
            Muted = muted;
            music.Play();
        }

        public bool Muted { set => music.mute = effects.mute = bass.mute = value; }
        public void Tap() => effects.PlayOneShot(tap,.45f);
        public void Buy() => effects.PlayOneShot(buy,.45f);

        public void Strike(bool heavy)
        {
            float now=Time.unscaledTime;
            if (now<nextStrike) return;
            nextStrike=now+.25f;
            bass.PlayOneShot(impact,heavy?.17f:.12f);
        }

        void Cue(AudioClip clip,float volume)
        {
            float now=Time.unscaledTime;
            if (now<nextCue) return;
            nextCue=now+.6f;
            effects.PlayOneShot(clip,volume);
        }

        public void Reward(int region, bool heavy, bool perfect)
        {
            if (region==0) Strike(heavy);
            if (perfect) Cue(crystal,.12f);
            else if (region!=0 && region!=3) Cue(glint,heavy?.13f:.09f);
        }

        public void RichOre(bool jackpot) => Cue(jackpot?discover:glint,.12f);

        public void Star(bool landed=false) => Cue(landed?starLand:starRise,.12f);

        // A bright rising fifth over the pick, resolved an octave higher at the tree.
        static AudioClip Chime(bool landed)
        {
            const int rate=32000;
            var samples=new float[rate/2];
            void Bell(double hz,double delay,double volume)
            {
                for (int i=(int)(delay*rate);i<samples.Length;i++)
                {
                    double t=i/(double)rate-delay, phase=2*Math.PI*hz*t;
                    double tone=Math.Sin(phase)+.32*Math.Sin(phase*2.01)*Math.Exp(-13*t)
                        +.14*Math.Sin(phase*3.97)*Math.Exp(-29*t);
                    samples[i]+=(float)(tone*volume*Math.Min(1,t*450)*Math.Exp(-9*t)
                        *Math.Min(1,(samples.Length-i)/320.0));
                }
            }
            if (landed) Bell(1568,0,.64);
            else { Bell(784,0,.56); Bell(1175,.092,.49); }
            var clip=AudioClip.Create(landed?"Star arrival":"Star lift",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        // One short, rounded knock without debris or rebounds.
        static AudioClip Thump()
        {
            const int rate=32000;
            var samples=new float[rate/5];
            for (int i=0;i<samples.Length;i++)
            {
                double t=i/(double)rate;
                double phase=2*Math.PI*(155*t+1.4*(1-Math.Exp(-45*t)));
                double envelope=Math.Min(1,t*100)*Math.Exp(-25*t)*Math.Min(1,(samples.Length-i)/320.0);
                samples[i]=(float)(Math.Sin(phase)*envelope);
            }
            var clip=AudioClip.Create("Rock impact",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        public void Discover()
        {
            effects.PlayOneShot(glint,.28f);
            effects.PlayOneShot(discover,.39f);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(starRise);
            UnityEngine.Object.Destroy(starLand);
            UnityEngine.Object.Destroy(impact);
            UnityEngine.Object.Destroy(bass);
            UnityEngine.Object.Destroy(music);
            UnityEngine.Object.Destroy(effects);
        }
    }
}
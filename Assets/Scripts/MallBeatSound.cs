using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private AudioSource groove;
        private AudioClip countIn,downbeat,backbeat,pluck,chord;
        // Three original bass lines. Keep the rhythm clock visual even with audio muted.
        private static readonly int[][] BassLines={
            new[]{0,0,7,10,12,7,5,7},
            new[]{5,7,12,10,5,5,3,0},
            new[]{0,12,10,7,8,10,7,3}
        };

        private void PlayStep(int step)
        {
            if(groove==null)
            {
                groove=gameObject.AddComponent<AudioSource>();
                groove.playOnAwake=false;
                groove.volume=.39f;
                countIn=Note("Sticks",0,.103f);
                downbeat=Note("Kick",1,.229f);
                backbeat=Note("Snare",2,.163f);
                pluck=Note("Plucked bass",3,.455f);
                chord=Note("Electric keys",4,.421f);
            }
            if(step<0) { groove.PlayOneShot(countIn,.64f); return; }
            int root=BassLines[(Day-1)%3][step%8];
            groove.PlayOneShot(step%2==0 ? downbeat : backbeat);
            PlayTone(pluck,root,.83f);
        }

        // Pitch each held note separately, so a fast tap cannot retune a ringing chord.
        private readonly AudioSource[] noteVoices=new AudioSource[3];
        private int nextVoice;
        private void PlayTone(AudioClip clip,int transpose,float gain)
        {
            int slot=nextVoice++%noteVoices.Length;
            var voice=noteVoices[slot];
            if(voice==null)
            {
                voice=noteVoices[slot]=gameObject.AddComponent<AudioSource>();
                voice.playOnAwake=false;
            }
            voice.pitch=Mathf.Pow(2f,transpose/12f);
            voice.volume=.39f*gain;
            voice.clip=clip;
            voice.Play();
        }

        private void PlayAccent(int index)
        {
            if (chord==null) PlayStep(-1);
            PlayTone(chord,BassLines[(Day-1)%3][index],.67f);
        }

        private void PlayFinish(bool great)
        {
            if (chord==null) return;
            PlayTone(chord,great ? 12 : -5,.85f);
            if(great) PlayTone(pluck,0,.8f);
        }

        private static AudioClip Note(string title,int type,float length)
        {
            const int rate=24000;
            var samples=new float[Mathf.CeilToInt(rate*length)];
            var noise=new System.Random(874);
            float last=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate, angle=2*Mathf.PI*t;
                float white=(float)noise.NextDouble()-.5f;
                float high=white-last;
                last=white;
                float sample=type switch
                {
                    0=>(.5f*Mathf.Sin(angle*1450)+.54f*high)*Mathf.Exp(-43*t),
                    1=>.85f*Mathf.Sin(angle*53+19*(1-Mathf.Exp(-42*t)))*Mathf.Exp(-15*t),
                    2=>(.72f*high+.27f*Mathf.Sin(angle*195))*Mathf.Exp(-23*t),
                    3=>(.52f*Mathf.Sin(angle*82.407f)+.25f*Mathf.Sin(angle*164.814f)+
                        .12f*Mathf.Sin(angle*247.22f))*Mathf.Exp(-8*t),
                    _=>(.42f*Mathf.Sin(angle*329.628f)+.28f*Mathf.Sin(angle*493.88f)+
                        .16f*Mathf.Sin(angle*659.256f))*Mathf.Exp(-9*t)
                };
                samples[i]=sample*Mathf.Clamp01(t*500)*Mathf.Clamp01((length-t)*100);
            }
            var clip=AudioClip.Create(title,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        private void ReleaseBeatSounds()
        {
            if(countIn==null) return;
            Destroy(countIn);
            Destroy(downbeat);
            Destroy(backbeat);
            Destroy(pluck);
            Destroy(chord);
        }
    }
}

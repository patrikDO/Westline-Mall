using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // Shared by the night loaner and the manager's prize.
    internal sealed class PulseGun
    {
        private readonly Transform root,rotor,muzzle,flare;
        private readonly Renderer[] meter=new Renderer[9], trim=new Renderer[3];
        private readonly Renderer core;
        private readonly LineRenderer shot;
        private readonly MallArt a;
        private readonly AudioSource voice;
        private readonly AudioClip[] cues=new AudioClip[5];
        private Vector3 impact;
        internal PulseGun(Transform view,Transform scene,MallArt art)
        {
            a=art;
            root=Group(view,"Pulsar",Vector3.zero);
            root.localScale=Vector3.one*.689f;
            root.localRotation=Quaternion.Euler(-11,-17,-4);
            Grip(root,a);
            a.Beveled(root,"Grip",new(.011f,-.059f,-.025f),new(.063f,.13f,.072f),a.Black);
            var casing=Group(root,"Reactor",new(0,.029f,0));
            a.Beveled(casing,"Housing",new(0,.011f,.083f),new(.17f,.16f,.292f),a.BannerPurple);
            a.Beveled(casing,"Case",new(0,-.045f,.129f),new(.14f,.094f,.272f),a.Ink);
            void Ring(float z,float d,float depth,Material m)=>Dial(casing,new(0,0,z),d,depth,m);
            Ring(-.044f,.193f,.089f,a.Navy);
            Ring(-.091f,.176f,.019f,a.Bronze);
            Ring(-.105f,.153f,.017f,a.Black);
            Ring(-.118f,.099f,.014f,a.Teal);
            core=Dial(casing,new(0,0,-.128f),.079f,.012f,a.BannerIce).GetComponent<Renderer>();
            for(int i=0;i<9;i++)
            {
                var groove=Group(casing,"Thermal gauge",new(0,0,-.121f));
                groove.localRotation=Quaternion.Euler(0,0,126-i*31.5f);
                meter[i]=Block(groove,"Cell",new(0,.063f,0),new(.023f,.017f,.006f),a.BannerIce).GetComponent<Renderer>();
            }
            Ring(.23f,.147f,.043f,a.Ink);
            Ring(.293f,.072f,.151f,a.BannerIce);
            Ring(.395f,.088f,.066f,a.Navy);
            rotor=Group(casing,"Turbo",new(0,0,.294f));
            for(int i=0;i<6;i++)
            {
                var rail=Group(rotor,"Fin",Vector3.zero);
                rail.localRotation=Quaternion.Euler(0,0,60*i);
                a.Beveled(rail,"Spine",new(0,.058f,0),new(.025f,.019f,.123f),a.Cream);
            }
            for(int i=0;i<3;i++)
                trim[i]=Dial(casing,new(0,0,i==0 ? -.007f:i==1?.2f:.369f),i==0 ? .202f:i==1?.189f:.139f,
                    .024f,a.Coral).GetComponent<Renderer>();
            for(int j=0;j<2;j++)
            {
                var wing=Group(casing,"Stabilizer",new(j==0?-.086f:.086f,.036f,.07f));
                wing.localRotation=Quaternion.Euler(0,0,j==0?18:-18);
                a.Beveled(wing,"Fin",Vector3.zero,new(.024f,.135f,.174f),a.Cream);
                Block(wing,"LED",new(0,.049f,-.088f),new(.016f,.034f,.019f),a.BannerIce);
            }
            muzzle=Group(casing,"Muzzle",new(0,0,.43f));
            flare=Shape(PrimitiveType.Sphere,muzzle,"Spark",Vector3.zero,Vector3.one*.099f,a.Lamp).transform;
            shot=LightBar(scene,a,Vector3.zero,Vector3.up,.049f,Aqua);
            shot.useWorldSpace=true;
            shot.enabled=false;
            voice=root.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            for(int i=0;i<cues.Length;i++) cues[i]=Tone(i);
            Tick(1,0,9,false,false);
        }

        private static AudioClip Tone(int id)
        {
            const int rate=22050;
            int size=id==0 ? 2730 : id==1 ? 4980:8640;
            var clip=AudioClip.Create("Plasma "+id,size,1,rate,false);
            float phase=0;
            var sound=new float[size];
            for(int i=0;i<size;i++)
            {
                float t=(float)i/size;
                float hz=id switch
                {
                    0=>175+985*(1-t)*(1-t),
                    1=>63+160*(1-t)+42*Mathf.Sin(t*534),
                    2=>Mathf.Floor(t*4)*151+428,
                    3=>270+Mathf.Sin(t*3.14f)*671,
                    _=>t<.38f ? 375:294
                };
                phase+=2*Mathf.PI*hz/rate;
                float env=Mathf.Min(1,t*54)*(1-t);
                sound[i]=env*(Mathf.Sin(phase)+.24f*Mathf.Sin(phase*2.016f)+.11f*Mathf.Sin(phase*.502f))*.32f;
            }
            clip.SetData(sound,0);
            return clip;
        }

        internal void Cue(int id)=>voice.PlayOneShot(cues[id],id==0 ? .26f:.53f);
        internal void Hide()
        {
            shot.enabled=false;
            root.gameObject.SetActive(false);
        }
        internal void Show(bool gold)
        {
            root.gameObject.SetActive(true);
            foreach(var band in trim) band.sharedMaterial=gold?a.BannerGold:a.Coral;
        }
        internal void Shoot(Vector3 end)
        {
            impact=end;
            Cue(0);
        }
        internal void Tick(float age,int heat,int max,bool vent,bool guard)
        {
            float kick=Mathf.Clamp01(1-age/.145f);
            root.localPosition=new(.217f,-.196f+kick*.016f,.552f-kick*.047f);
            rotor.Rotate(Vector3.forward,(52+kick*660+heat*19)*Time.deltaTime);
            bool firing=age<.106f;
            if(flare.gameObject.activeSelf!=firing) flare.gameObject.SetActive(firing);
            shot.enabled=firing;
            if(firing)
            {
                shot.SetPosition(0,muzzle.position);
                shot.SetPosition(1,impact);
                shot.widthMultiplier=.011f+.056f*kick;
            }
            var m=guard?a.Mint:vent?a.Coral:a.BannerIce;
            if(core.sharedMaterial!=m) core.sharedMaterial=m;
            for(int i=0;i<9;i++)
            {
                var on=vent ? a.Coral : i*max<(max-heat)*9 ? m:a.Navy;
                if(meter[i].sharedMaterial!=on) meter[i].sharedMaterial=on;
            }
        }
    }
}

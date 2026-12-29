using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class ShockInjector
    {
        private readonly Transform bridge;
        private readonly LineRenderer spark;
        private readonly Renderer[] clips = new Renderer[2];
        private readonly LineRenderer[] rails = new LineRenderer[2];
        private readonly MallArt art;
        private readonly Color green = new(.56f,1,.31f);

        internal ShockInjector(Transform root, MallArt art)
        {
            this.art = art;
            bridge = Group(root,"Shock Dose coils",Vector3.zero);
            art.Beveled(root,"Safety collar",new(0,.123f,0),new(.096f,.023f,.097f),art.Ink);
            art.Beveled(root,"Trigger",new(-.047f,.036f,-.006f),new(.026f,.042f,.051f),art.Coral);
            for (int i=0; i<3; i++)
                Block(root,"Grip rib",new(0,-.074f+i*.011f,-.046f),new(.079f,.004f,.01f),art.Teal);
            for (int i=0; i<2; i++)
            {
                int side = 2*i-1;
                float x = side*.061f;
                MallDevices.Dial(root,new(side*.029f,-.112f,-.044f),.009f,.006f,art.Ink);
                var terminal = Group(bridge,"Capacitor",new(x,0,.006f));
                art.Beveled(terminal,"Rail",new(0,.094f,0),new(.031f,.204f,.053f),art.Navy);
                for (int band=0; band<4; band++)
                    art.Beveled(terminal,"Winding",new(0,.024f+.022f*band,0),new(.037f,.012f,.062f),art.Bronze);
                clips[i] = art.Beveled(terminal,"Terminal",new(0,.177f,0),new(.042f,.045f,.064f),art.Mustard);
                art.Beveled(terminal,"Cap",new(0,.204f,0),new(.028f,.016f,.04f),art.Ink);
                rails[i] = MallDevices.LightBar(terminal,art,new(0,.018f,-.034f),new(0,.147f,-.034f),.007f,green);
            }
            spark = MallDevices.LightBar(bridge,art,Vector3.zero,Vector3.zero,.004f,green);
            spark.positionCount = 11;
        }

        internal void Display(bool unlocked,bool gold,float charge)
        {
            if (bridge.gameObject.activeSelf != unlocked) bridge.gameObject.SetActive(unlocked);
            if (!unlocked) return;
            Color tint = gold ? MallDevices.Amber : green;
            for (int i=0; i<rails.Length; i++)
            {
                var trim = gold ? art.BannerGold : art.Teal;
                if (clips[i].sharedMaterial != trim) clips[i].sharedMaterial = trim;
                var light = rails[i];
                light.startColor = light.endColor = tint;
                light.SetPosition(1,new(0,.018f+.129f*charge,-.034f));
            }
            spark.enabled = charge>=1;
            if (!spark.enabled) return;
            spark.startColor = spark.endColor = Color.Lerp(tint,Color.white,.44f);
            float beat = Mathf.Floor(Time.time*14f);
            for (int i=0; i<=10; i++)
            {
                float wobble = i==0 || i==10 ? 0 : Mathf.Sin(beat*7+i*15.3f)*.011f;
                spark.SetPosition(i,new((i-5)*.0105f,.191f+wobble,0));
            }
        }
    }
}

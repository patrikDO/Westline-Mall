using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class FlashlightWatch
    {
        private readonly GameObject wrist;
        private readonly Light beam;
        private readonly LineRenderer rim;
        private readonly Renderer[] links=new Renderer[3];
        private readonly MallArt paint;
        private Material finish;

        public bool Equipped => wrist.activeSelf;
        public bool Lit => beam.enabled;

        public FlashlightWatch(Transform view, MallArt art)
        {
            paint=art;
            var housing = Group(view, "Flashlight watch beam", new(.16f, -.095f, .47f));
            beam = housing.gameObject.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = 23f;
            beam.spotAngle = 47f;
            beam.innerSpotAngle = 24f;
            beam.color = new Color(0.83f, 0.94f, 1f);
            beam.intensity = 2.55f;
            beam.enabled = false;

            var arm = Group(view, "Equipped flashlight watch", new(.178f,-.157f,.381f), -24f);
            art.Beveled(arm,"Sleeve",new(0,-.029f,-.093f),new(.118f,.103f,.18f),art.Teal);
            art.Beveled(arm,"Cuff",new(0,-.027f,-.017f),new(.112f,.101f,.029f),art.Ink);
            art.Beveled(arm,"Wrist",new(0,-.029f,.065f),new(.088f,.079f,.145f),art.Skin[0]);
            art.Beveled(arm,"Knuckles",new(0,-.013f,.137f),new(.104f,.076f,.08f),art.Skin[0]);
            var unit=Group(arm,"Watch",new(0,.011f,.047f),15f);
            MallDevices.Watch(unit,art);
            art.BatchFixtures(arm);

            // Separate the moving charge arc and the unlockable case from the baked mesh.
            var dial=Group(unit,"Arc bezel",new(0,.045f,0));
            dial.localRotation=Quaternion.Euler(51,0,0);
            rim=MallDevices.LightBar(dial,art,Vector3.zero,Vector3.zero,.0036f,MallDevices.Aqua);
            rim.positionCount=41;
            for(int i=0;i<=40;i++)
            {
                float angle=i*Mathf.PI/20;
                rim.SetPosition(i,new Vector3(.045f*Mathf.Sin(angle),.045f*Mathf.Cos(angle),-.016f));
            }
            links[0]=MallDevices.Dial(dial,new(0,0,.002f),.103f,.022f,art.BannerGold).GetComponent<Renderer>();
            for(int i=1;i<=2;i++)
                links[i]=art.Beveled(unit,"Gold band",new(0,.014f,-.034f-.011f*i),new(.102f,.044f,.008f),art.BannerGold);
            foreach (var link in links) link.enabled=false;
            rim.enabled=true;
            rim.widthMultiplier=.0016f;
            rim.startColor=rim.endColor=new Color(.45f,.63f,.68f);
            wrist = arm.gameObject;
            wrist.SetActive(false);
        }

        public void DisplayArc(bool gold,float remaining,float aim)
        {
            if (!Equipped) return;
            var material=gold ? paint.BannerGold : paint.BannerIce;
            if (material!=finish)
            {
                finish=material;
                for(int i=0;i<links.Length;i++)
                {
                    links[i].enabled=gold || i==0;
                    links[i].sharedMaterial=finish;
                }
            }
            rim.enabled=true;
            var color=remaining>0 ? new Color(1,.36f,.21f) : gold ? MallDevices.Amber : MallDevices.Aqua;
            rim.startColor=rim.endColor=color;
            rim.widthMultiplier=aim>0 ? .006f : .0035f;
            int length=1+Mathf.Clamp(Mathf.RoundToInt(40*(remaining>0 ? 1-remaining/3.5f : aim>0 ? aim : 1)),1,40);
            int old=rim.positionCount;
            if (length==old) return;
            rim.positionCount=length;
            for(int i=old;i<length;i++)
            {
                float angle=i*Mathf.PI/20;
                rim.SetPosition(i,new Vector3(.045f*Mathf.Sin(angle),.045f*Mathf.Cos(angle),-.016f));
            }
        }

        public void ToggleEquip()
        {
            wrist.SetActive(!Equipped);
            if (!Equipped)
                beam.enabled = false;
        }

        public void ToggleBeam()
        {
            if (Equipped)
                beam.enabled = !Lit;
        }
    }
}

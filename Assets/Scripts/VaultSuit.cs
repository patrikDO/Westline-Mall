using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // A wind-up safe with running shoes. Attach the shell to the animated spine
    // and the visor to the skull so a knockout takes the whole costume with it.
    internal sealed class VaultSuit
    {
        private readonly Transform key, wheel;
        private readonly LineRenderer[] eyes = new LineRenderer[2];
        private readonly LineRenderer brake;
        private readonly Color glow;

        internal VaultSuit(MallPersonVisual person, MallArt art, bool fast)
        {
            person.Dress(0,art.Navy,art.Bronze);
            var shell = fast ? art.BannerPurple : art.Teal;
            glow = fast ? new Color(1,.28f,.65f) : Amber;
            var root = Group(person.Uniform,"Running safe",new(0,1.13f,-.034f));
            art.Beveled(root,"Steel",Vector3.zero,new(.79f,.78f,.68f),shell);
            for (int i=-1;i<=1;i+=2)
            {
                Block(root,"Strap",new(.313f*i,0,0),new(.078f,.806f,.721f),art.Mustard);
                for(int j=-1;j<=1;j+=2)
                    art.Beveled(root,"Corner",new(.33f*i,j*.31f,0),new(.16f,.174f,.735f),art.Bronze);
            }
            art.Beveled(root,"Lockplate",new(0,0,-.36f),new(.61f,.62f,.07f),art.Navy);
            Dial(root,new(0,0,-.407f),.54f,.04f,art.Mustard);
            Dial(root,new(0,0,-.434f),.44f,.032f,art.Ink);
            wheel = Group(root,"Spinning combination",new(0,0,-.465f));
            for(int i=0;i<3;i++)
                Block(wheel,"Spoke",Vector3.zero,new(.044f,.406f,.025f),art.Cream)
                    .transform.localRotation = Quaternion.Euler(0,0,60*i);
            Dial(wheel,new(0,0,-.04f),.141f,.062f,art.Mustard);
            brake = LightBar(root,art,new(-.21f,.33f,-.417f),new(.21f,.33f,-.417f),.062f,glow);
            Dial(root,new(0,0,.356f),.486f,.056f,art.Mustard);
            var dollar = art.Lettering(root,"$",new(0,0,.393f),.056f,art.Navy.color);
            dollar.transform.localRotation = Quaternion.Euler(0,180,0);
            MallOffice.Fit(dollar,.26f,.362f);
            var skull = person.HeadAnchor;
            art.Beveled(skull,"Helmet",new(0,.256f,0),new(.58f,.52f,.53f),art.Mustard);
            art.Beveled(skull,"Visor",new(0,.256f,.247f),new(.55f,.238f,.102f),art.Ink);
            Block(skull,"Coin slot",new(0,.25f,-.27f),new(.387f,.115f,.028f),art.Navy);
            for(int i=-1;i<=1;i+=2)
            {
                eyes[(i+1)/2] = LightBar(skull,art,new(.116f*i,.297f,.305f),new(.116f*i,.221f,.305f),.052f,Aqua);
                Block(skull,"Wing",new(.342f*i,.284f,-.123f),new(.124f,.105f,.42f),art.Cream)
                    .transform.localRotation = Quaternion.Euler(24,0,0);
                Block(skull,"Wing",new(.342f*i,.155f,-.09f),new(.105f,.076f,.29f),art.Cream)
                    .transform.localRotation = Quaternion.Euler(18,0,0);
            }
            key = Group(skull,"Wind-up key",new(0,.51f,0));
            Block(key,"Stem",new(0,.121f,0),new(.068f,.262f,.064f),art.Bronze);
            for(int i=-1;i<=1;i+=2)
            {
                var ring = LightRing(key,art,.131f,.064f,glow);
                ring.transform.localPosition = new(.127f*i,.271f,0);
                ring.transform.localRotation = Quaternion.Euler(90,0,0);
            }
            var wake = root.gameObject.AddComponent<TrailRenderer>();
            wake.sharedMaterial = art.Signal;
            wake.startColor = glow;
            wake.endColor = new Color(glow.r,glow.g,glow.b,0);
            wake.startWidth = .19f;
            wake.endWidth = .018f;
            wake.minVertexDistance = .16f;
            wake.time = .29f;
            wake.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wake.receiveShadows = false;
        }

        internal void Animate(bool slow)
        {
            float speed = (slow ? 48 : 335)*Time.deltaTime;
            key.Rotate(Vector3.up,speed);
            wheel.Rotate(Vector3.forward,-speed);
            brake.startColor = brake.endColor = slow ? Color.red : glow;
            foreach (var eye in eyes) eye.startColor = eye.endColor = slow ? Color.red : Aqua;
        }
    }

    internal sealed class VaultGate
    {
        private readonly Transform root;
        private readonly LineRenderer ripple;
        internal VaultGate(Transform parent,MallArt art)
        {
            root = Group(parent,"Vault escape pad",Vector3.zero);
            LightRing(root,art,1.15f,.085f,Amber);
            ripple = LightRing(root,art,1,.042f,Color.white);
            for (int i=0;i<8;i++)
            {
                var ray = Group(root,"Escape chevron",Vector3.zero,i*45);
                var arrow = LightBar(ray,art,new(-.2f,0,1.6f),new(0,0,1.32f),.08f,Amber);
                arrow.positionCount = 3;
                arrow.SetPosition(2,new(.2f,0,1.6f));
            }
        }
        internal void Show(Vector3 point)
        {
            root.position = point+Vector3.up*.082f;
            root.gameObject.SetActive(true);
        }
        internal void Animate()
        {
            root.Rotate(Vector3.up,Time.deltaTime*56);
            ripple.transform.localScale = Vector3.one*(1.1f-Mathf.Repeat(Time.time,1));
        }
        internal void Hide() => root.gameObject.SetActive(false);
    }
}

using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // Local +Z points down the aisle. The rear instrument faces the player.
    internal static class MallDevices
    {
        internal static readonly Color Aqua = new(0.46f, 1f, 0.87f);
        internal static readonly Color Amber = new(1f, 0.72f, 0.28f);

        internal static Transform Dial(Transform root, Vector3 p, float diameter, float depth, Material m, float tilt = 90f)
        {
            var dial = Shape(PrimitiveType.Cylinder, root, "Machined ring", p, new(diameter, depth * .5f, diameter), m).transform;
            dial.localRotation = Quaternion.Euler(tilt, 0, 0);
            return dial;
        }

        internal static LineRenderer LightBar(Transform root, MallArt art, Vector3 from, Vector3 to, float width, Color color)
        {
            var strip = Group(root, "Indicator", Vector3.zero).gameObject.AddComponent<LineRenderer>();
            strip.sharedMaterial = art.Signal;
            strip.useWorldSpace = false;
            strip.positionCount = 2;
            strip.SetPosition(0, from);
            strip.SetPosition(1, to);
            strip.numCapVertices = 3;
            strip.widthMultiplier = width;
            strip.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            strip.startColor = strip.endColor = color;
            return strip;
        }

        internal static LineRenderer LightRing(Transform parent, MallArt art, float radius, float width, Color color)
        {
            var line = LightBar(parent, art, Vector3.zero, Vector3.zero, width, color);
            line.loop = true;
            line.positionCount = 64;
            for (int i = 0; i < 64; i++)
            {
                float a = i * Mathf.PI / 32;
                line.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius);
            }
            return line;
        }

        internal static void Grip(Transform root, MallArt art)
        {
            var arm = Group(root, "Cuffed sleeve", new(.048f,-.14f,-.112f));
            arm.localRotation = Quaternion.Euler(-24, -12, 0);
            art.Beveled(arm,"Work jacket",new(0,0,-.06f),new(.114f,.114f,.192f),art.Teal);
            art.Beveled(arm,"Cuff",new(0,0,.038f),new(.10f,.103f,.054f),art.Ink);
            art.Beveled(arm,"Piping",new(0,0,.019f),new(.105f,.107f,.009f),art.Mustard);
            art.Beveled(arm,"Palm",new(-.014f,.011f,.095f),new(.099f,.094f,.085f),art.Skin[0]);
            art.Beveled(arm,"Thumb",new(-.052f,.041f,.097f),new(.035f,.042f,.073f),art.Skin[0]);
        }

        internal static Transform Ray(Transform root, MallArt art, out LineRenderer[] cells)
        {
            var housing = Group(root,"Pulse coil",Vector3.zero);
            art.Beveled(housing,"Grip",new(0,-.068f,-.012f),new(.067f,.15f,.087f),art.Ink,true);
            art.Beveled(housing,"Ceramic body",new(0,0,.005f),new(.148f,.115f,.164f),art.BannerPurple);
            art.Beveled(housing,"Brass seam",new(0,0,-.049f),new(.151f,.118f,.012f),art.Bronze);
            Dial(housing,new(0,0,.143f),.082f,.144f,art.BannerIce);
            for (int i=0;i<5;i++)
                Dial(housing,new(0,0,.09f+i*.025f),.146f-i*.009f,.012f,i%2==0?art.Bronze:art.Navy);
            Dial(housing,new(0,0,.218f),.122f,.032f,art.BannerPurple);
            Dial(housing,new(0,0,.237f),.10f,.011f,art.Cream);
            Dial(housing,new(0,0,.246f),.074f,.011f,art.Ink);
            Shape(PrimitiveType.Sphere,housing,"Lens",new(0,0,.251f),new(.064f,.064f,.03f),art.Mint);
            for(int side=-1;side<=1;side+=2)
            {
                art.Beveled(housing,"Coil guard",new(side*.073f,.021f,.042f),new(.016f,.038f,.176f),art.Cream);
                art.Beveled(housing,"Fin",new(side*.052f,.057f,.025f),new(.018f,.024f,.104f),art.Packaging[4]);
                LightBar(root,art,new(side*.052f,.070f,-.018f),new(side*.052f,.07f,.062f),.005f,Aqua);
            }
            Dial(housing,new(0,.06f,.024f),.056f,.018f,art.Bronze,0);
            Dial(housing,new(0,.071f,.024f),.042f,.01f,art.Mint,0);
            var meter=Group(housing,"Capacitor gauge",new(0,.002f,-.085f));
            meter.localRotation=Quaternion.Euler(17,0,0);
            art.Beveled(meter,"Bezel",Vector3.zero,new(.137f,.088f,.042f),art.Bronze);
            art.Beveled(meter,"Inset",new(0,0,-.021f),new(.124f,.073f,.009f),art.Navy);
            art.Lettering(meter,"P U L S E",new(0,.018f,-.027f),.0027f,art.Cream.color);
            cells=new LineRenderer[5];
            for(int i=0;i<cells.Length;i++)
            {
                float x=(i-2)*.021f;
                cells[i]=LightBar(meter,art,new(x,-.022f,-.028f),new(x,-.005f,-.028f),.012f,Aqua);
            }
            art.BatchFixtures(housing);
            return Group(root,"Optical emitter",new(0,0,.266f));
        }

        internal static Transform Grapple(Transform root, MallArt art)
        {
            var body = Group(root,"Winch assembly",Vector3.zero);
            art.Beveled(body,"Grip",new(0,-.074f,0),new(.078f,.162f,.081f),art.Ink,true);
            art.Beveled(body,"Safety cage",Vector3.zero,new(.164f,.124f,.143f),art.Coral);
            art.Beveled(body,"Drum bed",new(0,.05f,.022f),new(.147f,.068f,.102f),art.Navy);
            for(int i=-6;i<=6;i++)
            {
                var roll=Dial(body,new(i*.009f,.071f,.019f),Mathf.Abs(i)==6?.093f:.074f,.0085f,
                    Mathf.Abs(i)==6?art.Mustard:i%2==0?art.Ink:art.Wool);
                roll.localRotation=Quaternion.Euler(0,0,90);
            }
            for(int side=-1;side<=1;side+=2)
            {
                art.Beveled(body,"Side rail",new(side*.072f,.031f,.04f),new(.025f,.118f,.192f),art.Mustard);
                art.Beveled(body,"Pivot bridge",new(side*.093f,.018f,.12f),new(.074f,.053f,.045f),art.Coral);
                Dial(body,new(side*.115f,.049f,.12f),.024f,.015f,art.Bronze,0);
                var tooth=Group(body,"Hook",new(side*.092f,.018f,.175f));
                tooth.localRotation=Quaternion.Euler(0,-side*32,0);
                art.Beveled(tooth,"Talons",Vector3.zero,new(.027f,.04f,.13f),art.Navy);
                art.Beveled(tooth,"Steel tip",new(0,.001f,.057f),new(.03f,.047f,.036f),art.Stone);
            }
            Dial(body,new(0,.009f,.119f),.099f,.122f,art.Ink);
            Dial(body,new(0,.009f,.174f),.104f,.022f,art.Mustard);
            Dial(body,new(0,.009f,.19f),.066f,.012f,art.Navy);
            var gauge=Group(body,"Tension dial",new(0,.006f,-.084f));
            gauge.localRotation=Quaternion.Euler(14,0,0);
            Dial(gauge,Vector3.zero,.105f,.035f,art.Navy);
            Dial(gauge,new(0,0,-.018f),.085f,.004f,art.Cream);
            for(int i=-4;i<=4;i++)
            {
                var tick=Group(gauge,"Graduation",new(0,0,-.021f));
                tick.localRotation=Quaternion.Euler(0,0,i*29f);
                Block(tick,"Tick",new(0,.033f,0),new(.004f,.009f,.002f),i< -2?art.Coral:art.Ink);
            }
            LightBar(gauge,art,new(0,0,-.024f),new(.018f,.018f,-.024f),.004f,new Color(1,.28f,.14f));
            Dial(gauge,new(0,0,-.026f),.014f,.007f,art.Navy);
            art.BatchFixtures(body);
            return Group(root,"Cable eye",new(0,.009f,.196f));
        }

        internal static void Radio(Transform root, MallArt art)
        {
            var body=Group(root,"Field radio",Vector3.zero);
            art.Beveled(body,"Rubber shell",Vector3.zero,new(.128f,.204f,.072f),art.Navy);
            art.Beveled(body,"Guard face",new(0,.008f,-.035f),new(.119f,.173f,.022f),art.Mustard);
            art.Beveled(body,"Speaker",new(0,-.026f,-.047f),new(.105f,.088f,.014f),art.Ink);
            for(int i=0;i<6;i++) Block(body,"Grille",new(0,-.056f+.012f*i,-.056f),new(.08f,.005f,.005f),art.Navy);
            Block(body,"Screen",new(0,.049f,-.049f),new(.102f,.046f,.007f),art.Ink);
            art.Lettering(body,"CH 07",new(.009f,.049f,-.054f),.004f,art.Mint.color);
            for(int i=0;i<3;i++) LightBar(body,art,new(-.044f+.007f*i,.042f,-.054f),new(-.044f+.007f*i,.044f+i*.006f,-.054f),.004f,Aqua);
            art.Beveled(body,"Push to talk",new(-.065f,.008f,0),new(.018f,.059f,.045f),art.Coral);
            Dial(body,new(-.041f,.116f,0),.03f,.036f,art.Ink,0);
            Dial(body,new(-.041f,.19f,0),.016f,.13f,art.Navy,0);
            Dial(body,new(-.041f,.253f,0),.017f,.014f,art.Coral,0);
            Dial(body,new(.034f,.114f,0),.032f,.028f,art.Ink,0);
            Block(body,"Dial notch",new(.034f,.13f,.005f),new(.004f,.005f,.017f),art.Cream);
            art.BatchFixtures(body);
        }

        internal static void Watch(Transform root, MallArt art)
        {
            art.Beveled(root,"Strap",new(0,0,0),new(.103f,.052f,.064f),art.Navy);
            var face=Group(root,"Chronograph",new(0,.045f,0));
            face.localRotation=Quaternion.Euler(51,0,0);
            Dial(face,Vector3.zero,.094f,.025f,art.Bronze);
            Dial(face,new(0,0,-.013f),.083f,.01f,art.Ink);
            for(int i=0;i<12;i++){
                var tick=Group(face,"Index",new(0,0,-.019f));
                tick.localRotation=Quaternion.Euler(0,0,i*30f);
                Block(tick,"Hour",new(0,.034f,0),new(.0027f,i%3==0?.009f:.005f,.002f),art.Cream);
            }
            LightBar(face,art,Vector3.back*.021f,new(.022f,.014f,-.021f),.003f,Aqua);
            LightBar(face,art,Vector3.back*.021f,new(-.015f,.011f,-.021f),.004f,Amber);
            Dial(face,new(.047f,0,0),.016f,.018f,art.Coral,0);
            art.Beveled(root,"Lamp",new(0,.031f,.04f),new(.064f,.034f,.026f),art.Teal);
            Block(root,"Emitter",new(0,.032f,.056f),new(.052f,.019f,.009f),art.Lamp);
        }
    }
}

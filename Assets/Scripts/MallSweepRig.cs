using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // A reusable non-solid rig. The runner crosses the brush strip in the combat simulation.
    internal sealed class MallSweepRig
    {
        private readonly Transform root, cart, beacon;
        private readonly Transform[] brushes = new Transform[2];
        private readonly LineRenderer[] rails = new LineRenderer[2], chevrons = new LineRenderer[7];
        private readonly LineRenderer scanner, pulse;
        private readonly LineRenderer[] arcs = new LineRenderer[12];
        private static readonly Color Alert = new(1f,.21f,.105f);

        internal MallSweepRig(Transform parent, MallArt art)
        {
            root = Group(parent,"Clean Sweep",Vector3.zero);
            cart = Group(root,"Floor polisher",Vector3.zero);
            var shell = Group(cart,"Rubber bumpers",Vector3.zero);
            art.Beveled(shell,"Bumper",new(0,.21f,0),new(2.64f,.21f,1.09f),art.Ink);
            art.Beveled(shell,"Deck",new(0,.34f,0),new(2.55f,.18f,1.04f),art.Mustard);
            art.Beveled(shell,"Battery",new(0,.47f,-.09f),new(1.19f,.24f,.72f),art.Navy,true);
            art.Beveled(shell,"Lid",new(0,.59f,-.09f),new(1.01f,.07f,.6f),art.Coral);
            for (int i=0;i<7;i++)
                Block(shell,"Vent",new((i-3)*.11f,.635f,-.09f),new(.046f,.021f,.31f),art.Ink);
            for (int i=0;i<2;i++)
            {
                float side = i*2-1;
                art.Beveled(shell,"Guard",new(side*1.22f,.29f,0),new(.17f,.25f,1.11f),art.Navy);
                for (int j=0;j<3;j++)
                    Block(shell,"Caution",new(side*(.67f+.155f*j),.438f,-.10f),new(.084f,.018f,.57f),art.Ink)
                        .transform.localRotation = Quaternion.Euler(0,side*22f,0);
                var brush = brushes[i] = Group(cart,"Spinning brush",new(side*.84f,0,.41f));
                Dial(brush,new(0,.111f,0),1.01f,.136f,art.Teal,0);
                for(int j=0;j<12;j++)
                {
                    var rot = Quaternion.Euler(0,j*30,0);
                    Block(brush,"Bristles",rot*new Vector3(0,.12f,.48f),new(.12f,.154f,.22f),
                        j%2==0?art.Cream:art.Mint).transform.localRotation = rot;
                }
                art.BatchFixtures(brush);
                rails[i] = LightBar(root,art,Vector3.zero,Vector3.forward,.085f,Alert);
            }
            art.BatchFixtures(shell);
            beacon = Group(cart,"Rotating beacon",new(0,.68f,-.12f));
            Dial(beacon,Vector3.zero,.21f,.12f,art.Lamp,0);
            LightBar(beacon,art,Vector3.left*.23f,Vector3.right*.23f,.068f,Amber);
            scanner = LightBar(cart,art,new(-1.05f,.3f,.564f),new(1.05f,.3f,.564f),.083f,Alert);
            for (int i=0;i<chevrons.Length;i++)
            {
                var arrow = chevrons[i] = LightBar(root,art,Vector3.zero,Vector3.zero,.13f,Amber);
                arrow.positionCount=3;
                arrow.SetPosition(0,new(-.74f,0,-.27f));
                arrow.SetPosition(1,new(0,0,.29f));
                arrow.SetPosition(2,new(.74f,0,-.27f));
            }
            for (int i=0;i<arcs.Length;i++)
            {
                var spark = arcs[i] = LightBar(root,art,Vector3.zero,Vector3.zero,.08f,Aqua);
                spark.positionCount = 5;
                spark.endColor = Color.white;
            }
            pulse = LightBar(root,art,Vector3.zero,Vector3.zero,.22f,Aqua);
            pulse.loop=true;
            pulse.positionCount=48;
            for(int i=0;i<48;i++)
                pulse.SetPosition(i,new(Mathf.Sin(i*Mathf.PI/24),0,Mathf.Cos(i*Mathf.PI/24)));
            Hide();
        }

        internal void Hide() => root.gameObject.SetActive(false);

        internal void Draw(Vector3 center, Vector3 forward, float length, float width, float age,
            float distance, int result, float since, float impact)
        {
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            root.SetPositionAndRotation(center,Quaternion.LookRotation(forward));
            float at=distance-length;
            float scale=.45f+.55f*Mathf.Clamp01((age+1.24f)*4f);
            if (result!=2) scale*=Mathf.Clamp01((2f*length-distance)*.9f);
            cart.localScale=Vector3.one*scale;
            cart.localPosition = new(0,0,at);
            beacon.localRotation = Quaternion.Euler(0,age*660f,0);
            Color tint=result==2 ? Aqua : Color.Lerp(Alert,Amber,.34f+.34f*Mathf.Sin(age*13f));
            scanner.startColor=scanner.endColor=tint;
            for(int i=0;i<2;i++)
            {
                float side=i*2-1;
                brushes[i].localRotation=Quaternion.Euler(0,age*side*360f,0);
                var line=rails[i];
                line.enabled=result==0;
                line.SetPosition(0,new(side*width,.073f,at));
                line.SetPosition(1,new(side*width,.073f,length));
                line.startColor=line.endColor=tint;
            }
            for (int i=0;i<chevrons.Length;i++)
            {
                var arrow=chevrons[i];
                float z=length*((i+1)*.25f-1);
                arrow.enabled=result==0 && z>at+.8f;
                arrow.transform.localPosition=new(0,.078f,z);
                arrow.startColor=arrow.endColor=Color.Lerp(tint,Color.white,
                    Mathf.Pow(.5f+.5f*Mathf.Cos(age*9f-i*1.28f),4));
            }
            pulse.enabled=result==2 && since<.43f;
            foreach (var spark in arcs) spark.enabled = pulse.enabled;
            if (!pulse.enabled) return;
            float t=Mathf.Clamp01(since/.43f);
            pulse.transform.localPosition=new(0,.11f+.58f*(1-t),impact-length);
            pulse.transform.localScale=Vector3.one*(.5f+4.5f*t*(2-t));
            pulse.widthMultiplier=.29f*(1-t);
            pulse.startColor=pulse.endColor=Color.Lerp(Color.white,Aqua,t*2);
            // Lift the shock above the floor so a jumping player can see it over the gloves.
            for (int i=0;i<arcs.Length;i++)
            {
                var spark=arcs[i];
                var dir=Quaternion.Euler(0,30f*i,0)*Vector3.forward;
                spark.widthMultiplier=.086f*(1f-t);
                for(int j=0;j<5;j++)
                {
                    float u=j*.25f;
                    float radius=(.34f+4.65f*t*(2f-t))*(.52f+.48f*u);
                    float height=.14f + Mathf.Sin(u*1.57f)*(.92f+2.9f*t*(1f-t))
                        + .27f*Mathf.Sin(j*2.8f+i*4+t*14);
                    spark.SetPosition(j,new Vector3(0,Mathf.Max(height,.11f),impact-length)+dir*radius);
                }
            }
        }
    }
}

using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // One reusable mascot and a pair of line strips for every stage of the night.
    internal sealed class MallSodaCan
    {
        internal readonly Transform Root;
        internal readonly CapsuleCollider Shell;
        private readonly Transform body, lid, left, right, glasses, crown;
        private readonly Transform[] spray = new Transform[24];
        private readonly Transform sprayRoot, bottleTop;
        private readonly Renderer crushed;
        private float burstAt;
        private readonly Transform[] bubbles = new Transform[14];
        private readonly Renderer[] label = new Renderer[3];
        private readonly LineRenderer foam, edge;
        private readonly MallArt art;
        private float hitAt = -10;
        private int flavor;

        internal MallSodaCan(Transform parent, MallArt art)
        {
            this.art = art;
            Root = Group(parent, "FIZZ • after hours", Vector3.zero);
            Shell = Root.gameObject.AddComponent<CapsuleCollider>();
            Shell.center = Vector3.up * 1.34f;
            Shell.height = 2.7f;
            Shell.radius = .83f;
            body = Group(Root,"Carbonation",Vector3.up * 1.4f);
            lid = Group(body,"Pull tab",Vector3.up * 1.07f);
            var details = Group(body,"Mascot",Vector3.zero);

            Transform Oval(Transform t, Vector3 p, Vector3 s, Material color) =>
                Shape(PrimitiveType.Sphere,t,"Bubble",p,s,color).transform;
            Renderer Band(float y, float radius, float height, Material paint) =>
                Shape(PrimitiveType.Cylinder,body,"Tin",new(0,y,0),
                    new(radius,height*.5f,radius),paint).GetComponent<Renderer>();
            label[0] = Band(0,1.62f,1.94f,art.Coral);
            for (int i=-1; i<=1; i+=2)
            {
                Band(i*.984f,1.53f,.09f,art.Linen);
                Band(i*1.05f,1.55f,.081f,art.Frost);
                Band(i*.86f,1.635f,.066f,art.Cream);
                var eye = Oval(details,new(i*.294f,.205f,-.737f),new(.43f,.49f,.19f),art.Cream);
                eye.localRotation = Quaternion.Euler(0,-i*19,0);
                Oval(details,new(i*.246f,.176f,-.83f),new(.15f,.245f,.1f),art.Ink);
                Oval(details,new(i*.214f,.232f,-.88f),Vector3.one*.052f,art.Lamp);
                art.Beveled(details,"Brow",new(i*.289f,.4f,-.819f),new(.57f,.115f,.095f),art.Ink)
                    .transform.localRotation=Quaternion.Euler(0,-i*14,i*24);
                Oval(details,new(i*.426f,-.048f,-.695f),new(.19f,.085f,.07f),art.Mustard);
                var boot = Oval(details,new(.39f*i,-1.12f,-.11f),new(.62f,.46f,.9f),art.Navy);
                boot.localRotation = Quaternion.Euler(0,-i*13,0);
                Oval(details,new(i*.825f,-.214f,0),new(.28f,.29f,.42f),art.Ink);
                var glove = Group(body,"Boxing glove",new(i*1.01f,-.15f,-.27f));
                if (i < 0) left = glove; else right = glove;
                label[i < 0 ? 1 : 2] = Oval(glove,Vector3.zero,new(.55f,.61f,.62f),art.Coral).GetComponent<Renderer>();
                Oval(glove,new(-i*.21f,-.05f,-.138f),new(.24f,.29f,.24f),art.Cream);
                Oval(glove,new(0,.106f,-.282f),new(.16f,.08f,.06f),art.Linen);
                for (int k=0;k<3;k++)
                    Oval(details,new(i*(.6f+.058f*k),-.56f+.18f*k,-.519f+k*.073f),
                        Vector3.one*(.07f+.022f*k),art.Cream);
            }
            Oval(details,new(0,-.183f,-.794f),new(.56f,.21f,.082f),art.Ink);
            for (int i=-1;i<=1;i++)
                Block(details,"Teeth",new(i*.117f,-.134f,-.838f),new(.094f,.079f,.024f),art.Cream);
            var bolt = Block(details,"Flash",new(0,-.567f,-.822f),new(.161f,.41f,.04f),art.Mustard);
            bolt.transform.localRotation=Quaternion.Euler(0,0,-32);
            Block(details,"Flash",new(0,-.57f,-.84f),new(.425f,.07f,.03f),art.Cream);
            art.BatchFixtures(details);
            glasses = Group(body,"Lime shades",Vector3.zero);
            crown = Group(body,"Grape royalty",Vector3.zero);
            for (int side=-1;side<=1;side+=2)
            {
                Oval(glasses,new(side*.298f,.187f,-.837f),new(.515f,.339f,.173f),art.Navy);
                Oval(glasses,new(side*.29f,.184f,-.872f),new(.427f,.267f,.155f),art.Black);
                Block(glasses,"Glint",new(side*.29f,.188f,-.949f),new(.06f,.204f,.015f),art.Mint)
                    .transform.localRotation=Quaternion.Euler(0,0,-38);
                var curl=Oval(crown,new(side*.279f,-.048f,-.865f),new(.586f,.148f,.167f),art.Ink);
                curl.localRotation=Quaternion.Euler(0,0,side*12);
                Oval(crown,new(side*.536f,.047f,-.827f),new(.108f,.141f,.11f),art.Ink);
            }
            Block(glasses,"Bridge",new(0,.233f,-.863f),new(.253f,.066f,.09f),art.Navy);
            Shape(PrimitiveType.Cylinder,crown,"Tiara",new(0,1.208f,0),new(1.38f,.123f,1.38f),art.Bronze);
            for (int i=0;i<8;i++)
            {
                var spike=Group(crown,"Point",Vector3.zero,i*45);
                Block(spike,"Gold",new(0,1.338f,-.638f),new(.35f,.35f,.09f),art.Mustard)
                    .transform.localRotation=Quaternion.Euler(0,0,45);
                Oval(spike,new(0,1.309f,-.708f),new(.163f,.198f,.086f),art.Mint);
                Oval(spike,new(0,1.568f,-.638f),Vector3.one*.109f,art.Mustard);
            }
            art.BatchFixtures(crown);
            sprayRoot=Group(parent,"Can burst",Vector3.zero);
            bottleTop=Group(sprayRoot,"Crushed can",Vector3.zero);
            crushed=Shape(PrimitiveType.Cylinder,bottleTop,"Flat tin",Vector3.zero,
                new(1.42f,.145f,1.42f),art.Coral).GetComponent<Renderer>();
            for (int i=-1;i<=1;i+=2)
                Shape(PrimitiveType.Cylinder,bottleTop,"Lid",Vector3.up*(.17f*i),new(1.46f,.04f,1.46f),art.Frost);
            for (int i=0;i<spray.Length;i++)
                spray[i]=Oval(sprayRoot,Vector3.zero,Vector3.one,i%3==0 ? art.Mustard : art.Lamp);
            sprayRoot.gameObject.SetActive(false);
            Oval(lid,new(0,.25f,0),new(.61f,.75f,.12f),art.Frost);
            Oval(lid,new(0,.32f,-.05f),new(.358f,.39f,.086f),art.Navy);
            for (int i=0;i<bubbles.Length;i++)
                bubbles[i] = Oval(Root,Vector3.zero,Vector3.one,i%2==0 ? art.Lamp : art.Mustard);
            foam = Hoop(.17f, new Color(1,.2f,.1f));
            edge = Hoop(.055f, new Color(1,.93f,.56f));
        }

        private LineRenderer Hoop(float width, Color color)
        {
            var line=MallDevices.LightBar(Root,art,Vector3.zero,Vector3.zero,width,color);
            line.loop=true;
            line.positionCount=96;
            line.numCapVertices=0;
            for (int i=0;i<96;i++)
            {
                float a=i*Mathf.PI/48;
                line.SetPosition(i,new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)));
            }
            return line;
        }

        internal void Place(Vector3 position,int index)
        {
            Root.position=position;
            flavor=index;
            glasses.gameObject.SetActive(index==1);
            crown.gameObject.SetActive(index==2);
            lid.gameObject.SetActive(index!=2);
            foreach(var surface in label)
                surface.sharedMaterial=index==0 ? art.Coral : index==1 ? art.Teal : art.BannerPurple;
            hitAt=-10;
            Root.gameObject.SetActive(true);
        }

        internal void Dent() => hitAt=Time.time;

        internal void Burst()
        {
            sprayRoot.SetPositionAndRotation(Root.position,Root.rotation);
            crushed.sharedMaterial=label[0].sharedMaterial;
            sprayRoot.gameObject.SetActive(true);
            burstAt=Time.time;
            AnimateBurst();
        }

        internal void AnimateBurst()
        {
            if (!sprayRoot.gameObject.activeSelf) return;
            float t=Time.time-burstAt;
            if (t>=1.16f)
            {
                sprayRoot.gameObject.SetActive(false);
                return;
            }
            float height=1.36f+2.75f*t-9.81f*t*t;
            float tilt=Mathf.Min(360,625*t);
            float spin=tilt*Mathf.Deg2Rad;
            float clearance=.73f*Mathf.Abs(Mathf.Sin(spin))+.21f*Mathf.Abs(Mathf.Cos(spin));
            bottleTop.localPosition=Vector3.up*Mathf.Max(height,clearance);
            bottleTop.localRotation=Quaternion.Euler(tilt,0,0);
            bottleTop.localScale=Vector3.one*(1-Mathf.SmoothStep(0,1,(t-.78f)/.38f));
            for (int i=0;i<spray.Length;i++)
            {
                float az=i*2.4f;
                float y=1.41f+(1.87f+.94f*(i%6))*t-9.81f*t*t;
                spray[i].localPosition=new Vector3(Mathf.Cos(az),0,Mathf.Sin(az))*(.36f+(1.38f+.59f*(i%5))*t)+Vector3.up*y;
                spray[i].localScale=Vector3.one*(.115f+.054f*(i%4))*Mathf.Clamp01(y*2);
            }
        }

        internal void Pose(Vector3 observer,float pressure,float radius)
        {
            var toward=Vector3.ProjectOnPlane(Root.position-observer,Vector3.up);
            if (toward.sqrMagnitude>.01f) Root.rotation=Quaternion.LookRotation(toward);
            float t=Time.time;
            float kick=Mathf.Clamp01(1-(t-hitAt)*3.6f);
            float hop=.074f*Mathf.Abs(Mathf.Sin(t*4));
            body.localPosition=new Vector3(0,1.415f+hop-.17f*pressure,.28f*kick);
            body.localScale=new(1+.076f*pressure,1-.14f*pressure,1+.076f*pressure);
            body.localRotation=Quaternion.Euler(19*kick,0,3*Mathf.Sin(4*t)+pressure*5*Mathf.Sin(42*t));
            left.localPosition=new(-1,.028f+.103f*Mathf.Sin(t*6),-.27f-pressure*.24f);
            right.localPosition=new(1,.028f-.103f*Mathf.Sin(t*6),-.27f-pressure*.24f);
            lid.localRotation=Quaternion.Euler(48-51*pressure+25*kick,0,0);
            bool firing=radius>0;
            float r=firing ? radius : 1.48f-.44f*pressure;
            Ring(foam,r,.155f,firing ? .235f:.078f, firing ? new(1,.19f,.09f) : new(1,.78f-.6f*pressure,.16f));
            Ring(edge,r+.048f,.247f,.056f,new(1,.96f,.78f));
            for (int i=0;i<bubbles.Length;i++)
            {
                float u=Mathf.Repeat(t*(.76f+flavor*.1f)+i*.312f,1);
                float a=i*2.4f+t;
                var direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                bubbles[i].localPosition=direction*(1.08f+u*(.46f+kick)) + Vector3.up*(.18f+u*(2.68f+pressure));
                bubbles[i].localScale=Vector3.one*((.084f+.06f*pressure+.135f*kick)*Mathf.Sin(u*Mathf.PI));
            }
        }

        private static void Ring(LineRenderer line,float radius,float height,float width,Color color)
        {
            line.transform.localPosition=Vector3.up*height;
            line.transform.localScale=new Vector3(radius,1,radius);
            line.widthMultiplier=width;
            line.startColor=line.endColor=color;
        }
    }
}

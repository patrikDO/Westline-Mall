using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // One set of wings, arcs and warning decals is reused across all three breakers.
    internal sealed class MothTower
    {
        internal static readonly Color Alert=new(1,.21f,.12f);
        private static readonly Color Violet=new(.81f,.52f,1);
        internal sealed class Moth
        {
            internal readonly Transform Body;
            private readonly Transform left,right;
            private readonly LineRenderer exposure;
            private readonly Renderer[] eyes = new Renderer[2];
            private readonly MallArt art;

            internal Moth(Transform parent,MallArt art,int number)
            {
                this.art=art;
                Body=Group(parent,"Watt moth",Vector3.zero);
                var head=Group(Body,"Fuzz",Vector3.zero);
                var fur=number==0 ? art.BannerPurple : number==1 ? art.Teal : art.Coral;
                var trim=number==1 ? art.BannerIce : art.BannerGold;
                Oval(head,new(0,-.19f,.07f),new(.49f,.72f,.48f),fur);
                Oval(head,new(0,-.34f,-.008f),new(.39f,.41f,.37f),trim);
                Oval(head,new(0,-.04f,0),new(.74f,.36f,.55f),art.Cream);
                Oval(head,new(0,.14f,-.04f),new(.78f,.61f,.58f),fur);
                for(int k=0;k<2;k++)
                {
                    int s=k==0 ? -1 : 1;
                    eyes[k]=Oval(Body,new(s*.18f,.14f,-.285f),new(.294f,.336f,.142f),art.Lamp).GetComponent<Renderer>();
                    Oval(head,new(s*.163f,.14f,-.346f),new(.14f,.218f,.085f),art.Black);
                    Oval(head,new(s*.163f-.018f,.2f,-.387f),new(.058f,.059f,.027f),art.Lamp);
                    art.Beveled(head,"Brow",new(s*.18f,.327f,-.3f),new(.31f,.075f,.06f),art.Black).transform.localRotation=
                        Quaternion.Euler(0,0,s*23);
                    Block(head,"Antenna",new(s*.24f,.488f,0),new(.031f,.36f,.029f),art.Bronze)
                        .transform.localRotation=Quaternion.Euler(0,0,-s*34f);
                    Oval(head,new(s*.34f,.63f,0),Vector3.one*.114f,trim);
                    Oval(head,new(s*.237f,-.245f,-.142f),new(.146f,.192f,.142f),fur);
                }
                art.BatchFixtures(head);
                left=Wing(-1);
                right=Wing(1);
                exposure=LightBar(Body,art,from:new(-.45f,.835f,0),to:new(.45f,.835f,0),width:.07f,color:Aqua);
                Transform Wing(int s)
                {
                    var root=Group(Body,"Velvet wing",new(s*.21f,0,.12f));
                    void Leaf(Vector3 p,Vector3 size,Material m,float angle)
                    {
                        var part=Oval(root,new(p.x*s,p.y,p.z),size,m);
                        part.localRotation=Quaternion.Euler(0,0,angle*s);
                    }
                    Leaf(new(.39f,-.225f,.056f),new(.85f,.49f,.15f),fur,-29);
                    Leaf(new(.47f,-.265f,-.02f),new(.44f,.216f,.066f),trim,-29);
                    Leaf(new(.46f,.25f,0),new(1.18f,.665f,.182f),trim,32);
                    Leaf(new(.45f,.245f,-.038f),new(1.09f,.561f,.159f),fur,32);
                    Leaf(new(.637f,.36f,-.112f),new(.327f,.327f,.051f),art.Cream,0);
                    Leaf(new(.64f,.36f,-.139f),new(.245f,.245f,.047f),art.Black,0);
                    Leaf(new(.64f,.36f,-.16f),new(.151f,.151f,.044f),trim,0);
                    art.BatchFixtures(root);
                    return root;
                }
            }

            private static Transform Oval(Transform t,Vector3 p,Vector3 size,Material m) =>
                Shape(PrimitiveType.Sphere,t,"Plume",p,size,m).transform;

            internal void Fly(float t,Vector3 position,Vector3 viewer,float amount,bool casting)
            {
                Body.position=position;
                Vector3 back=position-viewer;
                Body.rotation=Quaternion.LookRotation(new(back.x,.4f,back.z)) *
                    Quaternion.Euler(0,0,6*Mathf.Sin(4*t));
                float swing=26+38*Mathf.Sin(17*t);
                left.localRotation=Quaternion.Euler(0,swing,0);
                right.localRotation=Quaternion.Euler(0,-swing,0);
                foreach (var eye in eyes) eye.sharedMaterial=casting ? art.BannerGold : art.Lamp;
                exposure.enabled=amount>0;
                exposure.SetPosition(1,new(-.45f+amount*.9f,.835f,0));
            }
        }

        internal readonly Moth[] Moths=new Moth[3];
        private readonly Transform root, dial, danger, spray;
        private readonly Transform[] sparks=new Transform[14];
        private readonly LineRenderer[] bars=new LineRenderer[5];
        private readonly LineRenderer bolt, tracer, ring;
        private readonly Light glow;
        private float sparkAt,arcUntil;
        private bool clear;

        internal MothTower(Transform parent,MallArt art)
        {
            root=Group(parent,"Lights Out",Vector3.zero);
            var hardware=Group(root,"Breaker",Vector3.zero);
            void Drum(float y,float diameter,float h,Material material) =>
                Shape(PrimitiveType.Cylinder,hardware,"Insulator",new(0,y,0),new(diameter,h*.5f,diameter),material);
            Drum(.108f,1.69f,.206f,art.Navy);
            Drum(.26f,1.49f,.17f,art.Bronze);
            Drum(1.12f,1.24f,1.65f,art.Ink);
            Drum(1.96f,1.51f,.14f,art.Navy);
            Drum(2.082f,1.18f,.14f,art.Bronze);
            Drum(2.207f,.86f,.145f,art.BannerIce);
            for(int i=0;i<12;i++)
            {
                var fin=Group(hardware,"Coil",Vector3.zero,i*30);
                Block(fin,"Vent",new(0,1.105f,.616f),new(.119f,1.46f,.079f),art.Wool);
                Block(fin,"Tap",new(0,1.78f,.674f),new(.133f,.104f,.063f),art.BannerGold);
            }
            art.BatchFixtures(hardware);
            var hull=root.gameObject.AddComponent<CapsuleCollider>();
            hull.height=2.24f;
            hull.radius=.72f;
            hull.center=Vector3.up*1.12f;

            dial=Group(root,"Charge panel",Vector3.zero);
            art.Beveled(dial,"Bezel",new(0,1.23f,-.651f),new(1.136f,1.416f,.183f),art.Bronze);
            art.Beveled(dial,"Face",new(0,1.23f,-.739f),new(1.052f,1.33f,.085f),art.Black);
            for(int i=0;i<5;i++)
            {
                float x=(i-2)*.172f;
                bars[i]=LightBar(dial,art,new(x,.68f,-.79f),new(x,.908f,-.79f),.114f,Aqua);
            }
            var icon=LightBar(dial,art,new(.13f,1.77f,-.81f),new(-.19f,1.38f,-.81f),.119f,Amber);
            icon.positionCount=4;
            icon.SetPosition(2,new(.18f,1.38f,-.81f));
            icon.SetPosition(3,new(-.135f,1.056f,-.81f));
            glow=Group(root,"Induction lamp",Vector3.up*2.8f).gameObject.AddComponent<Light>();
            glow.type=LightType.Point;
            glow.range=9f;
            glow.intensity=3.1f;
            glow.renderMode=LightRenderMode.ForcePixel;
            for(int i=0;i<3;i++) Moths[i]=new Moth(root,art,i);
            danger=Group(root,"Arc warning",Vector3.zero);
            ring=LightBar(danger,art,Vector3.zero,Vector3.zero,.127f,Alert);
            ring.loop=true;
            ring.positionCount=44;
            for(int i=0;i<44;i++)
            {
                float a=i*(Mathf.PI/22);
                ring.SetPosition(i,new(Mathf.Sin(a)*MallPrototype.StrikeRange,.086f,Mathf.Cos(a)*MallPrototype.StrikeRange));
            }
            tracer=LightBar(danger,art,Vector3.zero,Vector3.zero,.036f,Alert);
            tracer.useWorldSpace=true;
            bolt=LightBar(root,art,Vector3.zero,Vector3.zero,.128f,Amber);
            bolt.useWorldSpace=true;
            bolt.positionCount=9;
            spray=Group(root,"Moth dust",Vector3.zero);
            for(int i=0;i<sparks.Length;i++)
                sparks[i]=Block(spray,"Dust",Vector3.zero,Vector3.one*.147f,i%2==0 ? art.BannerIce : art.BannerGold).transform;
        }

        internal void Place(Vector3 at)
        {
            root.position=at;
            root.gameObject.SetActive(true);
            sparkAt=arcUntil=-2;
            LightMeter(0);
        }

        internal bool IsPanel(Collider hit) => hit.transform==root;

        internal void Hide() => root.gameObject.SetActive(false);

        internal void LightMeter(float amount)
        {
            for(int i=0;i<5;i++) bars[i].startColor=bars[i].endColor=
                amount*5>i ? Aqua : clear ? new(.14f,.32f,.36f) : Alert;
        }

        internal void Pose(BlackoutRun run,int stage,Vector3 viewer)
        {
            var center=root.position;
            var fwd=Vector3.ProjectOnPlane(center-viewer,Vector3.up);
            if (fwd.sqrMagnitude>.001f) dial.rotation=Quaternion.LookRotation(fwd);
            clear=run.AllClear(stage);
            LightMeter(run.Charge);
            glow.color=clear ? Aqua : Violet;
            for(int i=0;i<3;i++)
            {
                var bug=Moths[i];
                bool active=i<=stage && run.Alive(i);
                if (bug.Body.gameObject.activeSelf!=active) bug.Body.gameObject.SetActive(active);
                if (!active) continue;
                float t=run.Age+i*2.371f;
                float a=run.Age*(.65f+.13f*stage)+6.2832f*i/(stage+1);
                var pos=center+new Vector3(Mathf.Sin(a)*1.9f,2.91f+.32f*Mathf.Sin(t*2.68f),Mathf.Cos(a)*1.9f);
                bug.Fly(t,pos,viewer,run.Exposure[i],run.Caster==i);
            }
            bool locked=run.Caster>=0;
            if (danger.gameObject.activeSelf!=locked) danger.gameObject.SetActive(locked);
            if (locked)
            {
                danger.position=run.Strike;
                tracer.SetPosition(0,Moths[run.Caster].Body.position);
                tracer.SetPosition(1,run.Strike+Vector3.up*.09f);
                ring.widthMultiplier=.108f+.09f*(1-Mathf.Clamp01(run.Delay));
            }
            bolt.enabled=Time.time<arcUntil;
            float age=Time.time-sparkAt;
            bool burst=age<.54f;
            if (spray.gameObject.activeSelf!=burst) spray.gameObject.SetActive(burst);
            if (!burst) return;
            for(int i=0;i<sparks.Length;i++)
            {
                float a=i*2.4f;
                sparks[i].localPosition=age*new Vector3(Mathf.Cos(a)*3,(i%5)-6f*age,Mathf.Sin(a)*3);
                sparks[i].localScale=Vector3.one*(.54f-age)*.33f;
                sparks[i].localRotation=Quaternion.Euler(a*130,age*730,a*70);
            }
        }

        internal void Scatter(int index)
        {
            sparkAt=Time.time;
            spray.position=Moths[index].Body.position;
            Moths[index].Body.gameObject.SetActive(false);
        }

        internal void Discharge(int caster,Vector3 target)
        {
            arcUntil=Time.time+.19f;
            var origin=Moths[caster].Body.position;
            for(int i=0;i<9;i++)
                bolt.SetPosition(i,Vector3.Lerp(origin,target,i/8f)+Vector3.right*(i%2==0 ? 0 : .46f));
        }
    }
}

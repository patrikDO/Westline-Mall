using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // Only the four ropes collide. All other set dressing follows the saved attack clock.
    internal sealed class TillStage
    {
        private readonly MallArt a;
        private readonly Transform ring,body,drawer,coin,coinGlow,scan,bag,zone;
        private readonly Transform[] eyes=new Transform[2],arms=new Transform[2],receipts=new Transform[29];
        private readonly Renderer[] lamps=new Renderer[6];
        private readonly AudioSource speaker;
        private readonly AudioClip[] notes=new AudioClip[4];
        private readonly TextMesh total;
        private float slide;

        internal static Transform MintCoin(Transform parent,MallArt art,float diameter)
        {
            var token=Group(parent,"Westline dollar",Vector3.zero);
            void Disc(float d,float depth,Material m)
            {
                var t=Shape(PrimitiveType.Cylinder,token,"Milled edge",Vector3.zero,
                    new(d,depth*.5f,d),m).transform;
                t.localRotation=Quaternion.Euler(90,0,0);
            }
            Disc(1,.13f,art.Bronze);
            Disc(.955f,.155f,art.Mustard);
            Disc(.81f,.171f,art.Bronze);
            Disc(.74f,.185f,art.Mustard);
            for(int s=-1;s<=1;s+=2)
            {
                var face=Group(token,"Mint",new(0,0,s*.098f),s==1 ? 180 : 0);
                art.Lettering(face,"$",Vector3.zero,.108f,art.Ink.color);
                Block(face,"Shine",new(-.248f,.166f,0),new(.094f,.025f,.017f),art.Cream);
                Block(face,"Shine",new(-.248f,.166f,0),new(.022f,.113f,.017f),art.Cream);
            }
            token.localScale=Vector3.one*diameter;
            return token;
        }

        private static readonly Color GoldLamp=new(1,.78f,.34f);
        private static readonly Color ReturnLamp=new(.29f,1,.72f);
        private static readonly Color RedLamp=new(1,.23f,.15f);
        private readonly LineRenderer[] chase=new LineRenderer[12];
        private readonly LineRenderer[] tracers=new LineRenderer[2];
        private static void Circle(Transform root,MallArt art,float r,float width,Color tint)
        {
            var rim=MallDevices.LightBar(root,art,Vector3.zero,Vector3.zero,width,tint);
            rim.positionCount=40;
            rim.loop=true;
            for(int i=0;i<40;i++)
            {
                float angle=i*Mathf.PI/20;
                rim.SetPosition(i,new Vector3(Mathf.Cos(angle)*r,Mathf.Sin(angle)*r,0));
            }
        }

        private void BuildBackdrop()
        {
            // The travelling game show folds up between shifts.
            var set=Group(ring,"Final Sale live",new(0,0,12.46f));
            Block(set,"Flats",new(0,3.4f,0),new(20,6.8f,.18f),a.Navy);
            for(int i=-9;i<=9;i++)
                Block(set,"Ripple",new(i,3.3f,-.09f),new(.88f,6.6f,.08f),i%2==0?a.Ink:a.BannerPurple);
            Block(set,"Stage",new(0,.045f,-3.98f),new(19.9f,.09f,7.84f),a.Ink);
            Block(set,"Gold lip",new(0,.11f,-7.87f),new(19.95f,.13f,.16f),a.Mustard);
            for(int side=-1;side<=1;side+=2)
            {
                var wing=Group(set,"Marquee",new(side*8.2f,0,-2.8f),side*23);
                Block(wing,"Panel",new(0,3.42f,0),new(5.76f,6.79f,.17f),a.Ink);
                Block(wing,"Print",new(0,3.42f,-.1f),new(5.3f,5.97f,.12f),a.BannerPurple);
                for(int j=-1;j<=1;j+=2)
                {
                    float v=2.53f*j;
                    MallDevices.LightBar(wing,a,new(v,.56f,-.24f),new(v,6.22f,-.24f),.045f,GoldLamp);
                    for(int k=0;k<3;k++)
                    {
                        var p=new Vector3(2.76f*j,1.28f+k*2.08f,-.17f);
                        int ix=(side+1)*3+(j+1)*3/2+k;
                        chase[ix]=MallDevices.LightBar(wing,a,p,p+Vector3.up*.17f,.17f,ReturnLamp);
                    }
                }
                // Concentric record motif and the original box-office lettering.
                var emblem=Group(wing,"Emblem",new(0,4.25f,-.21f));
                Circle(emblem,a,1.21f,.072f,GoldLamp);
                Circle(emblem,a,.99f,.024f,GoldLamp);
                a.Lettering(emblem,"$",Vector3.zero,.244f,GoldLamp);
                a.Lettering(wing,side<0?"FINAL":"SALE",new(0,1.91f,-.2f),.169f,a.Cream.color);
                for(int i=0;i<3;i++)
                    Block(wing,"Border",new(0,.79f+.17f*i,-.19f),new(3.55f+.21f*i,.056f,.035f),a.Mustard);
                // Angled art deco ribs give the operator a visible horizon when jumping.
                for(int i=0;i<6;i++)
                {
                    var rib=Block(set,"Sunburst",new((2.56f+i*.52f)*side,3.45f,-.16f),
                        new(.137f,6.9f,.08f),i%2==0?a.Bronze:a.Teal);
                    rib.transform.localRotation=Quaternion.Euler(0,0,-side*(6+i*3));
                }
            }
            for(int i=0;i<3;i++)
                MallDevices.LightBar(set,a,new(-9.8f,6.69f-i*.18f,-.27f),new(9.8f,6.69f-i*.18f,-.27f),
                    .052f,i==1?GoldLamp:ReturnLamp);
            a.BatchFixtures(set);
        }

        internal TillStage(Transform root,MallArt art)
        {
            a=art;
            ring=Group(root,"Final Sale",Vector3.zero);
            speaker=ring.gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake=false;
            speaker.volume=.32f;
            for(int i=0;i<4;i++) notes[i]=Chirp(i);
            var fill=Group(ring,"Spot",new(-.81f,4.32f,4.65f)).gameObject.AddComponent<Light>();
            fill.type=LightType.Point;
            fill.range=7.15f;
            fill.intensity=2.12f;
            fill.color=new Color(1,.92f,.82f);
            fill.renderMode=LightRenderMode.ForcePixel;
            BuildBackdrop();
            var floor=Group(ring,"Returns counter",Vector3.zero);
            Block(floor,"Mat",new(0,.026f,0),new(11.32f,.027f,5.02f),a.Navy);
            for(int i=-2;i<=2;i++)
            {
                Block(floor,"Lane",new(i*2,.042f,0),new(1.92f,.007f,4.31f),i%2==0 ? a.Ink : a.Teal);
                for(int j=-1;j<=1;j+=2)
                    Block(floor,"Line",new(i*2,.05f,j*2.06f),new(1.78f,.01f,.044f),a.Mustard);
            }
            for(int side=-1;side<=1;side+=2)
            {
                void Gate(Vector3 pt,Vector3 size)
                {
                    var fence=Group(floor,"Ring boundary",pt);
                    var c=fence.gameObject.AddComponent<BoxCollider>();
                    c.size=size;
                    c.center=Vector3.up*3.7f;
                    Block(fence,"Bumper",Vector3.up*.14f,new(size.x,.26f,size.z),a.Ink);
                    Block(fence,"Edge",Vector3.up*.3f,new(size.x,.055f,size.z),a.Mint);
                }
                Gate(new(0,0,side*2.48f),new(11.3f,7.4f,.18f));
                Gate(new(side*5.6f,0,0),new(.18f,7.4f,5.1f));
                for(int j=-1;j<=1;j+=2)
                {
                    var post=Group(floor,"Corner",new(side*5.6f,0,j*2.48f));
                    Block(post,"Post",new(0,.64f,0),new(.28f,1.28f,.28f),a.Bronze);
                    Block(post,"Light",new(0,1.32f,0),new(.29f,.15f,.29f),a.Lamp);
                }
                for(int j=0;j<2;j++)
                    Block(floor,"Rope",new(side*5.6f,.66f+j*.45f,0),new(.05f,.065f,5.01f),j==0 ? a.Coral:a.Mustard);
            }
            a.BatchFixtures(floor);
            body=Group(ring,"Tillzilla",new(0,0,8.5f));
            var shell=Group(body,"Vintage cash register",Vector3.zero);
            void Case(string name,Vector3 p,Vector3 size,Material material) =>
                a.Beveled(shell,name,p,size,material);
            Case("Plinth",new(0,.69f,0),new(4.98f,.56f,2.67f),a.Ink);
            Case("Till",new(0,1.32f,0),new(4.89f,1.24f,2.58f),a.Coral);
            Case("Cash slot",new(0,1.34f,-1.27f),new(4.52f,.99f,.23f),a.Ink);
            drawer=Group(body,"Drawer",new(0,1.35f,-1.36f));
            Block(drawer,"Till face",Vector3.zero,new(4.28f,.73f,.21f),a.Bronze);
            Block(drawer,"Handle",new(0,0,-.18f),new(.96f,.17f,.2f),a.Cream);
            Block(drawer,"Money tray",new(0,0,.66f),new(4.21f,.55f,1.28f),a.Charcoal);
            Case("Cabinet",new(0,2.93f,.15f),new(4.51f,2.66f,2),a.Coral);
            Case("Trim",new(0,3.28f,-.842f),new(4.2f,1.6f,.28f),a.Mustard);
            Case("Glass",new(0,3.28f,-.947f),new(3.97f,1.39f,.28f),a.Ink);
            Case("Lid",new(0,4.24f,.15f),new(4.71f,.21f,2.19f),a.Bronze);
            Case("Roll",new(-1.35f,4.41f,.28f),new(1.34f,.22f,1.14f),a.Ink);
            var slip=Group(shell,"Long receipt",new(-1.35f,4.47f,.33f));
            slip.localRotation=Quaternion.Euler(12,0,-8);
            Block(slip,"Paper",new(0,.74f,0),new(.98f,1.48f,.05f),a.Cream);
            for(int i=0;i<6;i++) Block(slip,"Item",new(-.37f+.05f*i,.25f,0),new(.02f+.014f*(i%3),.25f,.06f),a.Ink);
            for(int i=0;i<5;i++) Block(slip,"Line",new(-.07f,.55f+.19f*i,0),new(.74f-.13f*(i%3),.042f,.06f),a.Ink);
            Case("Pole",new(.84f,4.54f,0),new(.21f,.69f,.22f),a.Bronze);
            Case("Price sign",new(.84f,5.04f,0),new(2.49f,.78f,.35f),a.Ink);
            total=a.Lettering(body,"SALE",new(.84f,5.04f,-.185f),.079f,a.Mint.color);
            for(int i=0;i<9;i++)
            {
                var key=Block(shell,"Key",new((i-4)*.43f,2.13f,-1.04f),new(.33f,.38f,.59f),
                    i%3==2 ? a.Mustard:a.Cream);
                key.transform.localRotation=Quaternion.Euler(-16,0,0);
            }
            for(int i=0;i<6;i++)
                lamps[i]=Block(drawer,"Credit",new((i<3?i-4:i-1)*.44f,0,-.116f),
                    new(.32f,.165f,.04f),a.Mint).GetComponent<Renderer>();
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                eyes[i]=Group(body,"Glare",new(s*.89f,3.32f,-1.12f));
                Block(eyes[i],"Eye",Vector3.zero,new(1.04f,.34f,.058f),a.Lamp);
                Block(eyes[i],"Pupil",new(-s*.14f,-.02f,-.042f),new(.21f,.36f,.05f),a.Coral);
                arms[i]=Group(body,"Price gun",new(s*2.16f,2.73f,.06f));
                var arm=arms[i];
                Block(arm,"Hinge",new(s*.66f,0,0),new(1.43f,.38f,.62f),a.Ink);
                a.Beveled(arm,"Scanner",new(s*1.23f,-.1f,-.46f),new(1.15f,1.47f,1.68f),a.Mustard);
                Block(arm,"Lens",new(s*1.23f,0,-1.31f),new(.89f,.74f,.085f),a.Ink);
                Block(arm,"Laser",new(s*1.23f,0,-1.37f),new(.69f,.17f,.05f),a.Coral);
                for(int j=0;j<3;j++)
                    Block(arm,"Grille",new(s*1.23f,-.44f-j*.1f,-1.31f),new(.68f,.047f,.09f),a.Bronze);
                Case("Treads",new(s*1.52f,.28f,0),new(1.19f,.56f,2.39f),a.Black);
                for(int j=0;j<5;j++) Block(shell,"Tread",new(s*1.52f,.28f,-1.17f+j*.12f),new(1.25f,.11f,.1f),a.Charcoal);
                a.BatchFixtures(arm);
            }
            a.BatchFixtures(shell);
            coin=MintCoin(ring,a,1.06f);
            coinGlow=Group(ring,"Return window",Vector3.zero);
            Circle(coinGlow,a,.57f,.047f,ReturnLamp);
            for(int i=0;i<12;i++)
            {
                var spoke=Group(coinGlow,"Spark",Vector3.zero);
                spoke.localRotation=Quaternion.Euler(0,0,i*30);
                MallDevices.LightBar(spoke,a,new(0,.667f,0),new(0,.762f,0),.039f,ReturnLamp);
            }
            scan=Group(ring,"Barcode scanner",Vector3.zero);
            Block(scan,"Beam",Vector3.up*.285f,new(11.2f,.32f,.21f),a.Coral);
            Block(scan,"Core",Vector3.up*.289f,new(11.23f,.096f,.24f),a.Lamp);
            Block(scan,"Trace",Vector3.up*.08f,new(11.2f,.025f,.62f),a.Coral);
            MallDevices.LightBar(scan,a,new(-5.56f,.29f,-.14f),new(5.56f,.29f,-.14f),.155f,RedLamp);
            for(int i=0;i<2;i++)
                tracers[i]=MallDevices.LightBar(scan,a,Vector3.zero,new(i==0?-5.5f:5.5f,.24f,0),.038f,RedLamp);
            zone=Group(ring,"Bagging area",Vector3.zero);
            Block(zone,"Warning",Vector3.zero,new(2,.02f,4.69f),a.Coral);
            for(int i=-3;i<=3;i++) {
                var stripe=Block(zone,"Caution",new(0,.017f,.58f*i),new(1.89f,.015f,.18f),a.Mustard);
                stripe.transform.localRotation=Quaternion.Euler(0,6,0);
            }
            bag=Group(ring,"Bulk buy",Vector3.zero);
            Block(bag,"Paper",new(0,1.36f,0),new(3.2f,2.72f,4.68f),a.Mustard);
            Block(bag,"Fold",new(0,2.56f,0),new(3.31f,.22f,4.72f),a.Bronze);
            for(int j=-1;j<=1;j+=2)
            {
                Block(bag,"Rope",new(j*.68f,3.02f,0),new(.14f,.92f,.16f),a.Bronze);
                Block(bag,"Logo",new(1.61f*j,1.46f,0),new(.05f,1.47f,1.47f),a.Ink);
                var logo=Group(bag,"Store mark",new(1.65f*j,1.46f,0),-j*90);
                a.Lettering(logo,"W",Vector3.zero,.196f,a.Mint.color);
            }
            Block(bag,"Rope",new(0,3.43f,0),new(1.49f,.13f,.16f),a.Bronze);
            a.BatchFixtures(bag);
            a.BatchFixtures(zone);
            for(int i=0;i<receipts.Length;i++)
                receipts[i]=Block(ring,"Change",Vector3.zero,new(.27f,.07f,.45f),
                    i%3==0?a.Cream:i%3==1?a.Mint:a.Mustard).transform;
            ring.gameObject.SetActive(false);
        }

        internal void Open(Transform hall,float lane)
        {
            ring.SetPositionAndRotation(hall.position,hall.rotation);
            ring.gameObject.SetActive(true);
            slide=lane;
            Cue(TillMove.Intro);
        }
        internal void Close() => ring.gameObject.SetActive(false);
        internal void Dispose()
        {
            foreach(var clip in notes) Object.Destroy(clip);
        }

        internal void Animate(TillRun state,float x,Vector3 money,bool green,float progress,float z,float halfWidth)
        {
            var m=state.Move;
            float beat=state.Clock;
            bool damaged=m is TillMove.Stunned or TillMove.Finish;
            bool finished=m==TillMove.Finish;
            float hit=damaged ? 1-progress:0;
            slide=Mathf.MoveTowards(slide,x,Time.deltaTime*4);
            for(int i=0;i<chase.Length;i++)
            {
                var color=m is TillMove.Mark or TillMove.Scan ? RedLamp : green ? ReturnLamp :
                    (i+Mathf.FloorToInt(Time.time*5))%3==0 ? GoldLamp : a.Bronze.color*.35f;
                chase[i].startColor=chase[i].endColor=color;
            }
            body.localPosition=new(slide,.085f-(finished?Mathf.Max(0,progress-.24f)*.53f:0),8.52f+hit*.52f);
            body.localRotation=Quaternion.Euler(-12*hit,slide*5,Mathf.Sin(32*beat)*hit*6);
            body.localScale=new(1,finished?Mathf.Max(.11f,1-progress):1,1);
            total.text=m switch {
                TillMove.Finish=>"VOID", TillMove.Stunned=>"REFUND", TillMove.Scan=>"SCAN",
                TillMove.Mark or TillMove.Slam=>"BAG IT", TillMove.Miss=>"PAID", _=>"SALE"
            };
            drawer.localPosition=new(0,1.35f,-1.36f-(m==TillMove.Wind ? progress*.82f : hit*.93f));
            for(int i=0;i<lamps.Length;i++)
                lamps[i].sharedMaterial=i<state.Hits?a.Black:a.Mint;
            for(int i=0;i<2;i++)
            {
                int sign=i*2-1;
                float tilt=m==TillMove.Scan ? -30 : m==TillMove.Mark ? 45 : 8*Mathf.Sin(beat*5+i);
                arms[i].localRotation=Quaternion.Euler(-6,0,sign*(tilt+hit*57));
                eyes[i].localRotation=Quaternion.Euler(0,0,sign*(damaged?-27:16+state.Hits*2));
            }

            bool show=m is TillMove.Wind or TillMove.Pitch or TillMove.Return;
            coin.gameObject.SetActive(show);
            coinGlow.gameObject.SetActive(green || m==TillMove.Return);
            if(show)
            {
                coinGlow.localPosition=coin.localPosition=money;
                coinGlow.localScale=Vector3.one*(m==TillMove.Pitch?1.09f-.51f*progress*progress:1);
                coinGlow.localRotation=Quaternion.Euler(0,0,Time.time*100);
                coin.localRotation=Quaternion.Euler(0,green?0:beat*295,green?0:12);
                coin.localScale=Vector3.one*(m==TillMove.Wind?.38f+.71f*progress:
                    m==TillMove.Pitch?1.09f-.51f*progress*progress:1);
            }
            scan.gameObject.SetActive(m==TillMove.Scan);
            scan.localPosition=Vector3.forward*z;
            if (m==TillMove.Scan)
                for(int i=0;i<2;i++) tracers[i].SetPosition(0,scan.InverseTransformPoint(arms[i].TransformPoint(new Vector3(i==0?-1.23f:1.23f,0,-1.37f))));
            zone.gameObject.SetActive(m==TillMove.Mark);
            zone.localScale=new(halfWidth,1,1);
            zone.localPosition=new(state.Lane,.084f,0);
            bag.gameObject.SetActive(m is TillMove.Mark or TillMove.Slam);
            float fall=m==TillMove.Mark ? Mathf.Pow(progress,3.5f) : 1-progress*progress;
            bag.localPosition=new(state.Lane,5.3f-5.2f*fall,0);
            bag.localScale=new(halfWidth/1.62f,Mathf.Clamp01(.62f+fall*.38f),1);
            for(int i=0;i<receipts.Length;i++)
            {
                var chip=receipts[i];
                bool live=finished || damaged && i<10;
                if(chip.gameObject.activeSelf!=live) chip.gameObject.SetActive(live);
                if(!live) continue;
                float t=beat;
                chip.localPosition=new(slide+Mathf.Sin(i*3.16f+i*.32f)*t*4,
                    3+(i%6)*t-5*t*t,7-(2+i%5)*t);
                chip.localRotation=Quaternion.Euler(t*270,i*18+t*220,i*42);
            }
        }

        internal void Cue(TillMove move)
        {
            int which=move switch
            {
                TillMove.Intro or TillMove.Stunned or TillMove.Finish=>0,
                TillMove.Mark or TillMove.Scan=>1,
                TillMove.Slam or TillMove.Miss=>2,
                TillMove.Wind or TillMove.Pitch=>3,
                _=>-1
            };
            if (which>=0) speaker.PlayOneShot(notes[which]);
        }

        private static AudioClip Chirp(int type)
        {
            const int rate=24000;
            var wave=new float[type==0 ? rate/2 : rate/3];
            float angle=0;
            for (int i=0;i<wave.Length;i++)
            {
                float t=i/(float)rate;
                float hz=type switch
                {
                    0=>t<.11f?880:1318,1=>420+Mathf.PingPong(t*3400,440),
                    2=>54+160*Mathf.Exp(-37*t),_=>168+1400*t
                };
                angle+=Mathf.PI*2*hz/rate;
                float decay=type==0&&t>.11f?t-.11f:t;
                wave[i]=(.7f*Mathf.Sin(angle)+.18f*Mathf.Sin(angle*2.01f))*Mathf.Clamp01(t*230)*
                    Mathf.Clamp01((wave.Length-i)/260f)*Mathf.Exp(-decay*9);
            }
            var clip=AudioClip.Create("Checkout bell",wave.Length,1,rate,false);
            clip.SetData(wave,0);
            return clip;
        }
    }
}

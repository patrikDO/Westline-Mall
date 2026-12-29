using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // The aim plane, ball arc and six saucers all share booth-local coordinates.
    internal sealed class OrbitBooth
    {
        internal readonly Transform Root;
        private readonly Transform[] pilots = new Transform[6], bursts = new Transform[12];
        private readonly Renderer[] hulls = new Renderer[6], lamps = new Renderer[8];
        private readonly TextMesh[] points = new TextMesh[6];
        private readonly Transform ball, sparkle;
        private readonly TextMesh result;
        private readonly MallArt art;
        private readonly TextMesh counter;
        private readonly Transform[] earned = new Transform[6];
        private int layout = -1, balls = -1, collected = -1;
        private float hitAt = -2;
        private int hitSlot = -1;

        internal Vector3 Approach => Root.TransformPoint(0,0,-4.9f);
        internal Vector3 Focus => Root.TransformPoint(0,1.95f,0);
        internal Vector3 Audience(int slot) => Root.TransformPoint(slot%2==0 ? -3.48f : 3.48f,0,-3.62f);

        internal OrbitBooth(Transform park, MallArt art)
        {
            this.art=art;
            Root=Group(park,"Orbit Toss",new(20,0,7.95f),90);
            var booth=Group(Root,"Spaceport",Vector3.zero);
            var ink=art.Ink;
            var cream=art.Cream;
            void Bar(string n,Vector3 p,Vector3 size,Material m,bool solid=false) =>
                Block(booth,n,p,size,m,solid);
            TextMesh Label(string words,float x,float y,float z,float width,float height,Color color)
            {
                var sign=art.Lettering(booth,words,new(x,y,z),.114f,color);
                MallOffice.Fit(sign,width,height);
                return sign;
            }
            Bar("Arcade mat",new(0,.016f,-2.91f),new(7.8f,.03f,7.14f),art.Teal);
            Bar("Inlay",new(0,.035f,-4.49f),new(5.62f,.013f,3.57f),art.Navy);
            Bar("Throw line",new(0,.045f,-4.95f),new(4.65f,.01f,.063f),art.Mustard);
            Bar("Booth",new(0,2.28f,.53f),new(7.24f,4.56f,.32f),ink,true);
            Bar("Night sky",new(0,2.24f,.342f),new(6.97f,3.86f,.045f),art.Navy);
            for (int i=0;i<48;i++)
            {
                float x=6.48f*(Mathf.Repeat(i*.618034f,1)-.5f);
                float y=.66f+Mathf.Repeat(.7834f*i,3.23f);
                float size=i%5==0 ? .103f:.049f;
                Bar("Star",new(x,y,.304f),new(size,.024f,.014f),art.Mint);
                Bar("Star",new(x,y,.304f),new(.024f,size,.014f),art.Mint);
            }
            for (int row=0;row<2;row++)
            {
                float h=.88f+1.48f*row;
                Bar("Guideway",new(0,h,.241f),new(6.72f,.103f,.074f),ink);
                Bar("Neon rail",new(0,h+.028f,.184f),new(6.68f,.024f,.041f),art.Mint);
            }
            Bar("Scoreboard",new(0,4.33f,.113f),new(7.36f,.846f,.47f),art.Teal);
            Bar("Header",new(0,4.33f,-.144f),new(7.02f,.713f,.052f),ink);
            Bar("Ribbon",new(0,3.935f,-.176f),new(7.26f,.051f,.05f),art.Mustard);
            Label("ORBIT  TOSS",0,4.34f,-.195f,4.58f,.482f,cream.color);
            Bar("Ball return",new(0,.33f,-1.07f),new(6.93f,.66f,2.93f),art.Teal,true);
            Bar("Collection net",new(0,.674f,-1.04f),new(6.76f,.02f,2.68f),ink);
            Bar("Ticket counter",new(0,.509f,-2.58f),new(7.06f,1.018f,.58f),ink,true);
            Bar("Top edge",new(0,1.035f,-2.61f),new(7.21f,.115f,.69f),art.Teal);
            Bar("Accent",new(0,.922f,-2.901f),new(6.96f,.039f,.028f),art.Mustard);
            counter=art.Lettering(booth,"FREE PLAY",new(0,.531f,-2.919f),.06f,art.Cream.color);
            for (int side=-1;side<=1;side+=2)
            {
                Bar("Wall",new(side*3.51f,2.2f,-1.1f),new(.19f,4.4f,3.22f),art.Teal,true);
                Bar("Tower",new(side*3.51f,2.32f,-2.725f),new(.24f,4.64f,.21f),ink);
                Bar("Bulb strip",new(side*3.51f,2.34f,-2.845f),new(.081f,4.28f,.061f),art.Lamp);
                Bar("Corner",new(side*3.51f,4.58f,-2.74f),new(.35f,.32f,.32f),art.Mustard);
                for (int k=0;k<4;k++)
                {
                    Shape(PrimitiveType.Sphere,booth,"Bulb",new(side*(2.23f+k*.32f),4.33f,-.2f),
                        Vector3.one*.147f, k%2==0 ? art.Mustard : art.Lamp);
                    Shape(PrimitiveType.Sphere,booth,"Softball",new(side*(2.12f+k*.29f),1.198f,-2.57f),
                        Vector3.one*.25f,k%2==0 ? art.Coral : art.Mustard);
                }
                Bar("Ticket slot",new(side*2.25f,.512f,-2.899f),new(1.58f,.486f,.038f),art.Navy);
                Label(side<0 ? "CLICK TO THROW" : "GOLD   +3",side*2.25f,.512f,-2.946f,1.41f,.224f,side<0 ? art.Mint.color : art.Mustard.color);
                for (int i=0;i<3;i++)
                {
                    float z=-5.35f+.51f*i;
                    Bar("Chevron",new(side*2.31f,.048f,z),new(.176f,.011f,.201f),art.Mint);
                }
            }
            art.BatchFixtures(booth,releaseWithScope:true);
            for (int i=0;i<8;i++)
                lamps[i]=Block(Root,"Throw ready",new((i-3.5f)*.394f,1.045f,-2.963f),
                    new(.324f,.078f,.02f),art.Mint).GetComponent<Renderer>();
            for (int i=0;i<6;i++) BuildPilot(i);
            ball=Shape(PrimitiveType.Sphere,Root,"Foam ball",Vector3.zero,Vector3.one*.226f,art.Mustard).transform;
            ball.gameObject.SetActive(false);
            sparkle=Group(Root,"Score burst",Vector3.zero);
            for (int i=0;i<bursts.Length;i++)
                bursts[i]=Block(sparkle,"Spark",Vector3.zero,Vector3.one,i%3==0?art.Mustard:art.Mint).transform;
            result=art.Lettering(sparkle,"",new(0,0,-.26f),.098f,art.Cream.color);
            sparkle.gameObject.SetActive(false);
            Draw(0,0,0);
        }

        private void BuildPilot(int slot)
        {
            var pilot=pilots[slot]=Group(Root,"Space cadet",Vector3.zero);
            var detail=Group(pilot,"Helmet",Vector3.zero);
            void Oval(Vector3 p,Vector3 size,Material color) =>
                Shape(PrimitiveType.Sphere,detail,"Pilot",p,size,color);
            Oval(new(0,.114f,0),new(.84f,.794f,.534f),art.Cream);
            Oval(new(0,.102f,-.12f),new(.728f,.541f,.47f),art.Ink);
            for (int j=-1;j<=1;j+=2)
            {
                Oval(new(.145f*j,.139f,-.344f),new(.072f,.14f,.054f),art.Mint);
                Oval(new(.411f*j,.104f,-.025f),new(.138f,.261f,.233f),art.Teal);
            }
            Block(detail,"Aerial",new(0,.55f,0),new(.033f,.16f,.034f),art.Cream);
            Oval(new(0,.64f,0),Vector3.one*.121f,art.Coral);
            Oval(new(0,-.211f,0),new(1.235f,.227f,.659f),art.Ink);
            Oval(new(0,-.399f,0),new(.842f,.29f,.502f),art.Ink);
            art.BatchFixtures(detail,releaseWithScope:true);
            hulls[slot]=Shape(PrimitiveType.Sphere,pilot,"Saucer",new(0,-.265f,-.026f),
                new(1.292f,.222f,.69f),art.Mint).GetComponent<Renderer>();
            Block(pilot,"Badge",new(0,-.298f,-.346f),new(.536f,.312f,.057f),art.Ink);
            var tick=earned[slot]=Group(pilot,"Tagged pilot",new(.414f,.344f,-.346f));
            OvalBadge(tick);
            points[slot]=art.Lettering(pilot,"",new(0,-.295f,-.393f),.045f,art.Cream.color);
        }

        private void OvalBadge(Transform tick)
        {
            Shape(PrimitiveType.Sphere,tick,"Seal",Vector3.zero,new(.31f,.31f,.056f),art.Ink);
            Block(tick,"Tick",new(-.064f,-.023f,-.034f),new(.103f,.039f,.016f),art.Mint).transform.localRotation=Quaternion.Euler(0,0,-43);
            Block(tick,"Tick",new(.032f,.006f,-.034f),new(.184f,.039f,.016f),art.Mint).transform.localRotation=Quaternion.Euler(0,0,49);
        }

        internal bool Aim(Transform view,out Vector2 strike)
        {
            strike=default;
            var p=Root.InverseTransformPoint(view.position);
            var d=Root.InverseTransformDirection(view.forward);
            if (d.z<.44f || p.z> -2.94f || p.z< -7.7f || Mathf.Abs(p.x)>3.27f || p.y>4f) return false;
            Vector3 hit=p-d*(p.z/d.z);
            if (Mathf.Abs(hit.x)>3.34f || hit.y<.77f || hit.y>3.92f) return false;
            strike=hit;
            return true;
        }

        internal void SetOpen(bool open)
        {
            counter.text=open ? "FREE PLAY" : "CLOSED";
            if (!open)
            {
                sparkle.gameObject.SetActive(false);
                ball.gameObject.SetActive(false);
            }
        }

        internal void Draw(float time,int pattern,int thrown,int tagged=0)
        {
            bool change=layout!=pattern;
            for (int i=0;i<pilots.Length;i++)
            {
                if (collected!=tagged) earned[i].gameObject.SetActive((tagged & (1<<i))!=0);
                int value=OrbitRound.Value(i,pattern);
                if (change)
                {
                    var tint = value==3 ? art.Mustard : value==0 ? art.Coral : art.Mint;
                    points[i].text = value==3 ? "+3" : value==0 ? "X" : "+1";
                    points[i].color=tint.color;
                    hulls[i].sharedMaterial=tint;
                }
                float recoil = i==hitSlot ? Mathf.Clamp01(1-(Time.time-hitAt)*3.1f) : 0;
                var pose=OrbitRound.Position(i,time);
                pilots[i].localPosition=new Vector3(pose.x,pose.y,.062f*recoil);
                pilots[i].localRotation=Quaternion.Euler(42*recoil,0,4*Mathf.Sin(time*2+i));
            }
            collected=tagged;
            layout=pattern;
            if (balls!=thrown)
            {
                for (int i=0;i<lamps.Length;i++) lamps[i].sharedMaterial=i<thrown ? art.Navy : art.Mint;
                balls=thrown;
            }
            if (!sparkle.gameObject.activeSelf) return;
            float t=(Time.time-hitAt)*1.9f;
            if (t>=1) { sparkle.gameObject.SetActive(false); return; }
            result.transform.localPosition=new(0,.14f+t*.41f,-.275f);
            result.transform.localScale=Vector3.one*(1-Mathf.SmoothStep(0,1,(t-.65f)/.35f));
            for (int i=0;i<bursts.Length;i++)
            {
                float a=i*2.4f;
                float radius=.27f+(.62f+(i%3)*.169f)*t;
                bursts[i].localPosition=new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius-.4f*t*t,-.05f);
                bursts[i].localRotation=Quaternion.Euler(0,0,a*57.3f+t*121);
                bursts[i].localScale=new Vector3(.13f,.065f,.053f)*(1-t);
            }
        }

        internal void Fly(Vector3 from,Vector2 hit,float progress)
        {
            if (!ball.gameObject.activeSelf) ball.gameObject.SetActive(true);
            var end=new Vector3(hit.x,hit.y,-.285f);
            ball.localPosition=Vector3.Lerp(from,end,progress)+Vector3.up*(1.62f*progress*(1-progress));
        }

        internal void Impact(Vector2 point,int slot,int score)
        {
            hitSlot=slot;
            hitAt=Time.time;
            ball.gameObject.SetActive(false);
            sparkle.gameObject.SetActive(true);
            sparkle.localPosition=new(point.x,point.y,-.532f);
            result.text=score==0 ? slot<0 ? "MISS" : "BONK" : score==3 ? "+3!" : "+1";
            result.color=score==0 ? art.Coral.color : score==3 ? art.Mustard.color : art.Cream.color;
        }
    }
}

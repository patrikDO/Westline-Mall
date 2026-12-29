using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // A projection over the crossing. It never blocks shoppers, punches or vehicles.
    internal sealed class PrizeTill
    {
        private readonly Transform root, booth, coin, receipt;
        private readonly Transform[] tokens = new Transform[6];
        private readonly TextMesh value, marquee;
        private readonly LineRenderer ring, ripple;
        private readonly LineRenderer[] bulbs = new LineRenderer[16];
        private bool start;
        internal bool Visible => root.gameObject.activeSelf;

        internal PrizeTill(Transform parent, MallArt art)
        {
            root = Group(parent,"Double Down",Vector3.zero);
            ring = LightRing(root,art,1,.085f,Amber);
            ripple = LightRing(root,art,1,.07f,Aqua);
            ring.transform.localPosition = ripple.transform.localPosition = Vector3.up*.069f;
            booth = Group(root,"Prize counter",Vector3.zero);
            var body = Group(booth,"Register",Vector3.zero);
            art.Beveled(body,"Case",Vector3.zero,new(1.92f,1.2f,.75f),art.BannerPurple);
            art.Beveled(body,"Cash drawer",new(0,-.49f,-.125f),new(2.04f,.39f,.99f),art.Bronze);
            art.Beveled(body,"Trim",new(0,-.45f,-.616f),new(1.94f,.23f,.032f),art.Navy);
            art.Beveled(body,"Handle",new(0,-.45f,-.65f),new(.7f,.08f,.07f),art.BannerGold);
            art.Beveled(body,"Brass bezel",new(0,.185f,-.357f),new(1.83f,.71f,.14f),art.BannerGold);
            art.Beveled(body,"Display",new(0,.182f,-.435f),new(1.48f,.57f,.038f),art.Ink);
            for (int i=0;i<9;i++)
                art.Beveled(body,"Key",new((i-4)*.181f,-.233f,-.503f),new(.147f,.137f,.174f),
                    i==8 ? art.Coral : i==0 ? art.Mint : art.Cream).transform.localRotation=Quaternion.Euler(-19,0,0);
            art.Beveled(body,"Slot",new(0,.58f,0),new(1.41f,.12f,.24f),art.Ink);
            for (int side=-1;side<=1;side+=2)
            {
                Block(body,"Rail",new(.86f*side,.96f,0),new(.08f,.84f,.11f),art.Bronze);
                for(int i=0;i<3;i++)
                {
                    float x=.82f*side,y=.185f+.17f*(i-1);
                    Dial(body,new(x,y,-.436f),.099f,.038f,art.Cream);
                }
            }
            art.Beveled(body,"Marquee",new(0,1.43f,0),new(2.44f,.58f,.2f),art.Coral);
            art.Beveled(body,"Enamel",new(0,1.43f,-.1f),new(2.32f,.5f,.056f),art.Navy);
            art.BatchFixtures(body);
            for(int i=0;i<bulbs.Length;i++)
            {
                float x=(i%8-3.5f)*.305f, y=1.43f+(i<8?.272f:-.272f);
                bulbs[i]=LightBar(booth,art,new(x-.021f,y,-.124f),new(x+.021f,y,-.124f),.064f,Amber);
            }
            value=art.Lettering(booth,"$0",new(0,.18f,-.465f),.108f,art.Mint.color);
            marquee=art.Lettering(booth,"CASH OUT",new(0,1.43f,-.135f),.076f,art.Cream.color);
            receipt=Group(booth,"Ticket",new(0,.6f,0));
            Block(receipt,"Slip",new(0,.28f,0),new(1.19f,.56f,.028f),art.Cream);
            for(int i=0;i<23;i++)
                Block(receipt,"Barcode",new((i-11)*.046f,.34f,-.019f),
                    new(i%3==0?.032f:.014f,.23f,.012f),art.Ink);
            coin=Group(booth,"Medallion",new(0,2.08f,0));
            Dial(coin,Vector3.zero,.82f,.108f,art.Bronze);
            for(int side=-1;side<=1;side+=2)
            {
                var face=Group(coin,"Face",new(0,0,side*.055f),side>0 ? 180 : 0);
                Dial(face,Vector3.zero,.74f,.025f,art.BannerGold);
                MallOffice.Fit(art.Lettering(face,"$",new(0,0,-.017f),.09f,art.Navy.color),.43f,.5f);
            }
            for(int i=0;i<tokens.Length;i++)
                tokens[i]=Dial(root,Vector3.zero,.255f,.047f,i%2==0?art.Lamp:art.BannerGold);
            Hide();
        }

        internal void Show(Vector3 center,int prize,int round)
        {
            root.position=center;
            root.gameObject.SetActive(true);
            start=round==0;
            value.text=start ? "START" : "$"+prize;
            marquee.text=start ? "DOUBLE DOWN" : "CASH OUT?";
            MallOffice.Fit(value,1.35f,.5f);
            MallOffice.Fit(marquee,2.16f,.4f);
            ring.transform.localScale=Vector3.one*(start?7.5f:1.68f);
        }

        internal void Face(Vector3 player)
        {
            var forward = Vector3.ProjectOnPlane(root.position-player,Vector3.up);
            if(forward.sqrMagnitude>.04f) booth.rotation=Quaternion.LookRotation(forward);
            float t=Time.time;
            booth.localPosition=Vector3.up*((start?1.68f:1.29f)+.075f*Mathf.Sin(t*3));
            coin.localRotation=Quaternion.Euler(0,t*90f,8f);
            receipt.localScale=new(1,.8f+.17f*Mathf.Sin(t*5),1);
            float beat=Mathf.Repeat(t*.74f,1);
            ripple.transform.localScale=Vector3.one*(start ? 7.45f-4*beat : 1.65f+.83f*beat);
            ripple.widthMultiplier=.14f*(1-beat);
            for(int i=0;i<bulbs.Length;i++)
                bulbs[i].startColor=bulbs[i].endColor=(i+(int)(t*6))%4==0 ? Color.white : Amber;
            for(int i=0;i<tokens.Length;i++)
            {
                float angle=t*1.5f+Mathf.PI*i/3f;
                tokens[i].localPosition=new(1.48f*Mathf.Cos(angle),.36f+.15f*Mathf.Sin(angle*2),1.48f*Mathf.Sin(angle));
                tokens[i].localRotation=Quaternion.Euler(12f+20*i,t*155,0);
            }
        }

        internal bool AimedAt(Transform view)
        {
            var aim = booth.position+Vector3.up*.54f;
            var delta=aim-view.position;
            float depth=Vector3.Dot(view.forward,delta);
            return depth is >0 and <=22 && (delta-view.forward*depth).sqrMagnitude<=1.68f &&
                !Physics.Linecast(view.position,aim,1,QueryTriggerInteraction.Ignore);
        }

        internal void Hide() => root.gameObject.SetActive(false);
    }
}
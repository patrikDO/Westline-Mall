using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // The movable dog has its own skeleton. The shelf and counter versions batch with the shop.
    internal sealed class BiscuitArt
    {
        internal readonly Transform Root, Head, Jaw;
        private readonly Transform body, tail, tongue;
        private readonly Transform[] paws=new Transform[4], ears=new Transform[2], eyes=new Transform[2];
        private readonly GameObject badge;
        private float step, sit;

        internal BiscuitArt(Transform parent,MallArt art,bool model=false)
        {
            Root=Group(parent,"Biscuit",Vector3.zero);
            body=Group(Root,"Chest",new(0,.376f,0));
            void Fur(Transform t,string label,Vector3 at,Vector3 size,Material color,float roll=0,float pitch=0)
            {
                art.Beveled(t,label,at,size,color).transform.localRotation=Quaternion.Euler(pitch,0,roll);
            }
            var coat=art.Mustard;
            Fur(body,"Long coat",new(0,0,-.045f),new(.425f,.391f,.824f),coat);
            Fur(body,"Belly",new(0,-.085f,-.037f),new(.415f,.274f,.744f),art.Cream);
            Fur(body,"Bib",new(0,.025f,.294f),new(.424f,.394f,.26f),art.Cream);
            Fur(body,"Search vest",new(0,.02f,.015f),new(.443f,.414f,.436f),art.Teal);
            Fur(body,"Trim",new(0,.029f,-.147f),new(.453f,.417f,.053f),art.Mint);
            Fur(body,"Collar",new(0,.139f,.286f),new(.447f,.097f,.315f),art.Coral);
            Dial(body,new(0,.072f,.445f),.092f,.023f,art.BannerGold);
            for (int s=-1;s<=1;s+=2)
            {
                Fur(body,"Reflective tab",new(s*.222f,.033f,.059f),new(.026f,.085f,.186f),art.Cream);
                Fur(body,"Cross",new(s*.224f,.033f,.059f),new(.027f,.18f,.07f),art.Cream);
            }
            if (!model) art.BatchFixtures(body);
            badge=Group(body,"Golden saddle",Vector3.zero).gameObject;
            Fur(badge.transform,"Gold collar",new(0,.139f,.286f),new(.459f,.082f,.328f),art.BannerGold);
            Fur(badge.transform,"Search champion",new(0,.216f,.013f),new(.283f,.046f,.25f),art.BannerGold);
            for (int s=-1;s<=1;s+=2)
                Fur(badge.transform,"Gold stripe",new(s*.231f,.033f,-.065f),new(.021f,.26f,.047f),art.BannerGold);
            badge.SetActive(false);

            Head=Group(body,"Head",new(0,.357f,.312f));
            Fur(Head,"Head",Vector3.zero,new(.517f,.43f,.433f),coat);
            Fur(Head,"Blaze",new(0,.058f,.2f),new(.089f,.292f,.05f),art.Cream);
            Fur(Head,"Chin",new(0,-.134f,.081f),new(.501f,.194f,.303f),art.Cream);
            Fur(Head,"Mouth",new(0,-.16f,.234f),new(.176f,.07f,.153f),art.Black);
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                Fur(Head,"Whisker pad",new(s*.068f,-.084f,.253f),new(.167f,.135f,.184f),art.Cream,6*s);
                Fur(Head,"Freckle",new(s*.1f,-.082f,.346f),new(.013f,.013f,.008f),art.Wood);
                Fur(Head,"Freckle",new(s*.077f,-.1f,.346f),new(.013f,.013f,.008f),art.Wood);
                Fur(Head,"Brow",new(s*.144f,.128f,.204f),new(.081f,.028f,.034f),art.Cream,-9*s);
                eyes[i]=Group(Head,"Eye",new(s*.132f,.04f,.215f));
                Fur(eyes[i],"Eye",Vector3.zero,new(.072f,.089f,.043f),art.Black);
                Fur(eyes[i],"Spark",new(-.01f,.016f,.022f),new(.022f,.024f,.009f),art.Lamp);
                ears[i]=Group(Head,"Ear",new(s*.176f,.155f,-.03f));
                Fur(ears[i],"Outer",new(0,.091f,0),new(.21f,.283f,.105f),coat);
                Fur(ears[i],"Ear tip",new(0,.223f,0),new(.148f,.132f,.1f),coat,45);
                Fur(ears[i],"Inner",new(0,.113f,.052f),new(.121f,.192f,.038f),art.Coral);
                Fur(ears[i],"Inner tip",new(0,.2f,.052f),new(.09f,.09f,.038f),art.Coral,45);
                ears[i].localRotation=Quaternion.Euler(0,0,-s*17);
            }
            Fur(Head,"Nose",new(0,-.029f,.339f),new(.13f,.083f,.068f),art.Black);
            Fur(Head,"Glint",new(-.025f,-.016f,.374f),new(.039f,.013f,.006f),art.Wool);
            tongue=Group(Head,"Pant",new(0,-.16f,.295f));
            Fur(tongue,"Tongue",new(0,-.039f,.01f),new(.091f,.103f,.035f),art.Coral);
            Jaw=Group(Head,"Carry",new(0,-.164f,.302f));
            tail=Group(body,"Tail",new(0,.03f,-.395f));
            Fur(tail,"Wag",new(0,.078f,-.135f),new(.115f,.117f,.282f),coat,0,30f);
            Fur(tail,"Tip",new(0,.158f,-.277f),new(.122f,.126f,.121f),art.Cream,0,30f);
            for(int i=0;i<4;i++)
            {
                paws[i]=Group(Root,"Paw",new((i%2==0 ? -1:1)*.146f,.284f,i<2 ? .262f:-.299f));
                Fur(paws[i],"Leg",new(0,-.098f,0),new(.149f,.211f,.163f),coat);
                Fur(paws[i],"Sock",new(0,-.223f,.024f),new(.15f,.122f,.207f),art.Cream);
            }
        }

        internal void Animate(float speed,bool seated,bool nosing,bool excited,bool carrying,bool senior)
        {
            float t=Time.time;
            float moving=Mathf.Clamp01(speed*.66f);
            sit=Mathf.MoveTowards(sit,seated ? 1:0,4.5f*Time.deltaTime);
            step+=Mathf.Min(26,speed*5.75f)*Time.deltaTime;
            float bob=.031f*moving*Mathf.Abs(Mathf.Cos(step))+.006f*Mathf.Sin(3.2f*t);
            body.localPosition=new(0,.376f+bob-.076f*sit,0);
            body.localRotation=Quaternion.Euler(-14*sit+(nosing ? 16:0),0,0);
            for(int i=0;i<4;i++)
            {
                float leg=Mathf.Sin(step+(i==0 || i==3 ? 0:Mathf.PI));
                paws[i].localRotation=Quaternion.Euler(leg*35*moving+(i<2 ? -5:61)*sit,0,0);
                var pos=paws[i].localPosition;
                pos.y=.284f+moving*Mathf.Max(0,Mathf.Cos(step+(i==0 || i==3 ? 0:Mathf.PI)))*.046f-
                    (i<2 ? 0:.103f)*sit;
                paws[i].localPosition=pos;
            }
            Head.localRotation=Quaternion.Euler(nosing ? 41+6*Mathf.Sin(17*t) : carrying ? -4 :
                8*sit-10+moving*4*Mathf.Cos(step),nosing ? 15*Mathf.Sin(9*t) : 0,sit*13*Mathf.Cos(t*2));
            tail.localRotation=Quaternion.Euler(0,(excited ? 51:26)*Mathf.Sin(t*(excited ? 23:10)),0);
            for(int i=0;i<2;i++)
            {
                ears[i].localRotation=Quaternion.Euler(-moving*15,0,(1-2*i)*(17+9*moving*Mathf.Sin(step)));
                eyes[i].localScale=new(1,Mathf.Repeat(t,3.7f)<.1f ? .13f:1,1);
            }
            tongue.gameObject.SetActive(!carrying);
            tongue.localScale=new(1,.91f+.19f*Mathf.Sin(t*13),1);
            if (badge.activeSelf!=senior) badge.SetActive(senior);
        }

        internal static Transform Satchel(Transform parent,MallArt art)
        {
            var handle=Group(parent,"Lost handbag",Vector3.zero);
            for(int i=-1;i<=1;i+=2)
            {
                Block(handle,"Handle",new(i*.073f,-.062f,0),new(.024f,.124f,.026f),art.Walnut);
                Block(handle,"Tab",new(i*.073f,-.139f,-.069f),new(.027f,.07f,.022f),art.BannerGold);
            }
            Block(handle,"Loop",Vector3.zero,new(.168f,.024f,.026f),art.Walnut);
            art.Beveled(handle,"Bag",new(0,-.201f,0),new(.34f,.192f,.136f),art.Coral);
            art.Beveled(handle,"Flap",new(0,-.151f,0),new(.352f,.112f,.162f),art.BannerPurple);
            Block(handle,"Catch",new(0,-.2f,-.087f),new(.069f,.063f,.019f),art.BannerGold);
            Block(handle,"Catch",new(0,-.2f,.087f),new(.069f,.063f,.019f),art.BannerGold);
            art.BatchFixtures(handle);
            return handle;
        }

        internal static void Treat(Transform parent,MallArt art,Vector3 at,int style)
        {
            var bag=Group(parent,"Biscuit bites",at);
            var trim=style%3==0 ? art.Coral : style%3==1 ? art.Teal : art.BannerPurple;
            art.Beveled(bag,"Kibble",new(0,.119f,0),new(.189f,.251f,.149f),trim,true);
            Block(bag,"Zip top",new(0,.25f,0),new(.184f,.022f,.049f),art.BannerGold);
            var mark=Group(bag,"Bone",new(0,.112f,-.075f));
            mark.localRotation=Quaternion.Euler(0,0,25);
            Block(mark,"Label",Vector3.zero,new(.108f,.035f,.014f),art.Cream);
            for(int j=0;j<4;j++) Block(mark,"Pip",new(j<2?-.049f:.049f,j%2==0?.018f:-.018f,0),
                new(.035f,.034f,.016f),art.Cream);
        }

        internal static void Display(Transform parent,MallArt art)
        {
            var bed=Group(parent,"Meet Biscuit",new(0,1.06f,.03f));
            var stand=bed.gameObject.AddComponent<BoxCollider>();
            bed.gameObject.layer=2;
            stand.isTrigger=true;
            stand.center=new(0,.395f,0);
            stand.size=new(1.88f,1.03f,1.48f);
            var display=bed.gameObject.AddComponent<BiscuitStand>();
            art.Beveled(bed,"Pet bed",new(0,.068f,0),new(1.46f,.155f,1.15f),art.Teal);
            art.Beveled(bed,"Cushion",new(0,.145f,0),new(1.38f,.117f,1.06f),art.Mint);
            var pup=new BiscuitArt(bed,art,true);
            pup.Root.localPosition=new(.125f,.204f,.116f);
            pup.Root.localRotation=Quaternion.Euler(0,205,0);
            pup.Root.localScale=Vector3.one*.754f;
            Block(bed,"Nameplate",new(0,.193f,-.613f),new(1.15f,.246f,.076f),art.Navy);
            display.Model=pup.Root;
            display.Plate=art.Lettering(bed,"BISCUIT",new(0,.194f,-.655f),.042f,art.Cream.color);
            MallOffice.Fit(display.Plate,.97f,.151f);
            var toy=display.ChewToy=Group(bed,"Biscuit's bone",new(.048f,.31f,-.1f),-16);
            art.Beveled(toy,"Chew",Vector3.zero,new(.64f,.14f,.127f),art.Cream);
            for (int i=0;i<4;i++)
                art.Beveled(toy,"Knuckle",new(i<2?-.313f:.313f,0,i%2==0?-.084f:.084f),Vector3.one*.216f,art.Cream);
            toy.gameObject.SetActive(false);
            for (int i=0;i<3;i++) Treat(bed,art,new(-.82f,0,-.35f+i*.34f),i);
        }

        internal static Transform Whistle(Transform view,MallArt art,out Renderer lamp)
        {
            var tool=Group(view,"Biscuit's whistle",new(.181f,-.164f,.49f),-16f);
            tool.localScale=Vector3.one*.77f;
            tool.localRotation*=Quaternion.Euler(14,0,-11);
            Grip(tool,art);
            art.Beveled(tool,"Handle",new(.011f,-.044f,-.021f),new(.063f,.113f,.059f),art.Ink);
            Block(tool,"Brass band",new(.011f,-.026f,-.021f),new(.066f,.012f,.062f),art.BannerGold);
            art.Beveled(tool,"Enamel body",new(0,.045f,.018f),new(.148f,.101f,.19f),art.Teal);
            art.Beveled(tool,"Lip",new(0,.065f,.152f),new(.108f,.052f,.098f),art.Bronze);
            Block(tool,"Slot",new(0,.094f,.092f),new(.075f,.008f,.029f),art.Navy);
            Dial(tool,new(0,.058f,-.055f),.167f,.063f,art.BannerGold);
            Dial(tool,new(0,.058f,-.089f),.146f,.011f,art.Navy);
            lamp=Dial(tool,new(0,.04f,-.097f),.055f,.008f,art.Mint).GetComponent<Renderer>();
            for (int i=0;i<4;i++)
            {
                float a=(i-1.5f)*.72f;
                Dial(tool,new(.046f*Mathf.Sin(a),.047f+.046f*Mathf.Cos(a),-.097f),.023f,.008f,art.Cream);
            }
            return tool;
        }
    }
}

using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // A compact scanner in the shop and a larger bank of lockers on the platform.
    internal sealed class ParcelDesk : MonoBehaviour
    {
        internal Vector3 Approach => transform.TransformPoint(0,-1.51f,-1.72f);

        internal static Transform Box(Transform parent,MallArt art,Vector3 at,float size,int variant)
        {
            var root=Group(parent,"Priority parcel",at);
            root.localScale=Vector3.one*size;
            var wrap=(variant%4) switch { 1=>art.Mint, 2=>art.Cream, 3=>art.Coral, _=>art.Bronze };
            Block(root,"Carton",Vector3.zero,new(1,.79f,.86f),wrap);
            Block(root,"Stripe",new(.19f,0,0),new(.15f,.80f,.87f),art.Navy);
            Block(root,"Seal",new(0,.12f,0),new(1.01f,.08f,.88f),art.Mustard);
            Block(root,"Waybill",new(-.228f,-.116f,-.446f),new(.34f,.228f,.012f),art.Plaster);
            for(int i=0;i<4;i++)
                Block(root,"Code",new(-.324f+i*.06f,-.12f,-.456f),new(i==1?.043f:.022f,.134f,.012f),art.Ink);
            return root;
        }

        private static ParcelDesk Scanner(Transform parent,MallArt art)
        {
            var panel=Group(parent,"Zip Post scanner",new(0,1.51f,-.4f));
            var desk=panel.gameObject.AddComponent<ParcelDesk>();
            var hit=panel.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger=true;
            hit.size=new(1.87f,1.17f,.68f);
            Block(panel,"Stand",new(0,-.29f,0),new(.31f,.39f,.11f),art.Navy);
            art.Beveled(panel,"Scanner",Vector3.zero,new(1.45f,.65f,.157f),art.Navy);
            Block(panel,"Lip",new(0,.284f,-.078f),new(1.31f,.026f,.021f),art.Mustard);
            var title=art.Lettering(panel,"ZIP POST",new(0,.114f,-.094f),.036f,art.Cream.color);
            MallOffice.Fit(title,1.25f,.194f);
            var prompt=art.Lettering(panel,"PICK UP",new(0,-.138f,-.094f),.032f,art.Mint.color);
            MallOffice.Fit(prompt,1.14f,.139f);
            return desk;
        }

        internal static ParcelDesk Counter(Transform island,MallArt art)
        {
            for(int i=0;i<3;i++)
            {
                Box(island,art,new((i-1)*.55f,1.253f,.31f),.5f,i);
                if(i!=1) Box(island,art,new((i-1)*.55f,1.621f,.32f),.407f,i+2);
            }
            return Scanner(island,art);
        }

        internal static ParcelDesk Platform(Transform arrivals,MallArt art)
        {
            // Tuck the desk past the last bench, angled toward the passenger lane.
            var root=Group(arrivals,"Zip Post freight",new(-5.36f,0,-10.35f),-50);
            Block(root,"Sorting zone",new(0,.018f,-.75f),new(5.7f,.031f,5.93f),art.Navy);
            Block(root,"Lockers",new(0,1.48f,1.53f),new(5.41f,2.96f,1.1f),art.Ink,true);
            for (int i=0;i<6;i++)
            for (int j=0;j<4;j++)
            {
                float x=(i-2.5f)*.88f,y=.44f+j*.688f;
                bool express=(i+j)%4==0;
                Block(root,"Locker",new(x,y,.96f),new(.846f,.644f,.068f),express ? art.Coral:art.Bronze);
                Block(root,"Handle",new(x+.297f,y,.906f),new(.128f,.07f,.055f),art.Navy);
                Block(root,"Label",new(x-.229f,y+.182f,.92f),new(.24f,.086f,.027f),art.Cream);
            }
            Block(root,"Sign",new(0,3.312f,1.45f),new(5.47f,.752f,1.3f),art.Navy);
            var label=art.Lettering(root,"ZIP POST   /   EXPRESS",new(0,3.307f,.776f),.089f,art.Cream.color);
            MallOffice.Fit(label,5.01f,.457f);
            Block(root,"Cabinet",new(0,.52f,.08f),new(2.05f,1.04f,1.71f),art.Coral,true);
            Block(root,"Trim",new(0,.68f,-.79f),new(2.06f,.098f,.053f),art.Cream);
            for (int i=-1;i<=1;i+=2)
            {
                Block(root,"Trolley",new(i*1.83f,.21f,-.1f),new(1.32f,.42f,1.43f),art.Ink,true);
                for(int n=0;n<3;n++)
                    Box(root,art,new(i*1.83f,.786f+.717f*n,-.1f),.899f,i+1+n);
            }
            var counter=Counter(root,art);
            art.BatchFixtures(root,releaseWithScope:true);
            return counter;
        }
    }
}

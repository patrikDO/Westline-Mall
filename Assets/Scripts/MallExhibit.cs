using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // Viewing pads are outside the collision footprint of each moving exhibit.
    internal sealed class MallExhibit : MonoBehaviour
    {
        private Transform turntable;
        private Transform[] cars;
        private int style;
        internal Vector3 View(int side) => transform.TransformPoint(new Vector3((side % 3 - 1) * 1.5f, 0, -5.3f));
        internal Vector3 Focus => transform.position + Vector3.up * 1.45f;

        internal static MallExhibit Build(Transform room, MallArt art, Vector3 location, int style)
        {
            string title = style switch
            {
                0 => "STAR WHEEL", 1 => "MOON BOUNCE", 2 => "ORBIT RACERS",
                3 => "SKY LAB", 4 => "CITY OF TOMORROW", _ => "ROBOTICS"
            };
            var root = Group(room,title,location,Mathf.Atan2(location.x,location.z)*Mathf.Rad2Deg);
            var exhibit = root.gameObject.AddComponent<MallExhibit>();
            exhibit.style = style;
            var frame = Group(root, "Pavilion", Vector3.zero);
            var accent = style % 3 == 0 ? art.Coral : style % 3 == 1 ? art.Teal : art.Mustard;
            Block(frame,"Border",new(0,.012f,0),new(10,.024f,9),accent);
            Block(frame,"Deck",new(0,.034f,0),new(9.64f,.022f,8.64f),style < 3 ? art.Navy : art.Carpet);
            Block(frame,"Backdrop",new(0,2.25f,3.9f),new(9.7f,4.5f,.26f),art.Ink,true);
            Block(frame,"Light box",new(0,4.07f,-3.32f),new(9.28f,.82f,.16f),art.Ink);
            Block(frame,"Light bar",new(0,3.65f,-3.34f),new(9.04f,.047f,.113f),accent);
            MallOffice.Fit(art.Lettering(frame,title,new(0,4.07f,-3.414f),.112f,art.Cream.color),7.8f,.50f);
            for(int s=-1;s<=1;s+=2)
            {
                Block(frame,"Portal",new(4.62f*s,2.22f,.2f),new(.28f,4.44f,7.32f),accent,true);
                Block(frame,"Light ribbon",new(4.62f*s,2.22f,-3.48f),new(.131f,4.21f,.08f),art.Lamp);
                Block(frame,"Wall stripe",new(3.81f*s,1.58f,3.714f),new(.39f,3.13f,.094f),art.Teal);
                Block(frame,"Panel light",new(3.38f*s,1.58f,3.714f),new(.06f,3.13f,.092f),art.Lamp);
                Block(frame,"Information desk",new(3.6f*s,.55f,-2.8f),new(1.43f,1.1f,.86f),art.Ink,true);
                Block(frame,"Desk edge",new(3.6f*s,1.11f,-2.8f),new(1.52f,.095f,.92f),accent);
                Block(frame,"Touch screen",new(3.6f*s,1.32f,-2.9f),new(.74f,.48f,.08f),art.Teal)
                    .transform.localRotation=Quaternion.Euler(21f,0,0);
            }
            Block(frame,"Entry strip",new(0,.064f,-4.16f),new(8.8f,.021f,.19f),art.Lamp);
            var spinner = exhibit.turntable = Group(root,"Animated display",new(0,.39f,0));
            Shape(PrimitiveType.Cylinder,frame,"Plinth",new(0,.206f,0),new(6.36f,.207f,6.36f),art.Ink,true);
            Shape(PrimitiveType.Cylinder,spinner,"Ring",new(0,.058f,0),new(6.21f,.062f,6.21f),accent);
            Shape(PrimitiveType.Cylinder,spinner,"Inner ring",new(0,.124f,0),new(5.79f,.025f,5.79f),art.Cream);
            if(style == 0)
            {
                Block(frame,"Bearing",new(0,1.48f,.42f),new(.38f,2.96f,.51f),art.Mustard,true);
                var wheel = exhibit.turntable = Group(root,"Wheel",new(0,2.83f,-.38f));
                exhibit.cars = new Transform[8];
                for(int i=0;i<8;i++)
                {
                    var spoke=Group(wheel,"Spoke",Vector3.zero);
                    spoke.localRotation=Quaternion.Euler(0,0,45f*i);
                    Block(spoke,"Strut",new(0,.911f,0),new(.112f,1.82f,.152f),art.Teal);
                    Block(spoke,"Rim",new(-.636f,1.54f,0),new(1.41f,.11f,.16f),art.Mustard)
                        .transform.localRotation=Quaternion.Euler(0,0,22.5f);
                    var car=exhibit.cars[i]=Group(spoke,"Gondola",new(0,1.81f,-.34f));
                    Block(car,"Cabin",new(0,-.176f,0),new(.91f,.55f,.58f),art.Packaging[i%art.Packaging.Length]);
                    Block(car,"Windscreen",new(0,.034f,-.287f),new(.70f,.21f,.052f),art.Mint);
                    Block(car,"Lamp",new(0,-.23f,-.302f),new(.19f,.081f,.045f),art.Lamp);
                }
                Shape(PrimitiveType.Sphere,wheel,"Hub",new(0,0,-.21f),new(.78f,.78f,.44f),art.Mustard);
            }
            else if(style==1 || style==2)
            {
                exhibit.cars = new Transform[6];
                for(int i=0;i<6;i++)
                {
                    var lane=Group(spinner,"Lane",Vector3.zero,60*i);
                    var pod=exhibit.cars[i]=Group(lane,"Pod",new(0,.26f,2.11f),90);
                    var paint=art.Packaging[i%art.Packaging.Length];
                    if(style==1)
                    {
                        Shape(PrimitiveType.Cylinder,lane,"Guide",new(0,1.7f,2.11f),new(.084f,1.6f,.084f),art.Mustard);
                        Shape(PrimitiveType.Sphere,pod,"Bouncer",Vector3.zero,new(.97f,.96f,.97f),paint);
                        Shape(PrimitiveType.Cylinder,pod,"Ring",Vector3.zero,new(1.43f,.073f,1.43f),art.Mint);
                    }
                    else
                    {
                        art.Beveled(pod,"Kart",new(0,.22f,0),new(.79f,.39f,1.37f),paint);
                        art.Beveled(pod,"Seat",new(0,.45f,-.09f),new(.53f,.22f,.54f),art.Ink);
                        for(int side=-1;side<=1;side+=2)
                        for(int end=-1;end<=1;end+=2)
                            Shape(PrimitiveType.Cylinder,pod,"Wheel",new(.4f*side,.16f,.44f*end),new(.29f,.077f,.29f),art.Black)
                                .transform.localRotation=Quaternion.Euler(0,0,90);
                    }
                }
                Shape(PrimitiveType.Cylinder,spinner,"Hub",new(0,1.42f,0),new(.55f,1.42f,.55f),art.Teal);
                Shape(PrimitiveType.Sphere,spinner,"Globe",new(0,2.88f,0),new(1.42f,1.42f,1.42f),art.Mustard);
            }
            else if(style==3)
            {
                var ship = Group(spinner,"Air taxi",new(0,1.72f,0));
                Shape(PrimitiveType.Sphere,ship,"Cabin",Vector3.zero,new(1.84f,1.31f,3.37f),art.Coral);
                Shape(PrimitiveType.Sphere,ship,"Canopy",new(0,.35f,.28f),new(1.58f,1.21f,2.20f),art.Navy);
                Block(ship,"Wing",new(0,-.02f,-.31f),new(5.06f,.175f,.76f),art.Cream);
                for(int i=-1;i<=1;i+=2)
                {
                    Shape(PrimitiveType.Cylinder,ship,"Duct",new(i*2.14f,.14f,-.29f),new(1.22f,.23f,1.22f),art.Teal);
                    Shape(PrimitiveType.Cylinder,ship,"Thrust",new(i*2.14f,-.088f,-.29f),new(.90f,.035f,.90f),art.Lamp);
                }
                Block(spinner,"Display stand",new(0,.78f,0),new(.28f,1.55f,.4f),art.Teal);
            }
            else if(style==4)
            {
                for(int x=-2;x<=2;x++)
                for(int z=-2;z<=2;z++)
                {
                    float h=.73f+(x*x+z*3+12)%6*.38f;
                    var pos=new Vector3(x*.72f,.15f,z*.72f);
                    Block(spinner,"Tower",pos+Vector3.up*h*.5f,new(.55f,h,.54f),x%2==0 ? art.Teal:art.Navy);
                    for(float floor=.26f;floor<h;floor+=.39f)
                        Block(spinner,"Windows",pos+Vector3.up*floor,new(.556f,.056f,.546f),art.Mint);
                }
            }
            else
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Block(spinner,"Leg",new(.55f*side,.63f,0),new(.67f,1.14f,.94f),art.Navy);
                    Block(spinner,"Arm",new(1.43f*side,1.88f,0),new(.56f,1.41f,.87f),art.Teal);
                    Block(spinner,"Hand",new(1.43f*side,1.17f,.21f),new(.58f,.44f,.92f),art.Mustard);
                }
                art.Beveled(spinner,"Body",new(0,1.79f,0),new(2.15f,1.59f,1.24f),art.Cream);
                art.Beveled(spinner,"Face",new(0,3.12f,.12f),new(1.88f,1.08f,1.31f),art.Teal);
                Block(spinner,"Glass",new(0,3.19f,.798f),new(1.49f,.44f,.083f),art.Black);
                for(int side=-1;side<=1;side+=2)
                    Block(spinner,"Eye",new(side*.34f,3.2f,.85f),new(.187f,.24f,.04f),art.Lamp);
            }
            art.BatchFixtures(frame,releaseWithScope:true);
            if (style>=3) art.BatchFixtures(spinner,releaseWithScope:true);
            return exhibit;
        }

        private void Update()
        {
            float t = Time.time;
            if (style == 0)
            {
                turntable.localRotation = Quaternion.Euler(0,0, t * 24f);
                foreach (var car in cars) car.rotation = transform.rotation;
            }
            else
            {
                turntable.localRotation = Quaternion.Euler(0,t * (style == 2 ? 42 : 15),0);
                if (style == 1)
                    for (int i=0;i<cars.Length;i++)
                        cars[i].localPosition = new(0,1.72f + Mathf.Sin(2.1f*t+i)*.92f,2.11f);
            }
        }
    }
}

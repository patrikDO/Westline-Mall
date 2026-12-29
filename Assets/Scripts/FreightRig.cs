using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // Cosmetic parts only. The parcel never blocks a walkway or an interaction.
    internal sealed class FreightRig
    {
        private readonly MallArt art;
        private readonly Transform mark, carton, stencil, spray, corners;
        private readonly Transform[] chips = new Transform[24];
        private readonly LineRenderer rim, countdown, flash, echo;
        private readonly LineRenderer[] arrows = new LineRenderer[8], lamps = new LineRenderer[5];
        private Transform miniature;
        private LineRenderer projector;
        private float burstTime, burstRadius;
        private static Color Tint(bool gold) => gold ? new Color(1,.66f,.065f) : new Color(.72f,.39f,1);

        internal FreightRig(Transform scene,MallArt art)
        {
            this.art = art;
            mark = Group(scene,"Freight destination",Vector3.zero);
            rim = LightRing(mark,art,1,.062f,Color.white);
            countdown = LightRing(mark,art,1,.09f,Color.white);
            corners = Group(mark,"Landing chevrons",Vector3.zero);
            for (int i=0;i<arrows.Length;i++)
            {
                var joint = Group(corners,"Guide",Vector3.zero, i*45);
                var arrow = arrows[i] = LightBar(joint,art,new(-.26f,0,0),new(0,0,-.26f),.085f,Color.white);
                arrow.positionCount = 3;
                arrow.SetPosition(2,new(.26f,0,0));
            }
            carton = Group(mark,"Incoming freight",Vector3.zero);
            var packet = ParcelDesk.Box(carton,art,Vector3.zero,1.85f,0);
            Block(packet,"Upper band",new(0,.353f,0),new(1.025f,.09f,.906f),art.Navy);
            Block(packet,"Lower band",new(0,-.356f,0),new(1.025f,.09f,.906f),art.Navy);
            Block(packet,"Tape",new(-.29f,0,0),new(.10f,.811f,.874f),art.Mustard);
            Block(packet,"Express",new(.024f,.123f,-.45f),new(.89f,.185f,.038f),art.Coral);
            var label = art.Lettering(packet,"FRAGILE",new(.024f,.123f,-.472f),.022f,art.Cream.color);
            MallOffice.Fit(label,.78f,.148f);
            for (int i=-1;i<=1;i+=2)
            {
                Block(packet,"Strap",new(i*.467f,0,0),new(.078f,.83f,.917f),art.Navy);
                Block(packet,"Latch",new(i*.467f,.02f,-.475f),new(.102f,.156f,.047f),art.Mustard);
                for(int j=0;j<3;j++)
                    Block(packet,"Slat",new(i*.505f,-.214f+.196f*j,0),new(.035f,.064f,.77f),art.Bronze);
                LightBar(carton,art,new(-.79f,i*.65f,-.85f),new(.79f,i*.65f,-.85f),.055f,Amber);
            }
            art.BatchFixtures(packet);
            stencil = Group(carton,"Gold corners",Vector3.zero);
            for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2)
                    Block(stencil,"Gilding",new(i*.827f,j*.635f,0),new(.305f,.308f,1.73f),art.Mustard);
            spray = Group(scene,"Packing peanuts",Vector3.zero);
            flash = LightRing(spray,art,1,.12f,Color.white);
            echo = LightRing(spray,art,1,.08f,Color.white);
            for (int i=0;i<chips.Length;i++)
            {
                bool chip= i%3==0;
                chips[i] = Group(spray,"Debris",Vector3.zero);
                Block(chips[i],chip ? "Cardboard" : "Foam",Vector3.zero,
                    chip ? new(.58f,.27f,.065f) : new(.25f,.132f,.14f),
                    chip ? art.Bronze : i%3==1 ? art.Mustard : art.Cream);
            }
            spray.gameObject.SetActive(false);
            Hide();
        }

        internal void Remote(Transform unit,bool gold,float charge,bool locked)
        {
            if (miniature == null)
            {
                miniature = ParcelDesk.Box(unit,art,new(0,.138f,0),.062f,0);
                Block(unit,"Freight gauge",new(0,.060f,-.055f),new(.142f,.028f,.018f),art.Navy);
                projector = LightRing(unit,art,.039f,.004f,Amber);
                projector.transform.localPosition = new(0,.097f,0);
                for(int i=0;i<lamps.Length;i++)
                {
                    float x = (i-2)*.026f;
                    lamps[i] = LightBar(unit,art,new(x-.006f,.060f,-.066f),new(x+.006f,.060f,-.066f),.009f,Amber);
                }
            }
            projector.startColor = projector.endColor = locked ? Aqua : Tint(gold);
            miniature.localRotation = Quaternion.Euler(0,Time.time*95,0);
            miniature.localPosition = new(0,.151f+.005f*Mathf.Sin(Time.time*4),0);
            miniature.localScale = Vector3.one * (locked ? .077f : .052f + .011f*charge);
            for (int i=0;i<lamps.Length;i++)
                lamps[i].startColor = lamps[i].endColor = locked ? Aqua :
                    charge*5 >= i+1 ? Tint(gold) : new Color(.21f,.29f,.34f);
        }

        private static void Circle(LineRenderer line,float r,float y)
        {
            line.transform.localPosition = Vector3.up*y;
            line.transform.localScale = Vector3.one * r;
        }

        internal void Show(Vector3 point,float radius,bool gold,float fall)
        {
            mark.gameObject.SetActive(true);
            mark.position = point;
            var tint = Tint(gold);
            bool incoming = fall >= 0;
            float inset = incoming ? Mathf.Lerp(radius,.48f,fall) : 1.06f + .13f*Mathf.Cos(Time.time*6);
            Circle(rim,radius,.075f);
            Circle(countdown,inset,.095f);
            rim.startColor = rim.endColor = tint;
            countdown.startColor = countdown.endColor = incoming ? Color.white : tint;
            corners.localRotation = Quaternion.Euler(0,Time.time*26,0);
            foreach (var arrow in arrows)
            {
                arrow.transform.localPosition = new(0,.12f,Mathf.Min(inset+.57f,radius));
                arrow.startColor = arrow.endColor = tint;
            }
            carton.gameObject.SetActive(incoming);
            if (!incoming) return;
            stencil.gameObject.SetActive(gold);
            float t = Mathf.Clamp01((fall-.12f)/.88f);
            carton.localPosition = Vector3.up * Mathf.Lerp(4.24f,.73f,t*t);
            carton.localScale = Vector3.one * Mathf.SmoothStep(.08f,1,fall*5f);
            carton.localRotation = Quaternion.Euler(0,-14+Mathf.Sin(fall*5)*6,10*(1-fall));
        }

        internal void Face(Vector3 direction)
        {
            direction.y = 0;
            mark.rotation = direction.sqrMagnitude > .001f ? Quaternion.LookRotation(direction) : Quaternion.identity;
        }

        internal void Hide() => mark.gameObject.SetActive(false);

        internal void Burst(Vector3 spot,float radius,bool gold)
        {
            burstRadius = radius;
            burstTime = Time.time;
            spray.position = spot;
            spray.gameObject.SetActive(true);
            flash.startColor = flash.endColor = Tint(gold);
        }

        internal void AnimateBurst()
        {
            if (!spray.gameObject.activeSelf) return;
            float age = (Time.time-burstTime)/.69f;
            if (age >= 1) { spray.gameObject.SetActive(false); return; }
            float t = 1-(1-age)*(1-age);
            Circle(flash,Mathf.Lerp(.7f,burstRadius,t),.16f);
            Circle(echo,Mathf.Lerp(.35f,burstRadius*.91f,t),.31f);
            flash.widthMultiplier = .26f * (1-age);
            echo.widthMultiplier = .13f * (1-age);
            for (int i=0;i<chips.Length;i++)
            {
                float angle = i*137.5f;
                var radial = Quaternion.Euler(0,angle,0)*Vector3.forward;
                float hop = .54f + (3.1f + i%5*.98f)*age - 8.1f*age*age;
                chips[i].localPosition = radial*(.6f + t*burstRadius*(.22f+i%4*.19f)) +
                    Vector3.up * Mathf.Max(.12f,hop);
                chips[i].localRotation = Quaternion.Euler(age*460,angle,age*690);
                chips[i].localScale = Vector3.one*Mathf.Clamp01(3.1f*(1-age));
            }
        }
    }
}

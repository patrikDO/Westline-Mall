using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // One reusable pop-up stage. The flight clock belongs to the simulation.
    internal sealed class SaucerStage
    {
        private readonly MallArt a;
        private readonly System.Collections.Generic.List<GameObject> moved=new();
        private readonly Transform comet;
        private readonly Transform root,target,orb;
        private readonly Transform[] ships=new Transform[4], lamps=new Transform[4], crowns=new Transform[4],
            shields=new Transform[4], flares=new Transform[4];
        private readonly Renderer[] lights=new Renderer[4];
        private readonly float[] flash={-10,-10,-10,-10};
        private readonly bool[] burst=new bool[4];
        private readonly LineRenderer track,returnBeam;
        private float returnAt=-1;

        private Transform Oval(Transform parent,Vector3 p,Vector3 size,Material m) =>
            Shape(PrimitiveType.Sphere,parent,"Bubble",p,size,m).transform;

        internal SaucerStage(Transform parent,MallArt art)
        {
            a=art;
            root=Group(parent,"UFO Clearance",Vector3.zero);
            var set=Group(root,"Midnight at Westline",Vector3.zero);
            // The expo transforms into a backlit arcade booth, then folds away after the shift.
            Block(set,"Velvet canopy",new(0,5.55f,5.6f),new(33,.12f,14.4f),a.Navy);
            Block(set,"Dance floor",new(0,.027f,7.53f),new(32,.02f,9.3f),a.Navy);
            for(int i=0;i<19;i++)
            {
                var x=(i-9)*1.54f;
                Block(set,"Track",new(x,.052f,7.38f),new(.033f,.012f,8.99f),a.BannerPurple);
                for(int j=0;j<6;j++)
                {
                    float z=1.6f*j+1.56f;
                    float size=(j+i*7)%4==0?.067f:.036f;
                    Block(set,"Twinkle",new(x+Mathf.Sin(j*5+i),5.473f,z+Mathf.Cos(i+j*8)),new(size,.016f,size),a.Lamp);
                }
            }
            for(int i=0;i<7;i++)
                Block(set,"Stripe",new(0,.056f,3.15f+i*1.34f),new(32,.016f,.034f),i%3==0?a.Teal:a.BannerPurple);
            for(int side=-1;side<=1;side+=2)
            {
                var wing=Group(set,"Portal",new(side*10.15f,0,7.81f),-side*24);
                Block(wing,"Wing",new(0,2.77f,0),new(.2f,5.53f,9.25f),a.Navy);
                for(int i=0;i<5;i++)
                {
                    Block(wing,"Tower",new(-side*.119f,2.77f,i*1.84f-3.71f),new(.19f,5.53f,.36f),a.BannerPurple);
                    Block(wing,"Dashed light",new(-side*.241f,2.77f,i*1.84f-3.71f),new(.03f,1.07f+i*.58f,.095f),a.BannerIce);
                }
            }
            void LightAt(Vector3 position,Color color,float power)
            {
                var lamp=Group(root,"Studio lamp",position).gameObject.AddComponent<Light>();
                lamp.type=LightType.Point;
                lamp.renderMode=LightRenderMode.ForcePixel;
                lamp.shadows=LightShadows.None;
                lamp.color=color;
                lamp.intensity=power;
                lamp.range=13f;
            }
            LightAt(new(-3.8f,3.84f,4.4f),new(.62f,.84f,1f),2.02f);
            LightAt(new(4.1f,4.04f,4.6f),new(1,.81f,.72f),2.17f);
            comet=Group(root,"Comet",Vector3.zero);
            Oval(comet,Vector3.zero,Vector3.one*.16f,a.Lamp);
            for(int k=1;k<7;k++)
                Block(comet,"Tail",new(k*.22f,k*.077f,0),new(.13f,.075f-.009f*k,.04f),a.BannerIce);
            a.BatchFixtures(comet);
            Block(set,"Midnight sky",new(0,4.52f,11.9f),new(32,9,.12f),a.Navy);
            Block(set,"Twilight",new(0,.92f,11.79f),new(32,1.8f,.045f),a.BannerPurple);
            for(int i=0;i<36;i++)
            {
                float x=-14f+.82f*i, h=.48f+Mathf.Abs(Mathf.Sin(i*8.83f))*.88f;
                Block(set,"Skyline",new(x,h*.5f,11.65f),new(.85f,h,.18f),a.Black);
                if(i%3==0) Block(set,"Chimney",new(x,h+.2f,11.64f),new(.13f,.64f,.16f),a.Black);
                for(int j=0;j<3;j++)
                    if((i+j)%4!=0) Block(set,"Window",new(x+(j-1)*.18f,h-.21f,11.54f),new(.073f,.16f,.021f),
                        i%4==0 ? a.Lamp:a.BannerIce);
            }
            for(int i=0;i<114;i++)
            {
                float x=-14+Mathf.Repeat(i*17.8f,28), y=2+Mathf.Repeat(i*4.145f,5.4f);
                var star=Group(set,"Star",new(x,y,11.76f));
                float s=i%5==0 ? .074f:.033f;
                Block(star,"Star",Vector3.zero,new(s,s,.02f),a.Lamp);
                if(i%5!=0) continue;
                Block(star,"Shine",Vector3.zero,new(s*3,s*.51f,.02f),a.Lamp);
                Block(star,"Shine",Vector3.zero,new(s*.51f,s*4,.02f),a.Lamp);
            }
            var moon=Group(set,"Planet Marzipan",new(-7.71f,4.26f,11.17f));
            moon.localScale=Vector3.one*.88f;
            Oval(moon,Vector3.zero,new(2.36f,2.36f,.82f),a.Coral);
            var rings=Dial(moon,new(0,0,-.03f),4.36f,.055f,a.Bronze,0);
            rings.localRotation=Quaternion.Euler(-13,0,17);
            Oval(moon,new(-.35f,.36f,-.34f),new(.66f,.66f,.15f),a.Mustard);
            Oval(moon,new(.49f,.52f,-.29f),new(.26f,.26f,.15f),a.Mustard);
            for(int s=-1;s<=1;s+=2)
            {
                Rail(set,new(s*5.73f,0,0),new(.18f,1,5.82f));
                Rail(set,new(0,0,s*2.78f),new(11.52f,1,.18f));
                for(int j=0;j<8;j++)
                {
                    Block(set,"Runway",new(s*5.49f,.026f,j*.61f-2.15f),new(.16f,.024f,.35f),a.BannerGold);
                    Block(set,"Runway",new(s*5.19f,.026f,j*.61f-2.15f),new(.19f,.024f,.085f),a.Cream);
                }
            }
            Block(set,"Launch pad",new(0,.006f,0),new(11.45f,.012f,5.56f),a.Navy);
            for(int i=-5;i<=5;i++)
                Block(set,"Grid",new(i,.016f,0),new(.021f,.006f,5.55f),a.Teal);
            for(int i=-2;i<=2;i++)
                Block(set,"Grid",new(0,.016f,i),new(11.52f,.006f,.02f),a.Teal);
            a.BatchFixtures(set);
            for(int i=0;i<4;i++) Build(i);

            target=Group(root,"Drop zone",Vector3.zero);
            for(int i=0;i<22;i++)
            {
                var p=Group(target,"Reticle",Vector3.zero,i*360f/22);
                Block(p,"Alert",new(0,0,1),new(.21f,.014f,.061f),a.Coral);
                Block(p,"Glint",new(0,0,.94f),new(.19f,.019f,.015f),a.Lamp);
            }
            a.BatchFixtures(target);
            orb=Group(root,"Hostile parcel",Vector3.zero);
            Oval(orb,Vector3.zero,Vector3.one*.51f,a.Coral);
            Dial(orb,Vector3.zero,.71f,.086f,a.Lamp,0);
            Dial(orb,Vector3.zero,.67f,.048f,a.BannerGold,90);
            track=LightBar(root,a,Vector3.zero,Vector3.up,.044f,new(1,.26f,.24f));
            returnBeam=LightBar(root,a,Vector3.zero,Vector3.up,.095f,Aqua);
        }

        private void Rail(Transform set,Vector3 p,Vector3 size)
        {
            var edge=Group(set,"Safety rail",p);
            var collider=edge.gameObject.AddComponent<BoxCollider>();
            collider.size=new(size.x,9,size.z);
            collider.center=Vector3.up*4.5f;
            Block(edge,"Rail",new(0,.082f,0),new(size.x,.164f,size.z),a.Black);
            Block(edge,"Edge",new(0,.178f,0),new(size.x,.032f,size.z),a.BannerIce);
        }

        private void Build(int id)
        {
            var ship=ships[id]=Group(root,"Flying saucer "+id,Vector3.zero);
            var hull=Group(ship,"Hull",Vector3.zero);
            Material color=id switch {0=>a.Coral,1=>a.BannerPurple,2=>a.Teal,_=>a.Bronze};
            Dial(hull,new(0,-.34f,0),.79f,.2f,a.Ink,0);
            Dial(hull,new(0,-.465f,0),.55f,.069f,a.BannerIce,0);
            Oval(hull,new(0,-.14f,0),new(1.92f,.56f,1.92f),color);
            Dial(hull,new(0,-.104f,0),1.97f,.156f,a.Black,0);
            Dial(hull,new(0,-.013f,0),1.92f,.033f,a.Bronze,0);
            Dial(hull,new(0,.108f,0),1.16f,.113f,a.Ink,0);
            var head=Group(hull,"Little green manager",new(0,.426f,0));
            Oval(head,Vector3.zero,new(.88f,.76f,.72f),a.Mint);
            Oval(head,new(0,-.11f,-.284f),new(.187f,.1f,.115f),a.Navy);
            for(int s=-1;s<=1;s+=2)
            {
                Oval(head,new(s*.182f,.054f,-.308f),new(.189f,.246f,.095f),a.Black);
                Oval(head,new(s*.182f-.021f,.096f,-.354f),new(.062f,.063f,.033f),a.Cream);
                Oval(head,new(s*.28f,-.077f,-.265f),new(.117f,.06f,.045f),a.Coral);
                var aerial=Group(head,"Aerial",new(s*.216f,.239f,0));
                aerial.localRotation=Quaternion.Euler(0,0,-s*26);
                Block(aerial,"Stem",new(0,.105f,0),new(.039f,.24f,.037f),a.Teal);
                Oval(aerial,new(0,.23f,0),Vector3.one*.129f,a.Lamp);
                Oval(hull,new(s*.338f,.182f,-.361f),new(.224f,.14f,.176f),a.Mint);
            }
            a.BatchFixtures(hull);
            var carousel=lamps[id]=Group(ship,"Port lights",Vector3.zero);
            for(int j=0;j<12;j++)
            {
                var bar=Group(carousel,"Window",Vector3.zero,30*j);
                Block(bar,"Lamp",new(0,-.097f,.986f),new(.178f,.072f,.032f),j%2==0?a.BannerIce:a.Lamp);
            }
            a.BatchFixtures(carousel);
            lights[id]=Oval(ship,new(0,-.488f,0),new(.39f,.166f,.39f),a.BannerIce).GetComponent<Renderer>();
            var crown=crowns[id]=Group(ship,"Crown",new(0,.823f,0));
            Dial(crown,Vector3.zero,.5f,.118f,a.BannerGold,0);
            for(int j=0;j<6;j++)
            {
                var bar=Group(crown,"Finial",Vector3.zero,60*j);
                Block(bar,"Gold",new(0,.105f,-.184f),new(.092f,.17f,.075f),a.BannerGold);
                Oval(bar,new(0,.181f,-.184f),Vector3.one*.084f,a.Coral);
            }
            a.BatchFixtures(crown);
            var shield=shields[id]=Group(ship,"Escorts",new(0,.15f,0));
            for(int k=0;k<16;k++)
            {
                var bar=Group(shield,"Field",Vector3.zero);
                bar.localRotation=Quaternion.Euler(0,0,22.5f*k);
                Block(bar,"Shield",new(0,1.16f,0),new(.32f,.053f,.062f),a.BannerIce);
            }
            a.BatchFixtures(shield);
            flares[id]=Group(root,"Confetti",Vector3.zero);
            for(int k=0;k<12;k++)
            {
                var bar=Group(flares[id],"Spark",Vector3.zero);
                bar.localRotation=Quaternion.Euler(0,0,30*k);
                Block(bar,"Shred",new(0,k%2==0 ? .71f:1f,0),new(.065f,.22f,.06f),
                    k%3==0 ? a.Coral:k%2==0 ? a.BannerIce:a.Lamp);
            }
            a.BatchFixtures(flares[id]);
        }

        internal void Open(Transform hall)
        {
            foreach(Transform item in hall.parent)
                if(item.name=="Rubber plant" && item.gameObject.activeSelf && item.localPosition.sqrMagnitude<40)
                {
                    moved.Add(item.gameObject);
                    item.gameObject.SetActive(false);
                }
            root.SetPositionAndRotation(hall.position,hall.rotation);
            root.gameObject.SetActive(true);
            returnAt=-1;
            for(int i=0;i<4;i++) flash[i]=-10;
        }

        internal void Close()
        {
            foreach(var plant in moved) if(plant!=null) plant.SetActive(true);
            moved.Clear();
            root.gameObject.SetActive(false);
        }
        internal void Spark(int i,Vector3 pos,bool destroyed)
        {
            flash[i]=Time.time;
            burst[i]=destroyed;
            flares[i].localPosition=pos+Vector3.back*.46f;
        }

        internal void Place(int i,bool show,Vector3 pos,bool boss,bool shield,bool charging,float time)
        {
            var ship=ships[i];
            float age=Time.time-flash[i];
            bool popping=age<(burst[i] ? .45f:.14f);
            flares[i].gameObject.SetActive(popping);
            if(popping)
            {
                flares[i].localScale=Vector3.one*(burst[i] ? .45f+age*3.1f:.74f+age*2.1f);
                flares[i].localRotation=Quaternion.Euler(0,0,age*118);
            }
            ship.gameObject.SetActive(show);
            if(!show) return;
            ship.localPosition=pos;
            ship.localScale=Vector3.one*(boss?1.46f:1f);
            ship.localRotation=Quaternion.Euler(-6,Mathf.Atan2(pos.x,pos.z)*Mathf.Rad2Deg,
                Mathf.Sin(time*2+i)*6+(age<.13f ? 12:0));
            lamps[i].localRotation=Quaternion.Euler(0,time*64,0);
            crowns[i].gameObject.SetActive(boss);
            shields[i].gameObject.SetActive(shield);
            shields[i].localRotation=Quaternion.Euler(0,0,time*54);
            lights[i].sharedMaterial=charging ? a.Coral:a.BannerIce;
            lights[i].transform.localScale=Vector3.one*(charging?.59f:.23f);
        }

        internal void Reflect(Vector3 from,Vector3 to)
        {
            returnBeam.SetPosition(0,from);
            returnBeam.SetPosition(1,to);
            returnAt=Time.time;
        }

        internal void Mark(InvasionRun state,float radius,bool guarded)
        {
            float sweep=Mathf.Repeat(state.Flight*3.54f,32);
            comet.localPosition=new(14-sweep,6.36f-sweep*.13f,10.62f);
            bool aim=state.Locked && !state.Flying && state.Hull[state.Shooter]>0;
            var at=state.Target;
            target.gameObject.SetActive(aim || state.Flying);
            target.localPosition=new(at.x,.048f,at.z);
            target.localRotation=Quaternion.Euler(0,Time.time*36,0);
            target.localScale=Vector3.one*radius;
            track.enabled=aim || state.Flying;
            orb.gameObject.SetActive(state.Flying);
            if(aim || state.Flying)
            {
                var source=ships[state.Shooter].localPosition;
                if(state.Flying)
                {
                    source=Vector3.Lerp(state.Origin,at,1-state.Delay/MallPrototype.OrbTime);
                    orb.localPosition=source;
                    orb.localRotation=Quaternion.Euler(Time.time*204,0,Time.time*304);
                }
                track.SetPosition(0,source);
                track.SetPosition(1,Vector3.Lerp(source,at,.69f));
                track.startColor=track.endColor=guarded?Aqua:new Color(1f,.26f,.22f);
            }
            returnBeam.enabled=Time.time-returnAt<.21f;
        }
    }
}

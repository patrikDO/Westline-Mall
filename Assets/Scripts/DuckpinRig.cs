using System;
using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // World-space pieces are reused for every roll, including the preview banks.
    internal sealed class DuckpinRig
    {
        private readonly Transform deck, mascot, trim;
        private readonly Transform[] wheels = new Transform[4];
        private readonly LineRenderer[] paths = new LineRenderer[4], turns = new LineRenderer[4];
        private readonly LineRenderer[] wakes = new LineRenderer[2], charge = new LineRenderer[5];
        private readonly LineRenderer[] pops = new LineRenderer[5];
        private readonly float[] popUntil = new float[5];
        private readonly MallArt art;
        private int active, nextPop;
        private float kick;

        internal DuckpinRig(Transform mall, MallArt materials,Func<Transform,float,Transform> duck)
        {
            art = materials;
            var world = Group(mall,"Duckpin",Vector3.zero);
            deck = Group(world,"Royal roller",Vector3.zero);
            art.Beveled(deck,"Bumper",new(0,.19f,0),new(1.04f,.16f,1.37f),art.Ink);
            art.Beveled(deck,"Board",new(0,.26f,0),new(1.08f,.09f,1.43f),art.Coral);
            art.Beveled(deck,"Running stripe",new(0,.29f,0),new(1.10f,.025f,1.38f),art.Cream);
            for (int i=0;i<4;i++)
            {
                int side = i<2 ? -1 : 1;
                var wheel = wheels[i] = Group(deck,"Spinner",new(.51f*side,.16f,(i%2==0?.42f:-.42f)));
                var axle = Group(wheel,"Hub",Vector3.zero,90*side);
                Dial(axle,Vector3.zero,.32f,.13f,art.Charcoal);
                Dial(axle,new(0,0,.066f),.206f,.02f,art.Mint);
                Block(axle,"Spoke",new(0,0,.08f),new(.046f,.178f,.012f),art.Teal);
            }
            mascot = duck(deck,1.11f);
            FitHeadset(mascot);
            trim = Group(deck,"Golden wings",Vector3.zero);
            for (int i=0;i<2;i++)
            {
                int side = i==0 ? -1 : 1;
                var fin = Group(trim,"Wing",new(side*.51f,.44f,-.18f),side*16);
                for (int n=0;n<3;n++)
                    art.Beveled(fin,"Feather",new(side*(.09f+n*.075f),n*.117f,-n*.057f),
                        new(.082f,.12f,.63f-n*.10f),art.BannerGold).transform.localRotation=Quaternion.Euler(18,0,0);
                Dial(deck,new(side*.3f,.205f,-.69f),.15f,.06f,art.Ink);
                wakes[i] = LightBar(deck,art,new(side*.30f,.205f,-.712f),new(side*.40f,.143f,-1.4f),.09f,Aqua);
            }
            var back = Group(deck,"Race plate",new(0,.42f,-.66f));
            art.Beveled(back,"Plate",Vector3.zero,new(.46f,.236f,.048f),art.Navy);
            var number=art.Lettering(back,"01",new(0,0,-.032f),.044f,art.Cream.color);
            MallOffice.Fit(number,.34f,.17f);
            deck.gameObject.SetActive(false);
            for(int i=0;i<paths.Length;i++)
            {
                var line=paths[i]=LightBar(world,art,Vector3.zero,Vector3.zero,.055f,Amber);
                line.useWorldSpace=true;
                var turn=turns[i]=LightRing(world,art,.3f,.09f,Amber);
                line.enabled=turn.enabled=false;
            }
            for(int i=0;i<pops.Length;i++)
            {
                pops[i]=LightRing(world,art,1f,.11f,Amber);
                pops[i].enabled=false;
            }
        }

        private void FitHeadset(Transform duck)
        {
            var rig = Group(duck,"Pit crew",Vector3.zero);
            for (int side=-1;side<=1;side+=2)
            {
                var ear = Group(rig,"Headset",new(.348f*side,.854f,-.136f),90*side);
                Dial(ear,Vector3.zero,.296f,.113f,art.Ink);
                Dial(ear,new(0,0,.063f),.244f,.036f,art.Mint);
                Dial(ear,new(0,0,.082f),.191f,.021f,art.Navy);
                for (int n=-1;n<=1;n++)
                    Block(ear,"Level",new(n*.043f,0,.096f),new(.022f,n==0?.11f:.064f,.017f),art.Cream);
                var band = Block(rig,"Band",new(side*.266f,1.038f,-.14f),new(.063f,.295f,.116f),art.Navy);
                band.transform.localRotation=Quaternion.Euler(0,0,side*38);
            }
            var mic = Block(rig,"Mic arm",new(-.345f,.766f,-.306f),new(.036f,.038f,.41f),art.Ink);
            mic.transform.localRotation=Quaternion.Euler(-20,-13,0);
            Shape(PrimitiveType.Sphere,rig,"Mic",new(-.293f,.692f,-.504f),new(.119f,.085f,.084f),art.Navy);
            art.BatchFixtures(rig);
        }

        internal void Guide(int i,Vector3 from,Vector3 to,bool gold)
        {
            var tint=i==0 ? gold ? Amber : Aqua : new Color(1,.52f,.13f);
            var line=paths[i];
            line.enabled=true;
            line.startColor=line.endColor=tint;
            var offset = Vector3.up*(.46f-.016f*i);
            line.SetPosition(0,from-offset);
            line.SetPosition(1,to-offset);
            var bend=turns[i];
            bend.enabled=true;
            bend.transform.position=to-offset;
            bend.transform.localScale=Vector3.one*(1+.16f*Mathf.Sin(Time.time*9f-i));
            bend.startColor=bend.endColor=tint;
            active=i+1;
        }

        internal void EndGuide()
        {
            for(int i=active;i<paths.Length;i++) paths[i].enabled=turns[i].enabled=false;
            active=0;
        }

        internal void Charge(Transform hand,Transform duck,float amount,bool gold,bool live)
        {
            if (charge[0]==null)
            {
                hand.localPosition=new(.185f,-.184f,.51f);
                FitHeadset(duck);
                var meter=Group(hand,"Duckpin meter",new(-.008f,.001f,-.11f));
                meter.localRotation=Quaternion.Euler(22,-12,0);
                art.Beveled(meter,"Mount",new(0,-.006f,.022f),new(.085f,.027f,.04f),art.Ink);
                art.Beveled(meter,"Housing",Vector3.zero,new(.132f,.037f,.028f),art.Navy);
                for(int i=0;i<charge.Length;i++)
                {
                    float x=(i-2)*.023f;
                    charge[i]=LightBar(meter,art,new(x,-.006f,-.016f),new(x,.006f,-.016f),.011f,Aqua);
                }
            }
            var ink=gold ? Amber : Aqua;
            var ready=live ? Color.Lerp(ink,Color.white,.45f+.45f*Mathf.Sin(Time.time*11)) : ink;
            for (int i=0;i<charge.Length;i++)
                charge[i].startColor=charge[i].endColor=amount*5 >= i+1 ? ready : new Color(.25f,.28f,.31f);
        }

        internal void Pop(Vector3 point,bool gold,bool hit)
        {
            var splash=pops[nextPop];
            popUntil[nextPop]=Time.time+.33f;
            nextPop=(nextPop+1)%pops.Length;
            splash.enabled=true;
            splash.transform.position=point-Vector3.up*.45f;
            splash.startColor=splash.endColor=hit ? Color.white : gold ? Amber : Aqua;
            kick=Time.time+.18f;
        }

        internal void Tick(bool rolling,Vector3 at,Vector3 direction,float distance,int banks,bool gold)
        {
            for(int i=0;i<pops.Length;i++)
            {
                if (!pops[i].enabled) continue;
                float t=(popUntil[i]-Time.time)/.33f;
                if(t<=0) {pops[i].enabled=false;continue;}
                pops[i].transform.localScale=Vector3.one*(.26f+1.3f*(1-t*t));
                pops[i].widthMultiplier=.14f*t;
            }
            if(deck.gameObject.activeSelf!=rolling) deck.gameObject.SetActive(rolling);
            if(!rolling) return;
            if(trim.gameObject.activeSelf!=gold) trim.gameObject.SetActive(gold);
            float hop=Mathf.Sin(Mathf.PI*Mathf.Clamp01((kick-Time.time)/.18f));
            deck.SetPositionAndRotation(at-Vector3.up*(.54f-.21f*hop),Quaternion.LookRotation(direction));
            foreach(var wheel in wheels) wheel.localRotation=Quaternion.Euler(distance/.16f*Mathf.Rad2Deg,0,0);
            mascot.localPosition=Vector3.up*(.284f+.023f*Mathf.Sin(distance*1.2f));
            mascot.localRotation=Quaternion.Euler(-8*hop,180f,Mathf.Sin(distance*.8f)*6f);
            for(int i=0;i<wakes.Length;i++)
            {
                var wake=wakes[i];
                wake.startColor=banks>0 ? Color.white : gold ? Amber : Aqua;
                wake.endColor=banks>0 ? new Color(1,.38f,.08f) : gold ? Amber : Aqua;
                wake.SetPosition(1,new(i==0?-.36f:.36f,.125f,-1.38f-.11f*Mathf.Cos(distance*3)-.43f*banks));
            }
        }
    }
}
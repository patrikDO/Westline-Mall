using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // The drone sits beside the handheld tool. Its shock front stays at the
    // point of impact, even if the player is already riding down another aisle.
    internal sealed class PatchDrone
    {
        private readonly Camera camera;
        private readonly Transform pod, wave;
        private readonly Transform[] fans = new Transform[2];
        private readonly LineRenderer[] eyes = new LineRenderer[2], jets = new LineRenderer[2];
        private readonly LineRenderer[] rings = new LineRenderer[3], rays = new LineRenderer[12];
        private readonly Renderer crown;
        private readonly MallArt art;
        private float released = -5f, reach;

        internal PatchDrone(Camera view, Transform world, MallArt palette)
        {
            camera = view;
            art = palette;
            pod = Group(view.transform, "Patch • rescue drone", Vector3.zero);
            var shell = Group(pod, "Porcelain shell", Vector3.zero);
            art.Beveled(shell,"Battery",new(0,-.012f,.016f),new(.111f,.084f,.09f),art.Teal,true);
            art.Beveled(shell,"Shell",Vector3.zero,new(.15f,.097f,.095f),art.Cream);
            art.Beveled(shell,"Gasket",new(0,-.006f,-.041f),new(.138f,.081f,.033f),art.Teal);
            art.Beveled(shell,"Face",new(0,-.005f,-.051f),new(.128f,.069f,.025f),art.Navy);
            crown = art.Beveled(pod,"Rescue cap",new(0,.048f,.002f),new(.108f,.032f,.072f),art.Coral);
            art.Beveled(shell,"Cap brim",new(0,.039f,-.037f),new(.121f,.009f,.044f),art.Cream);
            MallDevices.LightBar(pod, art, new(-.009f,.052f,-.037f),new(.009f,.052f,-.037f),.005f,Color.white);
            MallDevices.LightBar(pod,art,new(0,.043f,-.037f),new(0,.061f,-.037f),.005f,Color.white);
            for (int i=-1; i<=1; i+=2)
                MallDevices.LightBar(pod,art,new(i*.011f,-.019f,-.065f),new(0,-.024f,-.065f),.0035f,MallDevices.Aqua);
            for (int i=0; i<2; i++)
            {
                int s = i*2-1;
                float x = s*.113f;
                art.Beveled(shell,"Boom",new(s*.087f,.006f,0),new(.038f,.023f,.026f),art.Bronze);
                art.Beveled(shell,"Landing skid",new(s*.044f,-.053f,.007f),new(.027f,.019f,.071f),art.Navy);
                MallDevices.Dial(shell,new(x,.015f,0),.059f,.027f,art.Teal,0);
                MallDevices.Dial(shell,new(x,.033f,0),.041f,.016f,art.Bronze,0);
                MallDevices.Dial(shell,new(x,.041f,0),.013f,.024f,art.Navy,0);
                fans[i] = Group(pod,"Rotor",new(x,.052f,0));
                for(int j=0; j<3; j++)
                {
                    var blade=Group(fans[i],"Rotor blade",Vector3.zero,j*120);
                    art.Beveled(blade,"Foil",new(.019f,0,0),new(.038f,.005f,.012f),art.Stone);
                }
                jets[i]=MallDevices.LightBar(pod,art,new(x,0,0),new(x,-.025f,0),.013f,MallDevices.Aqua);
                eyes[i]=MallDevices.LightBar(pod,art,new(s*.027f,-.01f,-.065f),new(s*.027f,.012f,-.065f),.011f,MallDevices.Aqua);
            }
            art.BatchFixtures(shell);
            wave=Group(world,"Patch pulse",Vector3.zero);
            for(int i=0; i<rings.Length; i++)
                rings[i]=MallDevices.LightRing(wave,art,1,.075f,MallDevices.Aqua);
            for(int i=0; i<rays.Length; i++)
            {
                rays[i]=MallDevices.LightBar(wave,art,Vector3.zero,Vector3.zero,.06f,Color.white);
                rays[i].positionCount=6;
            }
            wave.gameObject.SetActive(false);
            pod.gameObject.SetActive(false);
        }

        internal void Burst(Vector3 feet, float radius, bool gold)
        {
            released=Time.time;
            wave.position=feet+Vector3.up*.11f;
            wave.gameObject.SetActive(true);
            reach=radius;
            Tick(true,gold,3);
        }

        internal void Tick(bool show, bool gold, float shield)
        {
            if (pod.gameObject.activeSelf != show) pod.gameObject.SetActive(show);
            var tint=gold ? MallDevices.Amber : MallDevices.Aqua;
            float t=Time.time;
            if(show)
            {
                float boost=Mathf.SmoothStep(0,1,Mathf.Clamp01(shield));
                float bob=Mathf.Sin(t*4.6f);
                var viewport=new Vector3(.18f+.08f*boost+.009f*Mathf.Sin(t*3), .49f+.07f*boost+.013f*bob, .57f);
                pod.position=camera.ViewportToWorldPoint(viewport);
                pod.localScale=Vector3.one*(Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Min(1.1f,.62f*camera.aspect));
                pod.localRotation=Quaternion.Euler(5*bob,-29+9*boost,Mathf.Sin(t*3.2f)*4);
                crown.sharedMaterial=gold ? art.Mustard : art.Coral;
                float blink=Mathf.Repeat(t,2.9f)<.12f ? .08f : 1;
                for(int i=0; i<2; i++)
                {
                    int side=i*2-1;
                    fans[i].localRotation=Quaternion.Euler(0,side*t*970,0);
                    eyes[i].startColor=eyes[i].endColor=tint;
                    eyes[i].SetPosition(1,new(side*.027f,-.01f+.022f*blink,-.065f));
                    jets[i].SetPosition(1,new(side*.113f,-.029f-.022f*boost+.005f*Mathf.Sin(36*t+i),0));
                    jets[i].startColor=tint;
                    jets[i].endColor=new(tint.r,tint.g,tint.b,0);
                }
            }
            if(!wave.gameObject.activeSelf)return;
            float age=t-released;
            if(age>.77f){wave.gameObject.SetActive(false);return;}
            for(int i=0; i<rings.Length; i++)
            {
                float u=Mathf.Clamp01((age-.09f*i)/.59f);
                float r=reach*u*(2-u);
                var line=rings[i];
                line.widthMultiplier=.16f*(1-u);
                line.transform.localScale=new(r,1,r);
                line.transform.localPosition=Vector3.up*(.12f*i+u*(1-u)*i);
                line.startColor=line.endColor=i==1 ? Color.white : tint;
            }
            for(int i=0; i<rays.Length; i++)
            {
                float u=Mathf.Clamp01(age/(.31f+.06f*(i%4)));
                var beam=rays[i];
                beam.widthMultiplier=.085f*(1-u);
                beam.endColor=tint;
                var dir=Quaternion.Euler(0,30*i+u*13,0)*Vector3.forward;
                for(int j=0; j<6; j++)
                    beam.SetPosition(j,dir*(.24f+reach*u*(.21f+.153f*j))+
                        Vector3.up*(.23f+(j%2)*.27f+.58f*Mathf.Sin(j*.58f)*(1-u)));
            }
        }
    }
}

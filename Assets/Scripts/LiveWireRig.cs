using System.Collections.Generic;
using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // Twin copper windings above the tension dial. The gauge fills left to right.
    internal sealed class LiveWireRig
    {
        private readonly Transform root, effects;
        private readonly MallArt art;
        private readonly LineRenderer[] meter = new LineRenderer[7];
        private readonly LineRenderer[] lamps = new LineRenderer[2];
        private readonly LineRenderer cable, filament;
        private readonly List<LineRenderer> arcs = new(), halos = new();
        private int active;
        private float fired;
        private static readonly Color Lilac = new(.76f,.51f,1);
        private static readonly Color Unlit = new(.23f,.3f,.36f);

        internal LiveWireRig(Transform parent, Transform scene, MallArt materials)
        {
            art = materials;
            effects = Group(scene,"Live Wire discharge",Vector3.zero);
            root = Group(parent,"Live Wire",Vector3.zero);
            var plate = Group(root,"Charge meter",new(0,.073f,-.069f));
            plate.localRotation = Quaternion.Euler(15,0,0);
            art.Beveled(plate,"Enamel",Vector3.zero,new(.151f,.036f,.032f),art.Navy);
            for(int i=0;i<meter.Length;i++)
            {
                float x = (i-3)*.019f;
                meter[i]=LightBar(plate,art,new(x-.002f,-.007f,-.018f),new(x+.002f,.007f,-.018f),.009f,Aqua);
            }
            for(int i=0;i<2;i++)
            {
                float x = (i==0?-1:1)*.096f;
                var coil = Group(root,"Pulse coil",new(x,.052f,-.012f));
                Dial(coil,Vector3.zero,.047f,.147f,art.Ink);
                for (int j=-3;j<=3;j++)
                    Dial(coil,new(0,0,j*.017f),.057f,.010f,art.Bronze);
                Dial(coil,new(0,0,-.074f),.053f,.014f,art.Navy);
                var rim=LightRing(coil,art,.017f,.006f,Lilac);
                rim.transform.localPosition = new(0,0,-.083f);
                rim.transform.localRotation=Quaternion.Euler(90,0,0);
                lamps[i]=rim;
            }
            cable = Bolt();
            filament = Bolt();
        }

        private LineRenderer Bolt()
        {
            var line = LightBar(effects,art,Vector3.zero,Vector3.zero,.04f,Lilac);
            line.useWorldSpace = true;
            line.enabled = false;
            return line;
        }

        private static void Lightning(LineRenderer line, Vector3 from, Vector3 to, Color tint, float spread)
        {
            line.enabled=true;
            line.startColor = Color.white;
            line.endColor=tint;
            int n=Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from,to)*3f),8,144);
            line.positionCount = n+1;
            Vector3 side=Vector3.Cross(Vector3.up,(to-from).normalized);
            for(int i=0;i<=n;i++)
            {
                float t=i/(float)n;
                var shift=(side*Mathf.Sin(i*2.28f)+Vector3.up*Mathf.Sin(i*4.33f))*Mathf.Sin(t*Mathf.PI);
                line.SetPosition(i,Vector3.Lerp(from,to,t)+spread*shift);
            }
        }

        internal void Arc(int index, Vector3 branch, Vector3 target, bool gold)
        {
            if (index == arcs.Count)
            {
                arcs.Add(Bolt());
                var halo=LightRing(effects,art,1,.05f,Aqua);
                halos.Add(halo);
            }
            var tint = gold ? Amber : Aqua;
            Lightning(arcs[index],branch,target,tint,.16f);
            var ring=halos[index];
            ring.enabled=true;
            ring.startColor=ring.endColor=tint;
            ring.transform.position=target;
            ring.transform.rotation=Quaternion.identity;
        }

        internal void Discharge(Vector3 from, Vector3 to, int hits, bool gold)
        {
            Lightning(cable,from,to,gold ? Amber : Lilac,.21f);
            cable.startColor = gold ? Amber : Lilac;
            Lightning(filament,from,to,Aqua,.042f);
            active=hits;
            fired=Time.time;
            Fade(0);
        }

        internal void Tick(bool gold, float charge, bool locked)
        {
            var tint=gold?Amber:Aqua;
            for(int i=0;i<meter.Length;i++)
                meter[i].startColor=meter[i].endColor=charge*meter.Length >= i+1 ? tint : Unlit;
            foreach(var lamp in lamps)
            {
                lamp.startColor=lamp.endColor=locked ? Color.white : charge<1 ? Unlit : gold ? Amber : Lilac;
                lamp.widthMultiplier=locked ? .009f+.002f*Mathf.Sin(Time.time*24) : .006f;
            }
            if (active>0) Fade(Mathf.Clamp01((Time.time-fired)/.38f));
        }

        private void Fade(float age)
        {
            float width=.050f*(1-age);
            cable.widthMultiplier=width;
            filament.widthMultiplier=width*.43f;
            for(int i=0;i<active;i++)
            {
                halos[i].transform.localScale=Vector3.one*(.28f+1.09f*age);
                arcs[i].widthMultiplier=halos[i].widthMultiplier=width*1.35f;
            }
            if (age>=1) Hide();
        }

        internal void Hide()
        {
            cable.enabled=filament.enabled=false;
            for(int i=0;i<active;i++) arcs[i].enabled=halos[i].enabled=false;
            active=0;
        }
    }
}

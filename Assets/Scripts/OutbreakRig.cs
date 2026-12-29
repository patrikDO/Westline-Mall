using System.Collections.Generic;
using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class OutbreakRig
    {
        private static readonly Color Lime = new(.58f,1f,.25f);
        private static readonly Color Pink = new(1,.21f,.38f);
        private readonly Transform root, pad, burst;
        private readonly LineRenderer[] shock = new LineRenderer[3], incoming = new LineRenderer[2];
        private readonly Bottle[] bottles = new Bottle[MallPrototype.VialGoal];
        private float fired, radius;

        internal OutbreakRig(Transform parent, MallArt art)
        {
            artwork = art;
            root = Group(parent,"Outbreak",Vector3.zero);
            pad = Group(root,"Pulse Pharmacy drop",Vector3.zero);
            MallDevices.LightRing(pad,art,5,.11f,Lime);
            MallDevices.LightRing(pad,art,4.7f,.04f,MallDevices.Aqua);
            for (int i=0; i<4; i++)
            {
                var flag = Group(pad,"Lab cross",Quaternion.Euler(0,90*i,0)*Vector3.forward*4.8f,90*i);
                MallDevices.LightBar(flag,art,new(0,.42f,0),new(0,1.57f,0),.27f,Lime);
                MallDevices.LightBar(flag,art,new(-.566f,1,0),new(.566f,1,0),.27f,Lime);
            }
            for (int i=0; i<2; i++) incoming[i] = MallDevices.LightRing(root,art,1,.12f,Pink);
            burst = Group(parent,"Shock Dose",Vector3.zero);
            for (int i=0; i<3; i++)
                shock[i] = MallDevices.LightRing(burst,art,1,.08f,Lime);
            burst.gameObject.SetActive(false);
            Hide();
        }

        internal void Hide() => root.gameObject.SetActive(false);

        internal void Mark(Vector3 center)
        {
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (!pad.gameObject.activeSelf) pad.gameObject.SetActive(true);
            pad.position = center + Vector3.up * .08f;
            pad.rotation = Quaternion.Euler(0,Time.time*18,0);
            foreach (var arrow in incoming) arrow.enabled = false;
            foreach (var item in bottles) item?.Hide();
        }

        internal void Draw(IReadOnlyList<MallPrototype.LooseVial> drops, float lifetime, Vector3 player, bool warning,
            Vector3 first,Vector3 second,float next)
        {
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (pad.gameObject.activeSelf) pad.gameObject.SetActive(false);
            for (int i=0; i<2; i++)
            {
                var ring = incoming[i];
                ring.enabled = warning;
                if (!warning) continue;
                ring.transform.position = (i==0 ? first : second)+Vector3.up*.1f;
                ring.transform.localScale = Vector3.one * (.43f+Mathf.Max(0,next-Time.time));
                ring.widthMultiplier = .13f + .035f*Mathf.Sin(Time.time*20);
            }
            for (int i=0; i<bottles.Length; i++)
            {
                if (i>=drops.Count) { bottles[i]?.Hide(); continue; }
                bottles[i] ??= new Bottle(root,artwork);
                var vial = drops[i];
                bottles[i].Animate(vial.Point,vial.Left,lifetime,player);
            }
        }

        private readonly MallArt artwork;
        internal void Burst(Vector3 center,float reach,bool gold)
        {
            burst.gameObject.SetActive(true);
            burst.position = center;
            fired = Time.time;
            radius = reach;
            for (int i=0; i<shock.Length; i++)
                shock[i].startColor = shock[i].endColor = i==1 ? Color.white : gold ? MallDevices.Amber : Lime;
            TickBurst();
        }

        internal void TickBurst()
        {
            if (!burst.gameObject.activeSelf) return;
            float age = Time.time-fired;
            if (age>.6f) { burst.gameObject.SetActive(false); return; }
            for (int i=0; i<shock.Length; i++)
            {
                float t = (age-i*.07f)/.46f;
                var ring = shock[i];
                ring.enabled = t >= 0 && t < 1;
                if (!ring.enabled) continue;
                ring.transform.localPosition = Vector3.up * Mathf.Lerp(-.85f,i*.45f,t);
                ring.transform.localScale = Vector3.one * Mathf.Lerp(.3f,radius,1-(1-t)*(1-t));
                ring.widthMultiplier = .16f*(1-t);
            }
        }

        private sealed class Bottle
        {
            private readonly Transform root, vial;
            private readonly LineRenderer timer, beacon, fluid;
            private readonly Vector3[] arc = new Vector3[49];

            internal Bottle(Transform parent,MallArt art)
            {
                root = Group(parent,"Recoverable vial",Vector3.zero);
                vial = Group(root,"Pulse sample",Vector3.zero);
                Shape(PrimitiveType.Cylinder,vial,"Glass",Vector3.zero,new(.28f,.29f,.28f),art.Mint);
                for (int i=-1; i<=1; i+=2)
                {
                    Shape(PrimitiveType.Cylinder,vial,"Insulator",new(0,i*.249f,0),new(.35f,.046f,.35f),art.Navy);
                    Shape(PrimitiveType.Cylinder,vial,"Seal",new(0,i*.313f,0),new(.3f,.028f,.3f),art.Cream);
                }
                for (int i=0; i<4; i++)
                {
                    var face = Group(vial,"Label",Vector3.zero,90*i);
                    Block(face,"Band",new(0,0,-.13f),new(.19f,.208f,.035f),art.Ink);
                    Block(face,"Cross",new(0,0,-.155f),new(.132f,.04f,.024f),art.Cream);
                    Block(face,"Cross",new(0,0,-.155f),new(.04f,.135f,.023f),art.Cream);
                }
                fluid = MallDevices.LightRing(vial,art,.145f,.045f,Lime);
                fluid.transform.localPosition = Vector3.up*.154f;
                beacon = MallDevices.LightBar(root,art,new(-.26f,1.75f,0),new(0,1.53f,0),.086f,Lime);
                beacon.positionCount = 3;
                beacon.SetPosition(2,new(.26f,1.75f,0));
                MallDevices.LightRing(root,art,.85f,.16f,new(.05f,.11f,.13f)).transform.localPosition = Vector3.up*.054f;
                timer = MallDevices.LightBar(root,art,Vector3.zero,Vector3.zero,.097f,Lime);
                timer.positionCount = arc.Length;
            }

            internal void Hide()
            {
                if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
            }

            internal void Animate(Vector3 point,float left,float lifetime,Vector3 player)
            {
                if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
                root.position = point;
                float age = lifetime-left;
                vial.localPosition = Vector3.up*(.81f+.1f*Mathf.Sin(6*age)+.36f*Mathf.Sin(Mathf.Clamp01(age/.4f)*Mathf.PI));
                vial.localRotation = Quaternion.Euler(14,age*104,-10);
                Color color = left>2.5f ? Lime : Color.Lerp(Pink,MallDevices.Amber,.5f+.5f*Mathf.Sin(20*age));
                timer.startColor = timer.endColor = fluid.startColor = fluid.endColor =
                    beacon.startColor = beacon.endColor = color;
                Vector3 view = Vector3.ProjectOnPlane(point-player,Vector3.up);
                if (view.sqrMagnitude > .01f) beacon.transform.rotation = Quaternion.LookRotation(view);
                beacon.transform.localPosition = Vector3.up*(.1f + .07f*Mathf.Sin(age*7));
                float step = Mathf.PI*2*left/(lifetime*(arc.Length-1));
                for (int i=0; i<arc.Length; i++)
                    arc[i] = new Vector3(.85f*Mathf.Sin(i*step),.083f,.85f*Mathf.Cos(i*step));
                timer.SetPositions(arc);
            }
        }
    }
}

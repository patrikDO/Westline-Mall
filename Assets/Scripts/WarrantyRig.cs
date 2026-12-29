using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // Every part is cosmetic. The wearer's normal body remains the ray target.
    internal sealed class WarrantyRig : MonoBehaviour
    {
        private static readonly Color Blue = new(.18f,.8f,1);
        private MallEnemy carrier, buyer;
        private Transform aerial, pack;
        private LineRenderer link, parcel;
        private readonly LineRenderer[] hoops = new LineRenderer[2];
        private readonly Transform[] crests = new Transform[3];

        internal static void Attach(MallEnemy owner, MallPersonVisual model, MallEnemy client, MallArt art)
        {
            var mount = Group(owner.transform,"Extended warranty",Vector3.zero);
            var rig = mount.gameObject.AddComponent<WarrantyRig>();
            rig.carrier = owner;
            rig.buyer = client;
            rig.Build(model,art);
        }

        private void Build(MallPersonVisual model, MallArt art)
        {
            pack = Group(model.Uniform,"Warranty pack",Vector3.zero);
            art.Beveled(pack,"Battery",new(0,1.21f,-.24f),new(.57f,.62f,.24f),art.Navy);
            art.Beveled(pack,"Steel case",new(0,1.22f,-.325f),new(.52f,.51f,.11f),art.BannerIce);
            for(int i=-1;i<=1;i++)
                LightBar(pack,art,new(-.16f,1.22f+i*.105f,-.39f),new(.16f,1.22f+i*.105f,-.39f),.048f,Blue);
            for(int i=-1;i<=1;i+=2)
            {
                var coil=Group(pack,"Projector",new(i*.35f,1.51f,0));
                Dial(coil,Vector3.zero,.23f,.39f,art.Navy);
                Dial(coil,new(0,0,.19f),.2f,.045f,art.Cream);
                Dial(coil,new(0,0,.22f),.15f,.03f,art.Teal);
                LightBar(coil,art,new(0,-.03f,.24f),new(0,.03f,.24f),.07f,Blue);
            }
            Block(pack,"Transmitter",new(.355f,1.8f,-.15f),new(.04f,.47f,.04f),art.Ink);
            aerial=Group(pack,"Beacon",new(.355f,2.07f,-.15f));
            LightBar(aerial,art,new(0,-.04f,0),new(0,.04f,0),.12f,Blue);
            art.Beveled(pack,"Badge",new(0,1.14f,.253f),new(.44f,.415f,.05f),art.Navy);
            Crest(pack,art,new(0,1.14f,.29f),.8f);

            link=LightBar(transform,art,Vector3.zero,Vector3.zero,.043f,Blue);
            link.useWorldSpace=true;
            link.positionCount=25;
            parcel=LightBar(transform,art,Vector3.zero,Vector3.zero,.14f,Color.white);
            parcel.useWorldSpace=true;
            for(int i=0;i<hoops.Length;i++)
                hoops[i]=LightRing(transform,art,1,.035f,Blue);
            for(int i=0;i<crests.Length;i++)
            {
                var shield=crests[i]=Group(transform,"Cover",Vector3.zero);
                art.Beveled(shield,"Plate",Vector3.zero,new(.51f,.46f,.06f),art.Navy);
                Crest(shield,art,new(0,0,.04f),1);
            }
        }

        private static void Crest(Transform parent, MallArt art, Vector3 position, float size)
        {
            var root=Group(parent,"Shield emblem",position);
            root.localScale=Vector3.one*size;
            var border=LightBar(root,art,new(-.17f,.14f,0),new(.17f,.14f,0),.039f,Blue);
            border.positionCount=7;
            border.loop=true;
            border.SetPosition(2,new(.17f,-.018f,0));
            border.SetPosition(3,new(.113f,-.112f,0));
            border.SetPosition(4,new(0,-.19f,0));
            border.SetPosition(5,new(-.113f,-.112f,0));
            border.SetPosition(6,new(-.17f,-.018f,0));
            var tick=LightBar(root,art,new(.083f,.011f,0),new(.023f,-.06f,0),.038f,Color.white);
            tick.positionCount=3;
            tick.SetPosition(2,new(-.09f,.067f,0));
        }

        private void LateUpdate()
        {
            if (carrier == null || buyer == null || !carrier.SellingWarranty)
            {
                if (pack != null) pack.gameObject.SetActive(false);
                gameObject.SetActive(false);
                return;
            }

            var start = aerial.position;
            var end = buyer.Head;
            float arch = Mathf.Min(1.15f,(end-start).magnitude*.12f);
            Vector3 Along(float t) => Vector3.Lerp(start,end,t) + Vector3.up*(4*arch*t*(1-t));
            for(int i=0;i<=24;i++) link.SetPosition(i,Along(i/24f));
            float pulse=Mathf.Repeat(Time.time*1.35f,1);
            parcel.SetPosition(0,Along(pulse));
            parcel.SetPosition(1,Along(Mathf.Min(1,pulse+.036f)));
            var center=buyer.transform.position+Vector3.up*(buyer.Foreman?1.46f:1.02f);
            float scale=buyer.Foreman?1.34f:1;
            float radius=(.795f+.05f*Mathf.Sin(Time.time*4))*scale;
            for(int i=0;i<hoops.Length;i++)
            {
                var hoop=hoops[i];
                hoop.transform.position=center+Vector3.up*((i==0?-.34f:.34f)*scale);
                hoop.transform.rotation=Quaternion.identity;
                hoop.transform.localScale=Vector3.one*radius/1.07f;
                hoop.startColor=hoop.endColor=buyer.ShieldFlash?Color.white:Blue;
                hoop.widthMultiplier=buyer.ShieldFlash? .09f:.035f;
            }
            for(int i=0;i<crests.Length;i++)
            {
                var radial=Quaternion.Euler(0,Time.time*84+i*120,0)*Vector3.forward;
                crests[i].SetPositionAndRotation(center+radial*radius,Quaternion.LookRotation(radial));
            }
        }
    }
}

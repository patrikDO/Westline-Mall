using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // A shoulder-mounted label printer and a single reusable projectile for the crossing.
    internal sealed class MallPriceGun
    {
        private static readonly Color Pink = new(1f,.22f,.55f);
        private readonly Transform sticker;
        private readonly LineRenderer laser, trail, reticle;
        private readonly Renderer body;
        private readonly MallArt art;

        internal static Transform Outfit(MallPersonVisual person, MallArt art)
        {
            person.name = "Tagger";
            person.Dress(0, art.BannerPurple, art.Cream);
            var cap = Group(person.HeadAnchor, "Shop visor", new(0,.467f,0));
            art.Beveled(cap, "Visor band", Vector3.zero, new(.488f,.114f,.485f),art.Navy);
            art.Beveled(cap, "Bill",new(0,-.051f,.25f),new(.49f,.043f,.255f),art.Mint);
            MallDevices.LightBar(cap,art,new(-.207f,-.01f,.247f),new(.207f,-.01f,.247f),.047f,Pink);
            var rig = Group(person.Uniform, "Price gun", new(-.438f,1.54f,.055f));
            art.Beveled(rig, "Mount",new(.11f,-.156f,-.05f),new(.319f,.22f,.31f),art.Ink);
            art.Beveled(rig, "Printer", Vector3.zero,new(.437f,.376f,.64f),art.BannerPurple);
            art.Beveled(rig, "Mouth",new(0,0,.33f),new(.473f,.207f,.23f),art.Navy);
            for (int i=-1;i<=1;i+=2)
                MallDevices.LightBar(rig,art,new(-.19f,.078f*i,.45f),new(.19f,.078f*i,.45f),.035f,Pink);
            Block(rig,"Feed",new(0,0,.465f),new(.31f,.033f,.139f),art.Cream);
            var roll = Group(rig, "Paper", new(0,.173f,-.171f));
            roll.localRotation = Quaternion.Euler(0,90,0);
            MallDevices.Dial(roll,Vector3.zero,.359f,.481f,art.Cream);
            MallDevices.Dial(roll,Vector3.zero,.173f,.492f,art.Coral);
            MallDevices.Dial(roll,Vector3.zero,.087f,.5f,art.Ink);
            return rig;
        }

        internal MallPriceGun(Transform root, MallArt palette)
        {
            art = palette;
            laser = MallDevices.LightBar(root,art,Vector3.zero,Vector3.zero,.035f,Pink);
            laser.useWorldSpace = true;
            reticle = MallDevices.LightRing(root, art, .88f, .085f, Pink);
            trail = MallDevices.LightBar(root,art,Vector3.zero,Vector3.zero,.16f,Pink);
            trail.useWorldSpace = true;
            sticker = Group(root,"Flying price tag",Vector3.zero);
            body = art.Beveled(sticker,"Tag",Vector3.zero,new(1.04f,.68f,.117f),art.Coral);
            Block(sticker,"Discount",new(0,0,-.067f),new(.923f,.555f,.017f),art.Ink);
            var type = art.Lettering(sticker,"-50%",new(0,.068f,-.084f),.09f,art.Cream.color);
            MallOffice.Fit(type,.82f,.303f);
            for (int i=0;i<15;i++)
                Block(sticker,"Barcode",new(-.355f+i*.051f,-.157f,-.086f),new(i%3==1?.043f:.016f,.092f,.012f),art.Cream);
            for (int i=-1;i<=1;i+=2)
                MallDevices.LightBar(sticker,art,new(-.478f,.31f*i,-.071f),new(.478f,.31f*i,-.071f),.057f,Pink);
            Hide();
        }

        internal void Hide()
        {
            laser.enabled = trail.enabled = reticle.enabled = false;
            sticker.gameObject.SetActive(false);
        }

        internal void Draw(StickerShot shot)
        {
            bool aim = shot.State == StickerShot.Step.Aim;
            bool flying = shot.State is StickerShot.Step.Incoming or StickerShot.Step.Return;
            if (sticker.gameObject.activeSelf != flying) sticker.gameObject.SetActive(flying);
            laser.enabled = reticle.enabled = aim;
            trail.enabled = flying;
            if (aim)
            {
                laser.SetPosition(0,shot.From);
                laser.SetPosition(1,shot.To);
                laser.widthMultiplier = .02f + shot.Progress * .065f;
                reticle.transform.position = shot.To - Vector3.up * .92f;
                reticle.transform.localScale = Vector3.one * (2-shot.Progress);
                return;
            }
            if (!flying) return;
            bool reverse = shot.State == StickerShot.Step.Return;
            var direction = (reverse ? shot.To-shot.From : shot.From-shot.To).normalized;
            if (direction == Vector3.zero) direction = Vector3.forward;
            sticker.position = shot.Position;
            sticker.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0,0, 21*Mathf.Sin(shot.Progress*10));
            body.sharedMaterial = reverse ? art.Mint : art.Coral;
            var color = reverse ? MallDevices.Aqua : Pink;
            trail.startColor = color;
            trail.endColor = new Color(color.r,color.g,color.b,0);
            trail.SetPosition(0,shot.Position);
            trail.SetPosition(1,Vector3.MoveTowards(shot.Position,shot.From,2.45f));
        }
    }
}

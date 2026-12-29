using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    // Collision-free beacon. Handlebars and a grapple line can pass right through it.
    internal sealed class FlashGate
    {
        private readonly Transform root, badge;
        private readonly LineRenderer edge, ripple, step;
        private readonly LineRenderer[] arrows = new LineRenderer[12];
        private static readonly Color Violet = new(.82f,.6f,1f);

        internal FlashGate(Transform scene, MallArt art)
        {
            root = Group(scene,"Flash Sale crossing",Vector3.zero);
            edge = LightRing(root,art,7.5f,.17f,Violet);
            ripple = LightRing(root,art,1,.12f,Violet);
            for (int i=0; i<arrows.Length; i++)
            {
                var face = Group(root,"Inward marker",Vector3.zero,i*30);
                var line = arrows[i] = LightBar(face,art,Vector3.zero,Vector3.zero,.15f,Violet);
                line.positionCount = 3;
                line.SetPosition(0,new(-.56f,0,.35f));
                line.SetPosition(2,new(.56f,0,.35f));
            }

            badge = Group(root,"Sale tag",Vector3.zero);
            var board = Group(badge,"Ticket",Vector3.zero);
            art.Beveled(board,"Frame",Vector3.zero,new(3.7f,1.22f,.13f),art.Bronze);
            art.Beveled(board,"Glass",new(0,0,-.07f),new(3.6f,1.12f,.09f),art.Navy);
            art.Beveled(board,"Express lane",new(-1.25f,0,-.12f),new(.95f,1.08f,.04f),art.BannerPurple);
            for(int i=0;i<7;i++)
                Block(board,"Perforation",new(-.77f,(i-3)*.15f,-.14f),new(.032f,.083f,.02f),art.Cream);
            art.BatchFixtures(board);
            MallOffice.Fit(art.Lettering(badge,"FLASH SALE",new(.50f,.025f,-.15f),.10f,art.Cream.color),2.28f,.86f);
            var bolt = LightBar(badge,art,Vector3.zero,Vector3.zero,.107f,Amber);
            bolt.positionCount=4;
            bolt.SetPosition(0,new(-1.12f,.38f,-.17f));
            bolt.SetPosition(1,new(-1.47f,0,-.17f));
            bolt.SetPosition(2,new(-1.10f,0,-.17f));
            bolt.SetPosition(3,new(-1.43f,-.38f,-.17f));
            step = LightBar(badge,art,Vector3.zero,Vector3.zero,.14f,Violet);
            step.positionCount=3;
            step.SetPosition(0,new(-.48f,-.88f,0));
            step.SetPosition(1,new(0,-1.23f,0));
            step.SetPosition(2,new(.48f,-.88f,0));
        }

        internal void Show(Vector3 position, Vector3 player, bool express)
        {
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            root.position = position + Vector3.up*.067f;
            var tint = express ? Amber : Violet;
            float phase = Mathf.Repeat(Time.time*.85f,1);
            float radius = 7.45f-3.6f*phase;
            ripple.transform.localScale = new(radius,1,radius);
            ripple.widthMultiplier = .12f*(1-phase);
            edge.startColor = edge.endColor = ripple.startColor = ripple.endColor = tint;
            foreach(var arrow in arrows)
            {
                arrow.transform.localPosition = new(0,.016f,6.36f-.54f*phase);
                arrow.startColor = arrow.endColor = tint;
            }
            var forward = Vector3.ProjectOnPlane(position-player,Vector3.up);
            if (forward.sqrMagnitude>.1f) badge.rotation=Quaternion.LookRotation(forward);
            badge.localPosition = Vector3.up*(3.22f+.14f*Mathf.Sin(Time.time*4));
            step.startColor = step.endColor = tint;
        }

        internal void Hide() => root.gameObject.SetActive(false);
    }
}

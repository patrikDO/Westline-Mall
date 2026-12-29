using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed partial class MallEnemy
    {
        internal const int ModelHealth = 75, ForemanHealth = 265;
        internal bool Foreman { get; private set; }
        private const float SlamRadius = 4.5f;
        private LineRenderer dangerRing;
        private float slamsAt;
        internal float SlamLeft => Mathf.Max(0, slamsAt - Time.time);

        private static void DressModel(Transform body, MallPersonVisual model, MallArt art, bool boss)
        {
            body.name = boss ? "The floor boss" : "Runaway display";
            body.localScale = boss ? new(1.62f,1.43f,1.62f) : new(1.07f,1.05f,1.07f);
            var trim = boss ? art.BannerGold : art.Coral;
            model.Dress(0, boss ? art.BannerPurple : art.Teal, art.Cream);
            var head = model.HeadAnchor;
            art.Beveled(head, "Porcelain head", new(0,.26f,.017f),new(.43f,.49f,.43f),art.Cream);
            art.Beveled(head, "Scanner", new(0,.267f,.201f),new(.41f,.15f,.113f),art.Ink);
            for (int side = -1; side<=1; side+=2)
            {
                var slit = Block(head,"Sale light",new(side*.085f,.27f,.262f),new(.094f,.034f,.019f),trim);
                slit.transform.localRotation = Quaternion.Euler(0,0,side*17);
                art.Beveled(model.Uniform,"Price epaulet",new(side*.293f,1.33f,0),new(.189f,.18f,.34f),trim);
            }
            var tag = Group(model.Uniform,"Clearance tag",new(0,1.138f,.234f),180);
            tag.localRotation *= Quaternion.Euler(0,0,-8);
            art.Beveled(tag,"Tag",Vector3.zero,new(.43f,.32f,.038f),art.Cream);
            Block(tag,"Red sticker",new(0,.045f,-.022f),new(.392f,.167f,.01f),trim);
            var label = art.Lettering(tag,boss ? "FINAL" : "SALE",new(0,.048f,-.033f),.017f,art.Ink.color);
            MallOffice.Fit(label,.34f,.12f);
            for(int i=0;i<13;i++)
                Block(tag,"EAN",new(-.163f+i*.027f,-.084f,-.026f),new(i%3==1?.019f:.009f,.059f,.01f),art.Ink);
            if (!boss) return;
            art.Beveled(head,"Crown band",new(0,.51f,0),new(.48f,.106f,.45f),trim);
            for(int i=-1;i<=1;i++)
                art.Beveled(head,"Crown",new(i*.178f,.592f,.165f),new(.096f,i==0?.194f:.13f,.093f),trim);
        }

        private void ConfigureModel(MallArt art, bool boss, int health)
        {
            Foreman = boss;
            Maximum = boss ? ForemanHealth : ModelHealth;
            Health = health > 0 ? Mathf.Min(health,Maximum) : Maximum;
            agent.speed = boss ? 3.65f : 4.75f;
            if (!boss) return;
            dangerRing = MallDevices.LightBar(transform, art, Vector3.zero, Vector3.zero,
                .12f, new Color(1,.22f,.1f));
            dangerRing.useWorldSpace = true;
            dangerRing.loop = true;
            dangerRing.positionCount = 64;
            dangerRing.enabled = false;
        }

        internal void RestoreSlam(float remaining)
        {
            if (Foreman && remaining > 0) slamsAt = Time.time + remaining;
        }

        internal bool InterruptSlam(Vector3 landing)
        {
            if (!Foreman || SlamLeft <= 0 || Out ||
                Vector3.ProjectOnPlane(transform.position-landing,Vector3.up).sqrMagnitude>SlamRadius*SlamRadius) return false;
            slamsAt = 0;
            dangerRing.enabled = false;
            nextAttack = Time.time + 1.65f;
            stagger = Time.time + .72f;
            return true;
        }

        private bool TickModel(MallPrototype mall)
        {
            if (Sticker != null) return TickTagger(mall);
            var pos = transform.position;
            var target = mall.PlayerPosition;
            var delta = Vector3.ProjectOnPlane(target-pos, Vector3.up);
            if (slamsAt > 0)
            {
                if (agent.hasPath) agent.ResetPath();
                visual.WindUpSlam(1f-SlamLeft/.95f);
                dangerRing.enabled = true;
                dangerRing.widthMultiplier = .08f + .18f*(1-SlamLeft);
                for (int i=0;i<64;i++)
                {
                    float angle = i * Mathf.PI / 32;
                    dangerRing.SetPosition(i, pos + new Vector3(Mathf.Cos(angle)*SlamRadius,.045f,Mathf.Sin(angle)*SlamRadius));
                }
                if (Time.time < slamsAt) return true;
                dangerRing.enabled = false;
                slamsAt = 0;
                visual.BrowseProduct();
                nextAttack = Time.time + 1.65f;
                if (delta.sqrMagnitude < SlamRadius*SlamRadius && !Blocked()) mall.HurtPlayer(32);
                return true;
            }
            visual.Walk(agent.velocity.magnitude,Time.deltaTime);
            if (Time.time < stagger || Time.time < nextPlan) return true;
            nextPlan = Time.time + .22f;
            float reach = Foreman ? 3.35f : 1.76f;
            if (delta.sqrMagnitude > reach*reach || Blocked()) walk.TryAssign(target,out _);
            else
            {
                if (agent.hasPath) agent.ResetPath();
                if (delta.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(delta);
                if (Time.time >= nextAttack)
                {
                    visual.BrowseProduct();
                    if (Foreman) slamsAt = Time.time + .95f;
                    else { nextAttack = Time.time + 1.45f; mall.HurtPlayer(13); }
                }
            }
            return true;

            bool Blocked() => Physics.Linecast(pos+Vector3.up,target+Vector3.up,1<<0,QueryTriggerInteraction.Ignore);
        }
    }
}

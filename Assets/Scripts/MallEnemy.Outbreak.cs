using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed partial class MallEnemy
    {
        private MallPrototype outbreakOwner;
        private bool released;
        internal bool Carrier => outbreakOwner != null;

        internal void JoinOutbreak(MallPrototype mall, MallArt art)
        {
            outbreakOwner = mall;
            var chest = visual.Uniform;
            var trim = Runner ? art.Mustard : art.BannerPurple;
            art.Beveled(chest, "Containment vest", new(0,1.18f,.174f),new(.48f,.43f,.115f),art.Navy);
            Block(chest,"Lab badge",new(0,1.19f,.242f),new(.075f,.24f,.025f),art.Mint);
            Block(chest,"Lab badge",new(0,1.19f,.242f),new(.24f,.075f,.026f),art.Mint);
            for (int side=-1; side<=1; side+=2)
            {
                var rig = Group(chest,"Vial holster",new(side*.207f,1.36f,.148f));
                rig.localRotation = Quaternion.Euler(0,0,-side*18);
                Shape(PrimitiveType.Cylinder,rig,"Canister",Vector3.zero,new(.11f,.195f,.11f),art.Mint);
                for (int end=-1; end<=1; end+=2)
                    Shape(PrimitiveType.Cylinder,rig,"Lid",new(0,end*.17f,0),new(.137f,.042f,.137f),trim);
            }
            art.Beveled(visual.HeadAnchor,"Safety goggles",new(0,.268f,.181f),new(.455f,.138f,.114f),art.Ink);
            for (int i=-1; i<=1; i+=2)
                Block(visual.HeadAnchor,"Lens",new(i*.106f,.269f,.241f),new(.148f,.058f,.023f),trim);
        }

        private void Spill()
        {
            if (!Carrier || released) return;
            released = true;
            outbreakOwner.DropVial(transform.position);
        }

        // These escaped mutants chase the manager. Regular lab escapes keep targeting shoppers.
        private bool ChaseManager(MallPrototype mall)
        {
            if (Out) return false;
            visual.Walk(agent.velocity.magnitude,Time.deltaTime);
            if (Time.time < nextPlan || Time.time < stagger) return true;
            nextPlan = Time.time + .19f;
            Vector3 delta = Vector3.ProjectOnPlane(mall.PlayerPosition-transform.position,Vector3.up);
            if (delta.sqrMagnitude > 1.75f*1.75f || Physics.Linecast(transform.position+Vector3.up,
                mall.PlayerPosition+Vector3.up,1,QueryTriggerInteraction.Ignore))
            {
                var goal = mall.PlayerPosition;
                goal.y = mall.LabCenter.y;
                walk.TryAssign(goal,out _);
                return true;
            }
            if (agent.hasPath) agent.ResetPath();
            if (delta.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(delta);
            if (Time.time >= nextAttack && Mathf.Abs(mall.PlayerPosition.y-transform.position.y)<1.8f)
            {
                nextAttack = Time.time + 1.45f;
                visual.BrowseProduct();
                mall.HurtPlayer(Runner ? 13 : 24);
            }
            return true;
        }
    }
}

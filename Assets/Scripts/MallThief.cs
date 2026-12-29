using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    // One person walks the whole trip. Only reaching a public door with the item
    // counts as a loss. A broken path or an interrupted grab never creates a report.
    internal sealed class MallThief
    {
        internal enum Stage { Entering, Grabbing, Fleeing, Stopped, Leaving, Escaped, Gone }
        internal readonly MallTenant Target;
        internal readonly MallPersonVisual Visual;
        internal readonly MallEnemy Enemy;
        internal Stage State { get; private set; }
        internal bool Active => State is Stage.Entering or Stage.Grabbing or Stage.Fleeing;
        internal bool Alarm => State is Stage.Grabbing or Stage.Fleeing;
        internal Vector3 Position => agent.transform.position;
        internal float Remaining => Mathf.Max(0, until - Time.time);
        private readonly MallLayout layout;
        private readonly MallAgentWalk walk;
        private readonly NavMeshAgent agent;
        private readonly Vector3 shelf, product;
        private readonly MallArt art;
        private float until;
        private int retries;

        internal MallThief(MallLayout layout, MallArt art, MallTenant target, Vector3 entry,
            Stage stage = Stage.Entering, float grabTime = 0, Vector3? savedShelf = null, int health = 0)
        {
            this.layout = layout;
            this.art = art;
            Target = target;
            var root = MallArt.Group(layout.Geometry, "Masked thief", Vector3.zero);
            root.gameObject.SetActive(false);
            Visual = MallPeople.Build(root, art, false, thief: true);
            Visual.Dress(0, art.Black, art.Black);
            agent = root.gameObject.AddComponent<NavMeshAgent>();
            agent.radius = .27f;
            agent.height = 1.82f;
            agent.angularSpeed = 610f;
            agent.acceleration = 19f;
            agent.stoppingDistance = .22f;
            agent.avoidancePriority = 30;
            walk = new MallAgentWalk(layout, agent);
            Enemy = MallEnemy.Bind(Visual, HostileKind.Thief, layout, health: health);
            shelf = savedShelf ?? target.Shop.NextBrowsePosition(out product);
            if (savedShelf.HasValue) product = target.Shop.DisplayPosition;
            State = stage;
            if (!NavMesh.SamplePosition(entry, out var start, 1.6f, NavMesh.AllAreas))
            {
                State = Stage.Gone;
                return;
            }
            root.position = start.position;
            root.gameObject.SetActive(true);
            if (stage == Stage.Fleeing) Visual.CarryPurchase(art.Mustard);
            if (stage == Stage.Grabbing) until = Time.time + grabTime;
            else SetRoute();
        }

        internal Vector3 Shelf => shelf;

        private void SetRoute()
        {
            if (!agent.isOnNavMesh) { State = Stage.Gone; return; }
            bool entering = State == Stage.Entering;
            agent.speed = entering ? 3.15f : State == Stage.Fleeing ? 4.65f : 3.1f;
            var destination = entering ? shelf : layout.VisitorExit(Position).position;
            if (!walk.TryAssign(destination, out float distance) &&
                !walk.TryAssign(entering ? Target.Shop.CheckoutPosition : layout.Exit.position, out distance))
            {
                State = Stage.Gone;
                return;
            }
            until = Time.time + 10f + 1.65f * distance / agent.speed;
        }

        internal void RefreshRoute()
        {
            if (!Visual.Down && State is Stage.Entering or Stage.Fleeing or Stage.Leaving)
                SetRoute();
        }

        internal bool Stop(Vector3 shove)
        {
            if (!Active) return false;
            if (agent.enabled) walk.Cancel();
            Visual.ClearPurchase();
            Visual.ClearProduct();
            if (!Visual.Down) Visual.KnockBack(shove);
            State = Stage.Stopped;
            until = Time.time + 1.1f;
            return true;
        }

        internal void Tick(MallPrototype mall)
        {
            if (Visual.Down || State is Stage.Gone or Stage.Escaped) return;
            if (!agent.isOnNavMesh) { State = Stage.Gone; return; }
            if (Visual.Walk(agent.velocity.magnitude, Time.deltaTime))
                mall.PlayVisitorFootstep(Position);
            if (State == Stage.Stopped)
            {
                if (Time.time < until) return;
                State = Stage.Leaving;
                SetRoute();
                return;
            }
            if (State == Stage.Grabbing)
            {
                Visual.BrowseProduct();
                if (Remaining < 1.5f) Visual.HoldProduct(art.Mustard);
                if (Time.time < until) return;
                Visual.ClearProduct();
                Visual.CarryPurchase(art.Mustard);
                State = Stage.Fleeing;
                SetRoute();
                return;
            }
            var progress = walk.Tick();
            if (progress == MallAgentWalkStatus.Failed || Time.time > until)
            {
                if (retries++ < 2) SetRoute();
                else State = Stage.Gone;
                return;
            }
            if (progress != MallAgentWalkStatus.Arrived) return;
            if (State == Stage.Entering)
            {
                Vector3 face = Vector3.ProjectOnPlane(product - Position, Vector3.up);
                if (face.sqrMagnitude > .01f) agent.transform.rotation = Quaternion.LookRotation(face);
                State = Stage.Grabbing;
                until = Time.time + 4.2f;
                retries = 0;
            }
            else State = State == Stage.Fleeing ? Stage.Escaped : Stage.Gone;
        }

        internal void Remove()
        {
            agent.gameObject.SetActive(false);
            Object.Destroy(agent.gameObject);
        }
    }
}

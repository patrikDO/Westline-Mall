using UnityEngine;
using UnityEngine.AI;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallGuard
    {
        private readonly NavMeshAgent agent;
        private readonly MallLayout layout;
        private readonly bool relief;
        internal Vector2Int Sector { get; private set; }
        internal bool Posted { get; private set; }
        internal bool Rotate => !Posted && Available && !patrolling && (stops >= 2 || failed >= 4);
        private int stops, failed;
        internal bool Responding { get; private set; }
        internal MallEnemy Threat { get; private set; }
        private float nextStrike, nextPlan, responseDeadline;
        private readonly MallPersonVisual visual;
        private readonly MallAgentWalk walk;
        private bool patrolling;
        internal bool Pursuing { get; private set; }
        private float pursueAt;
        internal bool OnDuty => agent.isActiveAndEnabled && agent.isOnNavMesh && !visual.Down;
        private readonly Vector3[] patrol;
        private int nextPoint;
        private float waitUntil;
        private float dispatchDeadline;
        private readonly bool onCall;
        private Vector3 entry;

        public MallTenant Assignment { get; private set; }
        public Vector3 Position => agent.transform.position;
        public bool Available => Assignment == null && !Pursuing && !Responding && OnDuty;

        public MallGuard(MallLayout layout, MallArt art, Vector3 patrolCenter, bool relief = false, bool onCall = false)
        {
            this.layout = layout;
            this.relief = relief;
            var geometry = layout.Geometry;
            this.onCall = onCall;
            var person = Group(geometry, onCall ? "Radio security" : relief ? "Relief patrol guard" : "Mall patrol guard", Vector3.zero);
            person.gameObject.SetActive(false);
            visual = MallPeople.Build(person, art, false);
            visual.Dress(relief ? 9 : 1, onCall ? art.Navy : relief ? art.Teal : art.Ink, art.Skin[relief ? 1 : 2]);
            visual.GuardCap(art);
            Block(visual.Uniform, "Security badge", new(-0.12f, 1.22f, 0.165f), new(0.085f, 0.10f, 0.026f), art.Mustard);
            var band = onCall ? art.BannerGold : relief ? art.Mint : art.BannerIce;
            Block(visual.Uniform, "Reflective stripe", new(0, 1.27f, -0.15f), new(0.46f, 0.047f, 0.02f), band);
            Block(visual.Uniform, "Team color", new(0, 1.075f, 0.164f), new(.44f,.038f,.026f),band);
            Block(visual.LeftArm, "Armband", new(-.009f,-.211f,0), new(.19f,.082f,.2f),band);
            art.Lettering(visual.Uniform, onCall ? "RESPONSE" : relief ? "BRAVO" : "ALPHA",
                new(0, 1.083f, -.16f), .012f, band.color);
            Block(visual.Uniform, "Duty belt", new(0, .89f, 0), new(.51f, .086f, .32f), art.Black);
            Block(visual.Uniform, "Radio", new(.153f, 1.29f, .158f), new(.09f, .145f, .055f), art.Black);
            Block(visual.Uniform, "Antenna", new(.168f, 1.40f, .158f), new(.018f, .091f, .02f), art.Black);
            art.Lettering(visual.Uniform, "SECURITY", new(0, 1.185f, -0.153f), 0.011f, art.Cream.color);
            agent = person.gameObject.AddComponent<NavMeshAgent>();
            agent.radius = 0.29f;
            agent.height = 1.85f;
            agent.speed = onCall ? 5.8f : 2.75f;
            agent.acceleration = onCall ? 22f : 10f;
            agent.angularSpeed = 460f;
            agent.stoppingDistance = 0.25f;
            agent.avoidancePriority = relief ? 25 : 24;
            walk = new MallAgentWalk(layout, agent);
            patrol = new Vector3[4];
            SetSector(layout.CellAt(patrolCenter), false);
        }

        internal void SetSector(Vector2Int cell, bool posted)
        {
            if (onCall || !layout.TryGetSectionCenter(cell, out var center)) return;
            Sector = cell;
            Posted = posted;
            var space = layout.Geometry;
            patrol[0] = center + space.TransformVector(new Vector3(4.75f, 0, 18f));
            patrol[1] = center + space.TransformVector(new Vector3(18f, 0, -4.75f));
            patrol[2] = center + space.TransformVector(new Vector3(-4.75f, 0, -18f));
            patrol[3] = center + space.TransformVector(new Vector3(-18f, 0, 4.75f));
            nextPoint = relief ? 2 : 0;
            if (agent.isActiveAndEnabled)
                for (int i = 0; i < patrol.Length; i++)
                    if ((patrol[i] - Position).sqrMagnitude < (patrol[nextPoint] - Position).sqrMagnitude)
                        nextPoint = i;
            stops = failed = 0;
            if (Assignment != null || Pursuing || Responding) return;
            if (OnDuty) walk.Cancel();
            patrolling = false;
            waitUntil = 0f;
        }

        internal MallCheckpoint.Patrol Capture(int issue = 0) => new()
        {
            Present = true, Posted = Posted, Cell = Sector, Position = Position, Report = Assignment?.TenantId,
            Chasing = Pursuing, Responding = Responding && Threat != null && Threat.Dangerous,
            Mutant = Threat != null && Threat.Kind == HostileKind.Mutant,
            Target = Threat != null ? Threat.transform.position : default, RadioIssue = issue
        };

        internal void RestorePosition(Vector3 saved)
        {
            // The walkway between linked sections is valid, including the half-metre seam.
            if (OnDuty && layout.HasSection(layout.CellAt(saved)) &&
                NavMesh.SamplePosition(saved, out var floor, 1.1f, NavMesh.AllAreas))
                agent.Warp(floor.position);
        }

        public bool Enlist(Vector3 position)
        {
            if (!NavMesh.SamplePosition(position, out var floor, 1.05f, NavMesh.AllAreas))
                return false;
            agent.transform.position = floor.position;
            agent.gameObject.SetActive(true);
            if (agent.isOnNavMesh)
                return true;
            agent.gameObject.SetActive(false);
            return false;
        }

        public bool Summon(MallTenant tenant, Vector3 position)
        {
            if (!onCall || Assignment != null || Pursuing || Responding || visual.Down) return false;
            // Reuse a responder who has already finished and is walking out.
            Leave();
            if (!Enlist(position)) return false;
            entry = Position;
            if (Dispatch(tenant)) return true;
            Leave();
            return false;
        }

        internal bool SummonForChase(Vector3 spawn)
        {
            if (!onCall || Assignment != null || Pursuing || Responding || visual.Down) return false;
            Leave();
            if (!Enlist(spawn)) return false;
            entry = Position;
            Pursuing = true;
            return true;
        }

        internal float DistanceTo(Vector3 point) =>
            Available && MallWalkRoute.TryPlan(agent, point, out _, out _, out float length)
                ? length : float.PositiveInfinity;

        internal bool Chase(MallThief thief)
        {
            if (!Available || !thief.Active || !walk.TryAssign(thief.Position, out _)) return false;
            Pursuing = true;
            patrolling = false;
            pursueAt = 0;
            agent.speed = 6.3f;
            agent.acceleration = 24f;
            return true;
        }

        internal bool Intercept(MallThief thief)
        {
            if (!OnDuty || Assignment != null || Responding || !thief.Active) return false;
            var offset = thief.Position - Position;
            float distance = offset.sqrMagnitude;
            bool clear = distance < 16f * 16f &&
                !Physics.Linecast(Position + Vector3.up * 1.25f, thief.Position + Vector3.up * 1.25f,
                    1 << 0, QueryTriggerInteraction.Ignore);
            if (!Pursuing && !clear) return false;
            if (clear && distance < 1.55f * 1.55f)
            {
                if (offset.sqrMagnitude > .01f) agent.transform.rotation = Quaternion.LookRotation(offset);
                return thief.Stop(offset.normalized * 3.4f + Vector3.up * 2.6f);
            }
            if (Time.time < pursueAt) return false;
            pursueAt = Time.time + .22f;
            agent.speed = 6.3f;
            agent.acceleration = 24f;
            if (walk.TryAssign(thief.Position, out _))
            {
                Pursuing = true;
                patrolling = false;
            }
            else EndPursuit();
            return false;
        }

        internal bool Respond(MallEnemy threat, Vector3? entryPoint = null)
        {
            if (threat == null || !threat.Dangerous || Pursuing || Responding || Assignment != null || visual.Down)
                return false;
            if (onCall)
            {
                if (!entryPoint.HasValue) return false;
                Leave();
                if (!Enlist(entryPoint.Value)) return false;
                entry = Position;
            }
            if (!OnDuty || !walk.TryAssign(threat.transform.position, out var length))
            {
                if (onCall) Leave();
                return false;
            }
            Responding = true;
            Threat = threat;
            patrolling = false;
            agent.speed = 6.3f;
            agent.acceleration = 24f;
            nextPlan = Time.time + .24f;
            nextStrike = 0;
            responseDeadline = Time.time + length / agent.speed + 12f;
            return true;
        }

        // Run the approach on the navmesh. Only an unobstructed, close-range strike can land.
        internal bool Protect(bool trading)
        {
            if (!Responding) return false;
            bool stopped = false;
            if (trading && Threat != null && Threat.Dangerous && Time.time < responseDeadline)
            {
                if (!OnDuty) return false;
                var offset = Threat.transform.position - Position;
                if (offset.sqrMagnitude <= 1.8f * 1.8f && !Physics.Linecast(Position + Vector3.up,
                    Threat.transform.position + Vector3.up, 1 << 0, QueryTriggerInteraction.Ignore))
                {
                    var forward = Vector3.ProjectOnPlane(offset, Vector3.up).normalized;
                    if (forward != Vector3.zero) agent.transform.rotation = Quaternion.LookRotation(forward);
                    if (Time.time < nextStrike) return false;
                    if (!Threat.Hit(55, forward * 3.5f + Vector3.up * 2.8f, false)) return false;
                    nextStrike = Time.time + .76f;
                    if (!Threat.Out) return false;
                    stopped = true;
                }
                else
                {
                    if (Time.time < nextPlan) return false;
                    nextPlan = Time.time + .24f;
                    if (walk.TryAssign(Threat.transform.position, out _)) return false;
                }
            }
            if (OnDuty) walk.Cancel();
            Responding = false;
            Threat = null;
            EndPursuit();
            return stopped;
        }

        internal void EndPursuit()
        {
            if (Pursuing && OnDuty) walk.Cancel();
            Pursuing = false;
            patrolling = false;
            agent.speed = onCall ? 5.8f : 2.75f;
            agent.acceleration = onCall ? 22f : 10f;
            waitUntil = Time.time + 1.2f;
            pursueAt = 0f;
        }

        private void Leave()
        {
            if (agent.isActiveAndEnabled)
            {
                walk.Cancel();
                agent.gameObject.SetActive(false);
            }
            patrolling = false;
            Assignment = null;
        }

        public bool Dispatch(MallTenant tenant)
        {
            if (!Available)
                return false;

            // Stop close enough to speak to the owner without competing for their standing position.
            var owner = tenant.Shop.TenantSpot;
            if (!walk.TryAssign(owner.position + owner.forward * 0.95f, out float routeLength) &&
                !walk.TryAssign(owner.position + owner.right * 0.95f, out routeLength) &&
                !walk.TryAssign(owner.position - owner.right * 0.95f, out routeLength))
                return false;
            patrolling = false;
            Assignment = tenant;
            dispatchDeadline = Time.time + 15f + routeLength / agent.speed;
            return true;
        }

        public void RefreshRoute()
        {
            if (!agent.gameObject.activeSelf)
                return;
            if (!agent.isOnNavMesh)
            {
                agent.enabled = false;
                if (NavMesh.SamplePosition(agent.transform.position, out var floor, 1.05f, NavMesh.AllAreas))
                    agent.transform.position = floor.position;
                agent.enabled = true;
            }
            if (Pursuing || Responding) { pursueAt = nextPlan = 0; return; }
            if (onCall && (!agent.isOnNavMesh || Assignment == null))
            {
                Leave();
                return;
            }
            if (Assignment != null)
            {
                var report = Assignment;
                Assignment = null;
                if (report.Shop.isActiveAndEnabled && Dispatch(report))
                    return;
            }
            walk.Cancel();
            patrolling = false;
        }

        public MallTenant Tick()
        {
            if (visual.Down || !agent.isActiveAndEnabled) return null;
            if (!agent.isOnNavMesh)
            {
                if (onCall) Leave();
                return null;
            }
            visual.Walk(agent.velocity.magnitude, Time.deltaTime);
            if (Time.time < nextStrike && Time.time > nextStrike - .76f)
                visual.GuardStrike((Time.time - nextStrike + .76f) / .76f);
            if (Pursuing || Responding)
            {
                walk.Tick();
                return null;
            }

            if (Assignment != null)
            {
                var status = walk.Tick();
                if (status == MallAgentWalkStatus.Failed || Time.time >= dispatchDeadline)
                {
                    Assignment = null;
                    walk.Cancel();
                    waitUntil = Time.time + 0.7f;
                    return null;
                }
                if (status == MallAgentWalkStatus.Moving)
                    return null;
                var finished = Assignment;
                Assignment = null;
                var direction = Vector3.ProjectOnPlane(finished.Shop.TenantSpot.position - Position, Vector3.up);
                if (direction.sqrMagnitude > 0.01f)
                    agent.transform.rotation = Quaternion.LookRotation(direction);
                waitUntil = Time.time + 1.2f;
                return finished;
            }

            if (onCall)
            {
                if (Time.time < waitUntil) return null;
                if (!patrolling)
                {
                    patrolling = walk.TryAssign(entry, out float distance);
                    dispatchDeadline = Time.time + distance / agent.speed + 5f;
                }
                if (!patrolling || Time.time >= dispatchDeadline || walk.Tick() != MallAgentWalkStatus.Moving)
                    Leave();
                return null;
            }

            if (patrolling)
            {
                var status = walk.Tick();
                if (status == MallAgentWalkStatus.Moving && Time.time < dispatchDeadline) return null;
                if (status == MallAgentWalkStatus.Arrived) stops++;
                else { walk.Cancel(); failed++; }
                patrolling = false;
                if (Rotate) return null;
            }
            if (Time.time >= waitUntil)
            {
                agent.speed = layout.CellAt(Position) == Sector ? 2.75f : 4.8f;
                var waypoint = patrol[nextPoint];
                nextPoint = (nextPoint + 1) % patrol.Length;
                if (NavMesh.SamplePosition(waypoint, out var floor, 4f, NavMesh.AllAreas) &&
                    walk.TryAssign(floor.position, out var length))
                {
                    patrolling = true;
                    dispatchDeadline = Time.time + length / agent.speed + 10f;
                }
                else failed++;
                waitUntil = Time.time + .7f;
            }
            return null;
        }

        public void Cancel(MallTenant tenant)
        {
            if (Assignment != tenant)
                return;
            Assignment = null;
            walk.Cancel();
            waitUntil = Time.time + 0.5f;
        }

    }
}

using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    // Spawn the physical skeleton only while airborne. The gameplay root remains on a valid path.
    [DisallowMultipleComponent]
    internal sealed class MallKnockdown : MonoBehaviour
    {
        private const float RiseTime = 1.08f;
        private NavMeshAgent agent;
        private MallCustomer shopper;
        private MallTenant tenant;
        private MallServiceRobot robot;
        private Collider space, interaction;
        private bool restoreSpace, restoreTrigger, mobile, faceUp;
        private Transform[] bones;
        private Rigidbody[] bodies;
        private Quaternion[] fallen;
        private Transform simulation;
        private Vector3 rest, landing, fallenPivot, start;
        private Quaternion facing, standing;
        private float launchedAt, riseAt, restTime;
        internal void StayDown(float duration) => restTime = Mathf.Max(restTime, duration);
        internal bool Rising => isActiveAndEnabled && simulation == null;

        internal void Bind(Collider capsule, Transform[] parts)
        {
            space = capsule;
            bones = parts;
            rest = bones[0].localPosition;
            fallen = new Quaternion[parts.Length];
            agent = GetComponent<NavMeshAgent>();
            shopper = GetComponent<MallCustomer>();
            tenant = GetComponent<MallTenant>();
            robot = GetComponent<MallServiceRobot>();
            interaction = GetComponent<Collider>();
        }

        internal void Launch(Vector3 velocity)
        {
            enabled = true;
            launchedAt = Time.time;
            start = transform.position;
            facing = transform.rotation;
            mobile = agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
            if (mobile) agent.isStopped = true;
            restoreSpace = space != null && space.enabled;
            restoreTrigger = interaction != null && interaction.isTrigger && interaction.enabled;
            if (restoreSpace) space.enabled = false;
            if (restoreTrigger) interaction.enabled = false;

            // Anchored jobs have to stay close to their counters.
            float variation = Mathf.Sin(start.x * 4.1f + start.z * 1.7f);
            float roll = Mathf.Sin(start.x * 1.79f - start.z * 2.6f);
            restTime = 1.45f + .2f * variation;
            velocity.y *= 1f + .12f * variation;
            if (!mobile) velocity *= .48f;
            simulation = new GameObject("Impact physics").transform;
            bodies = new Rigidbody[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                var pivot = MallArt.Group(simulation, bones[i].name, Vector3.zero);
                pivot.SetPositionAndRotation(bones[i].position, bones[i].rotation);
                pivot.gameObject.layer = 2;
                var body = bodies[i] = pivot.gameObject.AddComponent<Rigidbody>();
                body.solverIterations = 12;
                body.solverVelocityIterations = 4;
                body.maxDepenetrationVelocity = 3.5f;
                body.linearDamping = .28f;
                body.angularDamping = 1.1f;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                if (robot != null || i == 0)
                {
                    var box = pivot.gameObject.AddComponent<BoxCollider>();
                    box.center = Vector3.up * .28f;
                    box.size = robot != null ? new(.78f, .75f, .63f) : new(.43f, .59f, .3f);
                    body.mass = 24f;
                }
                else if (i == 1)
                {
                    var head = pivot.gameObject.AddComponent<SphereCollider>();
                    head.center = Vector3.up * .23f;
                    head.radius = .21f;
                    body.mass = 5f;
                }
                else
                {
                    float length = i is 4 or 5 ? .36f : .5f;
                    var limb = pivot.gameObject.AddComponent<CapsuleCollider>();
                    limb.radius = i < 4 ? .087f : .10f;
                    limb.height = length;
                    limb.center = Vector3.down * (length * .5f);
                    body.mass = i < 4 ? 3.4f : i < 6 ? 7f : 4f;
                }

                if (i > 0)
                {
                    var joint = pivot.gameObject.AddComponent<CharacterJoint>();
                    joint.connectedBody = bodies[i >= 6 ? i - 2 : 0];
                    joint.axis = Vector3.right;
                    joint.swingAxis = Vector3.forward;
                    joint.enableProjection = true;
                    joint.projectionDistance = .035f;
                    joint.projectionAngle = 10;
                    joint.lowTwistLimit = new SoftJointLimit { limit = i >= 6 ? -3 : i == 1 ? -30 : -82 };
                    joint.highTwistLimit = new SoftJointLimit { limit = i >= 6 ? 106 : i == 1 ? 38 : i <= 3 ? 72 : 35 };
                    joint.swing1Limit = new SoftJointLimit { limit = i >= 6 ? 7 : i is 2 or 3 ? 72 : 32 };
                    joint.swing2Limit = new SoftJointLimit { limit = i >= 6 ? 8 : 30 };
                }
                Vector3 axis = Vector3.Cross(Vector3.up, velocity.normalized);
                float hand = i == 2 ? -1f : i == 3 ? 1f : 0f;
                body.linearVelocity = velocity * (i < 2 ? 1.09f : i >= 6 ? .77f : .96f) +
                    (transform.right * hand + Vector3.up * Mathf.Abs(hand * roll)) * 1.7f;
                body.angularVelocity = axis * ((i < 2 ? 3.4f : 1.4f) + variation) + Vector3.up * (roll * 2.4f)
                    + velocity.normalized * (variation * 2.3f + hand * 3.25f);
            }
            // Keep contact with scenery and other bodies but don't let overlapping sleeves fight the torso.
            for (int i = 0; i < bodies.Length; i++)
                for (int j = 0; j < i; j++)
                    Physics.IgnoreCollision(bodies[i].GetComponent<Collider>(), bodies[j].GetComponent<Collider>());
        }

        private void LateUpdate()
        {
            if (Time.timeScale <= 0f || Time.deltaTime <= 0f) return;
            if (mobile && agent.isOnNavMesh) agent.isStopped = true;
            if (simulation != null)
            {
                bones[0].position = bodies[0].position;
                for (int i = 0; i < bones.Length; i++) bones[i].rotation = bodies[i].rotation;
                float elapsed = Time.time - launchedAt;
                if (elapsed < restTime || elapsed < 2.1f && bodies[0].linearVelocity.sqrMagnitude > .95f) return;
                BeginRise();
            }
            float progress = (Time.time - riseAt) / RiseTime;
            if (progress >= 1f)
            {
                Recover();
                return;
            }
            if (robot != null)
            {
                float t = Mathf.SmoothStep(0, 1, progress);
                bones[0].SetPositionAndRotation(Vector3.Lerp(fallenPivot, landing + rest, t) +
                    Vector3.up * (.34f * Mathf.Sin(t * Mathf.PI)), Quaternion.Slerp(fallen[0], facing, t));
                return;
            }
            StandUp(progress);
        }

        private void BeginRise()
        {
            riseAt = Time.time;
            fallenPivot = bones[0].position;
            faceUp = bones[0].forward.y > 0;
            Vector3 forward = Vector3.ProjectOnPlane(bones[0].up, Vector3.up) * (faceUp ? -1f : 1f);
            standing = forward.sqrMagnitude < .05f ? facing : Quaternion.LookRotation(forward);
            fallen[0] = bones[0].rotation;
            for (int i = 1; i < bones.Length; i++) fallen[i] = bones[i].localRotation;
            RemoveSimulation();

            landing = start;
            if (!mobile) return;
            // Prefer the landing point. Back up along the flight if it ended on a bench or outside the walkable mesh.
            var path = new NavMeshPath();
            for (int i = 0; i <= 10; i++)
            {
                var point = Vector3.Lerp(fallenPivot, start, i / 10f);
                point.y = start.y;
                if (!NavMesh.SamplePosition(point, out var hit, 1.1f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete ||
                    Physics.CheckCapsule(hit.position + Vector3.up * .34f, hit.position + Vector3.up * 1.48f,
                        .24f, 1 << 0, QueryTriggerInteraction.Ignore)) continue;
                landing = hit.position;
                break;
            }
        }

        private void StandUp(float t)
        {
            // Roll to a supported sit or push-up, plant one foot, shift weight and straighten.
            float brace = Mathf.SmoothStep(0, 1, t / .36f);
            float kneel = Mathf.SmoothStep(0, 1, (t - .29f) / .35f);
            float rise = Mathf.SmoothStep(0, 1, (t - .58f) / .42f);
            float pitch = Mathf.Lerp(faceUp ? -30 : 59, 28, kneel) * (1f - rise);
            Quaternion upright = Quaternion.Slerp(standing, mobile ? standing : facing, rise);
            bones[0].rotation = Quaternion.Slerp(fallen[0], upright * Quaternion.Euler(pitch, 0, 0), brace);
            Pose(1, Mathf.Lerp(faceUp ? 22 : -27, -12, kneel));
            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? -1f : 1f;
                Pose(2 + side, Mathf.Lerp(faceUp ? 62 : -68, -47 - sign * 16, kneel), sign * 21);
                Pose(4 + side, Mathf.Lerp(faceUp ? -58 : -61, side == 0 ? -105 : -54, kneel), sign * 12);
                Pose(6 + side, Mathf.Lerp(faceUp ? 69 : 91, side == 0 ? 81 : 94, kneel));
            }
            float height = .22f;
            for (int i = 6; i <= 7; i++)
                height = Mathf.Max(height, bones[0].position.y - bones[i].TransformPoint(0, -.50f, .055f).y);
            float shift = Mathf.SmoothStep(0, 1, t / .68f);
            Vector3 point = landing + Vector3.up * Mathf.Lerp(height, rest.y, rise);
            point += upright * Vector3.forward * ((faceUp ? .16f : -.12f) * (1f - kneel));
            bones[0].position = Vector3.Lerp(fallenPivot, point, shift);
            bones[0].position += Vector3.up * (Mathf.Max(0, landing.y + height - bones[0].position.y) * brace);

            void Pose(int index, float angle, float spread = 0)
            {
                float strength = 1f - rise;
                bones[index].localRotation = Quaternion.Slerp(fallen[index],
                    Quaternion.Euler(angle * strength, 0, spread * strength), brace);
            }
        }

        private void Recover()
        {
            if (mobile && agent.isOnNavMesh)
            {
                var goal = agent.destination;
                bool walking = agent.hasPath || agent.pathPending;
                if (agent.Warp(landing))
                    transform.rotation = robot == null ? standing : facing;
                agent.isStopped = false;
                if (walking && float.IsFinite(goal.sqrMagnitude)) agent.SetDestination(goal);
            }
            float elapsed = Time.time - launchedAt;
            enabled = false;
            if (tenant != null) tenant.ResumeAfterFall();
            if (shopper != null) shopper.ResumeAfterFall(elapsed);
            if (robot != null) robot.RefreshRoute();
        }

        private void RemoveSimulation()
        {
            if (simulation == null) return;
            simulation.gameObject.SetActive(false);
            Destroy(simulation.gameObject);
            simulation = null;
            bodies = null;
        }

        private void OnDisable()
        {
            RemoveSimulation();
            if (bones == null) return;
            if (bones[0] != null) bones[0].localPosition = rest;
            foreach (var bone in bones)
                if (bone != null) bone.localRotation = Quaternion.identity;
            if (restoreSpace && space != null) space.enabled = true;
            if (restoreTrigger && interaction != null) interaction.enabled = true;
            if (mobile && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh) agent.isStopped = false;
            enabled = false;
        }
    }
}

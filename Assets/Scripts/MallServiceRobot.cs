using UnityEngine;
using UnityEngine.AI;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallServiceRobot : MonoBehaviour
    {
        private NavMeshAgent motion;
        private Transform body;
        private Transform head;
        private Vector3[] route;
        private int nextPoint;
        private float waitUntil;

        internal MallTenant Tenant { get; private set; }

        internal static MallServiceRobot Spawn(MallTenant owner, MallLayout layout, MallArt art)
        {
            if (!NavMesh.SamplePosition(owner.Shop.CheckoutPosition, out var floor, 0.70f, NavMesh.AllAreas))
                return null;

            bool research = owner.Shop.Kind == ShopKind.ResearchLab;
            string name = research ? "Research rover" : "Service robot";
            var root = Group(layout.Geometry, $"{name} {owner.Bay.Address}", layout.Geometry.InverseTransformPoint(floor.position));
            var robot = root.gameObject.AddComponent<MallServiceRobot>();
            robot.Tenant = owner;
            robot.body = Group(root, "Motor housing", new(0, 0.10f, 0));
            Block(robot.body, "Battery case", new(0, 0.27f, 0), new(0.63f, 0.53f, 0.56f), research ? art.Packaging[3] : art.Teal);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(robot.body, "Tread cover", new(side * 0.31f, 0.05f, 0), new(0.22f, 0.15f, 0.60f), art.Ink);
                Block(robot.body, "Corner bumper", new(side * 0.26f, 0.16f, 0.29f), new(0.10f, 0.19f, 0.10f), art.Mustard);
            }
            robot.head = Group(robot.body, "Scanner head", new(0, 0.62f, 0));
            Block(robot.head, "Scanner case", Vector3.zero, new(0.52f, 0.24f, 0.39f), art.Cream);
            Block(robot.head, "Fault indicator", new(0, 0.017f, 0.201f), new(0.35f, 0.13f, 0.031f), art.Coral);
            if (research)
            {
                Shape(PrimitiveType.Cylinder, robot.head, "Research rangefinder", new(0, 0.144f, 0.017f),
                    new(0.40f, 0.045f, 0.40f), art.Mint);
                Block(robot.body, "White research stripe", new(0, 0.40f, -0.288f), new(0.46f, 0.09f, 0.026f), art.Cream);
            }
            var target = MallOffice.InteractionTarget(root, new(0.98f, 0.98f, 0.94f));
            target.center = new Vector3(0, 0.5f, 0);

            robot.motion = root.gameObject.AddComponent<NavMeshAgent>();
            robot.motion.speed = 1.45f;
            robot.motion.acceleration = 6f;
            robot.motion.angularSpeed = 240f;
            robot.motion.radius = 0.32f;
            robot.motion.height = 0.95f;
            robot.motion.stoppingDistance = 0.29f;
            robot.motion.avoidancePriority = 31;
            var frontage = owner.Bay.Frontage;
            Vector2Int cell = layout.CellAt(frontage.position);
            robot.route = new[]
            {
                frontage.position - frontage.forward * 2.0f,
                layout.Geometry.TransformPoint(new Vector3(cell.x * MallLayout.SectionSize, 0, cell.y * MallLayout.SectionSize)),
                frontage.position - frontage.forward * 2.6f + frontage.right * 2.4f
            };
            return robot;
        }

        internal void RefreshRoute()
        {
            if (!motion.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var floor, 0.75f, NavMesh.AllAreas))
            {
                motion.enabled = false;
                transform.position = floor.position;
                motion.enabled = true;
            }
            if (motion.isOnNavMesh)
                motion.ResetPath();
            waitUntil = Time.time;
        }

        private MallKnockdown knockdown;
        internal bool KnockBack(Vector3 velocity)
        {
            if (knockdown != null && knockdown.isActiveAndEnabled) return false;
            if (knockdown == null)
            {
                knockdown = gameObject.AddComponent<MallKnockdown>();
                knockdown.Bind(null, new[] { body });
            }
            knockdown.Launch(velocity * .82f);
            return true;
        }

        private void Update()
        {
            if (knockdown != null && knockdown.isActiveAndEnabled) return;
            body.localPosition = new Vector3(0, 0.10f + Mathf.Sin(Time.time * 5f) * 0.022f, 0);
            head.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 7f) * 9f, Mathf.Sin(Time.time * 2.1f) * 26f, 0);
            if (!motion.isOnNavMesh || motion.pathPending || Time.time < waitUntil ||
                motion.hasPath && motion.pathStatus == NavMeshPathStatus.PathComplete && motion.remainingDistance > 0.42f)
                return;

            Vector3 point = route[nextPoint++ % route.Length];
            if (NavMesh.SamplePosition(point, out var floor, 0.85f, NavMesh.AllAreas))
                motion.SetDestination(floor.position);
            waitUntil = Time.time + 0.9f;
        }
    }
}

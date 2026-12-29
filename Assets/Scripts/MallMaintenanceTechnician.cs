using UnityEngine;
using UnityEngine.AI;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallMaintenanceTechnician
    {
        private const float RepairSeconds = 8f;
        private readonly Vector3 home;
        private readonly NavMeshAgent agent;
        private readonly MallPersonVisual visual;
        private readonly MallAgentWalk walk;
        private bool returningHome;
        private float arrivalDeadline;
        private float repairEndsAt;

        internal MallDemoRobot Assignment { get; private set; }
        internal bool Repairing => repairEndsAt > 0f;
        internal int SecondsLeft => Mathf.Max(0, Mathf.CeilToInt(repairEndsAt - Time.time));

        internal MallMaintenanceTechnician(MallLayout layout, MallArt art, Vector3 home)
        {
            var geometry = layout.Geometry;
            this.home = home;
            var person = Group(geometry, "Robotics technician", geometry.InverseTransformPoint(home));
            person.gameObject.SetActive(false);
            visual = MallPeople.Build(person, art, false);
            visual.Dress(7, art.Packaging[4], art.Skin[2]);
            Block(visual.Uniform, "Maintenance badge", new(-0.115f, 1.225f, 0.163f), new(0.09f, 0.084f, 0.02f), art.Mustard);
            var kit = Group(visual.LeftArm, "Service meter", new(-0.025f, -0.47f, 0.08f));
            Block(kit, "Meter shell", Vector3.zero, new(0.12f, 0.23f, 0.162f), art.Ink);
            Block(kit, "Meter dial", new(-0.065f, 0.028f, 0.015f), new(0.022f, 0.093f, 0.069f), art.Mint);
            agent = person.gameObject.AddComponent<NavMeshAgent>();
            agent.radius = 0.28f;
            agent.height = 1.82f;
            // Leave time for the player to reach a reported fault first.
            agent.speed = 1.05f;
            agent.acceleration = 4f;
            agent.angularSpeed = 460f;
            agent.stoppingDistance = 0.25f;
            agent.avoidancePriority = 28;
            walk = new MallAgentWalk(layout, agent);
        }

        internal bool Enlist()
        {
            if (!NavMesh.SamplePosition(home, out var floor, 1.05f, NavMesh.AllAreas))
                return false;
            agent.transform.position = floor.position;
            agent.gameObject.SetActive(true);
            if (agent.isOnNavMesh)
                return true;
            agent.gameObject.SetActive(false);
            return false;
        }

        internal bool Dispatch(MallDemoRobot robot)
        {
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh || Assignment != null || robot == null || !robot.Faulted)
                return false;
            var floor = robot.transform.position;
            floor.y = home.y;
            if (!walk.TryAssign(floor - robot.transform.forward * 1.42f, out float route) &&
                !walk.TryAssign(floor + robot.transform.right * 1.42f, out route) &&
                !walk.TryAssign(floor - robot.transform.right * 1.42f, out route))
                return false;
            returningHome = false;
            Assignment = robot;
            agent.updateRotation = true;
            arrivalDeadline = Time.time + route / agent.speed + 15f;
            return true;
        }

        internal void RefreshRoute()
        {
            if (!agent.gameObject.activeSelf)
                return;
            if (!agent.isOnNavMesh && NavMesh.SamplePosition(agent.transform.position, out var floor, 1.05f, NavMesh.AllAreas))
            {
                agent.enabled = false;
                agent.transform.position = floor.position;
                agent.enabled = true;
            }
            if (Assignment != null)
            {
                var job = Assignment;
                Assignment = null;
                repairEndsAt = 0f;
                if (!Dispatch(job))
                    SendHome();
            }
            else
                SendHome();
        }

        internal void Cancel()
        {
            if (Assignment != null)
                SendHome();
        }

        internal MallDemoRobot Tick(bool canRepair, bool reserved)
        {
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
                return null;
            if (visual.Down) return null;
            visual.Walk(agent.velocity.magnitude, Time.deltaTime);
            if (Assignment == null)
            {
                if (returningHome)
                    returningHome = walk.Tick() == MallAgentWalkStatus.Moving;
                return null;
            }

            var status = walk.Tick();
            if (reserved)
            {
                // Keep walking, but leave the meter to the player until the run ends.
                arrivalDeadline += Time.deltaTime;
                if (Repairing) repairEndsAt += Time.deltaTime;
                return null;
            }
            if (!canRepair)
                return null;
            if (status == MallAgentWalkStatus.Failed || status == MallAgentWalkStatus.Moving && Time.time >= arrivalDeadline)
            {
                SendHome();
                return null;
            }
            if (status == MallAgentWalkStatus.Moving)
                return null;

            if (repairEndsAt == 0f)
            {
                repairEndsAt = Time.time + RepairSeconds;
                agent.updateRotation = false;
            }
            Vector3 look = Vector3.ProjectOnPlane(Assignment.transform.position - agent.transform.position, Vector3.up);
            if (look.sqrMagnitude > 0.01f)
                agent.transform.rotation = Quaternion.RotateTowards(agent.transform.rotation, Quaternion.LookRotation(look), 420f * Time.deltaTime);
            visual.Work(0.42f + 0.35f * Mathf.Sin(Time.time * 8f));
            if (Time.time < repairEndsAt)
                return null;

            var finished = Assignment;
            SendHome();
            return finished;
        }

        private void SendHome()
        {
            Assignment = null;
            repairEndsAt = 0f;
            returningHome = false;
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
                return;
            agent.updateRotation = true;
            walk.Cancel();
            returningHome = walk.TryAssign(home, out _);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    internal sealed class MallWalkRoute
    {
        private NavMeshPath path;
        private Vector3? target;
        private IReadOnlyList<Vector3> corners = Array.Empty<Vector3>();
        private readonly List<Vector3> connectedCorners = new();
        private float refreshAt;
        private Vector3 plannedFrom;
        internal IReadOnlyList<Vector3> Corners => corners;

        internal static bool TryAssign(NavMeshAgent agent, Vector3 position, out float length)
        {
            return TryPlan(agent, position, out var path, out _, out length) && agent.SetPath(path);
        }

        internal static bool TryPlan(NavMeshAgent agent, Vector3 position, out NavMeshPath path, out Vector3 floor,
            out float length, float sampleRadius = 0.70f)
        {
            path = new NavMeshPath();
            return TryPlan(agent, position, path, out floor, out length, sampleRadius);
        }

        internal static bool TryPlan(NavMeshAgent agent, Vector3 position, NavMeshPath path, out Vector3 floor,
            out float length, float sampleRadius = 0.70f)
        {
            length = 0f;
            floor = default;
            if (!agent.isOnNavMesh || !NavMesh.SamplePosition(position, out var target, sampleRadius, NavMesh.AllAreas))
                return false;

            floor = target.position;
            if (!agent.CalculatePath(target.position, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;

            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
                length += Vector3.Distance(corners[i - 1], corners[i]);
            return true;
        }

        internal static bool HasPath(Vector3 origin, Vector3 destination, NavMeshPath path = null)
        {
            if (!NavMesh.SamplePosition(origin, out var start, 0.8f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(destination, out var end, 0.8f, NavMesh.AllAreas))
                return false;

            path ??= new NavMeshPath();
            return NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete;
        }

        internal bool Read(Vector3 origin, Vector3 heading, Vector3? destination, MallLayout layout, out float angle, out float distance)
        {
            angle = 0f;
            distance = -1f;
            if (destination == null)
            {
                target = null;
                return false;
            }

            if (!target.HasValue || (target.Value - destination.Value).sqrMagnitude > 2.25f ||
                (plannedFrom - origin).sqrMagnitude > 49f || Time.unscaledTime >= refreshAt)
            {
                // Long grapples and teleports can skip an entire turn between refreshes.
                plannedFrom = origin;
                target = destination;
                refreshAt = Time.unscaledTime + 0.35f;
                path ??= new NavMeshPath();
                corners = Array.Empty<Vector3>();
                if (NavMesh.SamplePosition(origin, out var start, 2.5f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(destination.Value, out var end, 1.25f, NavMesh.AllAreas))
                {
                    if (NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                        path.status == NavMeshPathStatus.PathComplete)
                        corners = path.corners;
                    else if (layout.TryBuildSectionRoute(start.position, end.position, out _, connectedCorners))
                        corners = connectedCorners;
                }
            }

            if (corners.Count == 0)
                return false;

            distance = 0f;
            Vector3 previous = origin;
            Vector3 turn = Vector3.zero;
            for (int i = 1; i < corners.Count; i++)
            {
                Vector3 corner = corners[i];
                distance += Vector3.ProjectOnPlane(corner - previous, Vector3.up).magnitude;
                previous = corner;
                if (turn == Vector3.zero)
                {
                    Vector3 toward = Vector3.ProjectOnPlane(corner - origin, Vector3.up);
                    if (toward.sqrMagnitude >= 2.56f)
                        turn = toward;
                }
            }

            if (turn == Vector3.zero)
                return false;
            angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(heading, Vector3.up), turn, Vector3.up);
            return true;
        }
    }

    internal enum MallAgentWalkStatus { Moving, Arrived, Failed }

    internal sealed class MallAgentWalk
    {
        private readonly MallLayout layout;
        private readonly NavMeshAgent agent;
        private readonly List<Vector3> corners = new();
        private Vector3[] waypoints;
        private int nextWaypoint;

        internal MallAgentWalk(MallLayout layout, NavMeshAgent agent)
        {
            this.layout = layout;
            this.agent = agent;
        }

        internal bool TryAssign(Vector3 destination, out float length)
        {
            if (MallWalkRoute.TryAssign(agent, destination, out length))
            {
                waypoints = null;
                return true;
            }

            length = 0f;
            if (!layout.TryBuildSectionRoute(agent.transform.position, destination, out var route, corners) ||
                !MallWalkRoute.TryAssign(agent, route[0], out _))
                return false;

            waypoints = route;
            nextWaypoint = 1;
            Vector3 previous = agent.transform.position;
            foreach (var corner in corners)
            {
                length += Vector3.Distance(previous, corner);
                previous = corner;
            }
            return true;
        }

        internal MallAgentWalkStatus Tick()
        {
            if (agent.pathPending)
                return MallAgentWalkStatus.Moving;
            if (agent.pathStatus != NavMeshPathStatus.PathComplete)
                return MallAgentWalkStatus.Failed;
            if (agent.remainingDistance > agent.stoppingDistance + 0.16f)
                return MallAgentWalkStatus.Moving;
            if (waypoints == null || nextWaypoint == waypoints.Length)
                return MallAgentWalkStatus.Arrived;

            if (!MallWalkRoute.TryAssign(agent, waypoints[nextWaypoint], out _))
                return MallAgentWalkStatus.Failed;
            nextWaypoint++;
            return MallAgentWalkStatus.Moving;
        }

        internal void Cancel()
        {
            waypoints = null;
            if (agent.isOnNavMesh)
                agent.ResetPath();
        }
    }
}

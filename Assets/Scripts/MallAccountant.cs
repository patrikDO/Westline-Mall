using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    // The same staff member works at the desk and takes envelopes at closing.
    internal sealed class MallAccountant
    {
        private readonly MallPersonVisual staff;
        private readonly NavMeshAgent agent;
        private readonly Vector3 home;
        private readonly Quaternion homeFacing;
        private readonly GameObject clipboard;
        private Vector3 goal, previousCheck;
        private float retryAt, gestureUntil;
        private bool onDuty, walking;
        private int alternate;
        private MallTenant receivingFrom;

        internal bool AtCounter => onDuty && !walking && !staff.Down;
        internal bool AtDesk => !onDuty && !walking;
        internal Vector3 Position => staff.transform.position;
        internal bool Active => staff.isActiveAndEnabled;

        internal MallAccountant(MallPersonVisual person, MallArt art)
        {
            staff = person;
            home = Position;
            homeFacing = person.transform.rotation;
            staff.gameObject.SetActive(false);
            agent = staff.gameObject.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            agent.radius = 0.28f;
            agent.height = 1.8f;
            agent.speed = 4.2f;
            agent.acceleration = 20f;
            agent.angularSpeed = 540f;
            agent.avoidancePriority = 8;
            agent.stoppingDistance = 0.07f;

            var board = MallArt.Group(person.LeftArm, "Collections clipboard", new(-0.02f, -0.45f, 0.07f));
            board.localRotation = Quaternion.Euler(-21, 0, 8);
            MallArt.Block(board, "Backing", Vector3.zero, new(0.22f,0.30f,0.026f), art.Ink);
            MallArt.Block(board, "Payout sheet", new(0,0,-0.018f), new(0.19f,0.27f,0.01f), art.Cream);
            MallArt.Block(board, "Clip", new(0,0.131f,-0.032f), new(0.083f,0.035f,0.017f), art.Mustard);
            for (int i = 0; i < 4; i++)
                MallArt.Block(board, "Entry", new(0,0.065f - i*0.045f,-0.025f), new(0.145f,0.012f,0.004f), art.Teal);
            clipboard = board.gameObject;
            clipboard.SetActive(false);
            MallArt.Block(person.Uniform, "Accounts badge", new(-0.12f,1.24f,0.154f), new(0.085f,0.076f,0.018f), art.Mustard);
        }

        internal void SetHired(bool hired) => staff.gameObject.SetActive(hired);

        private Vector3 Counter(Vector3 front) => front + ((alternate % 3) switch
        {
            1 => new Vector3(0.98f,0,-0.43f),
            2 => new Vector3(0.71f,0,-0.93f),
            _ => new Vector3(-1.04f,0,0.07f)
        });

        internal void Tick(bool collect, Transform first, bool visible)
        {
            if (!Active || staff.Down || Time.deltaTime <= 0f) return;
            if (onDuty && collect && !walking && (Position - goal).sqrMagnitude > 0.35f * 0.35f)
            {
                walking = true;
                Walk();
            }
            if (onDuty != collect && (collect || Time.time >= gestureUntil))
            {
                onDuty = collect;
                walking = true;
                receivingFrom = null;
                clipboard.SetActive(collect);
                alternate = 0;
                goal = collect ? Counter(first.position) : home;
                Walk();
            }
            if (walking)
            {
                if (visible) staff.Walk(agent.isOnNavMesh ? agent.velocity.magnitude : 0f, Time.deltaTime);
                if ((Position - goal).sqrMagnitude < 0.22f * 0.22f)
                {
                    walking = false;
                    if (onDuty && agent.isOnNavMesh)
                    {
                        agent.isStopped = true;
                        agent.updateRotation = false;
                    }
                    else agent.enabled = false;
                    staff.Walk(0f, 0f);
                }
                else if (Time.time >= retryAt)
                {
                    bool stuck = (previousCheck - Position).sqrMagnitude < 0.0225f;
                    if (stuck && onDuty && (Position - goal).sqrMagnitude < 2.25f)
                    {
                        alternate++;
                        goal = Counter(first.position);
                    }
                    if (stuck || !agent.isOnNavMesh || !agent.hasPath) Walk();
                    previousCheck = Position;
                    retryAt = Time.time + 1f;
                }
                return;
            }

            var toward = first.position - Position;
            toward.y = 0f;
            var facing = onDuty ? Quaternion.LookRotation(toward) : homeFacing;
            staff.transform.rotation = Quaternion.RotateTowards(staff.transform.rotation, facing, 550f * Time.deltaTime);
            first.rotation = onDuty ? Quaternion.LookRotation(-toward) : Quaternion.Euler(0, 180, 0);
            if (visible)
            {
                float reach = Mathf.Sin(Mathf.PI * Mathf.Clamp01((gestureUntil - Time.time) / 0.68f));
                staff.Work(reach);
                if (onDuty) staff.LeftArm.localRotation = Quaternion.Euler(-52f + reach * 8f, 0, 7f);
            }
        }

        private void Walk()
        {
            previousCheck = Position;
            retryAt = Time.time + 1f;
            if (!agent.isOnNavMesh)
            {
                if (!NavMesh.SamplePosition(Position, out var floor, 0.85f, NavMesh.AllAreas)) return;
                agent.enabled = false;
                staff.transform.position = floor.position;
                agent.enabled = true;
            }
            if (agent.isOnNavMesh && MallWalkRoute.TryAssign(agent, goal, out _))
            {
                agent.updateRotation = true;
                agent.isStopped = false;
            }
        }

        internal void RefreshRoute()
        {
            if (Active && walking) Walk();
        }

        internal bool AcceptEnvelope(MallTenant tenant)
        {
            if (!AtCounter) return false;
            if (receivingFrom == tenant) return Time.time >= gestureUntil - 0.26f;
            receivingFrom = tenant;
            gestureUntil = Time.time + 0.68f;
            tenant.OfferPayment(gestureUntil);
            return false;
        }

        internal void RecordPayment()
        {
            if (receivingFrom == null) gestureUntil = Time.time + 0.68f;
            receivingFrom = null;
        }
    }
}

using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class MallTenant : MonoBehaviour
    {
        private const int DisputeShare = 40;
        internal const int MaximumSettlementShare = 35;
        internal const int DaysBeforeDispute = 2;
        [SerializeField] private MallShop shopTemplate;
        [SerializeField] private int maxShare;
        [SerializeField] private GameObject paperwork;
        [SerializeField] private string tenantId;

        private NavMeshAgent agent;
        private MallPersonVisual visual;
        private MallArt art;
        private int appearance;
        private Transform destination;
        private bool rushing;
        private float checkMovementAt;
        private Vector3 previousPosition;
        private float walkSpeed;
        private float normalAcceleration;
        private float normalStop;
        private int normalPriority;
        private MallLayout layout;
        private Vector3[] walkingRoute;
        private int nextWaypoint;
        private bool attemptedSectionRoute;
        private bool departing;

        public string DisplayName
        {
            get
            {
                string full = gameObject.name;
                int suffix = full.IndexOf(" (", System.StringComparison.Ordinal);
                return suffix < 0 ? full : full.Substring(0, suffix);
            }
        }
        internal string TenantId => tenantId;
        public MallShop Template => shopTemplate;
        public MallShop Shop { get; private set; }
        public ShopSlot Bay { get; private set; }
        public int MaxShare => maxShare;
        internal bool RayAgreement { get; private set; }
        internal int NegotiationLimit => RayAgreement ? 50 : MaxShare;

        internal void AcceptRayTerms()
        {
            RayAgreement = true;
            SetDraft(NegotiationLimit);
        }
        public int DraftShare { get; private set; }
        internal ShopSlot OfferBay { get; set; }
        public int AgreedShare { get; private set; }
        public int DayCutCents => (int)((long)Shop.GrossCents * AgreedShare / 100);
        internal int UnpaidCents { get; private set; }
        internal int HighCutDays { get; private set; }
        internal bool RisksStrike => !RayAgreement && AgreedShare >= DisputeShare && HighCutDays >= DaysBeforeDispute && UnpaidCents > 0;
        internal int SettlementDueCents { get; private set; }
        internal bool HasPaymentDispute { get; private set; }
        internal int OfferedPaymentCents => HasPaymentDispute ? SettlementDueCents / 2 : SettlementDueCents;
        internal int CheckoutPriceCents => MallPricing.TicketCents(Shop.BaseTicketCents, AgreedShare);
        internal int DraftTicketCents => MallPricing.TicketCents(Template.BaseTicketCents, DraftShare);
        internal int DraftCutCents => DraftTicketCents * DraftShare / 100;
        public bool Countered { get; private set; }
        public bool PaidToday { get; private set; }
        internal bool Down => visual != null && visual.Down;
        internal void ResumeAfterFall()
        {
            if (destination != null) WalkTo(destination);
        }

        private bool atDestination;
        public bool AtDestination { get => atDestination && !Down; private set => atDestination = value; }
        private float handoverUntil;
        internal void OfferPayment(float until) => handoverUntil = until;
        public float AvailableAt { get; private set; }

        internal void Configure(MallShop template, int maximumShare, string id, MallArt mallArt, int style)
        {
            shopTemplate = template;
            maxShare = maximumShare;
            tenantId = id;
            art = mallArt;
            appearance = style;
        }

        internal void SetLayout(MallLayout mallLayout) => layout = mallLayout;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            walkSpeed = agent.speed;
            normalAcceleration = agent.acceleration;
            normalStop = agent.stoppingDistance;
            normalPriority = agent.avoidancePriority;
            visual = GetComponent<MallPersonVisual>();
        }

        private void EnsureAppearance()
        {
            if (visual != null)
                return;

            visual = MallPeople.Build(transform, art, false);
            visual.Dress(appearance, art.Jackets[(appearance + 2) % art.Jackets.Length],
                art.Skin[(appearance + 3) % art.Skin.Length]);
            var folder = MallArt.Group(visual.LeftArm, "Lease folder", new(-0.078f, -0.43f, 0.06f));
            MallArt.Block(folder, "Folder cover", new(0, 0.02f, 0.012f), new(0.065f, 0.312f, 0.245f), art.Teal);
            MallArt.Block(folder, "Documents", new(-0.026f, 0.034f, 0.012f), new(0.02f, 0.274f, 0.22f), art.Cream);
            paperwork = folder.gameObject;
        }

        public bool PresentOffer(Transform entry, Transform meetingSpot, int advertisedShare)
        {
            transform.SetPositionAndRotation(entry.position, entry.rotation);
            RayAgreement = false;
            DraftShare = advertisedShare;
            Countered = false;
            departing = false;
            EnsureAppearance();
            gameObject.SetActive(true);
            paperwork.SetActive(true);
            if (WalkTo(meetingSpot))
                return true;

            GoOffsite();
            return false;
        }

        internal void RestoreOffer(MallCheckpoint.Offer offer, ShopSlot bay)
        {
            OfferBay = bay;
            RayAgreement = offer.RayAgreement;
            Countered = offer.Countered;
        }

        internal void RestoreCooldown(float seconds) => AvailableAt = Time.time + seconds;

        internal void RestoreQueuePosition(Vector3 position)
        {
            if (NavMesh.SamplePosition(position, out var floor, 0.8f, NavMesh.AllAreas))
                agent.Warp(floor.position);
        }

        internal void RestorePendingPayment(int cents, bool disputed)
        {
            PaidToday = false;
            SettlementDueCents = cents;
            HasPaymentDispute = disputed;
        }

        public void SetDraft(int share)
        {
            DraftShare = share;
            Countered = false;
        }

        public bool TryCounter()
        {
            if (DraftShare <= NegotiationLimit)
                return false;

            DraftShare = MaxShare;
            Countered = true;
            return true;
        }

        public void Dismiss(Transform exit, float availableAt)
        {
            RayAgreement = false;
            AvailableAt = availableAt;
            StopRushing();
            departing = true;
            if (!WalkTo(exit))
                GoOffsite();
        }

        public void SignLease(MallShop shop, ShopSlot bay)
        {
            Shop = shop;
            Bay = bay;
            AgreedShare = DraftShare;
            UnpaidCents = 0;
            HighCutDays = 0;
        }

        internal void RestoreSettledLease(MallShop shop, ShopSlot bay, int share, int unpaidCents, int highCutDays,
            Vector3 position, bool rayAgreement = false)
        {
            RayAgreement = rayAgreement;
            DraftShare = share;
            SignLease(shop, bay);
            UnpaidCents = unpaidCents;
            HighCutDays = highCutDays;
            PlaceAtShop(position);
        }

        internal void RelocateSettledLease(MallShop shop, ShopSlot bay, Vector3 position)
        {
            Shop = shop;
            Bay = bay;
            PlaceAtShop(position);
        }

        private void PlaceAtShop(Vector3 position)
        {
            destination = Shop.TenantSpot;
            if (agent != null && agent.enabled)
                agent.enabled = false;
            transform.SetPositionAndRotation(position, destination.rotation);
            EnsureAppearance();
            gameObject.SetActive(true);
            paperwork.SetActive(false);
            agent.enabled = true;
            if (agent.isOnNavMesh)
                agent.isStopped = true;
            agent.updateRotation = false;
            PaidToday = true;
            AtDestination = true;
        }

        public void EndLease(Transform exit, float availableAt)
        {
            Shop = null;
            Bay = null;
            Dismiss(exit, availableAt);
        }

        public void WaitForSettlement(Transform entrance)
        {
            paperwork.SetActive(true);
            WalkTo(entrance);
        }

        public void OpenShop() => OpenShop(striking: false);

        internal void OpenShop(bool striking)
        {
            Shop.ResetSales();
            if (striking)
                Shop.CloseForStrike();
            else
                Shop.SetOpen(true);
            PaidToday = false;
            SettlementDueCents = 0;
            HasPaymentDispute = false;
            WaitAtShop();
        }

        public void WaitAtShop()
        {
            paperwork.SetActive(false);
            WalkTo(Shop.TenantSpot);
        }

        internal void PrepareClosedShop()
        {
            Shop.SetOpen(false);
            PaidToday = true;
            WaitAtShop();
        }

        internal void ReturnAfterSettlement()
        {
            if (destination != Shop.TenantSpot)
                WaitAtShop();
        }

        public void ReturnToOffice(Transform settlementSpot, int place = 0)
        {
            paperwork.SetActive(true);
            rushing = true;
            agent.speed = 6.8f;
            agent.acceleration = 24f;
            agent.stoppingDistance = 0.04f;
            agent.avoidancePriority = 12 + place;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            // Keep the requested spot even if a navigation rebuild is in flight.
            destination = settlementSpot;
            AtDestination = false;
            previousPosition = transform.position;
            checkMovementAt = Time.time + 1.25f;
            WalkTo(settlementSpot);
        }

        internal int PrepareSettlement(bool finalPayment)
        {
            int earned = DayCutCents;
            SettlementDueCents = earned + UnpaidCents;
            if (RayAgreement || AgreedShare < DisputeShare)
                HighCutDays = 0;
            else if (earned > 0)
                HighCutDays = Mathf.Min(HighCutDays + 1, DaysBeforeDispute);

            HasPaymentDispute = !finalPayment && HighCutDays >= DaysBeforeDispute && SettlementDueCents > 0;
            return SettlementDueCents;
        }

        internal void ResolveByLoweringCut(int share)
        {
            SetFutureShare(share);
            ApproveFullPayment();
        }

        internal void ApproveFullPayment() => HasPaymentDispute = false;

        internal void SetFutureShare(int share)
        {
            AgreedShare = share;
            if (share < DisputeShare)
                HighCutDays = 0;
        }

        public int CollectCut()
        {
            if (PaidToday)
                return 0;

            int paid = OfferedPaymentCents;
            UnpaidCents = SettlementDueCents - paid;
            PaidToday = true;
            HasPaymentDispute = false;
            return paid;
        }

        public void RefreshRoute(Transform exit)
        {
            if (destination != null && !AtDestination)
                WalkTo(departing ? exit : destination);
        }

        private bool WalkTo(Transform marker)
        {
            if (rushing && !paperwork.activeSelf)
                StopRushing();
            if (!NavMesh.SamplePosition(marker.position, out var target, 0.65f, NavMesh.AllAreas))
                return false;

            if (!agent.isOnNavMesh)
            {
                if (!NavMesh.SamplePosition(transform.position, out var current, 0.75f, NavMesh.AllAreas))
                    return false;

                agent.enabled = false;
                transform.position = current.position;
                agent.enabled = true;
            }

            walkingRoute = null;
            nextWaypoint = 0;
            attemptedSectionRoute = false;
            if (!agent.isOnNavMesh || !agent.SetDestination(target.position) && !TryFollowSectionRoute(marker.position))
                return false;

            agent.isStopped = false;
            agent.updateRotation = true;
            destination = marker;
            AtDestination = false;
            return true;
        }

        private void StopRushing()
        {
            if (!rushing)
                return;
            rushing = false;
            agent.speed = walkSpeed;
            agent.acceleration = normalAcceleration;
            agent.stoppingDistance = normalStop;
            agent.avoidancePriority = normalPriority;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
        }

        private bool TryFollowSectionRoute(Vector3 goal)
        {
            if (attemptedSectionRoute || layout == null)
                return false;
            attemptedSectionRoute = true;
            if (!layout.TryBuildSectionRoute(transform.position, goal, out var route) || !MoveToWaypoint(route[0]))
                return false;

            walkingRoute = route;
            nextWaypoint = 1;
            return true;
        }

        private bool MoveToWaypoint(Vector3 waypoint) =>
            NavMesh.SamplePosition(waypoint, out var target, 0.8f, NavMesh.AllAreas) && agent.SetDestination(target.position);

        private void Update()
        {
            // Unity can report zero remaining distance while the clock is paused or
            // a lease is rebuilding the mesh. Neither means the owner reached the mat.
            if (Time.deltaTime <= 0f || Down) return;
            if (rushing && destination != null && !AtDestination && Time.time >= checkMovementAt)
            {
                bool stalled = (transform.position - previousPosition).sqrMagnitude < 0.01f;
                previousPosition = transform.position;
                checkMovementAt = Time.time + 1.25f;
                if (!agent.isOnNavMesh || !agent.pathPending &&
                    (stalled || !agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete))
                    WalkTo(destination);
            }
            if (!agent.isOnNavMesh)
                return;

            visual.Walk(agent.velocity.magnitude, Time.deltaTime);
            if (destination == null)
                return;
            if (AtDestination)
            {
                bool handingOver = rushing && handoverUntil > Time.time;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, destination.rotation,
                    (handingOver ? 620f : 360f) * Time.deltaTime);
                if (handingOver)
                {
                    float reach = Mathf.Clamp01(1f - (handoverUntil - Time.time) / 0.4f);
                    visual.LeftArm.localRotation = Quaternion.Euler(-72f * reach, 0, 4f);
                }
                return;
            }
            if (rushing)
            {
                Vector3 offset = destination.position - transform.position;
                offset.y = 0f;
                if (offset.sqrMagnitude <= 0.19f * 0.19f)
                {
                    AtDestination = true;
                    agent.isStopped = true;
                    agent.updateRotation = false;
                    return;
                }
            }
            if (agent.pathPending)
                return;
            if (rushing)
            {
                // Slow on the last few metres to avoid overshooting a short step in line.
                var gap = (destination.position - transform.position).sqrMagnitude;
                agent.speed = gap > 10f ? 6.8f : 3.15f;
            }
            if (agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                TryFollowSectionRoute(destination.position);
                return;
            }
            if (agent.remainingDistance > agent.stoppingDistance + 0.1f)
                return;
            if (walkingRoute != null && nextWaypoint < walkingRoute.Length)
            {
                if (MoveToWaypoint(walkingRoute[nextWaypoint]))
                    nextWaypoint++;
                return;
            }
            if (rushing) return;
            if (departing)
            {
                GoOffsite();
                return;
            }

            AtDestination = true;
            agent.isStopped = true;
            agent.updateRotation = false;
        }

        private void GoOffsite()
        {
            agent.enabled = false;
            AtDestination = false;
            destination = null;
            walkingRoute = null;
            gameObject.SetActive(false);
        }
    }
}

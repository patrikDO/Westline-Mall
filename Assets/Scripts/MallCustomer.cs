using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed partial class MallCustomer : MonoBehaviour
    {
        private enum Phase
        {
            EnteringEvent, AttendingEvent, Entering, Browsing, Queueing, GoingToCheckout, Paying, ReturningProduct,
            GoingToSeat, Seated, Leaving
        }
        private const float ProductReturnSeconds = 0.62f;
        private const float CheckoutWaitSeconds = 12f;

        [SerializeField] private MallPersonVisual visual;

        private NavMeshAgent agent;
        private MallPrototype mall;
        private MallShop shop;
        private Phase phase;
        private float wait;
        private float travelTime;
        private Vector3 destination;
        private Vector3 lastTravelPosition;
        private MallShop[] itinerary;
        private int nextStop;
        private int visitorIndex, fanTicket;
        internal bool Reviewer { get; private set; }
        internal bool Reader { get; private set; }
        private Transform pressCap, clubVisor;
        internal RallyCard Card {get; private set;}
        internal bool CanCheer => Card is {Cheered:false,Full:false} && CanReact;

        internal void JoinClub(RallyCard card)
        {
            Card=card;
            card.Guest=this;
            wantsBench=false;
            agent.speed=card.Cheered ? 5.4f : 3.85f;
            clubVisor=mall.ClubHat(visual.HeadAnchor);
        }

        internal void Cheer()
        {
            if (!CanCheer) return;
            Card.Cheered=true;
            Card.WaveUntil=Time.time+.96f;
            agent.speed=5.4f;
        }

        private void LeaveClub()
        {
            if (Card==null) return;
            Card.Guest=null;
            Card.Visitor=-1;
            Card=null;
            if (clubVisor!=null)
            {
                clubVisor.gameObject.SetActive(false);
                Destroy(clubVisor.gameObject);
                clubVisor=null;
            }
        }
        internal int VisitNumber => visitorIndex;
        internal bool Dancing { get; private set; }
        internal bool CanDance => !Reviewer && CanReact && !Dancing && phase is Phase.Entering or Phase.Browsing;

        // Keep the existing route, budget and place in the visit. Never stop a till or a diner.
        internal void JoinSet()
        {
            if (!CanDance) return;
            StopWatchingRobot();
            Dancing=true;
            agent.isStopped=true;
            agent.updateRotation=false;
        }

        internal void LeaveSet()
        {
            if (!Dancing) return;
            Dancing=false;
            if (!visual.Down) visual.EndDance();
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;
            agent.isStopped=false;
            agent.updateRotation=phase!=Phase.Browsing;
        }

        internal bool AtLunch => phase==Phase.Seated && reservedSeat!=null && reservedSeat.HasTable;
        internal bool HasTray => reservedSeat!=null && reservedSeat.HasTable;
        internal float TimeAtLunch => AtLunch ? Mathf.Max(0,wait) : 0;
        internal MallCustomerSeat DiningSeat => reservedSeat;

        internal void JoinFoodColumn(bool critic)
        {
            Reviewer=critic;
            Reader=!critic;
            wantsBench=false;
            if (critic) agent.speed=4.6f;
            pressCap=mall.PressHat(visual.HeadAnchor,critic);
        }

        internal void FinishReview()
        {
            if (AtLunch) wait=Mathf.Min(wait,6.5f);
        }
        private Transform collectorCap;
        internal bool Autographed { get; private set; }
        internal bool WearingToy => collectorCap != null;
        internal bool CanSign => ShoppingForToy && !Autographed && !rayDirected && CanReact &&
            mall.Phase == MallPrototype.DayPhase.Trading && phase is Phase.Entering or Phase.Browsing or
                Phase.Queueing or Phase.GoingToCheckout;
        internal bool ShoppingForToy => fanTicket > 0 && shop != null &&
            shop.Kind == ShopKind.Collectibles && !enraged && phase != Phase.Leaving;
        private int queuePosition;
        private float checkoutWaitEndsAt;
        private readonly HashSet<MallShop> purchasedFrom = new();
        private bool betaRedirected, rayDirected;
        internal int BudgetLeftCents { get; private set; }
        private int OrderCents => rayDirected ? BudgetLeftCents : shop.Owner.CheckoutPriceCents;
        // The autograph adds a matching item only at Pocket Parade, even after a redirect.
        internal int BasketCents => OrderCents + (Autographed && ShoppingForToy ? shop.Owner.CheckoutPriceCents : 0);

        internal bool SignToy()
        {
            if (!CanSign) return false;
            DisplayAutograph();
            HappyUntil = Time.time + 4;
            return true;
        }

        private void DisplayAutograph()
        {
            Autographed = true;
            collectorCap.Find("Gold edition").gameObject.SetActive(true);
        }
        private bool enraged, sampled;
        internal float HappyUntil { get; private set; }
        internal float SavedLunchUntil { get; private set; }
        internal MallPersonVisual Body => visual;
        internal bool CanReact => mall != null && isActiveAndEnabled && !visual.Down && !enraged &&
            agent.isActiveAndEnabled && agent.isOnNavMesh && phase != Phase.Leaving;
        internal bool CanSample => !Dancing && !Reviewer && Card==null && CanReact && !sampled && phase is Phase.Entering or Phase.Browsing;
        internal bool CanFocusRay => !Dancing && !Reviewer && Card==null && mall != null && !enraged && !visual.Down && !rayDirected && BudgetLeftCents > 0 && phase != Phase.Leaving;
        private Vector3? paradeFinish;
        private GameObject paradeOutfit;
        private Renderer paradeSash;
        private Renderer paradeScarf;
        private MallCustomerSeat reservedSeat;
        private Vector3 seatDeparture;
        private ShopKind orderKind;
        private bool wantsBench;
        private Vector3 browsingTarget;
        private MallArcadeCabinet arcadeCabinet;
        private MallServiceRobot watchedRobot;
        private float watchRobotUntil;
        private bool noticedRobot;
        private Vector3? playCenterDisplay;
        private int familyVisit;
        private GameObject stroller;
        private MallShop expoSponsor;
        private bool priceComparisonPending;
        private MallShop comparisonShop;
        private bool comparedPrices;

        public MallShop Shop => shop;
        internal bool VisitingCommunityEvent => !playCenterDisplay.HasValue && phase is (Phase.EnteringEvent or Phase.AttendingEvent);
        internal bool WatchingPlayCenter => playCenterDisplay.HasValue && phase == Phase.AttendingEvent;

        public bool IsVisiting(MallShop destinationShop) => shop == destinationShop;

        internal void Configure(MallPersonVisual model) => visual = model;

        internal void WearParadeColors(MallArt art, int index)
        {
            var color = art.Packaging[index % art.Packaging.Length];
            if (paradeOutfit == null)
            {
                var outfit = MallArt.Group(visual.Uniform, "Parade outfit", Vector3.zero);
                paradeOutfit = outfit.gameObject;
                paradeScarf = MallArt.Block(outfit, "Parade neckerchief", new(0, 1.40f, 0.03f),
                    new(0.24f, 0.078f, 0.215f), color).GetComponent<Renderer>();
                paradeSash = MallArt.Block(outfit, "Parade sash", new(0, 1.16f, 0.165f),
                    new(0.12f, 0.41f, 0.022f), color).GetComponent<Renderer>();
                paradeSash.transform.localRotation = Quaternion.Euler(0, 0, -30f);
                MallArt.Block(outfit, "Parade badge", new(-0.084f, 1.29f, 0.181f), new(0.072f, 0.070f, 0.025f), art.Mustard);
            }
            paradeScarf.sharedMaterial = color;
            paradeSash.sharedMaterial = color;
            paradeOutfit.SetActive(true);
        }

        public bool BeginVisit(MallPrototype owner, MallShop[] stops, int index, Material jacketColor, Material skinColor,
            Vector3? communityStop, Vector3? paradeFinish = null, int? appearance = null, Vector3? playCenterDisplay = null,
            bool expoVisitor = false, bool deferRoute = false, int fanTicket = 0)
        {
            LeaveClub();
            mall = owner;
            Reviewer=Reader=false;
            visitorIndex = index;
            windowUntil = scanAt = 0;
            window = null;
            reordered = false;
            browseDuration = 1.6f;
            this.fanTicket = fanTicket;
            Autographed = false;
            if (fanTicket > 0) collectorCap = owner.FanHat(visual.HeadAnchor);
            enraged = sampled = false;
            HappyUntil = SavedLunchUntil = 0;
            itinerary = stops;
            nextStop = 0;
            queuePosition = -1;
            purchasedFrom.Clear();
            betaRedirected = rayDirected = false;
            // One daily allowance per visit, based on what this shopper planned to buy.
            BudgetLeftCents = 0;
            foreach (var stop in stops)
                if (stop != null && stop.Owner != null) BudgetLeftCents += stop.Owner.CheckoutPriceCents;
            expoSponsor = expoVisitor ? stops[0] : null;
            priceComparisonPending = false;
            comparisonShop = null;
            comparedPrices = false;
            this.playCenterDisplay = playCenterDisplay;
            familyVisit = 0;
            wantsBench = !communityStop.HasValue && index % 7 == 4;
            noticedRobot = false;
            agent ??= GetComponent<NavMeshAgent>();
            agent.updateRotation = true;
            agent.speed = fanTicket > 0 ? 3.65f : 2.15f + (index % 4) * 0.17f;
            agent.avoidancePriority = 35 + index % 32;
            visual.Dress(appearance ?? index, jacketColor, skinColor, visitor: true);
            visual.ClearPurchase();
            visual.ClearProduct();
            visual.Walk(0f, 0f);
            if (paradeOutfit != null)
                paradeOutfit.SetActive(false);
            if (stroller != null)
                stroller.SetActive(false);
            this.paradeFinish = paradeFinish;
            if (communityStop.HasValue && MoveTo(communityStop.Value))
            {
                phase = Phase.EnteringEvent;
                return true;
            }
            return deferRoute || GoToNextShop();
        }

        // Only save unfinished stops. A shopper resting after checkout has already paid.
        internal MallCheckpoint.Shopper CaptureVisit()
        {
            if (!isActiveAndEnabled || phase == Phase.Leaving && !enraged) return null;
            var rage = enraged ? GetComponent<MallEnemy>() : null;
            if (enraged && (rage == null || rage.Out || rage.Remaining <= 0)) return null;
            bool resting = reservedSeat != null && phase is Phase.GoingToSeat or Phase.Seated;
            bool atPark = familyVisit>0 && playCenterDisplay.HasValue && !enraged &&
                phase is (Phase.EnteringEvent or Phase.AttendingEvent);
            var remaining = new List<string>();
            bool current = shop != null && phase is (Phase.Entering or Phase.Browsing or Phase.Queueing or
                Phase.GoingToCheckout or Phase.Paying);
            if (current) remaining.Add(shop.Owner.TenantId);
            for (int i = nextStop; !enraged && i < itinerary.Length; i++)
                if (itinerary[i] != null && itinerary[i].isActiveAndEnabled)
                    remaining.Add(itinerary[i].Owner.TenantId);
            if (remaining.Count == 0 && !resting && !enraged) return null;

            var paid = new List<string>();
            foreach (var previous in purchasedFrom)
                if (previous != null && previous.isActiveAndEnabled) paid.Add(previous.Owner.TenantId);
            return new MallCheckpoint.Shopper
            {
                // The chair itself is off the navigation mesh. Recreate the agent at its approach.
                Position = phase == Phase.Seated ? seatDeparture : transform.position,
                OutfitIndex = visitorIndex, Budget = BudgetLeftCents, FanTicket = fanTicket,
                Reviewer=Reviewer, Reader=Reader,
                Autographed = Autographed && fanTicket > 0,
                FamilyVisit = atPark ? familyVisit : 0,
                ParkCell = atPark ? mall.MapCellAt(playCenterDisplay.Value) : default,
                RideSeconds = atPark && WatchingPlayCenter ? Mathf.Max(.01f,wait) : 0,
                HasSeat = resting, SeatPoint = resting ? reservedSeat.Approach : default,
                OrderKind = resting ? (int)orderKind : 0, Seated = phase == Phase.Seated,
                RestSeconds = phase == Phase.Seated ? Mathf.Max(0f, wait) : 0f,
                Sampled = sampled, HappySeconds = Mathf.Max(0, HappyUntil - Time.time),
                RageHealth = rage != null ? rage.Health : 0, RageSeconds = rage != null ? rage.Remaining : 0f,
                Stops = remaining.ToArray(), Purchased = paid.ToArray(),
                InsideShop = current && phase != Phase.Entering, RayDirected = rayDirected,
                Redirected = betaRedirected, ComparedPrices = comparedPrices, Comparing = current && shop == comparisonShop
            };
        }

        // Keep the same audience spot across saves, even when other parks have opened.
        internal void FamilyStop(MallArt art,int outfit,int visitor,float remaining=0)
        {
            if (phase!=Phase.EnteringEvent) return;
            familyVisit=visitor+1;
            if (!MallPlayCenter.GalleryGuest(visitor)) BringStroller(art,outfit);
            if (remaining is >0 and <=8.5f)
            {
                agent.ResetPath();
                phase=Phase.AttendingEvent;
                wait=remaining;
            }
        }

        internal void RestoreVisit(MallCheckpoint.Shopper saved, Dictionary<string, MallShop> stores)
        {
            BudgetLeftCents = saved.Budget;
            if (saved.Autographed && collectorCap != null) DisplayAutograph();
            sampled = saved.Sampled;
            HappyUntil = Time.time + saved.HappySeconds;
            betaRedirected = saved.Redirected;
            comparedPrices = saved.ComparedPrices;
            if (saved.Comparing) comparisonShop = shop;
            foreach (var id in saved.Purchased) purchasedFrom.Add(stores[id]);
            if (saved.RayDirected)
            {
                rayDirected = true;
                agent.speed *= 1.4f;
                wantsBench = false;
            }
            else if (saved.Redirected) agent.speed *= 1.18f;
            if (saved.HasSeat)
            {
                wantsBench = false;
                var seat = mall.RestoreSeat(saved.SeatPoint);
                orderKind = (ShopKind)saved.OrderKind;
                if (seat == null || !saved.Seated && !MoveTo(seat.Approach))
                {
                    if (!GoToNextShop()) Leave();
                    return;
                }
                reservedSeat = seat;
                seat.Reserve(this, orderKind);
                phase = Phase.GoingToSeat;
                if (saved.Seated) TakeSeat(Mathf.Min(saved.RestSeconds, Reviewer ? MallPrototype.ReviewSeconds : seat.StaySeconds));
                else if (!seat.HasTable)
                    foreach (var store in purchasedFrom)
                        if (store.Kind == orderKind) { visual.CarryPurchase(store.ShoppingBagColor); break; }
                return;
            }
            if (saved.InsideShop)
            {
                // Rejoin checkout without counting a second visit.
                agent.ResetPath();
                phase = Phase.Browsing;
                wait = 0f;
            }
        }

        internal void BringStroller(MallArt art, int outfit)
        {
            if (stroller == null)
            {
                var frame = MallArt.Group(transform, "Family stroller", new(0, 0, 0.56f));
                stroller = frame.gameObject;
                MallArt.Block(frame, "Carriage frame", new(0, 0.29f, 0), new(0.43f, 0.11f, 0.58f), art.Ink);
                MallArt.Block(frame, "Carriage seat", new(0, 0.45f, 0.035f), new(0.38f, 0.21f, 0.52f),
                    art.Packaging[outfit % art.Packaging.Length]);
                MallArt.Shape(PrimitiveType.Sphere, frame, "Hood and blanket", new(0, 0.53f, 0.04f),
                    new(0.31f, 0.20f, 0.40f), art.Cream);
                MallArt.Block(frame, "Push handle", new(0, 0.90f, -0.28f), new(0.42f, 0.06f, 0.055f), art.Ink);
                for (int side = -1; side <= 1; side += 2)
                {
                    MallArt.Block(frame, "Handle support", new(side * 0.18f, 0.63f, -0.25f),
                        new(0.042f, 0.56f, 0.045f), art.Ink).transform.localRotation = Quaternion.Euler(10f, 0, 0);
                    for (int wheel = -1; wheel <= 1; wheel += 2)
                        MallArt.Shape(PrimitiveType.Cylinder, frame, "Stroller wheel", new(side * 0.23f, 0.10f, wheel * 0.23f),
                            new(0.18f, 0.04f, 0.18f), art.Ink).transform.localRotation = Quaternion.Euler(0, 0, 90f);
                }
                art.BatchFixtures(frame, releaseWithScope: true);
            }
            stroller.SetActive(true);
        }

        private void Update()
        {
            if (mall == null || enraged || mall.IsPaused || Time.deltaTime <= 0f) return;
            if (Dancing)
            {
                if (mall.BeatPlaying && !visual.Down && agent.isOnNavMesh)
                {
                    Face(mall.PlayerPosition,255f);
                    visual.Dance(mall.BeatTime, visitorIndex);
                    return;
                }
                LeaveSet();
            }
            if (visual.Down)
            {
                if (phase == Phase.GoingToSeat) reservedSeat.Carry();
                return;
            }

            if (watchedRobot != null && Time.time < watchRobotUntil)
            {
                visual.Walk(0f, Time.deltaTime);
                Face(watchedRobot.transform.position, 300f);
                return;
            }
            StopWatchingRobot();
            if (phase == Phase.Seated)
            {
                visual.Sit(reservedSeat.HasTable);
                reservedSeat.UpdateBite();
            }
            else if (visual.Walk(agent.velocity.magnitude, Time.deltaTime))
                mall.PlayVisitorFootstep(transform.position);
            if (phase == Phase.Entering) NoticeWindows();
            if (Card!=null && Time.time<Card.WaveUntil && phase is Phase.Entering or Phase.Leaving or Phase.Browsing)
                visual.Cheer();
            if (phase == Phase.GoingToSeat) reservedSeat.Carry();
            travelTime += Time.deltaTime;
            if ((transform.position - lastTravelPosition).sqrMagnitude > 0.04f)
            {
                travelTime = 0f;
                lastTravelPosition = transform.position;
            }
            wait -= Time.deltaTime;

            switch (phase)
            {
                case Phase.EnteringEvent when HasArrived():
                    if (paradeFinish is { } parade)
                    {
                        paradeFinish = null;
                        if (MoveTo(parade))
                            break;
                    }
                    phase = Phase.AttendingEvent;
                    wait = WatchingPlayCenter ? 8.5f : expoSponsor != null ? 7f :
                        mall.CommunityMarketDisplayPosition.HasValue ? 2.5f : 1.8f;
                    break;
                case Phase.AttendingEvent when wait <= 0f:
                    if (expoSponsor != null)
                        agent.speed += 0.45f;
                    FinishStop();
                    break;
                case Phase.AttendingEvent:
                    if (playCenterDisplay is { } attraction)
                    {
                        Face(attraction, 300f);
                        if (mall.CheeringAt(attraction)) visual.Cheer();
                    }
                    else if (mall.CommunityMarketDisplayPosition is { } display)
                        Face(display, 300f);
                    break;
                case Phase.Entering when HasArrived():
                    shop.RecordVisit();
                    mall.CountCustomerVisit(shop);
                    if (shop == comparisonShop)
                        mall.CountPriceComparison();
                    arcadeCabinet = shop.ArcadeNear(browsingTarget);
                    phase = Phase.Browsing;
                    browseDuration = wait = rayDirected || shop == expoSponsor ? Mathf.Min(0.5f, shop.BrowsingSeconds) :
                        TimeToBrowse();
                    expoSponsor = null;
                    break;
                case Phase.Browsing when wait <= 0f && shop.JoinCheckoutQueue(this):
                    phase = Phase.Queueing;
                    if (shop.SellsGoods && !shop.Owner.Bay.FoodOnly)
                        visual.HoldProduct(shop.ShoppingBagColor);
                    agent.updateRotation = true;
                    queuePosition = -1;
                    checkoutWaitEndsAt = Time.time + CheckoutWaitSeconds;
                    UpdateCheckoutQueue();
                    break;
                case Phase.Browsing when wait < -8f && (!rayDirected || shop.CheckoutInterrupted):
                    if (shop.CheckoutLineFull && !shop.CheckoutInterrupted)
                        mall.RecordQueueWalkout(shop);
                    FinishStop();
                    break;
                case Phase.Browsing:
                    BrowseShop();
                    break;
                case Phase.Queueing:
                    UpdateCheckoutQueue();
                    break;
                case Phase.GoingToCheckout when HasArrived() && !shop.CashierDown:
                    if (!shop.TryBeginScan(this))
                    {
                        FinishStop();
                        break;
                    }
                    visual.ClearProduct();
                    phase = Phase.Paying;
                    wait = 0.75f;
                    agent.updateRotation = false;
                    break;
                case Phase.Paying when wait <= 0f && !shop.CashierDown:
                    shop.EndScan(this);
                    int previousPriceRefusals = shop.PriceWalkouts;
                    int basket = OrderCents;
                    var result = mall.CompleteCheckout(shop, Reviewer || Card!=null ? 0f : Random.value,
                        rayDirected || Autographed && ShoppingForToy ? BasketCents : 0);
                    if (result == MallPrototype.CheckoutResult.Refused)
                    {
                        if (shop.PriceWalkouts > previousPriceRefusals)
                        {
                            visual.ReactToCheckout(purchased: false);
                            priceComparisonPending = !comparedPrices;
                        }
                        if (shop.SellsGoods && !shop.Owner.Bay.FoodOnly)
                        {
                            visual.HoldProduct(shop.ShoppingBagColor);
                            phase = Phase.ReturningProduct;
                            wait = ProductReturnSeconds;
                        }
                        else
                            FinishStop();
                        break;
                    }
                    visual.CarryPurchase(shop.ShoppingBagColor);
                    BudgetLeftCents = Mathf.Max(0, BudgetLeftCents - basket);
                    purchasedFrom.Add(shop);
                    if (Card!=null) mall.StampPurchase(this,shop);
                    if (ShoppingForToy)
                    {
                        mall.ToySold();
                        fanTicket = 0;
                    }
                    if (shop.Kind == ShopKind.Pharmacy && !sampled) mall.TryHappySample(this);
                    visual.ReactToCheckout(purchased: true);
                    if (shop == comparisonShop)
                        mall.CountRecoveredPurchase();
                    if (shop.Owner.Bay.FoodOnly && GoToSeat(mall.FindDiningSeat(shop, transform.position)))
                        break;
                    if (wantsBench && nextStop == itinerary.Length && GoToSeat(mall.FindBenchSeat(shop, transform.position)))
                        break;
                    FinishStop();
                    break;
                case Phase.Paying:
                    Face(shop.CashierPosition, 480f);
                    break;
                case Phase.ReturningProduct when wait <= 0f:
                    FinishStop();
                    break;
                case Phase.ReturningProduct:
                    Face(shop.CashierPosition, 480f);
                    visual.ReturnProduct(1f - wait / ProductReturnSeconds);
                    break;
                case Phase.GoingToSeat when HasArrived():
                    TakeSeat(Reviewer ? MallPrototype.ReviewSeconds : reservedSeat.StaySeconds);
                    break;
                case Phase.Seated when wait <= 0f:
                    if (Reviewer) mall.FinishCriticMeal(this);
                    // One in three diners has a separate dessert budget. Only add it on a real route.
                    if (!Reviewer && reservedSeat.HasTable && orderKind is (ShopKind.Pizza or ShopKind.Noodles) &&
                        visitorIndex % 3 == 0 && !rayDirected && mall.DessertNear(seatDeparture) is { } dessert &&
                        !purchasedFrom.Contains(dessert) && System.Array.IndexOf(itinerary, dessert) < 0)
                    {
                        LeaveSeat();
                        agent.updateRotation = true;
                        if (EnterShop(dessert, checkTime: true))
                        {
                            BudgetLeftCents += dessert.Owner.CheckoutPriceCents;
                            break;
                        }
                    }
                    FinishStop();
                    break;
                case Phase.Leaving when HasArrived():
                    Depart();
                    break;
            }

            if (mall == null)
                return;

            if (phase is (Phase.Entering or Phase.EnteringEvent or Phase.GoingToCheckout or Phase.GoingToSeat) && RouteFailed())
                FinishStop();
            else if (phase == Phase.Leaving && RouteFailed())
                Depart();
        }

        private void TakeSeat(float seconds)
        {
            seatDeparture = agent.nextPosition;
            agent.enabled = false;
            transform.SetPositionAndRotation(reservedSeat.SittingPosition, reservedSeat.transform.rotation);
            reservedSeat.Serve(this);
            phase = Phase.Seated;
            wait = seconds;
            visual.Sit(reservedSeat.HasTable);
            reservedSeat.UpdateBite();
        }

        private bool GoToSeat(MallCustomerSeat seat)
        {
            if (seat == null || !mall.TimeForVisit(transform.position, seat.Approach, agent.speed) || !MoveTo(seat.Approach))
                return false;

            orderKind = shop.Kind;
            seat.Reserve(this, orderKind);
            reservedSeat = seat;
            wantsBench = false;
            ReleaseShop();
            agent.updateRotation = true;
            phase = Phase.GoingToSeat;
            return true;
        }

        private void LeaveSeat()
        {
            if (reservedSeat == null)
                return;
            reservedSeat.Release(this);
            reservedSeat = null;
            if (phase == Phase.Seated)
            {
                visual.ClearProduct();
                if (agent.enabled) return;
                transform.position = seatDeparture;
                agent.enabled = true;
            }
        }

        private bool RouteFailed() => travelTime > 35f || !agent.isOnNavMesh ||
            !agent.pathPending && agent.pathStatus != NavMeshPathStatus.PathComplete;

        private bool MoveTo(Vector3 target)
        {
            destination = target;
            travelTime = 0f;
            lastTravelPosition = transform.position;
            return agent.isOnNavMesh && NavMesh.SamplePosition(target, out var floor, 0.6f, NavMesh.AllAreas) &&
                agent.SetDestination(floor.position);
        }

        private void UpdateCheckoutQueue()
        {
            if (shop.TryClaimCheckout(this))
            {
                phase = Phase.GoingToCheckout;
                agent.updateRotation = true;
                if (!MoveTo(shop.CheckoutPosition))
                    FinishStop();
                return;
            }

            int index = shop.CheckoutQueueIndex(this);
            if (index < 0 || Time.time >= checkoutWaitEndsAt && (!rayDirected || shop.CheckoutInterrupted))
            {
                if (index >= 0 && !shop.CheckoutInterrupted)
                    mall.RecordQueueWalkout(shop);
                FinishStop();
                return;
            }

            if (index != queuePosition)
            {
                queuePosition = index;
                agent.updateRotation = true;
                MoveTo(shop.CheckoutWaitingPoint(index));
            }
            else if (HasArrived())
            {
                agent.updateRotation = false;
                Face(shop.CashierPosition, 360f);
                float impatience = Mathf.Clamp01(1f - (checkoutWaitEndsAt - Time.time) / CheckoutWaitSeconds);
                visual.WaitAtCheckout(impatience);
                visual.LookToward(impatience>.44f && (visitorIndex&1)==0 ?
                    shop.CheckoutPosition+Vector3.up : shop.CashierPosition+Vector3.up*1.57f);
            }
        }

        private void BrowseShop()
        {
            agent.updateRotation = false;
            Vector3 target = shop.HostsGroupPlay ? shop.DisplayPosition : browsingTarget;
            Face(target, 360f);
            if (wait <= 0f)
                return;
            if (arcadeCabinet != null)
            {
                arcadeCabinet.PlayDemo();
                visual.PlayTabletop(Time.time);
            }
            else if (shop.HostsGroupPlay || ShoppingForToy)
                visual.PlayTabletop(Time.time);
            else
            {
                float progress = Mathf.Clamp01(1f-wait/Mathf.Max(.01f,browseDuration));
                float direction = (visitorIndex&1)==0 ? 1 : -1;
                var focus = target + transform.right * (direction * Mathf.Sin(progress*6.28f)*.37f);
                focus.y = transform.position.y + Mathf.Lerp(1.53f,.96f,progress);
                bool handle = shop.SellsGoods && !shop.Owner.Bay.FoodOnly;
                if(handle && progress >= .31f && !pickedUp)
                {
                    pickedUp = true;
                    visual.HoldProduct(shop.ShoppingBagColor);
                }
                visual.InspectProduct(progress,focus,handle);
            }
        }

        private void Face(Vector3 target, float speed)
        {
            Vector3 direction = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            if (direction.sqrMagnitude > 0.03f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
                    speed * Time.deltaTime);
        }

        internal bool NoticeRobot(MallServiceRobot robot)
        {
            if (Dancing || mall == null || noticedRobot || phase is not (Phase.Entering or Phase.Browsing) || !agent.isOnNavMesh)
                return false;

            Vector3 robotPosition = robot.transform.position;
            if ((robotPosition - transform.position).sqrMagnitude > 2.2f * 2.2f ||
                Physics.Linecast(transform.position + Vector3.up * 1.4f, robotPosition + Vector3.up * 0.6f,
                    1, QueryTriggerInteraction.Ignore))
                return false;

            noticedRobot = true;
            watchedRobot = robot;
            watchRobotUntil = Time.time + 1.25f;
            agent.isStopped = true;
            agent.updateRotation = false;
            return true;
        }

        private void StopWatchingRobot()
        {
            if (watchRobotUntil == 0f)
                return;
            watchedRobot = null;
            watchRobotUntil = 0f;
            if (agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.updateRotation = phase != Phase.Browsing;
            }
        }

        internal bool ExtraStop(MallShop extra)
        {
            if (Reviewer || Card!=null) return false;
            if (sampled || extra == shop || extra.OnStrike || purchasedFrom.Contains(extra) || rayDirected ||
                System.Array.IndexOf(itinerary, extra) >= 0) return false;
            System.Array.Resize(ref itinerary, itinerary.Length + 1);
            itinerary[itinerary.Length - 1] = extra;
            BudgetLeftCents += extra.Owner.CheckoutPriceCents;
            HappyUntil = Time.time + 16f;
            sampled = true;
            return true;
        }

        internal void StartRage()
        {
            enraged = sampled = true;
            HappyUntil = 0;
            StopWatchingRobot();
            LeaveSeat();
            ReleaseShop();
            agent.ResetPath();
            agent.isStopped = false;
            visual.ClearPurchase();
            phase = Phase.Leaving;
        }

        internal void EndRage()
        {
            enraged = false;
            if (mall != null) Leave();
        }

        internal void Scatter(Vector3 away)
        {
            if (!CanReact) return;
            Leave();
            if (mall == null) return;
            agent.speed = 4.7f;
            visual.KnockBack(away * 3.3f + Vector3.up * 2f);
        }

        internal void ResumeAfterFall(float seconds)
        {
            LeaveSet();
            travelTime = 0f;
            StopWatchingRobot();
            if (phase == Phase.Seated)
            {
                if (Reviewer) mall.FinishCriticMeal(this);
                FinishStop();
                return;
            }
            if (phase == Phase.GoingToSeat && reservedSeat.HasTable && seconds < 5f)
                SavedLunchUntil = Time.time + 2f;
            if (phase == Phase.Paying)
            {
                shop.EndScan(this);
                phase = Phase.GoingToCheckout;
                destination = shop.CheckoutPosition;
            }
            if (phase == Phase.Queueing)
            {
                queuePosition = -1;
                checkoutWaitEndsAt += seconds;
            }
            agent.updateRotation = true;
            RefreshRoute();
        }

        public void RefreshRoute()
        {
            if (mall == null || enraged || phase == Phase.Seated)
                return;

            if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var floor, 0.65f, NavMesh.AllAreas))
            {
                agent.enabled = false;
                transform.position = floor.position;
                agent.enabled = true;
            }

            if (phase == Phase.Leaving)
                MoveTo(mall.FindVisitorExit(transform.position).position);
            else if (phase is Phase.Entering or Phase.EnteringEvent or Phase.Queueing or Phase.GoingToCheckout or Phase.GoingToSeat)
                MoveTo(destination);
        }

        private bool HasArrived() => agent.isOnNavMesh && !agent.pathPending &&
            agent.pathStatus == NavMeshPathStatus.PathComplete && agent.remainingDistance <= agent.stoppingDistance + 0.16f;

        private void Leave()
        {
            StopWatchingRobot();
            LeaveSeat();
            ReleaseShop();
            priceComparisonPending = false;
            agent.updateRotation = true;
            phase = Phase.Leaving;
            if (!MoveTo(mall.FindVisitorExit(transform.position).position))
                Depart();
        }

        private bool GoToNextShop()
        {
            while (nextStop < itinerary.Length)
            {
                var candidate = itinerary[nextStop++];
                bool followUp = nextStop > 1;
                if (candidate == null || !candidate.isActiveAndEnabled || candidate.OnStrike ||
                    (followUp && !mall.TimeForVisit(transform.position, candidate.CheckoutPosition, agent.speed)))
                    continue;

                if (EnterShop(candidate, checkTime: followUp))
                    return true;
            }
            return false;
        }

        private void FinishStop()
        {
            var refused = priceComparisonPending ? shop : null;
            priceComparisonPending = false;
            LeaveSeat();
            ReleaseShop();
            agent.updateRotation = true;
            if (refused != null && mall.FindCheaperBranch(refused, agent, purchasedFrom) is { } alternative &&
                EnterShop(alternative, checkTime: true))
            {
                comparisonShop = alternative;
                comparedPrices = true;
                return;
            }
            if (!GoToNextShop())
                Leave();
        }

        private bool EnterShop(MallShop candidate, bool checkTime = false)
        {
            var browse = candidate.NextBrowsePosition(out var lookAt, fanTicket);
            if (checkTime)
            {
                if (!MallWalkRoute.TryPlan(agent, browse, out var path, out var floor, out float distance, sampleRadius: 0.65f) ||
                    !mall.TimeForVisit(distance, agent.speed) || !agent.SetPath(path))
                    return false;
                destination = floor;
                travelTime = 0f;
                lastTravelPosition = transform.position;
            }
            else if (!MoveTo(browse))
                return false;

            shop = candidate;
            window = null;
            windowUntil = 0;
            pickedUp = false;
            browsingTarget = lookAt;
            phase = Phase.Entering;
            return true;
        }

        private void ReleaseShop()
        {
            LeaveSet();
            if (shop != null)
                shop.ReleaseCheckout(this);
            shop = null;
            comparisonShop = null;
            arcadeCabinet = null;
            visual.ClearProduct();
        }

        public void SkipClosedShop(MallShop closedShop)
        {
            if (IsVisiting(closedShop))
                FinishStop();
        }

        internal bool SpendAt(MallShop target)
        {
            if (!CanFocusRay || target == null || target.OnStrike || target.CheckoutInterrupted)
                return false;

            // Keep an existing place in line if this is already the closest checkout.
            if (target != shop || phase is not (Phase.Entering or Phase.Browsing or Phase.Queueing or Phase.GoingToCheckout or Phase.Paying))
            {
                // Try the path from the aisle before giving away a diner's seat.
                bool sitting = phase == Phase.Seated;
                if (sitting)
                {
                    transform.position = seatDeparture;
                    agent.enabled = true;
                }
                var browse = target.NextBrowsePosition(out var look);
                if (!MallWalkRoute.TryPlan(agent, browse, out var path, out var floor, out float distance, sampleRadius: 0.65f) ||
                    !mall.TimeForVisit(distance, agent.speed * 1.4f) || !agent.SetPath(path))
                {
                    if (sitting)
                    {
                        agent.enabled = false;
                        transform.SetPositionAndRotation(reservedSeat.SittingPosition, reservedSeat.transform.rotation);
                    }
                    return false;
                }
                LeaveSeat();
                ReleaseShop();
                shop = target;
                phase = Phase.Entering;
                browsingTarget = look;
                destination = floor;
                travelTime = 0f;
                lastTravelPosition = transform.position;
                agent.updateRotation = true;
            }
            StopWatchingRobot();
            rayDirected = betaRedirected = true;
            agent.speed *= 1.4f;
            wantsBench = priceComparisonPending = false;
            nextStop = itinerary.Length;
            if (phase == Phase.Browsing) wait = 0f;
            return true;
        }

        public void FinishVisit()
        {
            if (mall != null && !enraged && phase != Phase.Leaving)
                Leave();
        }

        internal void Depart()
        {
            LeaveClub();
            if (pressCap!=null)
            {
                pressCap.gameObject.SetActive(false);
                Destroy(pressCap.gameObject);
                pressCap=null;
            }
            Reviewer=Reader=false;
            if (collectorCap != null)
            {
                collectorCap.gameObject.SetActive(false);
                Destroy(collectorCap.gameObject);
                collectorCap = null;
            }
            fanTicket = 0;
            StopWatchingRobot();
            LeaveSeat();
            ReleaseShop();
            mall = null;
            itinerary = null;
            playCenterDisplay = null;
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (reservedSeat != null)
                reservedSeat.Release(this);
            if (shop != null)
                shop.ReleaseCheckout(this);
        }

    }
}

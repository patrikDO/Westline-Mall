using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Westline
{
    public sealed partial class MallPrototype : MonoBehaviour
    {
        private static bool titleShown;
        public enum DayPhase { WaitingForLease, Trading, Closing, Ready, Foreclosed, Unavailable }
        internal enum CheckoutResult { Refused, Purchased }

        internal const int MinShare = 5;
        private const int MaxAdvertisedShare = 45;
        internal const int MaxNegotiatedShare = 50;
        private const int ShareStep = 5;
        internal const int CollectiveDisputeMinimum = 3;
        private const float DeclineCooldown = 35f;
        // Existing expansion applicants keep their original shop types when new founders are added.
        private const int RepeatProfileCount = 8;
        private const int FoodCourtPremiumCents = 2500;
        private const int AnchorPremiumCents = 9500;
        private static readonly string[] ApplicantNames =
        {
            "Avery Brooks", "Riley Shah", "Jordan Kim", "Casey Soto",
            "Mina Torres", "Drew Nguyen", "Robin Price", "Nico Flores",
            "Taylor Ross", "Jamie Patel", "Dani Lewis", "Alex Moreno"
        };

        [SerializeField] private FirstPersonController player;
        [SerializeField] private MallCustomer customerPrefab;
        [SerializeField] private MallOffice office;
        [SerializeField] private int startingCashCents = 10000;
        [SerializeField, Range(MinShare, MaxAdvertisedShare)] private int advertisedShare = 25;
        [SerializeField, Min(1f)] private float tradingSeconds = 180f;
        [SerializeField, Min(0f)] private float closingSeconds = 9f;
        [SerializeField] private float arrivalInterval = 4.5f;
        [SerializeField] private int customerLimit = 10;

        private readonly List<MallCustomer> visitors = new();
        private readonly Stack<MallCustomer> visitorPool = new();
        private readonly List<MallTenant> leases = new();
        private readonly List<MallTenant> finalPayouts = new();
        private readonly List<MallTenant> settlementQueue = new();
        private readonly List<MallTenant> officeSettlementQueue = new();
        private readonly Queue<MallTenant> depositQueue = new();
        private readonly List<MallTenant> tenants = new();
        private readonly List<ShopSlot> slots = new();
        private readonly HashSet<ShopKind> routeKinds = new();
        private readonly HashSet<Vector2Int> occupiedRetailCells = new();
        private readonly MallDemand demand = new();
        private readonly MallProgression progression = new();
        private FlashlightWatch watch;
        private MallTenant[] founderTenants;
        private MallTenant[] settlementLine;
        private int nextSettlement;
        private MallLayout layout;
        private MallArt art;
        private MallAudio mallAudio;
        private Transform tenantGroup;
        private Transform visitorGroup;
        private NavMeshData navigationData;
        private NavMeshDataInstance navigation;
        private MallTenant applicant;
        private ShopSlot preferredBay => applicant?.OfferBay;
        private int nextTenantIndex;
        private int customerIndex;
        private int dailyArrivals;
        private float nextArrival;
        private float lastArrivalAt;
        private float sendVisitorsHomeAt;
        private float arrivalSpacing;
        private int arrivalsLeft;
        private int arcadeVisitorsLeft;
        private int maxVisitsPerCustomer;
        private int dailyVisitorCapacity;
        private bool sentVisitorsHome;
        private float phaseEndsAt;
        private float recruitmentProgress = 1f;
        private float nextAutomaticCollection;
        private float nextShopVisibilityUpdate;
        private float previousTimeScale = 1f;
        private bool audioWasPaused;
        private bool reloadingScene;

        public int Day { get; private set; } = 1;
        public DayPhase Phase { get; private set; }
        public int CashCents { get; private set; }
        public int GrossCents { get; private set; }
        public int CutDueCents { get; private set; }
        public int CollectedCents { get; private set; }
        public int LastPayoutCents { get; private set; }
        public bool LastPayoutByAccountant { get; private set; }
        internal MallTenant NextDispute => settlementQueue.Find(tenant => tenant.HasPaymentDispute && !tenant.PaidToday);
        internal int PendingDisputes
        {
            get
            {
                int count = 0;
                foreach (var tenant in settlementQueue)
                    if (tenant.HasPaymentDispute && !tenant.PaidToday)
                        count++;
                return count;
            }
        }
        public int AccountantCollectedCents { get; private set; }
        public float LastPayoutTime { get; private set; } = -100f;
        public string LastVacatedBay { get; private set; }
        public float LastVacancyTime { get; private set; } = -100f;
        public Vector3 ExitPosition { get; private set; }
        public int SecondsRemaining => Mathf.Max(0, Mathf.CeilToInt(phaseEndsAt - Time.time));
        internal float TradingFraction => Mathf.Clamp01((phaseEndsAt - Time.time) / TradingDuration);
        public bool HasMouse => player.HasMouse;
        internal bool IsPaused { get; private set; }
        public bool TargetComputer { get; private set; }
        public bool ComputerOpen { get; private set; }
        public bool TargetSwitch { get; private set; }
        internal bool TargetPrototypeDesk { get; private set; }
        internal bool TargetTierChecklist { get; private set; }
        internal string TierChecklist => office.ProgressionStations.ChecklistText;
        internal bool TargetCoordinator { get; private set; }
        internal bool TargetAccountantDesk { get; private set; }
        internal bool TargetAnalystDesk { get; private set; }
        internal bool TargetSecurityDesk { get; private set; }
        internal PrototypeRecipe SelectedRecipe { get; private set; }
        internal bool MapVisible { get; private set; }
        internal IReadOnlyList<Vector2Int> ExpansionCells => expansions;
        internal Vector3 PlayerPosition => player.transform.position;
        internal Vector3 PlayerHeading => player.View.transform.forward;
        public MallTenant TargetTenant { get; private set; }
        internal MallShop TargetStorefront { get; private set; }
        internal ShopSlot TargetVacantBay { get; private set; }
        internal ShopSlot PreferredBay => preferredBay;
        internal MallExpansionGate TargetExpansion { get; private set; }
        internal ExpansionKind ExpansionSelection { get; private set; }
        internal Vector2Int? CourtyardCell { get; private set; }
        internal bool CanSelectCourtyard => !CourtyardCell.HasValue;
        internal bool CanSelectFoodCourt => progression.Tier >= 2 && TargetExpansion != null;
        internal bool CanSelectAnchor => progression.Tier >= 3 && TargetExpansion != null;
        internal bool CanSelectTransit => progression.Tier >= 4 && CanSelectFoodCourt;
        public int ExpansionPriceCents => 7500 + layout.ExpansionCount * 3000;
        internal int OfferedExpansionPriceCents => PriceForExpansion(ExpansionSelection);
        public int SectionCount => layout.SectionCount;
        internal MallDemand Demand => demand;
        internal int? UnservedDemandLine { get; private set; }
        internal MallProgression Progression => progression;
        internal FlashlightWatch Watch => watch;
        internal bool HasAccountingPractice => leases.Exists(lease => lease.Shop.Kind == ShopKind.Accounting);
        internal bool HasMarketingAgency => leases.Exists(lease => lease.Shop.Kind == ShopKind.Marketing);
        public MallTenant Applicant => applicant;
        public int AdvertisedShare => advertisedShare;
        public float ApplicantInterval => OfferInterval(advertisedShare);
        public int OpenShops => leases.Count;
        public int VacantBays => slots.Count - leases.Count;
        public int RemainingPayouts { get; private set; }
        public string NextBayAddress => applicant == null ? null : FindVacantSlot(applicant)?.Address;
        public int EligibleApplicants
        {
            get
            {
                int count = 0;
                var vacancies = VacantBayTypes();
                foreach (var candidate in tenants)
                    if (!candidate.gameObject.activeSelf && candidate.Shop == null && candidate.MaxShare >= AdvertisedShare &&
                        progression.CanLease(candidate.Template.Kind) &&
                        CanPlaceApplicant(candidate.Template.Kind, vacancies))
                        count++;
                return count;
            }
        }

        internal Color BannerColor(ShopKind kind) => MallShopBanner.Background(art, kind).color;
        internal bool Collecting => RemainingPayouts > 0;
        internal bool CanReopen => Phase is DayPhase.Closing or DayPhase.Ready;
        private bool CanHandleOffers => Recruiting;
        private bool Recruiting => Phase is DayPhase.WaitingForLease or DayPhase.Trading or DayPhase.Ready;

        internal void Configure(FirstPersonController controller, MallCustomer customerTemplate, MallLayout mallLayout,
            MallArt mallArt, Transform tenantRoot, MallTenant[] leaseTenants, MallOffice ownerOffice, Light keyLight)
        {
            player = controller;
            customerPrefab = customerTemplate;
            layout = mallLayout;
            art = mallArt;
            tenantGroup = tenantRoot;
            founderTenants = leaseTenants;
            tenants.AddRange(leaseTenants);
            office = ownerOffice;
            ConfigurePowerLighting(keyLight);
        }

        private void Start()
        {
            CashCents = startingCashCents;
            playerEntryPosition = PlayerPosition;
            slots.AddRange(layout.Geometry.GetComponentsInChildren<ShopSlot>());
            RegisterKiosks(layout.Geometry);
            vendingMachines = layout.Geometry.GetComponentsInChildren<MallVendingMachine>().Length;
            AddApplicantsForSection(Vector2Int.zero, slots.Count - RepeatProfileCount);
            settlementLine = new MallTenant[office.SettlementCapacity];
            visitorGroup = MallArt.Group(transform, "Shoppers", Vector3.zero);
            watch = new FlashlightWatch(player.View.transform, art);
            LoadOptions();
            mallAudio = new MallAudio(layout.Geometry);
            ActiveSlot = SelectedSlot();
            checkpointStore = new MallCheckpointStore(CheckpointDirectory, ActiveSlot);
            bool restored = TryRestoreCheckpoint();
            ApplyPowerLighting();
            office.WriteRate(AdvertisedShare, RecruitmentPaused);
            office.WriteDemand(Day, demand);
            RefreshProgression();
            UpdateCommunityCalendar();
            RefreshLedger();
            if (!restored && !CheckpointNeedsUpdate && (slots.Count == 0 || !BakeNavigation() ||
                !HasRoute(layout.LeasingEntrance.position, office.MeetingSpot.position)))
            {
                Phase = DayPhase.Unavailable;
                Debug.LogError("The tenant could not reach the owner’s office.");
            }

            if (CheckpointNeedsUpdate || !Application.isEditor && !titleShown)
            {
                titleShown = true;
                TitleOpen = true;
                SetPaused(true);
            }
        }

        internal bool TitleOpen { get; private set; }

        internal void EnterMallFromTitle()
        {
            if (!TitleOpen || CheckpointNeedsUpdate)
                return;
            TitleOpen = false;
            SetPaused(false);
        }

        private void Update()
        {
            if (DirectoryOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
                    CloseDirectory();
                return;
            }
            if (FloorPlan != null)
            {
                UpdateFloorPlan();
                return;
            }
            if (ActionsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
                    CloseActions();
                else
                    RunPendingAction();
                return;
            }
            if (TabletOpen)
            {
                if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
                    CloseTablet();
                return;
            }
            if (!IsPaused && Input.GetKeyDown(KeyCode.Tab) && OpenTablet())
                return;
            if (!TitleOpen && Input.GetKeyDown(KeyCode.Escape))
                SetPaused(!IsPaused);
            if (IsPaused || reloadingScene)
                return;

            MaintainPlayerFloor();
            RecycleDepartedVisitors();
            UpdateShopVisibility();
            UpdateDay();
            TickService();
            UpdatePost();
            bool inOffice = layout.CellAt(PlayerPosition) == MallLayout.OfficeGrid;
            bool needsCollector = Phase == DayPhase.Closing && !progression.DirectDepositsEnabled ||
                Collecting && settlementLine[0] != null;
            office.ProgressionStations.Accountant.Tick(needsCollector, office.SettlementSpot(0), inOffice);
            mallAudio.UpdateAmbience(Phase == DayPhase.Trading, inOffice);
            if (inOffice)
                office.ProgressionStations.UpdateStaffAnimation();
            UpdateRobotEncounters();
            UpdateRecruitment();
            UpdateInteraction();
            LowerHandsForToss();
            if (IsPaused)
                return;
            if (player.HasMouse && player.CapturedFrame != Time.frameCount)
            {
                if (Input.GetMouseButtonDown(0) && HandlePrimaryClick())
                    return;
                if (Input.GetMouseButtonDown(1))
                {
                    if (Invaded) Deflect();
                    else TryPunch();
                }
            }
            if (ReviewingLease != TargetTenant)
                ReviewingLease = null;
            UpdateAutomaticLeasing();
            UpdateSecurity();
            UpdateCombat();
            UpdateBeatBox();
            UpdateMagnet();
            UpdateRally();
            UpdateBiscuit();
            UpdateLauncher();
            UpdatePulse(player.HasMouse && player.CapturedFrame!=Time.frameCount && Input.GetMouseButton(0));
            UpdateInvestigation();
            UpdateTechnician();
            if (player.HasMouse && !Invaded)
                UpdatePrototypeControls();
        }

        internal void SetPaused(bool paused)
        {
            if (IsPaused == paused || reloadingScene)
                return;

            IsPaused = paused;
            if (paused)
            {
                previousTimeScale = Time.timeScale;
                audioWasPaused = AudioListener.pause;
            }
            Time.timeScale = paused ? 0f : previousTimeScale;
            AudioListener.pause = paused || audioWasPaused;
            player.SetSuspended(paused);
            if (paused && cable != null) cable.enabled = false;
            if (!paused)
                SaveOptions();
        }

        internal bool RestartMall(bool newMall)
        {
            if (!CanReloadMall || (!newMall && !HasCheckpoint))
                return false;
            if (newMall && !WriteNewMallCheckpoint())
                return false;

            ReloadMallScene();
            return true;
        }

        internal bool ExitToDesktop(bool keepPreviousCheckpoint = false)
        {
            if (Application.isEditor || !IsPaused || reloadingScene)
                return false;
            if (CanSaveGame && !keepPreviousCheckpoint && !SaveGame())
                return false;
            SaveOptions();
            Application.Quit();
            return true;
        }

        private bool CanReloadMall => IsPaused && !reloadingScene && !CheckpointNeedsUpdate &&
            Application.CanStreamedLevelBeLoaded(gameObject.scene.path);

        private void ReloadMallScene()
        {
            reloadingScene = true;
            SaveOptions();
            Time.timeScale = previousTimeScale;
            AudioListener.pause = audioWasPaused;
            SceneManager.LoadSceneAsync(gameObject.scene.path, LoadSceneMode.Single);
        }

        private void UpdateDay()
        {
            if (Phase == DayPhase.Trading)
            {
                UpdateVending();
                UpdateOrbit();
                UpdateToyRush();
                UpdateFoodReview();
                OfferPizza();
            }
            if (layout.PublicDoorsOpen && Phase is (DayPhase.Ready or DayPhase.Foreclosed))
            {
                if (visitors.Count == 0)
                    layout.SetPublicDoorsOpen(false);
            }
            switch (Phase)
            {
                case DayPhase.Trading when Time.time >= phaseEndsAt:
                    if (PrizeOffered) WinModels();
                    Phase = DayPhase.Closing;
                    patchUntil = 0;
                    CloseModelDay();
                    StopOutbreak();
                    ParkTrialRobots();
                    CloseLanternTrial();
                    phaseEndsAt = Time.time + closingSeconds;
                    office.SetOpen(false);
                    UpdateCommunityCalendar();
                    UpdatePromotionDemand();
                    office.WriteDemand(Day, demand);
                    foreach (var lease in leases)
                        lease.Shop.SetOpen(false);
                    RefreshOwnerReports();
                    UpdateTransitLobbies();
                    UpdateTradingLighting();
                    PlayClosingSound();
                    break;
                case DayPhase.Trading when !sentVisitorsHome && Time.time >= sendVisitorsHomeAt:
                    sentVisitorsHome = true;
                    CloseFoodReview();
                    foreach (var visitor in visitors)
                        if (visitor != null)
                            visitor.FinishVisit();
                    break;
                case DayPhase.Trading when arrivalsLeft > 0 && Time.time >= nextArrival && Time.time < lastArrivalAt:
                    if (visitors.Count < dailyVisitorCapacity)
                        SpawnCustomer();
                    else
                        nextArrival = Time.time;
                    break;
                case DayPhase.Closing:
                    if (visitors.Count == 0 || Time.time >= phaseEndsAt)
                        CloseRegisters();
                    break;
                case DayPhase.Ready when Collecting && progression.AccountantHired && Time.time >= nextAutomaticCollection:
                    ProcessAutomaticPayments();
                    break;
            }
        }

        private void UpdateRecruitment()
        {
            if (Filling && requestedBay == null) return;
            if (!CanHandleOffers || RecruitmentPaused || Array.IndexOf(offers, null) < 0 || VacantBays == 0)
                return;

            recruitmentProgress = Mathf.Min(1f, recruitmentProgress + Time.deltaTime / ApplicantInterval);
            if (recruitmentProgress < 1f)
                return;

            var vacancies = VacantBayTypes();
            if (TryInviteOperator(vacancies) || Filling) return;
            int otherOffer = -1;
            int manualOffer = -1;
            for (int i = 0; i < tenants.Count; i++)
            {
                int index = (nextTenantIndex + i) % tenants.Count;
                var candidate = tenants[index];
                if (!CanPresentOffer(candidate, vacancies) || FindOffer(candidate.Template.Kind) != null)
                    continue;

                if (LeasingMode == AutomaticLeasing.NewShopTypes && IsShopTypeOpen(candidate.Template.Kind))
                {
                    if (manualOffer < 0 || candidate.Template.Kind == RecruitmentFocus &&
                        tenants[manualOffer].Template.Kind != RecruitmentFocus)
                        manualOffer = index;
                    continue;
                }
                if (RecruitmentFocus == null || candidate.Template.Kind == RecruitmentFocus)
                {
                    PresentApplicant(index);
                    return;
                }
                if (otherOffer < 0)
                    otherOffer = index;
            }
            if (otherOffer >= 0)
                PresentApplicant(otherOffer);
            else if (manualOffer >= 0)
                PresentApplicant(manualOffer);
            else
                recruitmentProgress = 0.85f;
        }

        private bool PresentApplicant(int index)
        {
            int place = Array.IndexOf(offers, null);
            if (place < 0) return false;
            var candidate = tenants[index];
            nextTenantIndex = (index + 1) % tenants.Count;
            recruitmentProgress = 0f;
            if (!candidate.PresentOffer(layout.LeasingEntrance, office.OfferSpot(place), AdvertisedShare)) return false;
            offers[place] = candidate;
            if (applicant == null) FocusOffer(candidate);
            return true;
        }

        private bool TargetShopCounter(Collider hit)
        {
            var shop = hit.GetComponentInParent<MallShop>();
            if (shop == null || !(shop.IsLeasePlacard(hit) || shop.Owner?.Bay?.FoodOnly == true)) return false;
            TargetStorefront = shop;
            return true;
        }

        private readonly RaycastHit[] interactionHits=new RaycastHit[16];

        // A downward look can catch the top of our own capsule. NPCs and desks
        // share that layer, so skip just the player and keep the nearest obstacle.
        private bool TryInteractionHit(Transform view, out RaycastHit hit, float reach = 3.6f)
        {
            var ray=new Ray(view.position,view.forward);
            if (!Physics.Raycast(ray,out hit,reach,~0,QueryTriggerInteraction.Collide)) return false;
            if (hit.collider.gameObject!=player.gameObject) return true;
            var hits=interactionHits;
            int count=Physics.RaycastNonAlloc(ray,hits,reach,~0,QueryTriggerInteraction.Collide);
            if (count==hits.Length)
            {
                hits=Physics.RaycastAll(ray,reach,~0,QueryTriggerInteraction.Collide);
                count=hits.Length;
            }
            hit=default;
            float best=float.PositiveInfinity;
            for (int i=0;i<count;i++)
            {
                if (hits[i].distance>=best || hits[i].collider.gameObject==player.gameObject) continue;
                hit=hits[i];
                best=hit.distance;
            }
            return hit.collider!=null;
        }

        private void UpdateInteraction()
        {
            targetFan = null;
            targetClub = null;
            FacingCritic=false;
            TargetTenant = null;
            TargetDirectory = false;
            TargetStorefront = null;
            TargetVacantBay = null;
            TargetLedger = false;
            TargetOwnerReports = false;
            TargetRoboticsDemo = null;
            TargetTrader = false;
            TargetCommunityCalendar = false;
            TargetExpoHall = null;
            TargetOrbit = null;
            TargetPost = null;
            AtDeck=AtPetStand=FacingBiscuit=false;
            TargetLanternRelay = -1;
            TargetKioskPad = null;
            TargetStaffDesk = null;
            TargetVending = null;
            TargetInvestigator = false;
            TargetComputer = false;
            TargetSwitch = false;
            TargetPrototypeDesk = false;
            TargetTierChecklist = false;
            TargetCoordinator = false;
            TargetAccountantDesk = false;
            TargetAnalystDesk = false;
            TargetSecurityDesk = false;
            TargetContractor = false;
            var previousGate = TargetExpansion;
            TargetExpansion = null;
            var view = player.View.transform;
            if (Invaded) return;
            if (player.HasMouse && FacingPrize)
            {
                CloseLeasingComputer();
                LedgerOpen = PromotionPlannerOpen = false;
                if (Input.GetKeyDown(KeyCode.E)) OpenTablet();
                return;
            }
            if (player.HasMouse && AimAtOrbit(view))
            {
                CloseLeasingComputer();
                LedgerOpen = PromotionPlannerOpen = false;
                if (Input.GetKeyDown(KeyCode.E)) ThrowOrbitBall();
                return;
            }
            if (!player.HasMouse || !TryInteractionHit(view,out var hit))
            {
                CloseLeasingComputer();
                LedgerOpen = false;
                PromotionPlannerOpen = false;
                return;
            }

            if (hit.collider != office.ProgressionStations.AnalystTarget)
                PromotionPlannerOpen = false;
            TargetComputer = hit.collider == office.ComputerTarget;
            if (!TargetComputer)
                CloseLeasingComputer();
            bool interact = Input.GetKeyDown(KeyCode.E);
            if (hit.collider==dogTarget && AwakeDog)
            {
                FacingBiscuit=true;
                LedgerOpen=false;
                if (interact) PetBiscuit();
                return;
            }
            if (hit.collider.TryGetComponent<BiscuitStand>(out _))
            {
                AtPetStand=true;
                LedgerOpen=false;
                if (interact) OpenActions();
                return;
            }
            if (hit.collider.TryGetComponent<BeatBoxArt>(out _))
            {
                AtDeck=true;
                LedgerOpen=false;
                if(interact) OpenActions();
                return;
            }
            if (hit.collider.TryGetComponent<ParcelDesk>(out var desk))
            {
                TargetPost=desk;
                LedgerOpen=false;
                if (interact) OpenTablet(post:true);
                return;
            }
            if (AtReviewer(hit.collider))
            {
                LedgerOpen=false;
                if (interact) ServeCritic();
                return;
            }
            if (TargetClubMember(hit.collider))
            {
                LedgerOpen=false;
                if (interact) Cheer();
                return;
            }
            if (TargetCollector(hit.collider))
            {
                LedgerOpen = false;
                if (interact) targetFan.SignToy();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.T) ||
                Input.GetKeyDown(KeyCode.Y) || Input.GetKeyDown(KeyCode.U) || Input.GetKeyDown(KeyCode.I) ||
                Input.GetKeyDown(KeyCode.C))
                shortcutDetailsUntil = Time.unscaledTime + 3f;
            TargetDirectory = hit.collider == office.DirectoryTarget;
            if (TargetDirectory)
            {
                LedgerOpen = false;
                if (interact) OpenDirectory();
                return;
            }
            TargetLedger = hit.collider == office.LedgerTarget;
            if (TargetLedger)
            {
                if (interact)
                    ToggleLedger();
                if (LedgerOpen && Input.GetKeyDown(KeyCode.Q))
                    BrowseLedger(-1);
                if (LedgerOpen && Input.GetKeyDown(KeyCode.R))
                    BrowseLedger(1);
                if (LedgerOpen && Input.GetKeyDown(KeyCode.T))
                {
                    if (LedgerDisplay == LedgerView.Wings)
                        TrackLedgerWing();
                    else
                        ToggleLedgerBill();
                }
                if (LedgerOpen && Input.GetKeyDown(KeyCode.I))
                    ToggleLedgerWings();
                if (LedgerOpen && Input.GetKeyDown(KeyCode.Y))
                    ToggleLedgerEstimate();
                return;
            }
            LedgerOpen = false;
            if (hit.collider == office.OwnerReportsTarget)
            {
                TargetOwnerReports = true;
                if (Input.GetKeyDown(KeyCode.Q))
                    BrowseOwnerReports(-1);
                else if (Input.GetKeyDown(KeyCode.R))
                    BrowseOwnerReports(1);
                else if (Input.GetKeyDown(KeyCode.T))
                    TrackOwnerReport();
                return;
            }
            TargetInvestigator = hit.collider == office.ProgressionStations.InvestigatorTarget;
            if (TargetInvestigator)
            {
                if (Input.GetKeyDown(KeyCode.T))
                    TryHireCollectionsClerk();
                else if (interact && !progression.InvestigatorHired)
                    TryHireInvestigator();
                else if (interact)
                    TryRequestAudit();
                return;
            }
            TargetStaffDesk = hit.collider.GetComponentInParent<MallStaffDesk>();
            if (TargetStaffDesk != null)
            {
                if (interact)
                    HireAtDesk(TargetStaffDesk);
                return;
            }
            TargetVending = hit.collider.GetComponentInParent<MallVendingMachine>();
            if (TargetVending != null)
            {
                if (interact)
                    BuyDrink();
                return;
            }
            TargetKioskPad = hit.collider.GetComponentInParent<MallKioskPad>() is { Built: false } pad && hit.collider == pad.Target ? pad : null;
            if (TargetKioskPad != null)
            {
                if (interact)
                    TryBuildKioskPad(TargetKioskPad);
                return;
            }
            TargetLanternRelay = communityCalendar != null ? communityCalendar.RelayAt(hit.collider) : -1;
            if (TargetLanternRelay >= 0)
            {
                if (Input.GetKeyDown(KeyCode.G))
                    TryTuneLanternRelay();
                return;
            }
            var expo = hit.collider.GetComponentInParent<MallExpoHall>();
            if (expo != null && hit.collider == expo.BookingTarget)
            {
                TargetExpoHall = expo;
                if (interact)
                    TryBookTechExpo(expo);
                return;
            }
            TargetCommunityCalendar = communityCalendar != null && hit.collider == communityCalendar.Target;
            if (TargetCommunityCalendar)
            {
                if (Input.GetKeyDown(KeyCode.G) && TryCallLanternProcession())
                    return;
                if (LanternShowOpen)
                {
                    if (Input.GetKeyDown(KeyCode.Q))
                        MoveLanternShow(east: false);
                    if (Input.GetKeyDown(KeyCode.R))
                        MoveLanternShow(east: true);
                    return;
                }
                if (Input.GetKeyDown(KeyCode.Q))
                    SelectedCommunityTheme = CommunityTheme.CardSwap;
                if (Input.GetKeyDown(KeyCode.R))
                    SelectedCommunityTheme = CommunityTheme.CoffeeMarket;
                if (progression.CanLease(ShopKind.RoleplayClub) && Input.GetKeyDown(KeyCode.T))
                    SelectedCommunityTheme = CommunityTheme.CostumeParade;
                if (progression.CanLease(ShopKind.LanternAtelier) && Input.GetKeyDown(KeyCode.Y))
                    SelectedCommunityTheme = CommunityTheme.LanternShow;
                if (interact)
                    TryBookCommunityEvent(SelectedCommunityTheme);
                return;
            }
            if (TargetComputer)
            {
                UseLeasingComputer(interact);
                return;
            }

            TargetCoordinator = hit.collider == office.ProgressionStations.CoordinatorTarget;
            if (TargetCoordinator)
            {
                if (interact && progression.CoordinatorHired)
                    CycleLeasingMode();
                else if (interact)
                    TryHireLeasingCoordinator();
                return;
            }

            TargetTierChecklist = hit.collider == office.ProgressionStations.ChecklistTarget;
            if (TargetTierChecklist)
                return;
            TargetPrototypeDesk = hit.collider == office.ProgressionStations.PrototypeTarget;
            TargetAccountantDesk = hit.collider == office.ProgressionStations.AccountantTarget;
            TargetAnalystDesk = hit.collider == office.ProgressionStations.AnalystTarget;
            TargetSecurityDesk = hit.collider == office.ProgressionStations.SecurityTarget;
            TargetContractor = hit.collider == office.ProgressionStations.ContractorTarget;
            TargetTrader = hit.collider == office.ProgressionStations.TraderTarget;
            if (TargetTrader)
            {
                if (Input.GetKeyDown(KeyCode.Q))
                    SelectResearchTrial(false);
                if (Input.GetKeyDown(KeyCode.R))
                    SelectResearchTrial(true);
                if (Input.GetKeyDown(KeyCode.Y))
                    SelectLanternTrial();
                if (Input.GetKeyDown(KeyCode.U))
                    SelectBeaconTrial();
                if (interact)
                    TryTraderDeal();
                return;
            }
            if (TargetContractor)
            {
                if (Input.GetKeyDown(KeyCode.R))
                    TryFitSecurityCameras();
                else if (Input.GetKeyDown(KeyCode.T))
                    TryInstallEfficientLighting();
                else if (Input.GetKeyDown(KeyCode.U))
                    TryHireTechnician();
                else if (interact)
                {
                    if (progression.ContractorHired)
                        TryRaiseRetailCeilings();
                    else
                        TryHireContractor();
                }
                return;
            }
            if (TargetSecurityDesk)
            {
                if (interact)
                {
                    if (progression.SecurityChiefHired)
                        TryHireReliefGuard();
                    else if (progression.GuardHired)
                        TryHireSecurityChief();
                    else
                        TryHireGuard();
                }
                if (Input.GetKeyDown(KeyCode.T))
                    DispatchGuard(NextUnassignedReport);
                if (Input.GetKeyDown(KeyCode.R))
                    ToggleGuardAutomation();
                if (Input.GetKeyDown(KeyCode.Y))
                    SetMainDoorsOnly(!MainDoorsOnly);
                return;
            }
            if (TargetAnalystDesk && UsePromotionPlanner(interact))
                return;
            if (TargetPrototypeDesk || TargetAccountantDesk || TargetAnalystDesk)
            {
                if (TargetPrototypeDesk)
                {
                    if (progression.Tier >= 2 && Input.GetKeyDown(KeyCode.R))
                    {
                        SelectedRecipe = PrototypeRecipe.Minimap;
                        RefreshProgression();
                    }
                    else if (progression.Tier >= 2 && Input.GetKeyDown(KeyCode.T))
                    {
                        SelectedRecipe = PrototypeRecipe.GuardRadio;
                        RefreshProgression();
                    }
                    else if (progression.Tier >= 3 && Input.GetKeyDown(KeyCode.Y))
                    {
                        SelectedRecipe = PrototypeRecipe.Grapple;
                        RefreshProgression();
                    }
                    else if (progression.Tier >= 4 && Input.GetKeyDown(KeyCode.U))
                    {
                        SelectedRecipe = PrototypeRecipe.Mesmerizer;
                        RefreshProgression();
                    }
                    else if (progression.Tier >= 3 && Input.GetKeyDown(KeyCode.I))
                    {
                        SelectedRecipe = PrototypeRecipe.Scooter;
                        RefreshProgression();
                    }
                    else if (Input.GetKeyDown(KeyCode.Q))
                    {
                        SelectedRecipe = PrototypeRecipe.FlashlightWatch;
                        RefreshProgression();
                    }
                    if (interact)
                        TryBuildPrototype(SelectedRecipe);
                }
                else if (interact && TargetAccountantDesk)
                    TryHireAccountant();
                else if (TargetAccountantDesk && Input.GetKeyDown(KeyCode.Q))
                {
                    if (!TryResolveTradingStrikeGroup())
                        TryResolveCollectiveDispute();
                }
                else if (TargetAccountantDesk && Input.GetKeyDown(KeyCode.T))
                    TryEnableDirectDeposits();
                else if (TargetAnalystDesk && Input.GetKeyDown(KeyCode.T) && SuggestedMarketRecruitment() is { } suggested)
                    SetRecruitmentFocus(suggested.Kind);
                else if (interact)
                    TryHireMarketAnalyst();
                return;
            }

            var expansion = hit.collider.GetComponentInParent<MallExpansionGate>();
            if (layout.CanExpand(expansion))
            {
                TargetExpansion = expansion;
                if (previousGate != expansion)
                    ExpansionSelection = expansion.LeadsToCourtyard && CanSelectCourtyard ? ExpansionKind.Courtyard : ExpansionKind.Retail;
                if (Input.GetKeyDown(KeyCode.Q))
                    ExpansionSelection = ExpansionKind.Retail;
                if (CanSelectCourtyard && Input.GetKeyDown(KeyCode.C))
                    ExpansionSelection = ExpansionKind.Courtyard;
                if (CanSelectFoodCourt && Input.GetKeyDown(KeyCode.R))
                    ExpansionSelection = ExpansionKind.FoodCourt;
                if (CanSelectAnchor && Input.GetKeyDown(KeyCode.T))
                    ExpansionSelection = ExpansionKind.Anchor;
                if (CanSelectFoodCourt && Input.GetKeyDown(KeyCode.Y))
                    ExpansionSelection = ExpansionKind.PlayCenter;
                if (CanSelectAnchor && Input.GetKeyDown(KeyCode.U))
                    ExpansionSelection = ExpansionKind.ExpoHall;
                if (CanSelectTransit && Input.GetKeyDown(KeyCode.I))
                    ExpansionSelection = ExpansionKind.TransitLobby;
                if (interact)
                    TryExpand(expansion, ExpansionSelection);
                return;
            }

            TargetSwitch = hit.collider == office.SwitchTarget;
            if (TargetSwitch)
            {
                if (interact)
                    TryStartNextDay();
                return;
            }

            if (hit.collider.isTrigger && hit.collider.GetComponentInParent<ShopSlot>() is { } vacant &&
                vacant.IsLeaseCard(hit.collider))
            {
                TargetVacantBay = vacant;
                if (interact)
                {
                    if (RelocatingTenant != null)
                        TryRelocateLease(vacant);
                    else
                        SetPreferredBay(vacant);
                }
                if (Input.GetKeyDown(KeyCode.X))
                    RelocatingTenant = null;
                return;
            }

            if (TargetShopCounter(hit.collider))
            {
                if (interact && CounterMeal != Lunch.None) OpenActions();
                return;
            }

            var robot = DemonstratorAt(hit.collider);
            if (robot != null)
            {
                TargetRoboticsDemo = robot;
                if (IsServiceTarget(robot) && (interact || Input.GetKeyDown(KeyCode.R)))
                    ServiceDemo(robot);
                else if (interact)
                    ResolveRoboticsFault(robot, false);
                else if (Input.GetKeyDown(KeyCode.R))
                    ResolveRoboticsFault(robot, true);
                return;
            }

            var tenant = hit.collider.GetComponentInParent<MallTenant>();
            if (tenant == null)
                return;

            if (CanHandleOffers && tenant.AtDestination && Array.IndexOf(offers, tenant) >= 0)
            {
                FocusOffer(tenant);
                TargetTenant = tenant;
                if (Input.GetKeyDown(KeyCode.B))
                    OpenFloorPlan();
                else if (Input.GetKeyDown(KeyCode.X))
                    RejectApplicant();
                else if (Input.GetKeyDown(KeyCode.Q))
                    SetOfferShare(tenant.DraftShare - ShareStep);
                else if (Input.GetKeyDown(KeyCode.R))
                    SetOfferShare(tenant.DraftShare + ShareStep);
                else if (interact)
                    TryAcceptApplicant();
            }
            else if (leases.Contains(tenant) || finalPayouts.Contains(tenant))
            {
                TargetTenant = tenant;
                if (Input.GetKeyDown(KeyCode.V) && CanReviewLease(tenant))
                {
                    ToggleRelocation(tenant);
                    return;
                }
                if (Input.GetKeyDown(KeyCode.C) && CanAdjustLease(tenant))
                {
                    ToggleLeaseReview(tenant);
                    return;
                }
                if (IsReviewingLease(tenant))
                {
                    if (Input.GetKeyDown(KeyCode.Q))
                        SetRenewalShare(ProposedRenewalShare - ShareStep);
                    else if (Input.GetKeyDown(KeyCode.R))
                        SetRenewalShare(ProposedRenewalShare + ShareStep);
                    else if (interact)
                        ConfirmLeaseReview();
                    else if (Input.GetKeyDown(KeyCode.X))
                        ReviewingLease = null;
                    return;
                }
                if (Input.GetKeyDown(KeyCode.Q))
                {
                    if (CanCollect(tenant) && tenant.HasPaymentDispute)
                        TryResolvePaymentDispute(tenant);
                    else
                        TryResolveTradingStrike(tenant);
                }
                else if (interact && CanCollect(tenant))
                    TryCollect(tenant);
                else if (interact)
                    TryBuyComponent(tenant);
                else if (Input.GetKeyDown(KeyCode.R) && HasSecurityReport(tenant) && tenant.AtDestination)
                    ResolveSecurityReport(tenant);
                else if (Input.GetKeyDown(KeyCode.T))
                    DispatchGuard(tenant);
                else if (Input.GetKeyDown(KeyCode.X))
                    TryEndLease(tenant);
            }
        }

        private int PriceForExpansion(ExpansionKind kind) => ExpansionPriceCents + (kind switch
        {
            ExpansionKind.FoodCourt => FoodCourtPremiumCents,
            ExpansionKind.Anchor => AnchorPremiumCents,
            ExpansionKind.PlayCenter => PlayCenterPremiumCents,
            ExpansionKind.ExpoHall => ExpoHallPremiumCents,
            ExpansionKind.TransitLobby => TransitPremiumCents,
            _ => 0
        });

        internal bool TryExpand(MallExpansionGate gate) =>
            TryExpand(gate, gate != null && gate.LeadsToCourtyard && CanSelectCourtyard ? ExpansionKind.Courtyard : ExpansionKind.Retail);

        internal bool TryExpand(MallExpansionGate gate, ExpansionKind kind)
        {
            int price = PriceForExpansion(kind);
            if (Phase == DayPhase.Unavailable || !ExpansionPermitted || CashCents < price || !layout.CanExpand(gate) ||
                !CanBuildExpansion(kind))
                return false;

            var section = layout.AddSection(gate.Destination, kind);
            var playCenter = section.Root.GetComponentInChildren<MallPlayCenter>();
            var expoHall = section.Root.GetComponentInChildren<MallExpoHall>();
            var transitLobby = section.Root.GetComponentInChildren<MallTransitLobby>();
            if (!BakeNavigation() || !HasRoute(gate.VisitorPoint.position, section.Root.position) ||
                !HasRoute(layout.LeasingEntrance.position, office.MeetingSpot.position) ||
                playCenter != null && !HasRoute(gate.VisitorPoint.position, playCenter.ViewingPosition(0)) ||
                expoHall != null && !HasRoute(gate.VisitorPoint.position, expoHall.AudiencePosition) ||
                transitLobby != null && !HasRoute(gate.VisitorPoint.position, transitLobby.ArrivalPoint.position))
            {
                layout.RollBack(gate.Destination);
                BakeNavigation();
                RefreshWalkers();
                Debug.LogError($"Section {gate.DestinationLabel} could not be connected to the mall.");
                return false;
            }

            CashCents -= price;
            RegisterExpansion(gate.Destination, section);
            PickModelBlock();
            if (expoHall != null)
                UpdateCommunityCalendar();
            if (transitLobby != null)
                UpdateTransitLobbies();
            if (PowerReduced)
                ApplyPowerLighting();
            TargetExpansion = null;
            RefreshWalkers();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        private bool CanBuildExpansion(ExpansionKind kind) => kind switch
        {
            ExpansionKind.Retail => true,
            ExpansionKind.Courtyard => CanSelectCourtyard,
            ExpansionKind.FoodCourt or ExpansionKind.PlayCenter => progression.Tier >= 2,
            ExpansionKind.Anchor or ExpansionKind.ExpoHall => progression.Tier >= 3,
            ExpansionKind.TransitLobby => progression.Tier >= 4,
            _ => false
        };

        private void RegisterExpansion(Vector2Int grid, MallLayout.Section section)
        {
            if (section.Kind == ExpansionKind.Courtyard)
            {
                CourtyardCell = grid;
                communityCalendar = section.Root.GetComponentInChildren<MallCommunityCalendar>();
                UpdateCommunityCalendar();
            }
            RegisterKiosks(section.Root);
            vendingMachines += section.Root.GetComponentsInChildren<MallVendingMachine>().Length;
            var newSlots = section.Root.GetComponentsInChildren<ShopSlot>();
            slots.AddRange(newSlots);
            if (section.FoodCourt)
            {
                foodCourts.Add(grid);
                var cafe = Array.Find(founderTenants, tenant => tenant.Template.Kind == ShopKind.Cafe);
                for (int i = 0; i < newSlots.Length; i++)
                {
                    string id = FormattableString.Invariant($"food-court:{grid.x}:{grid.y}:{i}");
                    string name = $"{ApplicantNames[i]} ({MallLayout.Label(grid)})";
                    tenants.Add(MallFixtures.BuildTenant(tenantGroup, art, name, cafe.Template, cafe.MaxShare, i + 8, id));
                }
                AddSpecialtyApplicant(grid, ShopKind.Deli, "deli", "Wren Vale", 23);
                AddSpecialtyApplicant(grid, ShopKind.Pizza, "pizza", "Pia Russo", 29);
                AddSpecialtyApplicant(grid, ShopKind.Noodles, "noodles", "Rei Ito", 30);
                AddSpecialtyApplicant(grid, ShopKind.Gelato, "gelato", "Ari Frost", 31);
            }
            else if (section.Kind == ExpansionKind.Anchor)
            {
                anchorCells.Add(grid);
                AddSpecialtyApplicant(grid, ShopKind.Warehouse, "warehouse", "Tess Rios", 15);
                AddSpecialtyApplicant(grid, ShopKind.Department, "department", "Nia Brooks", 25);
                AddSpecialtyApplicant(grid, ShopKind.Superstore, "superstore", "Leon West", 26);
            }
            else if (section.Kind == ExpansionKind.PlayCenter)
            {
                var center = section.Root.GetComponentInChildren<MallPlayCenter>();
                playCenters.Add(grid, center);
                center.SetOpen(Phase == DayPhase.Trading);
            }
            else if (section.Kind == ExpansionKind.ExpoHall)
                expoHalls.Add(grid, section.Root.GetComponentInChildren<MallExpoHall>());
            else if (section.Kind == ExpansionKind.TransitLobby)
            {
                var lobby = section.Root.GetComponentInChildren<MallTransitLobby>();
                transitLobbies.Add(grid, lobby);
                mallAudio.ConnectShuttle(lobby);
            }
            else
            {
                AddApplicantsForSection(grid, newSlots.Length);
                AddSpecialtyApplicant(grid, ShopKind.Robotics, "robotics", "Rene Voss", 13);
                AddSpecialtyApplicant(grid, ShopKind.ResearchLab, "research", "Parker Yu", 17);
                AddSpecialtyApplicant(grid, ShopKind.RoleplayClub, "roleplay", "Fable Cole", 19);
                AddSpecialtyApplicant(grid, ShopKind.LanternAtelier, "lanterns", "Lark Snow", 20);
                AddSpecialtyApplicant(grid, ShopKind.Arcade, "arcade", "Joss Page", 24);
            }
            expansions.Add(grid);
        }

        private void AddApplicantsForSection(Vector2Int grid, int count)
        {
            string section = MallLayout.Label(grid);
            for (int i = 0; i < count; i++)
            {
                var profile = founderTenants[i % RepeatProfileCount];
                string personName = ApplicantNames[i % ApplicantNames.Length];
                string name = section == "HUB" ? personName : $"{personName} ({section})";
                string id = FormattableString.Invariant($"section:{grid.x}:{grid.y}:{i}");
                tenants.Add(MallFixtures.BuildTenant(tenantGroup, art, name, profile.Template, profile.MaxShare, i + 4, id));
            }
        }

        internal void SetAdvertisedShare(int share)
        {
            advertisedShare = Mathf.Clamp(share, MinShare, MaxAdvertisedShare);
            office.WriteRate(AdvertisedShare, RecruitmentPaused);
            SavePlanningCheckpoint();
        }

        internal void SetOfferShare(int share)
        {
            if (CanHandleOffers && applicant != null && applicant.AtDestination)
                applicant.SetDraft(Mathf.Clamp(share, MinShare, MaxNegotiatedShare));
        }

        internal bool RejectApplicant() => applicant != null && applicant.AtDestination && DeclineOffer(applicant);

        private bool DeclineOffer(MallTenant visitor)
        {
            if (!CanHandleOffers || visitor == null || Array.IndexOf(offers, visitor) < 0)
                return false;

            visitor.Dismiss(layout.Exit, Time.time + DeclineCooldown);
            RemoveOffer(visitor);
            if (TargetTenant == visitor) TargetTenant = null;
            return true;
        }

        internal bool TryAcceptApplicant()
        {
            if (!CanHandleOffers || applicant == null || !applicant.AtDestination || applicant.TryCounter())
                return false;

            var slot = FindVacantSlot(applicant);
            if (slot == null)
                return false;

            return OpenApprovedShop(applicant, slot, false);
        }

        private bool OpenApprovedShop(MallTenant tenant, ShopSlot slot, bool direct)
        {
            var shop = CreateShop(tenant, slot);
            office.Annex.Apply(progression, kind => kind == shop.Kind || IsShopTypeOpen(kind));
            if (!BakeNavigation() || !HasShopRoutes(shop, leases.Count) ||
                direct && !tenant.PresentOffer(layout.LeasingEntrance, shop.TenantSpot, fillShare))
            {
                shop.gameObject.SetActive(false);
                Destroy(shop.gameObject);
                office.Annex.Apply(progression, IsShopTypeOpen);
                BakeNavigation();
                RefreshWalkers();
                Debug.LogError($"Routes could not be built for {shop.ShopName} in {slot.Address}.");
                return false;
            }

            tenant.SignLease(shop, slot);
            slot.Reserve();
            SkipFillBay(slot);
            leases.Add(tenant);
            UpdateCommunityCalendar();
            progression.RecordOpening(shop.Kind);
            RefreshProgression();
            RemoveOffer(tenant);
            DismissIncompatibleOffers();
            if (!direct && TargetTenant == tenant) TargetTenant = null;
            RefreshWalkers();
            if (Phase == DayPhase.WaitingForLease)
                BeginTrading();
            else if (Phase == DayPhase.Ready)
            {
                // The closing bill and payout line were frozen when registers closed.
                tenant.PrepareClosedShop();
                SavePlanningCheckpoint();
            }
            else
            {
                baysUsedToday.Add(slot);
                tenant.OpenShop();
                if (slot.KioskOnly) AddKioskVisitors();
            }
            return true;
        }

        public bool CanEndLease(MallTenant tenant) => Phase is DayPhase.Trading or DayPhase.Ready &&
            tenant != null && tenant.AtDestination && (!Collecting || tenant.PaidToday) && leases.Contains(tenant);

        internal bool TryEndLease(MallTenant tenant)
        {
            if (!CanEndLease(tenant))
                return false;

            var shop = tenant.Shop;
            shop.gameObject.SetActive(false);
            office.Annex.Apply(progression, kind => leases.Exists(t => t != tenant && t.Shop.Kind == kind));
            if (!BakeNavigation())
            {
                shop.gameObject.SetActive(true);
                office.Annex.Apply(progression, IsShopTypeOpen);
                BakeNavigation();
                RefreshWalkers();
                return false;
            }

            foreach (var visitor in visitors)
                if (visitor != null && visitor.IsVisiting(shop))
                    visitor.SkipClosedShop(shop);

            if (shop.Kind == ShopKind.Collectibles) CancelFanArrivals();
            if (thief?.Target == tenant) RemoveThief();
            leases.Remove(tenant);
            EndFoodLease(tenant);
            CancelPostForClosedShop(tenant);
            strikingTenants.Remove(tenant);
            UpdateCommunityCalendar();
            securityReports.Remove(tenant);
            CancelGuardDispatch(tenant);
            radioGuard?.Cancel(tenant);
            if (serviceOwner == tenant) EndService(false);
            if (RoboticsFault == tenant)
            {
                RoboticsFault = null;
                technician?.Cancel();
            }
            ClearTrialFault(tenant);
            if (RelocatingTenant == tenant)
                RelocatingTenant = null;
            RefreshProgression();
            LastVacatedBay = tenant.Bay.Address;
            LastVacancyTime = Time.time;
            tenant.Bay.ReopenForLeasing();
            TargetTenant = null;

            if (Phase == DayPhase.Trading && (tenant.DayCutCents > 0 || tenant.UnpaidCents > 0))
            {
                finalPayouts.Add(tenant);
                tenant.WaitForSettlement(layout.LeasingEntrance);
            }
            else
                ReleaseTenant(tenant);

            RefreshWalkers();
            SavePlanningCheckpoint();
            return true;
        }

        private MallShop CreateShop(MallTenant tenant, ShopSlot slot)
        {
            var origin = slot.ShopOrigin;
            var shop = slot.FoodOnly ? MallFixtures.BuildKiosk(origin, art, tenant.Template.Kind)
                : Instantiate(tenant.Template, origin.position, origin.rotation, origin);
            shop.FitBay(slot);
            shop.BindLease(tenant, art);
            if (slot.FoodOnly) AddBiteAward(shop);
            tenant.SetLayout(layout);
            shop.FitLighting(slot, PowerBrightness);
            mallAudio.ConnectRegister(shop);
            return shop;
        }

        private void PlayClosingSound()
        {
            Vector3 nearest = default;
            float distance = 25f * 25f;
            foreach (var lease in leases)
            {
                Vector3 source = lease.Bay.Frontage.position + Vector3.up;
                float squaredDistance = (source - PlayerPosition).sqrMagnitude;
                if (squaredDistance >= distance)
                    continue;
                distance = squaredDistance;
                nearest = source;
            }
            if (distance < 25f * 25f)
                mallAudio.PlayClosing(nearest);
        }

        internal void PlayVisitorFootstep(Vector3 position) => mallAudio.PlayVisitorFootstep(position, player.View.transform.position);

        private bool HasShopRoutes(MallShop shop, int leaseIndex)
        {
            layout.VisitorDoors(shop.CheckoutPosition, out var entry, out var exit);
            Vector3 settlement = office.SettlementSpot(leaseIndex % settlementLine.Length).position;
            bool entryRoute = HasRoute(entry.position, shop.CheckoutPosition);
            bool exitRoute = HasRoute(shop.CheckoutPosition, exit.position);
            bool payoutRoute = HasRoute(shop.TenantSpot.position, settlement) ||
                layout.TryBuildSectionRoute(shop.TenantSpot.position, settlement, out _);
            if (entryRoute && exitRoute && payoutRoute)
            {
                shop.FitExtraCheckoutSpace(art);
                return true;
            }
            Debug.LogWarning($"{shop.name} at {shop.transform.position} lacks a complete route. Entry {entryRoute}, exit {exitRoute}, settlement {payoutRoute}.");
            return false;
        }

        private void ReleaseTenant(MallTenant tenant)
        {
            Destroy(tenant.Shop.gameObject);
            tenant.EndLease(layout.Exit, Time.time + DeclineCooldown);
        }

        // Previewing another desk must not switch applicants or borrow the selected bay.
        internal ShopSlot FindVacantSlot(MallTenant offer)
        {
            if (offer == null) return null;
            var kind = offer.Template.Kind;
            var held = offer.OfferBay;
            if (held != null)
                return !held.IsOccupied && held.Allows(kind) && !HeldForAnother(held, offer) ? held : null;

            ShopSlot first = null;
            foreach (var slot in slots)
            {
                if (slot.IsOccupied || !slot.Allows(kind) || HeldForAnother(slot, offer)) continue;
                // A cafe can fit a regular shop, but gets first choice of a food court stall.
                if (kind != ShopKind.Cafe || slot.FoodOnly) return slot;
                first ??= slot;
            }
            return first;
        }

        internal bool CanChooseBay(ShopSlot bay) => CanHandleOffers && applicant != null && bay != null &&
            slots.Contains(bay) && !bay.IsOccupied && !HeldForAnother(bay, applicant) && bay.Allows(applicant.Template.Kind);

        internal bool SetPreferredBay(ShopSlot bay)
        {
            if (!CanChooseBay(bay))
                return false;
            SelectLeaseBay(preferredBay == bay ? null : bay);
            return true;
        }

        private void SelectLeaseBay(ShopSlot bay)
        {
            if (preferredBay != null)
                preferredBay.ShowLeaseSelection(false);
            if (applicant == null) return;
            applicant.OfferBay = bay;
            SkipFillBay(bay);
            if (preferredBay != null)
                preferredBay.ShowLeaseSelection(true);
        }

        private void BeginTrading()
        {
            ResetToyRush();
            ResetShowDay();
            ResetCoins();
            BeginRallyDay();
            ResetDogDay();
            NewFoodDay();
            postMessageUntil=0;
            NewOrbitDay();
            LastPayoutTime = float.NegativeInfinity;
            RelocatingTenant = null;
            ReviewingLease = null;
            BeginVending();
            GrossCents = 0;
            CutDueCents = 0;
            CollectedCents = 0;
            AccountantCollectedCents = 0;
            LastVerifiedBay = null;
            ClerkReviewsToday = 0;
            RefreshProgression();
            RemainingPayouts = 0;
            baysUsedToday.Clear();
            PrepareLeaseStrike();
            if (leases.Count == 0)
            {
                Phase = DayPhase.WaitingForLease;
                office.SetOpen(false);
                PreparePromotion();
                PrepareCommunityDay();
                office.WriteDemand(Day, demand);
                RefreshLedger();
                SavePlanningCheckpoint();
                return;
            }

            foreach (var lease in leases)
            {
                bool striking = strikingTenants.Contains(lease);
                if (!striking)
                    baysUsedToday.Add(lease.Bay);
                lease.Shop.OpenedWithMall = !striking;
                lease.OpenShop(striking);
            }

            Phase = DayPhase.Trading;
            mainDoorsOnlyToday = MainDoorsOnly;
            ApplyPowerLighting();
            layout.SetPublicDoorsOpen(true);
            phaseEndsAt = Time.time + TradingDuration;
            CheckRoboticDemonstrations();
            PreparePromotion();
            PrepareCommunityDay();
            PrepareCustomerDay();
            OpenModelDay();
            if (ServiceOffer(out _) != null)
            {
                serviceNote = "Service run · Tab / Waypoints";
                serviceNoteUntil = Time.time + 8f;
            }
            office.SetOpen(true);
            office.WriteDemand(Day, demand);
            RefreshProgression();
            RefreshLedger();
        }

        private void CloseRegisters()
        {
            foreach (var visitor in visitors)
                visitor.FinishVisit();

            settlementQueue.Clear();
            settlementQueue.AddRange(leases);
            settlementQueue.AddRange(finalPayouts);
            CutDueCents = 0;
            foreach (var lease in leases)
                CutDueCents += lease.PrepareSettlement(finalPayment: false);
            foreach (var lease in finalPayouts)
                CutDueCents += lease.PrepareSettlement(finalPayment: true);
            CategorizeSettlement();
            closingBill = EstimateOperatingBill();
            RemainingPayouts = settlementQueue.Count;
            // Owners can queue in the background while the player manages tomorrow.
            Phase = DayPhase.Ready;
            CheckpointStatus = null;
            StartCollectionLine();
        }

        private void StartCollectionLine()
        {
            nextAutomaticCollection = Time.time;
            nextSettlement = 0;
            office.SetCollections(officeSettlementQueue.Count > 0);
            for (int i = 0; i < settlementLine.Length; i++)
                CallNextTenant(i);
            RefreshProgression();
            if (RemainingPayouts == 0)
                FinishSettlement();
            else
                RefreshLedger();
        }

        private void CallNextTenant(int spot)
        {
            var next = nextSettlement < officeSettlementQueue.Count ? officeSettlementQueue[nextSettlement++] : null;
            settlementLine[spot] = next;
            if (next != null)
                next.ReturnToOffice(office.SettlementSpot(spot), spot);
        }

        internal bool CanCollect(MallTenant tenant) => Collecting && tenant != null &&
            tenant == settlementLine[0] && tenant.AtDestination && !tenant.PaidToday;

        internal int LinePosition(MallTenant tenant) => Collecting && tenant != null
            ? Array.IndexOf(settlementLine, tenant) + 1 : 0;

        internal bool TryCollect(MallTenant tenant) => TryCollect(tenant, automatic: false);

        internal bool CanNegotiateDispute(MallTenant tenant) => CanCollect(tenant) && tenant.HasPaymentDispute;

        internal bool TryResolvePaymentDispute(MallTenant tenant) => TrySettleAtCut(tenant, MallPricing.ComfortableShare);

        private bool TrySettleAtCut(MallTenant tenant, int share)
        {
            if (!CanNegotiateDispute(tenant) || share < MinShare || share > DisputeShareLimit(tenant))
                return false;

            tenant.ResolveByLoweringCut(share);
            return TryCollect(tenant);
        }

        internal bool TryResolveCollectiveDispute()
        {
            if (!Collecting || !progression.AccountantHired || PendingDisputes < CollectiveDisputeMinimum)
                return false;

            foreach (var tenant in settlementQueue)
                if (tenant.HasPaymentDispute && !tenant.PaidToday)
                    tenant.ResolveByLoweringCut(MallPricing.ComfortableShare);
            nextAutomaticCollection = Time.time;
            RefreshProgression();
            return true;
        }

        private bool TryCollect(MallTenant tenant, bool automatic)
        {
            if (!CanCollect(tenant) || automatic && tenant.HasPaymentDispute)
                return false;

            CollectFromLine(tenant, automatic, 0);
            return true;
        }

        private void CollectFromLine(MallTenant tenant, bool automatic, int spot)
        {
            if (ReviewingLease == tenant)
                ReviewingLease = null;
            ApplyPayout(tenant, automatic);
            if (tenant.Shop != null)
                tenant.WaitAtShop();
            if (spot >= 0)
            {
                for (int i = spot + 1; i < settlementLine.Length; i++)
                {
                    var waiting = settlementLine[i - 1] = settlementLine[i];
                    if (waiting != null)
                        waiting.ReturnToOffice(office.SettlementSpot(i - 1), i - 1);
                }
                CallNextTenant(settlementLine.Length - 1);
            }
            office.SetCollections(settlementLine[0] != null);
            UpdateAfterPayouts();
        }

        private void ApplyPayout(MallTenant tenant, bool automatic)
        {
            LastPayoutCents = tenant.CollectCut();
            LastPayoutByAccountant = automatic;
            if (automatic)
            {
                AccountantCollectedCents += LastPayoutCents;
                office.ProgressionStations.RecordAccountantPayout();
            }
            CashCents += LastPayoutCents;
            CollectedCents += LastPayoutCents;
            CutDueCents -= tenant.SettlementDueCents;
            LastPayoutTime = Time.time;
            RemainingPayouts--;
            if (finalPayouts.Remove(tenant))
                ReleaseTenant(tenant);
        }

        private void UpdateAfterPayouts()
        {
            RefreshProgression();
            if (RemainingPayouts == 0)
                FinishSettlement();
            else
                RefreshLedger();
        }

        internal bool CanBuyComponent(MallTenant tenant)
        {
            if (Phase is not (DayPhase.Trading or DayPhase.Ready) || tenant == null || !tenant.AtDestination ||
                Collecting && !tenant.PaidToday || !leases.Contains(tenant))
                return false;

            var kind = tenant.Shop.Kind;
            return MallProgression.Component(kind).Name != null && !progression.OwnsComponent(kind);
        }

        internal bool TryBuyComponent(MallTenant tenant)
        {
            if (!CanBuyComponent(tenant))
                return false;

            var kind = tenant.Shop.Kind;
            int cost = MallProgression.Component(kind).PriceCents;
            if (CashCents < cost)
                return false;

            CashCents -= cost;
            progression.RecordPurchase(kind);
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal string WorkshopParts { get; private set; }

        private string WorkshopPart(ShopKind source) =>
            $"{(progression.OwnsComponent(source) ? "[x]" : "[ ]")} {MallProgression.Component(source).Name}  /  {Supplier(source)}";

        internal bool TryBuildPrototype(PrototypeRecipe recipe)
        {
            var design = MallProgression.Recipe(recipe);
            if (Phase is DayPhase.Foreclosed or DayPhase.Unavailable || !progression.RecipePending(recipe) ||
                progression.PartsOwned(recipe) != design.Sources.Length ||
                CashCents < design.PriceCents)
                return false;

            CashCents -= design.PriceCents;
            progression.RecordPrototype(recipe);
            if (recipe == PrototypeRecipe.Minimap)
                MapVisible = true;
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal bool TryHireAccountant()
        {
            if (progression.AccountantHired || !HasAccountingPractice || CashCents < MallProgression.AccountantPriceCents)
                return false;

            CashCents -= MallProgression.AccountantPriceCents;
            progression.HireAccountant();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal bool TryHireMarketAnalyst()
        {
            if (progression.AnalystHired || !HasMarketingAgency || CashCents < MallProgression.AnalystPriceCents)
                return false;

            CashCents -= MallProgression.AnalystPriceCents;
            progression.HireAnalyst();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        private void RefreshProgression()
        {
            RefreshPostCounter();
            foreach (var tenant in leases)
                if (tenant.Shop.Kind==ShopKind.Pets)
                    tenant.Shop.GetComponentInChildren<BiscuitStand>(true)?.SetAdopted(progression.WhistleOwned);
            // Resolve the desk selection on crafting, advancing a tier and restoring a save.
            if (!progression.RecipePending(SelectedRecipe))
            {
                for (int i = 0; i < GadgetCount; i++)
                {
                    if (!progression.RecipePending((PrototypeRecipe)i)) continue;
                    SelectedRecipe = (PrototypeRecipe)i;
                    break;
                }
            }
            // Most room changes share the lease's navigation bake. A newly completed
            // tier can also unlock the trader without signing another lease.
            if (office.Annex.Apply(progression, IsShopTypeOpen) && navigationData != null)
            {
                if (BakeNavigation())
                    RefreshWalkers();
                else
                    Debug.LogError("Could not update navigation for the office building.");
            }
            office.Annex.ClearNewPartitions(player);
            player.SetGripSneakers(progression.OwnsComponent(ShopKind.Apparel));
            UpdatePromotionDemand();
            UnservedDemandLine = progression.AnalystHired ? demand.UnservedDemand(leases, founderTenants, progression) : null;
            var design = MallProgression.Recipe(SelectedRecipe);
            WorkshopParts = progression.RecipePending(SelectedRecipe)
                ? string.Join("\n", Array.ConvertAll(design.Sources, WorkshopPart)) : null;
            string recipeCard = WorkshopParts == null ? "All available gadgets built\nTab   /   Items"
                : design.Name + "\n" + WorkshopParts;
            office.ProgressionStations.Refresh(progression, demand, HasAccountingPractice, HasMarketingAgency,
                AccountantCollectedCents, PendingDisputes, recipeCard, HasSecurityPractice,
                Reputation, NextSecurityReport, GuardAssignment, UnservedDemandLine, LastLowTraffic, LastQuietWing);
            office.ProgressionStations.WriteStrikeStatus(TradingStrikeCount);
            office.ProgressionStations.WriteContractor(progression, HasHardwareStore, NextRoboticsIssue,
                TechnicianResponding, TechnicianRepairing);
            office.ProgressionStations.WritePrototypeDisplay(progression, LanternTrial == TraderTrial.UpgradeOwned,
                QuantumGrappleUnlocked, BetaWaveUnlocked, DispatchBeaconUnlocked);
            office.ProgressionStations.WriteInvestigator(progression, HasInvestigationFirm, AuditTarget,
                LastVerifiedBay, AuditableTenant, ClerkReviewing);
            office.ProgressionStations.WriteSecurityChief(progression.SecurityChiefHired, AutomaticGuardDispatch);
            office.ProgressionStations.WriteLeasing(progression.CoordinatorHired, LeasingModeLabel);
            office.ProgressionStations.FitPanels();
            RefreshOwnerReports();
            UpdateTransitLobbies();
            RefreshDirectoryDisplay();
        }

        // Finish only the original day's outstanding cuts. New leases start tomorrow.
        // No path, arrival, staff member or dispute decision is needed to reopen.
        internal bool CompleteOutstandingPayments()
        {
            if (!Collecting) return false;
            foreach (var tenant in settlementQueue)
                if (!tenant.PaidToday)
                    ApplyPayout(tenant, automatic: progression.AccountantHired);
            FinishSettlement();
            return true;
        }

        internal bool TryStartNextDay()
        {
            if (Phase == DayPhase.Closing) CloseRegisters();
            if (Collecting) CompleteOutstandingPayments();
            if (Phase != DayPhase.Ready)
                return false;

            if (NightActive)
            {
                EndNight(false);
                messageUntil = 0;
            }
            pickOvertime=false;
            mallAudio.PlayLightSwitch(office.SwitchTarget.bounds.center);
            Day++;
            demand.AdvanceDay(Day);
            BeginTrading();
            return true;
        }

        internal CheckoutResult CompleteCheckout(MallShop shop, float willingness, int rayBudgetCents = 0)
        {
            if (Phase is not (DayPhase.Trading or DayPhase.Closing))
                return CheckoutResult.Refused;

            var lease = leases.Find(tenant => tenant.Shop == shop);
            if (lease == null || shop.OnStrike || shop.CheckoutInterrupted)
                return CheckoutResult.Refused;

            if (rayBudgetCents <= 0 && !MallPricing.AcceptsPrice(lease.AgreedShare, willingness))
            {
                CheckTheftRisk(lease, priceRefusal: true);
                shop.ShowPriceRefusal();
                priceRefusalsToday++;
                return CheckoutResult.Refused;
            }
            if (rayBudgetCents <= 0) CheckTheftRisk(lease, priceRefusal: false);

            int previousSales = shop.GrossCents;
            int previousCut = lease.DayCutCents;
            shop.RecordSale(rayBudgetCents > 0 ? rayBudgetCents : lease.CheckoutPriceCents);
            int receipt = shop.GrossCents - previousSales;
            int cut = lease.DayCutCents - previousCut;
            GrossCents += receipt;
            CutDueCents += cut;
            CountCustomerPurchase(lease.Bay, receipt, cut);
            RefreshLedger();
            return CheckoutResult.Purchased;
        }

        private void RefreshLedger()
        {
            bool settled = !Collecting && Phase is DayPhase.Ready or DayPhase.Foreclosed;
            string shareLabel = settled ? $"Collected   {Money(CollectedCents)}" : $"Cut due   {Money(CutDueCents)}";
            string billLabel = settled ? "Operating bill" : "Estimated bill";
            string result = ArrearsCents > 0 ? $"\nOverdue   {Money(ArrearsCents)}  /  {DaysInArrears}d" :
                settled ? $"\nOperating net   {Money(CollectedCents + VendingCents - OperatingBillCents)}" : "";
            office.WriteLedger($"Cash   {Money(CashCents)}\nDay {Day} sales   {Money(GrossCents)}\n{shareLabel}\n"
                + (VendingCents > 0 ? $"Vending   {Money(VendingCents)}\n" : "")
                + $"{billLabel}   {Money(OperatingBillCents)}{result}");
        }

        public static string Money(int cents) =>
            (cents < 0 ? "-$" : "$") + Math.Abs(cents / 100m).ToString(cents % 100 == 0 ? "N0" : "N2", CultureInfo.InvariantCulture);

        internal int MapRevision { get; private set; }

        private bool BakeNavigation()
        {
            Physics.SyncTransforms();
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(layout.Geometry, 1 << 0, NavMeshCollectGeometry.PhysicsColliders, 0,
                new List<NavMeshBuildMarkup>(), sources);

            // A corner shop has two doors. Keep through traffic in the public aisles
            // while still letting shoppers approach a purchase from either entrance.
            const int shopInterior = 3;
            NavMesh.SetAreaCost(shopInterior, 2.4f);
            foreach (var bay in layout.Geometry.GetComponentsInChildren<ShopSlot>())
            {
                if (bay.SideFrontage == null)
                    continue;
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox,
                    transform = bay.transform.localToWorldMatrix,
                    size = new Vector3(bay.Dimensions.x - 0.25f, 1f, bay.Dimensions.y - 0.25f),
                    area = shopInterior
                });
            }

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.32f;
            settings.agentHeight = 1.75f;
            settings.agentClimb = 0.24f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.105f;
            var bounds = layout.NavigationBounds();
            if (navigationData == null)
            {
                navigationData = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                if (navigationData == null)
                    return false;
                navigation = NavMesh.AddNavMeshData(navigationData);
            }
            else if (!NavMeshBuilder.UpdateNavMeshData(navigationData, settings, sources, bounds))
                return false;

            if (!navigation.valid || !NavMesh.SamplePosition(layout.Exit.position, out var exitFloor, 0.8f, NavMesh.AllAreas))
                return false;
            ExitPosition = exitFloor.position;
            layout.RefreshOfficeSigns(office.MeetingSpot.position);
            MapRevision++;
            return true;
        }

        private void RefreshWalkers()
        {
            thief?.RefreshRoute();
            if (VaultActive) vault.RefreshVaultRoute();
            guard?.RefreshRoute();
            reliefGuard?.RefreshRoute();
            radioGuard?.RefreshRoute();
            technician?.RefreshRoute();
            office.ProgressionStations.Accountant.RefreshRoute();
            foreach (var robot in roamingDemonstrators.Values)
                if (robot != null)
                    robot.RefreshRoute();
            foreach (var visitor in visitors)
                if (visitor != null)
                    visitor.RefreshRoute();
            foreach (var tenant in tenants)
                if (tenant.isActiveAndEnabled)
                    tenant.RefreshRoute(layout.Exit);
        }

        private static bool HasRoute(Vector3 start, Vector3 destination) => MallWalkRoute.HasPath(start, destination);

        internal Transform FindVisitorExit(Vector3 position) => layout.VisitorExit(position);

        internal MallCustomerSeat RestoreSeat(Vector3 point) => layout.SavedSeat(point);

        internal MallShop DessertNear(Vector3 table)
        {
            if (Phase != DayPhase.Trading) return null;
            var court = layout.CellAt(table);
            foreach (var lease in leases)
                if (lease.Shop.Kind == ShopKind.Gelato && !lease.Shop.OnStrike &&
                    !lease.Shop.CheckoutInterrupted && !lease.Shop.CheckoutLineFull &&
                    layout.CellAt(lease.Shop.CheckoutPosition) == court)
                    return lease.Shop;
            return null;
        }

        internal MallCustomerSeat FindDiningSeat(MallShop restaurant, Vector3 visitorPosition) => Phase == DayPhase.Trading &&
            restaurant.Owner.Bay.FoodOnly
                ? layout.FindSeat(restaurant.CheckoutPosition, visitorPosition, dining: true) : null;

        internal MallCustomerSeat FindBenchSeat(MallShop visited, Vector3 visitorPosition) => Phase == DayPhase.Trading ?
            layout.FindSeat(visited.CheckoutPosition, visitorPosition, dining: false) : null;

        internal bool TimeForVisit(Vector3 position, Vector3 checkoutPosition, float speed) =>
            TimeForVisit(Vector3.Distance(position, checkoutPosition), speed);

        internal bool TimeForVisit(float routeDistance, float speed) =>
            Phase == DayPhase.Trading && Time.time + routeDistance / speed + 4f < sendVisitorsHomeAt;

        internal MallShop FindCheaperBranch(MallShop refused, NavMeshAgent visitor, ISet<MallShop> purchased)
        {
            MallShop closest = null;
            float distance = float.PositiveInfinity;
            int previousPrice = refused.Owner.CheckoutPriceCents;
            NavMeshPath route = null;
            foreach (var tenant in leases)
            {
                var shop = tenant.Shop;
                if (shop.Kind != refused.Kind || tenant.CheckoutPriceCents >= previousPrice ||
                    !shop.isActiveAndEnabled || shop.OnStrike || shop.CheckoutInterrupted || shop.CheckoutLineFull || purchased.Contains(shop))
                    continue;
                float directDistance = Vector3.Distance(visitor.transform.position, shop.CheckoutPosition);
                if (directDistance >= distance || !TimeForVisit(directDistance, visitor.speed))
                    continue;
                route ??= new NavMeshPath();
                if (!MallWalkRoute.TryPlan(visitor, shop.CheckoutPosition, route, out _, out float walk) ||
                    walk >= distance || !TimeForVisit(walk, visitor.speed))
                    continue;
                distance = walk;
                closest = shop;
            }
            return closest;
        }

        private void PrepareCustomerDay()
        {
            highPriceRefusalsToday = 0;
            reportedTheftToday = false;
            ScheduleTheft();
            SchedulePharmacy();
            ResetTrafficCounts();
            routeKinds.Clear();
            int kioskTypes = 0;
            occupiedRetailCells.Clear();
            foreach (var lease in leases)
            {
                if (lease.Shop.OnStrike)
                    continue;
                if (routeKinds.Add(lease.Shop.Kind) && lease.Bay.KioskOnly) kioskTypes++;
                var wing = layout.CellAt(lease.Bay.ShopOrigin.position);
                occupiedRetailCells.Add(wing);
                openingShopsByWing.TryGetValue(wing, out int openShops);
                openingShopsByWing[wing] = openShops + 1;
            }

            float arrivalWindow = TradingDuration * 0.84f;
            arrivalsLeft = 7 + (routeKinds.Count - kioskTypes) * 3 +
                Mathf.Clamp((Reputation - DefaultReputation) / 5, -5, 4);
            int additionalShoppingAreas = Mathf.Clamp(occupiedRetailCells.Count - 1, 0, 8);
            arrivalsLeft += additionalShoppingAreas * 4;
            dailyVisitorCapacity = customerLimit + additionalShoppingAreas * 5;
            // Keep the usual flow throughout the longer day. Special guest counts
            // and advertised kiosk bonuses still apply once per day.
            arrivalsLeft = Mathf.RoundToInt(arrivalsLeft * tradingSeconds / 45f);
            arrivalsLeft += eventVisitorsLeft + PreparePlayCenterVisits() + PrepareTransitVisitors();
            int restaurants = 0;
            int activeAnchors = 0;
            int activeArcades = 0;
            int activeKiosks = 0;
            foreach (var lease in leases)
            {
                if (lease.Shop.OnStrike)
                    continue;
                if (lease.Bay.FoodOnly)
                    restaurants++;
                else if (lease.Bay.AnchorOnly)
                    activeAnchors++;
                else if (lease.Bay.KioskOnly)
                    activeKiosks++;
                else if (lease.Shop.Kind == ShopKind.Arcade)
                    activeArcades++;
            }
            arrivalsLeft += restaurants * 4 + expoHalls.Count * 8;
            dailyVisitorCapacity += activeKiosks;
            arrivalsLeft += Mathf.Min(14, activeAnchors * 7);
            arcadeVisitorsLeft = activeArcades > 0 ? Mathf.Min(4, activeArcades + 1) : 0;
            arrivalsLeft += arcadeVisitorsLeft;
            if (demand.ActiveSurge is { } surge && leases.Exists(lease =>
                !lease.Shop.OnStrike && MallDemand.DemandLine(lease.Shop.Kind) == surge.Line))
                arrivalsLeft += surge.Value - 5;
            promotionVisitorsLeft = PromotionRunning ? PromotionGuests : 0;
            arrivalsLeft += promotionVisitorsLeft;
            if (ExtendedHours)
                arrivalsLeft += Mathf.CeilToInt(arrivalsLeft * 0.25f);
            arrivalsLeft += activeKiosks * KioskGuests;
            plannedArrivalsToday = arrivalsLeft;
            maxVisitsPerCustomer = routeKinds.Count >= 5 ? 3 : routeKinds.Count >= 2 ? 2 : 1;
            arrivalSpacing = Mathf.Clamp(arrivalWindow / arrivalsLeft, 0.35f, arrivalInterval);
            nextArrival = Time.time + Mathf.Min(0.6f, arrivalSpacing);
            lastArrivalAt = Time.time + arrivalWindow;
            sendVisitorsHomeAt = phaseEndsAt - 7f;
            sentVisitorsHome = false;
        }

        private void SpawnCustomer()
        {
            int index = customerIndex;
            nextArrival = Mathf.Max(nextArrival + arrivalSpacing, Time.time + 0.15f);
            var shop = ChooseCommunityVisit(index, out var eventWaypoint);
            MallPlayCenter center = null;
            MallTransitLobby shuttle = null;
            shop ??= ChoosePlayCenterVisit(index, out center, out eventWaypoint);
            shop ??= ChooseShuttleVisit(index, out shuttle);
            if (shop == null && foodCourts.Count > 0 && index % 5 == 1)
            {
                int diners = 0;
                foreach (var tenant in leases)
                    if (tenant.Bay.FoodOnly && !tenant.Shop.OnStrike && UnityEngine.Random.Range(0, ++diners) == 0)
                        shop = tenant.Shop;
            }
            var arcadeShop = shop == null && arcadeVisitorsLeft > 0 && index % 5 == 3 ?
                demand.ChooseShop(leases, UnityEngine.Random.value, onlyKind: ShopKind.Arcade) : null;
            shop ??= arcadeShop;
            var promotedShop = shop == null ? ChoosePromotionVisit(index) : null;
            shop ??= promotedShop;
            shop ??= demand.ChooseShop(leases, UnityEngine.Random.value, favoredLine: MallDemand.ShopperInterest(Day, dailyArrivals));
            if (shop == null || !SpawnVisitor(shop, index, eventWaypoint, center, shuttle))
                return;
            if (promotedShop != null)
                promotionVisitorsLeft--;
            if (arcadeShop != null)
                arcadeVisitorsLeft--;
            if (shuttle == null && shop.HostsGroupPlay && !eventWaypoint.HasValue && index % 3 == 1 &&
                arrivalsLeft > 0 && visitors.Count < dailyVisitorCapacity)
                SpawnVisitor(shop, customerIndex, null);
        }

        private bool SpawnVisitor(MallShop shop, int index, Vector3? eventWaypoint, MallPlayCenter center = null, MallTransitLobby shuttle = null)
        {
            Vector3? attraction = null;
            if (center != null)
                attraction = center.DisplayFor(nextPlayCenterVisitor / scheduledPlayCenters.Count);
            else if (expoHalls.Count > 0 && !eventWaypoint.HasValue && shuttle == null && index % 7 == 2)
            {
                int pick = index / 7 % expoHalls.Count;
                foreach (var hall in expoHalls.Values)
                {
                    if (pick-- > 0) continue;
                    var display = hall.Display(index / 7 / expoHalls.Count);
                    attraction = display.Focus;
                    eventWaypoint = display.View(index / 7);
                    break;
                }
            }
            var entry = shuttle != null ? shuttle.ArrivalPoint : layout.VisitorEntry(eventWaypoint ?? shop.CheckoutPosition);
            var position = entry.position + entry.right * (index % 3 - 1) * 0.65f;
            if (!NavMesh.SamplePosition(position, out var spawn, 0.8f, NavMesh.AllAreas))
                return false;

            var stops = new List<MallShop>(maxVisitsPerCustomer) { shop };
            routeKinds.Clear();
            routeKinds.Add(shop.Kind);
            int visitCount = center == null ? 1 + index % maxVisitsPerCustomer : 1;
            int? favoredLine = MallDemand.ShopperInterest(Day, dailyArrivals);
            while (stops.Count < visitCount)
            {
                var next = demand.ChooseShop(leases, UnityEngine.Random.value, routeKinds, shop.CheckoutPosition, favoredLine: favoredLine);
                if (next == null)
                    break;
                stops.Add(next);
                routeKinds.Add(next.Kind);
                shop = next;
            }
            if (stops.Count == 3)
            {
                Vector3 first = stops[0].CheckoutPosition;
                if ((stops[2].CheckoutPosition - first).sqrMagnitude < (stops[1].CheckoutPosition - first).sqrMagnitude)
                    (stops[1], stops[2]) = (stops[2], stops[1]);
            }

            customerIndex++;
            var customer = TakeVisitor(spawn.position, entry.rotation);
            bool parade = !attraction.HasValue && eventWaypoint.HasValue && CommunityBooking == CommunityTheme.CostumeParade;
            bool expoVisitor = !attraction.HasValue && eventWaypoint.HasValue && CommunityBooking == CommunityTheme.TechExpo;
            Vector3? paradeFinish = parade ? communityCalendar.AudiencePosition + new Vector3(8.25f, 0, 4.35f) : null;
            // Event guests arrive every third slot. Let their wardrobe cycle independently.
            int outfit = index + index / 3 + index / 9;
            if (customer.BeginVisit(this, stops.ToArray(), index, art.Jackets[outfit % art.Jackets.Length],
                art.Skin[(index + index / 7) % art.Skin.Length], eventWaypoint, paradeFinish, outfit,
                attraction, expoVisitor))
            {
                if (center != null)
                {
                    customer.FamilyStop(art,outfit,nextPlayCenterVisitor / scheduledPlayCenters.Count);
                    playCenterVisitorsLeft--;
                    nextPlayCenterVisitor++;
                }
                else if (eventWaypoint.HasValue && !attraction.HasValue)
                    eventVisitorsLeft--;
                else if (shuttle != null)
                {
                    shuttle.RecordArrival();
                    transitVisitorsLeft--;
                    nextTransitVisitor++;
                }
                if (center == null && (parade || lanternProcession && eventWaypoint.HasValue ||
                    localRoleplayGroups && stops[0].Kind == ShopKind.RoleplayClub))
                    customer.WearParadeColors(art, index);
                visitors.Add(customer);
                arrivalsLeft--;
                CountArrival();
                return true;
            }
            customer.Depart();
            visitorPool.Push(customer);
            return false;
        }

        private MallCustomer TakeVisitor(Vector3 position, Quaternion rotation)
        {
            while (visitorPool.TryPop(out var shopper))
            {
                if (shopper == null)
                    continue;
                shopper.transform.SetPositionAndRotation(position, rotation);
                shopper.gameObject.SetActive(true);
                return shopper;
            }
            return Instantiate(customerPrefab, position, rotation, visitorGroup);
        }

        private void RecycleDepartedVisitors()
        {
            for (int i = visitors.Count - 1; i >= 0; i--)
            {
                MallCustomer visitor = visitors[i];
                if (visitor != null && visitor.isActiveAndEnabled)
                    continue;
                visitors.RemoveAt(i);
                if (visitor != null)
                    visitorPool.Push(visitor);
            }
        }

        private void UpdateShopVisibility()
        {
            if (Time.unscaledTime < nextShopVisibilityUpdate)
                return;
            nextShopVisibilityUpdate = Time.unscaledTime + 0.12f;
            Vector3 observer = player.View.transform.position;
            foreach (var tenant in leases)
                tenant.Shop.RefreshVisibility(observer);
        }

        private void OnDestroy()
        {
            DisposePunchAudio();
            if (cork!=null) Destroy(cork);
            if (chime!=null) Destroy(chime);
            ReleaseBeatSounds();
            if (yap!=null) Destroy(yap);
            if (tweet!=null) Destroy(tweet);
            tillArt?.Dispose();
            if (coinSound!=null) Destroy(coinSound);
            if (sodaClip != null) Destroy(sodaClip);
            SaveOptions();
            if (IsPaused)
            {
                Time.timeScale = previousTimeScale;
                AudioListener.pause = audioWasPaused;
            }
            if (navigation.valid)
                navigation.Remove();
            if (navigationData != null)
                Destroy(navigationData);
        }
    }
}


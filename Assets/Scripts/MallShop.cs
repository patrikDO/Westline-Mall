using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    public sealed class MallShop : MonoBehaviour
    {
        private const int StandardWaitingPlaces = 3;
        private const int LargeBayWaitingPlaces = 5;
        private const float CheckoutScanSeconds = 0.66f;
        [SerializeField] private Transform[] browsePoints;
        [SerializeField] private Transform checkoutPoint;
        [SerializeField] private Transform tenantSpot;
        [SerializeField] private MallPersonVisual cashier;
        [SerializeField] private Transform frontage;
        [SerializeField] private Transform interior;
        [SerializeField] private TextMesh receipt;
        [SerializeField] private TextMesh terminal;
        [SerializeField] private TextMesh hoursSign;
        [SerializeField] private Transform shelves;
        [SerializeField] private Transform island;
        [SerializeField] private string shopName;
        [SerializeField] private string category;
        [SerializeField] private int ticketCents;
        [SerializeField] private ShopKind kind;
        [SerializeField] private MallDemoRobot demoRobot;
        [SerializeField] private MallArcadeCabinet[] arcadeCabinets;
        [SerializeField] private Material shoppingBagColor;

        private MallCustomer checkoutCustomer;
        private readonly List<MallCustomer> checkoutQueue = new(StandardWaitingPlaces);
        private int browseIndex;
        private float receiptTime;
        private float scanTime;
        private bool scanning;
        private bool terminalOffline;
        private Vector3 receiptOrigin;
        private Color saleColor;
        private TextMesh sideHoursSign;
        private Collider frontLeasePlacard;
        private Collider sideLeasePlacard;
        private Light shopLight;
        private float powerBrightness = 1f;
        private bool trading;
        private AudioSource checkoutSound;
        private AudioClip checkoutClip;
        private bool cornerShop;
        private bool kioskShop;
        private ShopSlot bay;
        private Renderer[] interiorView;
        private bool interiorHidden;

        public Vector3 CheckoutPosition => checkoutPoint.position;
        public Vector3 CashierPosition => cashier.transform.position;
        public Transform TenantSpot => tenantSpot;
        public string ShopName => shopName;
        public string Category => category;
        public int GrossCents { get; private set; }
        internal int VisitorCount { get; private set; }
        internal int CompletedSales { get; private set; }
        internal int PriceWalkouts { get; private set; }
        internal ShopKind Kind => kind;
        internal int BaseTicketCents => ticketCents;
        internal MallDemoRobot DemoRobot => demoRobot;
        internal Material ShoppingBagColor => shoppingBagColor;
        internal MallTenant Owner { get; private set; }
        internal bool OpenedWithMall { get; set; }
        internal bool OnStrike { get; private set; }
        internal Vector3 DisplayPosition => island.position;
        internal bool HostsGroupPlay => kind is ShopKind.Tabletop or ShopKind.RoleplayClub;
        internal int CheckoutCapacity { get; private set; } = StandardWaitingPlaces;
        internal bool HasExtraCheckoutSpace => CheckoutCapacity > StandardWaitingPlaces;
        internal int WaitingCustomers => checkoutQueue.Count;
        internal bool CheckoutLineFull => WaitingCustomers >= CheckoutCapacity;
        internal bool CashierDown => cashier.Down;
        internal bool ServingLunch => trading && bay != null && bay.FoodOnly && !OnStrike && !CashierDown && !CheckoutInterrupted;
        internal void PlayLunchChime()
        {
            if (checkoutSound != null && checkoutClip != null) checkoutSound.PlayOneShot(checkoutClip, .32f);
        }
        internal bool CheckoutInterrupted => demoRobot != null && demoRobot.Faulted;
        internal bool SellsGoods => kind is not (ShopKind.Accounting or ShopKind.Marketing or ShopKind.Security or
            ShopKind.Leasing or ShopKind.Investigations);
        internal float BrowsingSeconds => kind == ShopKind.Collectibles ? 5.4f : kind == ShopKind.Arcade ? 3.3f : HostsGroupPlay ? 4.4f : 1.6f;

        internal void Configure(Transform[] browsing, Transform checkout, Transform tenantPosition, MallPersonVisual worker,
            Transform storefront, Transform fixtures, Transform wallShelves, Transform displayIsland, TextMesh saleReceipt,
            TextMesh tillScreen, TextMesh sign, string displayName, string shopCategory, int saleCents, ShopKind shopKind, MallDemoRobot demonstrator,
            Material bagColor)
        {
            browsePoints = browsing;
            checkoutPoint = checkout;
            tenantSpot = tenantPosition;
            cashier = worker;
            frontage = storefront;
            interior = fixtures;
            shelves = wallShelves;
            island = displayIsland;
            receipt = saleReceipt;
            terminal = tillScreen;
            hoursSign = sign;
            shopName = displayName;
            category = shopCategory;
            ticketCents = saleCents;
            kind = shopKind;
            demoRobot = demonstrator;
            arcadeCabinets = shopKind == ShopKind.Arcade ? wallShelves.GetComponentsInChildren<MallArcadeCabinet>(true) : null;
            shoppingBagColor = bagColor;
        }

        internal void BatchShopFixtures(MallArt art)
        {
            art.BatchFixtures(frontage);
            if (ShopSlot.NeedsKiosk(kind) || ShopSlot.NeedsKitchen(kind))
                return;

            art.BatchFixtures(shelves);
            if (kind==ShopKind.Pets && island.GetComponentInChildren<BiscuitStand>(true) is { } stand)
            {
                art.BatchFixtures(stand.Model);
                art.BatchFixtures(island,stand.Model);
            }
            else if (!ShopSlot.NeedsAnchor(kind))
                art.BatchFixtures(island, demoRobot != null ? demoRobot.transform : null);
            art.BatchFixtures(checkoutPoint.parent, cashier.transform);
        }

        internal void FitBay(ShopSlot bay)
        {
            this.bay = bay;
            FitFrontage(frontage, bay.Frontage);
            kioskShop = bay.KioskOnly || bay.FoodOnly;
            if (kioskShop)
                return;

            cornerShop = bay.SideFrontage != null;
            if (cornerShop)
            {
                var side = Instantiate(frontage, transform);
                side.name = "Side storefront displays";
                FitFrontage(side, bay.SideFrontage);
                sideHoursSign = side.GetChild(hoursSign.transform.GetSiblingIndex()).GetComponent<TextMesh>();

                // Keep the front and right entry lanes clear and put checkout beyond their junction.
                var checkoutShift = new Vector3(0f, 0f, 4.65f);
                checkoutPoint.parent.localPosition += checkoutShift;
                cashier.transform.localPosition += checkoutShift;
                receiptOrigin += checkoutShift;
                shelves.localPosition += Vector3.forward * 0.83f;
                island.localPosition += new Vector3(-1.15f, 0, 0.4f);
                tenantSpot.localPosition += Vector3.left * 0.85f;
            }

            // Fixtures are authored for the standard courtyard wall bay.
            var size = bay.Dimensions;
            var scale = new Vector3(Mathf.Min(1f, size.x / 10.6f), 1f, Mathf.Min(1f, size.y / 10.45f));
            interior.localScale = scale;
            cashier.transform.localPosition = Vector3.Scale(cashier.transform.localPosition, scale);
            receiptOrigin = Vector3.Scale(receiptOrigin, scale);
            receipt.transform.localPosition = receiptOrigin;
            var visibleInside = new List<Renderer>();
            CollectVisibleRenderers(interior, visibleInside);
            CollectVisibleRenderers(cashier.transform, visibleInside);
            visibleInside.Add(receipt.GetComponent<MeshRenderer>());
            interiorView = visibleInside.ToArray();
        }

        private static void CollectVisibleRenderers(Transform root, List<Renderer> result)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                if (renderer.enabled)
                    result.Add(renderer);
        }

        internal void RefreshVisibility(Vector3 observer)
        {
            if (interiorView == null)
                return;

            Vector3 local = bay.ShopOrigin.InverseTransformPoint(observer);
            Vector2 halfSize = bay.Dimensions * 0.5f;
            bool inside = Mathf.Abs(local.x) < halfSize.x + 1.2f && Mathf.Abs(local.z) < halfSize.y + 1.2f;
            bool behind = local.y < 4.2f && !inside && IsBehindStorefront(bay.Frontage, observer) &&
                (bay.SideFrontage == null || IsBehindStorefront(bay.SideFrontage, observer));
            if (interiorHidden == behind)
                return;

            interiorHidden = behind;
            foreach (var renderer in interiorView)
                renderer.forceRenderingOff = behind;
        }

        private static bool IsBehindStorefront(Transform front, Vector3 observer) =>
            Vector3.Dot(observer - front.position, front.forward) > 1.4f;

        private static void FitFrontage(Transform display, Transform anchor)
        {
            display.SetLocalPositionAndRotation(anchor.localPosition, anchor.localRotation);
            display.localScale = anchor.localScale;
        }

        internal void BindLease(MallTenant owner, MallArt art)
        {
            Owner = owner;
            cashier.DressBranchCashier(owner.TenantId, art.Skin);
            var size = new Vector3(1.22f, 0.46f, 0.17f);
            frontLeasePlacard = MallOffice.InteractionTarget(hoursSign.transform, size);
            if (sideHoursSign != null)
                sideLeasePlacard = MallOffice.InteractionTarget(sideHoursSign.transform, size);
        }

        internal bool IsLeasePlacard(Collider collider) => collider == frontLeasePlacard || collider == sideLeasePlacard;

        internal void FitLighting(ShopSlot bay, float brightness)
        {
            if (bay.KioskOnly)
                return;

            shopLight = MallArt.Group(transform, "Shop fixture light", new Vector3(0, bay.AnchorOnly ? 4.25f : 3.75f, 0))
                .gameObject.AddComponent<Light>();
            shopLight.type = LightType.Point;
            shopLight.renderMode = LightRenderMode.ForceVertex;
            shopLight.color = new Color(1f, 0.93f, 0.82f);
            shopLight.range = Mathf.Clamp(Mathf.Min(bay.Dimensions.x, bay.Dimensions.y) * 0.6f, 4.25f, 8.2f);
            SetPowerBrightness(brightness);
        }

        internal void SetPowerBrightness(float brightness)
        {
            powerBrightness = brightness;
            if (shopLight != null)
                shopLight.intensity = (trading ? 0.52f : 0.21f) * brightness;
        }

        public void SetOpen(bool open)
        {
            if (open)
                OnStrike = false;
            trading = open;
            ResetDisplay();
            SetPowerBrightness(powerBrightness);
            cashier.gameObject.SetActive(!OnStrike);
            hoursSign.text = open ? "OPEN" : OnStrike ? "ON STRIKE" : "CLOSED";
            if (sideHoursSign != null)
                sideHoursSign.text = hoursSign.text;
        }

        private void ResetDisplay()
        {
            terminalOffline = CheckoutInterrupted;
            terminal.text = !trading ? "CLOSED" : terminalOffline ? "OFFLINE" : "READY";
        }

        internal void CloseForStrike()
        {
            OnStrike = true;
            SetOpen(false);
        }

        public void ResetSales()
        {
            GrossCents = 0;
            VisitorCount = 0;
            CompletedSales = 0;
            PriceWalkouts = 0;
        }

        internal void RestoreClosedSales(int cents, int visits, int purchases, int walkouts)
        {
            GrossCents = cents;
            VisitorCount = visits;
            CompletedSales = purchases;
            PriceWalkouts = walkouts;
            SetOpen(false);
        }

        private void Awake()
        {
            receiptOrigin = receipt.transform.localPosition;
            saleColor = receipt.color;
            receipt.gameObject.SetActive(false);
        }

        public Vector3 NextBrowsePosition() => NextBrowsePosition(out _);

        internal Vector3 NextBrowsePosition(out Vector3 lookAt, int fanTicket = 0)
        {
            if (kind == ShopKind.Collectibles && fanTicket > 0)
            {
                lookAt = island.position;
                var place = fanTicket switch
                {
                    1 => new Vector3(-.52f,0,-1.44f), 2 => new Vector3(1.54f,0,0),
                    3 => new Vector3(.54f,0,1.44f), 4 => new Vector3(-1.54f,0,0),
                    5 => new Vector3(.52f,0,-1.44f), _ => new Vector3(-.54f,0,1.44f)
                };
                return island.TransformPoint(place);
            }
            var point = browsePoints[browseIndex];
            browseIndex = (browseIndex + 1) % browsePoints.Length;
            if (point.parent == island)
                lookAt = island.position;
            else if (ShopSlot.NeedsAnchor(kind))
                lookAt = point.parent.position;
            else
                lookAt = point.position + point.forward;
            return point.position;
        }

        internal MallArcadeCabinet ArcadeNear(Vector3 aim)
        {
            if (arcadeCabinets == null)
                return null;
            MallArcadeCabinet nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var cabinet in arcadeCabinets)
            {
                var candidate = (cabinet.transform.position - aim).sqrMagnitude;
                if (candidate >= distance)
                    continue;
                nearest = cabinet;
                distance = candidate;
            }
            return nearest;
        }

        internal bool JoinCheckoutQueue(MallCustomer customer)
        {
            if (CheckoutLineFull || CheckoutInterrupted)
                return false;

            checkoutQueue.Add(customer);
            return true;
        }

        internal int CheckoutQueueIndex(MallCustomer customer) => checkoutQueue.IndexOf(customer);

        internal Vector3 CheckoutWaitingPoint(int index)
        {
            Vector3 direction = cornerShop || kioskShop ? -checkoutPoint.forward : checkoutPoint.forward;
            return CheckoutPosition + direction * (1.15f + index * 0.93f);
        }

        internal void FitExtraCheckoutSpace(MallArt art)
        {
            if (HasExtraCheckoutSpace || !cornerShop && !bay.AnchorOnly)
                return;

            while (CheckoutCapacity < LargeBayWaitingPlaces && HasQueueSpace(CheckoutCapacity))
                CheckoutCapacity++;
            if (!HasExtraCheckoutSpace)
                return;

            var markings = MallArt.Group(transform, "Checkout waiting marks", Vector3.zero);
            for (int index = 0; index < CheckoutCapacity; index++)
            {
                var position = markings.InverseTransformPoint(CheckoutWaitingPoint(index) + Vector3.up * 0.034f);
                var marker = MallArt.Block(markings, "Waiting mark", position, new(0.29f, 0.009f, 0.34f), art.Teal);
                marker.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            art.BatchFixtures(markings, releaseWithScope: true);
            var rendered = new List<Renderer>();
            CollectVisibleRenderers(markings, rendered);
            int oldLength = interiorView.Length;
            Array.Resize(ref interiorView, oldLength + rendered.Count);
            rendered.CopyTo(interiorView, oldLength);
        }

        private bool HasQueueSpace(int index)
        {
            var position = CheckoutWaitingPoint(index);
            return !NearDoor(bay.Frontage, position) && !NearDoor(bay.SideFrontage, position) &&
                NavMesh.SamplePosition(CheckoutWaitingPoint(index - 1), out var prior, 0.4f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(position, out var place, 0.35f, NavMesh.AllAreas) &&
                !NavMesh.Raycast(prior.position, place.position, out _, NavMesh.AllAreas);
        }

        private static bool NearDoor(Transform door, Vector3 position) => door != null &&
            Vector3.ProjectOnPlane(door.position - position, Vector3.up).sqrMagnitude < 2.25f;

        internal bool TryClaimCheckout(MallCustomer customer)
        {
            if (CashierDown || checkoutCustomer != null || checkoutQueue.Count == 0 || checkoutQueue[0] != customer || CheckoutInterrupted)
                return false;

            checkoutQueue.RemoveAt(0);
            checkoutCustomer = customer;
            return true;
        }

        public void ReleaseCheckout(MallCustomer customer)
        {
            if (checkoutCustomer == customer)
            {
                EndScan(customer);
                checkoutCustomer = null;
            }
            else
                checkoutQueue.Remove(customer);
        }

        internal bool TryBeginScan(MallCustomer customer)
        {
            if (customer == null || checkoutCustomer != customer)
                return false;
            if (receiptTime > 0f)
            {
                receiptTime = 0f;
                receipt.gameObject.SetActive(false);
            }
            scanning = true;
            terminal.text = $"TOTAL\n{MallPrototype.Money(customer.BasketCents)}";
            scanTime = CheckoutScanSeconds;
            if (SellsGoods)
                cashier.HoldProduct(ShoppingBagColor);
            return true;
        }

        internal void EndScan(MallCustomer customer)
        {
            if (checkoutCustomer != customer || !scanning)
                return;
            scanning = false;
            scanTime = 0f;
            cashier.ClearProduct();
            ResetDisplay();
        }
        internal void RecordVisit() => VisitorCount++;

        internal void SetCheckoutSound(AudioSource source, AudioClip clip)
        {
            checkoutSound = source;
            checkoutClip = clip;
        }

        public void RecordSale(int purchaseCents)
        {
            GrossCents += purchaseCents;
            CompletedSales++;
            terminal.text = $"PAID\n{MallPrototype.Money(purchaseCents)}";
            ShowReceipt($"+{MallPrototype.Money(purchaseCents)}", saleColor);
            if (checkoutSound != null)
                checkoutSound.PlayOneShot(checkoutClip, 0.38f);
        }

        public void ShowPriceRefusal()
        {
            PriceWalkouts++;
            terminal.text = "VOID";
            ShowReceipt("Too pricey", new Color(0.66f, 0.18f, 0.12f));
        }

        public void ShowUnpaidItem()
        {
            terminal.text = "UNPAID";
            ShowReceipt("Item taken", new Color(0.66f, 0.18f, 0.12f));
        }

        private void ShowReceipt(string message, Color color)
        {
            receipt.text = message;
            receipt.color = color;
            receipt.transform.localPosition = receiptOrigin;
            FaceReceiptToPlayer();
            receiptTime = 1.4f;
            receipt.gameObject.SetActive(true);
        }

        private void FaceReceiptToPlayer()
        {
            var view = Camera.main;
            if (view != null)
                receipt.transform.rotation = view.transform.rotation;
        }

        private void Update()
        {
            if (terminalOffline != CheckoutInterrupted)
                ResetDisplay();
            scanTime = Mathf.Max(0f, scanTime - Time.deltaTime);
            cashier.Work(Mathf.Sin(Mathf.PI * scanTime / CheckoutScanSeconds));
        }

        private void LateUpdate()
        {
            if (receiptTime <= 0f)
                return;

            receiptTime -= Time.deltaTime;
            receipt.transform.localPosition += Vector3.up * (0.4f * Time.deltaTime);
            FaceReceiptToPlayer();
            if (receiptTime <= 0f)
            {
                receipt.gameObject.SetActive(false);
                if (!scanning)
                    ResetDisplay();
            }
        }
    }
}

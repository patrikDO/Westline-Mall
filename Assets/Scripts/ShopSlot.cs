using UnityEngine;

namespace Westline
{
    internal enum ShopBayUse { Retail, Cafe, Kiosk, Anchor }

    public sealed class ShopSlot : MonoBehaviour
    {
        [SerializeField] private string address;
        [SerializeField] private Transform shopOrigin;
        [SerializeField] private Transform frontage;
        [SerializeField] private Transform sideFrontage;
        [SerializeField] private GameObject vacancySign;
        [SerializeField] private TextMesh primaryVacancy;
        [SerializeField] private TextMesh secondaryVacancy;

        public string Address => address;
        public Transform ShopOrigin => shopOrigin;
        internal Transform Frontage => frontage;
        internal Transform SideFrontage => sideFrontage;
        internal Vector2 Dimensions { get; private set; }
        internal ShopBayUse Use { get; private set; }
        internal bool FoodOnly => Use == ShopBayUse.Cafe;
        internal bool KioskOnly => Use == ShopBayUse.Kiosk;
        internal bool AnchorOnly => Use == ShopBayUse.Anchor;
        public bool IsOccupied { get; private set; }
        internal bool IsLeaseCard(Collider collider) => !IsOccupied && collider.isTrigger &&
            collider.transform.IsChildOf(vacancySign.transform);

        internal void Configure(string slotAddress, Transform origin, Transform storefront, Transform sideStorefront,
            GameObject sign, TextMesh primary, TextMesh secondary, float width, float depth, ShopBayUse use)
        {
            address = slotAddress;
            shopOrigin = origin;
            frontage = storefront;
            sideFrontage = sideStorefront;
            vacancySign = sign;
            primaryVacancy = primary;
            secondaryVacancy = secondary;
            Dimensions = new Vector2(width, depth);
            Use = use;
        }

        internal static bool NeedsKiosk(ShopKind kind) => kind is ShopKind.JuiceKiosk or ShopKind.ShoeKiosk;

        internal static bool NeedsKitchen(ShopKind kind) =>
            kind is ShopKind.Deli or ShopKind.Pizza or ShopKind.Noodles or ShopKind.Gelato;

        internal static bool ServesFood(ShopKind kind) => kind == ShopKind.Cafe || NeedsKitchen(kind);

        internal static bool NeedsAnchor(ShopKind kind) =>
            kind is ShopKind.Warehouse or ShopKind.Department or ShopKind.Superstore;

        internal bool Allows(ShopKind kind) => Use switch
        {
            ShopBayUse.Cafe => ServesFood(kind),
            ShopBayUse.Kiosk => NeedsKiosk(kind),
            ShopBayUse.Anchor => NeedsAnchor(kind),
            _ => !NeedsKiosk(kind) && !NeedsAnchor(kind) && !NeedsKitchen(kind)
        };

        internal void ShowLeaseSelection(bool selected)
        {
            string headline = selected ? "SELECTED" : "FOR LEASE";
            primaryVacancy.text = headline;
            if (secondaryVacancy != null)
                secondaryVacancy.text = headline;
        }

        public void Reserve()
        {
            IsOccupied = true;
            vacancySign.SetActive(false);
        }

        public void ReopenForLeasing()
        {
            IsOccupied = false;
            vacancySign.SetActive(true);
        }
    }
}

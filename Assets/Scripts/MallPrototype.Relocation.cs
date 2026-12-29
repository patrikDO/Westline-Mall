using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const int LocalMovePriceCents = 800;
        private const int SectionMoveSurchargeCents = 400;

        internal MallTenant RelocatingTenant { get; private set; }

        internal void ToggleRelocation(MallTenant tenant)
        {
            if (RelocatingTenant == tenant)
                RelocatingTenant = null;
            else if (CanReviewLease(tenant))
            {
                ReviewingLease = null;
                RelocatingTenant = tenant;
            }
        }

        internal bool CanRelocateTo(ShopSlot bay) => CanReviewLease(RelocatingTenant) &&
            bay != null && !bay.IsOccupied && slots.Contains(bay) && bay.Allows(RelocatingTenant.Shop.Kind);

        internal int RelocationPrice(ShopSlot bay) => LocalMovePriceCents +
            (layout.CellAt(bay.ShopOrigin.position) == layout.CellAt(RelocatingTenant.Bay.ShopOrigin.position)
                ? 0 : SectionMoveSurchargeCents);

        internal bool TryRelocateLease(ShopSlot bay)
        {
            if (!CanRelocateTo(bay))
                return false;
            int price = RelocationPrice(bay);
            if (CashCents < price)
                return false;

            var tenant = RelocatingTenant;
            var oldShop = tenant.Shop;
            var oldBay = tenant.Bay;
            oldShop.gameObject.SetActive(false);
            var newShop = CreateShop(tenant, bay);
            if (!BakeNavigation() || !HasShopRoutes(newShop, leases.IndexOf(tenant)) ||
                !NavMesh.SamplePosition(newShop.TenantSpot.position, out var target, 0.65f, NavMesh.AllAreas))
            {
                newShop.gameObject.SetActive(false);
                Destroy(newShop.gameObject);
                oldShop.gameObject.SetActive(true);
                BakeNavigation();
                RefreshWalkers();
                return false;
            }

            newShop.RestoreClosedSales(oldShop.GrossCents, oldShop.VisitorCount, oldShop.CompletedSales, oldShop.PriceWalkouts);
            if (oldShop.DemoRobot != null && oldShop.DemoRobot.Faulted)
                newShop.DemoRobot.SetStatus(true, false);
            tenant.RelocateSettledLease(newShop, bay, target.position);
            CancelGuardDispatch(tenant);
            radioGuard?.Cancel(tenant);
            bay.Reserve();
            SkipFillBay(bay);
            oldBay.ReopenForLeasing();
            foreach (var offer in offers)
                if (offer != null && offer.OfferBay == bay) offer.OfferBay = null;
            DismissIncompatibleOffers();
            Destroy(oldShop.gameObject);

            CashCents -= price;
            LastVacatedBay = oldBay.Address;
            LastVacancyTime = Time.time;
            RelocatingTenant = null;
            RefreshWalkers();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const int PlayCenterPremiumCents = 2200;
        private const int PlayCenterUpkeepCents = 150;
        private readonly Dictionary<Vector2Int, MallPlayCenter> playCenters = new();
        private readonly List<MallPlayCenter> scheduledPlayCenters = new();
        private int playCenterVisitorsLeft;
        private int nextPlayCenterVisitor;

        internal bool CheeringAt(Vector3 attraction)
        {
            return playCenters.TryGetValue(MapCellAt(attraction),out var park) && park.CheerUntil>Time.time &&
                (park.Booth.Focus-attraction).sqrMagnitude<.1f;
        }

        private int PreparePlayCenterVisits()
        {
            nextPlayCenterVisitor = 0;
            scheduledPlayCenters.Clear();
            bool hasFamilyShops = leases.Exists(tenant => !tenant.Shop.OnStrike &&
                MallDemand.DemandLine(tenant.Shop.Kind) is (int)ShopKind.Cards or (int)ShopKind.Cafe);
            if (hasFamilyShops)
                foreach (var cell in expansions)
                    if (playCenters.TryGetValue(cell, out var center))
                        scheduledPlayCenters.Add(center);

            playCenterVisitorsLeft = scheduledPlayCenters.Count == 0 ? 0 : Mathf.Min(24, 6 + scheduledPlayCenters.Count * 7)
                + (Tickets >= OrbitRound.GuestPass ? 4 : 0);
            return playCenterVisitorsLeft;
        }

        private MallShop ChoosePlayCenterVisit(int customer, out MallPlayCenter center, out Vector3? waypoint)
        {
            center = null;
            waypoint = null;
            if (playCenterVisitorsLeft == 0 || customer % 4 != 1)
                return null;

            var candidate = scheduledPlayCenters[nextPlayCenterVisitor % scheduledPlayCenters.Count];
            var point = candidate.ViewingPosition(nextPlayCenterVisitor / scheduledPlayCenters.Count);
            bool wantsFood = nextPlayCenterVisitor % 3 == 2;
            int preferredLine = (int)(wantsFood ? ShopKind.Cafe : ShopKind.Cards);
            int alternateLine = (int)(wantsFood ? ShopKind.Cards : ShopKind.Cafe);
            var shop = demand.ChooseShop(leases, Random.value, previousStop: point, onlyLine: preferredLine);
            var alternate = demand.ChooseShop(leases, Random.value, previousStop: point, onlyLine: alternateLine);
            if (shop == null || alternate != null && Vector3.Distance(alternate.CheckoutPosition, point) + 6f <
                Vector3.Distance(shop.CheckoutPosition, point))
                shop = alternate;
            if (shop != null)
            {
                center = candidate;
                waypoint = point;
            }
            return shop;
        }
    }
}

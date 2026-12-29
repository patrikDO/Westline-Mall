using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const int TransitPremiumCents = 9000;
        private const int TransitUpkeepCents = 500;
        private const int GuestsPerTransitLobby = 5;
        private readonly Dictionary<Vector2Int, MallTransitLobby> transitLobbies = new();
        private readonly List<MallTransitLobby> scheduledTransitLobbies = new();
        private readonly List<MallTenant> nearbyTransitShops = new();
        private int transitVisitorsLeft;
        private int nextTransitVisitor;

        internal bool IsTransitLobby(Vector2Int cell) => transitLobbies.ContainsKey(cell);
        internal bool HasTransitLobby => transitLobbies.Count > 0;
        internal int TransitNeighborShops(Vector2Int cell)
        {
            int count = 0;
            foreach (var tenant in leases)
                if (ServesShuttle(tenant, cell))
                    count++;
            return count;
        }

        private bool TransitAllowed => ExpansionPermitted && !mainDoorsOnlyToday;

        private int PrepareTransitVisitors()
        {
            scheduledTransitLobbies.Clear();
            nextTransitVisitor = 0;
            foreach (var lobby in transitLobbies.Values)
            {
                lobby.ResetArrivals();
                if (TransitAllowed && leases.Exists(tenant => ServesShuttle(tenant, lobby.Cell)))
                    scheduledTransitLobbies.Add(lobby);
            }
            transitVisitorsLeft = Mathf.Min(15, scheduledTransitLobbies.Count * GuestsPerTransitLobby);
            UpdateTransitLobbies();
            return transitVisitorsLeft;
        }

        private bool ServesShuttle(MallTenant tenant, Vector2Int cell)
        {
            var offset = layout.CellAt(tenant.Bay.ShopOrigin.position) - cell;
            return !tenant.Shop.OnStrike && Mathf.Abs(offset.x) + Mathf.Abs(offset.y) == 1;
        }

        private void UpdateTransitLobbies()
        {
            bool trading = Phase == DayPhase.Trading;
            bool allowed = TransitAllowed;
            foreach (var lobby in transitLobbies.Values)
            {
                bool hasLocalShops = trading && allowed && leases.Exists(tenant => ServesShuttle(tenant, lobby.Cell));
                bool open = hasLocalShops && scheduledTransitLobbies.Contains(lobby);
                string status = open ? $"Running\n{lobby.Arrivals} arrived" :
                    !trading ? "Service closed" :
                    !allowed ? "Use main\nentrances" :
                    !hasLocalShops ? "Needs nearby\nshops" : "Service starts\nnext day";
                lobby.Write(status, open);
            }
        }

        private MallShop ChooseShuttleVisit(int customer, out MallTransitLobby lobby)
        {
            lobby = null;
            if (transitVisitorsLeft == 0 || !TransitAllowed || customer % 4 != 3)
                return null;

            // Each departure serves the shops in the connected wings of its arrival hall.
            for (int attempt = 0; attempt < scheduledTransitLobbies.Count; attempt++)
            {
                var candidate = scheduledTransitLobbies[(nextTransitVisitor + attempt) % scheduledTransitLobbies.Count];
                nearbyTransitShops.Clear();
                foreach (var tenant in leases)
                    if (ServesShuttle(tenant, candidate.Cell))
                        nearbyTransitShops.Add(tenant);
                if (nearbyTransitShops.Count == 0)
                    continue;
                lobby = candidate;
                nextTransitVisitor += attempt;
                return demand.ChooseShop(nearbyTransitShops, Random.value, previousStop: lobby.ArrivalPoint.position,
                    favoredLine: MallDemand.ShopperInterest(Day, dailyArrivals));
            }
            return null;
        }
    }
}

using UnityEngine;

namespace Westline
{
    internal enum MapDestination { None, Office, Payout, Security, Robotics, Community, LowTraffic, Leasing, Directory, BusyBay, QuietWing, LedgerWing, ExpoDesk, ToyShop, OrbitToss, PostOffice, Station, Coins, Rally, Biscuit }

    public sealed partial class MallPrototype
    {
        private MapDestination tracking;

        // The serialized expansion order never changes as the mall grows.
        // ShopSlot.Address is a save key, not a public-facing shop number.
        internal string BlockId(Vector2Int cell)
        {
            if (cell == MallLayout.OfficeGrid) return "Office";
            int index = cell == Vector2Int.zero ? 0 : expansions.IndexOf(cell) + 1;
            if (index == 0 && cell != Vector2Int.zero) return "New";
            int column = index / 9;
            string letters = "";
            do
            {
                letters = (char)('A' + column % 26) + letters;
                column = column / 26 - 1;
            } while (column >= 0);
            return letters + (index % 9 + 1);
        }

        internal string BlockName(Vector2Int cell) => cell == MallLayout.OfficeGrid ? "Office" :
            cell == Vector2Int.zero ? "Main mall" : cell == CourtyardCell ? "Courtyard" :
            IsFoodCourt(cell) ? "Food court" : IsPlayCenter(cell) ? "Play center" :
            IsAnchorCell(cell) ? "Big box" : IsTransitLobby(cell) ? "Shuttle station" :
            IsExpoHall(cell) ? "Expo hall" : "Retail";

        internal string ShopForReport(string id) =>
            tenants.Find(t => t.TenantId == id)?.Template.ShopName ?? "Former tenant";

        internal int ShopsInBlock(Vector2Int cell)
        {
            int count = 0;
            foreach (var t in leases)
                if (MapCellAt(t.Bay.ShopOrigin.position) == cell) count++;
            return count;
        }

        internal void GuideToBlock(Vector2Int cell)
        {
            if (!progression.MinimapBuilt || !layout.HasSection(cell)) return;
            trackedLedgerWing = cell;
            tracking = cell == MallLayout.OfficeGrid ? MapDestination.Office : MapDestination.LedgerWing;
            MapVisible = true;
        }

        internal Vector2Int MapCellAt(Vector3 position) => layout.CellAt(position);

        internal bool ReadWayfinding(MallWalkRoute route, Vector3? destination, out float angle, out float distance) =>
            route.Read(PlayerPosition, PlayerHeading, destination, layout, out angle, out distance);
        internal bool HasBuiltSection(Vector2Int cell) => layout.HasSection(cell);

        internal MapDestination TrackedDestination => tracking;

        internal void SelectWaypoint(MapDestination destination)
        {
            if (!progression.MinimapBuilt || destination != MapDestination.None &&
                !TryGetMapDestination(destination, out _, out _)) return;
            tracking = destination;
            if (destination != MapDestination.None) MapVisible = true;
        }

        internal bool NightRoute => SodaActive || BlackoutActive;

        internal bool TryGetMapDestination(out Vector3 position, out string label)
        {
            // Hand the player's previous waypoint back after the run, including on the tablet.
            if (NightRoute)
            {
                position=BlackoutActive ? BreakerTarget : SodaTarget;
                label=BlackoutActive ? "Power   ·   "+BreakerBlock : "Fizz   ·   "+SodaBlock;
                return true;
            }
            if (OutbreakTracked) return OutbreakWaypoint(out position,out label);
            if (ModelsTracked && Phase == DayPhase.Trading)
            {
                position = ModelDestination;
                label = (PrizeOffered ? "Cash out   ·   " : DoubleDown ? "Double Down   ·   " : FlashActive ? "Flash Sale   ·   " : "Floor Models   ·   ") + BlockId(ModelBlock);
                return true;
            }
            if (Delivery==null && ReviewingFood)
            {
                position=ReviewTarget;
                label=ReviewGoal;
                return true;
            }
            if (Delivery==null && VaultActive) return VaultWaypoint(out position,out label);
            if (Delivery == null && ServiceActive)
            {
                position = ServicePoint;
                label = "Service   ·   " + ServiceBlock;
                return true;
            }
            if (Delivery==null) return TryGetMapDestination(tracking,out position,out label);
            position=DropPoint;
            label=Destination;
            return true;
        }

        private bool VaultWaypoint(out Vector3 position,out string label)
        {
            position = VaultPoint;
            label = "Vault Runner   ·   " + BlockId(MapCellAt(position));
            return true;
        }

        internal bool TryGetMapDestination(MapDestination destination, out Vector3 position, out string label)
        {
            if (destination==MapDestination.Biscuit && BiscuitPosition is { } dogPoint)
            {
                position=dogPoint;
                label=BagInMouth ? "Biscuit   ·   Collect" : InPursuit ? "Biscuit   ·   Chase" : "Biscuit";
                return true;
            }
            if (destination==MapDestination.Rally)
                return RallyPoint(out position,out label);
            if (destination==MapDestination.Coins && Phase==DayPhase.Trading && Magnet &&
                coinTarget!=null && coinTarget.Shop!=null && leases.Contains(coinTarget))
            {
                position=coinDoor;
                label="Coin   ·   "+coinTarget.Shop.ShopName;
                return true;
            }
            if (destination == MapDestination.Security && ActiveThief is { } suspect)
            {
                position = suspect.Position;
                label = $"Thief  ·  {suspect.Target.Shop.ShopName}";
                return true;
            }
            if (destination == MapDestination.Security && VaultActive)
                return VaultWaypoint(out position,out label);
            if (destination == MapDestination.Security && SafeActive)
            {
                position = SafePoint;
                label = "Safe   ·   " + BlockId(MapCellAt(position));
                return true;
            }
            if (destination == MapDestination.Security && ClosestThreat(PlayerPosition) is { } threat)
            {
                position = threat.transform.position;
                label = $"{ThreatName(threat)}  ·  {BlockId(layout.CellAt(position))}";
                return true;
            }
            var quiet = LastLowTraffic;
            var busy = LastBusyBay;
            var owner = destination switch
            {
                MapDestination.Payout => NextDispute ?? NextTradingStrike,
                MapDestination.Security => NextSecurityReport,
                MapDestination.Robotics => NextRoboticsIssue,
                MapDestination.LowTraffic when progression.AnalystHired && quiet != null =>
                    leases.Find(tenant => tenant.TenantId == quiet.TenantId && tenant.Bay.Address == quiet.Bay),
                MapDestination.BusyBay when progression.AnalystHired && busy != null =>
                    leases.Find(tenant => tenant.TenantId == busy.TenantId && tenant.Bay.Address == busy.Bay),
                _ => null
            };
            if (owner != null)
            {
                bool settlement = destination == MapDestination.Payout && owner == NextDispute;
                position = settlement ? office.MeetingSpot.position :
                    owner.Bay.Frontage.position - owner.Bay.Frontage.forward;
                label = destination switch
                {
                    MapDestination.Payout => settlement ? "Payout in office" : $"Strike · {owner.Template.ShopName}",
                    MapDestination.LowTraffic => $"Quiet · {owner.Template.ShopName}",
                    MapDestination.BusyBay => $"Busy · {owner.Template.ShopName}",
                    _ => owner.Template.ShopName
                };
                return true;
            }
            if (destination is MapDestination.PostOffice or MapDestination.Station &&
                FindDesk(destination==MapDestination.Station,out position))
            {
                label=(destination==MapDestination.Station ? "Shuttle" : "Zip Post")+"   ·   "+BlockId(MapCellAt(position));
                return true;
            }
            if (destination == MapDestination.OrbitToss && FindOrbit(out position))
            {
                label = $"Orbit Toss  ·  {BlockId(MapCellAt(position))}";
                return true;
            }
            if (destination == MapDestination.ToyShop && ToyOwner is { } toy)
            {
                var door = toy.Bay.Frontage;
                position = door.position - door.forward;
                label = $"Pocket Parade  ·  {BlockId(MapCellAt(position))}";
                return true;
            }
            if (destination == MapDestination.ExpoDesk && ClosestExpo is { } expo)
            {
                position = expo.Approach;
                label = $"Expo desk  ·  {BlockId(expo.Cell)}";
                return true;
            }
            if (destination == MapDestination.Office)
            {
                position = office.MeetingSpot.position;
                label = "Owner's office";
                return true;
            }
            if (destination == MapDestination.Community && HasEventVenue &&
                (HasCurrentCommunityEvent || HasNextCommunityEvent))
            {
                if (LanternTrial == TraderTrial.Running)
                {
                    position = communityCalendar.RelayPosition(TunedRelays);
                    position.y = 0.035f;
                    label = $"Lantern relay · {NextRelayName}";
                }
                else
                {
                    position = CommunityAudiencePosition;
                    label = CommunityName(CommunityBooking);
                }
                return true;
            }
            if (destination == MapDestination.Leasing && SuggestedLeaseBay() is { } bay)
            {
                position = bay.Frontage.position - bay.Frontage.forward;
                label = RelocatingTenant != null ? "Move here" : "Vacant storefront";
                return true;
            }
            if (destination == MapDestination.Directory && directoryWaypoint != null && leases.Contains(directoryWaypoint))
            {
                var storefront = directoryWaypoint.Bay.Frontage;
                position = storefront.position - storefront.forward;
                label = directoryWaypoint.Shop.ShopName;
                return true;
            }
            if (destination == MapDestination.QuietWing && progression.AnalystHired && LastQuietWing is { } wing &&
                layout.TryGetSectionCenter(wing.Cell, out position))
            {
                label = $"Quiet block {BlockId(wing.Cell)}";
                return true;
            }
            if (destination == MapDestination.LedgerWing && progression.MinimapBuilt && trackedLedgerWing is { } ledgerCell &&
                layout.TryGetSectionCenter(ledgerCell, out position))
            {
                label = $"{BlockName(ledgerCell)} · {BlockId(ledgerCell)}";
                return true;
            }
            position = default;
            label = null;
            return false;
        }

        private ShopSlot SuggestedLeaseBay()
        {
            if (RelocatingTenant is { } moving)
            {
                if (!CanReviewLease(moving))
                    return null;
                var section = layout.CellAt(moving.Bay.ShopOrigin.position);
                var kind = moving.Shop.Kind;
                ShopSlot firstCompatible = null;
                foreach (var candidate in slots)
                {
                    if (candidate.IsOccupied || !candidate.Allows(kind))
                        continue;
                    if (layout.CellAt(candidate.ShopOrigin.position) == section)
                        return candidate;
                    firstCompatible ??= candidate;
                }
                return firstCompatible;
            }
            return CanHandleOffers && applicant != null ? FindVacantSlot(applicant) : null;
        }
    }
}

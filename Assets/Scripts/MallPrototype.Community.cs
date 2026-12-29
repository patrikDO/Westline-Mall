using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int CommunityBookingPriceCents = 1800;
        internal const int ExpoBookingPriceCents = 2400;
        private const int ExpoHallPremiumCents = 7000;
        private const int ExpoHallUpkeepCents = 350;
        private const int ExpoGuests = 9;
        private const int CommunityGuests = 5;
        private const int LanternShowGuests = 7;
        internal const int LanternTrialShops = 3;
        internal const int LanternTrialSections = 2;
        internal const int LanternResonatorPriceCents = 28000;
        private const int ProcessionGuests = 4;

        private MallCommunityCalendar communityCalendar;
        private readonly Dictionary<Vector2Int, MallExpoHall> expoHalls = new();
        private readonly List<MallTenant> nearbyExpoSponsors = new();
        private int eventVisitorsLeft;
        private bool localRoleplayGroups;
        private bool lanternProcession;

        internal CommunityTheme SelectedCommunityTheme { get; private set; } = CommunityTheme.CardSwap;
        internal CommunityTheme CommunityBooking { get; private set; }
        internal int CommunityEventDay { get; private set; }
        internal Vector2Int ExpoEventCell { get; private set; }
        internal MallExpoHall TargetExpoHall { get; private set; }
        internal MallExpoHall ActiveExpoHall => CommunityBooking == CommunityTheme.TechExpo &&
            expoHalls.TryGetValue(ExpoEventCell, out var hall) ? hall : null;
        internal bool TargetCommunityCalendar { get; private set; }
        internal bool HasCurrentCommunityEvent => CommunityBooking != CommunityTheme.None && CommunityEventDay == Day;
        internal bool HasNextCommunityEvent => CommunityBooking != CommunityTheme.None && CommunityEventDay == Day + 1;
        internal Vector3? CommunityMarketDisplayPosition => CommunityBooking == CommunityTheme.TechExpo
            ? ActiveExpoHall?.DisplayPosition : communityCalendar?.MarketDisplayPosition;
        internal bool HasEventVenue => CommunityBooking == CommunityTheme.TechExpo ? ActiveExpoHall != null : communityCalendar != null;
        internal bool LanternShowOpen => HasCurrentCommunityEvent && Phase == DayPhase.Trading &&
            CommunityBooking == CommunityTheme.LanternShow && HasCommunityVendor(CommunityTheme.LanternShow);
        internal bool LanternsEast { get; private set; }
        internal TraderTrial LanternTrial { get; private set; }
        internal int TargetLanternRelay { get; private set; } = -1;
        internal int TunedRelays { get; private set; }
        internal string NextRelayName => communityCalendar.RelayName(TunedRelays);
        internal bool ResonatorCanCall => LanternTrial == TraderTrial.UpgradeOwned && Phase == DayPhase.Trading &&
            !HasCurrentCommunityEvent && !HasNextCommunityEvent && communityCalendar != null &&
            !sentVisitorsHome && lastArrivalAt - Time.time > 12f && HasCommunityVendor(CommunityTheme.LanternShow);

        internal static string CommunityName(CommunityTheme theme) => theme switch
        {
            CommunityTheme.CoffeeMarket => "Coffee market",
            CommunityTheme.CostumeParade => "Costume parade",
            CommunityTheme.LanternShow => "Lantern show",
            CommunityTheme.TechExpo => "Technology expo",
            _ => "Card swap"
        };

        private static ShopKind CommunityShop(CommunityTheme theme) => theme switch
        {
            CommunityTheme.CoffeeMarket => ShopKind.Cafe,
            CommunityTheme.CostumeParade => ShopKind.RoleplayClub,
            CommunityTheme.LanternShow => ShopKind.LanternAtelier,
            CommunityTheme.TechExpo => ShopKind.Electronics,
            _ => ShopKind.Cards
        };

        internal bool HasCommunityVendor(CommunityTheme theme)
        {
            ShopKind kind = CommunityShop(theme);
            if (theme is CommunityTheme.CoffeeMarket or CommunityTheme.CostumeParade or CommunityTheme.LanternShow)
                return leases.Exists(tenant => CanSupplyEvent(tenant) && tenant.Shop.Kind == kind);
            return leases.Exists(tenant => CanSupplyEvent(tenant) && tenant.Shop.Kind != ShopKind.Arcade &&
                MallDemand.DemandLine(tenant.Shop.Kind) == MallDemand.DemandLine(kind));
        }

        private bool CanSupplyEvent(MallTenant tenant) => Phase != DayPhase.Trading || !tenant.Shop.OnStrike;

        internal bool TryBookCommunityEvent(CommunityTheme theme)
        {
            if (Phase != DayPhase.Ready || communityCalendar == null || progression.Tier < 2 || HasNextCommunityEvent ||
                theme is not (CommunityTheme.CardSwap or CommunityTheme.CoffeeMarket or CommunityTheme.CostumeParade or CommunityTheme.LanternShow) ||
                theme == CommunityTheme.CostumeParade && progression.Tier < 3 ||
                theme == CommunityTheme.LanternShow && progression.Tier < 4 ||
                CashCents < CommunityBookingPriceCents || !HasCommunityVendor(theme))
                return false;

            RecordCommunityBooking(theme, CommunityBookingPriceCents);
            return true;
        }

        internal bool TryBookTechExpo(MallExpoHall hall)
        {
            if (Phase != DayPhase.Ready || progression.Tier < 3 || hall == null ||
                !expoHalls.TryGetValue(hall.Cell, out var venue) || hall != venue || HasNextCommunityEvent ||
                CashCents < ExpoBookingPriceCents || !HasCommunityVendor(CommunityTheme.TechExpo))
                return false;

            RecordCommunityBooking(CommunityTheme.TechExpo, ExpoBookingPriceCents, hall.Cell);
            return true;
        }

        private void RecordCommunityBooking(CommunityTheme theme, int price, Vector2Int expoCell = default)
        {
            CommunityBooking = theme;
            CommunityEventDay = Day + 1;
            ExpoEventCell = expoCell;
            CashCents -= price;
            UpdateCommunityDemand();
            UpdateCommunityCalendar();
            office.WriteDemand(Day, demand);
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
        }

        private void UpdateCommunityCalendar()
        {
            var expo = ActiveExpoHall;
            bool showExpo = expo != null && HasCurrentCommunityEvent && Phase == DayPhase.Trading;
            bool expoVendor = showExpo && HasCommunityVendor(CommunityTheme.TechExpo);
            bool upcoming = Phase == DayPhase.Ready && HasNextCommunityEvent;
            bool live = Phase == DayPhase.Trading && HasCurrentCommunityEvent;
            if ((upcoming || live) && HasEventVenue && (showExpo ? expoVendor : HasCommunityVendor(CommunityBooking)))
                layout.SetEventRoute(expo?.Cell ?? CourtyardCell, CommunityName(CommunityBooking).ToUpperInvariant(),
                    upcoming ? $"DAY {CommunityEventDay}" : "TODAY");
            else
                layout.SetEventRoute();

            foreach (var hall in expoHalls.Values)
            {
                string notice = hall == expo && HasNextCommunityEvent ? $"Technology expo\nBooked for day {CommunityEventDay}" :
                    hall == expo && HasCurrentCommunityEvent
                        ? showExpo ? (expoVendor ? "Technology expo\nLive demonstrations" : "Host shop closed") : "Expo has ended" :
                    HasNextCommunityEvent ? "An event is booked\nelsewhere" :
                    progression.Tier >= 4 ? "Expos + night shifts\nAfter closing" : "Book an expo\nAfter closing";
                hall.Write(notice, hall == expo && expoVendor);
            }
            if (communityCalendar == null)
                return;
            bool trading = expo == null && HasCurrentCommunityEvent && Phase == DayPhase.Trading;
            bool lanterns = LanternShowOpen;
            string date = expo == null ? $"Booked for day {CommunityEventDay}" : $"Expo on day {CommunityEventDay}";
            string label = HasNextCommunityEvent ? $"{CommunityName(CommunityBooking)}\n{date}" :
                lanterns ? $"Lantern show\n{(LanternsEast ? "East" : "West")} courtyard" :
                trading ? $"{CommunityName(CommunityBooking)}\n{(HasCommunityVendor(CommunityBooking) ? "Now in the courtyard" : "Vendor closed")}" :
                progression.Tier < 2 ? "Programming starts at Tier 2" : "Book a market after closing";
            var openTheme = trading && HasCommunityVendor(CommunityBooking) ? CommunityBooking : CommunityTheme.None;
            communityCalendar.Write(label, trading, openTheme, LanternsEast);
            communityCalendar.ShowRelayProgress(lanterns && (LanternTrial == TraderTrial.Running ||
                TunedRelays == MallCommunityCalendar.RelayCount), TunedRelays);
        }

        internal bool MoveLanternShow(bool east)
        {
            if (!LanternShowOpen || LanternsEast == east)
                return false;
            LanternsEast = east;
            UpdateCommunityCalendar();
            return true;
        }

        internal Vector3 CommunityAudiencePosition => CommunityBooking switch
        {
            CommunityTheme.TechExpo => ActiveExpoHall.AudiencePosition,
            CommunityTheme.LanternShow => communityCalendar.LanternPosition(LanternsEast),
            _ => communityCalendar.AudiencePosition
        };

        private void PrepareCommunityDay()
        {
            if (CommunityEventDay < Day)
            {
                CommunityEventDay = 0;
                CommunityBooking = CommunityTheme.None;
                ExpoEventCell = default;
            }
            UpdateCommunityDemand();
            LanternsEast = false;
            lanternProcession = false;
            TunedRelays = 0;
            int clubs = CountCommunityShops(ShopKind.RoleplayClub);
            localRoleplayGroups = clubs >= 2;
            eventVisitorsLeft = !HasCurrentCommunityEvent || !HasCommunityVendor(CommunityBooking) ? 0 :
                CommunityBooking switch
                {
                    CommunityTheme.CostumeParade => CommunityGuests + Mathf.Min(3, clubs - 1),
                    CommunityTheme.LanternShow => LanternShowGuests + Mathf.Min(3, CountCommunityShops(ShopKind.LanternAtelier) - 1),
                    CommunityTheme.TechExpo => ExpoGuests,
                    _ => CommunityGuests
                };
            if (LanternTrial == TraderTrial.Accepted && LanternShowOpen)
            {
                var available = CountTrialShops(ShopKind.LanternAtelier);
                if (available.Shops >= LanternTrialShops && available.Sections >= LanternTrialSections)
                    LanternTrial = TraderTrial.Running;
            }
            UpdateCommunityCalendar();
        }

        private bool TryLanternDeal()
        {
            if (LanternTrial == TraderTrial.Offered)
                LanternTrial = TraderTrial.Accepted;
            else if (LanternTrial == TraderTrial.Completed && CashCents >= LanternResonatorPriceCents)
            {
                CashCents -= LanternResonatorPriceCents;
                LanternTrial = TraderTrial.UpgradeOwned;
                RefreshProgression();
                RefreshLedger();
            }
            else
                return false;

            SavePlanningCheckpoint();
            return true;
        }

        internal bool TryTuneLanternRelay()
        {
            if (LanternTrial != TraderTrial.Running || !LanternShowOpen || !watch.Lit ||
                TargetLanternRelay != TunedRelays)
                return false;
            TunedRelays++;
            if (TunedRelays == MallCommunityCalendar.RelayCount)
                LanternTrial = TraderTrial.Completed;
            UpdateCommunityCalendar();
            return true;
        }

        internal bool TryCallLanternProcession()
        {
            if (!ResonatorCanCall || !watch.Lit)
                return false;
            CommunityBooking = CommunityTheme.LanternShow;
            CommunityEventDay = Day;
            lanternProcession = true;
            eventVisitorsLeft = ProcessionGuests;
            arrivalsLeft += ProcessionGuests;
            plannedArrivalsToday += ProcessionGuests;
            nextArrival = Mathf.Min(nextArrival, Time.time + arrivalSpacing);
            UpdateCommunityDemand();
            UpdateCommunityCalendar();
            office.WriteDemand(Day, demand);
            return true;
        }

        private void CloseLanternTrial()
        {
            if (LanternTrial == TraderTrial.Running)
                LanternTrial = TraderTrial.Accepted;
        }

        private int CountCommunityShops(ShopKind kind)
        {
            int count = 0;
            foreach (var tenant in leases)
                if (CanSupplyEvent(tenant) && tenant.Shop.Kind == kind)
                    count++;
            return count;
        }

        private void UpdateCommunityDemand() =>
            demand.FocusCommunityLine(HasCurrentCommunityEvent ? MallDemand.DemandLine(CommunityShop(CommunityBooking)) : -1);

        private MallShop ChooseCommunityVisit(int customer, out Vector3? eventWaypoint)
        {
            eventWaypoint = null;
            int interval = CommunityBooking == CommunityTheme.TechExpo ? 2 : 3;
            if (eventVisitorsLeft == 0 || !HasEventVenue || !lanternProcession && customer % interval != 0 ||
                !HasCommunityVendor(CommunityBooking))
                return null;
            Vector3 audience = CommunityAudiencePosition;
            int line = MallDemand.DemandLine(CommunityShop(CommunityBooking));
            var sponsors = ActiveExpoHall is { } expo ? ExpoSponsorsNear(expo, audience, line) : leases;
            var shop = demand.ChooseShop(sponsors, Random.value, previousStop: audience, onlyLine: line);
            if (shop != null)
                eventWaypoint = audience + Vector3.right * (eventVisitorsLeft % 3 - 1) * 0.67f;
            return shop;
        }

        private List<MallTenant> ExpoSponsorsNear(MallExpoHall hall, Vector3 audience, int line)
        {
            nearbyExpoSponsors.Clear();
            float closest = float.PositiveInfinity;
            foreach (var lease in leases)
            {
                var shop = lease.Shop;
                if (!CanSupplyEvent(lease) || shop.CheckoutInterrupted || MallDemand.DemandLine(shop.Kind) != line)
                    continue;
                var offset = layout.CellAt(lease.Bay.ShopOrigin.position) - hall.Cell;
                if (Mathf.Abs(offset.x) + Mathf.Abs(offset.y) != 1)
                    continue;
                closest = Mathf.Min(closest, Vector3.Distance(audience, shop.CheckoutPosition));
                nearbyExpoSponsors.Add(lease);
            }
            if (nearbyExpoSponsors.Count == 0)
                return leases;
            nearbyExpoSponsors.RemoveAll(lease => Vector3.Distance(audience, lease.Shop.CheckoutPosition) > closest + 14f);
            return nearbyExpoSponsors;
        }
    }
}

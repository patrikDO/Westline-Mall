using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    internal enum LedgerView { History, SettledBill, Estimate, Wings }

    [Serializable]
    internal sealed class MallWingResult
    {
        public Vector2Int Cell;
        public int Bays;
        public int Visits;
        public int Purchases;
        public int SalesCents;
        public int EarnedCutCents;
        public int BayCostCents;

        internal string Wing => MallLayout.Label(Cell);
    }

    [Serializable]
    internal sealed class MallLowTrafficReport
    {
        public string TenantId;
        public string Bay;
        public int Visits;
        public int ShopsOfType;
        public int EarnedCents;
        public int DailyShopCostCents;
    }

    [Serializable]
    internal sealed class MallQueueReport
    {
        public string TenantId;
        public string Bay;
        public int Walkouts;
    }

    [Serializable]
    internal sealed class MallQuietWingReport
    {
        internal const int MinimumOpenShops = 3;
        public Vector2Int Cell;
        public int OpenShops;

        internal string Wing => MallLayout.Label(Cell);
        internal string Summary => $"Quiet wing {Wing}  ·  0 visits  ·  {OpenShops} shops at opening";
    }

    [Serializable]
    internal struct MallDayTraffic
    {
        public int Arrivals;
        public int PlannedArrivals;
        public int Visits;
        public int Purchases;
        public int PeakVisitors;
        public int QueueWalkouts;
        public bool HasOpeningVisitorCount;
        public int OpeningVisitors;
        public int PriceRefusals;
        public int PriceComparisons;
        public int RecoveredPurchases;

        // Older ledgers counted the whole crowd at its peak but never stored who was already inside.
        internal bool IsValid => Arrivals >= 0 && Visits >= 0 && Purchases >= 0 && Purchases <= Visits &&
            (PlannedArrivals == 0 || PlannedArrivals >= Arrivals) &&
            PeakVisitors >= 0 && (!HasOpeningVisitorCount || OpeningVisitors >= 0 &&
                PeakVisitors >= OpeningVisitors && PeakVisitors <= (long)Arrivals + OpeningVisitors) &&
            QueueWalkouts >= 0 && QueueWalkouts <= Visits - Purchases &&
            PriceRefusals >= 0 && PriceRefusals <= Visits - Purchases - QueueWalkouts &&
            PriceComparisons >= 0 && PriceComparisons <= PriceRefusals &&
            RecoveredPurchases >= 0 && RecoveredPurchases <= PriceComparisons && RecoveredPurchases <= Purchases;
    }

    [Serializable]
    internal sealed class MallDayResult
    {
        public int Day;
        public int SalesCents;
        public int CollectedCents;
        public int VendingCents;
        public int OperatingBillCents;
        public int CashCents;
        public int OverdueCents;
        public MallLowTrafficReport LowTraffic;
        public bool HasBillDetails;
        public MallOperatingBill BillDetails;
        public bool HasTrafficDetails;
        public MallDayTraffic Traffic;
        public MallQueueReport BusyBay;
        public MallQuietWingReport QuietWing;
        public bool HasWingFigures;
        public MallWingResult[] WingFigures;

        public int OperatingNetCents => CollectedCents + VendingCents - OperatingBillCents;
        internal MallLowTrafficReport TradeReview => string.IsNullOrEmpty(LowTraffic?.TenantId) ? null : LowTraffic;
        internal MallQueueReport QueueReview => string.IsNullOrEmpty(BusyBay?.TenantId) ? null : BusyBay;
        internal MallQuietWingReport WingReview => QuietWing is { OpenShops: not 0 } ? QuietWing : null;
    }

    public sealed partial class MallPrototype
    {
        internal const int RecentDayLimit = 7;
        private readonly List<MallDayResult> recentDays = new(RecentDayLimit);

        internal IReadOnlyList<MallDayResult> RecentDays => recentDays;
        internal bool TargetLedger { get; private set; }
        internal bool LedgerOpen { get; private set; }
        internal LedgerView LedgerDisplay { get; private set; }
        internal int LedgerDayIndex { get; private set; }
        internal MallLowTrafficReport LastLowTraffic => recentDays.Count > 0 ? recentDays[^1].TradeReview : null;
        internal int LastSettledDay => recentDays.Count > 0 ? recentDays[^1].Day : 0;
        internal MallQueueReport LastBusyBay => recentDays.Count > 0 ? recentDays[^1].QueueReview : null;
        internal MallQuietWingReport LastQuietWing => recentDays.Count > 0 ? recentDays[^1].WingReview : null;

        private readonly Dictionary<ShopKind, int> storesOpenAtStart = new();
        private readonly Dictionary<Vector2Int, int> openingShopsByWing = new();
        private readonly Dictionary<Vector2Int, MallWingResult> wingFiguresToday = new();
        private int ledgerWingIndex;
        private Vector2Int? trackedLedgerWing;

        internal MallWingResult LedgerWing => LedgerWingCount > 0 ? LedgerWings[ledgerWingIndex] : null;
        internal int LedgerWingCount => LedgerWings.Length;
        private MallWingResult[] LedgerWings => LedgerDayIndex >= 0 && LedgerDayIndex < recentDays.Count &&
            recentDays[LedgerDayIndex].HasWingFigures ? recentDays[LedgerDayIndex].WingFigures : Array.Empty<MallWingResult>();

        private readonly Dictionary<string, int> queueWalkoutsByTenant = new();
        private int plannedArrivalsToday;
        private int visitsToday;
        private int purchasesToday;
        private int peakVisitorsToday;
        private int openingVisitorsToday;
        private int queueWalkoutsToday;
        private int priceRefusalsToday;
        private int priceComparisonsToday;
        private int recoveredPurchasesToday;
        private MallQueueReport busyBay;

        internal int PurchasesToday => purchasesToday;
        private float firstSaleTime;
        internal int ShoppersInside => visitors.Count;
        private float receiptBatchStarted = float.NegativeInfinity;
        private int receiptCount, receiptTotal, receiptCut;
        internal string SaleNotice { get; private set; }
        internal float LastSaleTime { get; private set; } = float.NegativeInfinity;

        private void RecordSettledDay(MallOperatingBill bill)
        {
            if (recentDays.Count == RecentDayLimit)
                recentDays.RemoveAt(0);
            recentDays.Add(new MallDayResult
            {
                Day = Day,
                SalesCents = GrossCents,
                CollectedCents = CollectedCents,
                VendingCents = VendingCents,
                OperatingBillCents = OperatingBillCents,
                CashCents = CashCents,
                OverdueCents = ArrearsCents,
                LowTraffic = FindLowTrafficBay(),
                HasBillDetails = true,
                BillDetails = bill,
                HasTrafficDetails = true,
                Traffic = CaptureTraffic(),
                BusyBay = busyBay,
                QuietWing = FindQuietWing(),
                HasWingFigures = progression.AnalystHired,
                WingFigures = progression.AnalystHired ? SnapshotWingFigures() : null
            });
            if (LedgerOpen)
            {
                LedgerDayIndex = recentDays.Count - 1;
                ledgerWingIndex = 0;
                if (LedgerDisplay == LedgerView.Wings && LedgerWingCount == 0)
                    LedgerDisplay = LedgerView.History;
            }
        }

        private MallDayTraffic CaptureTraffic() => new()
        {
            Arrivals = dailyArrivals,
            PlannedArrivals = Math.Max(plannedArrivalsToday, dailyArrivals),
            Visits = visitsToday,
            Purchases = purchasesToday,
            PeakVisitors = peakVisitorsToday,
            QueueWalkouts = queueWalkoutsToday,
            HasOpeningVisitorCount = true,
            OpeningVisitors = openingVisitorsToday,
            PriceRefusals = priceRefusalsToday,
            PriceComparisons = priceComparisonsToday,
            RecoveredPurchases = recoveredPurchasesToday
        };

        private void ResetTrafficCounts()
        {
            RecycleDepartedVisitors();
            dailyArrivals = 0;
            visitsToday = 0;
            purchasesToday = 0;
            receiptBatchStarted = LastSaleTime = float.NegativeInfinity;
            SaleNotice = null;
            openingVisitorsToday = visitors.Count;
            peakVisitorsToday = openingVisitorsToday;
            queueWalkoutsToday = 0;
            priceRefusalsToday = 0;
            priceComparisonsToday = 0;
            recoveredPurchasesToday = 0;
            queueWalkoutsByTenant.Clear();
            openingShopsByWing.Clear();
            wingFiguresToday.Clear();
            busyBay = null;
        }

        private void CountArrival()
        {
            dailyArrivals++;
            peakVisitorsToday = Math.Max(peakVisitorsToday, visitors.Count);
        }

        internal void CountCustomerVisit(MallShop shop)
        {
            visitsToday++;
            WingFiguresAt(shop.Owner.Bay).Visits++;
        }

        private void CountCustomerPurchase(ShopSlot bay, int sale, int earnedCut)
        {
            purchasesToday++;
            if (purchasesToday == 1)
                firstSaleTime = Time.time;
            var wing = WingFiguresAt(bay);
            wing.Purchases++;
            wing.SalesCents += sale;
            wing.EarnedCutCents += earnedCut;

            // Group busy checkouts into one short notice, using actual cut deltas after rounding.
            if (Time.time - receiptBatchStarted >= 1.5f)
            {
                receiptBatchStarted = Time.time;
                receiptCount = receiptTotal = receiptCut = 0;
            }
            receiptCount++;
            receiptTotal += sale;
            receiptCut += earnedCut;
            LastSaleTime = Time.time;
            string source = receiptCount == 1 ? "Sale" : $"{receiptCount} sales";
            SaleNotice = $"{source}   /   {Money(receiptTotal)}   /   +{Money(receiptCut)} due";
        }

        private MallWingResult WingFiguresAt(ShopSlot bay)
        {
            var cell = layout.CellAt(bay.ShopOrigin.position);
            if (!wingFiguresToday.TryGetValue(cell, out var figures))
            {
                figures = new MallWingResult { Cell = cell };
                wingFiguresToday.Add(cell, figures);
            }
            return figures;
        }

        private MallWingResult[] SnapshotWingFigures()
        {
            foreach (var bay in baysUsedToday)
            {
                var wing = WingFiguresAt(bay);
                wing.Bays++;
                wing.BayCostCents += dailyShopCostCents;
            }
            var rows = new MallWingResult[wingFiguresToday.Count];
            wingFiguresToday.Values.CopyTo(rows, 0);
            Array.Sort(rows, (left, right) => string.CompareOrdinal(left.Wing, right.Wing));
            return rows;
        }

        internal void CountPriceComparison() => priceComparisonsToday++;

        internal void CountRecoveredPurchase() => recoveredPurchasesToday++;

        internal void RecordQueueWalkout(MallShop shop)
        {
            var owner = shop.Owner;
            string id = owner.TenantId;
            queueWalkoutsByTenant.TryGetValue(id, out int walkouts);
            queueWalkoutsByTenant[id] = ++walkouts;
            queueWalkoutsToday++;
            if (busyBay == null || walkouts > busyBay.Walkouts)
                busyBay = new MallQueueReport { TenantId = id, Bay = owner.Bay.Address, Walkouts = walkouts };
        }

        private MallQuietWingReport FindQuietWing()
        {
            if (visitsToday == 0)
                return null;

            int mostShops = MallQuietWingReport.MinimumOpenShops - 1;
            Vector2Int quietWing = default;
            foreach (var wing in openingShopsByWing)
            {
                if (wing.Value <= mostShops || wingFiguresToday.TryGetValue(wing.Key, out var figures) && figures.Visits > 0)
                    continue;
                quietWing = wing.Key;
                mostShops = wing.Value;
            }
            return mostShops < MallQuietWingReport.MinimumOpenShops ? null :
                new MallQuietWingReport { Cell = quietWing, OpenShops = mostShops };
        }

        private MallLowTrafficReport FindLowTrafficBay()
        {
            storesOpenAtStart.Clear();
            foreach (var tenant in leases)
            {
                var shop = tenant.Shop;
                if (!shop.OpenedWithMall)
                    continue;
                storesOpenAtStart.TryGetValue(shop.Kind, out int count);
                storesOpenAtStart[shop.Kind] = count + 1;
            }

            MallTenant weakest = null;
            foreach (var tenant in leases)
            {
                var shop = tenant.Shop;
                if (!shop.OpenedWithMall || shop.VisitorCount > 1 || storesOpenAtStart[shop.Kind] < 2 ||
                    tenant.DayCutCents >= dailyShopCostCents)
                    continue;
                if (weakest == null || shop.VisitorCount < weakest.Shop.VisitorCount ||
                    shop.VisitorCount == weakest.Shop.VisitorCount && tenant.DayCutCents < weakest.DayCutCents)
                    weakest = tenant;
            }

            return weakest == null ? null : new MallLowTrafficReport
            {
                TenantId = weakest.TenantId,
                Bay = weakest.Bay.Address,
                Visits = weakest.Shop.VisitorCount,
                ShopsOfType = storesOpenAtStart[weakest.Shop.Kind],
                EarnedCents = weakest.DayCutCents,
                DailyShopCostCents = dailyShopCostCents
            };
        }

        private void ToggleLedger()
        {
            LedgerOpen = !LedgerOpen;
            if (LedgerOpen)
            {
                LedgerDayIndex = recentDays.Count - 1;
                LedgerDisplay = LedgerView.History;
            }
        }

        private void ToggleLedgerBill()
        {
            var bill = recentDays.Count > 0 ? LedgerView.SettledBill : LedgerView.Estimate;
            LedgerDisplay = LedgerDisplay == bill ? LedgerView.History : bill;
        }

        private void ToggleLedgerEstimate() => LedgerDisplay = LedgerDisplay == LedgerView.Estimate
            ? LedgerView.History : LedgerView.Estimate;

        internal void ToggleLedgerWings()
        {
            if (!LedgerOpen)
                return;
            if (LedgerDisplay == LedgerView.Wings)
                LedgerDisplay = LedgerView.History;
            else if (LedgerWingCount > 0)
            {
                ledgerWingIndex = 0;
                LedgerDisplay = LedgerView.Wings;
            }
        }

        internal bool TrackLedgerWing()
        {
            if (!LedgerOpen || LedgerDisplay != LedgerView.Wings || !progression.MinimapBuilt || LedgerWing is not { } wing)
                return false;
            trackedLedgerWing = wing.Cell;
            tracking = MapDestination.LedgerWing;
            MapVisible = true;
            return true;
        }

        private void BrowseLedger(int offset)
        {
            if (LedgerDisplay == LedgerView.Wings && LedgerWingCount > 0)
                ledgerWingIndex = Math.Clamp(ledgerWingIndex + offset, 0, LedgerWingCount - 1);
            else if (recentDays.Count > 0 && LedgerDisplay != LedgerView.Estimate)
                LedgerDayIndex = Math.Clamp(LedgerDayIndex + offset, 0, recentDays.Count - 1);
        }
    }
}

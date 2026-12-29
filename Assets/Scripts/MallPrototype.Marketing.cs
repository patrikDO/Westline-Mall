using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int PromotionPriceCents = 1600;
        private const int PromotionGuests = 2;
        private readonly List<MallTenant> localPromotionShops = new();
        private int promotionVisitorsLeft;
        private readonly List<Vector2Int> promotionAreas = new();
        private int promotionAreaIndex;

        internal bool PromotionPlannerOpen { get; private set; }
        internal bool PromotionWingPickerOpen { get; private set; }
        internal Vector2Int? PromotionWingCandidate => promotionAreaIndex == 0 ? null : promotionAreas[promotionAreaIndex - 1];
        internal int SelectedPromotionLine { get; private set; }
        internal Vector2Int? SelectedPromotionWing { get; private set; }
        internal int PromotedLine { get; private set; } = -1;
        internal Vector2Int? PromotedWing { get; private set; }
        internal int PromotionDay { get; private set; }
        internal bool PromotionBooked => PromotedLine >= 0 && PromotionDay == Day + 1;
        internal bool PromotionRunning => PromotedLine >= 0 && PromotionDay == Day && Phase == DayPhase.Trading &&
            HasPromotionSponsor(PromotedLine, PromotedWing);
        internal Vector2Int? PromotionWingOption => LastQuietWing is { } wing &&
            leases.Exists(lease => (Phase != DayPhase.Trading || !lease.Shop.OnStrike) && InPromotionArea(lease, wing.Cell))
                ? wing.Cell : null;

        internal bool HasPromotionSponsor(int line, Vector2Int? wing = null) =>
            leases.Exists(lease => (Phase != DayPhase.Trading || !lease.Shop.OnStrike) &&
                MallDemand.DemandLine(lease.Shop.Kind) == line && InPromotionArea(lease, wing));

        private bool InPromotionArea(MallTenant tenant, Vector2Int? wing) => wing == null ||
            layout.CellAt(tenant.Bay.ShopOrigin.position) == wing.Value;

        private bool UsePromotionPlanner(bool interact)
        {
            if (!progression.AnalystHired)
                return false;
            if (Input.GetKeyDown(KeyCode.Y))
            {
                TogglePromotionPlanner();
                return true;
            }
            if (!PromotionPlannerOpen)
                return false;

            if (Input.GetKeyDown(KeyCode.I))
            {
                TogglePromotionWingPicker();
                return true;
            }
            if (PromotionWingPickerOpen)
            {
                if (Input.GetKeyDown(KeyCode.Q))
                    BrowsePromotionAreas(-1);
                else if (Input.GetKeyDown(KeyCode.R))
                    BrowsePromotionAreas(1);
                else if (interact)
                    ApplyPromotionArea();
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Q))
                BrowsePromotionLines(-1);
            else if (Input.GetKeyDown(KeyCode.R))
                BrowsePromotionLines(1);
            else if (Input.GetKeyDown(KeyCode.T))
                TogglePromotionWing();
            else if (interact)
                TryBookPromotion(SelectedPromotionLine, SelectedPromotionWing);
            return true;
        }

        internal void TogglePromotionPlanner()
        {
            PromotionPlannerOpen = !PromotionPlannerOpen;
            PromotionWingPickerOpen = false;
            SelectedPromotionWing = null;
            if (PromotionPlannerOpen && !HasPromotionSponsor(SelectedPromotionLine))
                BrowsePromotionLines(1);
        }

        internal void TogglePromotionWingPicker()
        {
            if (!PromotionPlannerOpen)
                return;
            PromotionWingPickerOpen = !PromotionWingPickerOpen;
            if (!PromotionWingPickerOpen)
                return;

            promotionAreas.Clear();
            foreach (var lease in leases)
            {
                if (Phase == DayPhase.Trading && lease.Shop.OnStrike)
                    continue;
                var cell = layout.CellAt(lease.Bay.ShopOrigin.position);
                if (!promotionAreas.Contains(cell))
                    promotionAreas.Add(cell);
            }
            promotionAreas.Sort((left, right) => string.CompareOrdinal(BlockId(left), BlockId(right)));
            promotionAreaIndex = SelectedPromotionWing is { } wing ? promotionAreas.IndexOf(wing) + 1 : 0;
        }

        internal void BrowsePromotionAreas(int step)
        {
            if (PromotionWingPickerOpen)
                promotionAreaIndex = Wrap(promotionAreaIndex + step, promotionAreas.Count + 1);
        }

        internal void ApplyPromotionArea()
        {
            if (!PromotionWingPickerOpen)
                return;
            SetPromotionArea(PromotionWingCandidate);
            PromotionWingPickerOpen = false;
        }

        internal void TogglePromotionWing()
        {
            if (PromotionWingOption is { } quiet)
                SetPromotionArea(SelectedPromotionWing == quiet ? null : quiet);
        }

        private void SetPromotionArea(Vector2Int? wing)
        {
            SelectedPromotionWing = wing;
            if (!HasPromotionSponsor(SelectedPromotionLine, SelectedPromotionWing))
                BrowsePromotionLines(1);
        }

        internal void BrowsePromotionLines(int step)
        {
            int count = MallDemand.Labels.Length;
            int direction = Math.Sign(step);
            for (int offset = 1; offset <= count; offset++)
            {
                int line = (SelectedPromotionLine + offset * direction + count) % count;
                if (!HasPromotionSponsor(line, SelectedPromotionWing))
                    continue;
                SelectedPromotionLine = line;
                return;
            }
        }

        internal bool TryBookPromotion(int line, Vector2Int? wing = null)
        {
            if (Phase != DayPhase.Ready || !progression.AnalystHired || PromotionBooked || CashCents < PromotionPriceCents ||
                wing is { } cell && (cell == MallLayout.OfficeGrid || !layout.HasSection(cell)) || !HasPromotionSponsor(line, wing))
                return false;

            CashCents -= PromotionPriceCents;
            PromotedLine = line;
            PromotedWing = wing;
            PromotionDay = Day + 1;
            office.ProgressionStations.RecordMarketPromotion();
            UpdatePromotionDemand();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        private void PreparePromotion()
        {
            if (PromotionDay < Day)
            {
                PromotionDay = 0;
                PromotedLine = -1;
                PromotedWing = null;
            }
            UpdatePromotionDemand();
        }

        private void UpdatePromotionDemand()
        {
            bool active = PromotionRunning;
            demand.FocusPromotionLine(active ? PromotedLine : -1);
            string line = active || PromotionBooked && HasPromotionSponsor(PromotedLine, PromotedWing)
                ? MallDemand.Labels[PromotedLine] : null;
            string wing = PromotedWing is { } cell ? BlockId(cell) : null;
            foreach (var display in layout.PromotionDisplays)
                display.Show(line, PromotionDay, active, wing);
        }

        private MallShop ChoosePromotionVisit(int customer)
        {
            if (promotionVisitorsLeft <= 0 || customer % 5 != 2 || !PromotionRunning)
                return null;
            if (PromotedWing == null)
                return demand.ChooseShop(leases, UnityEngine.Random.value, onlyLine: PromotedLine);

            localPromotionShops.Clear();
            foreach (var tenant in leases)
                if (InPromotionArea(tenant, PromotedWing))
                    localPromotionShops.Add(tenant);
            return demand.ChooseShop(localPromotionShops, UnityEngine.Random.value, onlyLine: PromotedLine);
        }
    }
}

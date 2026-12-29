using System.Collections.Generic;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private readonly List<MallTenant> strikingTenants = new();

        internal int TradingStrikeCount => Phase == DayPhase.Trading ? strikingTenants.Count : 0;
        internal MallTenant NextTradingStrike => TradingStrikeCount > 0 ? strikingTenants[0] : null;

        private void PrepareLeaseStrike()
        {
            strikingTenants.Clear();
            if (progression.Tier < 3)
                return;
            foreach (var lease in leases)
                if (lease.RisksStrike)
                    strikingTenants.Add(lease);
            if (strikingTenants.Count < CollectiveDisputeMinimum)
                strikingTenants.Clear();
        }

        internal bool TryResolveTradingStrike(MallTenant tenant)
        {
            if (Phase != DayPhase.Trading || tenant == null || !tenant.AtDestination || !strikingTenants.Remove(tenant))
                return false;

            ReopenAfterStrike(tenant);
            RefreshAfterStrike();
            return true;
        }

        internal bool TryResolveTradingStrikeGroup()
        {
            if (TradingStrikeCount == 0 || !progression.AccountantHired)
                return false;

            foreach (var tenant in strikingTenants)
                ReopenAfterStrike(tenant);
            strikingTenants.Clear();
            RefreshAfterStrike();
            return true;
        }

        private void ReopenAfterStrike(MallTenant tenant, bool renegotiate = true)
        {
            if (renegotiate) tenant.SetFutureShare(MallPricing.ComfortableShare);
            tenant.Shop.SetOpen(true);
            baysUsedToday.Add(tenant.Bay);
            occupiedRetailCells.Add(layout.CellAt(tenant.Bay.ShopOrigin.position));
        }

        private void RefreshAfterStrike()
        {
            UpdateCommunityCalendar();
            RefreshProgression();
            office.WriteDemand(Day, demand);
            RefreshLedger();
        }
    }
}

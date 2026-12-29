using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private float auditEndsAt;

        internal bool TargetInvestigator { get; private set; }
        internal MallTenant AuditTarget { get; private set; }
        internal bool ClerkReviewing { get; private set; }
        internal int ClerkReviewsToday { get; private set; }
        internal string LastVerifiedBay { get; private set; }
        internal bool HasInvestigationFirm => leases.Exists(tenant => tenant.Shop.Kind == ShopKind.Investigations);
        internal bool CanHireCollectionsClerk => !progression.CollectionsClerkHired && progression.Tier >= 4 &&
            progression.InvestigatorHired && progression.DirectDepositsEnabled && HasInvestigationFirm;
        internal MallTenant AuditableTenant => Collecting
            ? settlementQueue.Find(tenant => tenant.HasPaymentDispute && !tenant.PaidToday && tenant.UnpaidCents > 0) : null;

        internal bool TryHireInvestigator()
        {
            if (!Recruiting || !HasInvestigationFirm || progression.InvestigatorHired ||
                CashCents < MallProgression.InvestigatorPriceCents)
                return false;

            CashCents -= MallProgression.InvestigatorPriceCents;
            progression.HireInvestigator();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal bool TryRequestAudit()
        {
            if (!progression.InvestigatorHired || AuditTarget != null || AuditableTenant is not { } tenant)
                return false;

            BeginAudit(tenant, byClerk: false);
            return true;
        }

        internal bool TryHireCollectionsClerk()
        {
            if (Phase != DayPhase.Ready || !CanHireCollectionsClerk || CashCents < MallProgression.CollectionsClerkPriceCents)
                return false;

            CashCents -= MallProgression.CollectionsClerkPriceCents;
            progression.HireCollectionsClerk();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        private void BeginAudit(MallTenant tenant, bool byClerk)
        {
            AuditTarget = tenant;
            ClerkReviewing = byClerk;
            auditEndsAt = Time.time + (byClerk ? 2.5f : 4f);
            RefreshProgression();
        }

        private void UpdateInvestigation()
        {
            if (AuditTarget == null)
            {
                if (progression.CollectionsClerkHired && Collecting)
                    foreach (var tenant in settlementLine)
                        if (tenant != null && tenant.HasPaymentDispute && tenant.UnpaidCents > 0 && CanCollect(tenant))
                        {
                            BeginAudit(tenant, byClerk: true);
                            break;
                        }
                return;
            }
            if (!Collecting || !AuditTarget.HasPaymentDispute || AuditTarget.PaidToday)
            {
                AuditTarget = null;
                ClerkReviewing = false;
                RefreshProgression();
                return;
            }
            if (Time.time < auditEndsAt)
                return;

            AuditTarget.ApproveFullPayment();
            LastVerifiedBay = AuditTarget.Template.ShopName;
            if (ClerkReviewing)
                ClerkReviewsToday++;
            AuditTarget = null;
            ClerkReviewing = false;
            nextAutomaticCollection = Time.time;
            RefreshProgression();
        }
    }
}

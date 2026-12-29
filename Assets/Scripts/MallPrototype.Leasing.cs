using System;
using UnityEngine;

namespace Westline
{
    internal enum AutomaticLeasing { Manual, NewShopTypes, AllOffers }

    public sealed partial class MallPrototype
    {
        private readonly MallTenant[] offers = new MallTenant[MallOffice.OfferCapacity];
        internal System.Collections.Generic.IReadOnlyList<MallTenant> Offers => offers;
        internal int WaitingOffers
        {
            get
            {
                int count = 0;
                foreach (var offer in offers)
                    if (offer != null && offer.AtDestination) count++;
                return count;
            }
        }

        private MallTenant FindOffer(ShopKind kind)
        {
            foreach (var offer in offers)
                if (offer != null && offer.Template.Kind == kind) return offer;
            return null;
        }

        private bool HeldForAnother(ShopSlot slot, MallTenant holder)
        {
            foreach (var offer in offers)
                if (offer != null && offer != holder && offer.OfferBay == slot) return true;
            return false;
        }

        private void FocusOffer(MallTenant next)
        {
            if (applicant == next) return;
            if (preferredBay != null) preferredBay.ShowLeaseSelection(false);
            applicant = next;
            if (preferredBay != null) preferredBay.ShowLeaseSelection(true);
        }

        internal bool TabletLeasingSettings => TabletOpen && IsPaused && FloorPlan == null &&
            progression.CoordinatorHired && Recruiting;
        internal bool CanManageTabletLeases => TabletLeasingSettings && !FightingOnFloor && !NightActive;

        internal enum LeaseCommand { Raise, Lower, Plan, Sign, Decline }

        // Run the same negotiation, placement and navigation checks as the in-office conversation.
        internal bool ManageOffer(MallTenant tenant, LeaseCommand command)
        {
            if (!CanManageTabletLeases || tenant == null || !tenant.AtDestination ||
                Array.IndexOf(offers,tenant) < 0) return false;
            if (command == LeaseCommand.Decline) return DeclineOffer(tenant);
            if ((command is LeaseCommand.Plan or LeaseCommand.Sign) && FindVacantSlot(tenant) == null)
                return false;
            FocusOffer(tenant);
            switch (command)
            {
                case LeaseCommand.Raise:
                case LeaseCommand.Lower:
                    SetOfferShare(tenant.DraftShare + (command == LeaseCommand.Raise ? ShareStep : -ShareStep));
                    return true;
                case LeaseCommand.Plan: return OpenFloorPlan();
                case LeaseCommand.Sign: return TryAcceptApplicant();
                default: return false;
            }
        }

        internal bool ReviewOffer(MallTenant next)
        {
            if (!ActionsOpen || applicant == null || TargetTenant != applicant || next == null ||
                !next.AtDestination || Array.IndexOf(offers, next) < 0) return false;
            pendingChoice = -1;
            FocusOffer(next);
            TargetTenant = next;
            ShowActions();
            return true;
        }

        private void RemoveOffer(MallTenant tenant)
        {
            int i = Array.IndexOf(offers, tenant);
            if (i < 0) return;
            offers[i] = null;
            if (automaticOffer == tenant) automaticOffer = null;
            if (applicant == tenant)
                FocusOffer(Array.Find(offers, t => t != null && t.AtDestination) ?? Array.Find(offers, t => t != null));
            tenant.OfferBay = null;
        }

        private void DismissIncompatibleOffers()
        {
            var vacancies = VacantBayTypes();
            foreach (var offer in offers)
            {
                if (offer == null || CanPlaceApplicant(offer.Template.Kind, vacancies)) continue;
                offer.Dismiss(layout.Exit, Time.time);
                RemoveOffer(offer);
            }
        }

        private const float AutomaticOfferDelay = 7f;
        private MallTenant automaticOffer;
        private float automaticDecisionAt;
        private bool automaticAttempted;

        internal AutomaticLeasing LeasingMode { get; private set; }
        internal ShopKind? RecruitmentFocus { get; private set; }
        internal bool RecruitmentOptionsOpen { get; private set; }
        internal bool TradingHoursOpen { get; private set; }
        internal bool RecruitmentPaused { get; private set; }
        internal string RecruitmentFocusName => RecruitmentFocus is { } focus ?
            Array.Find(founderTenants, tenant => tenant.Template.Kind == focus).Template.ShopName : "Any eligible shop";
        internal bool HasLeasingAgency => leases.Exists(tenant => tenant.Shop.Kind == ShopKind.Leasing);
        internal string LastAutomaticLease { get; private set; }
        internal float LastAutomaticLeaseTime { get; private set; } = -100f;
        internal MallTenant ReviewingLease { get; private set; }
        internal int ProposedRenewalShare { get; private set; }
        internal string LeasingModeLabel => LeasingMode switch
        {
            AutomaticLeasing.NewShopTypes => "New shop types",
            AutomaticLeasing.AllOffers => "All eligible offers",
            _ => "Manual approval"
        };

        private bool IsShopTypeOpen(ShopKind kind) => leases.Exists(tenant => tenant.Shop.Kind == kind);

        private void CloseLeasingComputer()
        {
            ComputerOpen = false;
            RecruitmentOptionsOpen = false;
            TradingHoursOpen = false;
        }

        private void UseLeasingComputer(bool interact)
        {
            if (TradingHoursOpen)
            {
                if (interact || Input.GetKeyDown(KeyCode.U))
                    TradingHoursOpen = false;
                else if (Input.GetKeyDown(KeyCode.Q))
                    SetExtendedHours(false);
                else if (Input.GetKeyDown(KeyCode.R))
                    SetExtendedHours(true);
                return;
            }
            if (RecruitmentOptionsOpen)
            {
                if (interact || Input.GetKeyDown(KeyCode.Y))
                    RecruitmentOptionsOpen = false;
                else if (Input.GetKeyDown(KeyCode.Q))
                    CycleRecruitmentFocus(-1);
                else if (Input.GetKeyDown(KeyCode.R))
                    CycleRecruitmentFocus(1);
                else if (Input.GetKeyDown(KeyCode.X))
                    ToggleRecruitmentPause();
                return;
            }

            if (interact)
                ComputerOpen = !ComputerOpen;
            if (!ComputerOpen)
                return;

            if (progression.AnalystHired && Input.GetKeyDown(KeyCode.Y))
                RecruitmentOptionsOpen = true;
            else if (progression.AnalystHired && Input.GetKeyDown(KeyCode.U))
                TradingHoursOpen = true;
            else if (Input.GetKeyDown(KeyCode.Q))
                SetAdvertisedShare(AdvertisedShare - ShareStep);
            else if (Input.GetKeyDown(KeyCode.R))
                SetAdvertisedShare(AdvertisedShare + ShareStep);
            else if (Input.GetKeyDown(KeyCode.T))
            {
                if (progression.CoordinatorHired)
                    CycleLeasingMode();
                else
                    TryHireLeasingCoordinator();
            }
        }

        internal void CycleRecruitmentFocus(int direction)
        {
            if (!Recruiting || !progression.AnalystHired || direction == 0)
                return;

            int options = founderTenants.Length + 1;
            int index = RecruitmentFocus is { } focus
                ? Array.FindIndex(founderTenants, tenant => tenant.Template.Kind == focus) + 1 : 0;
            do
            {
                index = (index + Math.Sign(direction) + options) % options;
            }
            while (index != 0 && !progression.CanLease(founderTenants[index - 1].Template.Kind));
            SetRecruitmentFocus(index == 0 ? null : founderTenants[index - 1].Template.Kind);
        }

        internal bool SetRecruitmentFocus(ShopKind? kind)
        {
            if (!Recruiting || !progression.AnalystHired || RecruitmentFocus == kind ||
                kind is { } requested && (!Enum.IsDefined(typeof(ShopKind), requested) || !progression.CanLease(requested)))
                return false;

            RecruitmentFocus = kind;
            SavePlanningCheckpoint();
            return true;
        }

        internal bool ToggleRecruitmentPause()
        {
            if (!Recruiting || !progression.AnalystHired)
                return false;

            RecruitmentPaused = !RecruitmentPaused;
            automaticOffer = null;
            office.WriteRate(AdvertisedShare, RecruitmentPaused);
            SavePlanningCheckpoint();
            return true;
        }

        internal MallShop SuggestedMarketRecruitment()
        {
            if (!progression.AnalystHired || !Recruiting || RecruitmentPaused)
                return null;

            int? line = demand.TomorrowSurge?.Line ?? UnservedDemandLine;
            if (!line.HasValue)
                return null;

            var vacancies = VacantBayTypes();
            MallShop repeat = null;
            foreach (var candidate in tenants)
            {
                var shop = candidate.Template;
                if (MallDemand.DemandLine(shop.Kind) != line.Value || !CanPresentOffer(candidate, vacancies))
                    continue;
                if (!IsShopTypeOpen(shop.Kind))
                    return shop;
                repeat ??= shop;
            }
            return repeat;
        }

        private bool CanPresentOffer(MallTenant candidate, (bool Retail, bool Dining, bool Kiosk, bool Anchor) vacancies) =>
            candidate.Shop == null && !candidate.gameObject.activeSelf && candidate.AvailableAt <= Time.time &&
            candidate.MaxShare >= AdvertisedShare && progression.CanLease(candidate.Template.Kind) &&
            CanPlaceApplicant(candidate.Template.Kind, vacancies);

        internal bool TryHireLeasingCoordinator()
        {
            if (!Recruiting || progression.CoordinatorHired || !HasLeasingAgency ||
                CashCents < MallProgression.CoordinatorPriceCents)
                return false;

            CashCents -= MallProgression.CoordinatorPriceCents;
            progression.HireCoordinator();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal void CycleLeasingMode() => SetLeasingMode(LeasingMode switch
        {
            AutomaticLeasing.Manual => AutomaticLeasing.NewShopTypes,
            AutomaticLeasing.NewShopTypes => AutomaticLeasing.AllOffers,
            _ => AutomaticLeasing.Manual
        });

        internal void SetLeasingMode(AutomaticLeasing mode)
        {
            if (!progression.CoordinatorHired || !Recruiting || mode == LeasingMode)
                return;
            LeasingMode = mode;
            automaticOffer = null;
            office.ProgressionStations.WriteLeasing(progression.CoordinatorHired, LeasingModeLabel);
            SavePlanningCheckpoint();
        }

        internal bool CanReviewLease(MallTenant tenant) =>
            Phase == DayPhase.Ready && tenant != null && tenant.AtDestination && tenant.PaidToday && leases.Contains(tenant);

        private bool CanAdjustLease(MallTenant tenant) => CanReviewLease(tenant) || CanNegotiateDispute(tenant);

        internal bool IsReviewingLease(MallTenant tenant) => ReviewingLease == tenant && CanAdjustLease(tenant);

        internal int DisputeShareLimit(MallTenant tenant) => Mathf.Min(tenant.MaxShare, MallTenant.MaximumSettlementShare);

        internal void ToggleLeaseReview(MallTenant tenant)
        {
            if (ReviewingLease == tenant || !CanAdjustLease(tenant))
            {
                ReviewingLease = null;
                return;
            }
            ReviewingLease = tenant;
            ProposedRenewalShare = CanNegotiateDispute(tenant) ? MallPricing.ComfortableShare : tenant.AgreedShare;
        }

        internal void SetRenewalShare(int share)
        {
            if (!CanAdjustLease(ReviewingLease))
                return;
            int maximum = CanNegotiateDispute(ReviewingLease) ? DisputeShareLimit(ReviewingLease) :
                Mathf.Min(MaxNegotiatedShare, ReviewingLease.NegotiationLimit);
            ProposedRenewalShare = Mathf.Clamp(share, MinShare, maximum);
        }

        internal bool ConfirmLeaseReview()
        {
            var tenant = ReviewingLease;
            ReviewingLease = null;
            if (CanNegotiateDispute(tenant))
                return TrySettleAtCut(tenant, ProposedRenewalShare);
            if (!CanReviewLease(tenant) || ProposedRenewalShare == tenant.AgreedShare)
                return false;

            tenant.SetFutureShare(ProposedRenewalShare);
            SavePlanningCheckpoint();
            return true;
        }

        private void UpdateAutomaticLeasing()
        {
            if (Filling)
            {
                UpdateBlockFill();
                return;
            }
            if (LeasingMode == AutomaticLeasing.Manual || RecruitmentPaused || !Recruiting) return;

            // A held, countered or actively reviewed offer never blocks the other desks.
            MallTenant candidate = null;
            foreach (var offer in offers)
            {
                if (offer == null || !offer.AtDestination || offer == TargetTenant || offer.OfferBay != null ||
                    offer.Countered || offer.DraftShare != AdvertisedShare && !(LeasingMode == AutomaticLeasing.AllOffers &&
                        offer.RayAgreement && offer.DraftShare == 50) ||
                    LeasingMode == AutomaticLeasing.NewShopTypes && IsShopTypeOpen(offer.Template.Kind) ||
                    FindVacantSlot(offer) == null) continue;
                candidate = offer;
                break;
            }
            if (automaticOffer != candidate)
            {
                automaticOffer = candidate;
                automaticDecisionAt = Time.time + (LeasingMode == AutomaticLeasing.AllOffers ? 2f : AutomaticOfferDelay);
                automaticAttempted = false;
            }
            // Avoid a navigation rebake during a live fight. Resume without another wait.
            if (candidate == null || automaticAttempted || Time.time < automaticDecisionAt || FightingOnFloor) return;
            var previous = applicant;
            FocusOffer(candidate);
            automaticAttempted = true;
            if (TryAcceptApplicant())
            {
                LastAutomaticLease = $"{candidate.Shop.ShopName} signed a lease";
                LastAutomaticLeaseTime = Time.time;
                automaticOffer = null;
            }
            if (previous != null && Array.IndexOf(offers, previous) >= 0) FocusOffer(previous);
        }
    }
}

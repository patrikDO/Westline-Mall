using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal readonly struct ActionChoice
        {
            internal readonly string Label;
            internal readonly Action Select;
            internal readonly bool Enabled;
            internal readonly bool Selected;
            internal readonly ShopKind? Shop;

            internal ActionChoice(string label, Action select, bool enabled, bool selected = false, ShopKind? shop = null)
            {
                Label = label;
                Select = select;
                Enabled = enabled;
                Selected = selected;
                Shop = shop;
            }
        }

        private readonly List<ActionChoice> choices = new(8);
        internal IReadOnlyList<ActionChoice> Choices => choices;
        // Commands precede the option groups. Each group keeps its own fixed order and columns.
        private readonly List<(string Title, int Start, int Columns, bool Beside)> optionGroups = new();
        internal IReadOnlyList<(string Title, int Start, int Columns, bool Beside)> OptionGroups => optionGroups;
        private void GroupOptions(string title, int columns = 2, bool beside = false) =>
            optionGroups.Add((title, choices.Count, columns, beside));

        private void Pick(string label, bool selected, Action select, bool enabled = true, ShopKind? shop = null) =>
            choices.Add(new ActionChoice(label, select, enabled, selected, shop));
        internal bool ActionsOpen { get; private set; }
        internal string ActionTitle { get; private set; }
        internal string ActionInfo { get; private set; }
        internal string ActionNotice { get; private set; }
        internal bool ConfirmingTermination { get; private set; }
        private int pendingChoice = -1;
        private int actionFrame;
        internal bool CanPressAction => Time.frameCount > actionFrame;
        private bool returnToOffer;
        private int historyPage;
        private float shortcutDetailsUntil;
        internal bool ShowShortcutDetails => Time.unscaledTime < shortcutDetailsUntil || ComputerOpen || LedgerOpen ||
            ReviewingLease != null || PromotionPlannerOpen;

        internal string ActionPrompt
        {
            get
            {
                if (FacingPrize) return "Cash out or double down";
                if (FacingCritic) return CanServeCritic ? "Serve Kit Crumb" : "Kit Crumb   /   The Daily Bite";
                if (CollectSideHere) return "Pick up " + SideDish;
                if (AtDeck) return "Side B Records";
                if (FacingBiscuit) return DogPrompt;
                if (AtPetStand) return "Fetch & Co.";
                if (TargetPost!=null) return "Zip Post";
                if (CanCheer) return $"Cheer {CheerName}   ·   +{Money(CheerBonus)} on finish";
                if (CanSignFan) return $"Sign {FeaturedToy}  ·  Double order";
                if (TargetTenant is { } t)
                {
                    if (t == applicant) return $"Review offer   ·   {t.Template.ShopName}";
                    if (CanCollect(t)) return t.HasPaymentDispute ? "Review disputed payment" :
                        $"Collect {Money(t.OfferedPaymentCents)}   ·   {t.Template.ShopName}";
                    return $"{t.Template.ShopName}   ·   {t.AgreedShare}% cut";
                }
                if (TargetStaffDesk is { } desk) return $"{desk.Title}   ·   Tier {desk.Tier}";
                if (CounterMeal != Lunch.None) return LunchMenu.Dish(CounterMeal).Name +
                    (ActiveLunch == CounterMeal || Phase != DayPhase.Trading ? "" : "   ·   " + LunchPrice);
                if (TargetStorefront != null) return TargetStorefront.ShopName;
                if (TargetVacantBay != null) return TargetVacantBay.FoodOnly ? "Food stall" : TargetVacantBay.KioskOnly ? "Vacant kiosk" :
                    TargetVacantBay.AnchorOnly ? "Big box" : "Vacant storefront";
                if (TargetExpansion != null) return $"Expand   ·   {TargetExpansion.DestinationLabel}";
                if (TargetKioskPad != null) return progression.Tier >= 2 ? "Prepare kiosk" : "Kiosk   ·   Tier 2";
                if (TargetVending != null) return DrinkRemaining > 0 ? $"Speed boost   ·   {Mathf.CeilToInt(DrinkRemaining)}s left" : $"Cold drink   ·   {Money(DrinkCost)}";
                if (TargetSwitch) return CanReopen ? $"Open day {Day + 1}" : "Mall lights";
                if (TargetComputer) return $"Leasing computer   ·   {AdvertisedShare}% base cut";
                if (TargetLedger) return "Mall ledger";
                if (TargetDirectory) return "Shop directory";
                if (TargetOwnerReports) return $"Owner reports   ·   {OwnerReportCount} open";
                if (TargetPrototypeDesk) return "Prototype workshop";
                if (TargetAccountantDesk) return "Accounting";
                if (TargetCoordinator) return "Lease management";
                if (TargetAnalystDesk) return "Marketing";
                if (TargetContractor) return "Facilities";
                if (TargetSecurityDesk) return "Security";
                if (TargetInvestigator) return "Investigations";
                if (IsServiceTarget(TargetRoboticsDemo)) return "Recalibrate   ·   " + ServiceLabel;
                if (TargetRoboticsDemo != null)
                    return MesmerizerEquipped && TargetRoboticsDemo.Faulted ? "Repair robot" : "Robotics demo";
                if (TargetCommunityCalendar) return "Courtyard events";
                if (TargetExpoHall != null) return "Expo desk";
                if (TargetLanternRelay >= 0) return "Lantern relay";
                if (TargetTrader) return "Prototype trader";
                return null;
            }
        }

        internal string ActionDetail
        {
            get
            {
                if (AtPetStand) return progression.WhistleOwned ? "Dog whistle" : $"Adopt Biscuit   ·   {Money(AdoptCost)}";
                if (FacingCritic) return CriticPrompt;
                if (CollectSideHere) return "For Kit Crumb   /   On the house";
                if (AtDeck) return progression.BeatBoxOwned ? "Beat Box" : $"Beat Box   ·   {Money(BeatPrice)}";
                if (TargetPost!=null) return Delivery!=null ? "View route" : "Delivery runs";
                if (TargetKioskPad != null) return progression.Tier >= 2 ? Money(KioskConstructionPriceCents) : null;
                if (TargetStaffDesk?.Role == OfficeRole.Chief || TargetSecurityDesk && progression.GuardHired && !progression.SecurityChiefHired)
                    return ChiefHireBlocker ?? $"Hire security chief   ·   {Money(MallProgression.SecurityChiefPriceCents)}";
                if (TargetStaffDesk != null) return TargetStaffDesk.Duty;
                if (TargetTenant is { } t)
                {
                    if (t == applicant) return $"Your cut {t.DraftShare}%   ·   {Money(t.DraftCutCents)} per sale";
                    if (CanCollect(t)) return $"{t.AgreedShare}% cut   ·   {RemainingPayouts} left";
                    if (WaitingForPayout) return LinePosition(t) > 1 ? $"Position {LinePosition(t)} in the payout line" : "Heading to collections";
                    if (CanBuyComponent(t))
                    {
                        var item = MallProgression.Component(t.Shop.Kind);
                        return $"{item.Name}   ·   {Money(item.PriceCents)}";
                    }
                }
                if (CounterMeal != Lunch.None) return LunchUnavailable(TargetStorefront, CounterMeal) ??
                    LunchMenu.Dish(CounterMeal).Effect + "   ·   " + LunchDuration + "s";
                if (TargetStorefront is { } shop) return $"{shop.Owner.AgreedShare}% cut   ·   {Money(shop.Owner.DayCutCents)} earned";
                return null;
            }
        }

        internal bool WaitingForPayout => Collecting && TargetTenant != null && !TargetTenant.PaidToday &&
            TargetTenant != applicant && !CanCollect(TargetTenant);

        internal bool OpenActions()
        {
            if (IsPaused || ActionPrompt == null || WaitingForPayout) return false;
            if (FacingPrize) return OpenTablet();
            if (FacingBiscuit) return PetBiscuit();
            if (FacingCritic) return ServeCritic();
            if (CollectSideHere) return TakeSide();
            if (TargetPost!=null) return OpenTablet(post:true);
            if (CanCheer) return Cheer();
            if (CanSignFan) return targetFan.SignToy();
            if (TargetDirectory) return OpenDirectory();
            if (CanCollect(TargetTenant) && !TargetTenant.HasPaymentDispute)
                return TryCollect(TargetTenant);
            shortcutDetailsUntil = 0f;
            CloseLeasingComputer();
            LedgerOpen = false;
            ReviewingLease = null;
            PromotionPlannerOpen = false;
            historyPage = 0;
            SetPaused(true);
            ShowActions();
            return true;
        }

        internal bool FocusDoneOnOpen { get; set; }

        private void ShowActions()
        {
            ActionsOpen = true;
            actionFrame = Time.frameCount;
            ActionNotice = null;
            BuildActions();
            FocusDoneOnOpen = choices.Count > 0 && choices[0].Label == "Done";
        }

        internal void CloseActions()
        {
            if (!ActionsOpen) return;
            pendingChoice = -1;
            ActionsOpen = false;
            FocusDoneOnOpen = false;
            choices.Clear();
            optionGroups.Clear();
            ConfirmingTermination = false;
            ReviewingLease = null;
            PromotionPlannerOpen = false;
            SetPaused(false);
        }

        // IMGUI may run several times per frame. Apply a single choice in Update.
        internal void SelectAction(int index)
        {
            if (ActionsOpen && pendingChoice == -1 && CanPressAction &&
                index >= 0 && index < choices.Count && choices[index].Enabled && !choices[index].Selected)
                pendingChoice = index;
        }

        private void RunPendingAction()
        {
            if (pendingChoice < 0) return;
            var choice = choices[pendingChoice];
            pendingChoice = -1;
            ActionNotice = null;
            choice.Select();
            if (ActionsOpen) BuildActions();
        }

        private void Choose(string label, Action select, bool enabled = true) =>
            choices.Add(new ActionChoice(label, select, enabled));

        private void Commit(string label, Func<bool> apply, bool enabled = true) =>
            Choose(label, () =>
            {
                if (apply()) CloseActions();
                else ActionNotice = "Unavailable right now.";
            }, enabled);

        private void Purchase(string label, int price, Func<bool> apply, bool enabled = true)
        {
            bool shortfall = CashCents < price;
            Commit($"{label}   ·   {Money(price)}", apply, enabled && !shortfall);
            if (enabled && shortfall && choices.Count == 1)
                ActionNotice = $"Need {Money(price - CashCents)} more.";
        }

        private void RateButtons(int rate, int maximum, Action<int> change)
        {
            Choose($"− {ShareStep}%", () => change(rate - ShareStep), rate > MinShare);
            Choose($"+ {ShareStep}%", () => change(rate + ShareStep), rate < maximum);
        }

        private void FoodStallOptions(ShopSlot bay)
        {
            var reserved = Array.Find(offers, t => t != null && t.OfferBay == bay);
            bool queued = requestedBay == bay;
            if (reserved != null)
            {
                ActionInfo = $"Reserved  ·  {reserved.Template.ShopName}";
                Commit("Release stall", () => { FocusOffer(reserved); return SetPreferredBay(bay); });
            }
            else if (queued)
            {
                ActionInfo = Array.IndexOf(offers, null) < 0 ? "Office full  ·  Invitation queued" : "Invitation sent";
                Choose("Cancel invitation", () => { requestedBay = null; CloseActions(); });
            }
            else
                ActionInfo = RecruitmentPaused ? "Offers paused" : AdvertisedShare > 40 ? "Lower the base cut to 40%" :
                    "Pick a kitchen to invite.";
            var vacancies = VacantBayTypes();
            GroupOptions("Food court");
            foreach (var profile in founderTenants)
            {
                var kind = profile.Template.Kind;
                if (!bay.Allows(kind)) continue;
                var offer = FindOffer(kind);
                bool selected = reserved != null && reserved == offer || queued && requestedOperator == kind;
                bool open = progression.CanLease(kind);
                bool available = offer != null || tenants.Exists(t => t.Template.Kind == kind && CanPresentOffer(t, vacancies));
                string label = profile.Template.ShopName;
                if (!open)
                {
                    var (tier, previous) = MallProgression.LeaseRequirement(kind);
                    label += progression.Tier < tier || !previous.HasValue ? $"  ·  Tier {tier}" :
                        "\nOpen " + Array.Find(founderTenants, t => t.Template.Kind == previous.Value).Template.ShopName;
                }
                else if (!selected && reserved == null && !queued)
                    label += offer != null ? "  ·  Reserve" : AdvertisedShare > profile.MaxShare ? $"  ·  Max {profile.MaxShare}%" :
                        available ? "" : "  ·  Busy";
                bool canPick = CanHandleOffers && reserved == null && !queued && open && available &&
                    (offer != null || !RecruitmentPaused);
                Pick(label, selected, () =>
                {
                    if (offer != null) { FocusOffer(offer); SelectLeaseBay(bay); CloseActions(); }
                    else if (InviteOperator(bay, kind)) CloseActions();
                }, selected || canPick, kind);
            }
        }

        private void BuildActions()
        {
            choices.Clear();
            optionGroups.Clear();
            ActionTitle = ActionPrompt;
            ActionInfo = null;
            if (AtPetStand && PetStore is { } pets) PetOptions(pets);
            else if (AtDeck && RecordShop is { } store)
            {
                RecordShopChoices(store);
                if(store.Shop.OnStrike) ActionInfo="On strike. Talk to Bea.";
                else if (!progression.BeatBoxOwned && !CanSellBox(store)) ActionInfo="Waiting for Bea at the shop.";
            }
            else if (TargetTenant is { } t) TenantChoices(t);
            else if (TargetStaffDesk is { } desk)
            {
                ActionTitle = desk.Title;
                ActionInfo = $"Tier {desk.Tier}   ·   {(desk.Staffed ? "On staff" : desk.Duty)}";
                if (desk.Role == OfficeRole.Chief && desk.Staffed)
                    SecurityChoices();
                else if (!progression.SecurityChiefHired && (desk.Role == OfficeRole.Chief ||
                    desk.Role is OfficeRole.Guard or OfficeRole.Relief && progression.GuardHired && progression.Tier >= 4))
                    ChiefHireChoice();
                else if (RoleAvailable(desk)) Purchase("Hire", desk.Price, () => HireAtDesk(desk));
                else ActionInfo += "\n" + (desk.Staffed ? desk.Duty : desk.Requirement);
            }
            else if (CounterMeal != Lunch.None) LunchChoices(TargetStorefront, CounterMeal);
            else if (TargetStorefront is { } shop)
            {
                ActionInfo = $"{shop.Owner.AgreedShare}% cut   ·   {Money(shop.Owner.DayCutCents)} earned\n" +
                    $"{shop.VisitorCount} visits   ·   {shop.CompletedSales} sales   ·   {shop.WaitingCustomers} waiting";
                if (shop.OnStrike) ActionNotice = "On strike. Speak to the owner.";
            }
            else if (TargetVacantBay is { } bay)
            {
                if (RelocatingTenant is { } tenant)
                {
                    ActionInfo = $"Move {tenant.Shop.ShopName}";
                    if (CanRelocateTo(bay)) Purchase("Move shop", RelocationPrice(bay), () => TryRelocateLease(bay));
                    else ActionInfo = "This shop cannot move here.";
                    Choose("Cancel move", () => { RelocatingTenant = null; CloseActions(); });
                }
                else if (bay.FoodOnly)
                    FoodStallOptions(bay);
                else if (bay.AnchorOnly)
                {
                    var reserved = Array.Find(offers, t => t != null && t.OfferBay == bay);
                    if (reserved != null)
                    {
                        ActionInfo = $"Reserved · {reserved.Template.ShopName}";
                        if (reserved == applicant) Commit("Release bay", () => SetPreferredBay(bay));
                    }
                    else if (requestedBay == bay)
                        ActionInfo = Array.IndexOf(offers, null) < 0 ? "Office full. Invitation queued." : "Invitation sent.";
                    else if (RecruitmentPaused) ActionInfo = "Offers paused.";
                    else if (AdvertisedShare > 40) ActionInfo = "Lower your base cut to 40%.";
                    else if (CanHandleOffers)
                    {
                        foreach (var profile in founderTenants)
                        {
                            var kind = profile.Template.Kind;
                            if (!bay.Allows(kind) || !progression.CanLease(kind)) continue;
                            Commit($"Invite {profile.Template.ShopName}", () => InviteOperator(bay, kind));
                        }
                    }
                }
                else if (bay.KioskOnly && !CanChooseBay(bay))
                {
                    ActionInfo = RecruitmentPaused ? "Resume offers on the leasing computer." :
                        requestedBay == bay ? (Array.IndexOf(offers, null) < 0 ?
                            "Office full. Invitation queued." :
                            "Meet the operator in the office.") :
                        AdvertisedShare > 35 ? "Lower your base cut to 35% or less." :
                        null;
                    bool available = CanHandleOffers && !RecruitmentPaused && AdvertisedShare <= 35 && requestedBay != bay;
                    if (available)
                    {
                        Commit("Invite Citrus Cart", () => InviteOperator(bay, ShopKind.JuiceKiosk));
                        if (progression.CanLease(ShopKind.ShoeKiosk))
                            Commit("Invite Lace & Polish", () => InviteOperator(bay, ShopKind.ShoeKiosk));
                    }
                }
                else if (CanChooseBay(bay))
                {
                    ActionInfo = applicant.Template.ShopName;
                    GroupOptions("Placement");
                    Pick("Automatic", PreferredBay == null, () => SelectLeaseBay(null));
                    Pick("Reserve this bay", PreferredBay == bay, () => SelectLeaseBay(bay));
                }
                else ActionInfo = applicant == null ? "Wait for a tenant offer." : "This offer needs a different bay type.";
            }
            else if (TargetExpansion != null) ExpansionChoices();
            else if (TargetKioskPad != null)
            {
                ActionTitle = "Kiosk";
                ActionInfo = progression.Tier < 2 ? "Tier 2" : !ExpansionPermitted ? "Pay overdue bills first." :
                    !Recruiting ? "Closing time." : "Everyone likes to look.";
                Purchase("Prepare kiosk", KioskConstructionPriceCents, () => TryBuildKioskPad(TargetKioskPad),
                    progression.Tier >= 2 && ExpansionPermitted && Recruiting);
            }
            else if (TargetVending != null)
            {
                ActionTitle = "Cold drink";
                ActionInfo = DrinkRemaining > 0 ? $"Boost active for {Mathf.CeilToInt(DrinkRemaining)}s." :
                    $"+{DrinkSpeedPercent}% movement speed for {DrinkDuration} seconds";
                Purchase("Buy drink", DrinkCost, BuyDrink, DrinkRemaining <= 0);
            }
            else if (TargetSwitch)
            {
                ActionTitle = "Mall lights";
                if (CanReopen)
                {
                    ActionInfo = $"{OpenShops} shops   ·   {TradingDuration / 60f:0.#} minutes of trading";
                    if (NightActive) ActionInfo += "\nOpening ends the night shift.";
                    if (Collecting || Phase == DayPhase.Closing) ActionInfo += "\nOpening collects all remaining payments.";
                    Commit($"Open day {Day + 1}", TryStartNextDay);
                }
                else ActionInfo = Phase switch
                {
                    DayPhase.WaitingForLease => "Sign the first lease to open.",
                    DayPhase.Trading => "The mall is open.",
                    _ => "The mall is closed."
                };
            }
            else if (TargetComputer) ComputerChoices();
            else if (TargetLedger) LedgerChoices();
            else if (TargetOwnerReports) ReportChoices();
            else if (TargetPrototypeDesk) WorkshopChoices();
            else if (TargetRoboticsDemo != null)
            {
                if (!TargetRoboticsDemo.Faulted) ActionInfo = "Demonstration running.";
                else
                {
                    ActionInfo = CanChargePatch ?
                        (CanResetDemo ? "Recalibrate to charge Patch and Jet Fists." : "Equip the radio to charge Patch.") :
                        HotSwapAvailable ?
                        (CanResetDemo ? "Recalibrate for 3 boosted Jet Fists attacks." : "Equip the radio to boost Jet Fists.") :
                        "Clear fault to restore checkout.";
                    Commit("Park demonstrator", () => ResolveRoboticsFault(TargetRoboticsDemo, false));
                    if (CanResetDemo) Commit("Recalibrate", () => ResolveRoboticsFault(TargetRoboticsDemo, true));
                }
            }
            else if (TargetTrader) TraderChoices();
            else if (TargetCommunityCalendar || TargetExpoHall != null || TargetLanternRelay >= 0) EventChoices();
            else DepartmentChoices();
            if (choices.Count == 0) Choose("Done", CloseActions);
        }

        private void TenantChoices(MallTenant t)
        {
            ActionTitle = t.Template.ShopName;
            if (t == applicant)
            {
                int demandScore = demand.EffectiveScore(MallDemand.DemandLine(t.Template.Kind));
                ActionInfo = $"Your cut {t.DraftShare}%   ·   {Money(t.DraftCutCents)} per sale\n" +
                    $"{t.Template.Category}   ·   Demand {demandScore}/{(demandScore > 5 ? 10 : 5)}";
                if (Phase == DayPhase.Ready) ActionInfo += $"\nOpens on day {Day + 1}.";
                if (preferredBay != null) ActionInfo += "   ·   Bay reserved";
                if (NextBayAddress == null) ActionNotice = "No free bay. Check other offers’ reservations.";
                else if (t.Countered) ActionNotice = $"Counteroffer   ·   {t.DraftShare}%";
                Choose(t.DraftShare > t.NegotiationLimit ? "Propose cut" : "Sign lease", () =>
                {
                    if (TryAcceptApplicant()) CloseActions();
                    else ActionNotice = t.Countered ? $"Counteroffer   ·   {t.DraftShare}%" : "No suitable bay available.";
                }, NextBayAddress != null);
                RateButtons(t.DraftShare, MaxNegotiatedShare, SetOfferShare);
                Choose("Choose bay", () =>
                {
                    if (!OpenFloorPlan()) return;
                    returnToOffer = true;
                    ActionsOpen = false;
                    choices.Clear();
                });
                Commit("Decline offer", RejectApplicant);
                return;
            }

            ActionInfo = $"Your cut {t.AgreedShare}%";
            if (ConfirmingTermination)
            {
                ActionTitle = "End this lease?";
                ActionInfo = $"{t.Template.ShopName} will vacate this space.";
                Commit("End lease", () => TryEndLease(t));
                Choose("Keep tenant", () => ConfirmingTermination = false);
                return;
            }
            if (IsReviewingLease(t))
            {
                bool dispute = CanNegotiateDispute(t);
                ActionInfo = $"Current {t.AgreedShare}%   ·   New cut {ProposedRenewalShare}%";
                Commit(dispute ? $"Settle for {Money(t.SettlementDueCents)}" : "Apply new cut", ConfirmLeaseReview,
                    dispute || ProposedRenewalShare != t.AgreedShare);
                RateButtons(ProposedRenewalShare, dispute ? DisputeShareLimit(t) : Mathf.Min(MaxNegotiatedShare, t.NegotiationLimit), SetRenewalShare);
                Choose("Back", () => ReviewingLease = null);
                return;
            }
            if (CanCollect(t))
            {
                ActionInfo += $"   ·   Due {Money(t.SettlementDueCents)}";
                Commit($"Accept {Money(t.OfferedPaymentCents)} now", () => TryCollect(t));
                Choose("Renegotiate for full payment", () => ToggleLeaseReview(t));
                return;
            }
            if (Collecting && !t.PaidToday)
            {
                ActionInfo += LinePosition(t) > 0 ? $"   ·   Position {LinePosition(t)} in line" :
                    "   ·   Waiting for a place in line";
                return;
            }
            if (t.Shop == null) return;
            ActionInfo += $"   ·   {Money(t.DayCutCents)} earned";
            AddSpecialistOptions(t);
            if (t.Shop.Kind==ShopKind.Records) RecordShopChoices(t);
            if (t.Shop.Kind==ShopKind.Pets) PetOptions(t);
            if (t.Bay != null && t.Bay.FoodOnly)
                Choose("Lunch card", () => { CloseActions(); OpenTablet(lunch: true); });
            if (t.Shop.Kind==ShopKind.Courier)
                Choose("Delivery runs", () => { CloseActions(); OpenTablet(post:true); });
            if (t.Shop.Kind == ShopKind.Collectibles)
                Choose("Toy rush  ·  Charms", () => { CloseActions(); OpenTablet(charms: true); });
            if (t.Shop.OnStrike) Commit($"End strike at {MallPricing.ComfortableShare}%", () => TryResolveTradingStrike(t));
            if (CanBuyComponent(t))
            {
                var part = MallProgression.Component(t.Shop.Kind);
                Purchase($"Buy {part.Name}", part.PriceCents, () => TryBuyComponent(t));
            }
            if (HasSecurityReport(t))
            {
                if (t.AtDestination) Commit("Resolve report", () => ResolveSecurityReport(t));
                if (GuardAvailable && !GuardRespondingTo(t)) Commit("Send guard", () => DispatchGuard(t));
            }
            if (CanAdjustLease(t)) Choose("Change cut", () => ToggleLeaseReview(t));
            if (CanReviewLease(t))
                Choose(RelocatingTenant == t ? "Cancel move" : "Move shop", () => { ToggleRelocation(t); CloseActions(); });
            if (CanEndLease(t)) Choose("End lease...", () => ConfirmingTermination = true);
        }

        private void ExpansionChoices()
        {
            var selected = ExpansionSelection;
            string name = selected switch
            {
                ExpansionKind.Courtyard => "Courtyard",
                ExpansionKind.Anchor => "Big box",
                ExpansionKind.FoodCourt => "Food court",
                ExpansionKind.PlayCenter => "Play center",
                ExpansionKind.ExpoHall => "Expo hall",
                ExpansionKind.TransitLobby => "Shuttle station",
                _ => "Retail block"
            };
            ActionTitle = $"{name}   ·   {TargetExpansion.DestinationLabel}";
            ActionInfo = !ExpansionPermitted ? "Pay overdue bills to expand." :
                $"{Money(ExpansionUpkeep(selected))} per day   ·   " + (selected switch
                {
                    ExpansionKind.Anchor => "One full-block store",
                    ExpansionKind.FoodCourt => "8 food stalls  ·  32 seats",
                    ExpansionKind.PlayCenter => "Rides and Orbit Toss",
                    ExpansionKind.ExpoHall => "Book shows after closing",
                    ExpansionKind.TransitLobby => "Brings shoppers to nearby stores",
                    _ => "12 shop bays"
                });
            Purchase("Build", OfferedExpansionPriceCents, () => TryExpand(TargetExpansion, selected), ExpansionPermitted);
            // Keep every site type at the same index, including the current selection.
            void Option(ExpansionKind kind, string label, string locked = null)
            {
                bool enabled = CanBuildExpansion(kind);
                choices.Add(new ActionChoice(enabled ? label : $"{label}  ·  {locked}",
                    () => ExpansionSelection = kind, enabled, kind == selected));
            }
            Option(ExpansionKind.Retail, "Retail block");
            Option(ExpansionKind.Anchor, "Big box", "Tier 3");
            Option(ExpansionKind.Courtyard, "Courtyard", "Built");
            Option(ExpansionKind.FoodCourt, "Food court", "Tier 2");
            Option(ExpansionKind.PlayCenter, "Play center", "Tier 2");
            Option(ExpansionKind.ExpoHall, "Expo hall", "Tier 3");
            Option(ExpansionKind.TransitLobby, "Shuttle station", "Tier 4");
        }

        private void LeasingModeChoices()
        {
            GroupOptions("Lease approvals", 3);
            Pick("Manual", LeasingMode == AutomaticLeasing.Manual, () => SetLeasingMode(AutomaticLeasing.Manual), Recruiting);
            Pick("New types", LeasingMode == AutomaticLeasing.NewShopTypes, () => SetLeasingMode(AutomaticLeasing.NewShopTypes), Recruiting);
            Pick("All offers", LeasingMode == AutomaticLeasing.AllOffers, () => SetLeasingMode(AutomaticLeasing.AllOffers), Recruiting);
        }

        private void ComputerChoices()
        {
            ActionTitle = $"Base cut   ·   {AdvertisedShare}%";
            ActionInfo = $"{EligibleApplicants} eligible   ·   Lower cuts attract more offers.";
            Choose("Done", CloseActions);
            RateButtons(AdvertisedShare, MaxAdvertisedShare, SetAdvertisedShare);
            if (progression.CoordinatorHired) LeasingModeChoices();
            if (!progression.AnalystHired || !Recruiting) return;

            GroupOptions("Incoming offers");
            Pick("Open", !RecruitmentPaused, () => ToggleRecruitmentPause());
            Pick("Paused", RecruitmentPaused, () => ToggleRecruitmentPause());
            if (Phase == DayPhase.Ready)
            {
                GroupOptions("Day length");
                Pick("3 min", !ExtendedHours, () => SetExtendedHours(false));
                Pick($"4 min   +{Money(ExtendedHoursCost)}", ExtendedHours, () => SetExtendedHours(true));
            }

            GroupOptions("Recruiting focus", 3, beside: true);
            Pick("Any eligible shop", RecruitmentFocus == null, () => SetRecruitmentFocus(null));
            foreach (var owner in founderTenants)
            {
                var kind = owner.Template.Kind;
                if (progression.CanLease(kind))
                    Pick(owner.Template.ShopName, RecruitmentFocus == kind, () => SetRecruitmentFocus(kind), shop: kind);
            }
        }

        private void LedgerChoices()
        {
            int skip = LastSettledDay == Day ? 1 : 0;
            if (historyPage == 0)
            {
                ActionTitle = $"Day {Day}   ·   Ledger";
                if (Collecting) Commit("Collect remaining payments", CompleteOutstandingPayments);
                ActionInfo = $"Sales {Money(GrossCents)}   ·   Vending {Money(VendingCents)}\n" +
                    $"Collected {Money(CollectedCents)}   ·   Due {Money(CutDueCents)}\n" +
                    (skip == 1 ? $"Bill {Money(OperatingBillCents)}   ·   Net {Money(RecentDays[^1].OperatingNetCents)}" :
                    $"Estimated bill {Money(OperatingBillCents)}");
                if (ArrearsCents > 0) ActionNotice = $"{Money(ArrearsCents)} overdue";
            }
            else
            {
                var row = RecentDays[RecentDays.Count - skip - historyPage];
                ActionTitle = $"Day {row.Day}   ·   Net {Money(row.OperatingNetCents)}";
                ActionInfo = $"Sales {Money(row.SalesCents)}   ·   Vending {Money(row.VendingCents)}\n" +
                    $"Collected {Money(row.CollectedCents)}   ·   Bill {Money(row.OperatingBillCents)}";
            }
            Choose("Done", CloseActions);
            if (RecentDays.Count > skip)
            {
                Choose("Earlier", () => historyPage++, historyPage < RecentDays.Count - skip);
                Choose("Later", () => historyPage--, historyPage > 0);
            }
        }

        private void ReportChoices()
        {
            ActionInfo = OwnerReport switch
            {
                MapDestination.Office => $"Operating bill   ·   {Money(ArrearsCents)} overdue",
                MapDestination.Payout when NextDispute is { } t => $"Dispute   ·   {t.Template.ShopName}",
                MapDestination.Payout => $"{TradingStrikeCount} on strike   ·   {NextTradingStrike?.Shop.ShopName}",
                MapDestination.Security => $"Shoplifting   ·   {NextSecurityReport?.Shop.ShopName}",
                MapDestination.Robotics => $"Demo fault   ·   {NextRoboticsIssue?.Shop.ShopName}",
                _ => "No issues reported."
            };
            Commit("Track on map", TrackOwnerReport, CanTrackOwnerReport);
            if (OwnerReportCount <= 1) return;
            GroupOptions("Reports");
            foreach (var report in ownerReports)
            {
                string label = report switch
                {
                    MapDestination.Office => "Bills",
                    MapDestination.Payout => "Payments",
                    MapDestination.Security => "Security",
                    _ => "Robots"
                };
                Pick(label, report == OwnerReport, () => ownerReportIndex = ownerReports.IndexOf(report));
            }
        }

        private void WorkshopChoices()
        {
            if (!progression.RecipePending(SelectedRecipe))
            {
                ActionInfo = "All available gadgets built. See your items on the tablet.";
                return;
            }
            var recipe = MallProgression.Recipe(SelectedRecipe);
            int missing = recipe.Sources.Length - progression.PartsOwned(SelectedRecipe);
            ActionTitle = recipe.Name;
            ActionInfo = WorkshopParts;
            Purchase("Build", recipe.PriceCents, () => TryBuildPrototype(SelectedRecipe), missing == 0);
            foreach (PrototypeRecipe other in Enum.GetValues(typeof(PrototypeRecipe)))
            {
                if (!progression.RecipePending(other)) continue;
                choices.Add(new ActionChoice(MallProgression.Recipe(other).Name,
                    () => { SelectedRecipe = other; RefreshProgression(); }, true, other == SelectedRecipe));
            }
        }

        private void EventChoices()
        {
            if (TargetLanternRelay >= 0)
            {
                ActionInfo = TargetLanternRelay < TunedRelays ? "Relay tuned." :
                    !LanternShowOpen || LanternTrial != TraderTrial.Running ? "Requires an active lantern trial." :
                    TargetLanternRelay != TunedRelays ? $"Tune {NextRelayName} first." :
                    !watch.Lit ? "Turn on your flashlight watch." : "Ready to tune.";
                if (LanternShowOpen && LanternTrial == TraderTrial.Running && TargetLanternRelay == TunedRelays && watch.Lit)
                    Commit("Tune relay", TryTuneLanternRelay);
                return;
            }
            if (TargetCommunityCalendar && LanternShowOpen)
            {
                GroupOptions("Lantern location");
                Pick("West", !LanternsEast, () => MoveLanternShow(false));
                Pick("East", LanternsEast, () => MoveLanternShow(true));
                return;
            }
            if (TargetCommunityCalendar && ResonatorCanCall)
            {
                ActionInfo = watch.Lit ? "Lantern resonator ready." : "Turn on the watch beam to call a procession.";
                Commit("Call procession", TryCallLanternProcession, watch.Lit);
                return;
            }
            if (NightActive && TargetExpoHall != null)
            {
                NightOptions(TargetExpoHall);
                return;
            }
            if (HasNextCommunityEvent || Phase != DayPhase.Ready || progression.Tier < 2)
            {
                ActionInfo = HasNextCommunityEvent ? $"Tomorrow   ·   {CommunityName(CommunityBooking)}" :
                    progression.Tier < 2 ? "Unlocks at Tier 2." : "Book tomorrow's event after closing.";
                NightOptions(TargetExpoHall);
                return;
            }
            bool expo = TargetExpoHall != null;
            var theme = expo ? CommunityTheme.TechExpo : SelectedCommunityTheme;
            bool vendor = HasCommunityVendor(theme);
            ActionTitle = CommunityName(theme);
            ActionInfo = vendor ? $"Event for day {Day + 1}" : "Needs a matching shop.";
            if (expo)
            {
                Purchase($"Book expo for day {Day+1}", ExpoBookingPriceCents, () => TryBookTechExpo(TargetExpoHall), vendor);
                NightOptions(TargetExpoHall);
            }
            else
            {
                Purchase("Book event", CommunityBookingPriceCents, () => TryBookCommunityEvent(theme), vendor);
                GroupOptions("Event");
                void Option(CommunityTheme next) =>
                    Pick(CommunityName(next), next == theme, () => SelectedCommunityTheme = next);
                Option(CommunityTheme.CardSwap);
                Option(CommunityTheme.CoffeeMarket);
                if (progression.CanLease(ShopKind.RoleplayClub)) Option(CommunityTheme.CostumeParade);
                if (progression.CanLease(ShopKind.LanternAtelier)) Option(CommunityTheme.LanternShow);
            }
        }

        private void TraderChoices()
        {
            var (name, stage, cost, goal) = selectedTraderOffer switch
            {
                TraderOffer.Research => ("Beta wave", ResearchTrial, BetaWavePriceCents,
                    $"{TrialResearchLabs} research labs in {ResearchTrialSections} sections"),
                TraderOffer.Lantern => ("Lantern resonator", LanternTrial, LanternResonatorPriceCents,
                    $"{LanternTrialShops} ateliers in {LanternTrialSections} sections and a lantern show"),
                TraderOffer.DispatchBeacon => ("Dispatch beacon", BeaconTrial, DispatchBeaconPriceCents,
                    progression.ReliefGuardHired ? $"Guard reports cleared   ·   {BeaconReportsCleared}/{BeaconReportTarget}" : "Hire a relief guard first."),
                _ => ("Quantum grapple", RoboticsTrial, QuantumGrapplePriceCents,
                    $"{TrialRoboticsShops} robotics shops in {TrialSections} sections")
            };
            ActionTitle = name;
            ActionInfo = stage switch
            {
                TraderTrial.Running => LanternTrialSelected ? $"Next relay   ·   {NextRelayName}" : TrialRepairGoal,
                TraderTrial.UpgradeOwned when ResearchTrialSelected => $"Ray hits pulse outward   ·   {BetaWaveRadius} m",
                TraderTrial.Completed when ResearchTrialSelected => $"Every ray hit spreads to all targets within {BetaWaveRadius} m.",
                TraderTrial.UpgradeOwned => "Upgrade installed.",
                TraderTrial.Completed => "Challenge complete.",
                TraderTrial.Accepted => "Accepted   ·   " + goal,
                _ => goal
            };
            if (stage == TraderTrial.Offered) Commit("Accept challenge", TryTraderDeal,
                Recruiting && (!BeaconTrialSelected || progression.ReliefGuardHired));
            else if (stage == TraderTrial.Completed) Purchase("Buy upgrade", cost, TryTraderDeal, Recruiting);
            else if (stage == TraderTrial.Running && !LanternTrialSelected && progression.MinimapBuilt)
                Choose("Show robot on map", () =>
                {
                    SelectWaypoint(MapDestination.Robotics);
                    CloseActions();
                });
            else Choose("Done", CloseActions);
            GroupOptions("Challenge");
            Pick("Switchyard", selectedTraderOffer == TraderOffer.Switchyard, () => SelectResearchTrial(false));
            Pick(progression.MesmerizerBuilt ? "Research" : "Research · Ray needed", ResearchTrialSelected,
                () => SelectResearchTrial(true), progression.MesmerizerBuilt);
            Pick("Lanterns", LanternTrialSelected, SelectLanternTrial);
            Pick("Beacon", BeaconTrialSelected, SelectBeaconTrial);
        }

        private void ChiefHireChoice()
        {
            string blocker = ChiefHireBlocker;
            Purchase("Hire security chief", MallProgression.SecurityChiefPriceCents, TryHireSecurityChief, blocker == null);
            if (blocker != null) ActionNotice = blocker;
        }

        private void SecurityChoices()
        {
            bool ready = Phase == DayPhase.Ready;
            ActionInfo = $"{OpenSecurityReports} open reports   ·   Reputation {Reputation}/100";
            if (!progression.GuardHired)
                Purchase("Hire guard", MallProgression.GuardPriceCents, TryHireGuard, HasSecurityPractice);
            else
            {
                if (!progression.SecurityChiefHired && progression.Tier >= 4)
                    ChiefHireChoice();
                Choose("Patrol map", () => { CloseActions(); OpenTablet(patrol: true); });
                if (progression.SecurityChiefHired && !progression.ReliefGuardHired)
                {
                    Purchase("Hire relief guard", MallProgression.ReliefGuardPriceCents, TryHireReliefGuard, ready && HasSecurityPractice);
                    if (!HasSecurityPractice) ActionNotice = "Lease North Gate Security";
                    else if (!ready) ActionNotice = "Hire the relief guard after closing.";
                }
            }
            if (NextUnassignedReport != null) Commit("Dispatch guard", () => DispatchGuard(NextUnassignedReport), GuardAvailable);
            if (!progression.SecurityChiefHired) return;
            GroupOptions("Guard dispatch");
            Pick("Manual", !AutomaticGuardDispatch, ToggleGuardAutomation);
            Pick("Automatic", AutomaticGuardDispatch, ToggleGuardAutomation);
            if (ready)
            {
                GroupOptions("Entrances");
                Pick("All doors", !MainDoorsOnly, () => SetMainDoorsOnly(false));
                Pick("Main doors only", MainDoorsOnly, () => SetMainDoorsOnly(true));
            }
        }

        private void DepartmentChoices()
        {
            bool ready = Phase == DayPhase.Ready;
            if (TargetCoordinator)
            {
                if (!progression.CoordinatorHired)
                    Purchase("Hire coordinator", MallProgression.CoordinatorPriceCents, TryHireLeasingCoordinator, HasLeasingAgency && Recruiting);
                else LeasingModeChoices();
            }
            else if (TargetAccountantDesk)
            {
                if (!progression.AccountantHired)
                    Purchase("Hire accountant", MallProgression.AccountantPriceCents, TryHireAccountant, HasAccountingPractice);
                else
                {
                    ActionInfo = $"{Money(AccountantCollectedCents)} collected   ·   {PendingDisputes} disputes";
                    if (TradingStrikeCount > 0) Commit($"End strikes at {MallPricing.ComfortableShare}%", TryResolveTradingStrikeGroup);
                    if (PendingDisputes >= CollectiveDisputeMinimum) Commit("Settle disputes", TryResolveCollectiveDispute);
                    if (!progression.DirectDepositsEnabled && progression.CoordinatorHired)
                        Purchase("Direct deposits", MallProgression.DirectDepositPriceCents, TryEnableDirectDeposits, ready);
                }
            }
            else if (TargetAnalystDesk)
            {
                if (!progression.AnalystHired)
                    Purchase("Hire analyst", MallProgression.AnalystPriceCents, TryHireMarketAnalyst, HasMarketingAgency);
                else
                {
                    bool planning = ready && !PromotionBooked;
                    ActionInfo = PromotionBooked ? $"Booked for tomorrow   ·   {MallDemand.Labels[PromotedLine]}" : "Book promotions after closing.";
                    if (planning)
                    {
                        if (!PromotionPlannerOpen) TogglePromotionPlanner();
                        ActionInfo = $"Tomorrow   ·   {MallDemand.Labels[SelectedPromotionLine]}";
                        Purchase("Book promotion", PromotionPriceCents, () => TryBookPromotion(SelectedPromotionLine, SelectedPromotionWing),
                            HasPromotionSponsor(SelectedPromotionLine, SelectedPromotionWing));
                    }
                    if (SuggestedMarketRecruitment() is { } shop && RecruitmentFocus != shop.Kind)
                        Commit($"Recruit {shop.ShopName}", () => SetRecruitmentFocus(shop.Kind));
                    if (planning)
                    {
                        GroupOptions("Promotion", 3);
                        for (int i = 0; i < MallDemand.Labels.Length; i++)
                        {
                            int line = i;
                            bool sponsored = HasPromotionSponsor(line, SelectedPromotionWing);
                            Pick(MallDemand.Labels[line], sponsored && line == SelectedPromotionLine, () => SelectedPromotionLine = line, sponsored);
                        }
                    }
                }
            }
            else if (TargetContractor)
            {
                if (!progression.ContractorHired)
                    Purchase("Hire contractor", MallProgression.ContractorPriceCents, TryHireContractor, HasHardwareStore);
                else
                {
                    ActionInfo = ready ? "Building upgrades" : "Install upgrades after closing.";
                    if (!progression.CeilingsRaised) Purchase("Raise ceilings", MallProgression.CeilingPriceCents, TryRaiseRetailCeilings, ready);
                    if (!progression.EfficientLightingInstalled) Purchase("Lighting", LightingRetrofitPriceCents, TryInstallEfficientLighting, ready);
                    if (progression.CeilingsRaised && !progression.SecurityCamerasInstalled)
                        Purchase("Cameras", MallProgression.SecurityCameraPriceCents, TryFitSecurityCameras, ready && HasSecurityPractice);
                    if (choices.Count == 0) ActionInfo = "All upgrades installed.";
                }
            }
            else if (TargetSecurityDesk)
                SecurityChoices();
            else if (TargetInvestigator)
            {
                if (!progression.InvestigatorHired)
                    Purchase("Hire investigator", MallProgression.InvestigatorPriceCents, TryHireInvestigator, HasInvestigationFirm && Recruiting);
                else if (AuditTarget != null) ActionInfo = "Audit in progress.";
                else if (AuditableTenant != null) Commit("Request audit", TryRequestAudit);
                else ActionInfo = "No outstanding payments to audit.";
            }
        }
    }
}

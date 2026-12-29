using UnityEngine;

namespace Westline
{
    [RequireComponent(typeof(MallPrototype))]
    public sealed partial class MallHud : MonoBehaviour
    {
        private static readonly Color Ink = new(0.071f, 0.13f, 0.16f, 0.96f);
        private static readonly Color Mint = new(0.72f, 0.98f, 0.83f);
        private static readonly Color Cream = new(1f, 0.97f, 0.89f);
        private static readonly Color Muted = new(0.66f, 0.78f, 0.77f);

        private MallPrototype mall;
        private GUIStyle title;
        private GUIStyle caption;
        private GUIStyle action;
        private GUIStyle amount;
        private GUIStyle controlsStyle;
        private GUIStyle wrappedAction;
        private readonly GUIContent measuringText = new();
        private float interactionBottom;
        private Rect openingGuideArea;

        private void Awake() => mall = GetComponent<MallPrototype>();

        private void OnGUI()
        {
            bool repaint = Event.current.type == EventType.Repaint;
            if (!repaint && !mall.IsPaused)
                return;

            if (title == null)
            {
                title = Style(23, FontStyle.Bold, Cream);
                caption = Style(13, FontStyle.Bold, Muted);
                receiptStyle = Style(14, FontStyle.Bold, Mint);
                action = Style(17, FontStyle.Bold, Cream);
                amount = Style(31, FontStyle.Bold, Mint);
                controlsStyle = new GUIStyle(caption) { wordWrap = true };
                wrappedAction = new GUIStyle(action) { wordWrap = true };
            }

            float requestedScale = Mathf.Max(0.48f, Mathf.Min(Screen.width / 1200f, Screen.height / 675f)) * mall.HudScale;
            float scale = Mathf.Min(requestedScale, Mathf.Min(Screen.width / 620f, Screen.height / 500f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            if (mall.DirectoryOpen)
            {
                DrawDirectory(width, height);
                GUI.matrix = matrix;
                return;
            }
            if (mall.TabletOpen && mall.FloorPlan == null)
            {
                DrawTablet(width, height);
                GUI.matrix = matrix;
                return;
            }
            if (mall.FloorPlan != null)
            {
                DrawFloorPlan(width, height, mall.FloorPlan);
                GUI.matrix = matrix;
                return;
            }
            if (mall.ActionsOpen)
            {
                DrawActions(width, height);
                GUI.matrix = matrix;
                return;
            }
            if (!repaint || mall.TitleOpen)
            {
                DrawPause(width, height);
                GUI.matrix = matrix;
                return;
            }

            if (mall.TillActive || mall.Invaded)
            {
                if(mall.Invaded) DrawInvasion(width,height);
                else DrawTill(width,height);
                if (mall.IsPaused) DrawPause(width,height);
                else ResetPauseMenu();
                GUI.matrix=matrix;
                return;
            }
            if (!mall.IsPaused && mall.TargetOrbit!=null && !mall.NightActive)
            {
                DrawOrbit(width,height);
                GUI.matrix=matrix;
                return;
            }
            if (!mall.IsPaused && mall.TravelPulse > 0f)
                Paint(new Rect(0, 0, width, height), new Color(Mint.r, Mint.g, Mint.b, 0.42f * mall.TravelPulse));
            int waiting = mall.NightActive ? 0 : mall.WaitingOffers;
            bool applicantWaiting = waiting > 0 && mall.Phase is MallPrototype.DayPhase.Trading or MallPrototype.DayPhase.Ready;
            bool showCheckpoint = mall.Phase is MallPrototype.DayPhase.Ready or MallPrototype.DayPhase.Foreclosed or MallPrototype.DayPhase.WaitingForLease &&
                !mall.NightActive && !string.IsNullOrEmpty(mall.CheckpointStatus);
            var relocation = mall.RelocatingTenant;
            bool recovered = mall.RecentlyRecoveredPlayer;
            string robotNotice = mall.RobotNotice;
            float statusHeight = robotNotice != null || applicantWaiting || showCheckpoint || relocation != null || recovered ? 93f : 74f;
            Paint(new Rect(24, 24, 318, statusHeight), Ink);
            Paint(new Rect(24, 24, 4, statusHeight), Mint);
            DrawStoreIcon(40f, 36f);
            if (mall.WornCharm != PocketPal.None) DrawPalIcon(315,51,mall.WornCharm,.56f);
            GUI.Label(new Rect(79, 32, 210, 28), "Westline Mall", title);
            if (mall.Phase == MallPrototype.DayPhase.Trading)
            {
                Color clock = mall.SecondsRemaining <= 10 ? Brass : Mint;
                Paint(new Rect(28f, 24f + statusHeight - 4f, 314f, 4f), Tile);
                Paint(new Rect(28f, 24f + statusHeight - 4f, 314f * mall.TradingFraction, 4f), clock);
            }
            GUI.Label(new Rect(40, 61, 288, 23), Status(), caption);
            if (recovered)
                GUI.Label(new Rect(40, 84, 288, 20), "Returned to the walkway", caption);
            else if (relocation != null)
                GUI.Label(new Rect(40, 84, 288, 20), $"Moving {relocation.Shop.ShopName}  ·  Choose a bay", caption);
            else if (robotNotice != null)
                GUI.Label(new Rect(40, 84, 288, 20), robotNotice, receiptStyle);
            else if (applicantWaiting)
                GUI.Label(new Rect(40, 84, 288, 20), mall.Progression.CoordinatorHired
                    ? $"Tab  /  Leases   ·   {waiting} waiting" : waiting == 1 ? "1 offer in the office" : $"{waiting} offers in the office", caption);
            else if (showCheckpoint)
                GUI.Label(new Rect(40, 84, 288, 20), mall.CheckpointStatus, caption);

            float cashX = width - 222f;
            float notificationY = DrawCashPanel(width - 242f);

            DrawCombat(width, height, notificationY);
            DrawModelStatus(width);
            if (ShowHealth)
                notificationY += 33f;
            if (mall.ShowCoinBonus)
            {
                Rounded(new Rect(cashX,notificationY,198,31),Ink,6);
                GUI.Label(new Rect(cashX+12,notificationY+3f,182,24),mall.CoinNotice,receiptStyle);
                notificationY+=39;
            }
            if (Time.time - mall.LastPayoutTime < 2.7f)
            {
                Paint(new Rect(cashX, notificationY, 198, 32), Ink);
                string payout = mall.LastPayoutByAccountant ? $"Accountant  +{MallPrototype.Money(mall.LastPayoutCents)}" :
                    mall.LastPayoutCents > 0 ? $"+{MallPrototype.Money(mall.LastPayoutCents)} collected" : "No payout from this shop";
                GUI.Label(new Rect(cashX + 14, notificationY + 4f, 170, 24), payout, caption);
                notificationY += 42f;
            }

            if (mall.EquippedGadget is { } gadget)
            {
                string name = gadget==PrototypeRecipe.JetFists && mall.Boosts>0 ? $"Jet Fists   ·   Boost ×{mall.Boosts}" :
                    gadget==PrototypeRecipe.JetFists && mall.ArcRank>0 ? mall.ArcRank==3 ? "Gold Jet Fists" : "Arc Jet Fists" :
                    gadget==PrototypeRecipe.Stim && mall.ShockDose ? (mall.GoldDose ? "Gold Shock Dose" : "Shock Dose") :
                    gadget==PrototypeRecipe.QuackPack && mall.Duckpin ? mall.BowlName :
                    gadget==PrototypeRecipe.Grapple && mall.LiveWire ? mall.WireName :
                    gadget==PrototypeRecipe.Teleporter && mall.SpecialDelivery ? mall.FreightName :
                    gadget==PrototypeRecipe.Scooter && mall.TurboBumper ? mall.GoldBumper ? "Gold bumper" : "Turbo bumper" :
                    gadget==PrototypeRecipe.StarLauncher && mall.GravityStar ? mall.GoldStar ? "Gold Gravity Star" : "Gravity Star" :
                    gadget==PrototypeRecipe.Pulse && mall.Progression.GoldPulse ? "Gold pulse blaster" :
                    gadget==PrototypeRecipe.BeatBox && mall.GoldBox ? "Gold Beat Box" :
                    gadget==PrototypeRecipe.FlashlightWatch && mall.ArcWatch ?
                    mall.GoldShifts==15 ? "Gold Arc watch" : "Arc watch" : MallProgression.Recipe(gadget).Name;
                string use = mall.GadgetHint;
                float detail = MeasureLine(use, controlsStyle, 190f, 20f);
                Paint(new Rect(cashX - 20f, notificationY, 218, detail + 35f), Ink);
                GUI.Label(new Rect(cashX - 6f, notificationY + 5f, 190f, 20f), name, receiptStyle);
                GUI.Label(new Rect(cashX - 6f, notificationY + 25f, 190f, detail), use, controlsStyle);
                notificationY += detail + 44f;
            }

            bool postCard=mall.Delivery!=null || mall.PostNotice!=null;
            if (postCard) DrawDispatchCard(34f+statusHeight);
            bool reviewCard=mall.ReviewingFood || mall.ShowReview;
            if (reviewCard) DrawCriticGuide(34f+statusHeight+(postCard ? 83f : 0));
            float noticesHeight=(postCard ? 83f : 0)+(reviewCard ? 83f : 0);
            postCard |= reviewCard;
            bool vacancyNotice = Time.time - mall.LastVacancyTime < 2.7f;
            string alert = mall.TheftNotice;
            if (alert != null)
            {
                float y = 34f + statusHeight + noticesHeight;
                Paint(new Rect(24, y, 318, 34), Ink);
                Paint(new Rect(24, y, 4, 34), mall.SafeActive ? mall.SafeGold ? Brass : Mint : new Color(1f, .42f, .32f));
                MapText(new Rect(38, y + 3f, 294, 28), alert, caption, 13);
                caption.fontSize = 13;
            }
            else if (!postCard && vacancyNotice)
            {
                Paint(new Rect(24, 127, 250, 32), Ink);
                GUI.Label(new Rect(40, 130, 224, 25), "Space available for lease", caption);
            }
            if (!postCard && alert == null && Time.time - mall.LastAutomaticLeaseTime < 4f)
            {
                float y = vacancyNotice ? 165f : 127f;
                Paint(new Rect(24, y, 318, 32), Ink);
                GUI.Label(new Rect(40, y + 3f, 288, 25), mall.LastAutomaticLease, caption);
            }
            else if (!postCard && alert == null && !vacancyNotice && Time.time - mall.LastSaleTime < 2.4f &&
                mall.Phase is MallPrototype.DayPhase.Trading or MallPrototype.DayPhase.Closing)
            {
                float y = 34f + statusHeight;
                Paint(new Rect(24, y, 318, 34), Ink);
                Paint(new Rect(24, y, 4, 34), Brass);
                GUI.Label(new Rect(40, y + 4f, 290, 25), mall.SaleNotice, receiptStyle);
            }

            float controlsTop = height - 16f;
            interactionBottom = DrawHotbar(width, controlsTop, out float mapBottom) - 9f;
            openingGuideArea = default;
            if (mall.Progression.MinimapBuilt)
                DrawMap(width, notificationY, mapBottom);

            if (mall.IsPaused)
                DrawPause(width, height);
            else if (!mall.HasMouse)
                Prompt(width, height, "Click to look around");
            else
            {
                bool hasTarget = mall.AtDeck || mall.FacingBiscuit || mall.AtPetStand || mall.TargetPost!=null || mall.CanSignFan || mall.CanCheer || mall.TargetComputer || mall.TargetLedger || mall.TargetOwnerReports || mall.TargetDirectory || mall.TargetSwitch || mall.TargetPrototypeDesk || mall.TargetTierChecklist ||
                    mall.TargetCoordinator || mall.TargetAccountantDesk || mall.TargetAnalystDesk || mall.TargetSecurityDesk || mall.TargetContractor ||
                    mall.TargetTenant != null || mall.TargetStorefront != null || mall.TargetExpansion != null || mall.TargetVacantBay != null ||
                    mall.TargetRoboticsDemo != null || mall.TargetTrader || mall.TargetCommunityCalendar || mall.TargetExpoHall != null || mall.TargetLanternRelay >= 0 ||
                    mall.TargetStaffDesk != null || mall.TargetKioskPad != null || mall.TargetVending != null || mall.TargetInvestigator || mall.ToolTargetInSight || mall.FreightLocked || mall.GrappleAnchorInSight;
                Paint(new Rect(width / 2f - 4, height / 2f - 4, 8, 8), Ink);
                Paint(new Rect(width / 2f - 2, height / 2f - 2, 4, 4), hasTarget ? Mint : Cream);
                DrawPunchContact(width, height);
                DrawUnlockMarkers(width, height);
                // The held gadget already shows the active click action in these states.
                if (mall.BeatPlaying || mall.ShowBeatScore && !hasTarget) DrawBeatStrip(width,height);
                else if (!mall.GrapplePulling && !(mall.ToolTargetInSight && mall.TargetRoboticsDemo != null))
                {
                    if (!hasTarget)
                        openingGuideArea = DrawOpeningGuide(width, interactionBottom);
                    if ((!mall.ShowShortcutDetails || mall.AtDeck || mall.FacingBiscuit || mall.AtPetStand || mall.TargetPost!=null || mall.CanSignFan || mall.CanCheer || mall.FacingCritic || mall.CounterMeal != Lunch.None) && mall.ActionPrompt is { } prompt)
                        DrawActionHint(width, prompt);
                    else
                        DrawInteraction(width, height);
                }
            }

            if (!mall.IsPaused)
                ResetPauseMenu();
            GUI.matrix = matrix;
        }

        private string Status() => mall.Phase switch
        {
            MallPrototype.DayPhase.WaitingForLease => mall.Applicant != null && mall.Applicant.AtDestination
                ? "An offer is waiting in your office"
                : "Meet applicants in the east office",
            MallPrototype.DayPhase.Trading when mall.TradingStrikeCount > 0 =>
                $"Day {mall.Day}  /  {mall.TradingStrikeCount} on strike  /  {mall.SecondsRemaining / 60}:{mall.SecondsRemaining % 60:00} left",
            MallPrototype.DayPhase.Trading => $"Day {mall.Day}  ·  {mall.OpenShops} open  ·  {mall.ShoppersInside} inside  ·  {mall.SecondsRemaining / 60}:{mall.SecondsRemaining % 60:00}",
            MallPrototype.DayPhase.Closing => "Closed  /  Customers heading out",
            MallPrototype.DayPhase.Ready when mall.NightActive && mall.Overtime => "OVERTIME   /   One hit ends the run",
            MallPrototype.DayPhase.Ready when mall.BlackoutActive => "Aim the watch   /   Dodge red circles",
            MallPrototype.DayPhase.Ready when mall.SodaActive => "Right-click to hit  /  Jump the rings",
            MallPrototype.DayPhase.Ready when mall.NightActive => "Leaving the expo hall ends your run",
            MallPrototype.DayPhase.Ready => "Closed  /  Use office lights to reopen",
            MallPrototype.DayPhase.Foreclosed => "Foreclosed  /  Esc to start a new mall",
            _ => "The office could not be reached"
        };

        private void DrawInteraction(float width, float height)
        {
            if (mall.TargetTierChecklist)
            {
                Panel(width, height, $"TIER {mall.Progression.Tier} CHECKLIST", "", mall.TierChecklist, "");
                return;
            }
            if (mall.TargetDirectory)
            {
                Prompt(width, height, "Click to search shops and parts");
                return;
            }
            if (mall.TargetStorefront is { } storefront)
            {
                var leaseHolder = storefront.Owner;
                string address = storefront.ShopName.ToUpperInvariant();
                if (mall.TradingStrikeCount > 0 && storefront.OnStrike)
                {
                    Panel(width, height, address, "On strike",
                        $"Mall cut {leaseHolder.AgreedShare}%  ·  {MallPrototype.Money(leaseHolder.UnpaidCents)} held back",
                        "Speak to the owner or the accountant to reopen");
                    return;
                }
                string checkout = (storefront.HasExtraCheckoutSpace || storefront.WaitingCustomers > 0) &&
                    mall.Phase == MallPrototype.DayPhase.Trading
                    ? $"Checkout line  ·  {storefront.WaitingCustomers} of {storefront.CheckoutCapacity} waiting places" : "";
                Panel(width, height, address,
                    $"Mall cut {leaseHolder.AgreedShare}%  ·  {MallPrototype.Money(leaseHolder.DayCutCents)} earned",
                    $"{storefront.VisitorCount} visits  ·  {storefront.CompletedSales} purchases  ·  {storefront.PriceWalkouts} price refusals",
                    $"Shop sales {MallPrototype.Money(storefront.GrossCents)}  ·  Ticket {MallPrototype.Money(leaseHolder.CheckoutPriceCents)}", checkout);
                return;
            }

            if (mall.TargetLedger)
            {
                DrawLedger(width, height);
                return;
            }

            if (mall.TargetOwnerReports)
            {
                DrawOwnerReport(width, height);
                return;
            }

            if (mall.TargetStaffDesk is { } role)
            {
                string status = role.Staffed ? "On staff" : mall.RoleAvailable(role) ? PaidAction("Hire", role.Price) :
                    !role.IsHire ? "Coming to this desk" : $"Hiring fee   ·   {MallPrototype.Money(role.Price)}";
                Panel(width, height, $"{role.Title.ToUpperInvariant()}   /   TIER {role.Tier}", status, role.Duty,
                    role.Staffed ? "" : role.Requirement);
                return;
            }
            if (mall.TargetVending != null)
            {
                string action = mall.DrinkRemaining > 0 ? $"Speed boost active  ·  {Mathf.CeilToInt(mall.DrinkRemaining)}s" :
                    PaidAction("Buy a drink", MallPrototype.DrinkCost);
                Panel(width, height, "FIZZ  /  VENDING", action,
                    $"+{MallPrototype.DrinkSpeedPercent}% walk and run speed for {mall.DrinkDuration}s",
                    $"Automatic vending income today  ·  {MallPrototype.Money(mall.VendingCents)}");
                return;
            }
            if (mall.TargetKioskPad != null)
            {
                string build = mall.Progression.Tier < 2 ? "Tier 2" :
                    !mall.ExpansionPermitted ? "Pay overdue bills first." :
                    PaidAction("Prepare kiosk", MallPrototype.KioskConstructionPriceCents);
                Panel(width, height, "KIOSK", build, "", "");
                return;
            }

            if (mall.TargetLanternRelay >= 0)
            {
                string prompt = mall.TargetLanternRelay < mall.TunedRelays ? "Lantern relay tuned" :
                    mall.TargetLanternRelay != mall.TunedRelays ? $"Tune the {mall.NextRelayName} relay first" :
                    mall.Watch.Lit ? "G   Tune lantern relay" : WatchBeamPrompt;
                Prompt(width, height, prompt);
                return;
            }

            if (mall.TargetExpoHall is { } expo)
            {
                var booked = mall.ActiveExpoHall;
                string headline;
                if (mall.HasNextCommunityEvent)
                    headline = booked == expo ? $"Expo booked for day {mall.CommunityEventDay}" :
                        booked != null ? $"Expo already booked at {mall.BlockId(booked.Cell)}" :
                        $"{MallPrototype.CommunityName(mall.CommunityBooking)} is already booked";
                else if (mall.HasCurrentCommunityEvent && booked == expo && mall.Phase == MallPrototype.DayPhase.Trading)
                    headline = mall.HasCommunityVendor(CommunityTheme.TechExpo) ? "Live technology demonstrations" : "The sponsoring shop has closed";
                else
                    headline = mall.Phase != MallPrototype.DayPhase.Ready ? "Book an expo after closing" :
                        !mall.HasCommunityVendor(CommunityTheme.TechExpo) ? "Open a shop on the Electronics line" :
                        PaidAction("Book technology expo", MallPrototype.ExpoBookingPriceCents);
                Panel(width, height, $"EXPO HALL  /  {mall.BlockId(expo.Cell)}", headline,
                    mall.NightActive ? "Click to end the night shift" :
                    mall.Phase == MallPrototype.DayPhase.Ready && !mall.Collecting && mall.Progression.Tier >= 4 && !mall.NightWonToday
                        ? mall.Progression.JetFistsBuilt ? mall.Magnet ? "Night shift  ·  UFO Clearance" : mall.ArcWatch ? "Night shift  ·  Final Sale" : mall.PopBoots ? "Night shift  ·  Lights Out" : mall.Progression.QuackPackOwned ? "Night shift  ·  Pop Off" : mall.NightWins > 0 ? "Night shift  ·  Duck & Cover" : "Night shift available  ·  3 waves of mutants" : "Build Jet Fists for the night shift"
                        : "Expo guests visit electronics shops", "");
                return;
            }

            if (mall.TargetCommunityCalendar)
            {
                string heading = "COURTYARD EVENTS";
                if (mall.HasNextCommunityEvent)
                    Panel(width, height, heading, $"{MallPrototype.CommunityName(mall.CommunityBooking)} booked",
                        $"The event opens on day {mall.CommunityEventDay}", "");
                else if (mall.LanternShowOpen)
                    Panel(width, height, heading, $"Lanterns are floating in the {(mall.LanternsEast ? "east" : "west")}",
                        mall.LanternTrial == TraderTrial.Running ? $"Tune the {mall.NextRelayName} relay with your watch" :
                        "New show guests meet under the lanterns", "Q  Move show west     R  Move show east");
                else if (mall.HasCurrentCommunityEvent && mall.Phase == MallPrototype.DayPhase.Trading)
                {
                    bool vendor = mall.HasCommunityVendor(mall.CommunityBooking);
                    string visit = mall.ActiveExpoHall is { } exhibition ? $"The exhibit is at {mall.BlockId(exhibition.Cell)}" :
                        "Event guests visit the courtyard before shopping";
                    Panel(width, height, heading, MallPrototype.CommunityName(mall.CommunityBooking),
                        vendor ? visit : "The event vendor has closed", "");
                }
                else if (mall.ResonatorCanCall)
                    Panel(width, height, heading, "Lantern Resonator", "Invite a costumed procession into the courtyard",
                        mall.Watch.Lit ? "G  Call procession" : WatchBeamPrompt);
                else
                {
                    var theme = mall.SelectedCommunityTheme;
                    string missingShop = theme switch
                    {
                        CommunityTheme.CoffeeMarket => "Open a café first",
                        CommunityTheme.CostumeParade => "Open a roleplay club first",
                        CommunityTheme.LanternShow => "Open Moonpaper Atelier first",
                        _ => "Open a card shop or tabletop club"
                    };
                    string offer = mall.Progression.Tier < 2 ? "Programming unlocks at Tier 2" :
                        mall.Phase != MallPrototype.DayPhase.Ready ? "Book an event after closing" :
                        !mall.HasCommunityVendor(theme) ? missingShop :
                        PaidAction($"Book {MallPrototype.CommunityName(theme).ToLowerInvariant()}", MallPrototype.CommunityBookingPriceCents);
                    string choices = mall.Progression.CanLease(ShopKind.RoleplayClub)
                        ? "Q  Card swap     R  Coffee market     T  Parade" : "Q  Card swap     R  Coffee market";
                    if (mall.Progression.CanLease(ShopKind.LanternAtelier))
                        choices = "Q  Cards    R  Coffee    T  Parade    Y  Lanterns";
                    Panel(width, height, heading, offer, "Boosts demand and brings guests the next day", choices);
                }
                return;
            }

            if (mall.TargetExpansion != null)
            {
                DrawExpansion(width, height);
                return;
            }

            if (mall.TargetCoordinator)
            {
                bool busy = mall.Phase is MallPrototype.DayPhase.Closing;
                bool hired = mall.Progression.CoordinatorHired;
                string status = mall.Filling ? mall.FillLabel : hired ? mall.LeasingModeLabel : "Let the coordinator sign eligible offers for you.";
                string action = busy ? "Available after closing" : hired ? "E  Change approval mode" :
                    PaidAction("Hire leasing coordinator", MallProgression.CoordinatorPriceCents);
                Panel(width, height, "LEASING COORDINATOR", status, "", action);
                return;
            }
            if (mall.TargetComputer)
            {
                if (mall.TradingHoursOpen)
                {
                    string shift = mall.ExtendedHours ? "Extended day" : "Standard day";
                    string duration = $"{Mathf.RoundToInt(mall.TradingDuration)} seconds of trading";
                    string estimate = $"Extended adds {MallPrototype.ExtendedTradingSeconds}s and costs {MallPrototype.Money(mall.ExtendedHoursCost)} per day";
                    string controls = mall.Phase == MallPrototype.DayPhase.Ready
                        ? "Q  Standard     R  Extended     E  Back" : "Change hours after closing     E  Back";
                    Panel(width, height, "TRADING HOURS", $"{shift}  ·  {duration}", estimate, controls);
                }
                else if (mall.RecruitmentOptionsOpen)
                {
                    string detail = mall.RecruitmentFocus.HasValue
                        ? "Other shops can apply when this type is unavailable" : "Recruitment uses the full unlocked pool";
                    Panel(width, height, "RECRUITMENT FOCUS", mall.RecruitmentFocusName, detail,
                        $"Q/R  Change focus   X  {(mall.RecruitmentPaused ? "Resume" : "Pause")} offers   E  Back");
                }
                else if (mall.ComputerOpen)
                {
                    string arrival = mall.Filling ? mall.FillLabel : mall.RecruitmentPaused ? "New offers are paused" : mall.VacantBays == 0 ? "All shop bays have a tenant" : mall.EligibleApplicants == 0
                        ? "No other tenants are interested at this rate"
                        : $"{mall.EligibleApplicants} interested  ·  Offer every {Mathf.RoundToInt(mall.ApplicantInterval)}s when free";
                    string controls = "Q/R  Rate";
                    if (mall.Progression.CoordinatorHired)
                        controls += $"     T  {mall.LeasingModeLabel}";
                    else if (mall.HasLeasingAgency)
                        controls += $"     T  Hire ({MallPrototype.Money(MallProgression.CoordinatorPriceCents)})";
                    if (mall.Progression.AnalystHired)
                        controls += "     Y  Recruitment     U  Hours";
                    Panel(width, height, "LEASING COMPUTER", $"Advertised mall cut  {mall.AdvertisedShare}%", arrival, controls);
                }
                else
                    Prompt(width, height, "E   Use leasing computer");
                return;
            }

            if (mall.TargetPrototypeDesk)
            {
                if (!mall.Progression.RecipePending(mall.SelectedRecipe))
                {
                    Panel(width, height, "PROTOTYPE DESK", "All available gadgets built", "Tab   /   Items", "");
                    return;
                }
                var recipe = MallProgression.Recipe(mall.SelectedRecipe);
                int parts = mall.Progression.PartsOwned(mall.SelectedRecipe);
                string build = parts < recipe.Sources.Length
                    ? $"{parts}/{recipe.Sources.Length} components for {recipe.Name.ToLowerInvariant()}"
                    : PaidAction($"Build {recipe.Name.ToLowerInvariant()}", recipe.PriceCents);
                Panel(width, height, $"PROTOTYPE DESK  /  {recipe.Name.ToUpperInvariant()}", build, mall.WorkshopParts, "Click to choose a recipe");
                return;
            }

            if (mall.TargetAccountantDesk)
            {
                if (mall.TradingStrikeCount > 0)
                {
                    Panel(width, height, "COLLECTIVE LEASE STRIKE",
                        $"{mall.TradingStrikeCount} {(mall.TradingStrikeCount == 1 ? "shop is" : "shops are")} closed",
                        "The owners want lower cuts. Held payments are due at closing.",
                        $"Q  Reopen all affected shops at {MallPricing.ComfortableShare}%");
                    return;
                }
                int claims = mall.PendingDisputes;
                if (mall.Progression.AccountantHired && claims >= MallPrototype.CollectiveDisputeMinimum)
                {
                    Panel(width, height, "COLLECTIVE LEASE DISPUTE", $"{claims} tenants are withholding payouts",
                        $"Q  Lower the disputed cuts to {MallPricing.ComfortableShare}%",
                        "The accountant then collects each full outstanding cut");
                    return;
                }
                if (mall.Progression.AccountantHired && mall.NextDispute is { } dispute)
                {
                    Panel(width, height, "ACCOUNTANT REPORT", $"{dispute.DisplayName} is withholding payment",
                        $"{dispute.Shop.ShopName}", "Speak to the owner in the office");
                    return;
                }

                string hire = mall.Progression.AccountantHired ? "Accountant hired" :
                    mall.HasAccountingPractice ? PaidAction("Hire accountant", MallProgression.AccountantPriceCents) :
                    mall.Progression.AccountingUnlocked ? "Open an accounting practice" :
                    $"Open {MallProgression.ShopsForAccounting} different shop types";
                string transfer = mall.Progression.DirectDepositsEnabled ? "Direct deposits active" :
                    mall.Progression.CoordinatorHired ? mall.Phase == MallPrototype.DayPhase.Ready
                        ? $"T  Enable direct deposits  ·  {MallPrototype.Money(MallProgression.DirectDepositPriceCents)}"
                        : "Direct deposits can be enabled after closing" : "";
                Panel(width, height, "ACCOUNTANT DESK", hire, "Collects routine tenant payouts at closing", transfer);
                return;
            }

            if (mall.TargetInvestigator)
            {
                string headline = !mall.Progression.InvestigatorHired
                    ? mall.HasInvestigationFirm ? PaidAction("Hire investigator", MallProgression.InvestigatorPriceCents) :
                        "Open an investigations agency"
                    : mall.AuditTarget is { } reviewing
                        ? mall.ClerkReviewing ? $"Clerk reviewing {reviewing.Template.ShopName}" : $"Auditing {reviewing.Template.ShopName}"
                    : mall.AuditableTenant is { } ready
                        ? mall.Progression.CollectionsClerkHired ? $"Clerk awaiting {ready.Template.ShopName}" : $"E  Review {ready.Template.ShopName}"
                    : mall.LastVerifiedBay != null ? $"Verified balance for {mall.LastVerifiedBay}" :
                        "No disputed balances from earlier days";
                string clerk = "";
                if (mall.Progression.CollectionsClerkHired)
                    clerk = mall.ClerkReviewsToday > 0 ? $"Collections clerk verified {mall.ClerkReviewsToday} today" :
                        "Clerk reviews older disputes when tenants arrive";
                else if (mall.CanHireCollectionsClerk)
                    clerk = mall.Phase != MallPrototype.DayPhase.Ready ? "Hire the collections clerk after closing" :
                        mall.CashCents >= MallProgression.CollectionsClerkPriceCents
                            ? $"T  Hire collections clerk  ·  {MallPrototype.Money(MallProgression.CollectionsClerkPriceCents)}"
                            : $"Collections clerk costs {MallPrototype.Money(MallProgression.CollectionsClerkPriceCents)}";
                else if (mall.Progression.Tier >= 4 && mall.Progression.InvestigatorHired && !mall.Progression.DirectDepositsEnabled)
                    clerk = "Enable direct deposits to unlock the collections clerk";
                Panel(width, height, "INVESTIGATOR", headline, "Verifies older cuts without changing the lease", clerk);
                return;
            }

            if (mall.TargetAnalystDesk)
            {
                if (mall.PromotionPlannerOpen)
                {
                    DrawPromotionPlanner(width, height);
                    return;
                }
                string headline = mall.Progression.AnalystHired ? MallProgressionOffice.TomorrowReport(mall.Demand, "  /  ") :
                    mall.HasMarketingAgency ? PaidAction("Hire analyst", MallProgression.AnalystPriceCents) :
                    mall.Progression.Tier < 2 ? "Reach Tier 2 to unlock marketing" : "Open a marketing agency";
                string report = !mall.Progression.AnalystHired ? "Forecasts demand spikes one day ahead" :
                    mall.UnservedDemandLine is { } line ? MallProgressionOffice.UnservedReport(mall.Demand, line) :
                    "No unserved high-demand shop lines";
                string lowTraffic = "";
                if (mall.Progression.AnalystHired)
                {
                    if (mall.LastQuietWing is { } wing)
                        lowTraffic = $"Day {mall.LastSettledDay}  ·  Quiet block {mall.BlockId(wing.Cell)}";
                    else if (mall.LastLowTraffic is { } quiet)
                        lowTraffic = $"Day {mall.LastSettledDay}  ·  {mall.ShopForReport(quiet.TenantId)}  ·  {quiet.Visits} {(quiet.Visits == 1 ? "visit" : "visits")}  ·  {quiet.ShopsOfType} matching shops";
                }
                var suggested = mall.SuggestedMarketRecruitment();
                string focus = suggested == null ? "" : mall.RecruitmentFocus == suggested.Kind
                    ? $"Recruiting {suggested.ShopName}" : $"T  Recruit {suggested.ShopName}";
                if (mall.Progression.AnalystHired)
                    focus += (focus.Length > 0 ? "     " : "") + "Y  Promotions";
                Panel(width, height, "MARKET ANALYST", headline, report, focus, lowTraffic);
                return;
            }

            if (mall.TargetSecurityDesk)
            {
                var report = mall.NextSecurityReport;
                string headline = mall.Progression.GuardHired
                    ? mall.Alpha?.Pursuing == true || mall.Bravo?.Pursuing == true ? "Pursuing a thief" :
                        mall.Alpha?.Responding == true || mall.Bravo?.Responding == true ? "Responding to an incident" :
                        mall.GuardsResponding > 1 ? $"{mall.GuardsResponding} guards responding" :
                        mall.GuardAssignment is { } assigned ? $"Guard responding at {assigned.Template.ShopName}" :
                        mall.Progression.ReliefGuardHired ? "Two guards on patrol" : "Guard on patrol"
                    : mall.HasSecurityPractice ? PaidAction("Hire guard", MallProgression.GuardPriceCents) :
                        mall.Progression.Tier >= 2 ? "Open a security shop" : "Security shops unlock at Tier 2";
                string location = report == null ? "No open reports" :
                    $"{mall.OpenSecurityReports} open  ·  {report.Shop.ShopName}";
                string send = mall.GuardAvailable && mall.OpenSecurityReports > mall.GuardsResponding ? "T  Dispatch guard     " : "";
                string option = mall.Progression.SecurityChiefHired ? $"{send}R  Auto dispatch {(mall.AutomaticGuardDispatch ? "on" : "off")}" :
                    mall.Progression.Tier >= 4 && mall.Progression.GuardHired
                        ? mall.ChiefHireBlocker == null
                            ? $"{send}E  Hire chief  ·  {MallPrototype.Money(MallProgression.SecurityChiefPriceCents)}"
                            : $"{send}{mall.ChiefHireBlocker}"
                        : send.TrimEnd();
                string relief = mall.Progression.SecurityChiefHired && !mall.Progression.ReliefGuardHired &&
                    mall.Phase == MallPrototype.DayPhase.Ready && mall.HasSecurityPractice
                    ? PaidAction("Hire relief guard", MallProgression.ReliefGuardPriceCents) : "";
                if (mall.Progression.SecurityChiefHired)
                {
                    location += mall.MainDoorsOnly ? "\nDoor plan  ·  Main south and north doors" : "\nDoor plan  ·  All public entrances";
                    if (mall.MainDoorsOnly && mall.HasTransitLobby)
                        location += "  ·  Shuttle closed";
                    if (mall.Phase == MallPrototype.DayPhase.Ready)
                        option += mall.MainDoorsOnly ? "     Y  Open side entrances" : "     Y  Use main doors only";
                }
                Panel(width, height, $"SECURITY LOG  /  REPUTATION {mall.Reputation}/100", headline, location, option, relief);
                return;
            }

            if (mall.TargetContractor)
            {
                var progress = mall.Progression;
                var fault = mall.NextRoboticsIssue;
                string notice = fault != null ? $"Robotics demo fault  ·  {fault.Shop.ShopName}" : "";
                string lighting = progress.EfficientLightingInstalled ? $"LEDs save {MallPrototype.Money(mall.LightingSavingPerSection)} per section daily" :
                    mall.Phase == MallPrototype.DayPhase.Ready
                        ? $"T  Fit LEDs  ·  {MallPrototype.Money(MallPrototype.LightingRetrofitPriceCents)}"
                        : "LED retrofit available after closing";
                if (progress.TechnicianHired)
                    lighting += mall.TechnicianRepairing ? "\nTechnician repairing demonstrator" :
                        mall.TechnicianResponding ? "\nTechnician heading to the shop" : "\nRobotics technician on call";
                else if (mall.CanHireTechnician && mall.Phase == MallPrototype.DayPhase.Ready)
                    lighting += mall.CashCents >= MallProgression.TechnicianPriceCents
                        ? $"\nU  Hire robotics technician  ·  {MallPrototype.Money(MallProgression.TechnicianPriceCents)}"
                        : $"\nRobotics technician costs {MallPrototype.Money(MallProgression.TechnicianPriceCents)}";
                if (progress.CeilingsRaised)
                {
                    string camera = progress.SecurityCamerasInstalled ? "Security cameras active in retail concourses" :
                        mall.HasSecurityPractice ? mall.Phase == MallPrototype.DayPhase.Ready
                            ? $"R  Fit security cameras  ·  {MallPrototype.Money(MallProgression.SecurityCameraPriceCents)}"
                            : "Order security cameras after closing" : "A security tenant unlocks camera installation";
                    Panel(width, height, "CONTRACTOR", "Retail ceilings raised", camera, notice, lighting);
                }
                else if (progress.ContractorHired)
                    Panel(width, height, "CONTRACTOR", mall.Phase == MallPrototype.DayPhase.Ready
                        ? PaidAction("Raise retail ceilings", MallProgression.CeilingPriceCents) : "Commission this work after closing",
                        "Raises current and future retail concourses to 8.4 m", notice, lighting);
                else
                    Panel(width, height, "CONTRACTOR", mall.HasHardwareStore
                        ? PaidAction("Hire contractor", MallProgression.ContractorPriceCents)
                        : progress.Tier >= 2 ? "Open House Depot" : "House Depot unlocks at Tier 2",
                        "Adds construction work orders to the office", notice);
                return;
            }

            if (mall.TargetTrader)
            {
                if (mall.BeaconTrialSelected)
                {
                    DrawBeaconTrial(width, height);
                    return;
                }
                if (mall.LanternTrialSelected)
                {
                    DrawLanternTrial(width, height);
                    return;
                }
                bool research = mall.ResearchTrialSelected;
                var progress = mall.CountTrialShops(research ? ShopKind.ResearchLab : ShopKind.Robotics);
                var stage = research ? mall.ResearchTrial : mall.RoboticsTrial;
                string reward = research ? "Beta Wave Tuner" : "Quantum grapple";
                int price = research ? MallPrototype.BetaWavePriceCents : MallPrototype.QuantumGrapplePriceCents;
                int shops = research ? MallPrototype.TrialResearchLabs : MallPrototype.TrialRoboticsShops;
                int sections = research ? MallPrototype.ResearchTrialSections : MallPrototype.TrialSections;
                string kind = research ? "research labs" : "robotics shops";
                string tabs = TraderTabs();
                string heading = $"{reward.ToUpperInvariant()}  /  {MallPrototype.Money(price)}";
                switch (stage)
                {
                    case TraderTrial.Offered:
                        Panel(width, height, heading, research ? "E  Accept the research trial" : "E  Accept the Switchyard trial",
                            $"Operate {shops} {kind} in {sections} sections", tabs);
                        break;
                    case TraderTrial.Accepted:
                        string status = mall.RoboticsFault != null ? $"Resolve the demo fault at {mall.RoboticsFault.Shop.ShopName}" :
                            mall.AnyTraderTrialRunning ? "The current trial is still underway" :
                            "Trial starts at opening once both targets are met";
                        Panel(width, height, heading, $"{progress.Shops}/{shops} shops  ·  {progress.Sections}/{sections} sections",
                            status, tabs);
                        break;
                    case TraderTrial.Running:
                        Panel(width, height, heading, mall.TrialRepairGoal,
                            "Park the robot or recalibrate it", tabs);
                        break;
                    case TraderTrial.Completed:
                        Panel(width, height, heading, PaidAction($"Buy {reward}", price),
                            research ? $"Ray hits pulse outward   ·   {MallPrototype.BetaWaveRadius} m" :
                                "H  Blink to a wall or ceiling", tabs);
                        break;
                    default:
                        Panel(width, height, heading, $"{reward} installed",
                            research ? $"Ray hits pulse outward   ·   {MallPrototype.BetaWaveRadius} m" :
                                "H  Blink to a wall or ceiling", tabs);
                        break;
                }
                return;
            }

            if (mall.TargetSwitch)
            {
                string prompt = mall.Phase switch
                {
                    MallPrototype.DayPhase.Ready or MallPrototype.DayPhase.Closing => $"E   Flip switch to open day {mall.Day + 1}",
                    MallPrototype.DayPhase.Foreclosed => "Foreclosed  /  Esc to start a new mall",
                    MallPrototype.DayPhase.Trading => "Mall lights are on",
                    _ => "Sign a tenant to open the mall"
                };
                Prompt(width, height, prompt);
                return;
            }

            if (mall.TargetVacantBay is { } bay)
            {
                if (mall.RelocatingTenant is { } moving)
                {
                    string action = mall.CanRelocateTo(bay) ? PaidAction("Relocate here", mall.RelocationPrice(bay)) :
                        "This bay cannot fit the shop";
                    Panel(width, height, "MOVE HERE", action, moving.Shop.ShopName, "X  Cancel move");
                    return;
                }
                var offer = mall.Applicant;
                bool available = mall.CanChooseBay(bay);
                string main = available ? mall.PreferredBay == bay ? "E  Use the next available bay instead" : "E  Select for the current offer" :
                    offer == null ? "Selection opens when an applicant arrives" :
                    !bay.Allows(offer.Template.Kind) ? "This bay needs a different shop type" : "Available after closing";
                string bayType = BayDescription(bay);
                Panel(width, height, "VACANT SPACE", main,
                    available ? $"{offer.Template.ShopName}\n{bayType}" : bayType, "");
                return;
            }

            if (mall.TargetRoboticsDemo is { } robot)
            {
                string name = robot.GetComponentInParent<MallShop>().ShopName;
                if (mall.IsServiceTarget(robot))
                    Panel(width, height, name.ToUpperInvariant(), "E  Recalibrate", mall.ServiceLabel, "");
                else if (robot.Faulted)
                    Panel(width, height, name.ToUpperInvariant(), "E  Park demonstrator",
                        mall.CanChargePatch ? "Recalibrate to charge Patch" :
                        mall.HotSwapAvailable ? "Recalibrate to boost Jet Fists" : "Clear fault to restore checkout",
                        mall.CanResetDemo ? "R  Recalibrate" : mall.HotSwapAvailable || mall.CanChargePatch ? "Equip the guard radio" : "");
                else
                    Prompt(width, height, $"{name} demonstration");
                return;
            }

            var tenant = mall.TargetTenant;
            if (tenant == null)
                return;

            if (tenant == mall.Applicant)
            {
                string terms = $"{tenant.Template.Category}\nB  Choose a bay on the floor plan";
                int demand = mall.Demand.EffectiveScore(MallDemand.DemandLine(tenant.Template.Kind));
                string business = $"Demand {demand}/{(demand > 5 ? 10 : 5)}  ·  Ticket {MallPrototype.Money(tenant.DraftTicketCents)}";
                if (tenant.DraftShare > MallPricing.ComfortableShare)
                    business += "  ·  Higher prices may cost sales";
                else
                    business += $"  ·  Bay cost {MallPrototype.Money(mall.DailyBayCostCents)}/day";
                string cut = tenant.Countered ? $"Counteroffer  {tenant.DraftShare}%" : $"Your cut  {tenant.DraftShare}%";
                cut += $"   /   {MallPrototype.Money(tenant.DraftCutCents)} per sale";
                string confirm = tenant.DraftShare <= tenant.NegotiationLimit ? "Sign lease" : "Ask for counteroffer";
                Panel(width, height, $"{tenant.DisplayName}  /  {tenant.Template.ShopName}", cut, terms,
                    $"Q/R  Adjust cut     E  {confirm}     X  Decline", business);
                return;
            }

            string owner = $"{tenant.DisplayName}  /  {tenant.Shop.ShopName}";
            string agreedCut = $"Your cut  {tenant.AgreedShare}%";
            if (mall.IsReviewingLease(tenant))
            {
                int cut = mall.ProposedRenewalShare;
                int nextTicket = MallPricing.TicketCents(tenant.Shop.BaseTicketCents, cut);
                if (mall.CanNegotiateDispute(tenant))
                {
                    Panel(width, height, owner, $"Settle at a future cut of {cut}%",
                        $"Collect {MallPrototype.Money(tenant.SettlementDueCents)} in full  ·  Tomorrow's checkout {MallPrototype.Money(nextTicket)}",
                        "Q  Lower     R  Raise     E  Agree     X  Cancel",
                        $"Tenant accepts up to {mall.DisputeShareLimit(tenant)}% to settle today");
                }
                else
                {
                    Panel(width, height, owner, $"Next day's cut  {cut}%",
                        $"Checkout {MallPrototype.Money(nextTicket)}  ·  Tenant accepts up to {tenant.NegotiationLimit}%",
                        "Q  Lower     R  Raise     E  Confirm     X  Cancel");
                }
                return;
            }
            if (mall.CanCollect(tenant))
            {
                if (tenant.HasPaymentDispute)
                    Panel(width, height, owner, $"E  Accept {MallPrototype.Money(tenant.OfferedPaymentCents)} now",
                        $"{MallPrototype.Money(tenant.SettlementDueCents)} due  ·  {agreedCut}",
                        $"Q  Settle at {MallPricing.ComfortableShare}%     C  Negotiate cut");
                else
                    Panel(width, height, owner, $"E  Collect {MallPrototype.Money(tenant.SettlementDueCents)}",
                        $"Sales  {MallPrototype.Money(tenant.Shop.GrossCents)}  ·  {agreedCut}", "");
                return;
            }

            int place = mall.LinePosition(tenant);
            if (place > 0)
            {
                Panel(width, height, owner, place == 1 ? "Moving to the collection mat" : $"In line  /  #{place}",
                    $"{MallPrototype.Money(tenant.SettlementDueCents)} due  ·  {agreedCut}",
                    place == 1 ? "Wait for the owner to stop" : "Collect from the front of the line");
                return;
            }

            if (mall.TradingStrikeCount > 0 && tenant.Shop.OnStrike)
            {
                Panel(width, height, owner, "Shop on strike",
                    $"{agreedCut}  ·  {MallPrototype.Money(tenant.UnpaidCents)} held back",
                    tenant.AtDestination ? $"Q  Reopen at {MallPricing.ComfortableShare}%     X  End lease" : "Wait for the owner");
                return;
            }

            bool canEndLease = mall.CanEndLease(tenant);
            string endLease = mall.Phase == MallPrototype.DayPhase.Ready && tenant.UnpaidCents > 0 ?
                $"X  End lease and forfeit {MallPrototype.Money(tenant.UnpaidCents)}" : "X  End lease";
            if (mall.HasSecurityReport(tenant))
            {
                string incident = mall.GuardRespondingTo(tenant) ? "Guard responding" : "Shoplifting report";
                string controls = tenant.AtDestination ? "R  Close report" : "";
                if (mall.GuardAvailable && !mall.GuardRespondingTo(tenant))
                    controls += controls.Length == 0 ? "T  Dispatch guard" : "     T  Dispatch guard";
                if (mall.CanReviewLease(tenant))
                    controls += "     C  Review     V  Move";
                if (canEndLease)
                    controls += $"     {endLease}";
                Panel(width, height, owner, incident, $"{agreedCut}", controls);
                return;
            }

            var component = MallProgression.Component(tenant.Shop.Kind);
            if (mall.CanBuyComponent(tenant))
            {
                Panel(width, height, owner, PaidAction($"Buy {component.Name.ToLowerInvariant()}", component.PriceCents),
                    $"{agreedCut}",
                    mall.CanReviewLease(tenant) ? $"C  Review     V  Move     {endLease}" : endLease,
                    tenant.Shop.Kind == ShopKind.Apparel ? "Gives you more time to chain jumps" : "");
                return;
            }

            if (canEndLease)
            {
                string detail = component.Name != null && mall.Progression.OwnsComponent(tenant.Shop.Kind)
                    ? $"{component.Name} purchased"
                    : $"Checkout {MallPrototype.Money(tenant.CheckoutPriceCents)}";
                if (tenant.Shop.VisitorCount > 0)
                {
                    detail = $"{tenant.Shop.CompletedSales}/{tenant.Shop.VisitorCount} purchased";
                    if (tenant.Shop.PriceWalkouts > 0)
                        detail += $"  ·  {tenant.Shop.PriceWalkouts} price walkout{(tenant.Shop.PriceWalkouts == 1 ? "" : "s")}";
                }
                if (tenant.UnpaidCents > 0)
                    detail = $"{MallPrototype.Money(tenant.UnpaidCents)} overdue";
                string controls = endLease;
                if (mall.CanReviewLease(tenant))
                    controls += "     C  Review     V  Move";
                Panel(width, height, owner, agreedCut, detail, controls);
            }
            else
                Panel(width, height, owner, agreedCut, tenant.Template.Category, "");
        }

        private string PaidAction(string actionName, int priceCents)
        {
            string price = MallPrototype.Money(priceCents);
            return mall.CashCents >= priceCents ? $"E  {actionName}  ·  {price}" : $"Need {price}  ·  {actionName}";
        }

        private void Prompt(float width, float height, string text)
        {
            float panelWidth = InteractionWidth(width, 352f);
            float textWidth = panelWidth - 30f;
            float textHeight = MeasureLine(text, wrappedAction, textWidth, 26f);
            var rect = InteractionFrame(width, height, panelWidth, textHeight + 16f);
            Paint(rect, Ink);
            GUI.Label(new Rect(rect.x + 15f, rect.y + 8f, textWidth, textHeight), text, wrappedAction);
        }

        private string WatchBeamPrompt => mall.Watch.Equipped ? "F   Turn on watch beam" : "1   Equip flashlight watch";

        private string TraderTabs() => mall.Progression.MesmerizerBuilt
            ? "Q  Switchyard     R  Research     Y  Lanterns     U  Beacon"
            : "Q  Switchyard     Y  Lanterns     U  Beacon";

        private void DrawBeaconTrial(float width, float height)
        {
            string heading = $"DISPATCH BEACON  /  {MallPrototype.Money(MallPrototype.DispatchBeaconPriceCents)}";
            string action = mall.BeaconTrial switch
            {
                TraderTrial.Offered => mall.Progression.ReliefGuardHired ? "E  Accept the dispatch challenge" :
                    "Hire the security chief and relief guard",
                TraderTrial.Accepted => $"{mall.BeaconReportsCleared} of {MallPrototype.BeaconReportTarget} reports cleared by guards",
                TraderTrial.Completed => PaidAction("Buy dispatch beacon", MallPrototype.DispatchBeaconPriceCents),
                _ => "Dispatch beacon installed"
            };
            string detail = mall.BeaconTrial is TraderTrial.Offered or TraderTrial.Accepted
                ? $"Have your guards resolve {MallPrototype.BeaconReportTarget} actual security reports"
                : "H  Send available guards across the mall with the radio";
            Panel(width, height, heading, action, detail, TraderTabs());
        }

        private void DrawLanternTrial(float width, float height)
        {
            string heading = $"LANTERN RESONATOR  /  {MallPrototype.Money(MallPrototype.LanternResonatorPriceCents)}";
            string requirement = $"Operate {MallPrototype.LanternTrialShops} ateliers across {MallPrototype.LanternTrialSections} sections";
            string effect = "Call a costumed procession with the flashlight watch";
            string main;
            string detail;
            switch (mall.LanternTrial)
            {
                case TraderTrial.Offered:
                    main = "E  Accept the lantern trial";
                    detail = requirement;
                    break;
                case TraderTrial.Accepted:
                    var progress = mall.CountTrialShops(ShopKind.LanternAtelier);
                    main = $"{progress.Shops}/{MallPrototype.LanternTrialShops} ateliers  ·  {progress.Sections}/{MallPrototype.LanternTrialSections} sections";
                    detail = progress.Shops >= MallPrototype.LanternTrialShops && progress.Sections >= MallPrototype.LanternTrialSections
                        ? "Book a lantern show and turn on your flashlight watch" : requirement;
                    break;
                case TraderTrial.Running:
                    main = $"Tune the {mall.NextRelayName} courtyard relay";
                    detail = $"{mall.TunedRelays} of {MallCommunityCalendar.RelayCount} tuned  ·  Finish before closing";
                    break;
                case TraderTrial.Completed:
                    main = PaidAction("Buy Lantern Resonator", MallPrototype.LanternResonatorPriceCents);
                    detail = effect;
                    break;
                default:
                    main = "Lantern Resonator installed";
                    detail = effect;
                    break;
            }
            Panel(width, height, heading, main, detail, TraderTabs());
        }

        private void DrawPromotionPlanner(float width, float height)
        {
            if (mall.PromotionWingPickerOpen)
            {
                string selection = mall.PromotionWingCandidate is { } candidate ? mall.BlockId(candidate) : "Mall-wide";
                Panel(width, height, "PROMOTION AREA", selection, "Extra guests will visit a matching shop in this area",
                    "Q/R  Choose area     E  Apply     I  Back");
                return;
            }

            int line = mall.SelectedPromotionLine;
            string location = mall.PromotedWing is { } booked ? $" in {mall.BlockId(booked)}" : "";
            string status;
            if (mall.PromotionBooked)
                status = mall.HasPromotionSponsor(mall.PromotedLine, mall.PromotedWing)
                    ? $"{MallDemand.Labels[mall.PromotedLine]} booked{location} for day {mall.PromotionDay}"
                    : $"No shops remain{location} for the booked promotion";
            else
                status = mall.PromotionRunning ? $"{MallDemand.Labels[mall.PromotedLine]} is featured today{location}" :
                    !mall.HasPromotionSponsor(line, mall.SelectedPromotionWing) ? "Lease a matching shop before booking" :
                    mall.Phase != MallPrototype.DayPhase.Ready ? "Book a promotion after closing" :
                    PaidAction("Book for tomorrow", MallPrototype.PromotionPriceCents);
            string detail = $"Adds up to {MallDemand.PromotionBonus} demand points for one day";
            if (mall.SelectedPromotionWing is { } wing)
                detail += $"  ·  Extra guests visit {mall.BlockId(wing)}";
            string controls = "Q/R  Choose line     I  Area     Y  Back";
            if (mall.PromotionWingOption is { } option)
                controls += mall.SelectedPromotionWing == option ? "     T  Mall-wide" : $"     T  Quiet wing {mall.BlockId(option)}";
            Panel(width, height, "SHOP PROMOTIONS", MallDemand.Labels[line], detail, controls, status);
        }

        private void Panel(float width, float height, string heading, string main, string detail, string controls, string note = "")
        {
            float panelWidth = InteractionWidth(width, 410f);
            float textWidth = panelWidth - 32f;
            float headingHeight = MeasureLine(heading, controlsStyle, textWidth, 21f);
            float mainHeight = MeasureLine(main, wrappedAction, textWidth, 25f);
            float detailHeight = MeasureLine(detail, controlsStyle, textWidth, 22f);
            float noteHeight = MeasureLine(note, controlsStyle, textWidth, 22f);
            float controlsHeight = MeasureLine(controls, controlsStyle, textWidth, 23f);
            float panelHeight = 20f + headingHeight + mainHeight + detailHeight + noteHeight + controlsHeight;
            var rect = InteractionFrame(width, height, panelWidth, panelHeight);
            Paint(rect, Ink);
            Paint(new Rect(rect.x, rect.y, 4f, rect.height), Mint);
            float left = rect.x + 16f;
            float top = rect.y + 8f;
            if (OfferInView is { } offer)
            {
                DrawTier(new Rect(left, top, 62, headingHeight), offer);
                GUI.Label(new Rect(left + 70, top, textWidth - 70, headingHeight), offer.Template.ShopName, controlsStyle);
                top += headingHeight;
            }
            else Label(heading, controlsStyle, headingHeight);
            Label(main, wrappedAction, mainHeight);
            Label(detail, controlsStyle, detailHeight);
            Label(note, controlsStyle, noteHeight);
            Label(controls, controlsStyle, controlsHeight);

            void Label(string text, GUIStyle style, float lineHeight)
            {
                if (lineHeight <= 0f)
                    return;
                GUI.Label(new Rect(left, top, textWidth, lineHeight), text, style);
                top += lineHeight;
            }
        }

        private float InteractionRight(float width) => width - 24f - (mall.MapVisible ? MapPanelWidth(width) + 12f : 0f);

        private float InteractionWidth(float width, float preferred) => Mathf.Min(preferred, InteractionRight(width) - 24f);

        private Rect InteractionFrame(float width, float height, float panelWidth, float panelHeight)
        {
            float left = Mathf.Clamp((width - panelWidth) * 0.5f, 24f, InteractionRight(width) - panelWidth);
            float bottom = interactionBottom;
            if (openingGuideArea.width > 0f && left < openingGuideArea.xMax && left + panelWidth > openingGuideArea.xMin)
                bottom = Mathf.Min(bottom, openingGuideArea.yMin - 10f);
            return new Rect(left, Mathf.Min(height * 0.5f + 28f, bottom - panelHeight), panelWidth, panelHeight);
        }

        private float MeasureLine(string text, GUIStyle style, float width, float minimum)
        {
            if (string.IsNullOrEmpty(text))
                return 0f;
            measuringText.text = text;
            return Mathf.Max(minimum, style.CalcHeight(measuringText, width) + 3f);
        }

        private static GUIStyle Style(int size, FontStyle weight, Color color) => new(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = size,
            fontStyle = weight,
            padding = new RectOffset(),
            normal = { textColor = color },
            hover = { textColor = color },
            active = { textColor = color },
            focused = { textColor = color }
        };

        private static void Paint(Rect rect, Color color)
        {
            var oldColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = oldColor;
        }
    }
}


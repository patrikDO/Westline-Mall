using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using LivePhase = Westline.MallCheckpoint.LivePhase;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        // All timers are relative to the paused simulation, never wall clock or scene uptime.
        private static float TimeLeft(float deadline) => Mathf.Max(0f, deadline - Time.time);

        private MallCheckpoint.Lease CaptureLease(MallTenant tenant) => new()
        {
            TenantId = tenant.TenantId, BayAddress = tenant.Bay.Address,
            Share = tenant.AgreedShare, RayAgreement = tenant.RayAgreement,
            GrossCents = tenant.Shop.GrossCents, Visits = tenant.Shop.VisitorCount,
            Purchases = tenant.Shop.CompletedSales, PriceWalkouts = tenant.Shop.PriceWalkouts,
            UnpaidCents = tenant.UnpaidCents, HighCutDays = tenant.HighCutDays,
            OpenedWithMall = tenant.Shop.OpenedWithMall, OnStrike = tenant.Shop.OnStrike,
            PaymentDue = tenant.SettlementDueCents, Disputed = tenant.HasPaymentDispute,
            Deposit = depositQueue.Contains(tenant), InLine = LinePosition(tenant) > 0,
            QueuePosition = Collecting ? tenant.transform.position : default
        };

        private void CaptureSession(MallCheckpoint save)
        {
            SaveModels(save);
            SaveFreight(save);
            SaveVault(save);
            SaveBowl(save);
            SaveService(save);
            CaptureOutbreak(save);
            SaveBlockFill(save);
            save.Rebound = Rebound;
            save.BumperCharge = BumperCharge;
            save.PatchReady = PatchReady;
            save.PatchShieldSeconds = PatchShield ? Mathf.Min(PatchDuration, TimeLeft(patchUntil)) : 0;
            if (SafeActive)
            {
                save.SafePosition = SafePoint;
                save.SafeRemaining = Mathf.Min(SafeLifetime, TimeLeft(safeEnds));
            }
            var pending = new List<MallCheckpoint.Offer>();
            for (int i = 0; i < offers.Length; i++)
            {
                var t = offers[i];
                if (t == null) continue;
                pending.Add(new MallCheckpoint.Offer
                {
                    TenantId = t.TenantId, Place = i, Share = t.DraftShare, Bay = t.OfferBay?.Address,
                    RayAgreement = t.RayAgreement, Countered = t.Countered, Selected = t == applicant,
                    AtDesk = t.AtDestination
                });
            }
            save.Offers = pending.ToArray();
            save.Declined = tenants.Where(t => t.Shop == null && t.AvailableAt > Time.time)
                .Select(t => new MallCheckpoint.Cooldown { TenantId = t.TenantId, Seconds = TimeLeft(t.AvailableAt) }).ToArray();
            save.RecruitmentProgress = recruitmentProgress;
            save.RequestedBay = requestedBay?.Address;
            save.RequestedKind = (int)requestedOperator;
            save.Equipped = EquippedGadget is { } item ? (int)item + 1 : 0;
            save.MapPinned = MapVisible;
            save.BeamOn = watch.Lit;
            save.TeleportCell = TeleportCell;
            save.RaySeconds = TimeLeft(nextPulse);
            save.RayDuration = rechargeDuration;
            save.DashSeconds = TimeLeft(nextBlast);
            save.BlastDuration = blastDuration;
            save.Orbit=Orbit;
            SavePost(save);
            SaveReview(save);
            SaveMusic(save);
            SaveRally(save);
            SaveHound(save);
            save.LauncherCooldown=TimeLeft(nextFoam);
            save.GravityCooldown = Mathf.Min(StarCharge, TimeLeft(nextStar));
            if (starPulling)
            {
                save.GravityPosition = starRoot.position;
                save.GravityRemaining = Mathf.Clamp(starEnd - Time.time, .001f, StarPull);
            }
            if (FlyingFoam)
            {
                save.FoamPosition=projectile.position;
                save.FoamVelocity=foamVelocity;
                save.FoamBanked=banked;
                save.FoamRemaining=TimeLeft(foamExpires);
            }
            CaptureNight(save);
            CaptureToys(save);
            save.PlayerHealth = Health;
            save.StimSeconds = StimRemaining;
            save.StimCooldown = TimeLeft(nextStim);
            save.QuackCooldown = TimeLeft(nextQuack);
            save.TeleportSeconds = TimeLeft(nextTeleport);
            save.BlinkSeconds = TimeLeft(nextQuantumBlink);

            if (AtCheckpointBoundary && !Collecting) return;
            save.Live = new MallCheckpoint.LiveDay
            {
                Phase = Collecting ? LivePhase.Collecting : Phase == DayPhase.Trading ? LivePhase.Trading : LivePhase.Closing,
                SecondsLeft = TimeLeft(phaseEndsAt), UntilNextArrival = TimeLeft(nextArrival),
                ArrivalWindow = TimeLeft(lastArrivalAt), ArrivalSpacing = arrivalSpacing,
                UntilVending = TimeLeft(nextVendingSale), CutDue = CutDueCents,
                ArrivalsLeft = arrivalsLeft, Capacity = dailyVisitorCapacity, MaxVisits = maxVisitsPerCustomer,
                CustomerIndex = customerIndex, ArcadeGuests = arcadeVisitorsLeft, EventGuests = eventVisitorsLeft,
                PromotionGuests = promotionVisitorsLeft, PlayGuests = playCenterVisitorsLeft,
                NextPlayGuest = nextPlayCenterVisitor, ShuttleGuests = transitVisitorsLeft, NextShuttleGuest = nextTransitVisitor,
                ShuttleStops = scheduledTransitLobbies.Select(l => l.Cell).ToArray(),
                ShuttleCounts = scheduledTransitLobbies.Select(l => l.Arrivals).ToArray(),
                SentHome = sentVisitorsHome, LocalClubs = localRoleplayGroups, Procession = lanternProcession,
                LanternsEast = LanternsEast, TunedRelays = TunedRelays, MainDoorsOnly = mainDoorsOnlyToday,
                ReportedTheft = reportedTheftToday, HighPriceRefusals = highPriceRefusalsToday,
                TheftScheduled = !reportedTheftToday && float.IsFinite(attemptAt),
                UntilTheft = float.IsFinite(attemptAt) ? TimeLeft(attemptAt) : 0f,
                ThiefHealth = ActiveThief?.Enemy.Health ?? 0,
                NextSample = TimeLeft(nextSample), NextRage = TimeLeft(nextRage), NextMutant = TimeLeft(nextMutant),
                Hostiles = hostiles.Where(e => e != null && e.Kind != HostileKind.Model && e.Kind != HostileKind.Vault && !e.Carrier && !e.IsVisitor && !e.Out && e.Remaining > 0)
                    .Select(e => new MallCheckpoint.Hostile { Position = e.transform.position, Health = e.Health,
                        Mutant = e.Kind == HostileKind.Mutant, Remaining = e.Remaining, Bowled = bowled.Contains(e) }).ToArray(),
                ThiefTarget = ActiveThief?.Target.TenantId,
                ThiefStage = (int)(ActiveThief?.State ?? MallThief.Stage.Entering),
                GrabSeconds = ActiveThief?.Remaining ?? 0,
                ThiefPosition = ActiveThief?.Position ?? default,
                TheftShelf = ActiveThief?.Shelf ?? default,
                ClerkReviews = ClerkReviewsToday, VerifiedBay = LastVerifiedBay,
                AuditId = AuditTarget?.TenantId, ClerkReview = ClerkReviewing,
                AuditSeconds = TimeLeft(auditEndsAt), CollectionSeconds = TimeLeft(nextAutomaticCollection),
                Traffic = CaptureTraffic(), BusyBay = busyBay,
                QueueTenants = queueWalkoutsByTenant.Keys.ToArray(), QueueWalkouts = queueWalkoutsByTenant.Values.ToArray(),
                OpeningWings = openingShopsByWing.Keys.ToArray(), OpeningCounts = openingShopsByWing.Values.ToArray(),
                Wings = wingFiguresToday.Values.ToArray(), BilledBays = baysUsedToday.Select(b => b.Address).ToArray(),
                Shoppers = Phase == DayPhase.Trading ? visitors.Where(v => v != null).Select(v => v.CaptureVisit())
                    .Where(v => v != null).ToArray() : Array.Empty<MallCheckpoint.Shopper>(),
                EndedLeases = finalPayouts.ConvertAll(CaptureLease).ToArray(),
                PendingPayments = settlementQueue.Where(t => !t.PaidToday).Select(t => t.TenantId).ToArray(),
                Bill = closingBill.GetValueOrDefault()
            };
        }

        private void RestoreSession(MallCheckpoint save)
        {
            if (save.Version < MallCheckpoint.LiveSaveVersion) return;
            RestoreToys(save);
            LoadReview(save);
            if (save.Live != null && save.Live.Phase != LivePhase.None)
                RestoreLiveDay(save);

            recruitmentProgress = save.RecruitmentProgress;
            foreach (var wait in save.Declined)
                tenants.Find(t => t.TenantId == wait.TenantId)?.RestoreCooldown(wait.Seconds);
            foreach (var offer in save.Offers)
            {
                var tenant = tenants.Find(t => t.TenantId == offer.TenantId);
                var desk = office.OfferSpot(offer.Place);
                if (!tenant.PresentOffer(offer.AtDesk ? desk : layout.LeasingEntrance, desk, offer.Share)) continue;
                var bay = slots.Find(b => b.Address == offer.Bay && !b.IsOccupied && b.Allows(tenant.Template.Kind));
                tenant.RestoreOffer(offer, bay);
                offers[offer.Place] = tenant;
                if (offer.Selected || applicant == null) FocusOffer(tenant);
            }
            requestedOperator = (ShopKind)save.RequestedKind;
            requestedBay = slots.Find(b => b.Address == save.RequestedBay && !b.IsOccupied && b.Allows(requestedOperator));

            MapVisible = save.MapPinned && progression.MinimapBuilt;
            if (layout.HasSection(save.TeleportCell)) TeleportCell = save.TeleportCell;
            nextPulse = Time.time + save.RaySeconds;
            rechargeDuration = save.RayDuration;
            pulseResult = "Charging";
            nextBlast = Time.time + save.DashSeconds;
            blastDuration = save.BlastDuration > 0f ? save.BlastDuration : BlastCooldown;
            Health = save.PlayerHealth == 0 ? 100 : save.PlayerHealth;
            player.StimUntil = Time.time + save.StimSeconds;
            nextStim = Time.time + save.StimCooldown;
            nextQuack = Time.time + Mathf.Clamp(save.QuackCooldown, 0, DuckRecharge);
            nextTeleport = Time.time + save.TeleportSeconds;
            nextQuantumBlink = Time.time + save.BlinkSeconds;
            RestoreOrbit(save);
            LoadPost(save);
            CheckRestoredReview();
            if (float.IsFinite(save.LauncherCooldown))
                nextFoam=Time.time+Mathf.Clamp(save.LauncherCooldown,0,FoamCooldown);
            if (progression.HasPrototype(PrototypeRecipe.StarLauncher) &&
                save.FoamRemaining is >0 and <=FoamFlight && float.IsFinite(save.FoamPosition.sqrMagnitude) &&
                save.FoamVelocity.sqrMagnitude is >1 and <1800)
                BeginFoam(save.FoamPosition,save.FoamVelocity,save.FoamRemaining,save.FoamBanked);
            RestoreModels(save);
            RestoreService(save);
            RestoreOutbreak(save);
            RestoreVault(save);
            RestoreBlockFill(save);
            Rebound = save.Rebound;
            BumperCharge = save.BumperCharge;
            RestorePatch(save);
            if (save.SafeRemaining > 0) ShowSafe(save.SafePosition, save.SafeRemaining);
            nextStar = Time.time + save.GravityCooldown;
            if (save.GravityRemaining > 0) BeginStar(save.GravityPosition, save.GravityRemaining);
            RestoreNight(save);
            RestoreFreight(save);
            RestoreBowl(save);
            if (save.Equipped > 0) EquipGadget((PrototypeRecipe)(save.Equipped - 1));
            LoadMusic(save);
            LoadRally(save);
            LoadHound(save);
            if (watch.Equipped && save.BeamOn!=watch.Lit) watch.ToggleBeam();
        }

        private void RestoreLiveDay(MallCheckpoint save)
        {
            var day = save.Live;
            Phase = day.Phase switch
            {
                LivePhase.Trading => DayPhase.Trading,
                LivePhase.Closing => DayPhase.Closing,
                _ => DayPhase.Ready
            };
            phaseEndsAt = Time.time + day.SecondsLeft;
            sendVisitorsHomeAt = phaseEndsAt - 7f;
            sentVisitorsHome = day.SentHome;
            nextArrival = Time.time + day.UntilNextArrival;
            lastArrivalAt = Time.time + day.ArrivalWindow;
            arrivalSpacing = day.ArrivalSpacing;
            nextVendingSale = Time.time + day.UntilVending;
            CutDueCents = day.CutDue;
            arrivalsLeft = day.ArrivalsLeft;
            dailyVisitorCapacity = day.Capacity;
            maxVisitsPerCustomer = day.MaxVisits;
            customerIndex = day.CustomerIndex;
            arcadeVisitorsLeft = day.ArcadeGuests;
            eventVisitorsLeft = day.EventGuests;
            promotionVisitorsLeft = day.PromotionGuests;
            localRoleplayGroups = day.LocalClubs;
            lanternProcession = day.Procession;
            LanternsEast = day.LanternsEast;
            TunedRelays = day.TunedRelays;
            mainDoorsOnlyToday = day.MainDoorsOnly;
            reportedTheftToday = day.ReportedTheft;
            highPriceRefusalsToday = day.HighPriceRefusals;
            ClerkReviewsToday = day.ClerkReviews;
            LastVerifiedBay = string.IsNullOrEmpty(day.VerifiedBay) ? null : day.VerifiedBay;
            RestoreLiveFigures(day);

            for (int i = 0; i < leases.Count; i++)
            {
                var tenant = leases[i];
                tenant.Shop.OpenedWithMall = save.Leases[i].OpenedWithMall;
                if (save.Leases[i].OnStrike)
                {
                    tenant.Shop.CloseForStrike();
                    strikingTenants.Add(tenant);
                }
                else if (Phase == DayPhase.Trading)
                {
                    tenant.Shop.SetOpen(true);
                    occupiedRetailCells.Add(layout.CellAt(tenant.Bay.ShopOrigin.position));
                }
                if (Phase != DayPhase.Ready) tenant.RestorePendingPayment(0, false);
            }

            // A cancelled lease may still owe its final cut even if the bay was re-let.
            foreach (var ended in day.EndedLeases)
            {
                var tenant = tenants.Find(t => t.TenantId == ended.TenantId);
                var bay = slots.Find(b => b.Address == ended.BayAddress);
                var shop = CreateShop(tenant, bay);
                shop.RestoreClosedSales(ended.GrossCents, ended.Visits, ended.Purchases, ended.PriceWalkouts);
                shop.gameObject.SetActive(false);
                tenant.RestoreSettledLease(shop, bay, ended.Share, ended.UnpaidCents, ended.HighCutDays,
                    layout.LeasingEntrance.position, ended.RayAgreement);
                tenant.RestorePendingPayment(0, false);
                tenant.WaitForSettlement(layout.LeasingEntrance);
                finalPayouts.Add(tenant);
            }

            UpdatePromotionDemand();
            if (day.Phase == LivePhase.Collecting)
            {
                // The bill and each envelope were already calculated. Never re-run close or charge paid owners twice.
                closingBill = day.Bill;
                var records = save.Leases.Concat(day.EndedLeases).ToDictionary(l => l.TenantId);
                foreach (string id in day.PendingPayments)
                {
                    var t = tenants.Find(candidate => candidate.TenantId == id);
                    var record = records[id];
                    t.RestorePendingPayment(record.PaymentDue, record.Disputed);
                    if (record.InLine) t.RestoreQueuePosition(record.QueuePosition);
                    if (id == day.AuditId && record.Disputed)
                    {
                        AuditTarget = t;
                        ClerkReviewing = day.ClerkReview;
                        auditEndsAt = Time.time + day.AuditSeconds;
                    }
                    settlementQueue.Add(t);
                    if (record.Deposit) depositQueue.Enqueue(t);
                    else officeSettlementQueue.Add(t);
                }
                RemainingPayouts = settlementQueue.Count;
                StartCollectionLine();
                nextAutomaticCollection = Time.time + day.CollectionSeconds;
                return;
            }

            layout.SetPublicDoorsOpen(true);
            if (Phase != DayPhase.Trading) return;
            nextSample = Time.time + day.NextSample;
            nextRage = Time.time + day.NextRage;
            nextMutant = Time.time + day.NextMutant;
            if (day.Hostiles != null)
                foreach (var saved in day.Hostiles)
                {
                    var e = MallEnemy.Spawn(layout, art, saved.Position,
                        saved.Mutant ? HostileKind.Mutant : HostileKind.Angry, saved.Health, saved.Remaining);
                    if (e != null)
                    {
                        if (saved.Bowled) bowled.Add(e);
                        hostiles.Add(e);
                    }
                }
            attemptAt = day.TheftScheduled && Day > 1 ? Time.time + day.UntilTheft : float.PositiveInfinity;
            if (!string.IsNullOrEmpty(day.ThiefTarget))
            {
                var target = leases.Find(t => t.TenantId == day.ThiefTarget);
                if (target != null && !target.Shop.OnStrike)
                {
                    thief = new MallThief(layout, art, target, day.ThiefPosition,
                        (MallThief.Stage)day.ThiefStage, day.GrabSeconds, day.TheftShelf, day.ThiefHealth);
                    if (!thief.Active) RemoveThief();
                    else ShowIncident(thief.Alarm ? "Theft in progress" : "Suspect", target);
                }
            }
            if (AnyTraderTrialRunning) DeployTrialRobots();
            foreach (var cell in expansions)
                if (playCenters.TryGetValue(cell, out var center)) scheduledPlayCenters.Add(center);
            playCenterVisitorsLeft = day.PlayGuests;
            nextPlayCenterVisitor = day.NextPlayGuest;
            for (int i = 0; i < day.ShuttleStops.Length; i++)
            {
                var lobby = transitLobbies[day.ShuttleStops[i]];
                scheduledTransitLobbies.Add(lobby);
                lobby.RestoreArrivals(day.ShuttleCounts[i]);
            }
            transitVisitorsLeft = day.ShuttleGuests;
            nextTransitVisitor = day.NextShuttleGuest;
            var shops = leases.ToDictionary(t => t.TenantId, t => t.Shop);
            foreach (var visit in day.Shoppers)
            {
                if (!NavMesh.SamplePosition(visit.Position, out var floor, 1.5f, NavMesh.AllAreas)) continue;
                var shopper = TakeVisitor(floor.position, Quaternion.identity);
                int index = visit.OutfitIndex;
                int outfit = index + index / 3 + index / 9;
                MallPlayCenter park=null;
                if (visit.FamilyVisit is >0 and <=28 && !visit.HasSeat && visit.RageHealth==0 &&
                    visit.Stops.Length>0 && !visit.InsideShop)
                    playCenters.TryGetValue(visit.ParkCell,out park);
                int visitor=park==null ? 0 : visit.FamilyVisit-1;
                if (shopper.BeginVisit(this, Array.ConvertAll(visit.Stops, id => shops[id]), index,
                    visit.FanTicket > 0 ? PocketFigures.PaintFor(art,FeaturedToy) : art.Jackets[outfit % art.Jackets.Length], art.Skin[(index + index / 7) % art.Skin.Length],
                    park?.ViewingPosition(visitor), appearance: outfit, playCenterDisplay: park?.DisplayFor(visitor),
                    deferRoute: visit.HasSeat || visit.RageHealth > 0,
                    fanTicket: visit.FanTicket))
                {
                    if (park!=null) shopper.FamilyStop(art,outfit,visitor,visit.RideSeconds);
                    RestoreReader(shopper,visit);
                    shopper.RestoreVisit(visit, shops);
                    if (visit.RageHealth > 0)
                    {
                        shopper.StartRage();
                        hostiles.Add(MallEnemy.Bind(shopper.Body, HostileKind.Angry, layout, shopper,
                            visit.RageHealth, visit.RageSeconds));
                    }
                    visitors.Add(shopper);
                }
                else
                {
                    shopper.Depart();
                    visitorPool.Push(shopper);
                }
            }
        }

        private void RestoreLiveFigures(MallCheckpoint.LiveDay day)
        {
            var traffic = day.Traffic;
            dailyArrivals = traffic.Arrivals;
            plannedArrivalsToday = traffic.PlannedArrivals;
            visitsToday = traffic.Visits;
            purchasesToday = traffic.Purchases;
            peakVisitorsToday = traffic.PeakVisitors;
            queueWalkoutsToday = traffic.QueueWalkouts;
            openingVisitorsToday = traffic.OpeningVisitors;
            priceRefusalsToday = traffic.PriceRefusals;
            priceComparisonsToday = traffic.PriceComparisons;
            recoveredPurchasesToday = traffic.RecoveredPurchases;
            if (!string.IsNullOrEmpty(day.BusyBay?.TenantId)) busyBay = day.BusyBay;
            for (int i = 0; i < day.QueueTenants.Length; i++)
                queueWalkoutsByTenant[day.QueueTenants[i]] = day.QueueWalkouts[i];
            for (int i = 0; i < day.OpeningWings.Length; i++)
                openingShopsByWing[day.OpeningWings[i]] = day.OpeningCounts[i];
            foreach (var wing in day.Wings) wingFiguresToday.Add(wing.Cell, wing);
            foreach (var address in day.BilledBays) baysUsedToday.Add(slots.Find(b => b.Address == address));
        }

        private static bool ValidTimer(float value) => float.IsFinite(value) && value >= 0f;

        private static bool ValidSession(MallCheckpoint save, HashSet<string> leased, HashSet<Vector2Int> cells, int lastDay)
        {
            if (save.Offers == null || save.Offers.Length > MallOffice.OfferCapacity || save.Declined == null ||
                save.Declined.Any(d => string.IsNullOrEmpty(d.TenantId) || !ValidTimer(d.Seconds)) ||
                !ValidTimer(save.RecruitmentProgress) || save.RecruitmentProgress > 1f ||
                !ValidTimer(save.RaySeconds) || !ValidTimer(save.RayDuration) || save.RayDuration == 0f ||
                save.PlayerHealth is < 0 or > 100 || !ValidTimer(save.StimSeconds) || !ValidTimer(save.StimCooldown) ||
                !ValidPatch(save) || !ValidFreight(save) || !ValidBowl(save) ||
                !ValidTimer(save.BumperCharge) || save.BumperCharge > 1f ||
                save.BumperCharge > 0 && (!save.Progression.ScooterBuilt || save.ProtectedBlocks is not { Length: >= BumperBlocks }) ||
                !ValidTimer(save.SafeRemaining) || save.SafeRemaining > SafeLifetime ||
                (save.Rebound || save.SafeRemaining > 0) && save.ProtectedBlocks is not { Length: >= 2 } ||
                save.SafeRemaining > 0 && (save.Live?.Phase != LivePhase.Trading || !save.Live.ReportedTheft ||
                    !string.IsNullOrEmpty(save.Live.ThiefTarget) || !float.IsFinite(save.SafePosition.sqrMagnitude) ||
                    save.SafePosition.sqrMagnitude > 1e8f) ||
                !ValidTimer(save.GravityCooldown) || save.GravityCooldown > StarCharge ||
                !ValidTimer(save.GravityRemaining) || save.GravityRemaining > StarPull ||
                save.GravityCooldown > 0 && save.Progression.Tickets < OrbitRound.Gravity ||
                save.GravityRemaining > 0 && (save.GravityCooldown < save.GravityRemaining ||
                    !float.IsFinite(save.GravityPosition.sqrMagnitude) || save.GravityPosition.sqrMagnitude > 1e8f) ||
                !ValidTimer(save.QuackCooldown) || !ValidTimer(save.FanDelay) ||
                save.FeaturedToy is < 0 or > PocketFigures.Count || save.FanSales is < 0 or > ToyGoal ||
                save.FansDue is < 0 or > ToyGuests || save.FansDue > 0 && save.FeaturedToy == 0 ||
                !ValidTimer(save.BlastDuration) || !ValidTimer(save.DashSeconds) || !ValidTimer(save.TeleportSeconds) || !ValidTimer(save.BlinkSeconds) ||
                !string.IsNullOrEmpty(save.RequestedBay) && !Enum.IsDefined(typeof(ShopKind), save.RequestedKind))
                return false;
            var occupied = new HashSet<string>(leased);
            var places = new HashSet<int>();
            foreach (var offer in save.Offers)
                if (offer == null || string.IsNullOrEmpty(offer.TenantId) || !occupied.Add(offer.TenantId) ||
                    offer.Place < 0 || offer.Place >= MallOffice.OfferCapacity || !places.Add(offer.Place) ||
                    offer.Share < MinShare || offer.Share > MaxNegotiatedShare ||
                    offer.RayAgreement && !save.Progression.MesmerizerBuilt) return false;

            var d = save.Live;
            if (d == null || d.Phase == LivePhase.None) return true;
            if (save.WaitingForLease || save.Foreclosed || lastDay >= save.Day ||
                !Enum.IsDefined(typeof(LivePhase), d.Phase) || !ValidTimer(d.SecondsLeft) ||
                d.Hostiles != null && (d.Hostiles.Length > 8 || d.Hostiles.Any(e => e == null ||
                    !float.IsFinite(e.Position.sqrMagnitude) || !ValidTimer(e.Remaining) || e.Health is < 1 or > 150)) ||
                !ValidTimer(d.NextSample) || !ValidTimer(d.NextRage) || !ValidTimer(d.NextMutant) ||
                !ValidTimer(d.UntilTheft) || !ValidTimer(d.GrabSeconds) ||
                !string.IsNullOrEmpty(d.ThiefTarget) && (!d.ReportedTheft || !leased.Contains(d.ThiefTarget) ||
                    d.ThiefStage is < 0 or > (int)MallThief.Stage.Fleeing ||
                    !float.IsFinite(d.ThiefPosition.sqrMagnitude) || !float.IsFinite(d.TheftShelf.sqrMagnitude)) ||
                !ValidTimer(d.UntilNextArrival) || !ValidTimer(d.ArrivalWindow) ||
                !ValidTimer(d.ArrivalSpacing) || !ValidTimer(d.UntilVending) ||
                d.MaxVisits is < 1 or > 3 || d.Capacity < 1 || d.CustomerIndex < 0 || d.ArrivalsLeft < 0 ||
                d.CutDue < 0 || !d.Traffic.IsValid || d.EndedLeases == null || d.PendingPayments == null ||
                d.TunedRelays < 0 || d.TunedRelays > MallCommunityCalendar.RelayCount ||
                d.NextPlayGuest < 0 || d.NextShuttleGuest < 0 ||
                d.PlayGuests > 0 && (save.PlayCenterCells == null || save.PlayCenterCells.Length == 0) ||
                d.ShuttleStops == null || d.ShuttleCounts == null || d.ShuttleStops.Length != d.ShuttleCounts.Length ||
                d.ShuttleStops.Any(cell => save.TransitCells == null || !save.TransitCells.Contains(cell)) ||
                d.ShuttleCounts.Any(n => n < 0 || n > 15) ||
                d.BilledBays == null || d.BilledBays.Distinct().Count() != d.BilledBays.Length ||
                d.QueueTenants == null || d.QueueWalkouts == null || d.QueueTenants.Length != d.QueueWalkouts.Length ||
                d.QueueTenants.Any(string.IsNullOrEmpty) || d.OpeningWings == null || d.OpeningCounts == null ||
                d.OpeningWings.Length != d.OpeningCounts.Length || d.Wings == null || d.Shoppers == null)
                return false;

            var wings = new HashSet<Vector2Int>();
            long visits = 0, purchases = 0, sales = 0;
            foreach (var wing in d.Wings)
            {
                if (wing == null || !cells.Contains(wing.Cell) || !wings.Add(wing.Cell) ||
                    wing.Visits < wing.Purchases || wing.Purchases < 0 || wing.SalesCents < 0 ||
                    wing.EarnedCutCents < 0 || wing.EarnedCutCents > wing.SalesCents ||
                    wing.Bays != 0 || wing.BayCostCents != 0) return false;
                visits += wing.Visits;
                purchases += wing.Purchases;
                sales += wing.SalesCents;
            }
            if (visits != d.Traffic.Visits || purchases != d.Traffic.Purchases || sales != save.GrossCents)
                return false;
            foreach (var v in d.Shoppers)
                if (v == null || v.Stops == null || v.Purchased == null ||
                    v.Stops.Length == 0 && !v.HasSeat && v.RageHealth == 0 ||
                    v.FanTicket is < 0 or > ToyGuests || v.FanTicket > 0 && save.FeaturedToy == 0 ||
                    !ValidTimer(v.RestSeconds) || !ValidTimer(v.HappySeconds) || !ValidTimer(v.RageSeconds) ||
                    v.RageHealth is < 0 or > 65 || v.RageHealth > 0 && (v.HasSeat || v.RageSeconds <= 0) ||
                    v.Seated && !v.HasSeat || v.HasSeat && (!float.IsFinite(v.SeatPoint.sqrMagnitude) ||
                        !Enum.IsDefined(typeof(ShopKind), v.OrderKind)) ||
                    v.Stops.Any(id => !leased.Contains(id)) || v.Purchased.Any(id => !leased.Contains(id)) ||
                    !float.IsFinite(v.Position.sqrMagnitude) || v.Budget < 0 || v.OutfitIndex < 0 || v.OutfitIndex > int.MaxValue / 2)
                    return false;
            foreach (var l in d.EndedLeases)
                if (l == null || string.IsNullOrEmpty(l.TenantId) || !occupied.Add(l.TenantId) ||
                    string.IsNullOrEmpty(l.BayAddress) || l.Share < MinShare || l.Share > MaxNegotiatedShare ||
                    l.GrossCents < 0 || l.UnpaidCents < 0 || l.HighCutDays < 0 || l.HighCutDays > MallTenant.DaysBeforeDispute ||
                    l.RayAgreement && !save.Progression.MesmerizerBuilt) return false;

            if (d.Phase != LivePhase.Collecting) return d.PendingPayments.Length == 0;
            if (d.PendingPayments.Length == 0 || !d.Bill.Matches(d.Bill.TotalCents) ||
                !ValidTimer(d.CollectionSeconds) || !ValidTimer(d.AuditSeconds)) return false;
            var records = save.Leases.Concat(d.EndedLeases).ToDictionary(l => l.TenantId);
            var unpaid = new HashSet<string>();
            long due = 0;
            foreach (var id in d.PendingPayments)
            {
                if (string.IsNullOrEmpty(id) || !unpaid.Add(id) || !records.TryGetValue(id, out var l) ||
                    l.InLine && !float.IsFinite(l.QueuePosition.sqrMagnitude) ||
                    l.PaymentDue < 0 || l.Deposit && (l.Disputed || !save.Progression.DirectDepositsEnabled)) return false;
                due += l.PaymentDue;
            }
            return due == d.CutDue && d.EndedLeases.All(l => unpaid.Contains(l.TenantId));
        }

        // Check the rebuilt layout before committing to this candidate, while backup recovery is still possible.
        private bool SessionReferencesExist(MallCheckpoint save)
        {
            if (save.Version < MallCheckpoint.LiveSaveVersion) return true;
            foreach (var offer in save.Offers)
                if (!tenants.Exists(t => t.TenantId == offer.TenantId)) return false;
            var day = save.Live;
            if (day == null || day.Phase == LivePhase.None) return true;
            foreach (var address in day.BilledBays)
                if (!slots.Exists(b => b.Address == address)) return false;
            foreach (var ended in day.EndedLeases)
            {
                var tenant = tenants.Find(t => t.TenantId == ended.TenantId);
                if (tenant == null || !ended.RayAgreement && ended.Share > tenant.MaxShare ||
                    !slots.Exists(b => b.Address == ended.BayAddress && b.Allows(tenant.Template.Kind))) return false;
            }
            return true;
        }
    }
}

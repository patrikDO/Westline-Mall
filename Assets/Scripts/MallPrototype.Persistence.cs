using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private readonly List<Vector2Int> expansions = new();
        private readonly HashSet<Vector2Int> foodCourts = new();
        private readonly HashSet<Vector2Int> anchorCells = new();
        private MallCheckpointStore checkpointStore;

        internal static string CheckpointDirectory
        {
            get
            {
                string directory = Environment.GetEnvironmentVariable("WESTLINE_MALL_SAVE_DIRECTORY");
                if (string.IsNullOrWhiteSpace(directory))
                    return Application.persistentDataPath;

                try
                {
                    if (Path.IsPathFullyQualified(directory))
                        return Path.GetFullPath(directory);
                }
                catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
                {
                    Debug.LogWarning("The custom mall save directory is invalid. Using the standard directory.");
                    return Application.persistentDataPath;
                }
                Debug.LogWarning("The custom mall save directory must be an absolute path. Using the standard directory.");
                return Application.persistentDataPath;
            }
        }

        internal string CheckpointStatus { get; private set; }
        internal bool HasCheckpoint { get; private set; }
        internal bool CheckpointConflict => checkpointStore.ConflictingCheckpoint;
        internal bool CheckpointNeedsUpdate => checkpointStore.RequiresNewerVersion;
        internal bool IsFoodCourt(Vector2Int cell) => foodCourts.Contains(cell);
        internal bool IsAnchorCell(Vector2Int cell) => anchorCells.Contains(cell);
        internal bool IsPlayCenter(Vector2Int cell) => playCenters.ContainsKey(cell);
        internal bool IsExpoHall(Vector2Int cell) => expoHalls.ContainsKey(cell);

        internal IReadOnlyList<MallArchive> ListMallArchives() => checkpointStore.ListArchives(IsValidCheckpoint);

        internal bool RestoreArchivedMall(string id)
        {
            if (!CanReloadMall)
                return false;

            foreach (var (checkpoint, _) in checkpointStore.ReadArchive(id))
            {
                if (!IsValidCheckpoint(checkpoint))
                    continue;
                if (!ArchiveCheckpoint(checkpoint))
                    return false;
                ReloadMallScene();
                return true;
            }
            return false;
        }

        private bool WriteNewMallCheckpoint(MallCheckpointStore newSlot = null)
        {
            var starterMarket = new MallDemand();
            var empty = new MallCheckpoint
            {
                Version = MallCheckpoint.VersionWithoutPlayCenters,
                Day = 1,
                WaitingForLease = true,
                CashCents = startingCashCents,
                Reputation = DefaultReputation,
                SecurityReports = Array.Empty<string>(),
                AdvertisedShare = 25,
                MarketSeed = starterMarket.Seed,
                Demand = new List<int>(starterMarket.Scores).ToArray(),
                Expansions = Array.Empty<Vector2Int>(),
                FoodCourts = Array.Empty<Vector2Int>(),
                AnchorCells = Array.Empty<Vector2Int>(),
                PlayCenterCells = Array.Empty<Vector2Int>(),
                ExpoHallCells = Array.Empty<Vector2Int>(),
                TransitCells = Array.Empty<Vector2Int>(),
                Leases = Array.Empty<MallCheckpoint.Lease>(),
                RecentDays = Array.Empty<MallDayResult>(),
                Progression = new MallProgression().Capture()
            };
            return newSlot == null ? ArchiveCheckpoint(empty) : newSlot.CreateSlot(empty);
        }

        private bool ArchiveCheckpoint(MallCheckpoint checkpoint)
        {
            bool saved = checkpointStore.ArchiveAndWrite(checkpoint);
            if (CheckpointConflict)
            {
                HasCheckpoint = true;
                CheckpointStatus = "Load the newer save";
            }
            return saved;
        }

        private bool AtCheckpointBoundary => Phase is DayPhase.WaitingForLease or DayPhase.Ready or DayPhase.Foreclosed;

        private bool SavePlanningCheckpoint() => !resolvingWave && AtCheckpointBoundary && !Collecting && WriteGame();

        internal bool CanSaveGame => IsPaused && !TitleOpen && !reloadingScene && !CheckpointNeedsUpdate &&
            !CheckpointConflict && Phase != DayPhase.Unavailable;

        internal bool SaveGame()
        {
            if (!CanSaveGame || !WriteGame()) return false;
            CheckpointStatus = $"Game saved  ·  Day {Day}  ·  {Money(CashCents)}";
            return true;
        }

        private bool WriteGame(MallCheckpointStore copyTo = null)
        {
            var checkpoint = new MallCheckpoint
            {
                Version = MallCheckpoint.CurrentVersion,
                CourtyardCell = CourtyardCell.GetValueOrDefault(),
                Day = Day,
                WaitingForLease = Phase == DayPhase.WaitingForLease,
                Foreclosed = Phase == DayPhase.Foreclosed,
                CashCents = CashCents,
                GrossCents = GrossCents,
                CollectedCents = CollectedCents,
                AccountantCollectedCents = AccountantCollectedCents,
                LastOperatingBillCents = lastOperatingBillCents,
                ArrearsCents = ArrearsCents,
                DaysInArrears = DaysInArrears,
                Reputation = Reputation,
                SecurityReports = securityReports.ConvertAll(tenant => tenant.TenantId).ToArray(),
                Alpha = guard?.Capture(), Bravo = reliefGuard?.Capture(),
                Responder = radioGuard != null && (radioGuard.Pursuing || radioGuard.Responding || radioGuard.Assignment != null)
                    ? radioGuard.Capture((int)radioIssue) : null,
                AutomaticGuardDispatch = AutomaticGuardDispatch,
                MainDoorsOnly = MainDoorsOnly,
                LastDemoFaultDay = lastDemoFaultDay,
                HotCells = HotCells,
                RoboticsReportTenantId = RoboticsFault?.TenantId,
                RoboticsTrial = RoboticsTrial,
                ResearchTrial = ResearchTrial,
                LanternTrial = LanternTrial,
                BeaconTrial = BeaconTrial,
                BeaconReportsCleared = BeaconReportsCleared,
                TrialFaultTenantIds = trialFaults.ConvertAll(tenant => tenant.TenantId).ToArray(),
                CommunityBooking = CommunityBooking,
                CommunityEventDay = CommunityEventDay,
                ExpoEventCell = ExpoEventCell,
                KioskPadBuilt = KioskPadBuilt,
                RetailKiosks = retailKiosks.ConvertAll(p => p.Cell).ToArray(),
                KioskNumbers = retailKiosks.ConvertAll(p => p.Number).ToArray(),
                VendingCents = VendingCents,
                DrinkSecondsLeft = DrinkRemaining,
                LunchStamps = lunchStamps,
                LastLunchDay = lastLunchDay,
                LunchDish = (int)ActiveLunch,
                LunchSeconds = LunchRemaining,
                PizzaFans = ActiveLunch == Lunch.Pizza ? PizzaFans : 0,
                AdvertisedShare = AdvertisedShare,
                NextTenantIndex = nextTenantIndex,
                NextApplicantId = tenants[nextTenantIndex].TenantId,
                LeasingMode = LeasingMode,
                RecruitmentFocusCode = RecruitmentFocus is { } focus ? (int)focus + 1 : 0,
                RecruitmentPaused = RecruitmentPaused,
                ExtendedHours = ExtendedHours,
                PromotionLineCode = PromotedLine + 1,
                PromotionDay = PromotionDay,
                HasPromotionWing = PromotedWing.HasValue,
                PromotionWing = PromotedWing.GetValueOrDefault(),
                MarketSeed = demand.Seed,
                Demand = new List<int>(demand.Scores).ToArray(),
                Expansions = expansions.ToArray(),
                FoodCourts = new List<Vector2Int>(foodCourts).ToArray(),
                AnchorCells = new List<Vector2Int>(anchorCells).ToArray(),
                PlayCenterCells = new List<Vector2Int>(playCenters.Keys).ToArray(),
                ExpoHallCells = new List<Vector2Int>(expoHalls.Keys).ToArray(),
                TransitCells = new List<Vector2Int>(transitLobbies.Keys).ToArray(),
                Leases = leases.ConvertAll(CaptureLease).ToArray(),
                RecentDays = recentDays.ToArray(),
                Progression = progression.Capture()
            };
            RecordPlayerPose(checkpoint);
            CaptureSession(checkpoint);
            if (!IsValidCheckpoint(checkpoint))
            {
                CheckpointStatus = "Save failed · Previous save kept";
                Debug.LogWarning("Mall save failed validation. Kept the previous save.");
                return false;
            }
            if (copyTo != null) return copyTo.CreateSlot(checkpoint);
            bool saved = checkpointStore.Write(checkpoint);
            HasCheckpoint |= saved || CheckpointConflict;
            CheckpointStatus = saved ? "Mall checkpoint saved" : CheckpointConflict ? "Load the newer save" :
                "Could not save mall checkpoint";
            return saved;
        }

        private bool TryRestoreCheckpoint()
        {
            foreach (var (checkpoint, fromBackup) in checkpointStore.ReadCandidates())
            {
                if (IsValidCheckpoint(checkpoint) && RebuildCheckpoint(checkpoint))
                {
                    Day = checkpoint.Day;
                    Phase = checkpoint.Foreclosed ? DayPhase.Foreclosed :
                        checkpoint.WaitingForLease ? DayPhase.WaitingForLease : DayPhase.Ready;
                    CashCents = checkpoint.CashCents;
                    GrossCents = checkpoint.GrossCents;
                    VendingCents = checkpoint.VendingCents;
                    player.SetDrinkBoost(checkpoint.DrinkSecondsLeft);
                    lunchStamps = checkpoint.LunchStamps;
                    lastLunchDay = checkpoint.LastLunchDay;
                    StartLunch((Lunch)checkpoint.LunchDish, checkpoint.LunchSeconds, checkpoint.PizzaFans);
                    CollectedCents = checkpoint.CollectedCents;
                    AccountantCollectedCents = checkpoint.AccountantCollectedCents;
                    lastOperatingBillCents = checkpoint.LastOperatingBillCents;
                    ArrearsCents = checkpoint.ArrearsCents;
                    DaysInArrears = checkpoint.DaysInArrears;
                    advertisedShare = checkpoint.AdvertisedShare;
                    int savedApplicant = tenants.FindIndex(tenant => tenant.TenantId == checkpoint.NextApplicantId);
                    nextTenantIndex = savedApplicant >= 0 ? savedApplicant : checkpoint.NextTenantIndex;
                    demand.Restore(checkpoint.MarketSeed, checkpoint.Demand, Day);
                    CommunityBooking = checkpoint.CommunityBooking;
                    CommunityEventDay = checkpoint.CommunityEventDay;
                    ExpoEventCell = checkpoint.ExpoEventCell;
                    LanternTrial = checkpoint.LanternTrial;
                    BeaconTrial = checkpoint.BeaconTrial;
                    BeaconReportsCleared = checkpoint.BeaconReportsCleared;
                    UpdateCommunityDemand();
                    progression.Restore(checkpoint.Progression, checkpoint.Version < MallCheckpoint.KioskProgressionVersion);
                    recentDays.AddRange(checkpoint.RecentDays ?? Array.Empty<MallDayResult>());
                    LeasingMode = checkpoint.LeasingMode;
                    RecruitmentFocus = checkpoint.RecruitmentFocusCode == 0 ? null : (ShopKind)(checkpoint.RecruitmentFocusCode - 1);
                    RecruitmentPaused = checkpoint.RecruitmentPaused;
                    ExtendedHours = checkpoint.ExtendedHours;
                    PromotedLine = checkpoint.PromotionLineCode - 1;
                    PromotionDay = checkpoint.PromotionDay;
                    PromotedWing = checkpoint.HasPromotionWing ? checkpoint.PromotionWing : null;
                    if (progression.CeilingsRaised)
                        layout.RaiseRetailCeilings();
                    if (progression.SecurityCamerasInstalled)
                        layout.InstallRetailCameras();
                    Reputation = checkpoint.Version >= 5 ? checkpoint.Reputation : DefaultReputation;
                    AutomaticGuardDispatch = checkpoint.AutomaticGuardDispatch;
                    MainDoorsOnly = checkpoint.MainDoorsOnly;
                    if (checkpoint.Version >= 5)
                        foreach (string tenantId in checkpoint.SecurityReports)
                            securityReports.Add(leases.Find(tenant => tenant.TenantId == tenantId));
                    lastDemoFaultDay = checkpoint.LastDemoFaultDay;
                    HotCells = checkpoint.HotCells;
                    RoboticsFault = leases.Find(tenant => tenant.TenantId == checkpoint.RoboticsReportTenantId);
                    if (RoboticsFault != null)
                        RoboticsFault.Shop.DemoRobot.SetStatus(true, false);
                    RoboticsTrial = checkpoint.RoboticsTrial;
                    ResearchTrial = checkpoint.ResearchTrial;
                    foreach (string tenantId in checkpoint.TrialFaultTenantIds ?? Array.Empty<string>())
                    {
                        var tenant = leases.Find(candidate => candidate.TenantId == tenantId);
                        tenant.Shop.DemoRobot.SetStatus(true, false);
                        trialFaults.Add(tenant);
                    }
                    if (progression.GuardHired && !StartGuard())
                        Debug.LogWarning("The mall guard could not enter the patrol route.");
                    if (progression.ReliefGuardHired && !StartReliefGuard())
                        Debug.LogWarning("The relief guard could not enter the patrol route.");
                    if (progression.TechnicianHired && !StartTechnician())
                        Debug.LogWarning("The robotics technician could not reach the office.");
                    RestorePlayerPose(checkpoint);
                    RestoreSession(checkpoint);
                    RestorePatrol(guard, checkpoint.Alpha);
                    RestorePatrol(reliefGuard, checkpoint.Bravo);
                    RestoreResponder(checkpoint.Responder);
                    office.SetOpen(Phase == DayPhase.Trading);
                    if (Phase == DayPhase.Foreclosed)
                        office.SetForeclosed();
                    HasCheckpoint = true;
                    if (fromBackup)
                        checkpointStore.PreserveBackup();
                    CheckpointStatus = fromBackup ? $"Recovered day {Day} from backup" : $"Restored day {Day} checkpoint";
                    return true;
                }

                Debug.LogWarning("The saved mall could not be restored. Checking the previous checkpoint.");
                CheckpointStatus = "Checkpoint unavailable";
            }
            if (CheckpointNeedsUpdate)
                CheckpointStatus = "This save needs a newer version of Westline Mall.";
            return false;
        }

        private void RecordPlayerPose(MallCheckpoint checkpoint)
        {
            if (!NavMesh.SamplePosition(PlayerPosition, out var floor, 1.05f, NavMesh.AllAreas) ||
                Vector3.ProjectOnPlane(PlayerPosition - floor.position, Vector3.up).sqrMagnitude > 0.09f)
            {
                if (!NavMesh.SamplePosition(PlayerPosition, out floor, 2f, NavMesh.AllAreas) &&
                    !(lastSafeFloor.HasValue && NavMesh.SamplePosition(lastSafeFloor.Value, out floor, 0.5f, NavMesh.AllAreas)))
                    return;
            }

            checkpoint.HasPlayerPose = true;
            checkpoint.PlayerFloor = floor.position;
            checkpoint.PlayerYaw = player.transform.eulerAngles.y;
            checkpoint.PlayerPitch = player.LookPitch;
        }

        private void RestorePlayerPose(MallCheckpoint checkpoint)
        {
            var point = checkpoint.PlayerFloor;
            if (!checkpoint.HasPlayerPose || !float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z) ||
                !float.IsFinite(checkpoint.PlayerYaw) || !float.IsFinite(checkpoint.PlayerPitch) ||
                !NavMesh.SamplePosition(point, out var floor, 0.4f, NavMesh.AllAreas) ||
                !HasRoute(layout.LeasingEntrance.position, floor.position))
                return;

            player.RestoreCheckpointPose(floor.position, checkpoint.PlayerYaw, checkpoint.PlayerPitch);
        }

        private bool IsValidCheckpoint(MallCheckpoint checkpoint)
        {
            if (checkpoint.Day < 1 || checkpoint.CashCents < 0 || checkpoint.GrossCents < 0 || checkpoint.VendingCents < 0 ||
                !LunchMenu.Valid(checkpoint) || !float.IsFinite(checkpoint.DrinkSecondsLeft) ||
                checkpoint.DrinkSecondsLeft < 0 || checkpoint.DrinkSecondsLeft > DrinkSeconds + 15 ||
                checkpoint.CollectedCents < 0 ||
                checkpoint.AccountantCollectedCents < 0 || checkpoint.AccountantCollectedCents > checkpoint.CollectedCents ||
                checkpoint.LastOperatingBillCents < 0 || checkpoint.ArrearsCents < 0 || checkpoint.DaysInArrears < 0 ||
                checkpoint.LastDemoFaultDay < 0 || checkpoint.LastDemoFaultDay > checkpoint.Day ||
                (checkpoint.ArrearsCents == 0) != (checkpoint.DaysInArrears == 0) ||
                checkpoint.Foreclosed && (checkpoint.WaitingForLease || checkpoint.DaysInArrears < ForeclosureAfterDays) ||
                checkpoint.AdvertisedShare < MinShare || checkpoint.AdvertisedShare > MaxAdvertisedShare ||
                checkpoint.NextTenantIndex < 0 || !demand.CanRestore(checkpoint.Demand) ||
                checkpoint.Leases == null || checkpoint.Expansions == null ||
                checkpoint.Progression == null || !checkpoint.Progression.IsValid() ||
                checkpoint.HotCells is < 0 or > MaxHotCells ||
                checkpoint.HotCells > 0 && (checkpoint.Version < MallCheckpoint.HotSwapVersion ||
                    !checkpoint.Progression.JetShoesBuilt || !checkpoint.Progression.GuardRadioBuilt ||
                    checkpoint.LastDemoFaultDay == 0) ||
                checkpoint.Progression.CollectionsClerkHired && checkpoint.Version < MallCheckpoint.CollectionsClerkVersion ||
                checkpoint.Progression.TechnicianHired && checkpoint.Version < MallCheckpoint.TechnicianVersion ||
                (checkpoint.AutomaticGuardDispatch || checkpoint.MainDoorsOnly) && !checkpoint.Progression.SecurityChiefHired ||
                !Enum.IsDefined(typeof(AutomaticLeasing), checkpoint.LeasingMode) ||
                checkpoint.RecruitmentFocusCode != 0 && (!checkpoint.Progression.AnalystHired ||
                    !Enum.IsDefined(typeof(ShopKind), checkpoint.RecruitmentFocusCode - 1)) ||
                checkpoint.RecruitmentPaused && !checkpoint.Progression.AnalystHired ||
                checkpoint.ExtendedHours && !checkpoint.Progression.AnalystHired ||
                checkpoint.PromotionLineCode < 0 || checkpoint.PromotionLineCode > MallDemand.Labels.Length ||
                (checkpoint.PromotionLineCode == 0) != (checkpoint.PromotionDay == 0) ||
                checkpoint.PromotionDay != 0 && (!checkpoint.Progression.AnalystHired ||
                    checkpoint.PromotionDay < checkpoint.Day || (long)checkpoint.PromotionDay > (long)checkpoint.Day + 1) ||
                !Enum.IsDefined(typeof(TraderTrial), checkpoint.RoboticsTrial) ||
                !Enum.IsDefined(typeof(TraderTrial), checkpoint.ResearchTrial) ||
                !Enum.IsDefined(typeof(TraderTrial), checkpoint.LanternTrial) ||
                checkpoint.LanternTrial == TraderTrial.Running && (checkpoint.Version < MallCheckpoint.LiveSaveVersion ||
                    checkpoint.Live?.Phase != MallCheckpoint.LivePhase.Trading || checkpoint.CommunityBooking != CommunityTheme.LanternShow) ||
                checkpoint.LanternTrial != TraderTrial.Offered && (!checkpoint.Progression.WatchBuilt ||
                    !checkpoint.Progression.GuardRadioBuilt || !checkpoint.Progression.GrappleBuilt ||
                    checkpoint.Progression.OpenedTypes.Length < MallProgression.ShopsForTierFour) ||
                !IsValidBeaconCheckpoint(checkpoint) ||
                checkpoint.ResearchTrial != TraderTrial.Offered && !checkpoint.Progression.MesmerizerBuilt ||
                checkpoint.RoboticsTrial != TraderTrial.Offered && (!checkpoint.Progression.GuardRadioBuilt ||
                    !checkpoint.Progression.GrappleBuilt || checkpoint.Progression.OpenedTypes.Length < MallProgression.ShopsForTierFour) ||
                checkpoint.LeasingMode != AutomaticLeasing.Manual && !checkpoint.Progression.CoordinatorHired ||
                checkpoint.WaitingForLease && (checkpoint.Leases.Length != 0 || checkpoint.GrossCents != 0))
                return false;

            int recordedDay = 0;
            var history = checkpoint.RecentDays ?? Array.Empty<MallDayResult>();
            if (history.Length > RecentDayLimit)
                return false;
            var cells = new HashSet<Vector2Int> { Vector2Int.zero, MallLayout.OfficeGrid };
            foreach (var cell in checkpoint.Expansions)
            {
                bool connected = cells.Contains(cell + Vector2Int.up) || cells.Contains(cell + Vector2Int.down) ||
                    cells.Contains(cell + Vector2Int.left) || cells.Contains(cell + Vector2Int.right);
                if (!connected || !cells.Add(cell))
                    return false;
            }
            if (checkpoint.HasPromotionWing && (checkpoint.Version < MallCheckpoint.WingPromotionVersion || checkpoint.PromotionDay == 0 ||
                checkpoint.PromotionWing == MallLayout.OfficeGrid || !cells.Contains(checkpoint.PromotionWing)))
                return false;
            foreach (var record in history)
            {
                if (record == null || record.Day <= recordedDay || record.Day > checkpoint.Day || record.SalesCents < 0 ||
                    record.CollectedCents < 0 || record.VendingCents < 0 || record.OperatingBillCents < 0 || record.CashCents < 0 || record.OverdueCents < 0)
                    return false;
                if (record.TradeReview is { } report && (string.IsNullOrEmpty(report.Bay) ||
                    report.Visits < 0 || report.ShopsOfType < 2 || report.EarnedCents < 0 || report.DailyShopCostCents <= report.EarnedCents))
                    return false;
                if (record.HasBillDetails && !record.BillDetails.Matches(record.OperatingBillCents))
                    return false;
                if (record.HasTrafficDetails && (!record.Traffic.IsValid ||
                    record.Traffic.PriceRefusals > 0 && checkpoint.Version < MallCheckpoint.PriceHistoryVersion))
                    return false;
                if (record.QueueReview is { } busy && (!record.HasTrafficDetails || string.IsNullOrEmpty(busy.Bay) ||
                    busy.Walkouts <= 0 || busy.Walkouts > record.Traffic.QueueWalkouts))
                    return false;
                if (record.WingReview is { } wing && (!record.HasTrafficDetails || record.Traffic.Visits == 0 ||
                    wing.OpenShops < MallQuietWingReport.MinimumOpenShops || !cells.Contains(wing.Cell) || wing.Cell == MallLayout.OfficeGrid))
                    return false;
                if (record.HasWingFigures && (checkpoint.Version < MallCheckpoint.WingFiguresVersion || !WingFiguresMatch(record, cells)))
                    return false;
                recordedDay = record.Day;
            }

            var court = checkpoint.SavedCourtyard;
            if (court is { } location && (!cells.Contains(location) || location == MallLayout.OfficeGrid))
                return false;
            if (!Enum.IsDefined(typeof(CommunityTheme), checkpoint.CommunityBooking) ||
                (checkpoint.CommunityBooking == CommunityTheme.None) != (checkpoint.CommunityEventDay == 0) ||
                checkpoint.CommunityBooking != CommunityTheme.None &&
                    (checkpoint.CommunityBooking != CommunityTheme.TechExpo && !court.HasValue ||
                        checkpoint.CommunityEventDay < checkpoint.Day ||
                        (long)checkpoint.CommunityEventDay > (long)checkpoint.Day + 1))
                return false;
            if (checkpoint.KioskPadBuilt && (!court.HasValue ||
                !checkpoint.Progression.WatchBuilt || !checkpoint.Progression.AccountantHired))
                return false;

            var specialCells = new HashSet<Vector2Int> { Vector2Int.zero, MallLayout.OfficeGrid };
            if (court.HasValue)
                specialCells.Add(court.Value);
            foreach (var cell in checkpoint.FoodCourts ?? Array.Empty<Vector2Int>())
                if (!cells.Contains(cell) || !specialCells.Add(cell))
                    return false;
            foreach (var cell in checkpoint.AnchorCells ?? Array.Empty<Vector2Int>())
                if (!cells.Contains(cell) || !specialCells.Add(cell))
                    return false;
            foreach (var cell in checkpoint.PlayCenterCells ?? Array.Empty<Vector2Int>())
                if (!cells.Contains(cell) || !specialCells.Add(cell))
                    return false;
            var expoCells = checkpoint.ExpoHallCells ?? Array.Empty<Vector2Int>();
            foreach (var cell in expoCells)
                if (checkpoint.Version < MallCheckpoint.ExpoHallVersion || !cells.Contains(cell) || !specialCells.Add(cell))
                    return false;
            foreach (var cell in checkpoint.TransitCells ?? Array.Empty<Vector2Int>())
                if (checkpoint.Version < MallCheckpoint.TransitLobbyVersion || !cells.Contains(cell) || !specialCells.Add(cell))
                    return false;
            if (!ValidModels(checkpoint, cells, specialCells) || !ValidVault(checkpoint,cells,specialCells)) return false;
            if (checkpoint.CommunityBooking == CommunityTheme.TechExpo && Array.IndexOf(expoCells, checkpoint.ExpoEventCell) < 0)
                return false;
            var sites = checkpoint.RetailKiosks ?? Array.Empty<Vector2Int>();
            var numbers = checkpoint.KioskNumbers ?? Array.Empty<int>();
            bool legacyPads = checkpoint.Version < MallCheckpoint.PromenadeVersion;
            if (legacyPads ? numbers.Length != 0 : numbers.Length != sites.Length)
                return false;
            var builtPads = new HashSet<(Vector2Int, int)>();
            for (int i = 0; i < sites.Length; i++)
            {
                var cell = sites[i];
                int number = legacyPads ? 1 : numbers[i];
                if (!cells.Contains(cell) || specialCells.Contains(cell) && (legacyPads || cell != Vector2Int.zero) ||
                    number < 1 || number > 4 || !builtPads.Add((cell, number)) ||
                    !checkpoint.Progression.WatchBuilt || !checkpoint.Progression.AccountantHired)
                    return false;
            }

            var occupiedBays = new HashSet<string>(StringComparer.Ordinal);
            var signedTenants = new HashSet<string>(StringComparer.Ordinal);
            foreach (var lease in checkpoint.Leases)
                if (lease == null || string.IsNullOrEmpty(lease.BayAddress) || string.IsNullOrEmpty(lease.TenantId) ||
                    lease.RayAgreement && (checkpoint.Version < MallCheckpoint.RayAgreementVersion || !checkpoint.Progression.MesmerizerBuilt) ||
                    lease.Share < MinShare || lease.Share > MaxNegotiatedShare || lease.GrossCents < 0 ||
                    lease.Visits < 0 || lease.Purchases < 0 || lease.PriceWalkouts < 0 ||
                    lease.UnpaidCents < 0 || lease.HighCutDays < 0 || lease.HighCutDays > MallTenant.DaysBeforeDispute ||
                    !occupiedBays.Add(lease.BayAddress) || !signedTenants.Add(lease.TenantId))
                    return false;
            if (!ValidService(checkpoint, signedTenants) || !ValidOutbreak(checkpoint, cells, specialCells)) return false;
            if (!string.IsNullOrEmpty(checkpoint.RoboticsReportTenantId) &&
                (checkpoint.LastDemoFaultDay == 0 || !signedTenants.Contains(checkpoint.RoboticsReportTenantId)))
                return false;
            var scriptedFaults = checkpoint.TrialFaultTenantIds ?? Array.Empty<string>();
            bool roboticsRunning = checkpoint.RoboticsTrial == TraderTrial.Running;
            bool researchRunning = checkpoint.ResearchTrial == TraderTrial.Running;
            if ((roboticsRunning || researchRunning) != (scriptedFaults.Length > 0) || roboticsRunning && researchRunning ||
                scriptedFaults.Length > (researchRunning ? ResearchTrialSections : TrialSections) ||
                scriptedFaults.Length > 0 && !string.IsNullOrEmpty(checkpoint.RoboticsReportTenantId))
                return false;
            var uniqueTrialFaults = new HashSet<string>(StringComparer.Ordinal);
            foreach (string tenantId in scriptedFaults)
                if (!signedTenants.Contains(tenantId) || !uniqueTrialFaults.Add(tenantId))
                    return false;
            if (checkpoint.Version >= 5)
            {
                if (checkpoint.Reputation < 0 || checkpoint.Reputation > 100 || checkpoint.SecurityReports == null)
                    return false;
                var reports = new HashSet<string>(StringComparer.Ordinal);
                foreach (var tenantId in checkpoint.SecurityReports)
                    if (!signedTenants.Contains(tenantId) || !reports.Add(tenantId))
                        return false;
            }
            return checkpoint.Version < MallCheckpoint.LiveSaveVersion ||
                ValidBlockFill(checkpoint, cells, specialCells, occupiedBays, builtPads) &&
                ValidSession(checkpoint, signedTenants, cells, recordedDay);
        }

        private static bool WingFiguresMatch(MallDayResult result, HashSet<Vector2Int> builtCells)
        {
            if (!result.HasTrafficDetails || !result.HasBillDetails || result.WingFigures == null)
                return false;

            var recorded = new HashSet<Vector2Int>();
            long visits = 0, purchases = 0, sales = 0, bayCosts = 0;
            foreach (var wing in result.WingFigures)
            {
                if (wing == null || !builtCells.Contains(wing.Cell) || wing.Cell == MallLayout.OfficeGrid || !recorded.Add(wing.Cell) ||
                    wing.Bays < 0 || wing.Visits < wing.Purchases || wing.Purchases < 0 || wing.SalesCents < 0 ||
                    wing.EarnedCutCents < 0 || wing.EarnedCutCents > wing.SalesCents || wing.BayCostCents < 0)
                    return false;
                visits += wing.Visits;
                purchases += wing.Purchases;
                sales += wing.SalesCents;
                bayCosts += wing.BayCostCents;
            }
            return visits == result.Traffic.Visits && purchases == result.Traffic.Purchases &&
                sales == result.SalesCents && bayCosts == result.BillDetails.BaysCents;
        }

        private bool RebuildCheckpoint(MallCheckpoint checkpoint)
        {
            int originalSlots = slots.Count;
            int originalTenants = tenants.Count;
            var staged = new List<(MallCheckpoint.Lease Lease, MallTenant Tenant, ShopSlot Bay, MallShop Shop)>();
            var savedTrialFaults = new HashSet<string>(checkpoint.TrialFaultTenantIds ?? Array.Empty<string>(), StringComparer.Ordinal);
            var trialShop = checkpoint.ResearchTrial == TraderTrial.Running ? ShopKind.ResearchLab : ShopKind.Robotics;
            bool restored = false;
            try
            {
                var savedFoodCourts = new HashSet<Vector2Int>(checkpoint.FoodCourts ?? Array.Empty<Vector2Int>());
                var savedAnchorCells = new HashSet<Vector2Int>(checkpoint.AnchorCells ?? Array.Empty<Vector2Int>());
                var savedPlayCenters = new HashSet<Vector2Int>(checkpoint.PlayCenterCells ?? Array.Empty<Vector2Int>());
                var savedExpoHalls = new HashSet<Vector2Int>(checkpoint.ExpoHallCells ?? Array.Empty<Vector2Int>());
                var savedTransit = new HashSet<Vector2Int>(checkpoint.TransitCells ?? Array.Empty<Vector2Int>());
                var courtyard = checkpoint.SavedCourtyard;
                foreach (var cell in checkpoint.Expansions)
                {
                    var kind = cell == courtyard ? ExpansionKind.Courtyard :
                        savedFoodCourts.Contains(cell) ? ExpansionKind.FoodCourt :
                        savedAnchorCells.Contains(cell) ? ExpansionKind.Anchor :
                        savedPlayCenters.Contains(cell) ? ExpansionKind.PlayCenter :
                        savedExpoHalls.Contains(cell) ? ExpansionKind.ExpoHall :
                        savedTransit.Contains(cell) ? ExpansionKind.TransitLobby : ExpansionKind.Retail;
                    RegisterExpansion(cell, layout.AddSection(cell, kind, refreshTopology: false));
                }
                layout.RefreshTopology();
                if (checkpoint.KioskPadBuilt)
                    ActivateKioskPad(kioskPads[(courtyard.Value, 1)]);
                for (int i = 0; i < (checkpoint.RetailKiosks?.Length ?? 0); i++)
                {
                    int number = checkpoint.Version < MallCheckpoint.PromenadeVersion ? 1 : checkpoint.KioskNumbers[i];
                    ActivateKioskPad(kioskPads[(checkpoint.RetailKiosks[i], number)]);
                }
                if (checkpoint.NextTenantIndex >= tenants.Count || !SessionReferencesExist(checkpoint))
                    return false;

                foreach (var lease in checkpoint.Leases)
                {
                    var tenant = tenants.Find(candidate => candidate.TenantId == lease.TenantId);
                    var bay = slots.Find(slot => slot.Address == lease.BayAddress);
                    if (tenant == null || bay == null || !lease.RayAgreement && lease.Share > tenant.MaxShare ||
                        (lease.TenantId == checkpoint.RoboticsReportTenantId || lease.TenantId == checkpoint.ServiceTenant) &&
                            tenant.Template.Kind != ShopKind.Robotics ||
                        savedTrialFaults.Contains(lease.TenantId) && tenant.Template.Kind != trialShop ||
                        !bay.Allows(tenant.Template.Kind) ||
                        Array.IndexOf(checkpoint.Progression.OpenedTypes, tenant.Template.Kind) < 0)
                    {
                        Debug.LogWarning($"The saved lease {lease.TenantId} does not fit bay {lease.BayAddress}.");
                        return false;
                    }

                    staged.Add((lease, tenant, bay, CreateShop(tenant, bay)));
                }

                var savedProgress = new MallProgression();
                savedProgress.Restore(checkpoint.Progression, checkpoint.Version < MallCheckpoint.KioskProgressionVersion);
                office.Annex.Apply(savedProgress, kind => staged.Exists(entry => entry.Shop.Kind == kind));
                if (!BakeNavigation() || !HasRoute(layout.LeasingEntrance.position, office.MeetingSpot.position))
                {
                    Debug.LogWarning("The saved mall could not build its walkable route to the leasing office.");
                    return false;
                }
                var positions = new Vector3[staged.Count];
                for (int i = 0; i < staged.Count; i++)
                {
                    var shop = staged[i].Shop;
                    if (!HasShopRoutes(shop, i) ||
                        !NavMesh.SamplePosition(shop.TenantSpot.position, out var position, 0.65f, NavMesh.AllAreas))
                    {
                        Debug.LogWarning($"The saved shop in bay {staged[i].Lease.BayAddress} has no walkable checkout or owner route.");
                        return false;
                    }
                    positions[i] = position.position;
                }

                for (int i = 0; i < staged.Count; i++)
                {
                    var (lease, tenant, bay, shop) = staged[i];
                    shop.RestoreClosedSales(lease.GrossCents, lease.Visits, lease.Purchases, lease.PriceWalkouts);
                    tenant.RestoreSettledLease(shop, bay, lease.Share, lease.UnpaidCents, lease.HighCutDays, positions[i], lease.RayAgreement);
                    bay.Reserve();
                    leases.Add(tenant);
                }
                restored = true;
                return true;
            }
            finally
            {
                if (!restored)
                {
                    foreach (var entry in staged)
                    {
                        entry.Shop.gameObject.SetActive(false);
                        Destroy(entry.Shop.gameObject);
                    }
                    for (int i = expansions.Count - 1; i >= 0; i--)
                        layout.RollBack(expansions[i], refreshTopology: false);
                    layout.RefreshTopology();
                    expansions.Clear();
                    foodCourts.Clear();
                    anchorCells.Clear();
                    playCenters.Clear();
                    expoHalls.Clear();
                    transitLobbies.Clear();
                    communityCalendar = null;
            CourtyardCell = null;
                    foreach (var pad in retailKiosks)
                        if (pad.Cell == Vector2Int.zero)
                            pad.ResetSlot();
                    kioskPads.Clear();
                    retailKiosks.Clear();
                    RegisterKiosks(layout.Geometry);
                    vendingMachines = layout.Geometry.GetComponentsInChildren<MallVendingMachine>().Length;
                    slots.RemoveRange(originalSlots, slots.Count - originalSlots);
                    for (int i = originalTenants; i < tenants.Count; i++)
                        Destroy(tenants[i].gameObject);
                    tenants.RemoveRange(originalTenants, tenants.Count - originalTenants);
                }
            }
        }
    }
}

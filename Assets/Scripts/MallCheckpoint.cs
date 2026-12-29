using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Westline
{
    [Serializable]
    internal sealed class MallCheckpoint
    {
        [Serializable]
        public sealed class Lease
        {
            public string TenantId;
            public string BayAddress;
            public int Share;
            public bool RayAgreement;
            public int GrossCents;
            public int Visits;
            public int Purchases;
            public int PriceWalkouts;
            public int UnpaidCents;
            public int HighCutDays;
            public bool OpenedWithMall;
            public bool OnStrike;
            public int PaymentDue;
            public bool Disputed;
            public bool Deposit;
            public bool InLine;
            public Vector3 QueuePosition;
        }

        [Serializable]
        public sealed class Offer
        {
            public string TenantId;
            public int Place;
            public int Share;
            public string Bay;
            public bool RayAgreement;
            public bool Countered;
            public bool Selected;
            public bool AtDesk;
        }

        [Serializable]
        public struct Cooldown
        {
            public string TenantId;
            public float Seconds;
        }

        [Serializable]
        public sealed class Shopper
        {
            public bool Reviewer, Reader;
            public Vector3 Position;
            public string[] Stops;
            public string[] Purchased;
            public int OutfitIndex, Budget;
            public bool InsideShop, RayDirected, Redirected, ComparedPrices, Comparing;
            public bool HasSeat, Seated, Sampled;
            public int FanTicket;
            public int FamilyVisit;
            public Vector2Int ParkCell;
            public float RideSeconds;
            public bool Autographed;
            public Vector3 SeatPoint;
            public int OrderKind, RageHealth;
            public float RestSeconds, HappySeconds, RageSeconds;
        }

        public enum LivePhase { None, Trading, Closing, Collecting }

        [Serializable]
        public sealed class LiveDay
        {
            public LivePhase Phase;
            public float SecondsLeft, UntilNextArrival, ArrivalWindow, ArrivalSpacing, UntilVending;
            public int CutDue, ArrivalsLeft, Capacity, MaxVisits, CustomerIndex;
            public int ArcadeGuests, EventGuests, PromotionGuests, PlayGuests, NextPlayGuest, ShuttleGuests, NextShuttleGuest;
            public Vector2Int[] ShuttleStops;
            public int[] ShuttleCounts;
            public bool SentHome, LocalClubs, Procession, LanternsEast, MainDoorsOnly, ReportedTheft;
            public int TunedRelays, HighPriceRefusals, ClerkReviews;
            public bool TheftScheduled;
            public float UntilTheft, GrabSeconds, NextSample, NextRage, NextMutant;
            public int ThiefHealth;
            public Hostile[] Hostiles;
            public string ThiefTarget;
            public int ThiefStage;
            public Vector3 ThiefPosition, TheftShelf;
            public string VerifiedBay, AuditId;
            public bool ClerkReview;
            public float AuditSeconds, CollectionSeconds;
            public MallDayTraffic Traffic;
            public MallQueueReport BusyBay;
            public string[] QueueTenants;
            public int[] QueueWalkouts;
            public Vector2Int[] OpeningWings;
            public int[] OpeningCounts;
            public MallWingResult[] Wings;
            public string[] BilledBays;
            public Shopper[] Shoppers;
            public Lease[] EndedLeases;
            public string[] PendingPayments;
            public MallOperatingBill Bill;
        }

        public LiveDay Live;
        public Offer[] Offers;
        public Cooldown[] Declined;
        public float RecruitmentProgress;
        public string RequestedBay;
        public int RequestedKind;
        public int Equipped;
        public bool MapPinned, BeamOn;
        public Vector2Int TeleportCell;
        [Serializable]
        public sealed class Hostile
        {
            public Vector3 Position;
            public int Health;
            public bool Mutant, Runner, Bowled;
            public float Remaining, AttackDelay, Windup;
            public bool Boss;
            public bool Tagger;
            public bool WarrantySeller;
            public int Coverage;
        }
        [Serializable]
        public sealed class SodaRun
        {
            public Vector3[] Stops;
            public float Duration, Clock;
            public int HitsLeft;
            public bool Crossed, Spilled;
        }
        public bool PopBoots, SodaActive, NoSpills;
        public SodaRun Soda;
        public bool BlackoutActive, ArcWatch;
        public float ArcCooldown;
        public bool Overtime;
        public int GoldShifts;
        public BlackoutRun Blackout;
        public OrbitRound Orbit;
        public PostRun Delivery;
        public int DeliveredDay;
        public BiteColumn FoodReview;
        public BeatSave Music;
        public bool ReturnPlaced;
        public Vector3 ReturnPoint;
        public float ReturnYaw, ReturnPitch, ReturnCooldown;
        public float LauncherCooldown, FoamRemaining;
        public Vector3 FoamPosition, FoamVelocity;
        public bool FoamBanked;
        public float GravityCooldown, GravityRemaining;
        public Vector3 GravityPosition;
        public int NightWins, LastNightWin, NightRound;
        public int CharmMask, WornCharm, FeaturedToy, FanSales, FansDue;
        public float FanDelay;
        public int DuckHealth;
        public float QuackCooldown;
        public float BowlCooldown, BowlLeft;
        public int Banks, Pins;
        public bool BowledVault;
        public Vector3 BowlPosition, BowlDirection;
        public Vector2Int NightHall;
        public float NightTime, NightDelay;
        public TillRun Till;
        public bool Magnet, GoldMagnet;
        public string[] CollectedCoins;
        public int ChosenShift;
        public bool PreferOvertime;
        public Hostile[] NightEnemies;
        public int PlayerHealth;
        public float StimSeconds, StimCooldown;
        public float RaySeconds, RayDuration, DashSeconds, TeleportSeconds, BlinkSeconds;

        public const int KioskProgressionVersion = 19;
        public const int RayAgreementVersion = 21;
        public const int LiveSaveVersion = 22;
        public const int HotSwapVersion = 38;
        public const int CurrentVersion = HotSwapVersion;
        public Vector2Int[] ProtectedBlocks;
        public int ModelsLastWin, BossBest;
        public Vector2Int[] WireFinales;
        public float WireRemaining, WireCycle;
        public float FreightCooldown, FreightLeft;
        public Vector3 FreightSpot;
        public bool ModelsTracked, Rebound, Siphon;
        public float SafeRemaining;
        public float BumperCharge;
        public bool PatchReady, WarrantyReady;
        public bool Cashback, FastVault, CoinArmed;
        public float CoinTimer;
        public Vector3 CoinSpot;
        public int VaultHealth;
        public Vector2Int VaultGoal;
        public Vector3 VaultPosition;
        public float VaultSeconds, VaultSlow;
        public float PatchShieldSeconds;
        public Vector3 SafePosition;
        public ModelRun Models;
        public int OutbreakLastWin;
        public Vector2Int[] CleanBlocks;
        public bool OutbreakTracked;
        public MallOutbreakSave Outbreak;
        public HoundSave Hound;
        public InvasionRun Raid;
        public bool Blitz;
        public int BestClearance;
        public int Heat;
        public float Cooling, PulseDelay;
        public RallyBook Rally;
        public const int FlexibleCourtyardVersion = 18;
        public const int PromenadeVersion = 17;
        public const int WingFiguresVersion = 16;
        public const int PriceHistoryVersion = 15;
        public const int TechnicianVersion = 14;
        public const int CrowdCarryoverVersion = 13;
        public const int TransitLobbyVersion = 12;
        public const int ExpoHallVersion = 11;
        public const int CollectionsClerkVersion = 10;
        public const int WingPromotionVersion = 9;
        public const int RetailKioskVersion = 8;
        public const int ArcadeVersion = 7;
        public const int PlayCenterVersion = 6;
        public const int VersionWithoutPlayCenters = 5;
        public int Version;
        public int Day;
        public bool WaitingForLease;
        public bool Foreclosed;
        public bool HasPlayerPose;
        public Vector3 PlayerFloor;
        public float PlayerYaw;
        public float PlayerPitch;
        public int CashCents;
        public int GrossCents;
        public int CollectedCents;
        public int AccountantCollectedCents;
        public int LastOperatingBillCents;
        public int ArrearsCents;
        public int DaysInArrears;
        public int Reputation;
        public string[] SecurityReports;
        [Serializable]
        public sealed class Patrol
        {
            public bool Present, Posted, Chasing, Responding, Mutant;
            public Vector3 Target;
            public int RadioIssue;
            public Vector2Int Cell;
            public Vector3 Position;
            public string Report;
        }
        public Patrol Alpha, Bravo, Responder;
        public bool AutomaticGuardDispatch;
        public bool MainDoorsOnly;
        public int LastDemoFaultDay;
        public int HotCells;
        public int SpareCells, ServiceDay, ServicePrize;
        public float ServiceLeft;
        public string ServiceTenant;
        public string RoboticsReportTenantId;
        public TraderTrial RoboticsTrial;
        public TraderTrial ResearchTrial;
        public TraderTrial LanternTrial;
        public TraderTrial BeaconTrial;
        public int BeaconReportsCleared;
        public string[] TrialFaultTenantIds;
        public CommunityTheme CommunityBooking;
        public int CommunityEventDay;
        public Vector2Int ExpoEventCell;
        public bool KioskPadBuilt;
        public Vector2Int[] RetailKiosks;
        public int[] KioskNumbers;
        public int VendingCents;
        public float DrinkSecondsLeft;
        public int LunchStamps, LastLunchDay, LunchDish, PizzaFans;
        public float LunchSeconds, BlastDuration;
        public int AdvertisedShare;
        public int NextTenantIndex;
        public string NextApplicantId;
        public AutomaticLeasing LeasingMode;
        public Vector2Int FillBlock;
        public float FillProgress;
        public int FillShare;
        public string[] FillAddresses;
        [Serializable]
        public sealed class FillOrder
        {
            public Vector2Int Block;
            public int Share;
            public string[] Addresses;
        }
        public FillOrder[] QueuedFills;
        public FillOrder[] MarketOrders;
        public float MarketProgress;
        public int RecruitmentFocusCode;
        public bool RecruitmentPaused;
        public bool ExtendedHours;
        public int PromotionLineCode;
        public int PromotionDay;
        public bool HasPromotionWing;
        public Vector2Int PromotionWing;
        public int MarketSeed;
        public int[] Demand;
        public Vector2Int[] Expansions;
        public Vector2Int[] FoodCourts;
        public Vector2Int[] AnchorCells;
        public Vector2Int CourtyardCell;

        // The hub cannot be developed. Zero means the courtyard hasn't been placed yet.
        internal Vector2Int? SavedCourtyard => Version < FlexibleCourtyardVersion
            ? (Array.IndexOf(Expansions, MallLayout.CourtyardGrid) >= 0 ? MallLayout.CourtyardGrid : null)
            : CourtyardCell != Vector2Int.zero ? CourtyardCell : null;
        public Vector2Int[] PlayCenterCells;
        public Vector2Int[] ExpoHallCells;
        public Vector2Int[] TransitCells;
        public Lease[] Leases;
        public MallDayResult[] RecentDays;
        public MallProgression.Snapshot Progression;
    }

    internal sealed class MallArchive
    {
        internal readonly string Id;
        internal readonly DateTime ArchivedAt;
        internal readonly int Day;
        internal readonly int Shops;
        internal readonly int CashCents;
        internal readonly bool Foreclosed;

        internal MallArchive(string id, DateTime archivedAt, MallCheckpoint checkpoint)
        {
            Id = id;
            ArchivedAt = archivedAt;
            Day = checkpoint.Day;
            Shops = checkpoint.Leases.Length;
            CashCents = checkpoint.CashCents;
            Foreclosed = checkpoint.Foreclosed;
        }
    }

    internal sealed class MallCheckpointStore
    {
        private enum PrimaryReadState { Unread, Available, Unavailable }

        private readonly string path;
        private readonly string archiveDirectory;
        private PrimaryReadState primaryReadState;
        private string loadedPrimary;
        private bool preserveBackup;
        internal bool ConflictingCheckpoint { get; private set; }
        internal bool RequiresNewerVersion { get; private set; }

        public MallCheckpointStore(string directory, int slot = 1)
        {
            if (slot < 1 || slot > MallPrototype.SaveSlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            // Slot 1 keeps the original path. Archives remain accessible from every slot.
            string folder = slot == 1 ? directory : Path.Combine(directory, "slots", slot.ToString("00"));
            path = Path.Combine(folder, "westline-mall.json");
            archiveDirectory = Path.Combine(directory, "archived-malls");
        }

        public IEnumerable<(MallCheckpoint Checkpoint, bool IsBackup)> ReadCandidates() =>
            ReadCandidates(path, trackPrimary: true);

        private IEnumerable<(MallCheckpoint Checkpoint, bool IsBackup)> ReadCandidates(string primaryPath, bool trackPrimary = false)
        {
            var primary = Read(primaryPath, trackPrimary);
            if (primary != null)
                yield return (primary, false);
            if (trackPrimary && RequiresNewerVersion)
                yield break;
            var backup = Read(primaryPath + ".bak", protectNewer: trackPrimary);
            if (backup != null)
                yield return (backup, true);
        }

        internal IEnumerable<(MallCheckpoint Checkpoint, bool IsBackup)> ReadArchive(string id) =>
            Guid.TryParseExact(id, "N", out _) ? ReadCandidates(Path.Combine(archiveDirectory, id, Path.GetFileName(path))) :
                Array.Empty<(MallCheckpoint, bool)>();

        internal IReadOnlyList<MallArchive> ListArchives(Predicate<MallCheckpoint> isValid)
        {
            var archives = new List<MallArchive>();
            try
            {
                if (!Directory.Exists(archiveDirectory))
                    return archives;

                foreach (string folder in Directory.EnumerateDirectories(archiveDirectory))
                {
                    string id = Path.GetFileName(folder);
                    foreach (var (checkpoint, _) in ReadArchive(id))
                    {
                        if (!isValid(checkpoint))
                            continue;
                        archives.Add(new MallArchive(id, Directory.GetCreationTimeUtc(folder), checkpoint));
                        break;
                    }
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not list archived malls. {error.Message}");
            }

            archives.Sort((left, right) => right.ArchivedAt.CompareTo(left.ArchivedAt));
            return archives;
        }

        public void PreserveBackup() => preserveBackup = true;

        private MallCheckpoint Read(string source, bool trackPrimary = false, bool protectNewer = false)
        {
            try
            {
                string payload = ReadPayload(source);
                if (trackPrimary)
                {
                    loadedPrimary = payload;
                    primaryReadState = PrimaryReadState.Available;
                }
                if (payload == null)
                    return null;

                var checkpoint = JsonUtility.FromJson<MallCheckpoint>(payload);
                if (checkpoint == null || checkpoint.Version < 1 || checkpoint.Version > MallCheckpoint.CurrentVersion)
                {
                    if ((trackPrimary || protectNewer) && checkpoint != null && checkpoint.Version > MallCheckpoint.CurrentVersion)
                        RequiresNewerVersion = true;
                    Debug.LogWarning("A mall checkpoint uses an unsupported save version.");
                    return null;
                }
                return checkpoint;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                if (trackPrimary)
                    primaryReadState = PrimaryReadState.Unavailable;
                Debug.LogWarning($"Could not read a mall checkpoint. {error.Message}");
                return null;
            }
            catch (ArgumentException error)
            {
                Debug.LogWarning($"Could not read a mall checkpoint. {error.Message}");
                return null;
            }
        }

        private static string ReadPayload(string source)
        {
            try
            {
                return File.ReadAllText(source);
            }
            catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
            {
                return null;
            }
        }

        internal bool Vacant => !RequiresNewerVersion && primaryReadState == PrimaryReadState.Available &&
            loadedPrimary == null && !File.Exists(path) && !File.Exists(path + ".bak");

        internal bool CreateSlot(MallCheckpoint checkpoint) =>
            WriteCheckpoint(checkpoint, freshRun: true, archive: false, requireVacant: true);

        public bool Write(MallCheckpoint checkpoint, bool freshRun = false) =>
            WriteCheckpoint(checkpoint, freshRun, archive: false);

        public bool ArchiveAndWrite(MallCheckpoint checkpoint) =>
            WriteCheckpoint(checkpoint, freshRun: true, archive: true);

        private bool WriteCheckpoint(MallCheckpoint checkpoint, bool freshRun, bool archive, bool requireVacant = false)
        {
            ConflictingCheckpoint = false;
            if (RequiresNewerVersion)
                return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using var writer = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                string current = ReadPayload(path);
                if (requireVacant && (current != null || File.Exists(path + ".bak"))) return false;
                if (primaryReadState == PrimaryReadState.Unread)
                {
                    loadedPrimary = current;
                    primaryReadState = PrimaryReadState.Available;
                }
                if (primaryReadState == PrimaryReadState.Unavailable ||
                    !string.Equals(current, loadedPrimary, StringComparison.Ordinal))
                {
                    ConflictingCheckpoint = true;
                    return false;
                }

                if (archive)
                    ArchiveCurrentFiles();
                InstallCheckpoint(checkpoint, freshRun);
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not save the mall checkpoint. {error.Message}");
                return false;
            }
        }

        private void InstallCheckpoint(MallCheckpoint checkpoint, bool freshRun)
        {
            string transaction = path + "." + Guid.NewGuid().ToString("N");
            string temporary = transaction + ".tmp";
            string backupDraft = transaction + ".restart.tmp";
            try
            {
                string payload = JsonUtility.ToJson(checkpoint, true);
                File.WriteAllText(temporary, payload);
                if (freshRun)
                    File.Copy(temporary, backupDraft);
                InstallFile(temporary, path, freshRun || preserveBackup ? null : path + ".bak");
                loadedPrimary = payload;
                preserveBackup = false;
                if (freshRun)
                    RefreshBackup(backupDraft);
            }
            finally
            {
                RemoveDraft(temporary);
                if (freshRun)
                    RemoveDraft(backupDraft);
            }
        }

        private void RefreshBackup(string draft)
        {
            try
            {
                InstallFile(draft, path + ".bak", null);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"The new checkpoint is saved. Could not refresh its backup. {error.Message}");
            }
        }

        private static void RemoveDraft(string draft)
        {
            try
            {
                File.Delete(draft);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not remove a checkpoint draft. {error.Message}");
            }
        }

        private static void InstallFile(string prepared, string destination, string previous)
        {
            if (File.Exists(destination))
                File.Replace(prepared, destination, previous);
            else
                File.Move(prepared, destination);
        }

        private void ArchiveCurrentFiles()
        {
            if (!File.Exists(path) && !File.Exists(path + ".bak"))
                return;
            string folder = Path.Combine(archiveDirectory, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            if (File.Exists(path))
                File.Copy(path, Path.Combine(folder, Path.GetFileName(path)));
            if (File.Exists(path + ".bak"))
                File.Copy(path + ".bak", Path.Combine(folder, Path.GetFileName(path) + ".bak"));
        }
    }
}

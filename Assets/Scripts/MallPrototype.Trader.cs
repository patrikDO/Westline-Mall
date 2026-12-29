using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    internal enum TraderTrial { Offered, Accepted, Running, Completed, UpgradeOwned }
    internal enum TraderOffer { Switchyard, Research, Lantern, DispatchBeacon }

    public sealed partial class MallPrototype
    {
        internal const int TrialRoboticsShops = 4;
        internal const int TrialSections = 3;
        internal const int QuantumGrapplePriceCents = 30000;
        internal const int TrialResearchLabs = 6;
        internal const int ResearchTrialSections = 4;
        internal const int BetaWavePriceCents = 52000;
        internal const int BeaconReportTarget = 3;
        internal const int DispatchBeaconPriceCents = 21000;

        private readonly List<MallTenant> trialFaults = new();
        private readonly HashSet<Vector2Int> trialCells = new();
        private readonly Dictionary<MallTenant, MallServiceRobot> roamingDemonstrators = new();
        private float nextRobotEncounter;
        private TraderOffer selectedTraderOffer;

        internal TraderTrial RoboticsTrial { get; private set; }
        internal TraderTrial ResearchTrial { get; private set; }
        internal TraderTrial BeaconTrial { get; private set; }
        internal int BeaconReportsCleared { get; private set; }
        internal bool ResearchTrialSelected => selectedTraderOffer == TraderOffer.Research;
        internal bool LanternTrialSelected => selectedTraderOffer == TraderOffer.Lantern;
        internal bool BeaconTrialSelected => selectedTraderOffer == TraderOffer.DispatchBeacon;
        internal bool TargetTrader { get; private set; }
        internal int RemainingTrialFaults => trialFaults.Count;
        internal string TrialRepairGoal => $"Fix demo robot at {NextRoboticsIssue?.Shop.ShopName}  ·  {RemainingTrialFaults} left";
        internal bool QuantumGrappleUnlocked => RoboticsTrial == TraderTrial.UpgradeOwned;
        internal bool BetaWaveUnlocked => ResearchTrial == TraderTrial.UpgradeOwned;
        internal bool DispatchBeaconUnlocked => BeaconTrial == TraderTrial.UpgradeOwned;
        internal bool AnyTraderTrialRunning => RoboticsTrial == TraderTrial.Running || ResearchTrial == TraderTrial.Running;

        internal (int Shops, int Sections) CountTrialShops(ShopKind kind = ShopKind.Robotics)
        {
            trialCells.Clear();
            int count = 0;
            foreach (var tenant in leases)
            {
                if (tenant.Shop.Kind != kind || Phase == DayPhase.Trading && tenant.Shop.OnStrike)
                    continue;
                count++;
                trialCells.Add(layout.CellAt(tenant.Bay.ShopOrigin.position));
            }
            return (count, trialCells.Count);
        }

        internal bool TryTraderDeal()
        {
            if (progression.Tier < 4 || !Recruiting || ResearchTrialSelected && !progression.MesmerizerBuilt)
                return false;
            if (LanternTrialSelected)
                return TryLanternDeal();
            if (BeaconTrialSelected)
                return TryBeaconDeal();
            bool research = ResearchTrialSelected;
            var stage = research ? ResearchTrial : RoboticsTrial;
            int price = research ? BetaWavePriceCents : QuantumGrapplePriceCents;
            if (stage == TraderTrial.Offered)
                SetTrialStage(research, TraderTrial.Accepted);
            else if (stage == TraderTrial.Completed && CashCents >= price)
            {
                CashCents -= price;
                SetTrialStage(research, TraderTrial.UpgradeOwned);
                RefreshProgression();
                RefreshLedger();
            }
            else
                return false;

            SavePlanningCheckpoint();
            return true;
        }

        internal void SelectResearchTrial(bool research) => selectedTraderOffer =
            research && progression.MesmerizerBuilt ? TraderOffer.Research : TraderOffer.Switchyard;

        internal void SelectLanternTrial() => selectedTraderOffer = TraderOffer.Lantern;

        internal void SelectBeaconTrial() => selectedTraderOffer = TraderOffer.DispatchBeacon;

        private bool TryBeaconDeal()
        {
            if (!progression.ReliefGuardHired)
                return false;
            if (BeaconTrial == TraderTrial.Offered)
                BeaconTrial = TraderTrial.Accepted;
            else if (BeaconTrial == TraderTrial.Completed && CashCents >= DispatchBeaconPriceCents)
            {
                CashCents -= DispatchBeaconPriceCents;
                BeaconTrial = TraderTrial.UpgradeOwned;
                RefreshProgression();
                RefreshLedger();
            }
            else
                return false;

            SavePlanningCheckpoint();
            return true;
        }

        private void RecordBeaconResponse()
        {
            if (BeaconTrial != TraderTrial.Accepted)
                return;
            if (++BeaconReportsCleared == BeaconReportTarget)
                BeaconTrial = TraderTrial.Completed;
        }

        private static bool IsValidBeaconCheckpoint(MallCheckpoint checkpoint)
        {
            if (checkpoint.BeaconTrial != TraderTrial.Offered && !checkpoint.Progression.ReliefGuardHired)
                return false;
            return checkpoint.BeaconTrial switch
            {
                TraderTrial.Offered => checkpoint.BeaconReportsCleared == 0,
                TraderTrial.Accepted => checkpoint.BeaconReportsCleared is >= 0 and < BeaconReportTarget,
                TraderTrial.Completed or TraderTrial.UpgradeOwned => checkpoint.BeaconReportsCleared == BeaconReportTarget,
                _ => false
            };
        }

        private void SetTrialStage(bool research, TraderTrial stage)
        {
            if (research)
                ResearchTrial = stage;
            else
                RoboticsTrial = stage;
        }

        private void StartTraderTrial()
        {
            if (RoboticsFault != null || AnyTraderTrialRunning)
                return;
            if (RoboticsTrial == TraderTrial.Accepted &&
                StartTrialWhenReady(ShopKind.Robotics, TrialRoboticsShops, TrialSections))
                RoboticsTrial = TraderTrial.Running;
            else if (ResearchTrial == TraderTrial.Accepted &&
                StartTrialWhenReady(ShopKind.ResearchLab, TrialResearchLabs, ResearchTrialSections))
                ResearchTrial = TraderTrial.Running;
        }

        private bool StartTrialWhenReady(ShopKind kind, int shops, int sections)
        {
            var available = CountTrialShops(kind);
            if (available.Shops < shops || available.Sections < sections)
                return false;
            trialCells.Clear();
            foreach (var tenant in leases)
            {
                if (tenant.Shop.Kind != kind || tenant.Shop.OnStrike ||
                    !trialCells.Add(layout.CellAt(tenant.Bay.ShopOrigin.position)))
                    continue;
                trialFaults.Add(tenant);
                tenant.Shop.DemoRobot.SetStatus(true, false);
                if (trialFaults.Count == sections)
                    break;
            }
            return true;
        }

        private void ClearTrialFault(MallTenant tenant)
        {
            if (roamingDemonstrators.Remove(tenant, out var demonstrator) && demonstrator != null)
                Destroy(demonstrator.gameObject);
            if (trialFaults.Remove(tenant) && trialFaults.Count == 0)
            {
                SetTrialStage(ResearchTrial == TraderTrial.Running, TraderTrial.Completed);
                lastDemoFaultDay = Day;
            }
        }

        private void DeployTrialRobots()
        {
            foreach (var tenant in trialFaults)
            {
                var robot = MallServiceRobot.Spawn(tenant, layout, art);
                if (robot != null)
                    roamingDemonstrators.Add(tenant, robot);
            }
        }

        private void ParkTrialRobots()
        {
            foreach (var robot in roamingDemonstrators.Values)
                if (robot != null)
                    Destroy(robot.gameObject);
            roamingDemonstrators.Clear();
        }

        private void UpdateRobotEncounters()
        {
            if (Phase != DayPhase.Trading || roamingDemonstrators.Count == 0 || Time.time < nextRobotEncounter)
                return;
            nextRobotEncounter = Time.time + 0.4f;

            foreach (var robot in roamingDemonstrators.Values)
            {
                if (robot == null)
                    continue;
                foreach (var visitor in visitors)
                    if (visitor != null && visitor.NoticeRobot(robot))
                        break;
            }
        }
    }
}

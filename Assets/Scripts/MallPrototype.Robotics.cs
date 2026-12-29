using System;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const int RoboticsShopsForFault = 3;
        private const int DemoCooldownDays = 3;
        private int lastDemoFaultDay;

        private const int MaxHotCells = 3;
        internal int HotCells { get; private set; }
        private float robotAlertUntil, hotSwapUntil;
        internal bool HotSwapAvailable => progression.JetFistsBuilt && progression.GuardRadioBuilt &&
            HotCells < MaxHotCells && NextRoboticsIssue != null;

        internal string RobotNotice
        {
            get
            {
                if (ServiceActive) return $"Service · {ServiceBlock} · {ServiceLeft}s · {ServiceLabel}";
                if (Time.time < serviceNoteUntil && Phase == DayPhase.Trading) return serviceNote;
                if (PatchShield || PatchReady && Time.time < patchGreeting) return patchNotice;
                if (Time.time < hotSwapUntil) return "Jet Fists   ·   3 boosted blasts";
                if (!HotSwapAvailable && !CanChargePatch || Phase is not (DayPhase.Trading or DayPhase.Ready) || NightActive)
                    return null;
                if (TechnicianRepairing && technician.Assignment == RoboticsFault?.Shop.DemoRobot)
                    return $"Technician   ·   {technician.SecondsLeft}s to recalibrate";
                return Time.time < robotAlertUntil ? "Robot fault   ·   Tab / Waypoints" : null;
            }
        }

        internal MallDemoRobot TargetRoboticsDemo { get; private set; }
        internal MallTenant RoboticsFault { get; private set; }
        internal MallTenant NextRoboticsIssue => RoboticsFault ?? (trialFaults.Count > 0 ? trialFaults[0] : null);
        internal bool CanResetDemo => RadioEquipped || MesmerizerEquipped;

        private static MallDemoRobot DemonstratorAt(Collider collider)
        {
            if (collider.TryGetComponent<MallServiceRobot>(out var serviceRobot))
                return serviceRobot.Tenant.Shop.DemoRobot;
            return collider.GetComponent<MallDemoRobot>();
        }

        private void CheckRoboticDemonstrations()
        {
            foreach (var lease in leases)
                if (lease != RoboticsFault && !trialFaults.Contains(lease) && lease.Shop.DemoRobot != null)
                    lease.Shop.DemoRobot.SetStatus(false, false);

            StartTraderTrial();
            if (AnyTraderTrialRunning)
            {
                DeployTrialRobots();
                return;
            }
            if (RoboticsFault != null ||
                lastDemoFaultDay > 0 && Day - lastDemoFaultDay < DemoCooldownDays)
                return;

            var robotics = leases.FindAll(lease => lease.Shop.Kind == ShopKind.Robotics && !lease.Shop.OnStrike);
            if (robotics.Count < RoboticsShopsForFault)
                return;

            int index = Mathf.Abs(Day % robotics.Count + demand.Seed % robotics.Count) % robotics.Count;
            RoboticsFault = robotics[index];
            lastDemoFaultDay = Day;
            RoboticsFault.Shop.DemoRobot.SetStatus(true, false);
            robotAlertUntil = Time.time + 8f;
        }

        internal bool ResolveRoboticsFault(MallDemoRobot robot, bool reset)
        {
            if (Phase is not (DayPhase.Trading or DayPhase.Ready) || robot == null || !robot.Faulted ||
                reset && !CanResetDemo && !IsServiceTarget(robot))
                return false;

            var affected = RoboticsFault?.Shop.DemoRobot == robot ? RoboticsFault :
                trialFaults.Find(tenant => tenant.Shop.DemoRobot == robot);
            if (affected == null)
                return false;
            // The technician and the park action restore checkout without harvesting a cell.
            if (reset && CanChargePatch) ChargePatch();
            if (reset && HotSwapAvailable)
            {
                HotCells = MaxHotCells;
                hotSwapUntil = Time.time + 3.5f;
                displayedCharge = -1;
            }
            robot.SetStatus(false, !reset);
            if (IsServiceTarget(robot)) EndService(reset);
            mallAudio.PlayDemoRepair(robot.transform.position);
            if (affected == RoboticsFault)
            {
                RoboticsFault = null;
                technician?.Cancel();
            }
            else
                ClearTrialFault(affected);
            lastDemoFaultDay = Day;
            RefreshProgression();
            SavePlanningCheckpoint();
            return true;
        }

        private void AddSpecialtyApplicant(Vector2Int grid, ShopKind kind, string series, string name, int model)
        {
            var profile = Array.Find(founderTenants, tenant => tenant.Template.Kind == kind);
            string id = FormattableString.Invariant($"{series}:{grid.x}:{grid.y}");
            tenants.Add(MallFixtures.BuildTenant(tenantGroup, art, $"{name} ({MallLayout.Label(grid)})",
                profile.Template, profile.MaxShare, model, id));
        }
    }
}

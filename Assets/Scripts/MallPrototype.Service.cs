using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const int ServiceSeconds = 45;
        private int serviceDay, servicePrize;
        private float serviceEndsAt, serviceNoteUntil;
        private string serviceNote;
        private MallTenant serviceOwner;
        private ServiceTrail serviceTrail;
        private readonly HashSet<Vector2Int> serviceBlocks = new();
        private readonly List<MallTenant> serviceShops = new();

        internal int SpareCells { get; private set; }
        internal int Boosts => HotCells + SpareCells;
        internal bool ServiceActive => serviceOwner != null && Phase == DayPhase.Trading &&
            Day == serviceDay && Time.time < serviceEndsAt;
        internal int ServiceLeft => Mathf.CeilToInt(TimeLeft(serviceEndsAt));
        internal string ServiceBlock => BlockId(MapCellAt(serviceOwner.Bay.ShopOrigin.position));
        internal bool IsServiceTarget(MallDemoRobot robot) => robot != null && ServiceActive &&
            robot == serviceOwner.Shop.DemoRobot;
        internal string ServiceLabel => servicePrize == 0 ? "Repair robot" :
            servicePrize == 1 ? "+1 spare cell" : $"+{servicePrize} spare cells";

        // One tune-up a day, even between faults. A real fault always gets first refusal.
        private MallTenant ServiceOffer(out int prize)
        {
            prize = 0;
            if (Phase != DayPhase.Trading || !PatchInstalled || Day == serviceDay || ModelsTracked || OutbreakTracked ||
                Delivery != null || ReviewingFood || VaultActive || AnyTraderTrialRunning ||
                TimeLeft(phaseEndsAt) < ServiceSeconds ||
                SpareCells >= MaxHotCells && (RoboticsFault == null || !CanChargePatch && !HotSwapAvailable))
                return null;

            serviceBlocks.Clear();
            serviceShops.Clear();
            foreach (var tenant in leases)
            {
                if (tenant.Shop.Kind == ShopKind.Robotics && !tenant.Shop.OnStrike && tenant.Shop.DemoRobot != null)
                {
                    serviceBlocks.Add(MapCellAt(tenant.Bay.ShopOrigin.position));
                    serviceShops.Add(tenant);
                }
            }
            prize = Mathf.Min(MaxHotCells - SpareCells, serviceBlocks.Count);
            if (RoboticsFault != null) return serviceShops.Contains(RoboticsFault) ? RoboticsFault : null;
            return serviceShops.Count == 0 ? null : serviceShops[(Day - 1) % serviceShops.Count];
        }

        internal string ServiceOfferText()
        {
            var target = ServiceOffer(out int reward);
            if (target == null) return null;
            var block = BlockId(MapCellAt(target.Bay.ShopOrigin.position));
            return block + "   ·   " + (reward == 0 ? "Repair robot" :
                reward == 1 ? "+1 Jet Fists cell" : $"+{reward} Jet Fists cells");
        }

        internal bool TakeService()
        {
            var target = ServiceOffer(out int reward);
            if (target == null) return false;
            serviceDay = Day;
            serviceOwner = target;
            servicePrize = reward;
            serviceEndsAt = Time.time + ServiceSeconds;
            MapVisible = true;
            CloseTablet();
            return true;
        }

        private Vector3 ServicePoint
        {
            get
            {
                var bot = serviceOwner.Shop.DemoRobot.transform;
                var point = bot.position - bot.forward * 2.12f + bot.right * .48f;
                point.y = layout.Geometry.position.y;
                return NavMesh.SamplePosition(point, out var hit, 1.15f, NavMesh.AllAreas) ? hit.position : point;
            }
        }

        private void TickService()
        {
            if (serviceOwner == null)
            {
                serviceTrail?.TickFinish();
                return;
            }
            if (!ServiceActive || serviceOwner.Shop == null || serviceOwner.Shop.OnStrike ||
                serviceOwner.Shop.DemoRobot == null)
            {
                EndService(false);
                return;
            }
            serviceTrail ??= new ServiceTrail(layout.Geometry, art);
            serviceTrail.Show(this, ServicePoint, serviceOwner.Shop.DemoRobot.transform.position, servicePrize);
        }

        internal bool ServiceDemo(MallDemoRobot robot)
        {
            if (!IsServiceTarget(robot)) return false;
            if (robot.Faulted) return ResolveRoboticsFault(robot, true);
            robot.SetStatus(false, false);
            mallAudio.PlayDemoRepair(robot.transform.position);
            EndService(true);
            return true;
        }

        internal void HandBackService() => EndService(false);

        private void EndService(bool completed)
        {
            if (serviceOwner == null) return;
            if (completed && ServiceActive)
            {
                SpareCells = Mathf.Min(MaxHotCells, SpareCells + servicePrize);
                displayedCharge = -1;
                serviceNote = $"Jet Fists   ·   Boost ×{Boosts}";
                serviceTrail?.Finish(serviceOwner.Shop.DemoRobot.transform.position);
            }
            else
            {
                serviceNote = "Service run ended";
                serviceTrail?.Hide();
            }
            serviceNoteUntil = Time.time + 4f;
            serviceOwner = null;
            serviceEndsAt = 0;
            servicePrize = 0;
        }

        private void SaveService(MallCheckpoint save)
        {
            save.SpareCells = SpareCells;
            save.ServiceDay = serviceDay;
            if (!ServiceActive) return;
            save.ServiceLeft = Mathf.Min(ServiceSeconds, TimeLeft(serviceEndsAt));
            save.ServiceTenant = serviceOwner.TenantId;
            save.ServicePrize = servicePrize;
        }

        private static bool ValidService(MallCheckpoint save, HashSet<string> leased)
        {
            if (save.SpareCells is < 0 or > MaxHotCells || save.ServiceDay < 0 || save.ServiceDay > save.Day ||
                !ValidTimer(save.ServiceLeft) || save.ServiceLeft > ServiceSeconds ||
                save.ServicePrize < 0 || save.ServicePrize > MaxHotCells - save.SpareCells) return false;
            if (save.ServiceDay == 0 && save.SpareCells > 0) return false;
            if (save.ServiceDay > 0 && (save.Version < MallCheckpoint.HotSwapVersion ||
                save.ProtectedBlocks is not { Length: > 0 } || !save.Progression.JetShoesBuilt ||
                !save.Progression.GuardRadioBuilt)) return false;
            if (save.ServiceLeft == 0) return string.IsNullOrEmpty(save.ServiceTenant) && save.ServicePrize == 0;
            return save.ServiceDay == save.Day && save.Live?.Phase == MallCheckpoint.LivePhase.Trading &&
                save.ServiceLeft <= save.Live.SecondsLeft + .01f && (save.ServicePrize > 0 ||
                    save.SpareCells == MaxHotCells && !string.IsNullOrEmpty(save.RoboticsReportTenantId)) &&
                save.RoboticsTrial != TraderTrial.Running && save.ResearchTrial != TraderTrial.Running &&
                leased.Contains(save.ServiceTenant) && (string.IsNullOrEmpty(save.RoboticsReportTenantId) ||
                    save.RoboticsReportTenantId == save.ServiceTenant);
        }

        private void RestoreService(MallCheckpoint save)
        {
            SpareCells = save.SpareCells;
            serviceDay = save.ServiceDay;
            if (save.ServiceLeft <= 0) return;
            serviceOwner = leases.Find(t => t.TenantId == save.ServiceTenant && t.Shop.Kind == ShopKind.Robotics &&
                t.Shop.DemoRobot != null && !t.Shop.OnStrike);
            if (serviceOwner == null) return;
            serviceEndsAt = Time.time + save.ServiceLeft;
            servicePrize = save.ServicePrize;
        }
    }
}

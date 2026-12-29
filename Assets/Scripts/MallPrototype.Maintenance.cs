using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private MallMaintenanceTechnician technician;
        private float nextTechnicianDispatchAt;

        internal bool CanHireTechnician => progression.Tier >= 4 && progression.ContractorHired &&
            !progression.TechnicianHired && leases.Exists(tenant => tenant.Shop.Kind == ShopKind.Robotics);
        internal bool TechnicianResponding => technician?.Assignment != null;
        internal bool TechnicianRepairing => technician?.Repairing == true;

        private bool StartTechnician()
        {
            var home = office.Annex.Facilities.TransformPoint(new Vector3(1.43f, 0, 4.43f));
            technician ??= new MallMaintenanceTechnician(layout, art, home);
            return technician.Enlist();
        }

        internal bool TryHireTechnician()
        {
            if (Phase != DayPhase.Ready || !CanHireTechnician || CashCents < MallProgression.TechnicianPriceCents ||
                !StartTechnician())
                return false;

            CashCents -= MallProgression.TechnicianPriceCents;
            progression.HireTechnician();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        private void UpdateTechnician()
        {
            if (!progression.TechnicianHired || technician == null)
                return;

            var previous = technician.Assignment;
            bool wasRepairing = technician.Repairing;
            var routine = RoboticsFault != null && !trialFaults.Contains(RoboticsFault) ? RoboticsFault.Shop.DemoRobot : null;
            if (previous != null && previous != routine)
                technician.Cancel();
            bool canRepair = Phase is DayPhase.Trading or DayPhase.Ready;
            if (canRepair && routine != null && technician.Assignment == null && Time.time >= nextTechnicianDispatchAt)
            {
                nextTechnicianDispatchAt = Time.time + 4f;
                technician.Dispatch(routine);
            }
            var finished = technician.Tick(canRepair, IsServiceTarget(routine));
            if (finished != null && finished == routine && ResolveRoboticsFault(finished, reset: false))
                return;
            if (previous != technician.Assignment || wasRepairing != technician.Repairing)
                RefreshProgression();
        }
    }
}

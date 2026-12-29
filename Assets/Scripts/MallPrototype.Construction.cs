namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int LightingRetrofitPriceCents = 3400;
        private const int LightingRetrofitSavingCents = 50;

        internal bool TargetContractor { get; private set; }
        internal bool HasHardwareStore => leases.Exists(tenant => tenant.Shop.Kind == ShopKind.Hardware);
        internal int LightingSavingPerSection => System.Math.Min(LightingRetrofitSavingCents, dailySectionCostCents);

        internal bool TryHireContractor()
        {
            if (Phase is DayPhase.Foreclosed or DayPhase.Unavailable || progression.ContractorHired ||
                !HasHardwareStore || CashCents < MallProgression.ContractorPriceCents)
                return false;

            CashCents -= MallProgression.ContractorPriceCents;
            progression.HireContractor();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal bool TryRaiseRetailCeilings()
        {
            if (Phase != DayPhase.Ready || !progression.ContractorHired || progression.CeilingsRaised ||
                CashCents < MallProgression.CeilingPriceCents)
                return false;

            layout.RaiseRetailCeilings();
            CashCents -= MallProgression.CeilingPriceCents;
            progression.RaiseCeilings();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal bool TryFitSecurityCameras()
        {
            if (Phase != DayPhase.Ready || !progression.CeilingsRaised || !HasSecurityPractice ||
                progression.SecurityCamerasInstalled || CashCents < MallProgression.SecurityCameraPriceCents)
                return false;

            layout.InstallRetailCameras();
            progression.RecordCameraInstallation();
            CashCents -= MallProgression.SecurityCameraPriceCents;
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal bool TryInstallEfficientLighting()
        {
            if (Phase != DayPhase.Ready || !progression.ContractorHired || progression.EfficientLightingInstalled ||
                CashCents < LightingRetrofitPriceCents)
                return false;

            CashCents -= LightingRetrofitPriceCents;
            progression.RecordLightingRetrofit();
            UpdateTradingLighting();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }
    }
}

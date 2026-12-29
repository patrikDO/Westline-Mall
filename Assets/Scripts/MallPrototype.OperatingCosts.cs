using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    [Serializable]
    internal struct MallOperatingBill
    {
        public int BaseCents;
        public int SectionsCents;
        public int BaysCents;
        public int WagesCents;
        public int ServicesCents;
        public int ExtendedHoursCents;

        internal int TotalCents => BaseCents + SectionsCents + BaysCents + WagesCents + ServicesCents + ExtendedHoursCents;

        internal bool Matches(int total) => BaseCents >= 0 && SectionsCents >= 0 && BaysCents >= 0 && WagesCents >= 0 &&
            ServicesCents >= 0 && ExtendedHoursCents >= 0 &&
            (long)BaseCents + SectionsCents + BaysCents + WagesCents + ServicesCents + ExtendedHoursCents == total;
    }

    public sealed partial class MallPrototype
    {
        private const int ReducedPowerAfterDays = 2;
        private const int RestrictedExpansionAfterDays = 3;
        private const int ForeclosureAfterDays = 5;
        private const int DepositBatchSize = 5;
        internal const int ExtendedTradingSeconds = 60;
        private const int ExtendedCostPerSection = 75;

        [SerializeField, Min(0)] private int dailyBaseCostCents = 200;
        [SerializeField, Min(0)] private int dailySectionCostCents = 200;
        [SerializeField, Min(0)] private int dailyShopCostCents = 75;
        [SerializeField, Min(0)] private int dailyAccountantWageCents = 200;
        [SerializeField, Min(0)] private int dailyAnalystWageCents = 200;
        [SerializeField, Min(0)] private int dailyGuardWageCents = 200;
        [SerializeField, Min(0)] private int dailyCoordinatorWageCents = 200;
        [SerializeField, Min(0)] private int dailyAnchorUtilitiesCents = 500;
        [SerializeField, Min(0)] private int dailyInvestigatorWageCents = 200;
        [SerializeField, Min(0)] private int dailyCollectionsClerkWageCents = 200;
        [SerializeField, Min(0)] private int dailyTechnicianWageCents = 200;
        [SerializeField, Min(0)] private int dailyCameraServiceCents = 100;
        [SerializeField, Min(0)] private int dailySecurityChiefWageCents = 200;

        private MallOperatingBill? closingBill;
        private readonly HashSet<ShopSlot> baysUsedToday = new();
        private int lastOperatingBillCents;
        private Light mallKeyLight;
        private float normalKeyIntensity;
        private Color normalAmbient;

        internal int ArrearsCents { get; private set; }
        internal int DaysInArrears { get; private set; }
        internal bool ExtendedHours { get; private set; }
        internal float TradingDuration => tradingSeconds + (ExtendedHours ? ExtendedTradingSeconds : 0);
        internal int ExtendedHoursCost => layout.SectionCount * ExtendedCostPerSection;
        internal int DailyBayCostCents => dailyShopCostCents;
        internal bool PowerReduced => DaysInArrears >= ReducedPowerAfterDays;
        private float PowerBrightness => PowerReduced ? 0.48f : 1f;
        internal bool ExpansionPermitted => DaysInArrears < RestrictedExpansionAfterDays && Phase != DayPhase.Foreclosed;
        internal MallOperatingBill CurrentBillEstimate => closingBill ?? EstimateOperatingBill();
        internal int OperatingBillCents => !Collecting && Phase is DayPhase.Ready or DayPhase.Foreclosed ? lastOperatingBillCents :
            CurrentBillEstimate.TotalCents;
        private int UtilitiesPerSection => dailySectionCostCents -
            (progression.EfficientLightingInstalled ? LightingSavingPerSection : 0);

        internal int ExpansionUpkeep(ExpansionKind kind) => UtilitiesPerSection + (ExtendedHours ? ExtendedCostPerSection : 0) +
            (kind switch
            {
                ExpansionKind.Anchor => dailyAnchorUtilitiesCents,
                ExpansionKind.PlayCenter => PlayCenterUpkeepCents,
                ExpansionKind.ExpoHall => ExpoHallUpkeepCents,
                ExpansionKind.TransitLobby => TransitUpkeepCents,
                _ => 0
            });

        private MallOperatingBill EstimateOperatingBill() => new()
        {
            BaseCents = dailyBaseCostCents,
            SectionsCents = layout.SectionCount * UtilitiesPerSection,
            BaysCents = (Phase is DayPhase.Trading or DayPhase.Closing ? baysUsedToday.Count : leases.Count) * dailyShopCostCents,
            WagesCents = (progression.AccountantHired ? dailyAccountantWageCents : 0) +
                (progression.AnalystHired ? dailyAnalystWageCents : 0) + (progression.GuardHired ? dailyGuardWageCents : 0) +
                (progression.ReliefGuardHired ? dailyGuardWageCents : 0) +
                (progression.CoordinatorHired ? dailyCoordinatorWageCents : 0) +
                (progression.InvestigatorHired ? dailyInvestigatorWageCents : 0) +
                (progression.CollectionsClerkHired ? dailyCollectionsClerkWageCents : 0) +
                (progression.TechnicianHired ? dailyTechnicianWageCents : 0) +
                (progression.SecurityChiefHired ? dailySecurityChiefWageCents : 0),
            ServicesCents = anchorCells.Count * dailyAnchorUtilitiesCents +
                playCenters.Count * PlayCenterUpkeepCents +
                expoHalls.Count * ExpoHallUpkeepCents +
                transitLobbies.Count * TransitUpkeepCents +
                (progression.SecurityCamerasInstalled ? dailyCameraServiceCents : 0),
            ExtendedHoursCents = ExtendedHours ? ExtendedHoursCost : 0
        };

        internal bool SetExtendedHours(bool extended)
        {
            if (!progression.AnalystHired || Phase != DayPhase.Ready || ExtendedHours == extended)
                return false;
            ExtendedHours = extended;
            SavePlanningCheckpoint();
            return true;
        }

        internal bool TryEnableDirectDeposits()
        {
            if (Phase != DayPhase.Ready || !progression.CoordinatorHired || progression.DirectDepositsEnabled ||
                CashCents < MallProgression.DirectDepositPriceCents)
                return false;

            CashCents -= MallProgression.DirectDepositPriceCents;
            progression.EnableDirectDeposits();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        private void CategorizeSettlement()
        {
            officeSettlementQueue.Clear();
            depositQueue.Clear();
            foreach (var tenant in settlementQueue)
            {
                if (progression.DirectDepositsEnabled && !tenant.HasPaymentDispute)
                    depositQueue.Enqueue(tenant);
                else
                    officeSettlementQueue.Add(tenant);
            }
        }

        private void ProcessAutomaticPayments()
        {
            if (depositQueue.Count > 0)
            {
                int count = Mathf.Min(DepositBatchSize, depositQueue.Count);
                for (int i = 0; i < count; i++)
                    ApplyPayout(depositQueue.Dequeue(), automatic: true);
                nextAutomaticCollection = Time.time + 0.25f;
                UpdateAfterPayouts();
                return;
            }
            var front = settlementLine[0];
            if (CanCollect(front) && !front.HasPaymentDispute &&
                office.ProgressionStations.Accountant.AcceptEnvelope(front) && TryCollect(front, automatic: true))
                nextAutomaticCollection = Time.time + 0.75f;
        }

        private void FinishSettlement()
        {
            office.SetCollections(false);
            System.Array.Clear(settlementLine, 0, settlementLine.Length);
            depositQueue.Clear();
            settlementQueue.Clear();
            officeSettlementQueue.Clear();
            AuditTarget = null;
            ClerkReviewing = false;
            MallOperatingBill settledBill = closingBill.Value;
            lastOperatingBillCents = settledBill.TotalCents;
            closingBill = null;
            int amountDue = ArrearsCents + lastOperatingBillCents;
            int paid = Mathf.Min(CashCents, amountDue);
            CashCents -= paid;
            ArrearsCents = amountDue - paid;
            DaysInArrears = ArrearsCents == 0 ? 0 : DaysInArrears + 1;
            Phase = DaysInArrears >= ForeclosureAfterDays ? DayPhase.Foreclosed : DayPhase.Ready;
            if (Phase == DayPhase.Foreclosed)
                office.SetForeclosed();
            foreach (var tenant in leases)
                tenant.ReturnAfterSettlement();
            FinishSecurityDay();
            ApplyPowerLighting();
            RecordSettledDay(settledBill);
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
        }

        private void ConfigurePowerLighting(Light keyLight)
        {
            mallKeyLight = keyLight;
            normalKeyIntensity = keyLight.intensity;
            normalAmbient = RenderSettings.ambientLight;
        }

        private void ApplyPowerLighting()
        {
            if (layout.RestrictPublicAccess(!ExpansionPermitted || mainDoorsOnlyToday) && layout.PublicDoorsOpen)
                foreach (var visitor in visitors)
                    if (visitor != null)
                        visitor.RefreshRoute();
            UpdateTradingLighting();
        }

        private void UpdateTradingLighting()
        {
            float brightness = BlackoutActive ? .16f + .14f * round : PowerBrightness;
            bool afterHours = Phase is DayPhase.Closing or DayPhase.Ready or DayPhase.Foreclosed;
            mallKeyLight.intensity = normalKeyIntensity * brightness * (afterHours ? 0.72f : 1f);
            RenderSettings.ambientLight = normalAmbient * (brightness * (afterHours ? 0.83f : 1f));
            if (BlackoutActive)
            {
                RenderSettings.ambientLight = new Color(.078f,.11f,.21f) * (1 + .48f*round);
                mallKeyLight.intensity = normalKeyIntensity * (.12f+.08f*round);
            }
            layout.SetFixtureBrightness(brightness * (afterHours ? 0.62f : 1f), progression.EfficientLightingInstalled);
            office.SetTaskLighting(BlackoutActive ? PowerBrightness : brightness);
            foreach (var center in playCenters.Values)
                center.SetOpen(!afterHours && Phase == DayPhase.Trading);
            foreach (var tenant in leases)
                tenant.Shop.SetPowerBrightness(brightness);
        }
    }
}

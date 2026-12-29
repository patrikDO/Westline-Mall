using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int KioskConstructionPriceCents = 3200;
        internal const int KioskGuests = 4;
        private ShopSlot requestedBay;
        private ShopKind requestedOperator;

        // Use the same waiting area, lease terms and bay reservations as full shops.
        internal bool InviteOperator(ShopSlot bay, ShopKind kind)
        {
            if (!CanHandleOffers || RecruitmentPaused || bay == null || !(bay.KioskOnly || bay.AnchorOnly || bay.FoodOnly) || bay.IsOccupied ||
                !bay.Allows(kind) || !progression.CanLease(kind) || !slots.Contains(bay) ||
                System.Array.Exists(offers, t => t != null && t.OfferBay == bay && t.Template.Kind != kind))
                return false;
            if (FindOffer(kind) is { } visitor)
            {
                FocusOffer(visitor);
                SelectLeaseBay(bay);
                requestedBay = null;
                return true;
            }
            if (!tenants.Exists(t => t.Template.Kind == kind && t.Shop == null && t.MaxShare >= AdvertisedShare))
                return false;
            SkipFillBay(bay);
            requestedBay = bay;
            requestedOperator = kind;
            recruitmentProgress = 1f;
            SavePlanningCheckpoint();
            return true;
        }

        private bool TryInviteOperator((bool Retail, bool Dining, bool Kiosk, bool Anchor) vacancies)
        {
            if (requestedBay == null) return false;
            if (!requestedBay.IsOccupied && !System.Array.Exists(offers, t => t != null && t.OfferBay == requestedBay))
            {
                int index = tenants.FindIndex(t => t.Template.Kind == requestedOperator && CanPresentOffer(t, vacancies));
                if (index >= 0 && PresentApplicant(index))
                {
                    FocusOffer(tenants[index]);
                    SelectLeaseBay(requestedBay);
                    requestedBay = null;
                    return true;
                }
            }
            requestedBay = null;
            return false;
        }

        private void AddKioskVisitors()
        {
            float window = lastArrivalAt - Time.time;
            if (window < 1f || sentVisitorsHome) return;
            int bonus = Mathf.CeilToInt(KioskGuests * Mathf.Clamp01(window / (TradingDuration * 0.84f)));
            arrivalsLeft += bonus;
            plannedArrivalsToday += bonus;
            dailyVisitorCapacity++;
            arrivalSpacing = Mathf.Clamp(window / arrivalsLeft, 0.35f, arrivalInterval);
            nextArrival = Mathf.Min(nextArrival, Time.time + arrivalSpacing * 0.5f);
        }

        private readonly Dictionary<(Vector2Int Cell, int Number), MallKioskPad> kioskPads = new();
        private readonly List<MallKioskPad> retailKiosks = new();

        private void RegisterKiosks(Transform root)
        {
            foreach (var pad in root.GetComponentsInChildren<MallKioskPad>())
                kioskPads.Add((pad.Cell, pad.Number), pad);
        }

        internal bool KioskPadBuilt => CourtyardCell is { } cell &&
            kioskPads.TryGetValue((cell, 1), out var courtyard) && courtyard.Built;
        internal MallKioskPad TargetKioskPad { get; private set; }

        internal int UnbuiltKiosks(Vector2Int cell)
        {
            int count = 0;
            for (int n=1; n<=4; n++)
                if (kioskPads.TryGetValue((cell,n),out var pad) && !pad.Built) count++;
            return count;
        }

        // Check the full quote again before activating any pads. Leasing remains opt-in.
        internal bool PrepareKiosks(Vector2Int cell,int quotedCount)
        {
            if (!CanManageTabletLeases || !ExpansionPermitted || progression.Tier < 2 ||
                quotedCount is < 1 or > 4 || quotedCount != UnbuiltKiosks(cell) ||
                CashCents < quotedCount * KioskConstructionPriceCents) return false;

            for (int n=1; n<=4; n++)
                if (kioskPads.TryGetValue((cell,n),out var pad) && !pad.Built)
                    ActivateKioskPad(pad);
            CashCents -= quotedCount * KioskConstructionPriceCents;
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal bool TryBuildKioskPad(MallKioskPad site = null)
        {
            if (site == null && CourtyardCell is { } cell)
                kioskPads.TryGetValue((cell, 1), out site);
            if (!Recruiting || !ExpansionPermitted || site == null || site.Built || progression.Tier < 2 ||
                !kioskPads.TryGetValue((site.Cell, site.Number), out var registered) || registered != site ||
                CashCents < KioskConstructionPriceCents)
                return false;

            ActivateKioskPad(site);
            CashCents -= KioskConstructionPriceCents;
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        private void ActivateKioskPad(MallKioskPad site)
        {
            site.BuildSlot();
            slots.Add(site.Slot);
            if (site.Cell == CourtyardCell)
                return;

            retailKiosks.Add(site);
            // Keep K1 applicant IDs stable for saves made with one pad per retail section.
            string suffix = site.Number == 1 ? "" : $"-{site.Number}";
            AddSpecialtyApplicant(site.Cell, ShopKind.JuiceKiosk, "juice" + suffix, "Niko Park", 14);
            AddSpecialtyApplicant(site.Cell, ShopKind.ShoeKiosk, "shoe-care" + suffix, "Rory Lane", 22);
        }

        private (bool Retail, bool Dining, bool Kiosk, bool Anchor) VacantBayTypes()
        {
            bool retail = false;
            bool dining = false;
            bool kiosk = false;
            bool anchor = false;
            foreach (var bay in slots)
            {
                if (bay.IsOccupied)
                    continue;
                if (bay.KioskOnly)
                    kiosk = true;
                else if (bay.AnchorOnly)
                    anchor = true;
                else if (bay.FoodOnly)
                    dining = true;
                else
                    retail = true;
                if (retail && dining && kiosk && anchor)
                    break;
            }
            return (retail, dining, kiosk, anchor);
        }

        private static bool CanPlaceApplicant(ShopKind kind, (bool Retail, bool Dining, bool Kiosk, bool Anchor) vacancy) =>
            kind switch
            {
                _ when ShopSlot.NeedsKiosk(kind) => vacancy.Kiosk,
                _ when ShopSlot.NeedsAnchor(kind) => vacancy.Anchor,
                ShopKind.Cafe => vacancy.Retail || vacancy.Dining,
                _ when ShopSlot.NeedsKitchen(kind) => vacancy.Dining,
                _ => vacancy.Retail
            };
    }
}

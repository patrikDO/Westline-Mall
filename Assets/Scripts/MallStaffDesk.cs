using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal enum OfficeRole
    {
        Accountant, Analyst, Guard, Contractor, Coordinator, Investigator, Chief, Relief, Technician, Collections, Workshop, Trader
    }

    internal sealed class MallStaffDesk : MonoBehaviour
    {
        internal OfficeRole Role { get; private set; }
        internal string Title { get; private set; }
        internal string Duty { get; private set; }
        internal string Requirement { get; private set; }
        internal int Tier { get; private set; }
        internal int Price { get; private set; }
        internal bool Staffed { get; private set; }
        internal bool IsHire => Price != 0;
        private GameObject supplies;
        private TextMesh status;
        private Transform card;

        internal static void Build(Transform furniture, MallArt art, OfficeRole role)
        {
            var desk = furniture.gameObject.AddComponent<MallStaffDesk>();
            desk.Role = role;
            (desk.Title, desk.Tier, desk.Price, desk.Duty, desk.Requirement) = role switch
            {
                OfficeRole.Accountant => ("Accountant", 1, MallProgression.AccountantPriceCents,
                    "Collects daily cuts and flags disputed payments.", "Open three shop types, then lease an accounting practice."),
                OfficeRole.Analyst => ("Market analyst", 2, MallProgression.AnalystPriceCents,
                    "Tracks demand and warns you about tomorrow's market surges.", "Lease a marketing agency."),
                OfficeRole.Guard => ("Security guard", 2, MallProgression.GuardPriceCents,
                    "Patrols the mall and responds to theft reports.", "Lease a security firm."),
                OfficeRole.Contractor => ("Contractor", 2, MallProgression.ContractorPriceCents,
                    "Installs higher ceilings, cameras and efficient lighting.", "Open a House Depot store."),
                OfficeRole.Coordinator => ("Leasing coordinator", 3, MallProgression.CoordinatorPriceCents,
                    "Signs eligible tenants using your automatic leasing rules.", "Open Common Ground Leasing."),
                OfficeRole.Investigator => ("Investigator", 3, MallProgression.InvestigatorPriceCents,
                    "Checks disputed payments for outstanding debt.", "Lease an investigation firm."),
                OfficeRole.Chief => ("Security chief", 4, MallProgression.SecurityChiefPriceCents,
                    "Coordinates automatic dispatch and controls visitor entrances.", "Hire a guard and keep a security firm."),
                OfficeRole.Relief => ("Relief guard", 4, MallProgression.ReliefGuardPriceCents,
                    "Responds to a second incident while the first guard is busy.", "Keep a security firm and hire a chief. Hire after closing."),
                OfficeRole.Technician => ("Maintenance technician", 4, MallProgression.TechnicianPriceCents,
                    "Walks to routine faults. Trader jobs are yours.", "Hire the contractor and open a robotics shop. Hire after closing."),
                OfficeRole.Collections => ("Collections clerk", 4, MallProgression.CollectionsClerkPriceCents,
                    "Your tax collector automatically checks disputes involving overdue payments.", "Keep an investigation firm, hire an investigator and enable direct deposits. Hire after closing."),
                OfficeRole.Workshop => ("Prototype desk", 1, 0,
                    "Build gadgets here, starting with the flashlight watch.", "Open a convenience, jewelry or home goods shop."),
                OfficeRole.Trader => ("Prototype trader", 4, 0,
                    "Offers special challenges and sells advanced gadget upgrades.", "The trader arrives when you reach Tier 4."),
                _ => throw new System.ArgumentOutOfRangeException(nameof(role))
            };

            var holder = desk.card = Group(furniture, "Role card", new(0, 1.15f, -0.31f));
            Block(holder, "Brass base", new(0, -0.17f, 0.02f), new(0.99f, 0.055f, 0.24f), art.Bronze);
            Block(holder, "Role plate", Vector3.zero, new(0.99f, 0.34f, 0.052f), art.Navy);
            Block(holder, "Top rule", new(0, 0.16f, -0.031f), new(0.98f, 0.022f, 0.015f), art.Bronze);
            MallOffice.Fit(art.Lettering(holder, desk.Title.ToUpperInvariant(), new(0, 0.047f, -0.034f),
                0.023f, art.Cream.color), 0.91f, 0.133f);
            desk.status = art.Lettering(holder, "", new(0, -0.072f, -0.035f), 0.016f, art.Mint.color);
            MallOffice.InteractionTarget(holder, new(1.06f, 0.43f, 0.19f));
            var kit = Group(furniture, "Employee supplies", new(-0.78f, 0.99f, 0.31f));
            desk.supplies = kit.gameObject;
            Block(kit, "Desk file", Vector3.zero, new(0.43f, 0.065f, 0.27f), art.Bronze);
            Block(kit, "Paper", new(0, 0.04f, 0), new(0.39f, 0.03f, 0.25f), art.Stone);
            Block(kit, "Pen", new(0.07f, 0.067f, 0), new(0.20f, 0.018f, 0.018f), art.Navy);
            if (!desk.IsHire)
                desk.supplies.SetActive(false);
            desk.UpdateDesk(false, false);
        }

        internal void UpdateDesk(bool active, bool equipment)
        {
            if (!IsHire)
            {
                gameObject.SetActive(!equipment);
                status.text = $"TIER {Tier}   /   LOCKED";
                return;
            }
            if (Staffed == active && status.text.Length > 0 && (card.localScale.x < 1f) == equipment)
                return;
            Staffed = active;
            supplies.SetActive(active);
            status.text = active ? "ON STAFF" : $"TIER {Tier}   /   {MallPrototype.Money(Price)}";
            MallOffice.Fit(status, .91f, .113f);
            // Slide the card beside the live console so neither target masks the other.
            card.localScale = equipment ? Vector3.one * 0.75f : Vector3.one;
            card.localPosition = equipment ? new(0.89f, 1.10f, -0.435f) : new(0, 1.15f, -0.31f);
        }
    }

    public sealed partial class MallPrototype
    {
        internal MallStaffDesk TargetStaffDesk { get; private set; }

        internal bool RoleAvailable(MallStaffDesk desk)
        {
            if (!desk.IsHire || desk.Staffed || progression.Tier < desk.Tier || Phase is DayPhase.Foreclosed or DayPhase.Unavailable)
                return false;
            return desk.Role switch
            {
                OfficeRole.Accountant => HasAccountingPractice,
                OfficeRole.Analyst => HasMarketingAgency,
                OfficeRole.Guard => HasSecurityPractice,
                OfficeRole.Contractor => HasHardwareStore,
                OfficeRole.Coordinator => HasLeasingAgency && Recruiting,
                OfficeRole.Investigator => HasInvestigationFirm && Recruiting,
                OfficeRole.Chief => ChiefHireBlocker == null,
                OfficeRole.Relief => HasSecurityPractice && progression.SecurityChiefHired && Phase == DayPhase.Ready,
                OfficeRole.Technician => CanHireTechnician && Phase == DayPhase.Ready,
                OfficeRole.Collections => CanHireCollectionsClerk && Phase == DayPhase.Ready,
                _ => false
            };
        }

        internal bool HireAtDesk(MallStaffDesk desk) => RoleAvailable(desk) && desk.Role switch
        {
            OfficeRole.Accountant => TryHireAccountant(),
            OfficeRole.Analyst => TryHireMarketAnalyst(),
            OfficeRole.Guard => TryHireGuard(),
            OfficeRole.Contractor => TryHireContractor(),
            OfficeRole.Coordinator => TryHireLeasingCoordinator(),
            OfficeRole.Investigator => TryHireInvestigator(),
            OfficeRole.Chief => TryHireSecurityChief(),
            OfficeRole.Relief => TryHireReliefGuard(),
            OfficeRole.Technician => TryHireTechnician(),
            OfficeRole.Collections => TryHireCollectionsClerk(),
            _ => false
        };
    }
}

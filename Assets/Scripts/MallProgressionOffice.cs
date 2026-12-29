using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallProgressionOffice
    {
        private const float DeskActionSeconds = 0.72f;
        private TextMesh tier;
        private TextMesh checklist;
        private TextMesh recipe;
        private TextMesh account;
        private TextMesh forecast;
        private TextMesh security;
        private TextMesh workOrder;
        private TextMesh investigation;
        internal MallAccountant Accountant { get; private set; }
        private MallPersonVisual analyst;
        private MallPersonVisual collectionsClerk;
        private bool clerkReviewing;
        private GameObject contractor;
        private GameObject coordinator;
        private GameObject trader;
        private GameObject depositTerminal;
        private TextMesh leasingMode;
        private GameObject investigator;
        private GameObject securityChief;
        private TextMesh securityMode;
        private MallPrototypeDisplay prototypes;
        private float analystActionUntil;

        public Collider PrototypeTarget { get; private set; }
        public Collider ChecklistTarget { get; private set; }
        public Collider AccountantTarget { get; private set; }
        public Collider AnalystTarget { get; private set; }
        public Collider SecurityTarget { get; private set; }
        public Collider ContractorTarget { get; private set; }
        internal Collider CoordinatorTarget { get; private set; }
        public Collider TraderTarget { get; private set; }
        public Collider InvestigatorTarget { get; private set; }
        internal Vector3 ChecklistApproach { get; private set; }
        internal Vector3 PrototypeApproach { get; private set; }
        internal Vector3 AccountantApproach { get; private set; }
        internal string ChecklistText => checklist.text;

        public static MallProgressionOffice Build(Transform office, MallOfficeAnnex annex, MallArt art)
        {
            var station = new MallProgressionOffice();
            station.prototypes = MallPrototypeDisplay.Build(annex.Workshop, art);
            var board = Group(office, "Tier checklist", new(0, 2.08f, 5.23f), 0f);
            station.ChecklistApproach = office.TransformPoint(new Vector3(0, 0, 1.9f));
            Block(board, "Checklist frame", Vector3.zero, new(4.75f, 2.56f, 0.11f), art.Ink);
            Block(board, "Checklist paper", new(0, 0, -0.063f), new(4.57f, 2.38f, 0.025f), art.Cream);
            station.tier = art.Lettering(board, "", new(-2.02f, 0.79f, -0.08f), 0.062f, art.Teal.color, TextAnchor.MiddleLeft);
            Block(board, "Checklist divider", new(0, 0.52f, -0.08f), new(4.02f, 0.025f, 0.016f), art.Navy);
            station.checklist = art.Lettering(board, "", new(-2.02f, -0.267f, -0.08f), 0.035f, art.Ink.color, TextAnchor.MiddleLeft);
            station.ChecklistTarget = MallOffice.InteractionTarget(board, new(4.78f, 2.59f, 0.19f));

            Desk(annex.Workshop, art, "Future workbench", new(-0.54f, 0, 3.78f), OfficeRole.Workshop);
            Desk(annex.Trader, art, "Trader counter", new(0, 0, 2.33f), OfficeRole.Trader);
            var prototype = Desk(annex.Workshop, art, "Prototype desk", new(-0.54f, 0, 3.78f));
            station.PrototypeApproach = prototype.TransformPoint(new Vector3(0, 0, -1.5f));
            Block(prototype, "Workbench mat", new(0, 0.965f, 0), new(1.35f, 0.018f, 0.58f), art.Teal);
            Block(prototype, "Parts tray", new(-0.83f, 0.99f, 0.16f), new(0.35f, 0.08f, 0.31f), art.Ink);
            var recipeCard = Group(prototype, "Recipe display", new(0.04f, 1.48f, 0.14f));
            Block(recipeCard, "Recipe card", Vector3.zero, new(2.35f, 0.93f, 0.1f), art.Ink);
            art.Lettering(recipeCard, "PROTOTYPE DESK", new(0, 0.28f, -0.057f), 0.033f, art.Mint.color);
            station.recipe = art.Lettering(recipeCard, "", new(-1.055f, -0.10f, -0.058f), 0.022f, art.Cream.color, TextAnchor.MiddleLeft);
            station.PrototypeTarget = MallOffice.InteractionTarget(recipeCard, new(2.26f, 1.05f, 0.18f));

            ToolRack(annex.Workshop, art);
            var accountDesk = Desk(annex.Accounting, art, "Accountant desk", new(0, 0, 3.44f), OfficeRole.Accountant);
            station.AccountantApproach = accountDesk.TransformPoint(new Vector3(0, 0, -1.5f));
            Block(accountDesk, "Receipts tray", new(0.78f, 1.002f, 0.05f), new(0.46f, 0.10f, 0.35f), art.Cream);
            Block(accountDesk, "Ledger", new(-0.67f, 0.98f, 0.18f), new(0.46f, 0.046f, 0.34f), art.Teal);
            var nameplate = Group(accountDesk, "Accountant console", new(-0.34f, 1.178f, -0.16f));
            nameplate.localScale = Vector3.one * 0.85f;
            Block(nameplate, "Desk nameplate", Vector3.zero, new(1.84f, 0.52f, 0.19f), art.Ink);
            art.Lettering(nameplate, "ACCOUNTANT", new(0, 0.10f, -0.105f), 0.036f, art.Mint.color);
            station.account = art.Lettering(nameplate, "", new(0, -0.10f, -0.105f), 0.027f, art.Cream.color);
            station.AccountantTarget = MallOffice.InteractionTarget(nameplate, new(1.93f, 0.70f, 0.29f));

            var staff = MallPeople.Build(Group(accountDesk, "Accountant", new(0.81f, 0, 1.10f), 180f), art, false);
            staff.Dress(3, art.Jackets[5], art.Skin[1]);
            station.Accountant = new MallAccountant(staff, art);
            var terminal = Group(accountDesk, "Direct deposit terminal", new(-1.52f, 0.035f, 0.16f));
            Block(terminal, "Terminal stand", new(0, 0.48f, 0), new(0.34f, 0.96f, 0.24f), art.Ink);
            Block(terminal, "Terminal display", new(0, 1.04f, 0), new(0.60f, 0.28f, 0.15f), art.Teal);
            art.Lettering(terminal, "DEPOSITS", new(0, 1.04f, -0.081f), 0.016f, art.Mint.color);
            station.depositTerminal = terminal.gameObject;
            station.depositTerminal.SetActive(false);

            var analystDesk = Desk(annex.Marketing, art, "Market analyst desk", new(-1.31f, 0, 4.40f), OfficeRole.Analyst);
            Block(analystDesk, "Forecast clipboard", new(0.83f, 0.971f, -0.09f), new(0.41f, 0.045f, 0.34f), art.Cream);
            var forecastStand = Group(analystDesk, "Market forecast", new(-0.23f, 1.31f, -0.10f));
            forecastStand.localScale = Vector3.one * 0.85f;
            Block(forecastStand, "Forecast frame", Vector3.zero, new(2.22f, 0.83f, 0.13f), art.Ink);
            art.Lettering(forecastStand, "MARKET ANALYST", new(0, 0.23f, -0.075f), 0.033f, art.Mint.color);
            station.forecast = art.Lettering(forecastStand, "", new(0, -0.13f, -0.075f), 0.026f, art.Cream.color);
            station.AnalystTarget = MallOffice.InteractionTarget(forecastStand, new(2.29f, 0.90f, 0.22f));
            var researcher = MallPeople.Build(Group(analystDesk, "Market analyst", new(1.15f, 0, 0.79f), 180f), art, false);
            researcher.Dress(4, art.Jackets[2], art.Skin[3]);
            station.analyst = researcher;
            researcher.gameObject.SetActive(false);

            var dispatch = Desk(annex.Security, art, "Dispatch desk", new(0, 0, 4.47f), OfficeRole.Chief);
            Desk(annex.Security, art, "Patrol cubicle", new(-2.70f, 0, 1.49f), OfficeRole.Guard, -90f);
            Desk(annex.Security, art, "Relief cubicle", new(2.70f, 0, 1.49f), OfficeRole.Relief, 90f);
            var securityBoard = Group(dispatch, "Security log", new(-0.39f, 1.32f, -0.04f));
            securityBoard.localScale = Vector3.one * 0.71f;
            Block(securityBoard, "Security frame", Vector3.zero, new(2.28f, 1.02f, 0.10f), art.Ink);
            art.Lettering(securityBoard, "SECURITY LOG", new(0, 0.27f, -0.057f), 0.035f, art.Mint.color);
            station.security = art.Lettering(securityBoard, "", new(0, -0.12f, -0.057f), 0.027f, art.Cream.color);
            station.SecurityTarget = MallOffice.InteractionTarget(securityBoard, new(2.29f, 1.03f, 0.16f));
            var mode = Group(dispatch, "Security dispatch mode", new(0, 0.71f, -0.46f));
            Block(mode, "Dispatch mode plate", Vector3.zero, new(1.48f, 0.27f, 0.077f), art.Ink);
            station.securityMode = art.Lettering(mode, "MANUAL DISPATCH", new(0, 0, -0.044f), 0.021f, art.Cream.color);
            mode.gameObject.SetActive(false);
            var chief = MallPeople.Build(Group(dispatch, "Security chief", new(1.04f, 0, 0.90f), 180f), art, false);
            chief.Dress(2, art.Ink, art.Skin[4]);
            Block(chief.Uniform, "Chief insignia", new(-0.112f, 1.216f, 0.165f), new(0.115f, 0.069f, 0.02f), art.Mustard);
            station.securityChief = chief.gameObject;
            station.securityChief.SetActive(false);

            ToolRack(annex.Facilities, art);
            var counter = Desk(annex.Facilities, art, "Construction counter", new(-1.60f, 0, 3.76f), OfficeRole.Contractor);
            Desk(annex.Facilities, art, "Maintenance cubicle", new(1.33f, 0, 3.25f), OfficeRole.Technician);
            var workBoard = Group(counter, "Contractor work orders", new(-0.35f, 1.36f, -0.12f));
            workBoard.localScale = Vector3.one * 0.72f;
            Block(workBoard, "Work order frame", Vector3.zero, new(2.33f, 1.12f, 0.10f), art.Ink);
            art.Lettering(workBoard, "CONTRACTOR", new(0, 0.37f, -0.059f), 0.036f, art.Mustard.color);
            station.workOrder = art.Lettering(workBoard, "", new(0, -0.14f, -0.059f), 0.026f, art.Cream.color);
            station.ContractorTarget = MallOffice.InteractionTarget(workBoard, new(2.38f, 1.14f, 0.16f));
            var builder = MallPeople.Build(Group(counter, "Contractor", new(1.04f, 0, 1.1f), 180f), art, false);
            builder.Dress(3, art.Mustard, art.Skin[4]);
            station.contractor = builder.gameObject;
            station.contractor.SetActive(false);

            var coordinatorDesk = Desk(annex.Leasing, art, "Leasing coordinator cubicle", new(0, 0, 3.44f), OfficeRole.Coordinator);
            Block(coordinatorDesk, "Cubicle divider", new(-1.15f, 0.85f, 0.53f), new(0.12f, 1.70f, 1.60f), art.Navy, true);
            Block(coordinatorDesk, "Divider cap", new(-1.15f, 1.69f, 0.53f), new(0.16f, 0.08f, 1.65f), art.Walnut);
            Block(coordinatorDesk, "Applications tray", new(0.74f, 0.98f, -0.03f), new(0.55f, 0.06f, 0.39f), art.Cream);
            art.Lettering(coordinatorDesk, "LEASING", new(0, 0.69f, -0.39f), 0.038f, art.Cream.color);
            var applications = Group(coordinatorDesk, "Coordinator terminal", new(-0.37f, 1.27f, -0.13f));
            Block(applications, "Console", Vector3.zero, new(1.58f, 0.63f, 0.14f), art.Ink);
            art.Lettering(applications, "COORDINATOR", new(0, 0.14f, -0.083f), 0.031f, art.Mint.color);
            station.leasingMode = art.Lettering(applications, "", new(0, -0.12f, -0.083f), 0.025f, art.Cream.color);
            station.CoordinatorTarget = MallOffice.InteractionTarget(applications, new(1.62f, 0.70f, 0.20f));
            var officer = MallPeople.Build(Group(coordinatorDesk, "Leasing coordinator", new(0.89f, 0, 0.97f), 180f), art, false);
            officer.Dress(2, art.Packaging[3], art.Skin[2]);
            station.coordinator = officer.gameObject;
            station.coordinator.SetActive(false);

            var traderRoot = Group(annex.Trader, "Prototype trader", new(0, 0, 3.43f), 180f);
            var merchant = MallPeople.Build(Group(traderRoot, "Trader", Vector3.zero), art, false);
            merchant.Dress(4, art.Teal, art.Skin[3]);
            Block(traderRoot, "Prototype case", new(-0.63f, 0.36f, 0.15f), new(0.75f, 0.67f, 0.44f), art.Ink);
            Block(traderRoot, "Case latch", new(-0.63f, 0.48f, -0.074f), new(0.19f, 0.13f, 0.025f), art.Mustard);
            var traderInteraction = Group(traderRoot, "Trader interaction", Vector3.up * 0.91f);
            station.TraderTarget = MallOffice.InteractionTarget(traderInteraction, new(0.76f, 1.77f, 0.66f));
            station.trader = traderRoot.gameObject;
            station.trader.SetActive(false);

            var auditDesk = Desk(annex.Investigations, art, "Investigator station", new(1.65f, 0, 3.52f), OfficeRole.Investigator);
            var collections = Desk(annex.Investigations, art, "Collections cubicle", new(-1.65f, 0, 3.52f), OfficeRole.Collections);
            var caseLog = Group(auditDesk, "Case log", new(-0.14f, 1.22f, -0.16f));
            caseLog.localScale = Vector3.one * 0.84f;
            Block(caseLog, "Case log frame", Vector3.zero, new(1.42f, 0.61f, 0.14f), art.Ink);
            art.Lettering(caseLog, "INVESTIGATOR", new(0, 0.14f, -0.083f), 0.026f, art.Mint.color);
            station.investigation = art.Lettering(caseLog, "", new(0, -0.115f, -0.085f), 0.021f, art.Cream.color);
            station.InvestigatorTarget = MallOffice.InteractionTarget(caseLog, new(1.49f, 0.70f, 0.22f));
            var investigator = MallPeople.Build(Group(auditDesk, "Investigator", new(0.76f, 0, 0.79f), 180f), art, false);
            investigator.Dress(1, art.Jackets[5], art.Skin[0]);
            station.investigator = investigator.gameObject;
            station.investigator.SetActive(false);
            var clerk = MallPeople.Build(Group(collections, "Collections clerk", new(0, 0, 1.02f), 180f), art, false);
            clerk.Dress(5, art.Jackets[0], art.Skin[2]);
            var files = Group(clerk.LeftArm, "Collections folder", new(-0.053f, -0.34f, 0.12f));
            Block(files, "Folder cover", Vector3.zero, new(0.043f, 0.26f, 0.23f), art.Mustard);
            Block(files, "Folder papers", new(-0.026f, 0.014f, 0), new(0.022f, 0.224f, 0.20f), art.Cream);
            station.collectionsClerk = clerk;
            clerk.gameObject.SetActive(false);
            return station;
        }

        public void WriteContractor(MallProgression progression, bool hasHardwareStore, MallTenant fault,
            bool technicianResponding, bool technicianRepairing)
        {
            contractor.SetActive(progression.ContractorHired);
            workOrder.text = fault != null ? $"Robotics demo fault\n{fault.Shop.ShopName}" :
                progression.SecurityCamerasInstalled ? "Retail coverage active\nCeilings raised to 8.4 m" :
                progression.CeilingsRaised ? "Retail ceilings raised\n8.4 m clearance" :
                progression.ContractorHired ? $"Raise concourse ceilings\n{MallPrototype.Money(MallProgression.CeilingPriceCents)} after closing" :
                hasHardwareStore ? $"Hire contractor\n{MallPrototype.Money(MallProgression.ContractorPriceCents)}" : "House Depot required";
            if (fault == null && progression.EfficientLightingInstalled)
                workOrder.text += "\nLED retrofit active";
            if (progression.TechnicianHired)
                workOrder.text += technicianRepairing ? "\nTechnician at work" :
                    technicianResponding ? "\nTechnician responding" : "\nTechnician on call";
        }

        public void WriteInvestigator(MallProgression progression, bool hasFirm, MallTenant reviewing,
            string verifiedBay, MallTenant waiting, bool clerkReviewing)
        {
            investigator.SetActive(progression.InvestigatorHired);
            collectionsClerk.gameObject.SetActive(progression.CollectionsClerkHired);
            this.clerkReviewing = clerkReviewing;
            investigation.text = !progression.InvestigatorHired
                ? hasFirm ? $"Hire {MallPrototype.Money(MallProgression.InvestigatorPriceCents)}" : "Agency required"
                : reviewing != null ? $"{(clerkReviewing ? "Clerk checking" : "Auditing")}\n{reviewing.Template.ShopName}" :
                    waiting != null ? $"Review\n{waiting.Template.ShopName}" :
                    verifiedBay != null ? $"Verified\n{verifiedBay}" :
                    progression.CollectionsClerkHired ? "Clerk on duty" : "No overdue disputes";
        }

        internal void WriteLeasing(bool hired, string mode)
        {
            leasingMode.text = hired ? mode : $"Hire  {MallPrototype.Money(MallProgression.CoordinatorPriceCents)}";
            MallOffice.Fit(leasingMode, 1.47f, 0.24f);
        }

        public void WriteSecurityChief(bool hired, bool automaticDispatch)
        {
            securityChief.SetActive(hired);
            securityMode.transform.parent.gameObject.SetActive(hired);
            securityMode.text = automaticDispatch ? "AUTO DISPATCH" : "MANUAL DISPATCH";
        }

        public void Refresh(MallProgression progression, MallDemand market, bool hasPractice, bool hasAgency,
            int automaticPayouts, int pendingDisputes, string recipeCard, bool hasSecurityPractice,
            int reputation, MallTenant report, MallTenant assignment, int? unservedDemand,
            MallLowTrafficReport lowTraffic, MallQuietWingReport quietWing)
        {
            int level = progression.Tier;
            tier.text = $"TIER {level} CHECKLIST";
            if (level == 1)
            {
                int variety = Mathf.Min(progression.ShopTypesOpened, MallProgression.ShopsForAccounting);
                checklist.text = $"{Mark(progression.AccountingUnlocked)} Open {MallProgression.ShopsForAccounting} shop types  {variety}/{MallProgression.ShopsForAccounting}\n"
                    + $"{Mark(hasPractice || progression.AccountantHired)} Open an accounting practice\n"
                    + $"{Mark(progression.WatchBuilt)} Build the flashlight watch\n"
                    + $"{Mark(progression.AccountantHired)} Hire the accountant\nTier 2 adds shops and services";
            }
            else if (level == 2)
            {
                int required = MallProgression.ShopsForTierThree;
                int variety = Mathf.Min(progression.ShopTypesOpened, required);
                checklist.text = $"{Mark(variety == required)} Open {required} shop types  {variety}/{required}\n"
                    + $"{Mark(progression.MinimapBuilt)} Build the mall map\n"
                    + $"{Mark(progression.GuardHired)} Hire a guard\n"
                    + "Tier 3 unlocks leasing and Liftline";
            }
            else if (level == 3)
            {
                int required = MallProgression.ShopsForTierFour;
                int variety = Mathf.Min(progression.ShopTypesOpened, required);
                checklist.text = $"{Mark(variety == required)} Open {required} shop types  {variety}/{required}\n"
                    + $"{Mark(progression.GuardRadioBuilt)} Build the guard radio\n"
                    + $"{Mark(progression.GrappleBuilt)} Build the mall grapple\n"
                    + "Tier 4 brings a prototype trader";
            }
            recipe.text = recipeCard;
            account.text = progression.AccountantHired
                ? pendingDisputes > 0 ? $"{pendingDisputes} awaiting review" : $"Collected {MallPrototype.Money(automaticPayouts)} today"
                : hasPractice ? $"Hire  {MallPrototype.Money(MallProgression.AccountantPriceCents)}" : "Practice required";
            Accountant.SetHired(progression.AccountantHired);
            depositTerminal.SetActive(progression.DirectDepositsEnabled);
            analyst.gameObject.SetActive(progression.AnalystHired);
            coordinator.SetActive(progression.CoordinatorHired);
            trader.SetActive(progression.Tier >= 4);
            forecast.text = progression.AnalystHired ? TomorrowReport(market, "\n") +
                (unservedDemand.HasValue ? "\n" + UnservedReport(market, unservedDemand.Value) :
                    quietWing != null ? "\nQuiet block flagged" :
                    lowTraffic != null ? "\nLow traffic reported" : "") :
                hasAgency ? $"Hire  {MallPrototype.Money(MallProgression.AnalystPriceCents)}" : "Marketing agency required";
            string securityStatus = assignment != null ? $"Guard responding" :
                report != null ? $"Report at {report.Template.ShopName}" :
                progression.ReliefGuardHired ? "Two guards on patrol" : progression.GuardHired ? "Guard on patrol" :
                hasSecurityPractice ? $"Hire  {MallPrototype.Money(MallProgression.GuardPriceCents)}" : "Security tenant required";
            security.text = $"{securityStatus}\nReputation  {reputation}/100";
        }

        internal void RecordAccountantPayout() => Accountant.RecordPayment();

        internal void RecordMarketPromotion() => analystActionUntil = Time.time + DeskActionSeconds;

        internal void WriteStrikeStatus(int count)
        {
            if (count > 0)
                account.text = $"{count} on strike";
        }

        internal void WritePrototypeDisplay(MallProgression progression, bool lantern, bool quantum, bool betaWave, bool beacon)
        {
            prototypes.Write(progression, lantern, quantum, betaWave, beacon);
            if (progression.Tier < 4)
                return;

            checklist.text = $"{Mark(quantum)} Install the quantum grapple\n"
                + $"{Mark(betaWave)} Install the Beta Wave Tuner\n"
                + $"{Mark(lantern)} Install the Lantern Resonator\n"
                + $"{Mark(beacon)} Install the dispatch beacon\n"
                + (quantum && betaWave && lantern && beacon ? "All trader upgrades installed" : "Visit the trader for upgrades");
        }

        internal void UpdateStaffAnimation()
        {
            if (analyst.isActiveAndEnabled)
                analyst.Work(DeskGesture(analystActionUntil));
            if (collectionsClerk.isActiveAndEnabled)
                collectionsClerk.Work(clerkReviewing ? (0.5f + Mathf.Sin(Time.time * 6f) * 0.36f) : 0f);
        }

        private static float DeskGesture(float end)
        {
            float remaining = Mathf.Clamp01((end - Time.time) / DeskActionSeconds);
            return Mathf.Sin(remaining * Mathf.PI) * 0.8f;
        }

        public static string TomorrowReport(MallDemand market, string separator) => market.TomorrowSurge is { } surge
            ? $"Tomorrow: {MallDemand.Labels[surge.Line]}{separator}Demand {surge.Value}/10"
            : "No demand spike tomorrow";

        public static string UnservedReport(MallDemand market, int line)
        {
            int score = market.EffectiveScore(line);
            return $"Unserved {MallDemand.Labels[line]}  {score}/{(score > 5 ? 10 : 5)}";
        }

        private static string Mark(bool complete) => complete ? "[x]" : "[ ]";

        internal void FitPanels()
        {
            MallOffice.Fit(checklist, 4.1f, 1.38f);
            MallOffice.Fit(recipe, 2.11f, 0.55f);
            MallOffice.Fit(account, 1.72f, 0.22f);
            MallOffice.Fit(forecast, 2.07f, 0.49f);
            MallOffice.Fit(security, 2.15f, 0.59f);
            MallOffice.Fit(workOrder, 2.19f, 0.72f);
            MallOffice.Fit(investigation, 1.31f, 0.32f);
        }

        private static void ToolRack(Transform room, MallArt art)
        {
            var panel = Group(room, "Tool wall", new(-3.5f, 1.99f, 4.76f), -90f);
            Block(panel, "Backing", Vector3.zero, new(3.2f, 1.47f, 0.10f), art.Ink);
            for (int i = 0; i < 8; i++)
            {
                float x = i * 0.38f - 1.33f;
                Block(panel, "Tool handle", new(x, -0.11f, -0.084f), new(0.075f, 0.70f, 0.067f), i < 4 ? art.Walnut : art.Mustard);
                Block(panel, "Tool head", new(x, 0.28f, -0.091f), new(i < 4 ? 0.28f : 0.112f, 0.16f, 0.086f), art.Cream);
                Block(panel, "Clip", new(x, 0, -0.128f), new(0.155f, 0.095f, 0.037f), art.Teal);
            }
            art.BatchFixtures(panel);
        }

        private static Transform Desk(Transform office, MallArt art, string name, Vector3 position,
            OfficeRole? role = null, float yaw = 0)
        {
            var desk = Group(role.HasValue ? office.parent : office, name, position, yaw);
            // Allow the technician to walk around the outside edge of the desk.
            float width = role == OfficeRole.Technician ? 2.08f : 2.38f;
            Block(desk, "Countertop", new(0, 0.89f, 0), new(width, 0.13f, 0.92f), art.Walnut, true);
            Block(desk, "Cabinet", new(0, 0.40f, 0), new(width - 0.26f, 0.80f, 0.77f), art.Navy, true);
            Block(desk, "Kickplate", new(0, 0.105f, -0.40f), new(width - 0.22f, 0.16f, 0.05f), art.Ink);
            if (!role.HasValue)
                return desk;
            MallStaffDesk.Build(desk, art, role.Value);
            return Group(office, name + " equipment", position, yaw);
        }
    }
}

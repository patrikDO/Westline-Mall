using System;
using System.Collections.Generic;

namespace Westline
{
    internal enum PrototypeRecipe { FlashlightWatch, Minimap, GuardRadio, Grapple, Mesmerizer, Scooter, JetFists, Teleporter, Stim, QuackPack, StarLauncher, ReturnStamp, BeatBox, Whistle, Pulse }

    internal sealed class MallProgression
    {
        [Serializable]
        public sealed class Snapshot
        {
            public ShopKind[] OpenedTypes;
            public int LegacyTier;
            public ShopKind[] Components;
            public bool WatchBuilt;
            public bool AccountantHired;
            public bool AnalystHired;
            public bool MinimapBuilt;
            public bool GuardHired;
            public bool ContractorHired;
            public bool CeilingsRaised;
            public bool GuardRadioBuilt;
            public bool CoordinatorHired;
            public bool GrappleBuilt;
            public bool DirectDepositsEnabled;
            public bool InvestigatorHired;
            public bool CollectionsClerkHired;
            public bool TechnicianHired;
            public bool SecurityCamerasInstalled;
            public bool MesmerizerBuilt;
            public bool SecurityChiefHired;
            public bool ReliefGuardHired;
            public bool ScooterBuilt;
            // Keep the original save field and recipe index for already-built jets.
            public bool JetShoesBuilt;
            public bool TeleporterBuilt;
            public int PharmacyUpgrades, OutfitterUpgrades;
            public bool StimOwned, ArmorOwned, QuackPackOwned;
            public int Tickets, Deliveries;
            public bool BeatBoxOwned, WhistleOwned, PulseOwned, GoldPulse;
            public bool EfficientLightingInstalled;

            public bool IsValid()
            {
                if (OpenedTypes == null || Components == null || Tickets < 0 || Tickets > 1000000000 || Deliveries is <0 or >1000000000)
                    return false;

                var types = new HashSet<ShopKind>();
                foreach (var kind in OpenedTypes)
                    if (!Enum.IsDefined(typeof(ShopKind), kind) || !types.Add(kind))
                        return false;

                if (LegacyTier != 0 && (LegacyTier is not (3 or 4) || !GuardHired || !MinimapBuilt ||
                    types.Count < ShopsForTierThree || LegacyTier == 4 &&
                    (!GuardRadioBuilt || !GrappleBuilt || types.Count < ShopsForTierFour))) return false;
                if (PharmacyUpgrades is < 0 or > 2 || OutfitterUpgrades is < 0 or > 2 ||
                    PharmacyUpgrades > 0 && !types.Contains(ShopKind.Pharmacy) ||
                    OutfitterUpgrades > 0 && !types.Contains(ShopKind.Outfitter) ||
                    StimOwned && PharmacyUpgrades < 2 || ArmorOwned && OutfitterUpgrades < 2) return false;
                var parts = new HashSet<ShopKind>();
                foreach (var kind in Components)
                    if (Component(kind).Name == null || !types.Contains(kind) || !parts.Add(kind))
                        return false;

                return (!WatchBuilt || Array.TrueForAll(WatchSources, parts.Contains)) &&
                    (!AccountantHired || types.Contains(ShopKind.Accounting)) &&
                    (!AnalystHired || types.Contains(ShopKind.Marketing)) &&
                    (!MinimapBuilt || WatchBuilt && AccountantHired && Array.TrueForAll(MapSources, parts.Contains)) &&
                    (!GuardHired || types.Contains(ShopKind.Security)) &&
                    (!ContractorHired || types.Contains(ShopKind.Hardware)) && (!CeilingsRaised || ContractorHired) &&
                    (!GuardRadioBuilt || WatchBuilt && AccountantHired && Array.TrueForAll(RadioSources, parts.Contains)) &&
                    (!CoordinatorHired || MinimapBuilt && GuardHired && types.Count >= ShopsForTierThree &&
                        types.Contains(ShopKind.Leasing)) &&
                    (!GrappleBuilt || MinimapBuilt && GuardHired && types.Count >= ShopsForTierThree &&
                        Array.TrueForAll(GrappleSources, parts.Contains)) &&
                    (!DirectDepositsEnabled || CoordinatorHired) &&
                    (!InvestigatorHired || MinimapBuilt && GuardHired && types.Count >= ShopsForTierThree &&
                        types.Contains(ShopKind.Investigations)) &&
                    (!CollectionsClerkHired || InvestigatorHired && DirectDepositsEnabled && GuardRadioBuilt &&
                        GrappleBuilt && types.Count >= ShopsForTierFour) &&
                    (!TechnicianHired || ContractorHired && GuardRadioBuilt && GrappleBuilt &&
                        types.Count >= ShopsForTierFour && types.Contains(ShopKind.Robotics)) &&
                    (!SecurityCamerasInstalled || CeilingsRaised && types.Contains(ShopKind.Security)) &&
                    (!MesmerizerBuilt || GuardRadioBuilt && GrappleBuilt && types.Count >= ShopsForTierFour &&
                        Array.TrueForAll(MesmerizerSources, parts.Contains)) &&
                    (!SecurityChiefHired || GuardHired && GuardRadioBuilt && GrappleBuilt && types.Count >= ShopsForTierFour) &&
                    (!ReliefGuardHired || SecurityChiefHired) &&
                    (!ScooterBuilt || MinimapBuilt && GuardHired && types.Count >= ShopsForTierThree &&
                        Array.TrueForAll(ScooterSources, parts.Contains)) &&
                    (!JetShoesBuilt || MinimapBuilt && GuardHired && types.Count >= ShopsForTierThree &&
                        Array.TrueForAll(JetSources, parts.Contains)) &&
                    (!TeleporterBuilt || GuardRadioBuilt && GrappleBuilt && types.Count >= ShopsForTierFour &&
                        Array.TrueForAll(TeleportSources, parts.Contains)) &&
                    (!EfficientLightingInstalled || ContractorHired);
            }
        }

        public const int ShopsForAccounting = 3;
        public const int ShopsForTierThree = 9;
        public const int ShopsForTierFour = 12;
        public const int WatchPriceCents = 1500;
        public const int MinimapPriceCents = 2500;
        public const int AccountantPriceCents = 12500;
        public const int AnalystPriceCents = 25000;
        public const int GuardPriceCents = 22500;
        public const int ContractorPriceCents = 27500;
        public const int CeilingPriceCents = 6000;
        public const int RadioPriceCents = 2400;
        public const int CoordinatorPriceCents = 40000;
        public const int GrapplePriceCents = 6500;
        public const int DirectDepositPriceCents = 4500;
        public const int InvestigatorPriceCents = 45000;
        public const int CollectionsClerkPriceCents = 85000;
        public const int TechnicianPriceCents = 105000;
        public const int SecurityCameraPriceCents = 5200;
        public const int MesmerizerPriceCents = 7800;
        public const int SecurityChiefPriceCents = 95000;
        public const int ReliefGuardPriceCents = 72500;
        public const int ScooterPriceCents = 8800;

        private readonly HashSet<ShopKind> openedTypes = new();
        private readonly HashSet<ShopKind> components = new();
        private static readonly ShopKind[] WatchSources = { ShopKind.Pantry, ShopKind.Jeweler, ShopKind.HomeGoods };
        private static readonly ShopKind[] MapSources = { ShopKind.Electronics, ShopKind.Marketing, ShopKind.Components };
        private static readonly ShopKind[] RadioSources = { ShopKind.Components, ShopKind.Security, ShopKind.Hardware };
        private static readonly ShopKind[] GrappleSources = { ShopKind.Electronics, ShopKind.Components, ShopKind.LiftEquipment };
        private static readonly ShopKind[] MesmerizerSources = { ShopKind.Electronics, ShopKind.Components, ShopKind.Robotics };
        private static readonly ShopKind[] JetSources = { ShopKind.Apparel, ShopKind.Warehouse, ShopKind.Pantry };
        private static readonly ShopKind[] TeleportSources = { ShopKind.Robotics, ShopKind.Components, ShopKind.Electronics };
        private static readonly ShopKind[] ScooterSources = { ShopKind.Components, ShopKind.LiftEquipment, ShopKind.Warehouse };

        // Kiosk leases remain in the opening history for save validation only.
        private int legacyTier;
        public int ShopTypesOpened => openedTypes.Count - (openedTypes.Contains(ShopKind.JuiceKiosk) ? 1 : 0)
            - (openedTypes.Contains(ShopKind.ShoeKiosk) ? 1 : 0);
        public int ComponentsOwned => components.Count;
        public bool AccountingUnlocked => ShopTypesOpened >= ShopsForAccounting;
        public bool WatchBuilt { get; private set; }
        public bool AccountantHired { get; private set; }
        public bool AnalystHired { get; private set; }
        public bool MinimapBuilt { get; private set; }
        public bool GuardHired { get; private set; }
        public bool ContractorHired { get; private set; }
        public bool CeilingsRaised { get; private set; }
        public bool GuardRadioBuilt { get; private set; }
        public bool CoordinatorHired { get; private set; }
        public bool GrappleBuilt { get; private set; }
        public bool DirectDepositsEnabled { get; private set; }
        public bool InvestigatorHired { get; private set; }
        public bool CollectionsClerkHired { get; private set; }
        public bool TechnicianHired { get; private set; }
        public bool SecurityCamerasInstalled { get; private set; }
        public bool MesmerizerBuilt { get; private set; }
        public bool SecurityChiefHired { get; private set; }
        public bool ReliefGuardHired { get; private set; }
        public bool JetFistsBuilt { get; private set; }
        public bool TeleporterBuilt { get; private set; }
        internal int PharmacyLevel = 1, OutfitterLevel = 1;
        internal bool StimOwned, ArmorOwned, QuackPackOwned;
        internal int Tickets, Deliveries;
        internal bool BeatBoxOwned, WhistleOwned, PulseOwned, GoldPulse;
        public bool ScooterBuilt { get; private set; }
        public bool EfficientLightingInstalled { get; private set; }
        public int Tier => Math.Max(legacyTier, !WatchBuilt || !AccountantHired ? 1 :
            !MinimapBuilt || !GuardHired || ShopTypesOpened < ShopsForTierThree ? 2 :
            GuardRadioBuilt && GrappleBuilt && ShopTypesOpened >= ShopsForTierFour ? 4 : 3);

        public bool CanLease(ShopKind kind)
        {
            var requirement = LeaseRequirement(kind);
            return Tier >= requirement.Tier &&
                (kind != ShopKind.Accounting || AccountingUnlocked) &&
                (!requirement.PreviousShop.HasValue || HasOpened(requirement.PreviousShop.Value));
        }

        internal static (int Tier, ShopKind? PreviousShop) LeaseRequirement(ShopKind kind) => kind switch
        {
            ShopKind.Components or ShopKind.Apparel or ShopKind.Marketing or ShopKind.Security or ShopKind.Hardware or
                ShopKind.JuiceKiosk => (2, null),
            ShopKind.Leasing or ShopKind.LiftEquipment or ShopKind.Robotics or ShopKind.Warehouse or
                ShopKind.Investigations => (3, null),
            ShopKind.ResearchLab => (4, null),
            ShopKind.Pharmacy => (2, null),
            ShopKind.Outfitter => (2, ShopKind.Security),
            ShopKind.Department => (3, ShopKind.HomeGoods),
            ShopKind.Superstore => (4, ShopKind.Department),
            ShopKind.Tabletop => (2, ShopKind.Cards),
            ShopKind.Collectibles => (4, ShopKind.Cards),
            ShopKind.Courier => (3, ShopKind.Pantry),
            ShopKind.Records => (2, ShopKind.Electronics),
            ShopKind.Pets => (2, ShopKind.Pantry),
            ShopKind.Deli or ShopKind.Pizza => (2, ShopKind.Cafe),
            ShopKind.Noodles => (3, ShopKind.Pizza),
            ShopKind.Gelato => (4, ShopKind.Noodles),
            ShopKind.Arcade => (3, ShopKind.Tabletop),
            ShopKind.RoleplayClub => (3, ShopKind.Tabletop),
            ShopKind.LanternAtelier => (4, ShopKind.RoleplayClub),
            ShopKind.ShoeKiosk => (3, ShopKind.Apparel),
            _ => (1, null)
        };

        internal bool HasOpened(ShopKind kind) => openedTypes.Contains(kind);
        public void RecordOpening(ShopKind kind) => openedTypes.Add(kind);
        public bool OwnsComponent(ShopKind source) => components.Contains(source);
        public void RecordPurchase(ShopKind source) => components.Add(source);
        public void HireAccountant() => AccountantHired = true;
        public void HireAnalyst() => AnalystHired = true;
        public void HireGuard() => GuardHired = true;
        public void HireContractor() => ContractorHired = true;
        public void RaiseCeilings() => CeilingsRaised = true;
        public void HireCoordinator() => CoordinatorHired = true;
        public void EnableDirectDeposits() => DirectDepositsEnabled = true;
        public void HireInvestigator() => InvestigatorHired = true;
        public void HireCollectionsClerk() => CollectionsClerkHired = true;
        public void HireTechnician() => TechnicianHired = true;
        public void RecordCameraInstallation() => SecurityCamerasInstalled = true;
        public void HireSecurityChief() => SecurityChiefHired = true;
        public void HireReliefGuard() => ReliefGuardHired = true;
        public void RecordLightingRetrofit() => EfficientLightingInstalled = true;

        public Snapshot Capture() => new()
        {
            LegacyTier = legacyTier,
            OpenedTypes = new List<ShopKind>(openedTypes).ToArray(),
            Components = new List<ShopKind>(components).ToArray(),
            WatchBuilt = WatchBuilt,
            AccountantHired = AccountantHired,
            AnalystHired = AnalystHired,
            MinimapBuilt = MinimapBuilt,
            GuardHired = GuardHired,
            ContractorHired = ContractorHired,
            CeilingsRaised = CeilingsRaised,
            GuardRadioBuilt = GuardRadioBuilt,
            CoordinatorHired = CoordinatorHired,
            GrappleBuilt = GrappleBuilt,
            DirectDepositsEnabled = DirectDepositsEnabled,
            InvestigatorHired = InvestigatorHired,
            CollectionsClerkHired = CollectionsClerkHired,
            TechnicianHired = TechnicianHired,
            SecurityCamerasInstalled = SecurityCamerasInstalled,
            MesmerizerBuilt = MesmerizerBuilt,
            SecurityChiefHired = SecurityChiefHired,
            ReliefGuardHired = ReliefGuardHired,
            JetShoesBuilt = JetFistsBuilt,
            TeleporterBuilt = TeleporterBuilt,
            PharmacyUpgrades = PharmacyLevel - 1, OutfitterUpgrades = OutfitterLevel - 1,
            Tickets = Tickets,
            Deliveries = Deliveries,
            BeatBoxOwned = BeatBoxOwned,
                WhistleOwned = WhistleOwned,
                PulseOwned = PulseOwned,
                GoldPulse = GoldPulse,
            StimOwned = StimOwned, ArmorOwned = ArmorOwned, QuackPackOwned = QuackPackOwned,
            ScooterBuilt = ScooterBuilt,
            EfficientLightingInstalled = EfficientLightingInstalled
        };

        public void Restore(Snapshot snapshot, bool migrateKiosks = false)
        {
            openedTypes.Clear();
            openedTypes.UnionWith(snapshot.OpenedTypes);
            legacyTier = snapshot.LegacyTier;
            if (migrateKiosks && snapshot.GuardHired && snapshot.MinimapBuilt &&
                openedTypes.Count >= ShopsForTierThree && ShopTypesOpened != openedTypes.Count)
                legacyTier = snapshot.GuardRadioBuilt && snapshot.GrappleBuilt && openedTypes.Count >= ShopsForTierFour ? 4 : 3;
            components.Clear();
            components.UnionWith(snapshot.Components);
            WatchBuilt = snapshot.WatchBuilt;
            AccountantHired = snapshot.AccountantHired;
            AnalystHired = snapshot.AnalystHired;
            MinimapBuilt = snapshot.MinimapBuilt;
            GuardHired = snapshot.GuardHired;
            ContractorHired = snapshot.ContractorHired;
            CeilingsRaised = snapshot.CeilingsRaised;
            GuardRadioBuilt = snapshot.GuardRadioBuilt;
            CoordinatorHired = snapshot.CoordinatorHired;
            GrappleBuilt = snapshot.GrappleBuilt;
            DirectDepositsEnabled = snapshot.DirectDepositsEnabled;
            InvestigatorHired = snapshot.InvestigatorHired;
            CollectionsClerkHired = snapshot.CollectionsClerkHired;
            TechnicianHired = snapshot.TechnicianHired;
            SecurityCamerasInstalled = snapshot.SecurityCamerasInstalled;
            MesmerizerBuilt = snapshot.MesmerizerBuilt;
            SecurityChiefHired = snapshot.SecurityChiefHired;
            ReliefGuardHired = snapshot.ReliefGuardHired;
            JetFistsBuilt = snapshot.JetShoesBuilt;
            TeleporterBuilt = snapshot.TeleporterBuilt;
            PharmacyLevel = 1 + snapshot.PharmacyUpgrades;
            OutfitterLevel = 1 + snapshot.OutfitterUpgrades;
            Tickets = snapshot.Tickets;
            Deliveries = snapshot.Deliveries;
            BeatBoxOwned = snapshot.BeatBoxOwned && HasOpened(ShopKind.Records);
            WhistleOwned = snapshot.WhistleOwned && HasOpened(ShopKind.Pets);
            PulseOwned = snapshot.PulseOwned;
            GoldPulse = snapshot.GoldPulse && PulseOwned;
            StimOwned = snapshot.StimOwned;
            QuackPackOwned = snapshot.QuackPackOwned;
            ArmorOwned = snapshot.ArmorOwned;
            ScooterBuilt = snapshot.ScooterBuilt;
            EfficientLightingInstalled = snapshot.EfficientLightingInstalled;
        }

        public int PartsOwned(PrototypeRecipe recipe)
        {
            int owned = 0;
            foreach (var source in Recipe(recipe).Sources)
                if (OwnsComponent(source))
                    owned++;
            return owned;
        }

        public bool HasPrototype(PrototypeRecipe recipe) => recipe switch
        {
            PrototypeRecipe.Minimap => MinimapBuilt,
            PrototypeRecipe.GuardRadio => GuardRadioBuilt,
            PrototypeRecipe.Grapple => GrappleBuilt,
            PrototypeRecipe.Mesmerizer => MesmerizerBuilt,
            PrototypeRecipe.JetFists => JetFistsBuilt,
            PrototypeRecipe.Teleporter => TeleporterBuilt,
            PrototypeRecipe.Stim => StimOwned,
            PrototypeRecipe.QuackPack => QuackPackOwned,
            PrototypeRecipe.BeatBox => BeatBoxOwned,
            PrototypeRecipe.Whistle => WhistleOwned,
            PrototypeRecipe.Pulse => PulseOwned,
            PrototypeRecipe.ReturnStamp => Deliveries >= PostRun.StampGoal,
            PrototypeRecipe.StarLauncher => Tickets >= OrbitRound.Launcher,
            PrototypeRecipe.Scooter => ScooterBuilt,
            _ => WatchBuilt
        };

        public void RecordPrototype(PrototypeRecipe recipe)
        {
            switch (recipe)
            {
                case PrototypeRecipe.Minimap:
                    MinimapBuilt = true;
                    break;
                case PrototypeRecipe.GuardRadio:
                    GuardRadioBuilt = true;
                    break;
                case PrototypeRecipe.Grapple:
                    GrappleBuilt = true;
                    break;
                case PrototypeRecipe.Mesmerizer:
                    MesmerizerBuilt = true;
                    break;
                case PrototypeRecipe.JetFists:
                    JetFistsBuilt = true;
                    break;
                case PrototypeRecipe.Teleporter:
                    TeleporterBuilt = true;
                    break;
                case PrototypeRecipe.Scooter:
                    ScooterBuilt = true;
                    break;
                default:
                    WatchBuilt = true;
                    break;
            }
        }

        internal bool RecipePending(PrototypeRecipe recipe) =>
            recipe is not (PrototypeRecipe.Stim or PrototypeRecipe.QuackPack or PrototypeRecipe.StarLauncher or PrototypeRecipe.ReturnStamp or PrototypeRecipe.BeatBox or PrototypeRecipe.Whistle or PrototypeRecipe.Pulse) && !HasPrototype(recipe) && Tier >= Recipe(recipe).RequiredTier;

        public static (string Name, int PriceCents, int RequiredTier, string Controls, ShopKind[] Sources) Recipe(PrototypeRecipe recipe) =>
            recipe switch
            {
                PrototypeRecipe.Minimap => ("Mall map", MinimapPriceCents, 2, "M  Toggle map", MapSources),
                PrototypeRecipe.GuardRadio => ("Guard radio", RadioPriceCents, 2, "3  Equip     G  Dispatch", RadioSources),
                PrototypeRecipe.Grapple => ("Mall grapple", GrapplePriceCents, 3, "4  Equip     Hold click  Pull", GrappleSources),
                PrototypeRecipe.Mesmerizer => ("Mesmerize ray", MesmerizerPriceCents, 4, "5  Equip     G  Fire", MesmerizerSources),
                PrototypeRecipe.JetFists => ("Jet Fists", 7200, 3, "7  Equip     Right click  Blast", JetSources),
                PrototypeRecipe.Pulse => ("Pulse blaster", 0, 4, "Clear UFO Clearance", Array.Empty<ShopKind>()),
                PrototypeRecipe.Whistle => ("Dog whistle", MallPrototype.AdoptCost, 2, "Click to call Biscuit", Array.Empty<ShopKind>()),
                PrototypeRecipe.BeatBox => ("Beat Box", 3600, 2, "Click on the beat", Array.Empty<ShopKind>()),
                PrototypeRecipe.ReturnStamp => ("Return stamp", 0, 3, "Set a return point", Array.Empty<ShopKind>()),
                PrototypeRecipe.StarLauncher => ("Star launcher", 0, 2, "Click to fire", Array.Empty<ShopKind>()),
                PrototypeRecipe.QuackPack => ("Quack Pack", 0, 4, "Click to quack", Array.Empty<ShopKind>()),
                PrototypeRecipe.Stim => ("Pulse stim", 14500, 4, "Click to boost", Array.Empty<ShopKind>()),
                PrototypeRecipe.Teleporter => ("Teleporter", 19500, 4, "Set destination on tablet", TeleportSources),
                PrototypeRecipe.Scooter => ("Service scooter", ScooterPriceCents, 3, "6  Mount     Hold click  Ride", ScooterSources),
                _ => ("Flashlight watch", WatchPriceCents, 1, "1  Equip     F  Toggle beam", WatchSources)
            };

        public static (string Name, int PriceCents) Component(ShopKind kind) => kind switch
        {
            ShopKind.Pantry => ("Batteries", 500),
            ShopKind.Jeweler => ("Watch", 1200),
            ShopKind.HomeGoods => ("LED", 600),
            ShopKind.Electronics => ("Compact display", 1600),
            ShopKind.Marketing => ("Directory module", 1200),
            ShopKind.Components => ("Processor", 1800),
            ShopKind.Security => ("Radio receiver", 1400),
            ShopKind.Hardware => ("Antenna", 900),
            ShopKind.LiftEquipment => ("Cable winch", 2100),
            ShopKind.Robotics => ("Control servo", 2600),
            ShopKind.Warehouse => ("Hub motor", 2900),
            ShopKind.Apparel => ("Grip sneakers", 1450),
            _ => (null, 0)
        };
    }
}

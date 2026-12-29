using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Westline
{
    internal sealed class MallDemand
    {
        internal const int PromotionBonus = 2;
        private const float ShopperInterestWeight = 1.5f;
        private const int SurgeCycle = 4;
        private const int SurgeDuration = 2;
        private const int LinesBeforeMarketing = 7;
        private const int HardwareLine = LinesBeforeMarketing + 2;
        private const int ApparelLine = LinesBeforeMarketing + 4;
        private static readonly ShopKind[] SpecializedShops =
            { ShopKind.Components, ShopKind.Robotics, ShopKind.LiftEquipment, ShopKind.JuiceKiosk, ShopKind.Warehouse,
                ShopKind.ResearchLab, ShopKind.Tabletop, ShopKind.RoleplayClub, ShopKind.LanternAtelier,
                ShopKind.ShoeKiosk, ShopKind.Deli, ShopKind.Arcade, ShopKind.Department, ShopKind.Superstore, ShopKind.Pharmacy, ShopKind.Outfitter,
                ShopKind.Pizza, ShopKind.Noodles, ShopKind.Gelato, ShopKind.Collectibles, ShopKind.Courier, ShopKind.Records, ShopKind.Pets };

        public static readonly string[] Labels =
            { "Trading cards", "Convenience", "Electronics", "Food & café", "Jewelry", "Home goods",
                "Accounting", "Marketing", "Security", "Hardware", "Leasing", "Apparel" };
        private readonly int[] scores = { 4, 3, 2, 5, 3, 4, 2, 3, 3, 3, 3, 3 };
        private readonly int[] shopsByKind = new int[Enum.GetValues(typeof(ShopKind)).Length];
        private readonly int[] specialtyAdjustments = new int[Enum.GetValues(typeof(ShopKind)).Length];
        private readonly bool[] suppliedLines = new bool[Labels.Length];
        private int day = 1;
        private int communityLine = -1;
        private int promotionLine = -1;
        public IReadOnlyList<int> Scores => scores;
        public int Seed { get; private set; } = new Random().Next();
        public (int Line, int Value)? ActiveSurge { get; private set; }
        public (int Line, int Value)? TomorrowSurge { get; private set; }

        public MallDemand() => UpdateSpecialtyDemand();

        public bool CanRestore(int[] snapshot) => snapshot != null &&
            snapshot.Length >= LinesBeforeMarketing && snapshot.Length <= scores.Length &&
            Array.TrueForAll(snapshot, score => score >= 1 && score <= 5);

        public void Restore(int seed, int[] snapshot, int savedDay)
        {
            Seed = seed;
            snapshot.CopyTo(scores, 0);
            day = savedDay;
            UpdateSpecialtyDemand();
            ScheduleSurges();
        }

        public void AdvanceDay(int nextDay)
        {
            day = nextDay;
            var trends = new Random(unchecked(Seed * 397 ^ day));
            bool changed = false;
            for (int i = 0; i < scores.Length; i++)
            {
                int next = Math.Clamp(scores[i] + trends.Next(-1, 2), 1, 5);
                changed |= next != scores[i];
                scores[i] = next;
            }

            if (!changed)
            {
                int index = trends.Next(scores.Length);
                scores[index] += scores[index] == 5 ? -1 : 1;
            }
            UpdateSpecialtyDemand();
            ScheduleSurges();
        }

        private void UpdateSpecialtyDemand()
        {
            var preferences = new Random(unchecked(Seed * 347 ^ (day - 1) / 3 * 6113));
            foreach (var kind in SpecializedShops)
                specialtyAdjustments[(int)kind] = preferences.Next(-1, 2);
        }

        private void ScheduleSurges()
        {
            int cycleStart = day - day % SurgeCycle;
            ActiveSurge = cycleStart >= SurgeCycle && day - cycleStart < SurgeDuration ? SurgeFor(cycleStart) : null;
            TomorrowSurge = day % SurgeCycle == SurgeCycle - 1 ? SurgeFor(day + 1) : null;
        }

        private (int Line, int Value) SurgeFor(int startDay)
        {
            var forecast = new Random(unchecked((Seed * 7919) ^ startDay));
            int line = forecast.Next(0, (int)ShopKind.Accounting);
            if (startDay / SurgeCycle % 3 == 0)
                line = HardwareLine;
            return (line, forecast.Next(6, 11));
        }

        public static int DemandLine(ShopKind kind) => kind switch
        {
            ShopKind.Components or ShopKind.Robotics or ShopKind.ResearchLab or ShopKind.Records => (int)ShopKind.Electronics,
            ShopKind.Pharmacy or ShopKind.JuiceKiosk or ShopKind.Superstore or ShopKind.Courier or ShopKind.Pets => (int)ShopKind.Pantry,
            ShopKind.Department => (int)ShopKind.HomeGoods,
            _ when ShopSlot.NeedsKitchen(kind) => (int)ShopKind.Cafe,
            ShopKind.Investigations => (int)ShopKind.Accounting,
            ShopKind.Tabletop or ShopKind.RoleplayClub or ShopKind.LanternAtelier or ShopKind.Arcade or ShopKind.Collectibles => (int)ShopKind.Cards,
            ShopKind.Marketing => LinesBeforeMarketing,
            ShopKind.Outfitter or ShopKind.Security => LinesBeforeMarketing + 1,
            ShopKind.Hardware or ShopKind.LiftEquipment or ShopKind.Warehouse => HardwareLine,
            ShopKind.Leasing => LinesBeforeMarketing + 3,
            ShopKind.Apparel or ShopKind.ShoeKiosk => ApparelLine,
            _ => (int)kind
        };

        public void FocusCommunityLine(int line) => communityLine = line;
        public void FocusPromotionLine(int line) => promotionLine = line;

        public int EffectiveScore(int line)
        {
            int marketScore = ActiveSurge is { } surge && surge.Line == line ? surge.Value : scores[line];
            if (line == communityLine)
                marketScore = Math.Max(7, marketScore);
            return line == promotionLine ? Math.Min(10, marketScore + PromotionBonus) : marketScore;
        }

        public int? UnservedDemand(IReadOnlyList<MallTenant> operators, MallTenant[] profiles, MallProgression progression)
        {
            Array.Clear(suppliedLines, 0, suppliedLines.Length);
            foreach (var tenant in operators)
                if (!tenant.Shop.OnStrike)
                    suppliedLines[DemandLine(tenant.Shop.Kind)] = true;

            int? strongest = null;
            int strength = 3;
            foreach (var profile in profiles)
            {
                var kind = profile.Template.Kind;
                int line = DemandLine(kind);
                int score = EffectiveScore(line);
                if (suppliedLines[line] || score <= strength || !progression.CanLease(kind))
                    continue;
                strongest = line;
                strength = score;
            }
            return strongest;
        }

        internal static int? ShopperInterest(int day, int arrivalIndex) => ((day + arrivalIndex) % 8) switch
        {
            0 => (int)ShopKind.Cards,
            1 => (int)ShopKind.Cafe,
            2 => (int)ShopKind.Electronics,
            3 => ApparelLine,
            4 => (int)ShopKind.Pantry,
            _ => null
        };

        public MallShop ChooseShop(IReadOnlyList<MallTenant> leases, float roll,
            ISet<ShopKind> visited = null, Vector3? previousStop = null, int? onlyLine = null, ShopKind? onlyKind = null,
            int? favoredLine = null)
        {
            Array.Clear(shopsByKind, 0, shopsByKind.Length);
            foreach (var lease in leases)
                if (!lease.Shop.OnStrike && (visited == null || !visited.Contains(lease.Shop.Kind)) &&
                    (!onlyLine.HasValue || DemandLine(lease.Shop.Kind) == onlyLine.Value) &&
                    (!onlyKind.HasValue || lease.Shop.Kind == onlyKind.Value))
                    shopsByKind[(int)lease.Shop.Kind]++;

            float total = 0f;
            for (int i = 0; i < shopsByKind.Length; i++)
                if (shopsByKind[i] > 0)
                    total += Weight((ShopKind)i, favoredLine);
            if (total == 0)
                return null;

            // A duplicate shares its subtype's traffic rather than generating another demand pool.
            float ticket = roll * total;
            ShopKind selected = default;
            int instance = 0;
            for (int i = 0; i < shopsByKind.Length; i++)
            {
                int count = shopsByKind[i];
                if (count == 0)
                    continue;

                selected = (ShopKind)i;
                float weight = Weight(selected, favoredLine);
                instance = Mathf.Clamp(Mathf.FloorToInt(ticket / weight * count), 0, count - 1);
                ticket -= weight;
                if (ticket < 0f)
                    break;
            }

            MallShop closest = null;
            float closestDistance = float.PositiveInfinity;
            foreach (var lease in leases)
            {
                if (lease.Shop.Kind != selected || lease.Shop.OnStrike)
                    continue;
                if (previousStop == null)
                {
                    if (instance-- == 0)
                        return AvoidFullQueue(lease.Shop, leases, lease.Shop.CheckoutPosition);
                    continue;
                }

                float distance = (lease.Shop.CheckoutPosition - previousStop.Value).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = lease.Shop;
                }
            }
            return closest == null ? null : AvoidFullQueue(closest, leases, previousStop ?? closest.CheckoutPosition);
        }

        private static MallShop AvoidFullQueue(MallShop chosen, IReadOnlyList<MallTenant> leases, Vector3 from)
        {
            if (!chosen.CheckoutLineFull)
                return chosen;

            MallShop alternate = chosen;
            float nearest = float.PositiveInfinity;
            foreach (var lease in leases)
            {
                var shop = lease.Shop;
                if (shop.Kind != chosen.Kind || shop.OnStrike || shop.CheckoutLineFull || shop.CheckoutInterrupted)
                    continue;

                float distance = (shop.CheckoutPosition - from).sqrMagnitude;
                if (distance < nearest)
                {
                    nearest = distance;
                    alternate = shop;
                }
            }
            return alternate;
        }

        private float Weight(ShopKind kind, int? favoredLine)
        {
            int line = DemandLine(kind);
            int score = EffectiveScore(line);
            if (score <= 5)
                score = Math.Clamp(score + specialtyAdjustments[(int)kind], 1, 5);
            return score * score * (line == favoredLine ? ShopperInterestWeight : 1f) *
                (ShopSlot.NeedsKiosk(kind) ? 0.42f : 1f);
        }
    }
}

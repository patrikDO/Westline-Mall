using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallVendingMachine : MonoBehaviour
    {
        internal static void Build(Transform arm, MallArt art)
        {
            var unit = Group(arm, "Fizz vending machine", new(0, 0, MallArchitecture.VendingRadius), -90f);
            unit.gameObject.AddComponent<MallVendingMachine>();
            Block(unit, "Steel cabinet", new(0, 1.12f, 0), new(1.55f, 2.24f, 0.98f), art.Coral, true);
            Block(unit, "Plinth", new(0, 0.11f, 0), new(1.60f, 0.22f, 1.01f), art.Ink);
            FitDispenser(Group(unit, "Front dispenser", Vector3.zero), art);
            FitDispenser(Group(unit, "Rear dispenser", Vector3.zero, 180f), art);
            foreach (int yaw in new[] { 90, 270 })
            {
                var label = Group(unit, "Side badge", Vector3.zero, yaw);
                const float z = -0.785f;
                art.Lettering(label, "FIZZ", new(0, 1.47f, z), 0.052f, art.Cream.color);
                art.Lettering(label, "$1", new(0, 1.09f, z), 0.048f, art.Ink.color);
                for (int j = 0; j < 3; j++)
                    Block(label, "Stripe", new(0, 0.6f + j * 0.071f, z), new(0.75f - j * 0.16f, 0.034f, 0.012f), art.Cream);
            }
            art.BatchFixtures(unit, releaseWithScope: true);
        }

        private static void FitDispenser(Transform unit, MallArt art)
        {
            Block(unit, "Lightbox", new(0, 1.997f, -0.505f), new(1.39f, 0.32f, 0.07f), art.Cream);
            MallOffice.Fit(art.Lettering(unit, "F I Z Z", new(-0.22f, 2f, -0.55f), 0.048f, art.Ink.color), 0.85f, 0.26f);
            Block(unit, "Price tag", new(0.465f, 1.997f, -0.545f), new(0.45f, 0.32f, 0.017f), art.Ink);
            MallOffice.Fit(art.Lettering(unit, "$1", new(0.465f, 2f, -0.56f), 0.047f, art.Cream.color), 0.37f, 0.26f);
            Block(unit, "Refrigerator", new(-0.15f, 1.235f, -0.50f), new(1.05f, 1.07f, 0.06f), art.Ink);
            for (int row = 0; row < 3; row++)
            {
                float h = 0.77f + row * 0.333f;
                Block(unit, "Shelf strip", new(-0.15f, h, -0.57f), new(0.97f, 0.042f, 0.14f), art.Lamp);
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.53f + i * 0.19f;
                    var paint = art.Packaging[(i / 2 + row) % art.Packaging.Length];
                    Shape(PrimitiveType.Cylinder, unit, "Can", new(x, h + 0.146f, -0.565f), new(0.15f, 0.119f, 0.15f), paint);
                    Block(unit, "Brand", new(x, h + 0.15f, -0.642f), new(0.043f, 0.125f, 0.007f), art.Cream)
                        .transform.localRotation = Quaternion.Euler(0, 0, -28);
                }
            }
            Block(unit, "Coin panel", new(0.546f, 1.248f, -0.514f), new(0.25f, 0.98f, 0.08f), art.Ink);
            Block(unit, "Reader", new(0.546f, 1.54f, -0.565f), new(0.16f, 0.085f, 0.025f), art.Mint);
            for (int i = 0; i < 3; i++)
                Block(unit, "Selector", new(0.545f, 1.33f - i * 0.156f, -0.57f), new(0.144f, 0.06f, 0.039f), art.Cream);
            Block(unit, "Dispenser", new(-0.15f, 0.45f, -0.527f), new(0.89f, 0.285f, 0.085f), art.Ink);
            Block(unit, "Lip", new(-0.15f, 0.355f, -0.578f), new(0.81f, 0.065f, 0.078f), art.Teal);
        }
    }

    public sealed partial class MallPrototype
    {
        internal const int DrinkCost = 100;
        internal const int DrinkSeconds = 25;
        internal int DrinkDuration => DrinkSeconds + (Tickets >= OrbitRound.SodaPass ? 15 : 0);
        internal const int DrinkSpeedPercent = 35;
        private const int VendingInterval = 20;
        private const int ProfitPerMachine = 10;
        private float nextVendingSale;
        private int vendingMachines;
        internal int VendingCents { get; private set; }
        internal float DrinkRemaining => player.DrinkRemaining;
        internal MallVendingMachine TargetVending { get; private set; }

        private void BeginVending()
        {
            VendingCents = 0;
            nextVendingSale = Time.time + VendingInterval;
        }

        private void UpdateVending()
        {
            if (Time.time < nextVendingSale || nextVendingSale > phaseEndsAt)
                return;
            int cycles = 1 + Mathf.FloorToInt((Mathf.Min(Time.time, phaseEndsAt) - nextVendingSale) / VendingInterval);
            nextVendingSale += cycles * VendingInterval;
            int earnings = ProfitPerMachine * vendingMachines * cycles * (WornCharm == PocketPal.Nibbles ? 2 : 1);
            VendingCents += earnings;
            CashCents += earnings;
            RefreshLedger();
        }

        internal bool BuyDrink()
        {
            if (TargetVending == null || DrinkRemaining > 0 || CashCents < DrinkCost ||
                Phase is DayPhase.Foreclosed or DayPhase.Unavailable || IsPaused && !ActionsOpen)
                return false;
            CashCents -= DrinkCost;
            player.SetDrinkBoost(DrinkDuration);
            if (WornCharm == PocketPal.Hops) Health = Mathf.Min(100, Health + 30);
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }
    }
}

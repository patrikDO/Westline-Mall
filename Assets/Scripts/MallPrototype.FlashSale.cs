using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int FlashSeconds = 90, ExpressSeconds = 12, FlashPremium = 125, ExpressReward = 50;
        private Vector2Int[] flashPlan, flashStops;
        private int expressLegs;
        private float expressUntil, expressNotice;
        private FlashGate flashGate;
        internal bool FlashActive => flashStops != null;
        internal bool FlashTransfer { get; private set; }
        internal bool FlashUnlocked => ModelWins >= 3;
        internal bool CanTrackFlash => CanTrackModels && FlashUnlocked && flashPlan != null && SecondsRemaining >= FlashSeconds;
        internal int ModelLimit => PrizeOffered ? OfferSeconds : DoubleDown ? BossSeconds : FlashActive ? FlashSeconds : ModelSeconds;
        internal int ExpressLeft => Mathf.CeilToInt(TimeLeft(expressUntil));
        internal int ExpressBonus => ExpressReward * expressLegs;
        internal bool ExpressHit => FlashActive && Time.time < expressNotice;
        internal bool TwinBosses => ModelWins >= 9;
        internal int FlashStage => Mathf.Max(1, ModelRound + (FlashTransfer ? 1 : 0));
        internal string FlashStop(int index)
        {
            var stops = flashStops ?? flashPlan;
            return stops == null ? "–" : BlockId(stops[index]);
        }

        // Work backwards from today's regular objective. Choose the closest distinct
        // crossings so expansion never forces a race between opposite ends by default.
        private void PlanFlashSale()
        {
            flashPlan = null;
            if (!FlashUnlocked || RetailSites < 3) return;
            var last = ModelBlock;
            if (layout.FindNearestSection(last, modelSites.Contains, Day, out var middle) &&
                layout.FindNearestSection(middle, b => b != last && modelSites.Contains(b), Day, out var first))
                flashPlan = new[] { first, middle, last };
        }

        internal bool TrackFlashSale()
        {
            if (!CanTrackFlash || !TrackModels()) return false;
            flashStops = flashPlan;
            ModelBlock = flashStops[0];
            return true;
        }

        private void FinishFlashSale()
        {
            if (!FlashActive) return;
            ModelBlock = flashStops[2];
            flashStops = null;
            FlashTransfer = false;
            expressLegs = 0;
            expressUntil = expressNotice = 0;
            flashGate?.Hide();
        }

        private void StartTransfer()
        {
            FlashTransfer = true;
            ModelBlock = flashStops[ModelRound];
            expressUntil = Time.time + ExpressSeconds;
            expressNotice = 0;
            MapVisible = true;
            nextModels = 0;
            DrawFlashGate();
        }

        private void DrawFlashGate()
        {
            flashGate ??= new FlashGate(transform, art);
            flashGate.Show(ModelCenter, PlayerPosition, FlashTransfer && ExpressLeft > 0);
        }

        private void ReachNextWave()
        {
            if (Time.time < expressUntil)
            {
                expressLegs++;
                expressNotice = Time.time + 2;
                Health = Mathf.Min(100, Health + 15);
                nextBlast = Time.time;
            }
            expressUntil = 0;
            FlashTransfer = false;
            flashGate?.Hide();
            SpawnModels();
        }

        private void CaptureFlash(ModelRun run)
        {
            run.FlashStops = flashStops;
            run.Transferring = FlashTransfer;
            run.ExpressLegs = expressLegs;
            run.ExpressLeft = FlashTransfer ? Mathf.Min(ExpressSeconds, TimeLeft(expressUntil)) : 0;
        }

        private static bool ValidFlash(ModelRun run, int defenses, System.Func<Vector2Int,bool> retail)
        {
            if (!ValidTimer(run.Left) || !ValidTimer(run.ExpressLeft)) return false;
            var route = run.FlashStops;
            if (route == null || route.Length == 0)
                return !run.Transferring && run.ExpressLeft == 0 && run.ExpressLegs == 0 && run.Left <= ModelSeconds + .01f;
            if (route.Length != 3 || defenses < 3 || run.Round is < 0 or > 3 || run.Left > FlashSeconds + .01f ||
                run.Delay != 0 || run.ExpressLegs < 0 || run.ExpressLegs > Mathf.Max(0, run.Round - 1) ||
                route[0] == route[1] || route[1] == route[2] || route[2] == route[0] ||
                !retail(route[0]) || !retail(route[1]) || !retail(route[2])) return false;
            if (run.Transferring)
                return run.Round is 1 or 2 && run.ExpressLeft <= ExpressSeconds && run.Block == route[run.Round] &&
                    run.SweepAxis == 0 && run.Enemies is {Length: 0};
            return run.ExpressLeft == 0 && run.Block == route[Mathf.Max(0, run.Round - 1)] &&
                (run.Round != 0 || run.Left == 0);
        }

        private void RestoreFlash(ModelRun run)
        {
            if (run.FlashStops is not {Length: 3}) return;
            flashStops = run.FlashStops;
            FlashTransfer = run.Transferring;
            expressUntil = FlashTransfer ? Time.time + run.ExpressLeft : 0;
            expressLegs = run.ExpressLegs;
        }
    }
}

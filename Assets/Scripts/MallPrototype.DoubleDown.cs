using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int DoubleBlocks = 6, BossSeconds = 30, OfferSeconds = 12;
        internal bool DoubleDown { get; private set; }
        internal bool PrizeOffered { get; private set; }
        internal bool Siphon { get; private set; }
        internal int BossBest { get; private set; }
        internal bool CanDoubleDown => CanTrackModels && ModelWins >= DoubleBlocks;
        internal bool CanRaise => PrizeOffered && ModelRound < 3 && TimeLeft(modelDeadline)>0 &&
            Phase == DayPhase.Trading && TimeLeft(phaseEndsAt) >= BossSeconds;
        internal int PrizeAt(int round) => (ModelPayout / 2 + SweepBonus + TagBonus) * (1 << (round-1));
        private PrizeTill tillPrize;
        private Vector3 prizeSpot;
        private bool FacingPrize => PrizeOffered && tillPrize != null && tillPrize.AimedAt(player.View.transform);
        private float siphonUntil;
        private int siphonGain;

        internal bool TrackDoubleDown()
        {
            if (!CanDoubleDown || !TrackModels()) return false;
            DoubleDown = true;
            return true;
        }

        // No stake comes out of the mall's account. A banked round is a full
        // defense, so cashing out and the other missions share one daily win.
        private void OfferPrize()
        {
            PrizeOffered = true;
            modelDeadline = Time.time + OfferSeconds;
            nextModels = 0;
            PlaceTill();
        }

        private void PlaceTill()
        {
            var forward = Vector3.ProjectOnPlane(PlayerHeading,Vector3.up).normalized;
            prizeSpot = ModelCenter;
            if (FlatDistance(PlayerPosition,prizeSpot)<3.2f)
                prizeSpot += forward * 4.8f;
            tillPrize ??= new PrizeTill(transform,art);
            tillPrize.Show(prizeSpot,PrizeAt(ModelRound),ModelRound);
            tillPrize.Face(PlayerPosition);
        }

        private void UpdatePrize()
        {
            if (Time.time >= modelDeadline || FlatDistance(PlayerPosition,ModelCenter)>34f) WinModels();
            else tillPrize.Face(PlayerPosition);
        }

        internal bool ChoosePrize(bool raise)
        {
            if (!PrizeOffered || !TabletOpen || !IsPaused || raise && !CanRaise) return false;
            CloseTablet();
            if (!raise) WinModels();
            else
            {
                PrizeOffered = false;
                tillPrize.Hide();
                nextBlast = Time.time;
                modelDeadline = Mathf.Min(phaseEndsAt,Time.time+BossSeconds);
                SpawnModels();
            }
            return true;
        }

        private void ResetDoubleDown()
        {
            DoubleDown = PrizeOffered = false;
            tillPrize?.Hide();
        }

        private void DrainCell()
        {
            if (!Siphon || Health >= 100) return;
            siphonGain = Mathf.Min(15,100-Health);
            Health += siphonGain;
            siphonUntil = Time.time + 1.25f;
        }

        private static bool ValidBossRecord(MallCheckpoint save,int blocks)
        {
            if (save.BossBest==0) return !save.Siphon;
            // $105 is the smallest replay. A perfect new block doubles twice
            // with three $25 vaults and three $35 returns on top of $180.
            return save.Version>=38 && blocks>=DoubleBlocks && save.BossBest is >=105 and <=1440 &&
                (!save.Siphon || save.BossBest>=420);
        }

        private static bool ValidDoubleDown(MallCheckpoint save,ModelRun run,int blocks)
        {
            if (!run.DoubleDown) return !run.PrizeOffered;
            if (blocks<DoubleBlocks || save.Version<38 || run.FlashStops is {Length: >0} ||
                run.Delay!=0 || run.Left>BossSeconds+.01f) return false;
            int bosses = 0;
            foreach (var foe in run.Enemies)
                if (foe.Boss && ++bosses>run.Round) return false;
            return !run.PrizeOffered || run.Round is 1 or 2 && run.Left<=OfferSeconds+.01f &&
                run.Enemies.Length==0 && run.SweepAxis==0;
        }
    }
}
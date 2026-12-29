using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Westline
{
    [Serializable]
    internal sealed class MallOutbreakSave
    {
        [Serializable]
        internal sealed class Bottle
        {
            public Vector3 Position;
            public float Life;
        }
        public Vector2Int Site;
        public int Pairs, Secured;
        public float Remaining, Delay;
        public bool Spoiled;
        public Bottle[] Drops;
        public MallCheckpoint.Hostile[] Carriers;
    }

    public sealed partial class MallPrototype
    {
        private void CaptureOutbreak(MallCheckpoint save)
        {
            save.OutbreakLastWin = lastCleanup;
            save.CleanBlocks = cleanBlocks.ToArray();
            save.OutbreakTracked = OutbreakTracked;
            if (!OutbreakTracked) return;
            save.Outbreak = new MallOutbreakSave
            {
                Site = outbreakBlock, Pairs = pairs, Secured = secured, Spoiled = spoiled,
                Remaining = Mathf.Min(OutbreakSeconds,TimeLeft(outbreakEnds)),
                Delay = pairs < VialGoal/2 ? Mathf.Min(5,TimeLeft(nextPair)) : 0,
                Drops = drops.Select(v => new MallOutbreakSave.Bottle
                {
                    Position = v.Point, Life = Mathf.Min(VialLife,v.Left)
                }).ToArray(),
                Carriers = hostiles.Where(e => e != null && e.Carrier && !e.Out).Select(e =>
                    new MallCheckpoint.Hostile { Position=e.transform.position, Health=e.Health,
                        Runner=e.Runner, AttackDelay=e.AttackDelay, Bowled=bowled.Contains(e) }).ToArray()
            };
        }

        private static bool ValidOutbreak(MallCheckpoint save,HashSet<Vector2Int> cells,HashSet<Vector2Int> special)
        {
            var wins = save.CleanBlocks ?? Array.Empty<Vector2Int>();
            if (!save.OutbreakTracked && wins.Length == 0 && save.OutbreakLastWin == 0) return true;
            bool Retail(Vector2Int b) => cells.Contains(b) && (b==Vector2Int.zero || !special.Contains(b));
            if (save.Version < 38 || save.Progression.PharmacyUpgrades != 2 ||
                save.ProtectedBlocks is not { Length: >= 2 } || wins.Length > cells.Count ||
                wins.Any(b => !Retail(b)) || wins.Distinct().Count() != wins.Length ||
                save.OutbreakLastWin < wins.Length || save.OutbreakLastWin > save.Day ||
                (wins.Length > 0) != (save.OutbreakLastWin > 0)) return false;
            if (!save.OutbreakTracked) return true;
            bool rush = wins.Length >= 3;
            var run = save.Outbreak;
            if (run == null || save.Live?.Phase != MallCheckpoint.LivePhase.Trading || save.ModelsTracked ||
                save.ServiceLeft > 0 || save.OutbreakLastWin == save.Day || !Retail(run.Site) ||
                !ValidTimer(run.Remaining) || run.Remaining > (rush ? 32 : 45) || run.Remaining > save.Live.SecondsLeft+.01f ||
                !ValidTimer(run.Delay) || run.Delay > (rush ? 3.5f : 5f) || run.Pairs < 0 || run.Pairs > VialGoal/2 ||
                run.Secured < 0 || run.Secured >= VialGoal || run.Drops == null || run.Carriers == null ||
                run.Drops.Length + run.Carriers.Length + run.Secured != 2*run.Pairs ||
                run.Pairs == 0 && (run.Remaining != 0 || run.Delay != 0 || run.Spoiled)) return false;
            return run.Drops.All(v => v != null && v.Position.sqrMagnitude < 1e8f && ValidTimer(v.Life) && v.Life <= (rush ? 6 : 8)) &&
                run.Carriers.All(e => e != null && e.Position.sqrMagnitude < 1e8f && e.Health > 0 &&
                    e.Health <= (e.Runner ? 75 : 150) && ValidTimer(e.AttackDelay) && e.AttackDelay <= 1.71f);
        }

        private void RestoreOutbreak(MallCheckpoint save)
        {
            lastCleanup = save.OutbreakLastWin;
            if (save.CleanBlocks != null) cleanBlocks.UnionWith(save.CleanBlocks);
            if (!save.OutbreakTracked) return;
            var run = save.Outbreak;
            OutbreakTracked = true;
            modelNoticeUntil = 0;
            outbreakBlock = run.Site;
            pairs = run.Pairs;
            secured = run.Secured;
            spoiled = run.Spoiled;
            outbreakEnds = Time.time + run.Remaining;
            nextPair = Time.time + run.Delay;
            foreach (var vial in run.Drops) drops.Add(new LooseVial(vial.Position,vial.Life));
            foreach (var e in run.Carriers)
                if (!SpawnCarrier(e.Position,e.Runner,e.Health,e.AttackDelay,e.Bowled))
                {
                    StopOutbreak("Aisle blocked   ·   Retry");
                    return;
                }
        }
    }
}

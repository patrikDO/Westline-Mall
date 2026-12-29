using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int VaultBlocks = 5, FastVaultBlocks = 8;
        private const float VaultLimit = 28;
        private MallEnemy vault;
        private Vector2Int vaultGoal;
        private VaultGate vaultGate;
        internal bool Cashback { get; private set; }
        internal bool VaultActive => vault != null && !vault.Out && Phase == DayPhase.Trading;
        internal Vector3 VaultPoint => vault.transform.position;
        internal Vector3 VaultExit => layout.Geometry.TransformPoint(new Vector3(vaultGoal.x,0,vaultGoal.y)*MallLayout.SectionSize);
        private int VaultBonus => 150 + 15 * Mathf.Clamp(ModelWins-VaultBlocks,0,7);
        private bool CanRunVault => ModelWins >= VaultBlocks && Phase == DayPhase.Trading && SecondsRemaining >= 15 && !VaultActive;
        private string VaultCue => !VaultActive ? null :
            Mathf.Min(vault.Remaining,SecondsRemaining) < 7 ?
            $"Stop the safe!   ·   {Mathf.CeilToInt(Mathf.Min(vault.Remaining,SecondsRemaining))}s   ·   +${VaultBonus}" :
            $"Stop it before {BlockId(vaultGoal)}   ·   {Mathf.CeilToInt(Vector3.Distance(VaultPoint,VaultExit))} m left   ·   +${VaultBonus}";

        // The safe's normal jackpot is already in the till. This chase is a bonus.
        // Prefer a destination about two crossings away, even in a sprawling mall.
        private void StartVaultRun(bool learnedRebound)
        {
            if (!CanRunVault) return;
            var origin = SafePoint;
            var choices = new List<Vector2Int>();
            var current = MapCellAt(origin);
            foreach (var block in modelSites)
                if (block != current) choices.Add(block);
            float Score(Vector2Int cell)
            {
                Vector3 delta = layout.Geometry.TransformPoint(new Vector3(cell.x,0,cell.y)*MallLayout.SectionSize)-origin;
                return Mathf.Abs(104 - delta.magnitude);
            }
            choices.Sort((a,b) => Score(a).CompareTo(Score(b)));
            foreach (var block in choices)
            {
                if (!SpawnVault(origin,block,ModelWins >= FastVaultBlocks,0,VaultLimit,0)) continue;
                theftNotice = (learnedRebound ? "Rebound" : "Jackpot") + $"   +${SafeJackpot}   ·   Chase the safe!";
                theftNoticeUntil = Time.time + 2.4f;
                if (progression.MinimapBuilt) MapVisible = true;
                return;
            }
        }

        private bool SpawnVault(Vector3 origin,Vector2Int goal,bool fast,int hp,float left,float slow)
        {
            if (!layout.HasSection(goal)) return false;
            vaultGoal = goal;
            var bot = MallEnemy.Spawn(layout,art,origin,HostileKind.Vault,seconds:left);
            if (bot == null) return false;
            if (!bot.StartVault(this,art,VaultExit,fast,hp,slow))
            {
                bot.Retire();
                return false;
            }
            vault = bot;
            ResetCoinTrap();
            hostiles.Add(bot);
            vaultGate ??= new VaultGate(transform,art);
            vaultGate.Show(VaultExit);
            return true;
        }

        // Both player and guard hits go through MallEnemy.Knockout. Settle immediately
        // so even a save on the same frame cannot lose or duplicate the reward.
        internal void FinishVault(MallEnemy bot,bool caught)
        {
            if (bot != vault || vault == null) return;
            vault = null;
            vaultGate.Hide();
            ResetCoinTrap();
            if (Phase != DayPhase.Trading) return;
            if (caught)
            {
                int bonus = VaultBonus;
                CashCents += bonus * 100;
                theftNotice = (Cashback ? "Vault Runner stopped" : "Bumper Cashback unlocked") + $"   ·   +${bonus}";
                Cashback = true;
                RefreshLedger();
            }
            else theftNotice = "Safe escaped   ·   Jackpot kept";
            theftNoticeUntil = Time.time + 4;
        }

        private void SaveVault(MallCheckpoint save)
        {
            save.Cashback = Cashback;
            if (!VaultActive || vault.Remaining <= 0) return;
            save.VaultHealth = vault.Health;
            save.VaultGoal = vaultGoal;
            save.VaultPosition = VaultPoint;
            save.VaultSeconds = Mathf.Min(VaultLimit,vault.Remaining);
            save.VaultSlow = Mathf.Min(.85f,vault.VaultSlow);
            save.FastVault = vault.FastVault;
            if (vault.FastVault)
            {
                save.CoinTimer = trapClock;
                save.CoinArmed = trapArmed;
                if (trapArmed) save.CoinSpot = trapSpot;
            }
        }

        private void RestoreVault(MallCheckpoint save)
        {
            Cashback = save.Cashback;
            if (save.VaultHealth > 0 && !SpawnVault(save.VaultPosition,save.VaultGoal,save.FastVault,
                    save.VaultHealth,save.VaultSeconds,save.VaultSlow))
            {
                theftNotice = "Route closed   ·   Jackpot kept";
                theftNoticeUntil = Time.time + 4;
            }
            if (VaultActive && vault.FastVault)
            {
                trapClock = save.CoinTimer;
                trapArmed = save.CoinArmed;
                trapSpot = save.CoinSpot;
            }
        }

        private static bool ValidVault(MallCheckpoint save,HashSet<Vector2Int> cells,HashSet<Vector2Int> special)
        {
            if (!ValidTrap(save)) return false;
            if (save.VaultHealth == 0 && save.VaultSeconds == 0 && save.VaultSlow == 0 &&
                !save.FastVault && !save.Cashback) return true;
            if (save.Version < 38 || !save.Rebound || save.ProtectedBlocks is not { Length: >= VaultBlocks }) return false;
            if (save.VaultHealth == 0) return save.VaultSeconds == 0 && save.VaultSlow == 0 && !save.FastVault;
            return save.Live?.Phase == MallCheckpoint.LivePhase.Trading && save.Live.ReportedTheft &&
                string.IsNullOrEmpty(save.Live.ThiefTarget) && save.SafeRemaining == 0 &&
                save.VaultHealth > 0 && save.VaultHealth <= MallEnemy.VaultHP(save.FastVault) &&
                (!save.FastVault || save.ProtectedBlocks.Length >= FastVaultBlocks) &&
                save.VaultSeconds is > 0 and <= VaultLimit && save.VaultSlow is >= 0 and <= .85f &&
                save.VaultPosition.sqrMagnitude < 1e8f && cells.Contains(save.VaultGoal) &&
                (save.VaultGoal == Vector2Int.zero || !special.Contains(save.VaultGoal));
        }
    }

    internal sealed partial class MallEnemy
    {
        private MallPrototype vaultOwner;
        private Vector3 vaultDestination;
        private VaultSuit vaultSuit;
        internal static int VaultHP(bool fast) => fast ? 265 : 185;
        internal bool FastVault { get; private set; }
        internal float VaultSlow => Mathf.Max(0,stagger-Time.time);

        internal bool StartVault(MallPrototype owner,MallArt art,Vector3 destination,bool fast,int hp,float slow)
        {
            agent.speed = fast ? 8.2f : 6.6f;
            agent.acceleration = 27;
            agent.angularSpeed = 650;
            agent.avoidancePriority = 18;
            if (!walk.TryAssign(destination,out _)) return false;
            vaultDestination = destination;
            vaultOwner = owner;
            FastVault = fast;
            Maximum = VaultHP(fast);
            Health = hp > 0 ? hp : Maximum;
            stagger = Time.time + slow;
            name = "Vault Runner";
            vaultSuit = new VaultSuit(visual,art,fast);
            return true;
        }

        internal void RefreshVaultRoute()
        {
            if (agent.isOnNavMesh && !Out && !visual.Down) walk.TryAssign(vaultDestination,out _);
        }

        private bool TickVault()
        {
            if (Out || Time.time >= expires || (transform.position-vaultDestination).sqrMagnitude < 1.20f) return false;
            bool slowed = VaultSlow > 0;
            agent.speed = slowed ? 2.2f : FastVault ? 8.2f : 6.6f;
            visual.Walk(agent.velocity.magnitude,Time.deltaTime);
            vaultSuit.Animate(slowed);
            return walk.Tick() == MallAgentWalkStatus.Moving || walk.TryAssign(vaultDestination,out _);
        }
    }
}

using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const float PatchDuration = 3f;
        private const int GoldPatchWins = 8;
        private float patchUntil, patchGreeting;
        private string patchNotice;
        private PatchDrone patchDrone;

        internal bool PatchInstalled => ModelWins > 0 && progression.JetFistsBuilt && progression.GuardRadioBuilt;
        internal bool GoldPatch => PatchInstalled && ModelWins >= GoldPatchWins;
        internal bool PatchReady { get; private set; }
        internal bool PatchShield => Phase == DayPhase.Trading && Time.time < patchUntil;
        internal float ShieldFraction => Mathf.Clamp01((patchUntil - Time.time) / PatchDuration);
        internal bool CanChargePatch => PatchInstalled && !PatchReady && NextRoboticsIssue != null;
        internal string PatchName => GoldPatch ? "Gold Patch" : "Patch";
        internal int PatchRange => GoldPatch ? 9 : 6;
        internal int PatchHeal => GoldPatch ? 75 : 50;
        private int PatchDamage => GoldPatch ? 150 : 85;
        private Vector3 PulseCenter => PlayerPosition + Vector3.up;

        private void ChargePatch()
        {
            PatchReady = true;
            patchGreeting = Time.time + 3.5f;
            patchNotice = PatchName + "   ·   Rescue at 30 HP";
        }

        private bool InPatchRange(MallEnemy enemy)
        {
            if (enemy == null || !enemy.Dangerous || enemy.GetComponent<MallPersonVisual>().Down) return false;
            Vector3 target = enemy.transform.position + Vector3.up;
            return (target - PulseCenter).sqrMagnitude <= PatchRange * PatchRange &&
                !Physics.Linecast(PulseCenter, target, 1 << 0, QueryTriggerInteraction.Ignore);
        }

        internal bool CanSendPatch => PatchReady && Phase == DayPhase.Trading && !PatchShield &&
            (InPatchRange(ThiefBody) || hostiles.Exists(InPatchRange));

        // A deliberate burst spends the same charge as emergency aid. Recheck the
        // target before leaving the tablet so empty clicks never cost a repair.
        internal bool SendPatch()
        {
            if (!TabletOpen || !IsPaused || !CanSendPatch) return false;
            CloseTablet();
            ReleasePatch(false);
            return true;
        }

        private void ReleasePatch(bool rescue)
        {
            PatchReady = false;
            patchUntil = Time.time + PatchDuration;
            lastHit = -20f;
            Health = Mathf.Min(100, Health + PatchHeal);
            int hits = 0;
            foreach (var enemy in hostiles) Shock(enemy);
            if (ThiefBody != null && !hostiles.Contains(ThiefBody)) Shock(ThiefBody);
            patchNotice = rescue ? PatchName + " to the rescue!" : $"{PatchName}   ·   {hits} hit";
            patchDrone ??= new PatchDrone(player.View, transform, art);
            patchDrone.Burst(PlayerPosition, PatchRange, GoldPatch);

            void Shock(MallEnemy enemy)
            {
                if (!InPatchRange(enemy)) return;
                var push = Vector3.ProjectOnPlane(enemy.transform.position - PlayerPosition, Vector3.up).normalized;
                if (HitEnemy(enemy, PatchDamage, push * 8f + Vector3.up * 5f, true)) hits++;
            }
        }

        private void UpdatePatch()
        {
            bool show = PatchShield || PatchReady && (RadioEquipped || Time.time < patchGreeting);
            if (!show && patchDrone == null) return;
            patchDrone ??= new PatchDrone(player.View, transform, art);
            patchDrone.Tick(show, GoldPatch, PatchShield ? patchUntil - Time.time : 0);
        }

        private void RestorePatch(MallCheckpoint save)
        {
            PatchReady = save.PatchReady;
            patchUntil = Time.time + save.PatchShieldSeconds;
            if (PatchShield) patchNotice = PatchName + " shield";
        }

        private static bool ValidPatch(MallCheckpoint save) =>
            ValidTimer(save.PatchShieldSeconds) && save.PatchShieldSeconds <= PatchDuration &&
            (save.PatchShieldSeconds == 0 || save.Live?.Phase == MallCheckpoint.LivePhase.Trading) &&
            (!save.PatchReady && save.PatchShieldSeconds == 0 ||
             save.LastDemoFaultDay > 0 && save.ProtectedBlocks is { Length: > 0 } &&
             save.Progression.JetShoesBuilt && save.Progression.GuardRadioBuilt);
    }
}

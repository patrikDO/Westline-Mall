using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const float WireCooldown = 5f, WireCombo = 1.5f;
        private readonly HashSet<Vector2Int> wireFinales = new();
        private readonly List<MallEnemy> wireTargets = new();
        private LiveWireRig wireRig;
        private float wireReadyAt, wireCycle = WireCooldown, wireNoticeUntil;
        private string wireNotice;

        internal int WireWins => wireFinales.Count;
        internal bool LiveWire => WireWins > 0;
        internal bool GoldWire => WireWins == 3;
        internal string WireName => GoldWire ? "Gold Live Wire" : "Live Wire";
        internal int WireDamage => GoldWire ? 150 : 95;
        internal float WireRadius => GoldWire ? 4 : 2.5f;
        internal float WireRemaining => TimeLeft(wireReadyAt);
        internal bool WireLock(MallEnemy enemy) => GrappleEquipped && wireTargets.Contains(enemy);

        private string WireHint => !LiveWire ? null :
            Time.time < wireNoticeUntil ? wireNotice :
            wireTargets.Count > 0 ? $"Right click   ·   Shock {wireTargets.Count}" :
            WireRemaining > 0 && !player.Pulling ? $"Live Wire   ·   {WireRemaining:0.0}s" : null;

        // Aim through a lane of enemies. Both the main cable and each fork need
        // a clear path. People use the ignore-raycast layer and never block a shot.
        private void FindWireTargets()
        {
            wireTargets.Clear();
            if (!LiveWire || !GrappleEquipped || IsPaused || WireRemaining > 0 || TargetTenant != null ||
                (Phase != DayPhase.Trading && !NightActive) || (hostiles.Count == 0 && ThiefBody == null)) return;
            var view = player.View.transform;
            var origin = view.position;
            var forward = view.forward;
            const int solid = 1 | (1 << MallGrappleAnchor.CeilingLayer);
            float limit = Physics.Raycast(origin,forward,out var wall,Mathf.Infinity,solid,QueryTriggerInteraction.Ignore) ?
                wall.distance : Mathf.Infinity;
            foreach (var enemy in hostiles) Consider(enemy);
            if (ThiefBody != null && !hostiles.Contains(ThiefBody)) Consider(ThiefBody);

            void Consider(MallEnemy enemy)
            {
                if (enemy == null || !enemy.Dangerous || enemy.GetComponent<MallPersonVisual>().Down) return;
                Vector3 chest = WirePoint(enemy), offset = chest - origin;
                float depth = Vector3.Dot(offset,forward);
                if (depth <= 0 || depth >= limit) return;
                var branch = origin + depth * forward;
                float radius = Mathf.Min(WireRadius,.55f + depth*.62f);
                if ((branch-chest).sqrMagnitude > radius*radius ||
                    Physics.Linecast(origin,chest,solid,QueryTriggerInteraction.Ignore) ||
                    Physics.Linecast(branch,chest,solid,QueryTriggerInteraction.Ignore)) return;
                wireTargets.Add(enemy);
            }
        }

        private static Vector3 WirePoint(MallEnemy enemy) =>
            enemy.transform.position + Vector3.up * (enemy.Foreman ? 1.55f : 1.14f);

        private void UpdateWire()
        {
            if (!LiveWire) return;
            wireRig ??= new LiveWireRig(grappleSpool.parent, transform, art);
            FindWireTargets();
            wireRig.Tick(GoldWire,1f - WireRemaining/wireCycle,wireTargets.Count > 0);
        }

        private bool TryWire()
        {
            if (!LiveWire || !GrappleEquipped || IsPaused) return false;
            FindWireTargets();
            if (wireTargets.Count == 0) return false;
            wireRig ??= new LiveWireRig(grappleSpool.parent, transform, art);
            var view = player.View.transform;
            var direction = view.forward;
            int hits = 0;
            bool counter = false;
            float reach = 0;
            foreach (var enemy in wireTargets)
            {
                var point = WirePoint(enemy);
                var push = Vector3.ProjectOnPlane(direction,Vector3.up).normalized * 7f + Vector3.up * 4.5f;
                counter |= enemy.InterruptSlam(point);
                if (!HitEnemy(enemy,WireDamage,push,true)) continue;
                float depth = Vector3.Dot(point-view.position,direction);
                reach = Mathf.Max(reach,depth);
                wireRig.Arc(hits++, view.position + direction*depth, point, GoldWire);
            }
            wireTargets.Clear();
            if (hits == 0) return false;
            wireRig.Discharge(grappleSpool.position,view.position + direction*reach,hits,GoldWire);
            contactTime = Time.time;
            wireCycle = hits >= 2 ? WireCombo : WireCooldown;
            wireReadyAt = Time.time + wireCycle;
            wireNoticeUntil = Time.time + 1.15f;
            wireNotice = counter ? "Slam stopped!" : hits > 1 ? $"{hits} hit   ·   Fast charge" : WireName + "   ·   Hit";
            return true;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal MallGuard Alpha => guard;
        internal MallGuard Bravo => reliefGuard;
        internal bool PatrolRequested { get; private set; }
        private readonly Dictionary<Vector2Int, float> lastPatrol = new();
        private float nextGuardScan;

        internal bool PostGuard(bool relief, Vector2Int? post)
        {
            var officer = relief ? reliefGuard : guard;
            if (officer == null || Phase is DayPhase.Foreclosed or DayPhase.Unavailable) return false;
            if (post.HasValue)
            {
                if (post.Value == MallLayout.OfficeGrid || !layout.HasSection(post.Value)) return false;
                officer.SetSector(post.Value, true);
                // A free-roaming partner can take the next uncovered wing.
                var partner = relief ? guard : reliefGuard;
                if (partner != null && !partner.Posted && partner.Sector == post.Value) RotatePatrol(partner, officer);
            }
            else RotatePatrol(officer, relief ? guard : reliefGuard);
            SavePlanningCheckpoint();
            return true;
        }

        // Prefer leased sections within walking distance. Time since the last visit
        // eventually outweighs the distance penalty for an outlying store.
        private void RotatePatrol(MallGuard officer, MallGuard other)
        {
            var current = layout.CellAt(officer.Position);
            lastPatrol[current] = Time.time;
            var destination = current;
            float best = float.NegativeInfinity;
            void Consider(Vector2Int cell)
            {
                if (cell == MallLayout.OfficeGrid || other != null && other.Sector == cell) return;
                int shops = ShopsInBlock(cell);
                if (shops == 0 && cell != Vector2Int.zero && !IsPlayCenter(cell) && !IsTransitLobby(cell) &&
                    !IsExpoHall(cell) && cell != CourtyardCell) return;
                var d = cell - current;
                float age = lastPatrol.TryGetValue(cell, out float seen) ? Time.time - seen : Time.time + 40f;
                float score = age + Mathf.Min(8, shops) * 2f - (Mathf.Abs(d.x) + Mathf.Abs(d.y)) * 6f;
                if (cell == current) score -= 32f;
                if (score <= best) return;
                best = score;
                destination = cell;
            }
            Consider(Vector2Int.zero);
            foreach (var cell in expansions) Consider(cell);
            if (float.IsNegativeInfinity(best)) destination = Vector2Int.zero;
            officer.SetSector(destination, false);
        }

        private MallEnemy ClosestThreat(Vector3 from, Vector2Int? block = null, bool patrol = false)
        {
            if (Phase != DayPhase.Trading) return null;
            float best = float.PositiveInfinity;
            MallEnemy target = null;
            foreach (var enemy in hostiles)
            {
                if (enemy == null || !enemy.Dangerous || enemy.Remaining < .1f) continue;
                var position = enemy.transform.position;
                if (block.HasValue && layout.CellAt(position) != block.Value) continue;
                float distance = (from - position).sqrMagnitude;
                if (distance >= best) continue;
                if (patrol)
                {
                    if (guard?.Threat == enemy || reliefGuard?.Threat == enemy || radioGuard?.Threat == enemy) continue;
                    bool alert = AutomaticGuardDispatch || layout.HasCameraCoverage(position);
                    if (!alert && (distance > 18f * 18f || Physics.Linecast(from + Vector3.up,
                        position + Vector3.up, 1 << 0, QueryTriggerInteraction.Ignore))) continue;
                }
                best = distance;
                target = enemy;
            }
            return target;
        }

        internal bool DangerIn(Vector2Int cell) => IncidentAt(cell) != null;

        internal string IncidentAt(Vector2Int cell)
        {
            if (ActiveThief is { } suspect && layout.CellAt(suspect.Position) == cell) return "Thief";
            foreach (var unit in hostiles)
                if (unit != null && unit.Dangerous && layout.CellAt(unit.transform.position) == cell)
                    return ThreatName(unit);
            return null;
        }

        internal static string ThreatName(MallEnemy target) =>
            target.Kind == HostileKind.Vault ? "Vault Runner" :
            target.Kind == HostileKind.Model ? "Floor model" : target.Kind == HostileKind.Mutant ? "Mutant" : "Angry shopper";

        private void UpdatePatrols()
        {
            if (guard?.Rotate == true) RotatePatrol(guard, reliefGuard);
            if (reliefGuard?.Rotate == true) RotatePatrol(reliefGuard, guard);
            bool open = Phase == DayPhase.Trading;
            void Assist(MallGuard officer)
            {
                if (officer == null || !officer.Responding) return;
                var target = officer.Threat;
                if (!officer.Protect(open) || target.Kind == HostileKind.Vault) return;
                string result = target.Kind == HostileKind.Model ? "Model stopped" : target.Kind == HostileKind.Mutant ? "Mutant stopped" : "Shopper subdued";
                theftNotice = $"{result}  ·  {BlockId(layout.CellAt(officer.Position))}";
                theftNoticeUntil = Time.time + 3f;
                if (officer == radioGuard)
                    RadioFeedback(target.Kind == HostileKind.Mutant ? "Cleanup in " + BlockId(layout.CellAt(officer.Position)) + "." : "Nap time.");
            }
            Assist(radioGuard);
            Assist(guard);
            Assist(reliefGuard);
            if (!open || hostiles.Count == 0 || Time.time < nextGuardScan) return;
            nextGuardScan = Time.time + .35f;
            // Let the nearer officer take the call and the other keep patrolling.
            var a = guard?.Available == true ? ClosestThreat(guard.Position, patrol:true) : null;
            var b = reliefGuard?.Available == true ? ClosestThreat(reliefGuard.Position, patrol:true) : null;
            if (a != null && a == b)
            {
                var pos = a.transform.position;
                bool first = (guard.Position - pos).sqrMagnitude <= (reliefGuard.Position - pos).sqrMagnitude;
                if (!(first ? guard : reliefGuard).Respond(a)) (first ? reliefGuard : guard).Respond(a);
                return;
            }
            if (a != null) guard.Respond(a);
            if (b != null) reliefGuard.Respond(b);
        }

        // A tablet dispatch temporarily interrupts the patrol without changing its post.
        internal bool IsCovered(Vector2Int cell)
        {
            if (ActiveThief is { } thief && layout.CellAt(thief.Position) == cell)
                return guard?.Pursuing == true || reliefGuard?.Pursuing == true || radioGuard?.Pursuing == true;
            var opponent = ClosestThreat(PlayerPosition, cell);
            return opponent != null && (guard?.Threat == opponent || reliefGuard?.Threat == opponent || radioGuard?.Threat == opponent);
        }

        internal bool SendPatrol(Vector2Int cell)
        {
            if (Phase != DayPhase.Trading || !GuardAvailable || IsCovered(cell)) return false;
            var suspect = ActiveThief is { } t && layout.CellAt(t.Position) == cell ? t : null;
            var threat = suspect == null ? ClosestThreat(PlayerPosition, cell) : null;
            if (threat == null && suspect == null) return false;
            var point = suspect != null ? suspect.Position : threat.transform.position;
            var first = guard;
            var second = reliefGuard;
            if (second?.Available == true && (first?.Available != true || second.DistanceTo(point) < first.DistanceTo(point)))
                (first, second) = (second, first);
            bool Send(MallGuard unit) => unit?.Available == true &&
                (suspect != null ? unit.Chase(suspect) : unit.Respond(threat));
            return Send(first) || Send(second);
        }

        private MallEnemy SavedOpponent(MallCheckpoint.Patrol saved)
        {
            if (!saved.Responding || !float.IsFinite(saved.Target.sqrMagnitude)) return null;
            MallEnemy best = null;
            float limit = 2.1f * 2.1f;
            foreach (var enemy in hostiles)
            {
                if (enemy == null || !enemy.Dangerous || (enemy.Kind == HostileKind.Mutant) != saved.Mutant) continue;
                float distance = (enemy.transform.position - saved.Target).sqrMagnitude;
                if (distance >= limit) continue;
                best = enemy;
                limit = distance;
            }
            return best;
        }

        private void RestoreResponder(MallCheckpoint.Patrol saved)
        {
            if (saved == null || !saved.Present || !progression.GuardRadioBuilt ||
                !float.IsFinite(saved.Position.sqrMagnitude) || !layout.HasSection(layout.CellAt(saved.Position))) return;
            radioGuard ??= new MallGuard(layout, art, saved.Position, onCall:true);
            radioDay = Day;
            if (saved.Chasing && ActiveThief != null) radioGuard.SummonForChase(saved.Position);
            else if (SavedOpponent(saved) is { } enemy) radioGuard.Respond(enemy, saved.Position);
            else if (!string.IsNullOrEmpty(saved.Report) && saved.RadioIssue is >= 0 and <= (int)RadioIssue.Payment)
            {
                radioIssue = (RadioIssue)saved.RadioIssue;
                var tenant = leases.Find(t => t.TenantId == saved.Report);
                if (tenant != null && RadioIssueOpen(tenant) && !GuardRespondingTo(tenant))
                    radioGuard.Summon(tenant, saved.Position);
            }
        }

        private void RestorePatrol(MallGuard officer, MallCheckpoint.Patrol saved)
        {
            if (officer == null || saved == null || !saved.Present || !layout.HasSection(saved.Cell) ||
                saved.Cell == MallLayout.OfficeGrid || !float.IsFinite(saved.Position.sqrMagnitude)) return;
            officer.RestorePosition(saved.Position);
            officer.SetSector(saved.Cell, saved.Posted);
            if (saved.Chasing && ActiveThief != null) officer.Chase(ActiveThief);
            else if (SavedOpponent(saved) is { } enemy) officer.Respond(enemy);
            else if (!string.IsNullOrEmpty(saved.Report))
            {
                var tenant = securityReports.Find(t => t.TenantId == saved.Report);
                if (tenant != null && !GuardRespondingTo(tenant)) officer.Dispatch(tenant);
            }
        }
    }
}

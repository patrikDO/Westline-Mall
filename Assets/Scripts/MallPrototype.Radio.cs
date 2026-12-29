using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private enum RadioIssue { Theft, Strike, Payment }

        // A single on-call officer belongs to the handset. Hired patrols keep their routes.
        private MallGuard radioGuard;
        private RadioIssue radioIssue;
        private int radioDay;
        private float radioMessageUntil;
        private string radioMessage;
        private MallTenant RadioReportAssignment => radioIssue == RadioIssue.Theft ? radioGuard?.Assignment : null;

        internal string RadioStatus
        {
            get
            {
                if (NightActive) return "Expo closed to security";
                if (radioGuard?.Responding == true) return "Backup on scene";
                if (radioGuard?.Pursuing == true) return "In pursuit";
                if (radioGuard?.Assignment is { } assigned)
                    return $"On the way · {assigned.Shop.ShopName}";
                if (Time.time < radioMessageUntil) return radioMessage;
                if (ActiveThief is { } thief && layout.CellAt(thief.Position) == layout.CellAt(PlayerPosition))
                    return "Call security  ·  Thief";
                if (ClosestThreat(PlayerPosition, layout.CellAt(PlayerPosition)) is { } danger)
                    return $"Call backup  ·  {ThreatName(danger)}";
                return LocalRadioTarget(out _) is { } shop ? $"Call security · {shop.Shop.ShopName}" : "All quiet here.";
            }
        }

        private MallTenant LocalRadioTarget(out RadioIssue issue)
        {
            var block = layout.CellAt(PlayerPosition);
            issue = RadioIssue.Theft;
            if (block == MallLayout.OfficeGrid || Phase is DayPhase.Unavailable or DayPhase.Foreclosed)
                return null;

            // The shop owns the dispute even while its owner is in the collection line.
            bool Here(MallTenant t) => t.Shop != null && t.Bay != null &&
                layout.CellAt(t.Bay.ShopOrigin.position) == block && !GuardRespondingTo(t);

            if (ActiveThief is { } suspect && layout.CellAt(suspect.Position) == block)
                return suspect.Target;

            if (TradingStrikeCount > 0)
                foreach (var t in strikingTenants)
                    if (Here(t))
                    {
                        issue = RadioIssue.Strike;
                        return t;
                    }

            if (Collecting)
                foreach (var t in settlementQueue)
                    if (t.HasPaymentDispute && !t.PaidToday && t != AuditTarget && Here(t))
                    {
                        issue = RadioIssue.Payment;
                        return t;
                    }

            foreach (var t in securityReports)
                if (Here(t)) return t;
            return null;
        }

        internal bool TryRadioDispatch()
        {
            if (IsPaused || !RadioEquipped || NightActive || radioGuard?.Assignment != null ||
                radioGuard?.Pursuing == true || radioGuard?.Responding == true) return false;
            var tenant = LocalRadioTarget(out var issue);
            var block = layout.CellAt(PlayerPosition);
            bool chase = ActiveThief is { } suspect && layout.CellAt(suspect.Position) == block;
            var threat = chase ? null : ClosestThreat(PlayerPosition, block);
            if (tenant == null && threat == null) return false;
            if (!layout.TryGetSectionCenter(block, out var center)) return false;

            radioGuard ??= new MallGuard(layout, art, center, onCall: true);
            var feet = PlayerPosition;
            feet.y = center.y;
            var forward = player.transform.forward;
            var right = player.transform.right;
            bool Spawn(Vector3 point)
            {
                if (!NavMesh.SamplePosition(point, out var floor, 0.85f, NavMesh.AllAreas) ||
                    layout.CellAt(floor.position) != block || (feet - floor.position).sqrMagnitude < 1.44f ||
                    Physics.CheckCapsule(floor.position + Vector3.up * 0.36f, floor.position + Vector3.up * 1.5f,
                        0.31f, 1 << 2, QueryTriggerInteraction.Ignore)) return false;
                if (threat != null) return radioGuard.Respond(threat, floor.position);
                return chase
                    ? radioGuard.SummonForChase(floor.position)
                    : radioGuard.Summon(tenant, floor.position);
            }

            if (!Spawn(feet + forward * 2.6f + right * 1.2f) && !Spawn(feet + forward * 2.6f - right * 1.2f) &&
                !Spawn(feet - forward * 2f) && !Spawn(center) && !Spawn(center + right * 3f) && !Spawn(center - right * 3f))
            {
                RadioFeedback("Can't get through.");
                return false;
            }
            radioIssue = issue;
            radioDay = Day;
            radioMessageUntil = 0;
            RefreshProgression();
            return true;
        }

        private void RadioFeedback(string message)
        {
            radioMessage = message;
            radioMessageUntil = Time.time + 2.2f;
        }

        private bool RadioIssueOpen(MallTenant tenant)
        {
            if (tenant.Shop == null || Phase is DayPhase.Foreclosed or DayPhase.Unavailable) return false;
            return radioIssue switch
            {
                RadioIssue.Strike => Day == radioDay && TradingStrikeCount > 0 && strikingTenants.Contains(tenant),
                RadioIssue.Payment => Day == radioDay && Collecting && tenant.HasPaymentDispute &&
                    !tenant.PaidToday && tenant != AuditTarget,
                _ => HasSecurityReport(tenant)
            };
        }

        private void UpdateRadioCall()
        {
            if (radioGuard == null) return;
            var current = radioGuard.Assignment;
            if (current != null && !RadioIssueOpen(current))
            {
                radioGuard.Cancel(current);
                RefreshProgression();
                return;
            }

            var tenant = radioGuard.Tick();
            if (tenant == null)
            {
                if (current != null && radioGuard.Assignment == null)
                {
                    RadioFeedback("Call again.");
                    RefreshProgression();
                }
                return;
            }

            // Mediation handles today's incident. Only the player changes the contract.
            RadioFeedback($"Resolved · {tenant.Shop.ShopName}");
            switch (radioIssue)
            {
                case RadioIssue.Strike:
                    strikingTenants.Remove(tenant);
                    ReopenAfterStrike(tenant, renegotiate: false);
                    RefreshAfterStrike();
                    break;
                case RadioIssue.Payment:
                    tenant.ApproveFullPayment();
                    nextAutomaticCollection = Time.time;
                    RefreshProgression();
                    break;
                case RadioIssue.Theft:
                    ClearSecurityReport(tenant, byGuard: true);
                    break;
            }
        }
    }
}

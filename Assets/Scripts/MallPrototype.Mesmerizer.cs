using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const float MesmerizerRange = 18f;
        internal const int BetaWaveRadius = 13;
        private GameObject mesmerizer;
        private Transform emitter;
        private LineRenderer pulse;
        private Vector3 pulseEnd;
        private float pulseVisibleUntil;
        private float nextPulse;
        private const float PulseRecharge = 5f;
        private float rechargeDuration = PulseRecharge;
        private string pulseResult;
        private string rayAction;
        private LineRenderer[] chargeCells;
        private int shownCells = -1;

        internal bool MesmerizerEquipped => mesmerizer != null && mesmerizer.activeSelf;
        internal bool ToolTargetInSight => MesmerizerEquipped && rayAction != null && Time.time >= nextPulse;
        internal string MesmerizerStatus => Time.time < nextPulse ?
            Time.time < nextPulse - rechargeDuration + 1.35f ? pulseResult : $"Charging · {Mathf.CeilToInt(nextPulse - Time.time)} s" :
            rayAction != null ? (TargetTenant != null || WaitingForPayout ? "G · " : "Click · ") + rayAction :
            BetaWaveUnlocked ? $"G · Beta Wave   /   {BetaWaveRadius} m" : "Click or G · Fire";

        private void ShowCharge()
        {
            float fraction = Mathf.Clamp01(1f - (nextPulse - Time.time) / rechargeDuration);
            int level = Mathf.FloorToInt(fraction * chargeCells.Length);
            if (level == shownCells) return;
            shownCells = level;
            for (int i = 0; i < chargeCells.Length; i++)
            {
                var color = i >= level ? new Color(0.23f, 0.28f, 0.34f) :
                    level == chargeCells.Length ? new Color(0.4f, 1f, 0.86f) : new Color(1f, 0.66f, 0.2f);
                chargeCells[i].startColor = chargeCells[i].endColor = color;
            }
        }

        private void Recharge(string message, float duration = PulseRecharge)
        {
            pulseResult = message;
            if (WornCharm == PocketPal.Byte) duration *= .75f;
            if (ActiveLunch == Lunch.Gelato) duration *= .5f;
            rechargeDuration = duration;
            nextPulse = Time.time + duration;
            ShowCharge();
        }

        internal void SetMesmerizerEquipped(bool equipped)
        {
            if (equipped && !progression.MesmerizerBuilt)
                return;
            if (equipped)
            {
                HolsterOtherPrototypes(PrototypeRecipe.Mesmerizer);
                if (mesmerizer == null)
                    BuildMesmerizer();
            }
            else
            {
                rayAction = null;
                pulseVisibleUntil = 0f;
                if (mesmerizer == null)
                    return;
                pulse.enabled = false;
            }
            mesmerizer.SetActive(equipped);
            if (equipped) ShowCharge();
        }

        private void UpdateMesmerizer()
        {
            rayAction = FindRayTarget(out _, out _) switch
            {
                MallEnemy => "Steal shield",
                MallDemoRobot => "Repair robot",
                MallCustomer => "Spend budget",
                MallTenant t when t.Shop == null => "50% offer",
                MallTenant t when t.HasPaymentDispute => "Collect in full",
                MallTenant => "Resolve dispute",
                _ => null
            };
            ShowCharge();
            if (Input.GetKeyDown(KeyCode.G) || BetaWaveUnlocked && Input.GetKeyDown(KeyCode.H))
                TryRecalibratingPulse();
            pulse.enabled = Time.time < pulseVisibleUntil;
            if (pulse.enabled)
            {
                pulse.SetPosition(0, emitter.position);
                pulse.SetPosition(1, pulseEnd);
            }
        }

        // A shot resolves once, including all its payments. Only the radial reveal is delayed,
        // so a save, a weapon swap or a pooled visitor cannot undo or inherit part of a hit.
        private readonly System.Collections.Generic.HashSet<Component> waveHits = new();
        private MallBetaWave betaWaveFx;
        private bool resolvingWave;

        internal bool TryRecalibratingPulse()
        {
            if (IsPaused || !MesmerizerEquipped || Time.time < nextPulse)
                return false;

            var target = FindRayTarget(out pulseEnd, out bool hitSurface);
            pulseVisibleUntil = Time.time + .22f;
            if (!BetaWaveUnlocked)
            {
                if (!ApplyRay(target, 0, out var message)) return false;
                Recharge(message);
                return true;
            }
            if (!hitSurface) return false;

            betaWaveFx ??= MallBetaWave.Build(art);
            betaWaveFx.Emit(pulseEnd);
            waveHits.Clear();
            int count = 0;
            string first = null;
            resolvingWave = true;
            try
            {
                Affect(target, 0);
                // People, offer triggers and robot terminals use the interaction layer.
                // Deduplicate components rather than colliders (including roaming robot proxies).
                foreach (var part in Physics.OverlapSphere(pulseEnd, BetaWaveRadius, 1 << 2, QueryTriggerInteraction.Collide))
                {
                    var other = RayTarget(part);
                    if (other == null || waveHits.Contains(other)) continue;
                    float distance = Vector3.Distance(part.ClosestPoint(pulseEnd), pulseEnd);
                    if (distance <= BetaWaveRadius) Affect(other, distance);
                }
            }
            finally
            {
                resolvingWave = false;
                waveHits.Clear();
            }
            if (count == 0) return false;
            Recharge(count == 1 ? first : $"Beta Wave · {count} hits");
            SavePlanningCheckpoint();
            return true;

            void Affect(Component victim, float distance)
            {
                if (victim == null || !waveHits.Add(victim) ||
                    !ApplyRay(victim, MallBetaWave.Arrival(distance), out var result)) return;
                first ??= result;
                count++;
            }
        }

        private bool ApplyRay(Component target, float delay, out string result)
        {
            result = null;
            switch (target)
            {
                case MallEnemy seller when StealWarranty(seller):
                    result = "Shield stolen";
                    break;
                case MallDemoRobot robot when ResolveRoboticsFault(robot, true):
                    result = "Robot repaired";
                    return true;
                case MallTenant owner when ResolveRayDeal(owner, out result):
                    break;
                case MallCustomer visitor when visitor.SpendAt(ClosestRayShop(visitor)):
                    result = $"Shopping · {Money(visitor.BudgetLeftCents)}";
                    break;
                default:
                    return false;
            }
            if (target.gameObject.activeInHierarchy)
                MallRayImpact.Show(target, player.View.transform, art, delay);
            return true;
        }

        private Component FindRayTarget(out Vector3 contact, out bool hitSurface)
        {
            var look = player.View.transform;
            hitSurface = TryInteractionHit(look, out var hit, MesmerizerRange);
            contact = hitSurface ? hit.point : look.position + look.forward * MesmerizerRange;
            return hitSurface ? RayTarget(hit.collider) : null;
        }

        private Component RayTarget(Collider part)
        {
            if (ModelsFighting && part.GetComponentInParent<MallEnemy>() is { SellingWarranty: true } seller)
                return seller;
            if (DemonstratorAt(part) is { Faulted: true } demo) return demo;
            if (part.GetComponentInParent<MallTenant>() is { } owner &&
                (CanHandleOffers && !owner.RayAgreement && System.Array.IndexOf(offers, owner) >= 0 ||
                 Collecting && owner.HasPaymentDispute && !owner.PaidToday ||
                 Phase == DayPhase.Trading && strikingTenants.Contains(owner) || HasSecurityReport(owner)))
                return owner;
            return Phase == DayPhase.Trading && part.GetComponentInParent<MallCustomer>() is { CanFocusRay: true } visitor
                ? visitor : null;
        }

        private MallShop ClosestRayShop(MallCustomer visitor)
        {
            MallShop closest = null;
            float nearest = float.PositiveInfinity;
            var position = visitor.transform.position;
            foreach (var lease in leases)
            {
                var shop = lease.Shop;
                if (!shop.isActiveAndEnabled || shop.OnStrike || shop.CheckoutInterrupted) continue;
                float d = (shop.CheckoutPosition - position).sqrMagnitude;
                if (d >= nearest) continue;
                nearest = d;
                closest = shop;
            }
            return closest;
        }

        private bool ResolveRayDeal(MallTenant owner, out string result)
        {
            result = null;
            if (CanHandleOffers && System.Array.IndexOf(offers, owner) >= 0)
            {
                owner.AcceptRayTerms();
                result = "50% offer ready";
            }
            else if (Collecting && owner.HasPaymentDispute && !owner.PaidToday)
            {
                int spot = System.Array.IndexOf(settlementLine, owner);
                if (spot < 0)
                {
                    // A shop owner can be hit before reaching the visible queue.
                    int index = officeSettlementQueue.IndexOf(owner, nextSettlement);
                    if (index < 0) return false;
                    officeSettlementQueue.RemoveAt(index);
                }
                owner.ApproveFullPayment();
                result = $"Paid · {Money(owner.SettlementDueCents)}";
                CollectFromLine(owner, false, spot);
            }
            else if (Phase == DayPhase.Trading && strikingTenants.Remove(owner))
            {
                ReopenAfterStrike(owner, renegotiate: false);
                RefreshAfterStrike();
                result = "Strike resolved";
            }
            else if (ResolveSecurityReport(owner))
                result = "Report resolved";
            return result != null;
        }

        private void BuildMesmerizer()
        {
            var handle = MallArt.Group(player.View.transform, "Equipped mesmerize ray", new(.224f,-.174f,.478f), -14f);
            handle.localRotation *= Quaternion.Euler(-6f,0,-5f);
            MallDevices.Grip(handle, art);
            emitter = MallDevices.Ray(handle, art, out chargeCells);
            pulse = MallDevices.LightBar(handle, art, Vector3.zero, Vector3.zero, .017f, MallDevices.Aqua);
            pulse.useWorldSpace = true;
            pulse.enabled = false;
            mesmerizer = handle.gameObject;
        }
    }
}

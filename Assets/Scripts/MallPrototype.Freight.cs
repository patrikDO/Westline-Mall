using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int FreightBlocks = 6, GoldFreightBlocks = 10;
        internal const int FreightRange = 36;
        private const float FreightRecharge = 5f;
        private const int FreightSolid = 1 | (1 << MallGrappleAnchor.CeilingLayer);
        private FreightRig freight;
        private MallEnemy freightLock;
        private Vector3 freightSpot;
        private float freightReady, freightAt, freightNoticeUntil;
        private string freightNotice;

        internal bool SpecialDelivery => progression.TeleporterBuilt && ModelWins >= FreightBlocks;
        internal bool GoldFreight => SpecialDelivery && ModelWins >= GoldFreightBlocks;
        internal int FreightRadius => GoldFreight ? 7 : 5;
        internal int FreightDamage => GoldFreight ? 220 : 155;
        internal string FreightName => GoldFreight ? "Gold Delivery" : "Special Delivery";
        internal float FreightCooldown => TimeLeft(freightReady);
        internal bool FreightFalling => freightAt > 0;
        private const float FreightFlight = .62f;
        private bool FreightCombat => Phase == DayPhase.Trading || NightActive && !TillActive && !Invaded;
        internal bool FreightLocked => freightLock != null && EquippedGadget == PrototypeRecipe.Teleporter;
        private string FreightHint => !SpecialDelivery ? null :
            FreightFalling ? "Incoming!" : Time.time < freightNoticeUntil ? freightNotice :
            FreightLocked ? "Right click   ·   Drop crate" :
            FreightCooldown > 0 ? $"Crate   ·   {FreightCooldown:0.0}s" : null;

        // Choose one visible enemy close to the sight line. Clicking in empty
        // space keeps the normal punch. No collider or marker goes on visitors.
        private MallEnemy FreightTarget()
        {
            if (!SpecialDelivery || EquippedGadget != PrototypeRecipe.Teleporter || !FreightCombat ||
                IsPaused || FreightFalling || FreightCooldown > 0 || TargetTenant != null) return null;
            var eye = player.View.transform;
            var origin = eye.position;
            var forward = eye.forward;
            MallEnemy best = null;
            float score = float.PositiveInfinity;
            foreach (var enemy in hostiles) Consider(enemy);
            Consider(ThiefBody);
            return best;

            void Consider(MallEnemy enemy)
            {
                if (enemy == null || !enemy.Dangerous || enemy.GetComponent<MallPersonVisual>().Down) return;
                Vector3 chest = WirePoint(enemy);
                Vector3 delta = chest - origin;
                float depth = Vector3.Dot(delta,forward);
                if (depth <= 0 || delta.sqrMagnitude > FreightRange*FreightRange) return;
                Vector3 miss = delta - forward * depth;
                float allowance = Mathf.Min(1.65f, .42f + .052f * depth);
                miss.y *= .65f;
                float error = miss.sqrMagnitude / (allowance * allowance);
                float rank = error + .012f * depth;
                if (error > 1 || rank >= score ||
                    Physics.Linecast(origin,chest,FreightSolid,QueryTriggerInteraction.Ignore)) return;
                best = enemy;
                score = rank;
            }
        }

        private bool TryFreight()
        {
            var target = FreightTarget();
            if (target == null) return false;
            // A parcel lands where it was ordered. A sprinting enemy can escape.
            freightLock = null;
            freightSpot = target.transform.position;
            freightAt = Time.time + FreightFlight;
            freightReady = Time.time + FreightRecharge;
            return true;
        }

        private void UpdateFreight()
        {
            bool held = SpecialDelivery && EquippedGadget == PrototypeRecipe.Teleporter;
            if (!held && freight == null && !FreightFalling) return;
            freight ??= new FreightRig(transform,art);
            if (FreightFalling && !FreightCombat) freightAt = 0;
            if (FreightFalling && Time.time >= freightAt)
            {
                freightAt = 0;
                ImpactFreight();
                freight.Burst(freightSpot,FreightRadius,GoldFreight);
            }
            freightLock = held ? FreightTarget() : null;
            if (held) freight.Remote(remote.transform,GoldFreight,1 - FreightCooldown/FreightRecharge,FreightLocked);
            if (FreightFalling || FreightLocked)
            {
                Vector3 destination = FreightFalling ? freightSpot : freightLock.transform.position;
                freight.Face(destination - PlayerPosition);
                freight.Show(destination,
                    FreightRadius,GoldFreight,FreightFalling ? Mathf.Clamp01(1 - TimeLeft(freightAt)/FreightFlight) : -1);
            }
            else freight.Hide();
            freight.AnimateBurst();
        }

        private void ImpactFreight()
        {
            int hits = 0;
            bool counter = false;
            // Apply an existing warranty before taking out its seller, regardless
            // of spawn order. The explosion is at the mark, even after a tool swap.
            MallEnemy seller = null;
            foreach (var enemy in hostiles)
                if (enemy != null && enemy.SellingWarranty) { seller = enemy; break; }
            for (int i=hostiles.Count-1; i>=0; i--)
                if (hostiles[i] != seller) Hit(hostiles[i]);
            Hit(seller);
            if (ThiefBody != null && !hostiles.Contains(ThiefBody)) Hit(ThiefBody);
            if (hits > 0) contactTime = Time.time;
            freightNoticeUntil = Time.time + 1.05f;
            freightNotice = counter ? "Slam stopped!" : hits == 0 ? "Missed delivery" :
                hits == 1 ? "Delivered!" : $"Delivered   ·   {hits} hits";

            void Hit(MallEnemy enemy)
            {
                if (enemy == null || !enemy.Dangerous || enemy.GetComponent<MallPersonVisual>().Down) return;
                var delta = Vector3.ProjectOnPlane(enemy.transform.position-freightSpot,Vector3.up);
                if (delta.sqrMagnitude > FreightRadius * FreightRadius ||
                    Physics.Linecast(freightSpot+Vector3.up, WirePoint(enemy),FreightSolid,QueryTriggerInteraction.Ignore)) return;
                counter |= enemy.InterruptSlam(enemy.transform.position);
                if (HitEnemy(enemy,FreightDamage,delta.normalized * 8f + Vector3.up * 6f,true)) hits++;
            }
        }

        private void SaveFreight(MallCheckpoint save)
        {
            if (!SpecialDelivery) return;
            save.FreightCooldown = Mathf.Min(FreightRecharge,FreightCooldown);
            if (!FreightFalling || !FreightCombat) return;
            // The pause input can arrive on the landing frame before combat ticks.
            // Preserve a pending impact and derive both timers from the same instant.
            save.FreightLeft = Mathf.Clamp(freightAt - Time.time,.001f,FreightFlight);
            save.FreightCooldown = Mathf.Min(FreightRecharge,FreightRecharge - FreightFlight + save.FreightLeft);
            save.FreightSpot = freightSpot;
        }

        private void RestoreFreight(MallCheckpoint save)
        {
            if (!SpecialDelivery) return;
            freightReady = Time.time + save.FreightCooldown;
            if (save.FreightLeft <= 0 || !FreightCombat) return;
            freightSpot = save.FreightSpot;
            freightAt = Time.time + save.FreightLeft;
        }

        private static bool ValidFreight(MallCheckpoint save)
        {
            if (save.FreightCooldown == 0 && save.FreightLeft == 0) return true;
            if (save.Version < 38 || !save.Progression.TeleporterBuilt ||
                save.ProtectedBlocks is not { Length: >= FreightBlocks } ||
                !ValidTimer(save.FreightCooldown) || save.FreightCooldown > FreightRecharge) return false;
            if (save.FreightLeft == 0) return true;
            return ValidTimer(save.FreightLeft) && save.FreightLeft <= FreightFlight &&
                Mathf.Abs(save.FreightCooldown - save.FreightLeft - (FreightRecharge - FreightFlight)) < .02f &&
                save.FreightSpot.sqrMagnitude < 1e8f &&
                (save.Live?.Phase == MallCheckpoint.LivePhase.Trading || save.NightTime > 0);
        }
    }
}

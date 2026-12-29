using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int BumperBlocks = 5, GoldBumperBlocks = 7;
        internal bool TurboBumper => progression.ScooterBuilt && ModelWins >= BumperBlocks;
        internal bool GoldBumper => TurboBumper && ModelWins >= GoldBumperBlocks;
        internal float BumperCharge { get; private set; }
        private int BumperDistance => GoldBumper ? 16 : 24;
        private float BumperRadius => GoldBumper ? 4.5f : 3f;
        private Color BumperColor => GoldBumper ? MallDevices.Amber : MallDevices.Aqua;
        private float ramAt = -10f;
        private int ramHits;
        private bool refunded;
        private Transform bumper, ramBurst;
        private LineRenderer ramRing;
        private readonly LineRenderer[] ramCells = new LineRenderer[12];
        private readonly LineRenderer[] ramArcs = new LineRenderer[8];

        private string ScooterHint => !ScooterEquipped ? player.CanMountScooter ? "Hold click to ride" : "Land to ride" :
            !TurboBumper ? "Hold click · Space to hop off" :
            Time.time - ramAt < .75f && refunded ? "Cashback   ·   50% refill" :
            Time.time - ramAt < .75f ? ramHits >= 2 ? $"Hit ×{ramHits}   ·   Fists ready!" : "Bumper hit!" :
            BumperCharge >= 1 ? player.ScooterThrottle >= .59f ? "Ram an enemy!" : "Hold click to ram" :
            $"Ride {Mathf.CeilToInt((1f - BumperCharge) * BumperDistance)} m to charge";

        // The controller reports only powered movement after collision. Warps, braking,
        // coasting and wheelspin against a wall don't provide distance or attacks.
        private void RideBumper(Vector3 from, Vector3 to, float seconds)
        {
            if (!TurboBumper || IsPaused || !ScooterEquipped || seconds <= 0) return;
            var travel = Vector3.ProjectOnPlane(to - from, Vector3.up);
            float distance = travel.magnitude;
            if (distance < .0001f) return;
            // Keep charge gained after impact, even when multiple steps share a frame.
            float needed = (1f - BumperCharge) * BumperDistance;
            BumperCharge = distance >= needed ? 1f : BumperCharge + distance / BumperDistance;
            if (BumperCharge < 1 || distance < seconds * 20f) return;

            // Sweep only the charged part of the move. Pick the first contact along
            // the lane, independent of frame rate or the order enemies were spawned.
            var direction = travel / distance;
            var start = from + Vector3.up * .94f;
            float first = float.PositiveInfinity;
            bool found = false;
            Vector3 contact = default;
            foreach (var e in hostiles) Test(e);
            Test(ThiefBody);
            if (!found) return;
            int hits = 0;
            bool knockout = false;
            foreach (var e in hostiles) Strike(e);
            if (ThiefBody != null && !hostiles.Contains(ThiefBody)) Strike(ThiefBody);
            if (hits == 0) return;
            refunded = Cashback && knockout;
            BumperCharge = refunded ? .5f : 0;
            ramHits = hits;
            ramAt = contactTime = Time.time;
            if (hits >= 2) nextBlast = Time.time;
            BurstBumper(contact, direction);

            void Test(MallEnemy e)
            {
                if (e == null || !e.Dangerous) return;
                Vector3 point = e.transform.position + Vector3.up * .94f;
                float along = Vector3.Dot(point - start, direction);
                if (along < needed || along > distance + 1.65f || along >= first) return;
                Vector3 near = start + direction * Mathf.Min(along, distance);
                if ((point - near).sqrMagnitude > 1.65f * 1.65f ||
                    Physics.Linecast(near, point, 1, QueryTriggerInteraction.Ignore) ||
                    e.GetComponent<MallPersonVisual>().Down) return;
                first = along;
                contact = point;
                found = true;
            }

            void Strike(MallEnemy e)
            {
                if (e == null || !e.Dangerous) return;
                var point = e.transform.position + Vector3.up * .94f;
                var offset = point - contact;
                if (offset.sqrMagnitude > BumperRadius * BumperRadius ||
                    Physics.Linecast(contact, point, 1, QueryTriggerInteraction.Ignore)) return;
                var force = direction * 10f + offset.normalized * 3f + Vector3.up * 5.6f;
                if (!HitEnemy(e, GoldBumper ? 135 : 90, force, true)) return;
                knockout |= e.Out;
                hits++;
            }
        }

        private void SyncBumper()
        {
            if (!TurboBumper) return;
            if (bumper == null)
            {
                bumper = Group(scooter.transform, "Turbo bumper", new(0, 1.31f, .72f));
                for (int side = 0; side < 2; side++)
                {
                    int sign = side == 0 ? -1 : 1;
                    var wing = Group(bumper, "Bumper capacitor", new(sign * .246f, .083f, .035f));
                    wing.localRotation = Quaternion.Euler(15, sign * -13, sign * 8);
                    art.Beveled(wing, "Bash guard", Vector3.zero, new(.217f,.065f,.066f), art.Navy);
                    art.Beveled(wing, "Copper rail", new(0,.027f,-.028f), new(.198f,.012f,.016f), art.Bronze);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = sign * (.032f * i - .08f);
                        ramCells[side*6 + i] = MallDevices.LightBar(wing, art,
                            new(x - sign * .005f,-.014f,-.036f), new(x + sign * .005f,.012f,-.036f), .017f, BumperColor);
                    }
                    var brace = Group(bumper, "Guard strut", new(sign * .344f, .032f, .028f));
                    art.Beveled(brace, "Upright", Vector3.zero, new(.024f,.102f,.037f), art.Bronze);
                    art.Beveled(brace, "Knuckle", new(0,-.034f,-.026f), new(.038f,.047f,.065f), art.Ink);
                }
            }
            var lit = Mathf.FloorToInt(6 * BumperCharge);
            var flash = Time.time - ramAt;
            var pulse = .5f + .5f * Mathf.Sin(Time.time * 11f);
            for (int i = 0; i < ramCells.Length; i++)
            {
                var cell = ramCells[i];
                Color color = flash < .27f && flash * 23f <= i % 6 + 1 ? Color.white :
                    i % 6 >= lit ? new Color(.23f,.31f,.37f) :
                    lit == 6 ? Color.Lerp(BumperColor, Color.white, pulse * .48f) : BumperColor;
                cell.startColor = cell.endColor = color;
            }
        }

        private void BurstBumper(Vector3 point, Vector3 direction)
        {
            if (ramBurst == null)
            {
                ramBurst = Group(transform, "Bumper discharge", Vector3.zero);
                ramRing = MallDevices.LightRing(ramBurst, art, 1, .11f, BumperColor);
                for (int i = 0; i < ramArcs.Length; i++)
                {
                    var arc = ramArcs[i] = MallDevices.LightBar(ramBurst, art, Vector3.zero, Vector3.zero, .045f, Color.white);
                    arc.positionCount = 5;
                }
            }
            ramBurst.SetPositionAndRotation(point, Quaternion.LookRotation(direction));
            ramBurst.gameObject.SetActive(true);
            AnimateBumper();
        }

        private void AnimateBumper()
        {
            if (ramBurst == null || !ramBurst.gameObject.activeSelf) return;
            float t = (Time.time - ramAt) / .42f;
            if (t >= 1) { ramBurst.gameObject.SetActive(false); return; }
            float radius = .25f + (BumperRadius - .25f) * t * (2 - t);
            ramRing.transform.localScale = new(radius, 1, radius);
            ramRing.transform.localPosition = Vector3.down * (.3f + .53f * t);
            ramRing.widthMultiplier = .14f * (1 - t);
            ramRing.startColor = ramRing.endColor = BumperColor;
            for (int i = 0; i < ramArcs.Length; i++)
            {
                var arc = ramArcs[i];
                var dir = Quaternion.Euler(0, 45 * i, 0) * Vector3.forward;
                arc.widthMultiplier = .065f * (1 - t);
                arc.endColor = BumperColor;
                for (int j = 0; j < 5; j++)
                {
                    float height = .13f * ((i + j) % 3) + (j % 2) * .21f + t * (1 - t) * (i % 3);
                    arc.SetPosition(j, dir * radius * (.19f + .21f * j) + Vector3.up * height);
                }
            }
        }
    }
}

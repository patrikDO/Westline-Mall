using UnityEngine;
using UnityEngine.AI;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const float SafeLifetime = 60f, SafeCycle = 3f, SafeRadius = 3.75f;
        private float safeEnds, safePing, safeBrokeAt = -10;
        private Transform safeRoot, strongbox, safeDial, safeCoins;
        private LineRenderer safeRim, safeClock;
        private Renderer safeLamp;
        private bool jackpotBurst;
        internal bool Rebound { get; private set; }
        internal bool SafeActive => safeEnds > Time.time && Phase == DayPhase.Trading;
        internal Vector3 SafePoint => safeRoot.position;
        internal int SafeSeconds => Mathf.CeilToInt(Mathf.Min(SecondsRemaining, TimeLeft(safeEnds)));
        private float SafeBeat => Mathf.Repeat(SafeLifetime - TimeLeft(safeEnds), SafeCycle);
        internal bool SafeGold => SafeActive && SafeBeat >= 1.75f;
        private bool NearSafe => SafeActive && (SafePoint - PlayerPosition).sqrMagnitude < 100f;
        private int SafeJackpot => 100 + 10 * Mathf.Min(10, ModelWins);
        private string SafeCue
        {
            get
            {
                if (!SafeActive) return null;
                int left = SafeSeconds;
                if (!NearSafe)
                {
                    if (tracking == MapDestination.Security) return $"Safe in {BlockId(MapCellAt(SafePoint))}   ·   {left}s";
                    return Time.time < safePing ? $"Safe in {BlockId(MapCellAt(SafePoint))}   ·   {left}s   ·   Tab / Waypoints" : null;
                }
                if (EquippedGadget != PrototypeRecipe.JetFists) return $"Safe   ·   Equip Jet Fists   ·   {left}s";
                if (!InSafeRange()) return $"Safe   ·   Get inside the ring   ·   {left}s";
                if (SafeGold && CanRunVault) return $"GOLD   ·   Slam for ${SafeJackpot} + chase";
                return SafeGold ? $"GOLD   ·   Jet Slam for ${SafeJackpot}   ·   {left}s" :
                    $"Jet Slam   ·   $40 or wait for gold   ·   {left}s";
            }
        }

        private bool InSafeRange()
        {
            Vector3 offset = PlayerPosition - SafePoint;
            offset.y = 0;
            return offset.sqrMagnitude <= SafeRadius * SafeRadius &&
                !Physics.Linecast(PlayerPosition + Vector3.up, SafePoint + Vector3.up * .62f, 1, QueryTriggerInteraction.Ignore);
        }

        private void DropSafe(bool byGuard)
        {
            if (!JetSlamBuilt || Phase != DayPhase.Trading || SafeActive ||
                !NavMesh.SamplePosition(thief.Position, out var floor, 2, NavMesh.AllAreas)) return;
            ShowSafe(floor.position, SafeLifetime);
            theftNotice = (byGuard ? "Guard caught thief" : "Theft stopped") + "   ·   Safe in " + BlockId(MapCellAt(SafePoint));
            theftNoticeUntil = Time.time + 1.8f;
        }

        private void ShowSafe(Vector3 at, float remaining)
        {
            if (safeRoot == null) MakeSafe();
            safeEnds = Time.time + remaining;
            safePing = Time.time + 9f;
            safeRoot.position = at;
            safeRoot.gameObject.SetActive(true);
            strongbox.gameObject.SetActive(true);
            safeCoins.gameObject.SetActive(false);
            safeRim.enabled = safeClock.enabled = true;
            UpdateSafe();
        }

        // Only a landing opens it. The blast that catches a thief cannot spend the new safe.
        private bool CrackSafe()
        {
            if (!SafeActive || !InSafeRange()) return false;
            jackpotBurst = SafeGold;
            int payout = jackpotBurst ? SafeJackpot : 40;
            bool unlock = jackpotBurst && !Rebound;
            Rebound |= jackpotBurst;
            safeEnds = 0;
            CashCents += payout * 100;
            RefreshLedger();
            theftNotice = (unlock ? "Rebound unlocked" : jackpotBurst ? "Jackpot!" : "Safe opened") + $"   ·   +${payout}";
            theftNoticeUntil = Time.time + 4;
            safeBrokeAt = Time.time;
            strongbox.gameObject.SetActive(false);
            safeRim.enabled = safeClock.enabled = false;
            safeCoins.gameObject.SetActive(true);
            UpdateSafe();
            return jackpotBurst;
        }

        private void UpdateSafe()
        {
            if (safeRoot == null || !safeRoot.gameObject.activeSelf) return;
            if (Phase != DayPhase.Trading || !SafeActive && Time.time - safeBrokeAt >= .9f)
            {
                safeEnds = 0;
                safeRoot.gameObject.SetActive(false);
                return;
            }
            if (!SafeActive)
            {
                float t = (Time.time - safeBrokeAt) / .9f;
                for (int i = 0; i < safeCoins.childCount; i++)
                {
                    var coin = safeCoins.GetChild(i);
                    float y = (.65f + .28f * (i%4)) * (jackpotBurst ? 1.4f : 1);
                    var spin = Quaternion.Euler(0, i*137.5f, 0);
                    coin.localPosition = spin * new Vector3(0, .65f + 4*t*(1-t)*y, t*(1.2f + .45f*(i%3)));
                    coin.localRotation = spin * Quaternion.Euler(620*t+i*48,0,0);
                    coin.localScale = new Vector3(.23f,.028f,.23f) * Mathf.Clamp01(4*(1-t));
                }
                return;
            }
            float beat = SafeBeat;
            bool gold = SafeGold;
            Color tint = gold ? MallDevices.Amber : MallDevices.Aqua;
            strongbox.localPosition = Vector3.up * (.61f + .06f * Mathf.Sin(Time.time*4));
            var face = Vector3.ProjectOnPlane(SafePoint - PlayerPosition, Vector3.up);
            if (face.sqrMagnitude > .01f)
                strongbox.rotation = Quaternion.LookRotation(face) * Quaternion.Euler(0, 21 * Mathf.Sin(Time.time * 2), 0);
            safeDial.localRotation = Quaternion.Euler(0, 0, -beat*120);
            safeLamp.sharedMaterial = gold ? art.Mustard : art.Mint;
            safeRim.startColor = safeRim.endColor = tint;
            safeRim.widthMultiplier = gold ? .16f : .064f;
            safeClock.startColor = safeClock.endColor = gold ? MallDevices.Amber : Color.white;
            float r = gold ? .94f + .09f*Mathf.Sin(beat*14) : Mathf.Lerp(SafeRadius, .94f, beat/1.75f);
            safeClock.transform.localScale = new Vector3(r, 1, r);
        }

        private void MakeSafe()
        {
            safeRoot = Group(transform, "Safe Break", Vector3.zero);
            strongbox = Group(safeRoot, "Stolen safe", Vector3.zero);
            art.Beveled(strongbox, "Steel shell", Vector3.zero, new(1.04f,.87f,.76f), art.Navy);
            foreach (int side in new[] { -1, 1 })
            {
                Block(strongbox, "Brass strap", new(.365f*side,0,0), new(.093f,.91f,.79f), art.Mustard);
                Block(strongbox, "Hinge", new(.436f,.24f*side,-.4f), new(.14f,.16f,.074f), art.Ink);
                Block(strongbox, "Carry handle", new(.556f*side,.058f,0), new(.085f,.094f,.39f), art.Mustard);
            }
            art.Beveled(strongbox, "Armored door", new(0,0,-.403f), new(.83f,.72f,.09f), art.Teal);
            MallDevices.Dial(strongbox, new(0,0,-.463f), .55f, .03f, art.Ink);
            MallDevices.Dial(strongbox, new(0,0,-.49f), .397f, .033f, art.Mustard);
            safeDial = Group(strongbox, "Combination lock", new(0,0,-.529f));
            for (int i=0; i<3; i++)
                Block(safeDial, "Spoke", Vector3.zero, new(.051f,.61f,.04f), art.Cream)
                    .transform.localRotation = Quaternion.Euler(0,0,60*i);
            MallDevices.Dial(safeDial, new(0,0,-.03f), .16f, .056f, art.Navy);
            safeLamp = MallDevices.Dial(strongbox, new(0,.461f,0), .49f, .054f, art.Mint, 0).GetComponent<Renderer>();
            var sign = art.Lettering(strongbox, "$", new(0,0,.4f), .13f, art.Mustard.color);
            sign.transform.localRotation = Quaternion.Euler(0,180,0);
            MallOffice.Fit(sign, .49f,.61f);
            safeRim = MallDevices.LightRing(safeRoot, art, SafeRadius, .07f, MallDevices.Aqua);
            safeClock = MallDevices.LightRing(safeRoot, art, 1, .085f, MallDevices.Aqua);
            safeRim.transform.localPosition = safeClock.transform.localPosition = Vector3.up * .069f;
            safeCoins = Group(safeRoot, "Jackpot", Vector3.zero);
            for (int i=0; i<16; i++)
                Shape(PrimitiveType.Cylinder, safeCoins, "Coin", Vector3.zero, Vector3.one, i%4==0 ? art.Cream : art.Mustard);
        }
    }
}

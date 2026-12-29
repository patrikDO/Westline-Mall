using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int DuckpinBlocks = 4, GoldenDuckBlocks = 9;
        private const float BowlRange = 60f, BowlSpeed = 26f, BowlRecharge = 5f;
        private const float BowlRadius = .46f, BowlHeight = .57f;
        private readonly HashSet<MallEnemy> bowled = new();
        private DuckpinRig skater;
        private float rollReady, rollRemaining, pinNoticeUntil;
        private string pinNotice;
        private Vector3 rollAt, rollHeading;
        private bool laneVisible;
        internal int Banks { get; private set; }
        internal int Pins { get; private set; }
        internal bool Duckpin => progression.QuackPackOwned && ModelWins >= DuckpinBlocks;
        internal bool GoldenDuck => Duckpin && ModelWins >= GoldenDuckBlocks;
        internal string BowlName => GoldenDuck ? "Gold Duckpin" : "Duckpin";
        internal float BowlCooldown => TimeLeft(rollReady);
        internal bool Bowling => rollRemaining > 0;
        private bool BowlCombat => Phase == DayPhase.Trading ||
            NightActive && !SodaActive && !BlackoutActive && !TillActive && !Invaded;
        private int MaxBanks => GoldenDuck ? 3 : 2;
        private Vector3 RollStart => new(PlayerPosition.x,layout.Geometry.position.y+BowlHeight,PlayerPosition.z);
        private Vector3 LaneDirection => Vector3.ProjectOnPlane(player.transform.forward,Vector3.up).normalized;
        private string BowlHint => !Duckpin ? null :
            pinNoticeUntil > Time.time ? pinNotice :
            Bowling ? (Banks>0 ? "Bank shot" : "Rolling") + $"   ·   {Pins} KO" :
            laneVisible ? "Right click   ·   Bowl" :
            BowlCooldown > 0 && BowlCombat ? $"Duckpin   ·   {BowlCooldown:0.0}s" : null;

        private bool CanBowl()
        {
            if (!Duckpin || !BowlCombat || EquippedGadget != PrototypeRecipe.QuackPack ||
                IsPaused || Bowling || BowlCooldown > 0 || TargetTenant != null) return false;
            bool Nearby(MallEnemy enemy) => enemy != null && enemy.Dangerous &&
                (enemy.transform.position-PlayerPosition).sqrMagnitude <= BowlRange*BowlRange;
            bool target = Nearby(ThiefBody);
            if (!target)
                foreach (var e in hostiles)
                    if (Nearby(e)) { target = true; break; }
            return target && !Physics.CheckSphere(RollStart,BowlRadius,1,QueryTriggerInteraction.Ignore);
        }

        private bool TryBowl()
        {
            if (!CanBowl()) return false;
            rollAt = RollStart;
            rollHeading = LaneDirection;
            rollRemaining = BowlRange;
            Banks = Pins = 0;
            bowled.Clear();
            laneVisible = false;
            rollReady = Time.time + BowlRecharge;
            pinNoticeUntil = 0;
            squeakedAt = Time.time;
            return true;
        }

        // The aiming line and moving duck use the same swept sphere. Re-evaluate
        // during flight because construction can change an aisle while it rolls.
        private static float LaneSegment(Vector3 from,Vector3 direction,float distance,out Vector3 reflection)
        {
            reflection = default;
            if (!Physics.SphereCast(from,BowlRadius,direction,out var hit,distance,1,
                    QueryTriggerInteraction.Ignore)) return distance;
            var normal = Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized;
            if (normal.sqrMagnitude > .9f && Vector3.Dot(direction,normal) < -.015f)
                reflection = Vector3.Reflect(direction,normal).normalized;
            return Mathf.Max(0,hit.distance-.012f);
        }

        private void GuideBowl()
        {
            Vector3 from = RollStart, direction = LaneDirection;
            float available = BowlRange;
            for (int i=0; i<=MaxBanks; i++)
            {
                float length = LaneSegment(from,direction,available,out var reflected);
                var to = from + direction*length;
                skater.Guide(i,from,to,GoldenDuck);
                if (reflected == Vector3.zero || length < .01f) break;
                from = to;
                direction = reflected;
                available -= length;
            }
        }

        private void UpdateDuckpin()
        {
            if (!Duckpin) return;
            bool held = EquippedGadget == PrototypeRecipe.QuackPack;
            if (!held && !Bowling && skater == null) return;
            skater ??= new DuckpinRig(transform,art,CrownedDuck);
            laneVisible = held && CanBowl();
            if (laneVisible) GuideBowl();
            skater.EndGuide();
            if (held) skater.Charge(duckHand,pocketDuck,1-BowlCooldown/BowlRecharge,GoldenDuck,laneVisible);
            if (!BowlCombat) FinishBowl();
            if (Bowling) AdvanceBowl(Time.deltaTime * BowlSpeed);
            skater.Tick(Bowling,rollAt,rollHeading,BowlRange-rollRemaining,Banks,GoldenDuck);
        }

        private void AdvanceBowl(float travel)
        {
            float left = Mathf.Min(travel,rollRemaining);
            while (Bowling && left > 0)
            {
                float distance = LaneSegment(rollAt,rollHeading,left,out var reflected);
                var end = rollAt + rollHeading * distance;
                HitLane(rollAt,end,distance);
                rollAt = end;
                rollRemaining -= distance;
                left -= distance;
                if (rollRemaining <= .001f || left > 0 && (Banks >= MaxBanks || reflected == Vector3.zero))
                {
                    FinishBowl();
                    break;
                }
                if (left <= 0) break;
                rollHeading = reflected;
                Banks++;
                bowled.Clear();
                skater.Pop(rollAt,GoldenDuck,false);
            }
        }

        private void HitLane(Vector3 start,Vector3 end,float length)
        {
            float width = GoldenDuck ? 1.55f : 1.27f;
            int damage = (GoldenDuck ? 140 : 95) + (Banks > 0 ? 75 : 0);
            for (int i=hostiles.Count-1; i>=0; i--) Strike(hostiles[i]);
            if (ThiefBody != null && !hostiles.Contains(ThiefBody)) Strike(ThiefBody);

            void Strike(MallEnemy e)
            {
                if (e == null || !e.Dangerous || bowled.Contains(e)) return;
                var center = e.transform.position;
                center.y = start.y;
                float along = Vector3.Dot(center-start,rollHeading);
                if (along < 0) return;
                var closest = along >= length ? end : start + rollHeading * along;
                if ((center-closest).sqrMagnitude > width*width ||
                    Physics.Linecast(closest,center,1,QueryTriggerInteraction.Ignore) ||
                    e.GetComponent<MallPersonVisual>().Down) return;
                bool stop = e.InterruptSlam(e.transform.position);
                var impulse = rollHeading*11f + (center-closest)*3f + Vector3.up*6f;
                if (!HitEnemy(e,damage,impulse,e.Health<=damage)) return;
                bowled.Add(e);
                contactTime = Time.time;
                skater.Pop(center,GoldenDuck,true);
                if (e.Out) Pins++;
                if (Pins == 3 && e.Out)
                {
                    rollReady = nextQuack = nextBlast = Time.time;
                    pinNotice = "STRIKE!   ·   Refilled";
                    pinNoticeUntil = Time.time + 2f;
                }
                else if (Pins < 3)
                {
                    pinNotice = stop ? "Slam stopped!" : e.Out ? $"{Pins} / 3   ·   Knockouts" :
                        Banks > 0 ? "Bank shot!" : "Hit!";
                    pinNoticeUntil = Time.time + 1.15f;
                }
            }
        }

        private void FinishBowl()
        {
            rollRemaining = 0;
            bowled.Clear();
        }

        private void SaveBowl(MallCheckpoint save)
        {
            if (!Duckpin) return;
            save.BowlCooldown = Mathf.Min(BowlRecharge,BowlCooldown);
            if (!Bowling || !BowlCombat || NightActive && TimeLeft(nightEndsAt) == 0) return;
            save.BowlPosition = rollAt;
            save.BowlDirection = rollHeading;
            save.BowlLeft = rollRemaining;
            save.Banks = Banks;
            save.Pins = Pins;
            save.BowledVault = save.VaultHealth>0 && VaultActive && bowled.Contains(vault);
        }

        private void RestoreBowl(MallCheckpoint save)
        {
            if (!Duckpin || save.BowlLeft <= 0 || !BowlCombat) bowled.Clear();
            if (!Duckpin) return;
            rollReady = Time.time + save.BowlCooldown;
            if (save.BowlLeft <= 0 || !BowlCombat) return;
            rollAt = save.BowlPosition;
            rollHeading = save.BowlDirection.normalized;
            rollRemaining = save.BowlLeft;
            Banks = save.Banks;
            Pins = save.Pins;
            if (VaultActive && save.BowledVault) bowled.Add(vault);
        }

        private static bool ValidBowl(MallCheckpoint save)
        {
            if (save.BowlLeft == 0 && (save.Pins!=0 || save.Banks!=0 || save.BowledVault)) return false;
            if (save.BowlCooldown == 0 && save.BowlLeft == 0) return true;
            if (save.Version<38 || !save.Progression.QuackPackOwned ||
                save.ProtectedBlocks is not { Length: >= DuckpinBlocks } ||
                !ValidTimer(save.BowlCooldown) || save.BowlCooldown > BowlRecharge) return false;
            if (save.BowlLeft==0) return true;
            return save.BowlLeft is >0 and <=BowlRange && save.BowlPosition.sqrMagnitude < 1e8f &&
                save.BowlDirection.y == 0 && Mathf.Abs(save.BowlDirection.sqrMagnitude-1)<.001f &&
                save.Pins is >=0 and <=64 && save.Banks>=0 &&
                save.Banks <= (save.ProtectedBlocks.Length>=GoldenDuckBlocks ? 3 : 2) &&
                (!save.BowledVault || save.VaultHealth > 0) &&
                (save.Live?.Phase == MallCheckpoint.LivePhase.Trading || save.NightTime > 0);
        }
    }
}
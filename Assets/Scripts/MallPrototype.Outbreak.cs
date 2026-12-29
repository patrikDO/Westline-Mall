using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int VialGoal = 8;
        internal bool RushOutbreak => CleanBlocks >= 3;
        internal int OutbreakSeconds => RushOutbreak ? 32 : 45;
        internal int VialLife => RushOutbreak ? 6 : 8;
        private readonly HashSet<Vector2Int> cleanBlocks = new();
        private readonly List<LooseVial> drops = new(VialGoal);
        private OutbreakRig labRig;
        private Vector2Int outbreakBlock;
        private float outbreakEnds, nextPair, vialNoteUntil;
        private string vialNote;
        private int secured, pairs, lastCleanup;
        private bool outbreakDefeat, spoiled;

        internal bool OutbreakTracked { get; private set; }
        internal bool OutbreakLive => OutbreakTracked && pairs > 0;
        internal bool FightingOnFloor => ModelsFighting || OutbreakLive;
        internal bool OutbreakWon => lastCleanup == Day;
        internal int CleanBlocks => cleanBlocks.Count;
        internal bool ShockDose => CleanBlocks > 0 && progression.StimOwned;
        internal bool GoldDose => ShockDose && CleanBlocks >= 3;
        internal int DoseRange => GoldDose ? 11 : 8;
        internal int DoseDamage => GoldDose ? 170 : 115;
        internal int OutbreakTime => Mathf.CeilToInt(TimeLeft(outbreakEnds));
        internal int Secured => secured;
        internal IReadOnlyList<LooseVial> Vials => drops;
        internal readonly struct LooseVial
        {
            internal readonly Vector3 Point;
            private readonly float expires;
            internal float Left => TimeLeft(expires);
            internal LooseVial(Vector3 spot,float life) { Point=spot; expires=Time.time+life; }
        }
        internal bool LabOpen => leases.Exists(t => t.Shop.Kind == ShopKind.Pharmacy && !t.Shop.OnStrike);
        internal bool OutbreakUnlocked => progression.PharmacyLevel >= 3 && ModelWins >= 2;
        internal bool CanTrackOutbreak => OutbreakUnlocked && Phase == DayPhase.Trading && !OutbreakWon &&
            !ModelsTracked && !OutbreakTracked && !ServiceActive && LabOpen && TimeLeft(phaseEndsAt) >= OutbreakSeconds;
        internal Vector2Int OutbreakBlock
        {
            get
            {
                if (OutbreakTracked || modelSites.Count == 0) return outbreakBlock;
                var here = MapCellAt(PlayerPosition);
                if (modelSites.Contains(here) && !cleanBlocks.Contains(here)) return here;
                int start = Day % modelSites.Count;
                for (int i=0; i<modelSites.Count; i++)
                {
                    var cell = modelSites[(start+i)%modelSites.Count];
                    if (!cleanBlocks.Contains(cell)) return cell;
                }
                return modelSites.Contains(here) ? here : modelSites[start];
            }
        }
        internal bool FreshLab => !cleanBlocks.Contains(OutbreakBlock);
        internal int CleanupPay => (FreshLab ? 225 : 125) + (RushOutbreak ? 100 : 0);
        internal Vector3 LabCenter => layout.Geometry.TransformPoint(
            new Vector3(outbreakBlock.x,0,outbreakBlock.y)*MallLayout.SectionSize);
        internal string OutbreakCue => !OutbreakLive ? "Reach the center crossing" :
            Time.time < vialNoteUntil ? vialNote : drops.Count > 0 ? "Run over the vials!" :
            "Knock out the mutants";

        internal bool TrackOutbreak()
        {
            if (!CanTrackOutbreak) return false;
            outbreakBlock = OutbreakBlock;
            OutbreakTracked = true;
            MapVisible = true;
            modelNoticeUntil = 0;
            CloseTablet();
            return true;
        }

        internal void StopOutbreak(string reason = null)
        {
            if (!OutbreakTracked) return;
            for (int i=hostiles.Count-1; i>=0; i--)
            {
                var enemy = hostiles[i];
                if (enemy == null || !enemy.Carrier) continue;
                enemy.Retire();
                hostiles.RemoveAt(i);
            }
            drops.Clear();
            labRig?.Hide();
            OutbreakTracked = spoiled = outbreakDefeat = false;
            pairs = secured = 0;
            outbreakEnds = vialNoteUntil = nextPair = 0;
            if (reason != null) AnnounceModels("Outbreak", reason);
        }

        private void FinishOutbreak()
        {
            int prize = CleanupPay + (spoiled ? 0 : 75);
            bool fresh = cleanBlocks.Add(outbreakBlock);
            lastCleanup = Day;
            CashCents += prize * 100;
            string result = spoiled ? "Block clear!" : "Perfect cleanup!";
            if (fresh && CleanBlocks is 1 or 3)
                result = CleanBlocks == 3 ? "Gold Shock Dose" : "Shock Dose unlocked";
            StopOutbreak();
            string detail = !progression.StimOwned ? "Get a Pulse stim" :
                fresh && CleanBlocks == 3 ? "Rush unlocked" :
                fresh && CleanBlocks == 1 ? "Pulse stim upgraded" : $"{CleanBlocks} blocks cleared";
            AnnounceModels(result, $"+${prize}   ·   " + detail,7);
            RefreshLedger();
        }

        internal bool OutbreakWaypoint(out Vector3 point, out string label)
        {
            point = LabCenter;
            label = "Outbreak   ·   " + BlockId(outbreakBlock);
            float best = float.MaxValue;
            foreach (var vial in drops)
            {
                float d = (vial.Point-PlayerPosition).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                point = vial.Point;
                label = $"Vial   ·   {Mathf.CeilToInt(vial.Left)}s";
            }
            if (drops.Count > 0) return true;
            foreach (var enemy in hostiles)
            {
                if (enemy == null || !enemy.Carrier || !enemy.Dangerous) continue;
                float d = (enemy.transform.position-PlayerPosition).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                point = enemy.transform.position;
                label = "Mutant";
            }
            return true;
        }

        private bool SpawnCarrier(Vector3 point,bool fast,int hp=0,float delay=0,bool bowledOver=false)
        {
            var e = MallEnemy.Spawn(layout, art, point, HostileKind.Mutant, hp, 60f, runner:fast);
            if (e == null) return false;
            e.JoinOutbreak(this,art);
            e.AttackDelay = delay;
            if (bowledOver) bowled.Add(e);
            hostiles.Add(e);
            return true;
        }

        private Vector3 EntryPoint(int wave,int side)
        {
            float yaw = 90 * ((Day+wave+side*2)%4);
            return LabCenter + Quaternion.Euler(0,yaw,0) * new Vector3(3.6f,0,14f);
        }

        // Each pair always accounts for two objects, carried, loose or collected.
        private void ReleasePair()
        {
            for (int i=0; i<2; i++)
            {
                var at = EntryPoint(pairs,i);
                if (SpawnCarrier(at,pairs==0 || pairs<3 && i==0)) continue;
                StopOutbreak("Aisle blocked   ·   Retry");
                return;
            }
            pairs++;
            nextPair = Time.time + (RushOutbreak ? 3.5f : 5f);
        }

        internal void DropVial(Vector3 point)
        {
            if (!OutbreakLive) return;
            point.y = LabCenter.y;
            if (NavMesh.SamplePosition(point,out var floor,1.8f,NavMesh.AllAreas)) point = floor.position;
            else point = LabCenter;
            drops.Add(new LooseVial(point,VialLife));
        }

        private void UpdateOutbreak()
        {
            labRig?.TickBurst();
            if (!OutbreakTracked) return;
            if (Phase != DayPhase.Trading) { StopOutbreak(); return; }
            labRig ??= new OutbreakRig(transform,art);
            float distance = FlatDistance(PlayerPosition,LabCenter);
            if (!OutbreakLive)
            {
                if (SecondsRemaining < 20) { StopOutbreak("Back tomorrow"); return; }
                if (distance > 7.5f) { labRig.Mark(LabCenter); return; }
                if (EquippedGadget is null or PrototypeRecipe.Mesmerizer or PrototypeRecipe.Minimap or PrototypeRecipe.ReturnStamp ||
                    EquippedGadget == PrototypeRecipe.FlashlightWatch && !ArcWatch ||
                    EquippedGadget == PrototypeRecipe.Grapple && !LiveWire ||
                    EquippedGadget == PrototypeRecipe.Teleporter && !SpecialDelivery)
                    EquipGadget(PrototypeRecipe.JetFists);
                outbreakEnds = Mathf.Min(phaseEndsAt,Time.time+OutbreakSeconds);
                ReleasePair();
                if (!OutbreakLive) return;
            }
            if (distance > 33) { StopOutbreak("Left the block"); return; }
            if (Time.time >= outbreakEnds) { StopOutbreak("Time up   ·   Retry"); return; }
            if (pairs < VialGoal/2 && Time.time >= nextPair) ReleasePair();
            if (!OutbreakLive) return;
            for (int i=drops.Count-1; i>=0; i--)
            {
                var vial = drops[i];
                var to = vial.Point - PlayerPosition;
                if (vial.Left <= 0)
                {
                    if (!SpawnCarrier(vial.Point,false,delay:.65f))
                    {
                        StopOutbreak("Aisle blocked   ·   Retry");
                        return;
                    }
                    spoiled = true;
                    vialNote = "A vial broke loose!";
                }
                else if (to.sqrMagnitude <= 2f*2f && !Physics.Linecast(PlayerPosition+Vector3.up,
                    vial.Point+Vector3.up*.8f,1,QueryTriggerInteraction.Ignore))
                {
                    secured++;
                    nextBlast = Time.time;
                    bool charging = ShockDose && nextStim > Time.time;
                    if (charging) nextStim = Mathf.Max(Time.time,nextStim-5f);
                    vialNote = !charging ? "Jet Fists ready" : nextStim <= Time.time ? "Shock Dose ready" : "Stim cooldown   −5s";
                    if (secured == VialGoal) { FinishOutbreak(); return; }
                }
                else continue;
                vialNoteUntil = Time.time + 1.15f;
                drops.RemoveAt(i);
            }
            labRig.Draw(drops,VialLife,PlayerPosition,pairs < VialGoal/2 && TimeLeft(nextPair) <= 1.65f,
                EntryPoint(pairs,0),EntryPoint(pairs,1),nextPair);
        }

        private void DischargeStim()
        {
            if (!ShockDose || Phase != DayPhase.Trading && !NightActive) return;
            labRig ??= new OutbreakRig(transform,art);
            Vector3 center = PlayerPosition+Vector3.up;
            labRig.Burst(center,DoseRange,GoldDose);
            foreach (var e in hostiles) Zap(e);
            if (ThiefBody != null && !hostiles.Contains(ThiefBody)) Zap(ThiefBody);

            void Zap(MallEnemy e)
            {
                if (e == null || !e.Dangerous || e.GetComponent<MallPersonVisual>().Down) return;
                var target = WirePoint(e);
                var offset = target-center;
                if (offset.sqrMagnitude > DoseRange*DoseRange ||
                    Physics.Linecast(center,target,1,QueryTriggerInteraction.Ignore)) return;
                e.InterruptSlam(target);
                var push = Vector3.ProjectOnPlane(offset,Vector3.up).normalized * 8f + Vector3.up * 4;
                HitEnemy(e,DoseDamage,push,true);
            }
        }
    }
}

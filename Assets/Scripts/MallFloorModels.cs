using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    [Serializable]
    internal sealed class ModelRun
    {
        public Vector2Int Block;
        public int Round;
        public Vector2Int[] FlashStops;
        public bool Transferring, DoubleDown, PrizeOffered;
        public int ExpressLegs;
        public float ExpressLeft;
        public float Left, Delay;
        public int SweepAxis, SweepResult, Vaults, ReturnedWaves;
        public StickerShot Shot;
        public float SweepAge, SweepLane, SweepDelay, SweptAt;
        public MallCheckpoint.Hostile[] Enemies;
    }

    public sealed partial class MallPrototype
    {
        private readonly HashSet<Vector2Int> protectedBlocks = new();
        private readonly List<Vector2Int> modelSites = new();
        private int modelsLastWin;
        private float modelDeadline, nextModels, modelNoticeUntil;
        private string modelNotice, secondReward;
        internal const int ModelSeconds = 65;
        internal bool ModelsTracked { get; private set; }
        internal Vector2Int ModelBlock { get; private set; }
        internal int ModelRound { get; private set; }
        internal bool ModelsFighting => ModelRound > 0;
        internal int ModelWins => protectedBlocks.Count;
        internal string DefendedLabel => ModelWins == 1 ? "1 block defended" : $"{ModelWins} blocks defended";
        internal bool ModelsWon => modelsLastWin == Day;
        internal int ModelWaves => ModelWins >= 3 ? 3 : 2;
        internal int ModelPayout => (ModelRevisit ? 90 : 160) + 20 * Mathf.Min(10, ModelWins);
        internal int ModelTime => Mathf.CeilToInt(TimeLeft(modelDeadline));
        internal bool ModelRevisit => protectedBlocks.Contains(FlashActive ? flashStops[2] : ModelBlock);
        internal int RetailSites => modelSites.Count;
        internal int ArcRank => ModelWins >= 6 ? 3 : ModelWins >= 3 ? 2 : ModelWins >= 1 ? 1 : 0;
        internal string ModelNotice => Time.time >= modelNoticeUntil ? null :
            secondReward != null && Time.time >= modelNoticeUntil-5f ? secondReward : modelNotice;
        internal bool CanTrackModels => Phase == DayPhase.Trading && !ModelsWon && !ModelsTracked && !OutbreakTracked &&
            progression.Tier >= 4 && progression.JetFistsBuilt && RetailSites >= 2 && SecondsRemaining >= ModelSeconds;
        internal Vector3 ModelCenter => layout.Geometry.TransformPoint(new Vector3(ModelBlock.x,0,ModelBlock.y) * MallLayout.SectionSize);
        internal Vector3 ModelDestination
        {
            get
            {
                if (PrizeOffered) return prizeSpot;
                var nearest = ModelOpponent();
                return nearest != null ? nearest.transform.position : ModelCenter;
            }
        }

        private MallEnemy ModelOpponent()
        {
            MallEnemy result = null;
            float distance = float.MaxValue;
            if (ModelsFighting)
                foreach (var e in hostiles)
                {
                    if (e == null || e.Kind != HostileKind.Model || e.Out) continue;
                    float d = (e.transform.position - PlayerPosition).sqrMagnitude;
                    if (d < distance) { result = e; distance = d; }
                }
            return result;
        }

        // Unclaimed sites take precedence. A fresh retail expansion always adds a new badge.
        private void PickModelBlock()
        {
            modelSites.Clear();
            modelSites.Add(Vector2Int.zero);
            foreach (var cell in expansions)
                if (cell != CourtyardCell && !IsFoodCourt(cell) && !IsPlayCenter(cell) &&
                    !IsAnchorCell(cell) && !IsTransitLobby(cell) && !IsExpoHall(cell))
                    modelSites.Add(cell);
            if (ModelsTracked) return;
            int first = Day % modelSites.Count;
            ModelBlock = modelSites[first];
            for (int i = 0; i < modelSites.Count; i++)
            {
                var site = modelSites[(first+i) % modelSites.Count];
                if (!protectedBlocks.Contains(site)) { ModelBlock = site; break; }
            }
            // Once the mall is fully defended, rotate to a finale that can still earn gold.
            if (ModelRevisit && FlashUnlocked && !GoldWire)
                for (int i = 0; i < modelSites.Count; i++)
                {
                    var site = modelSites[(first+i) % modelSites.Count];
                    if (!wireFinales.Contains(site)) { ModelBlock = site; break; }
                }
            PlanFlashSale();
        }

        private void OpenModelDay()
        {
            ModelRound = 0;
            ModelsTracked = false;
            PickModelBlock();
            AnnounceModelDay();
        }

        private void AnnounceModelDay()
        {
            if (CanTrackOutbreak && (CleanBlocks == 0 || Day % 3 == 0))
                AnnounceModels("Outbreak", "Tab  /  Missions   ·   Collect 8 vials", 10);
            else if (CanDoubleDown && (!Siphon || Day%2==0)) AnnounceModels("Double Down available", "Tab  /  Missions   ·   Boss rush", 10);
            else if (CanTrackFlash) AnnounceModels("Flash Sale available", "Tab  /  Missions   ·   3 blocks", 10);
            else if (CanTrackModels) AnnounceModels("Floor Models", "Tab  /  Missions   ·   " + BlockId(ModelBlock), 10);
        }

        private void AnnounceModels(string title, string detail, float seconds = 5f)
        {
            secondReward = null;
            modelNotice = title + "\n" + detail;
            modelNoticeUntil = Time.time + seconds;
        }

        internal bool TrackModels()
        {
            if (!CanTrackModels) return false;
            StopTagger(true);
            vaults = 0;
            StopSweep();
            ModelsTracked = true;
            modelNoticeUntil = 0;
            MapVisible = true;
            CloseTablet();
            return true;
        }

        internal void CloseModelDay()
        {
            if (ModelsTracked) freightAt = 0;
            if (ModelsTracked || Phase != DayPhase.Trading) FinishBowl();
            WarrantyReady = false;
            warrantyBlockedUntil = 0;
            ResetDoubleDown();
            bool replan = FlashActive;
            FinishFlashSale();
            StopTagger(true);
            StopSweep();
            vaults = 0;
            ModelsTracked = false;
            ModelRound = 0;
            modelNoticeUntil = 0;
            nextModels = 0;
            if (replan) PickModelBlock();
            for (int i = hostiles.Count - 1; i >= 0; i--)
            {
                var e = hostiles[i];
                if (e == null || e.Kind != HostileKind.Model) continue;
                e.Retire();
                hostiles.RemoveAt(i);
            }
        }

        private void EndModelFight(string reason)
        {
            string title = DoubleDown ? "Double Down" : FlashActive ? "Flash Sale" : "Floor Models";
            CloseModelDay();
            AnnounceModels(title, reason);
        }

        private void WinModels()
        {
            bool flash = FlashActive;
            bool jackpot = DoubleDown && ModelRound == 3;
            bool installed = jackpot && !Siphon;
            if (installed) Siphon = true;
            int reward = DoubleDown ? PrizeAt(ModelRound) :
                ModelPayout + SweepBonus + TagBonus + (flash ? FlashPremium + ExpressBonus : 0);
            if (DoubleDown) BossBest = Mathf.Max(BossBest,reward);
            ResetDoubleDown();
            FinishFlashSale();
            StopTagger(true);
            StopSweep();
            vaults = 0;
            int previous = ArcRank;
            modelsLastWin = Day;
            bool newBlock = protectedBlocks.Add(ModelBlock);
            bool newWire = flash && !GoldWire && wireFinales.Add(ModelBlock) && WireWins is 1 or 3;
            CashCents += reward * 100;
            ModelRound = 0;
            ModelsTracked = false;
            nextModels = 0;
            string headline = newBlock && ModelWins == GoldPatchWins && GoldPatch ? "Gold Patch installed" :
                newBlock && ModelWins == GoldBumperBlocks && GoldBumper ? "Gold bumper installed" :
                newBlock && ModelWins == BumperBlocks && TurboBumper ? "Turbo bumper installed" :
                newBlock && ModelWins == GoldStarBlocks && GoldStar ? "Gold Gravity Star" :
                newBlock && ModelWins == 2 ? "Jet Slam installed" :
                ArcRank == previous ? flash ? "Flash Sale cleared!" : "Block " + BlockId(ModelBlock) + " clear" :
                ArcRank == 1 ? "Arc coils installed" : ArcRank == 2 ? "Quick charge installed" : "Gold coils installed";
            bool freightEarned = newBlock && SpecialDelivery && ModelWins is FreightBlocks or GoldFreightBlocks;
            if (freightEarned)
            {
                AnnounceModels(GoldFreight ? "Gold Delivery installed" : "Gold coils + Delivery",
                    $"+${reward}   ·   Travel + right click", newWire ? 10 : 9);
                if (newWire) secondReward = WireName + " installed\nGrapple + right click";
            }
            else if (newWire)
                AnnounceModels(WireName + " installed", $"+${reward}   ·   Grapple + right click", 9);
            else AnnounceModels(headline, newBlock && TurboBumper && ModelWins is BumperBlocks or GoldBumperBlocks ?
                $"+${reward}   ·   Ride {BumperDistance} m to charge" :
                newBlock && ModelWins == 2 ?
                $"+${reward}   ·   Jump, aim down, right click" : $"+${reward}   ·   {DefendedLabel}", 7);
            if (newBlock && Duckpin && ModelWins is DuckpinBlocks or GoldenDuckBlocks)
            {
                modelNoticeUntil = Time.time + 10;
                secondReward = BowlName + " installed\nQuack Pack + right click";
            }
            if (installed)
            {
                // Preserve simultaneous block rewards, including Gold Duckpin.
                if (secondReward == null) secondReward = "Siphon installed\nHot Swap hits heal 15 HP";
                else modelNotice = "Siphon installed\n+$" + reward + "   ·   Hot Swap heals 15 HP";
                modelNoticeUntil = Time.time + 10;
            }
            else if (jackpot && !newBlock) AnnounceModels("Jackpot!", $"+${reward}   ·   6 bosses down", 7);
            RefreshLedger();
        }

        // Start the timer at the crossing. The trip from the office is free.
        private void UpdateModels()
        {
            if (!ModelsTracked || Phase != DayPhase.Trading) return;
            if (DoubleDown && !ModelsFighting)
            {
                if (tillPrize == null || !tillPrize.Visible)
                {
                    tillPrize ??= new PrizeTill(transform,art);
                    tillPrize.Show(ModelCenter,0,0);
                }
                tillPrize.Face(PlayerPosition);
            }
            if (FlashActive && (!ModelsFighting || FlashTransfer)) DrawFlashGate();
            if (!ModelsFighting)
            {
                if (SecondsRemaining <= 12) { EndModelFight("Back tomorrow"); return; }
                if (FlatDistance(PlayerPosition,ModelCenter) > 7.5f) return;
                if ((!ScooterEquipped || !TurboBumper) && !(Duckpin && EquippedGadget == PrototypeRecipe.QuackPack))
                    EquipGadget(PrototypeRecipe.JetFists);
                flashGate?.Hide();
                tillPrize?.Hide();
                modelDeadline = Mathf.Min(phaseEndsAt, Time.time + ModelLimit);
                SpawnModels();
                return;
            }
            if (PrizeOffered) { UpdatePrize(); return; }
            if (Time.time >= modelDeadline) { EndModelFight("Time up"); return; }
            if (FlashTransfer)
            {
                if (FlatDistance(PlayerPosition,ModelCenter) <= 7.5f) ReachNextWave();
                return;
            }
            if (FlatDistance(PlayerPosition,ModelCenter) > 34f) { EndModelFight("Left the block"); return; }
            if (tagger != null && !tagger.Dangerous) StopTagger(false);
            if (ModelOpponent() != null)
            {
                TickSweep();
                return;
            }
            if (sweepResult == 2 && sweepAge - sweptAt < .43f && modelDeadline - Time.time > .6f)
            {
                TickSweep();
                return;
            }
            StopTagger(false);
            StopSweep();
            if (ModelRound == ModelWaves) { WinModels(); return; }
            if (DoubleDown) { OfferPrize(); return; }
            if (FlashActive) { StartTransfer(); return; }
            if (nextModels == 0f) nextModels = Time.time + 2.1f;
            if (Time.time >= nextModels) SpawnModels();
        }

        private void SpawnModels()
        {
            nextModels = 0;
            ModelRound++;
            int count = (ModelWins >= 6 ? 4 : ModelWins >= 1 ? 3 : 2) + (ModelRound == ModelWaves ? 1 : 0);
            int spawned = 0;
            MallEnemy client = null;
            for (int i = 0; i < count; i++)
            {
                // The second slot is reserved for the Warranty seller in later rounds.
                bool boss = DoubleDown ? i == 0 || i >= 2 && i <= ModelRound :
                    ModelRound == ModelWaves && (i == 0 || FlashActive && TwinBosses && i == 2);
                float angle = 90 * ((Day + ModelRound + i) % 4) + (i == 4 ? 24 : 0);
                var offset = Quaternion.Euler(0, angle, 0) * new Vector3(1.6f,0,boss ? 10f : 12f);
                bool ranged = TaggersEnabled && i == count - 1;
                bool seller = i == 1 && ModelWins >= WarrantyBlocks && ModelRound >= 2;
                var point = seller ? WarrantySpawn() : ranged ? TaggerSpawn() : ModelCenter + offset;
                var e = MallEnemy.Spawn(layout,art,point,HostileKind.Model,
                    seconds: ModelLimit+3, boss: boss);
                if (e == null) continue;
                if (i == 0) client = e;
                if (seller && client != null)
                {
                    int strength = WarrantyStrength(ModelWins);
                    e.SellWarranty(client,strength,strength,art);
                }
                if (ranged) ArmTagger(e, new StickerShot());
                hostiles.Add(e);
                spawned++;
            }
            if (spawned != count) EndModelFight("Aisle blocked   ·   Retry");
            else TickSweep();
        }

        private void SaveModels(MallCheckpoint save)
        {
            save.ProtectedBlocks = protectedBlocks.ToArray();
            save.ModelsLastWin = modelsLastWin;
            save.WarrantyReady = WarrantyReady;
            save.Siphon = Siphon;
            save.BossBest = BossBest;
            save.WireFinales = wireFinales.ToArray();
            if (LiveWire && WireRemaining > 0)
            {
                save.WireCycle = wireCycle;
                save.WireRemaining = Mathf.Min(wireCycle, WireRemaining);
            }
            if (!ModelsTracked || Phase != DayPhase.Trading) return;
            save.ModelsTracked = true;
            save.Models = new ModelRun {
                DoubleDown = DoubleDown, PrizeOffered = PrizeOffered,
                Block = ModelBlock, Round = ModelRound, ReturnedWaves = returnedWaves, Shot = Tag,
                SweepAxis = sweepAxis, SweepResult = sweepResult, Vaults = vaults,
                SweepAge = sweepAge, SweepLane = sweepLane, SweepDelay = sweepDelay, SweptAt = sweptAt,
                Left = ModelsFighting ? TimeLeft(modelDeadline) : 0,
                Delay = TimeLeft(nextModels),
                Enemies = hostiles.Where(e => e != null && e.Kind == HostileKind.Model && !e.Out)
                    .Select(e => new MallCheckpoint.Hostile { Position = e.transform.position, Health = e.Health,
                        Boss = e.Foreman, AttackDelay = e.AttackDelay, Windup = e.SlamLeft, Tagger = e.Sticker != null,
                        WarrantySeller = e.SellingWarranty, Coverage = e.Coverage, Bowled = bowled.Contains(e) }).ToArray()
            };
            CaptureFlash(save.Models);
        }

        private static bool ValidModels(MallCheckpoint save, HashSet<Vector2Int> cells, HashSet<Vector2Int> special)
        {
            if (save.Version < 37) return true;
            bool Retail(Vector2Int p) => cells.Contains(p) && (p == Vector2Int.zero || !special.Contains(p));
            var blocks = save.ProtectedBlocks;
            if (blocks == null || blocks.Length > cells.Count || blocks.Any(b => !Retail(b)) ||
                blocks.Distinct().Count() != blocks.Length || save.ModelsLastWin < blocks.Length || save.ModelsLastWin > save.Day ||
                (save.ModelsLastWin > 0) != (blocks.Length > 0) ||
                (blocks.Length > 0 || save.ModelsTracked) && !save.Progression.JetShoesBuilt) return false;
            if (!ValidBossRecord(save,blocks.Length)) return false;
            if (save.WarrantyReady && (save.Version < 38 || save.Live?.Phase != MallCheckpoint.LivePhase.Trading ||
                !save.Progression.MesmerizerBuilt || blocks.Length < WarrantyBlocks ||
                (save.ModelsTracked ? save.Models?.Round is not (2 or 3) : save.ModelsLastWin != save.Day))) return false;
            var finales = save.WireFinales;
            if (finales is { Length: > 0 } && (save.Version < 38 || finales.Length > 3 ||
                blocks.Length < 3 || save.ModelsLastWin < 3 + finales.Length ||
                finales.Distinct().Count() != finales.Length || finales.Any(p => !blocks.Contains(p)))) return false;
            if (save.WireCycle != 0 || save.WireRemaining != 0)
                if (finales == null || finales.Length == 0 || !ValidTimer(save.WireRemaining) ||
                    save.WireCycle is not (WireCooldown or WireCombo) || save.WireRemaining > save.WireCycle) return false;
            var m = save.Models;
            if (!save.ModelsTracked) return true;
            if (m == null) return false;
            return save.Live?.Phase == MallCheckpoint.LivePhase.Trading && save.ModelsLastWin < save.Day &&
                Retail(m.Block) && ValidSweep(m,blocks.Length) && m.Round >= 0 && m.Round <= (blocks.Length >= 3 ? 3 : 2) &&
                m.ReturnedWaves >= 0 && m.ReturnedWaves < (1 << m.Round) && (blocks.Length >= 5 || m.ReturnedWaves == 0) &&
                ValidFlash(m, blocks.Length, Retail) && ValidTimer(m.Delay) && m.Delay <= 2.11f &&
                m.Enemies != null && m.Enemies.Length <= (m.Round == 0 ? 0 : 5) &&
                ValidWarranty(m, blocks.Length) && ValidDoubleDown(save,m,blocks.Length) &&
                m.Enemies.Count(e => e?.Tagger == true) <= (blocks.Length >= 5 ? 1 : 0) &&
                m.Enemies.All(e => e != null && float.IsFinite(e.Position.sqrMagnitude) &&
                    (!e.Tagger || !e.Boss && m.Shot != null && m.Shot.Valid &&
                        (m.Shot.State != StickerShot.Step.Return || (m.ReturnedWaves & (1 << (m.Round-1))) != 0)) &&
                    e.Health > 0 && e.Health <= (e.Boss ? MallEnemy.ForemanHealth : MallEnemy.ModelHealth) &&
                    ValidTimer(e.AttackDelay) && e.AttackDelay <= 1.71f && ValidTimer(e.Windup) && e.Windup <= 1f);
        }

        private void RestoreModels(MallCheckpoint save)
        {
            if (save.Version >= 37)
            {
                modelsLastWin = save.ModelsLastWin;
                WarrantyReady = save.WarrantyReady;
                Siphon = save.Version>=38 && save.Siphon;
                BossBest = save.Version>=38 ? save.BossBest : 0;
                protectedBlocks.UnionWith(save.ProtectedBlocks);
                if (save.Version >= 38 && save.WireFinales != null)
                {
                    wireFinales.UnionWith(save.WireFinales);
                    wireReadyAt = Time.time + save.WireRemaining;
                    wireCycle = save.WireCycle > 0 ? save.WireCycle : WireCooldown;
                }
            }
            PickModelBlock();
            if (save.Version < 37 || !save.ModelsTracked)
            {
                AnnounceModelDay();
                return;
            }
            var m = save.Models;
            ModelsTracked = true;
            ModelBlock = m.Block;
            ModelRound = m.Round;
            DoubleDown = m.DoubleDown;
            PrizeOffered = m.PrizeOffered;
            RestoreFlash(m);
            returnedWaves = m.ReturnedWaves;
            RestoreSweep(m);
            if (PrizeOffered) PlaceTill();
            modelDeadline = Time.time + m.Left;
            nextModels = m.Delay > 0 ? Time.time + m.Delay : 0;
            MallEnemy seller = null, client = null;
            int shield = 0;
            foreach (var foe in m.Enemies)
            {
                var e = MallEnemy.Spawn(layout, art, foe.Position, HostileKind.Model, foe.Health, ModelLimit+3, boss: foe.Boss);
                if (e == null) { EndModelFight("Aisle blocked   ·   Retry"); return; }
                if (foe.Tagger) ArmTagger(e, m.Shot);
                if (foe.WarrantySeller) seller = e;
                if (foe.Coverage > 0) { client = e; shield = foe.Coverage; }
                if (foe.Bowled) bowled.Add(e);
                e.AttackDelay = foe.AttackDelay;
                e.RestoreSlam(foe.Windup);
                hostiles.Add(e);
            }
            if (seller != null && client != null)
                seller.SellWarranty(client,shield,WarrantyStrength(ModelWins),art);
        }
    }
}

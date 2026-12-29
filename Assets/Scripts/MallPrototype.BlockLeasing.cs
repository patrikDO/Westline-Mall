using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        // Each order covers only the free storefronts present when the player chose it.
        // A reserved or manually filled bay stays off the list even if it reopens.
        internal const int MaxBlockOrders = 3;
        private sealed class BlockOrder
        {
            public Vector2Int Block;
            public int Share;
            public readonly List<ShopSlot> Bays = new();
        }
        private readonly List<BlockOrder> blockOrders = new(MaxBlockOrders);
        private float fillProgress;
        internal int FillCount => blockOrders.Count;
        internal bool Filling => FillCount != 0;
        internal Vector2Int FillBlock => Filling ? blockOrders[0].Block : default;
        internal int FillLeft => Filling ? blockOrders[0].Bays.Count : 0;
        private int fillShare => Filling ? blockOrders[0].Share : 0;
        internal float FillProgress => fillProgress;
        internal bool FillPaused => !Recruiting || RecruitmentPaused || FightingOnFloor || NightActive || Collecting;
        internal string FillLabel => (FillPaused ? "Paused" : "Filling") + $"   {BlockId(FillBlock)}   ·   {FillLeft} left   ·   {fillShare}%" +
            (FillCount > 1 ? $"   +{FillCount-1}" : "");
        internal (Vector2Int block, int share, int left) FillAt(int index)
        {
            var order = blockOrders[index];
            return (order.Block,order.Share,order.Bays.Count);
        }

        internal int FillIndex(Vector2Int cell)
        {
            for (int i=0; i<FillCount; i++)
                if (blockOrders[i].Block == cell) return i;
            return -1;
        }

        internal bool FastLeasing(Vector2Int block) => protectedBlocks.Contains(block);

        private static float OfferInterval(int cut) =>
            Mathf.Lerp(5f, 23f, Mathf.InverseLerp(MinShare, MaxAdvertisedShare, cut));

        private bool FreeStorefront(ShopSlot bay) => !bay.AnchorOnly && !bay.IsOccupied &&
            bay != requestedBay && !HeldForAnother(bay, null);

        internal bool CanFillRetail(Vector2Int cell) => modelSites.Contains(cell);

        internal void CountFreeStorefronts(Dictionary<Vector2Int,int> counts)
        {
            counts.Clear();
            foreach (var bay in slots)
            {
                if (!FreeStorefront(bay)) continue;
                var cell = MapCellAt(bay.ShopOrigin.position);
                if (bay.Use == ShopBayUse.Retail && !CanFillRetail(cell)) continue;
                counts.TryGetValue(cell, out int count);
                counts[cell] = count + 1;
            }
        }

        internal (int free, int queued) GroupVacancies(Vector2Int cell, ShopBayUse use)
        {
            int free = 0, queued = 0;
            foreach (var bay in slots)
                if (bay.Use == use && FreeStorefront(bay) && MapCellAt(bay.ShopOrigin.position) == cell) free++;
            int index = FillIndex(cell);
            if (index >= 0)
                foreach (var bay in blockOrders[index].Bays)
                    if (bay.Use == use) queued++;
            return (free,queued);
        }

        // One rate and one queue position per block, even with both shops and kiosks.
        // Building a kiosk is never consent to lease it.
        internal bool StartBlockFill(Vector2Int block, ShopBayUse use = ShopBayUse.Retail)
        {
            if (!CanManageTabletLeases || RecruitmentPaused || use == ShopBayUse.Anchor ||
                use == ShopBayUse.Retail && !CanFillRetail(block)) return false;
            int index = FillIndex(block);
            if (index < 0 && FillCount >= MaxBlockOrders) return false;
            var order = index >= 0 ? blockOrders[index] : new BlockOrder { Block = block, Share = AdvertisedShare };
            if (order.Bays.Exists(b => b.Use == use) || order.Share > GroupLimit(use)) return false;
            int before = order.Bays.Count;
            foreach (var bay in slots)
                if (bay.Use == use && FreeStorefront(bay) && MapCellAt(bay.ShopOrigin.position) == block)
                    order.Bays.Add(bay);
            if (order.Bays.Count == before) return false;
            if (index < 0) blockOrders.Add(order);
            automaticOffer = null;
            SavePlanningCheckpoint();
            return true;
        }

        internal int GroupLimit(ShopBayUse use)
        {
            if (use == ShopBayUse.Retail) return MaxAdvertisedShare;
            int max = 0;
            foreach (var tenant in founderTenants)
            {
                var kind = tenant.Template.Kind;
                if (tenant.MaxShare > max &&
                    (use == ShopBayUse.Kiosk ? ShopSlot.NeedsKiosk(kind) : ShopSlot.ServesFood(kind)) &&
                    progression.CanLease(kind)) max = tenant.MaxShare;
            }
            return max;
        }

        internal void StopGroupFill(Vector2Int block, ShopBayUse use)
        {
            int index = FillIndex(block);
            if (index < 0) return;
            var order = blockOrders[index];
            order.Bays.RemoveAll(b => b.Use == use);
            if (order.Bays.Count == 0) RemoveOrder(index);
            SavePlanningCheckpoint();
        }

        internal void StopBlockFill()
        {
            if (!Filling) return;
            blockOrders.Clear();
            fillProgress = 0;
            SavePlanningCheckpoint();
        }

        internal void CancelBlockFill(Vector2Int block)
        {
            int index = FillIndex(block);
            if (index < 0) return;
            RemoveOrder(index);
            SavePlanningCheckpoint();
        }

        private void RemoveOrder(int index)
        {
            blockOrders.RemoveAt(index);
            if (index == 0) fillProgress = 0;
        }

        private void SkipFillBay(ShopSlot bay)
        {
            if (bay == null) return;
            for (int i=0; i<FillCount; i++)
            {
                var bays = blockOrders[i].Bays;
                if (!bays.Remove(bay)) continue;
                if (bays.Count == 0) RemoveOrder(i);
                return;
            }
        }

        private void FillNotice(string text)
        {
            LastAutomaticLease = text;
            LastAutomaticLeaseTime = Time.time;
        }

        private void UpdateBlockFill()
        {
            if (IsPaused || FillPaused) return;
            var order = blockOrders[0];
            float speed = FastLeasing(order.Block) ? 2f : 1f;
            fillProgress = Mathf.Min(1, fillProgress + speed * Time.deltaTime / OfferInterval(order.Share));
            if (fillProgress < 1) return;
            fillProgress = 0;
            order.Bays.RemoveAll(b => !FreeStorefront(b));
            if (order.Bays.Count == 0)
            {
                CancelBlockFill(order.Block);
                return;
            }
            var bay = order.Bays[0];
            var candidate = PickBlockTenant(bay);
            if (candidate == null)
            {
                FillNotice($"No match in {BlockId(FillBlock)} at {fillShare}%");
                StopGroupFill(order.Block,bay.Use);
                return;
            }

            bay = SpaceCounters(order,bay,candidate.Template.Kind);
            // Reserve enough suitable space for every edited deal. Cafés can use
            // either a shop or a food stall. A kiosk can only use another kiosk.
            int retail = 0, kitchens = 0, flexible = 0, kiosks = 0;
            foreach (var other in offers)
            {
                if (other == null || other == candidate || other.OfferBay != null ||
                    !(other.Countered || other.RayAgreement || other.DraftShare != fillShare || other == TargetTenant)) continue;
                var kind = other.Template.Kind;
                if (ShopSlot.NeedsKiosk(kind)) kiosks++;
                else if (ShopSlot.NeedsKitchen(kind)) kitchens++;
                else if (kind == ShopKind.Cafe) flexible++;
                else if (!ShopSlot.NeedsAnchor(kind)) retail++;
            }
            if (kiosks + retail + kitchens + flexible > 0)
            {
                int shops = 0, stalls = 0, pads = 0;
                foreach (var slot in slots)
                {
                    if (slot == bay || !FreeStorefront(slot)) continue;
                    if (slot.KioskOnly) pads++;
                    else if (slot.FoodOnly) stalls++;
                    else shops++;
                }
                if (bay.KioskOnly ? pads < kiosks :
                    (bay.FoodOnly ? stalls < kitchens : shops < retail) ||
                    flexible > 0 && Mathf.Max(0,shops-retail) + Mathf.Max(0,stalls-kitchens) < flexible)
                {
                    FillNotice("Review the remaining offers");
                    StopGroupFill(order.Block,bay.Use);
                    return;
                }
            }

            bool direct = !candidate.gameObject.activeSelf;
            if (!OpenApprovedShop(candidate, bay, direct))
            {
                FillNotice("Could not open this storefront");
                StopGroupFill(order.Block,bay.Use);
                return;
            }
            // Opening a shop may promote the next order before this receipt is shown.
            FillNotice(order.Bays.Count > 0 ? $"{BlockId(order.Block)}   ·   {candidate.Shop.ShopName}" :
                $"{BlockId(order.Block)}   ·   Assignment complete");
        }

        // Spread repeat counters around the court or promenade so a player
        // coming from any entrance has a choice of operators nearby.
        private ShopSlot SpaceCounters(BlockOrder order, ShopSlot first, ShopKind kind)
        {
            if (!first.KioskOnly && !first.FoodOnly) return first;
            var best = first;
            float spacing = -1;
            foreach (var bay in order.Bays)
            {
                if (bay.Use != first.Use) continue;
                float nearest = float.PositiveInfinity;
                foreach (var t in leases)
                {
                    if (t.Shop.Kind != kind || t.Bay.Use != first.Use) continue;
                    var other = t.Bay.ShopOrigin.position;
                    if (MapCellAt(other) != order.Block) continue;
                    nearest = Mathf.Min(nearest,(bay.ShopOrigin.position - other).sqrMagnitude);
                }
                if (float.IsPositiveInfinity(nearest)) return first;
                if (nearest <= spacing) continue;
                best = bay;
                spacing = nearest;
            }
            return best;
        }

        private MallTenant PickBlockTenant(ShopSlot bay)
        {
            var existing = new HashSet<ShopKind>();
            var local = new Dictionary<ShopKind,int>();
            foreach (var t in leases)
            {
                existing.Add(t.Shop.Kind);
                if (MapCellAt(t.Bay.ShopOrigin.position) != FillBlock) continue;
                local.TryGetValue(t.Shop.Kind,out int n);
                local[t.Shop.Kind] = n + 1;
            }
            int Score(ShopKind kind)
            {
                int line = MallDemand.DemandLine(kind);
                local.TryGetValue(kind,out int branches);
                // Rotate the available menus and kiosk trades before repeating.
                int variety = bay.Use == ShopBayUse.Retail ? (branches == 0 ? 30 : 0) :
                    30 * Mathf.Max(0, 8 - branches);
                return (existing.Contains(kind) ? 0 : 100) + variety +
                    (RecruitmentFocus == kind ? 12 : 0) + demand.EffectiveScore(line);
            }

            MallTenant best = null;
            int bestScore = -1;
            foreach (var t in tenants)
            {
                var kind = t.Template.Kind;
                if (t.Shop != null || t.MaxShare < fillShare || !bay.Allows(kind) || !progression.CanLease(kind)) continue;
                bool desk = t.gameObject.activeSelf;
                if (desk)
                {
                    if (Array.IndexOf(offers, t) < 0 || !t.AtDestination || t == TargetTenant ||
                        t.OfferBay != null || t.Countered || t.RayAgreement || t.DraftShare != fillShare) continue;
                }
                else if (t.AvailableAt > Time.time || FindOffer(kind) != null ||
                    requestedBay != null && kind == requestedOperator) continue;
                int score = Score(kind) * 2 + (desk ? 1 : 0);
                if (score <= bestScore) continue;
                bestScore = score;
                best = t;
            }
            return best;
        }

        private void SaveBlockFill(MallCheckpoint save)
        {
            for (int i=FillCount-1; i>=0; i--)
            {
                var bays = blockOrders[i].Bays;
                bays.RemoveAll(b => !FreeStorefront(b));
                if (bays.Count == 0) RemoveOrder(i);
            }
            if (!Filling) return;
            // Legacy readers can still open a mixed save without trying to
            // treat its stalls and kiosks as ordinary retail units.
            if (blockOrders.Exists(order => order.Bays.Exists(b => b.Use != ShopBayUse.Retail)))
            {
                save.MarketProgress = fillProgress;
                save.MarketOrders = blockOrders.ConvertAll(CaptureOrder).ToArray();
                return;
            }
            // Preserve the original active order fields for single-block saves.
            save.FillShare = fillShare;
            save.FillBlock = FillBlock;
            save.FillProgress = fillProgress;
            save.FillAddresses = blockOrders[0].Bays.ConvertAll(b => b.Address).ToArray();
            if (FillCount == 1) return;
            save.QueuedFills = new MallCheckpoint.FillOrder[FillCount-1];
            for (int i=1; i<FillCount; i++)
            {
                save.QueuedFills[i-1] = CaptureOrder(blockOrders[i]);
            }

            static MallCheckpoint.FillOrder CaptureOrder(BlockOrder order) => new()
            {
                Block = order.Block, Share = order.Share,
                Addresses = order.Bays.ConvertAll(b => b.Address).ToArray()
            };
        }

        private static bool ValidBlockFill(MallCheckpoint save, HashSet<Vector2Int> cells,
            HashSet<Vector2Int> special, HashSet<string> occupied, HashSet<(Vector2Int, int)> pads)
        {
            int waiting = save.QueuedFills?.Length ?? 0;
            var seen = new HashSet<Vector2Int>();
            var unique = new HashSet<string>();
            if (save.MarketOrders is { Length: > 0 })
            {
                if (save.Version < 38 || save.FillShare != 0 || waiting != 0 || save.FillProgress != 0 ||
                    save.FillAddresses is { Length: > 0 } || !save.Progression.CoordinatorHired ||
                    save.MarketOrders.Length > MaxBlockOrders || !float.IsFinite(save.MarketProgress) ||
                    save.MarketProgress is < 0 or > 1) return false;
                foreach (var order in save.MarketOrders)
                {
                    if (order == null || order.Share < MinShare || order.Share > MaxAdvertisedShare ||
                        order.Addresses is not { Length: >= 1 and <= 16 } || !cells.Contains(order.Block) ||
                        !seen.Add(order.Block)) return false;
                    var cell = order.Block;
                    bool courtyard = cell == save.SavedCourtyard;
                    bool food = Array.IndexOf(save.FoodCourts ?? Array.Empty<Vector2Int>(),cell) >= 0;
                    if (!food && !courtyard && cell != Vector2Int.zero && special.Contains(cell)) return false;
                    string prefix = courtyard ? "COURTYARD-" : MallLayout.Label(cell) + "-";
                    foreach (string address in order.Addresses)
                    {
                        if (string.IsNullOrEmpty(address) || !unique.Add(address) || occupied.Contains(address) ||
                            address == save.RequestedBay || save.Offers != null && Array.Exists(save.Offers,t => t?.Bay == address))
                            return false;
                        if (cell == Vector2Int.zero && address.Length == 2)
                        {
                            if (!RetailCode(address)) return false;
                            continue;
                        }
                        if (!address.StartsWith(prefix,StringComparison.Ordinal) || address.Length != prefix.Length+2) return false;
                        string code = address.Substring(prefix.Length);
                        int number = code[1]-'0';
                        if (food)
                        {
                            if (code[0]!='F' || number is < 1 or > 8) return false;
                        }
                        else if (courtyard)
                        {
                            if (!save.KioskPadBuilt || code != "K1") return false;
                        }
                        else if (code[0]=='K')
                        {
                            if (!pads.Contains((cell,number))) return false;
                        }
                        else if (cell == Vector2Int.zero || !RetailCode(code)) return false;
                    }
                }
                return true;
            }
            if (save.MarketProgress != 0) return false;
            static bool RetailCode(string code) => "ABNSEW".Contains(code[0]) && code[1] is '1' or '2';
            if (save.FillShare == 0)
                return waiting == 0 && save.FillProgress == 0 && (save.FillAddresses == null || save.FillAddresses.Length == 0);
            if (!save.Progression.CoordinatorHired || waiting >= MaxBlockOrders ||
                !float.IsFinite(save.FillProgress) || save.FillProgress is < 0 or > 1) return false;
            if (!ValidOrder(save.FillBlock,save.FillShare,save.FillAddresses)) return false;
            for (int i=0; i<waiting; i++)
            {
                var next = save.QueuedFills[i];
                if (next == null || !ValidOrder(next.Block,next.Share,next.Addresses)) return false;
            }
            return true;

            bool ValidOrder(Vector2Int cell, int share, string[] addresses)
            {
                if (share < MinShare || share > MaxAdvertisedShare || !seen.Add(cell) || !cells.Contains(cell) ||
                    cell != Vector2Int.zero && special.Contains(cell) ||
                    addresses == null || addresses.Length is < 1 or > 12) return false;
                foreach (var address in addresses)
                    if (string.IsNullOrEmpty(address) || occupied.Contains(address) || !unique.Add(address)) return false;
                return true;
            }
        }

        private void RestoreBlockFill(MallCheckpoint save)
        {
            if (save.MarketOrders is { Length: > 0 })
            {
                foreach (var job in save.MarketOrders) Restore(job.Block,job.Share,job.Addresses);
                if (Filling) fillProgress = save.MarketProgress;
                return;
            }
            if (save.FillShare == 0) return;
            Restore(save.FillBlock,save.FillShare,save.FillAddresses);
            if (Filling) fillProgress = save.FillProgress;
            if (save.QueuedFills != null)
                foreach (var next in save.QueuedFills) Restore(next.Block,next.Share,next.Addresses);

            void Restore(Vector2Int block, int share, string[] addresses)
            {
                var order = new BlockOrder { Block = block, Share = share };
                foreach (string address in addresses)
                {
                    var bay = slots.Find(b => b.Address == address);
                    if (bay != null && (save.MarketOrders is { Length: > 0 } || bay.Use == ShopBayUse.Retail) &&
                        FreeStorefront(bay) && MapCellAt(bay.ShopOrigin.position) == block)
                        order.Bays.Add(bay);
                }
                if (order.Bays.Count > 0) blockOrders.Add(order);
            }
        }
    }
}

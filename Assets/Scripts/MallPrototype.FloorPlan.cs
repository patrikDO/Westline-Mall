using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    // The paused plan is a preview. Only "Use bay" changes the live lease card.
    internal sealed class LeaseFloorPlan
    {
        private sealed class Wing
        {
            internal readonly List<ShopSlot> Bays = new();
            internal readonly List<ShopSlot> Available = new();
            internal Vector2Int Cell;
            internal Vector3 Center;
        }

        private readonly List<Wing> wings = new();
        private readonly Dictionary<ShopSlot, string> occupants = new();
        private int wing;
        private int bay;

        internal MallTenant Offer { get; }
        internal int WingCount => wings.Count;
        internal int WingNumber => wing + 1;
        internal Vector2Int Cell => wings[wing].Cell;
        private readonly MallLayout layout;
        internal float Width => layout.Width(Cell);
        internal bool StandardBlock => Width == MallLayout.StarterSize;
        internal Vector3 Center => wings[wing].Center;
        internal IReadOnlyList<ShopSlot> Bays => wings[wing].Bays;
        internal IReadOnlyList<ShopSlot> Available => wings[wing].Available;
        internal ShopSlot Selected => Available[bay];
        internal string Occupant(ShopSlot slot) => occupants.TryGetValue(slot, out string name) ? name : null;

        internal LeaseFloorPlan(MallTenant offer, ShopSlot initial, MallLayout layout,
            List<ShopSlot> slots, List<MallTenant> leases, MallTenant[] offers)
        {
            this.layout = layout;
            Offer = offer;
            foreach (var other in offers)
                if (other != null && other != offer && other.OfferBay != null)
                    occupants[other.OfferBay] = "Held for " + other.Template.ShopName;
            var byCell = new Dictionary<Vector2Int, Wing>();
            foreach (var slot in slots)
            {
                var cell = layout.CellAt(slot.ShopOrigin.position);
                if (!byCell.TryGetValue(cell, out var group))
                {
                    if (!layout.TryGetSectionCenter(cell, out var center))
                        continue;
                    group = new Wing { Cell = cell, Center = center };
                    byCell.Add(cell, group);
                }
                group.Bays.Add(slot);
                if (slot.IsOccupied || occupants.ContainsKey(slot) || !slot.Allows(offer.Template.Kind))
                    continue;
                if (group.Available.Count == 0)
                    wings.Add(group);
                if (slot == initial)
                {
                    wing = wings.IndexOf(group);
                    bay = group.Available.Count;
                }
                group.Available.Add(slot);
            }
            foreach (var lease in leases)
                occupants[lease.Bay] = lease.Shop.ShopName;
        }

        internal Vector2Int WingCell(int index) => wings[index].Cell;
        internal Vector2 WingScroll;

        internal void CycleWing(int step) => SelectWing((wing + step + WingCount) % WingCount);

        internal void SelectWing(int index)
        {
            if (index < 0 || index >= WingCount || index == wing) return;
            wing = index;
            float top = (wing / 2) * 40f;
            WingScroll.y = Mathf.Clamp(WingScroll.y, top - 300f, top);
            bay = 0;
        }

        internal void CycleBay(int step) => bay = (bay + step + Available.Count) % Available.Count;

        internal void Highlight(ShopSlot slot)
        {
            int index = wings[wing].Available.IndexOf(slot);
            if (index >= 0)
                bay = index;
        }
    }

    public sealed partial class MallPrototype
    {
        internal LeaseFloorPlan FloorPlan { get; private set; }

        internal bool OpenFloorPlan()
        {
            if (IsPaused && !ActionsOpen && !CanManageTabletLeases || !CanHandleOffers || applicant == null || !applicant.AtDestination ||
                FindVacantSlot(applicant) is not { } initial)
                return false;

            var plan = new LeaseFloorPlan(applicant, initial, layout, slots, leases, offers);
            if (plan.WingCount == 0)
                return false;
            FloorPlan = plan;
            SetPaused(true);
            return true;
        }

        internal void CloseFloorPlan(bool apply = false, bool automatic = false)
        {
            if (FloorPlan == null)
                return;
            if (apply && FloorPlan.Offer == applicant && CanChooseBay(FloorPlan.Selected))
                SelectLeaseBay(automatic ? null : FloorPlan.Selected);
            FloorPlan = null;
            if (returnToOffer)
            {
                returnToOffer = false;
                ShowActions();
            }
            else if (!TabletOpen)
                SetPaused(false);
        }

        private void UpdateFloorPlan()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B) || Input.GetMouseButtonDown(1))
                CloseFloorPlan();
            else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return))
                CloseFloorPlan(apply: true);
            else if (Input.GetKeyDown(KeyCode.LeftArrow))
                FloorPlan.CycleWing(-1);
            else if (Input.GetKeyDown(KeyCode.RightArrow))
                FloorPlan.CycleWing(1);
            else if (Input.GetKeyDown(KeyCode.Q))
                FloorPlan.CycleBay(-1);
            else if (Input.GetKeyDown(KeyCode.R))
                FloorPlan.CycleBay(1);
        }
    }
}

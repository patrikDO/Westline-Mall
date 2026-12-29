using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private static readonly Color Brass = new(1f, 0.77f, 0.40f);
        private static readonly Color Paper = new(0.95f, 0.93f, 0.84f);
        private static readonly Color Night = new(0.063f, 0.14f, 0.17f);
        private static readonly Color Tile = new(0.14f, 0.24f, 0.26f);
        private static readonly Color Occupied = new(0.28f, 0.37f, 0.39f);
        private GUIStyle floorCode, floorUnavailable, floorButton, floorPrimary, floorTag, floorName, floorValue;

        private void DrawFloorPlan(float width, float height, LeaseFloorPlan plan)
        {
            floorCode ??= Centered(15, Night);
            floorUnavailable ??= Centered(13, Muted);
            floorButton ??= Centered(14, Cream);
            floorPrimary ??= Centered(15, Night);
            floorTag ??= Centered(12, Mint);
            floorName ??= new GUIStyle(wrappedAction) { fontSize = 19 };
            floorValue ??= new GUIStyle(action) { alignment = TextAnchor.MiddleRight, fontSize = 15 };

            float wingWidth = plan.WingCount > 1 ? 156f : 0f;
            float w = 700f + wingWidth;
            float scale = Mathf.Min(1f, (width - 28f) / w);
            GUI.matrix *= Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            width /= scale;
            height /= scale;
            var panel = new Rect((width - w) / 2f, (height - 466f) / 2f, w, 466f);
            float left = panel.x + 22f;
            float top = panel.y;
            float size = Mathf.Min(302f, w - 320f);
            float x = left + wingWidth + size + 28f;
            float column = panel.xMax - 22f - x;
            var map = new Rect(left + wingWidth, top + 103f + (302f - size) / 2f, size, size);
            if (Event.current.type == EventType.Repaint)
            {
                Paint(new Rect(0, 0, width, height), new Color(0.03f, 0.08f, 0.09f, 0.64f));
                Paint(new Rect(panel.x + 4, top + 6, w, panel.height), new Color(0, 0, 0, 0.23f));
                Paint(panel, Night);
                Paint(new Rect(panel.x, top, w, 4), Mint);
                Paint(new Rect(left, top + 57, w - 44f, 1), Occupied);
                Paint(new Rect(x - 14f, top + 73f, 1f, 370f), Occupied);
                DrawStoreIcon(left, top + 19f);
                GUI.Label(new Rect(left + 42f, top + 11f, 290f, 37f), "Choose a storefront", title);
                GUI.Label(new Rect(panel.xMax - 238f, top + 18f, 119f, 24f), "TIME PAUSED", floorTag);
            }
            if (PlanButton(new Rect(panel.xMax - 112, top + 15, 90, 30), "Back"))
            {
                mall.CloseFloorPlan();
                return;
            }

            if (plan.WingCount > 1)
            {
                GUI.Label(new Rect(left, top + 65f, 132, 30), "BLOCKS", floorTag);
                var viewport = new Rect(left, top + 103, 148f, 340f);
                var content = new Rect(0, 0, 123f, ((plan.WingCount + 1) / 2) * 40f);
                plan.WingScroll = GUI.BeginScrollView(viewport, plan.WingScroll, content);
                for (int i = 0; i < plan.WingCount; i++)
                {
                    var button = new Rect(i % 2 * 64f, i / 2 * 40f, 59f, 34f);
                    if (OptionButton(button, mall.BlockId(plan.WingCell(i)), i + 1 == plan.WingNumber))
                        plan.SelectWing(i);
                }
                GUI.EndScrollView();
                left += wingWidth;
            }

            string wing = "Block " + mall.BlockId(plan.Cell);
            string count = plan.WingCount > 1 ? $"    {plan.WingNumber} / {plan.WingCount}" : "";
            GUI.Label(new Rect(left + 38f, top + 65f, size - 76f, 30f), $"{wing}{count}", floorButton);
            string hover = DrawBayMap(plan, map);
            if (hover != null)
                GUI.Label(new Rect(left, top + 411, size, 22), hover, floorButton);
            else
            {
                Key(left, Paper, "Vacant");
                Key(left + size * 0.28f, Brass, "Selected");
                Key(left + size * 0.64f, Occupied, "Unavailable");
            }
            const string keys = "Click a vacant bay";
            GUI.Label(new Rect(left, top + 433, size, 20), keys, floorUnavailable);

            var offer = plan.Offer;
            var selected = plan.Selected;
            GUI.Label(new Rect(x, top + 70, column - 78, 20), "TENANT OFFER", caption);
            DrawTier(new Rect(x + column - 72, top + 68, 72, 24), offer);
            GUI.Label(new Rect(x, top + 88, column, 46), offer.Template.ShopName, floorName);
            int demand = mall.Demand.EffectiveScore(MallDemand.DemandLine(offer.Template.Kind));
            Row(139f, "Customer demand", $"{demand} / {(demand > 5 ? 10 : 5)}");
            Row(167f, "Checkout price", MallPrototype.Money(offer.DraftTicketCents));
            Row(195f, $"Your cut  ·  {offer.DraftShare}%", MallPrototype.Money(offer.DraftCutCents) + " / sale");
            Row(223f, "Daily bay cost", MallPrototype.Money(mall.DailyBayCostCents));
            if (Event.current.type == EventType.Repaint)
                Paint(new Rect(x, top + 260, column, 1f), Occupied);
            GUI.Label(new Rect(x, top + 273, column, 27), "Selected space", action);
            GUI.Label(new Rect(x, top + 300, column, 23), BayDescription(selected), caption);
            string spaces = plan.Available.Count == 1 ? "1 matching bay" : $"{plan.Available.Count} matching bays";
            GUI.Label(new Rect(x, top + 324, column, 22), $"{spaces} in this section", caption);
            if (PlanButton(new Rect(x, top + 358, column, 40), "Use this space", true))
            {
                mall.CloseFloorPlan(apply: true);
                return;
            }
            if (PlanButton(new Rect(x, top + 406, column, 37), "Use automatic placement"))
                mall.CloseFloorPlan(apply: true, automatic: true);

            void Key(float start, Color color, string label)
            {
                if (Event.current.type == EventType.Repaint)
                    Paint(new Rect(start, top + 419f, 10f, 10f), color);
                GUI.Label(new Rect(start + 15f, top + 412f, 86f, 23f), label, caption);
            }

            void Row(float y, string label, string value)
            {
                GUI.Label(new Rect(x, top + y, column / 2, 25f), label, caption);
                GUI.Label(new Rect(x + column / 2, top + y, column / 2, 25f), value, floorValue);
            }
        }

        private string DrawBayMap(LeaseFloorPlan plan, Rect area)
        {
            bool paint = Event.current.type == EventType.Repaint;
            float scale = (area.width - 12f) / plan.Width;
            if (paint)
            {
                Paint(area, Tile);
                for (int grid = -4; grid <= 4; grid++)
                {
                    float offset = grid * area.width / 10f;
                    Color line = new(0.20f, 0.30f, 0.32f);
                    Paint(new Rect(area.center.x + offset, area.y, 1f, area.height), line);
                    Paint(new Rect(area.x, area.center.y + offset, area.width, 1f), line);
                }
                GUI.Label(new Rect(area.center.x - 12, area.y + 4f, 24, 20), "N", floorTag);
                if (plan.StandardBlock)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var direction = new[] { Vector2.right, Vector2.down, Vector2.left, Vector2.up }[i];
                        Vector2 At(float distance) => area.center + direction * (distance * scale);
                        Vector2 pad = At(MallArchitecture.KioskRadius);
                        var previous = GUI.matrix;
                        GUI.matrix = RotateHud(previous, pad, 45f);
                        Paint(new Rect(pad - Vector2.one * 7f, Vector2.one * 14f), Occupied);
                        GUI.matrix = previous;
                        var bench = At(MallArchitecture.BenchRadius);
                        Vector2 length = i % 2 == 0 ? new(16, 3) : new(3, 16);
                        var side = new Vector2(direction.y, -direction.x) * 2.5f;
                        Paint(new Rect(bench + side - length / 2f, length), Brass);
                        Paint(new Rect(bench - side - length / 2f, length), Brass);
                        if (i < 2)
                            Paint(new Rect(At(MallArchitecture.VendingRadius) - Vector2.one * 4f, Vector2.one * 8f),
                                new Color(0.94f, 0.46f, 0.34f));
                    }
                }
                if (plan.Cell == Vector2Int.zero)
                {
                    GUI.Label(new Rect(area.center.x - 32, area.yMax - 23f, 64, 20),
                        mall.HasBuiltSection(Vector2Int.down) ? "S" : "ENTRY", floorTag);
                    GUI.Label(new Rect(area.xMax - 62f, area.center.y - 36f, 58, 20), "OFFICE >", floorTag);
                }
            }
            string hover = null;
            foreach (var slot in plan.Bays)
            {
                bool sideways = Mathf.Abs(slot.ShopOrigin.forward.x) > 0.5f;
                var dim = slot.Dimensions;
                var size = (sideways ? new Vector2(dim.y, dim.x) : dim) * scale - Vector2.one * 3f;
                if (slot.KioskOnly)
                    size = new Vector2(26f, 19f);
                var box = new Rect(Point(slot.ShopOrigin.position) - size * 0.5f, size);
                bool eligible = plan.Occupant(slot) == null && !slot.IsOccupied && slot.Allows(plan.Offer.Template.Kind);
                bool over = box.Contains(Event.current.mousePosition);
                if (over && !eligible)
                    hover = plan.Occupant(slot) ?? BayDescription(slot);
                if (eligible && GUI.Button(box, GUIContent.none, GUIStyle.none))
                    plan.Highlight(slot);
                if (!paint)
                    continue;

                bool selected = plan.Selected == slot;
                Paint(box, selected ? Brass : !eligible ? Occupied : over ? Mint : Paper);
                if (selected) GUI.Label(box, "+", floorCode);
                if (!slot.KioskOnly)
                {
                    Door(slot.Frontage);
                    if (slot.SideFrontage != null)
                        Door(slot.SideFrontage);
                }

                void Door(Transform front)
                {
                    bool vertical = Mathf.Abs(front.forward.x) > 0.5f;
                    var bar = vertical ? new Vector2(5f, 14f) : new Vector2(14f, 5f);
                    var mark = Point(front.position + front.forward * (3f / scale));
                    Paint(new Rect(mark - bar * 0.5f, bar), Tile);
                }
            }
            return hover;

            Vector2 Point(Vector3 world) => area.center +
                new Vector2(world.x - plan.Center.x, plan.Center.z - world.z) * scale;
        }

        private bool PlanButton(Rect box, string label, bool primary = false)
        {
            if (Event.current.type == EventType.Repaint)
            {
                bool hover = box.Contains(Event.current.mousePosition);
                Paint(box, primary ? hover ? Paper : Mint : hover ? Occupied : Tile);
                GUI.Label(box, label, primary ? floorPrimary : floorButton);
            }
            return GUI.Button(box, GUIContent.none, GUIStyle.none);
        }

        private static GUIStyle Centered(int size, Color color)
        {
            var style = Style(size, FontStyle.Bold, color);
            style.alignment = TextAnchor.MiddleCenter;
            return style;
        }

        private static void DrawStoreIcon(float x, float y)
        {
            Paint(new Rect(x + 2, y + 8, 24, 14), Mint);
            Paint(new Rect(x + 6, y + 11, 8, 7), Night);
            Paint(new Rect(x + 17, y + 11, 6, 11), Night);
            for (int i = 0; i < 5; i++)
                Paint(new Rect(x + i * 6, y, 5, 8), i % 2 == 0 ? Brass : Cream);
        }

        private static string BayDescription(ShopSlot bay) => bay.Use switch
        {
            ShopBayUse.Kiosk => "Kiosk bay",
            ShopBayUse.Cafe => "Food court bay",
            ShopBayUse.Anchor => "Anchor bay",
            _ when bay.SideFrontage != null => "Corner shop  ·  Two entrances",
            _ => "Retail shop  ·  One entrance"
        };
    }
}

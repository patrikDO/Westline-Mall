using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private static readonly Color PlanFloor = new(0.27f, 0.46f, 0.45f);
        private static readonly Color PlanShop = new(0.82f, 0.78f, 0.66f);
        private static readonly Color PlanCorner = new(0.95f, 0.87f, 0.70f);
        private static readonly Color PlanCafe = new(0.93f, 0.62f, 0.36f);

        private void DrawExpansion(float width, float height)
        {
            var gate = mall.TargetExpansion;
            var kind = mall.ExpansionSelection;
            bool courtyard = kind == ExpansionKind.Courtyard;
            string cost = MallPrototype.Money(mall.OfferedExpansionPriceCents);
            string build = !mall.ExpansionPermitted ? "Expansion suspended for unpaid bills" :
                mall.CashCents >= mall.OfferedExpansionPriceCents ? $"E  Build section  ·  {cost}" : $"Need {cost} to build this section";
            string detail = courtyard ? "12 shops around a skylit courtyard" : kind switch
            {
                ExpansionKind.FoodCourt => "8 food stalls and 32 seats",
                ExpansionKind.Anchor => "One full-block store",
                ExpansionKind.PlayCenter => "Rides and Orbit Toss  ·  Win prizes",
                ExpansionKind.ExpoHall => "A technology event venue with no lease bays",
                ExpansionKind.TransitLobby => ShuttleCoverage(gate.Destination),
                _ => "12 shop bays, including four corners"
            };
            string type = kind switch
            {
                ExpansionKind.FoodCourt => "FOOD COURT",
                ExpansionKind.Anchor => "BIG BOX STORE",
                ExpansionKind.PlayCenter => "PLAY CENTER",
                ExpansionKind.ExpoHall => "EXPO HALL",
                ExpansionKind.TransitLobby => "SHUTTLE STATION",
                _ => "RETAIL"
            };
            string heading = courtyard ? "COURTYARD" : $"{type}  /  {gate.DestinationLabel}";
            string options = mall.CanSelectAnchor ? "Q  Extend    T  Big box    R  Food    Y  Play    U  Expo" :
                mall.CanSelectFoodCourt ? "Q  Extend    T  Big box (Tier 3)    R  Food    Y  Play" :
                "Q  Extend    T  Big box (Tier 3)";
            if (mall.CanSelectCourtyard)
                options += "   C  Courtyard";
            if (mall.CanSelectTransit)
                options += "   I  Shuttle";
            string upkeep = $"Daily section cost  ·  {MallPrototype.Money(mall.ExpansionUpkeep(kind))}";
            string links = ExpansionConnections(gate);
            const float panelWidth = 458f;
            if (InteractionWidth(width, panelWidth) < panelWidth)
            {
                Panel(width, height, heading, build, $"{detail}\n{links}", options, upkeep);
                return;
            }

            const float textWidth = panelWidth - 150f;
            float linksHeight = MeasureLine(links, controlsStyle, textWidth, 22f);
            float optionsHeight = MeasureLine(options, controlsStyle, textWidth, 21f);
            var panel = InteractionFrame(width, height, panelWidth, 124f + linksHeight + optionsHeight);
            Paint(panel, Ink);
            Paint(new Rect(panel.x, panel.y, 4f, panel.height), Mint);
            var plan = new Rect(panel.x + 17f, panel.y + 15f, 100f, 100f);
            DrawExpansionPlan(plan, gate, courtyard, kind);
            float left = panel.x + 134f;
            GUI.Label(new Rect(left, panel.y + 12f, textWidth, 21f), heading, caption);
            GUI.Label(new Rect(left, panel.y + 40f, textWidth, 25f), build, action);
            GUI.Label(new Rect(left, panel.y + 69f, textWidth, 22f), detail, caption);
            GUI.Label(new Rect(left, panel.y + 90f, textWidth, 22f), upkeep, caption);
            GUI.Label(new Rect(left, panel.y + 111f, textWidth, linksHeight), links, controlsStyle);
            if (optionsHeight > 0f)
                GUI.Label(new Rect(left, panel.y + 115f + linksHeight, textWidth, optionsHeight), options, controlsStyle);
        }

        private string ExpansionConnections(MallExpansionGate gate)
        {
            string names = mall.BlockId(gate.Section);
            foreach (var direction in RouteDirections)
            {
                var neighbor = gate.Destination + direction;
                if (neighbor != gate.Section && mall.HasBuiltSection(neighbor))
                    names += $"  /  {mall.BlockId(neighbor)}";
            }
            return $"Connects to {names}";
        }

        private string ShuttleCoverage(Vector2Int cell)
        {
            int count = mall.TransitNeighborShops(cell);
            return count == 0 ? "Needs shops in a connected wing" : $"{count} {(count == 1 ? "shop" : "shops")} in connecting wings";
        }

        private void DrawExpansionPlan(Rect area, MallExpansionGate gate, bool courtyard, ExpansionKind kind)
        {
            Paint(area, PlanFloor);
            if (courtyard)
            {
                Bay(37, 8, 26, 84, new Color(0.47f, 0.69f, 0.65f));
                for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                {
                    Bay(2 + x * 75, 2 + y * 75, 21, 21, PlanCorner);
                    Bay(24 + x * 41, 2 + y * 84, 11, 12, PlanShop);
                    Bay(2 + x * 84, 24 + y * 41, 12, 11, PlanShop);
                }
            }
            else if (kind == ExpansionKind.FoodCourt)
            {
                for (int side = 0; side < 2; side++)
                for (int half = 0; half < 2; half++)
                {
                    Bay(4 + side * 84, 9 + half * 61, 8, 21, PlanCafe);
                    Bay(9 + half * 61, 4 + side * 84, 21, 8, PlanCafe);
                    for (int i = 0; i < 4; i++)
                        Bay(17 + side * 55 + i % 2 * 8, 17 + half * 55 + i / 2 * 9, 6, 4, PlanShop);
                }
            }
            else if (kind == ExpansionKind.Anchor)
            {
                Bay(3, 3, 94, 94, PlanCorner);
                for (int x = 0; x < 4; x++)
                for (int y = 0; y < 2; y++)
                    Bay(13 + x * 22, 12 + y * 47, 8, 29, PlanShop);
            }
            else if (kind == ExpansionKind.PlayCenter)
            {
                Bay(58, 17, 28, 20, PlanCafe);
                Bay(63, 23, 18, 11, PlanCorner);
                Bay(58, 38, 28, 4, Mint);
            }
            else if (kind == ExpansionKind.ExpoHall)
            {
                Bay(13, 17, 28, 14, PlanCorner);
                Bay(14, 18, 26, 4, PlanCafe);
                for (int spot = 0; spot < 3; spot++)
                    Bay(18 + spot * 7, 35, 4, 4, Mint);
                Bay(21, 60, 11, 6, PlanShop);
            }
            else if (kind == ExpansionKind.TransitLobby)
            {
                Bay(58, 24, 28, 18, PlanShop);
                Bay(66, 28, 12, 23, Mint);
                Bay(62, 40, 3, 14, PlanCafe);
                Bay(79, 40, 3, 14, PlanCafe);
            }
            else
            {
                for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                {
                    Bay(14 + x * 52, 14 + y * 52, 20, 20, PlanCorner);
                    Bay(2 + x * 85, 14 + y * 52, 11, 20, PlanShop);
                    Bay(14 + x * 52, 2 + y * 85, 20, 11, PlanShop);
                }
            }

            Bay(45, 0, 10, 4, Muted);
            Bay(45, 96, 10, 4, Muted);
            Bay(0, 45, 4, 10, Muted);
            Bay(96, 45, 4, 10, Muted);
            foreach (var direction in RouteDirections)
            {
                var neighbor = gate.Destination + direction;
                if (!mall.HasBuiltSection(neighbor))
                    continue;
                float span = neighbor == MallLayout.OfficeGrid ? 12f : 30f;
                float w = direction.x == 0 ? span : 6f;
                float h = direction.x == 0 ? 6f : span;
                Bay(50f + direction.x * 47f - w / 2f, 50f - direction.y * 47f - h / 2f, w, h,
                    neighbor == gate.Section ? Cream : Mint);
            }

            void Bay(float x, float y, float w, float h, Color color) =>
                Paint(new Rect(area.x + x, area.y + y, w, h), color);
        }
    }
}

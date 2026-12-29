using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private static readonly Vector2Int[] OfficeLinks = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
        private readonly HashSet<Vector2Int> mapCells = new();
        private readonly HashSet<Vector2Int> routeCells = new();
        private readonly Dictionary<Vector2Int, Vector2Int> routeParents = new();
        private readonly Queue<Vector2Int> routeFrontier = new();
        private readonly MallWalkRoute mapWalkRoute = new();
        private static readonly Vector2Int[] RouteDirections =
            { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        private Vector2Int routeStart;
        private Vector2Int routeEnd;
        private bool hasRouteCalculation;
        private MallMinimap minimap;
        private GUIStyle mapTitle, mapBadge, mapKey, mapNote;
        private int mapWest;
        private int mapEast;
        private int mapSouth;
        private int mapNorth;

        private static float MapPanelWidth(float width) => width < 820f ? 190f : 248f;

        private void OnDestroy() => minimap?.Dispose();

        private void DrawMap(float width, float topLimit, float availableBottom)
        {
            if (!mall.MapVisible) return;
            float bottom = availableBottom - 12f;
            float w = MapPanelWidth(width);
            float h = Mathf.Min(w + 2f, bottom - topLimit);
            if (h < 75f) return;
            if (minimap == null || minimap.Revision != mall.MapRevision)
            {
                minimap?.Dispose();
                minimap = mall.BuildMinimap();
                RefreshMapCells();
            }

            var frame = new Rect(width - w - 24f, bottom - h, w, h);
            var view = new Rect(frame.x + 5, frame.y + 31, w - 10, h - 65);
            var player = minimap.Point(mall.PlayerPosition);
            var cell = mall.MapCellAt(mall.PlayerPosition);
            var here = minimap.ShopAt(player) ?? mall.BlockName(cell);
            string id = mall.BlockId(cell);
            mapTitle ??= Style(14, FontStyle.Bold, Cream);
            mapBadge ??= Centered(12, Night);
            mapKey ??= Style(11, FontStyle.Bold, Muted);
            mapNote ??= Style(13, FontStyle.Bold, Mint);
            Rounded(frame, Ink, 9);
            float x = frame.x + 11f;
            if (cell != MallLayout.OfficeGrid)
            {
                var tag = new Rect(x, frame.y + 6f, 36f, 19f);
                Rounded(tag, Mint, 4);
                GUI.Label(tag, id, mapBadge);
                x += 43f;
            }
            MapText(new Rect(x, frame.y + 1, frame.xMax - x - 40f, 29f), here, mapTitle, 14);
            DrawRouteArrow(new Vector2(frame.xMax - 29f, frame.y + 16f), 0f);
            GUI.Label(new Rect(frame.xMax - 20, frame.y + 1, 18, 29), "N", mapKey);

            var dispute = mall.NextDispute;
            var fault = mall.NextRoboticsIssue;
            var report = mall.NextSecurityReport;
            bool tracking = mall.TryGetMapDestination(out var destination, out var label) && (!mall.NightActive || mall.NightRoute);
            bool turn = mall.ReadWayfinding(mapWalkRoute, tracking ? destination : null,
                out float angle, out float distance);
            Paint(view, new Color(0.045f, 0.095f, 0.12f));
            DrawLocalPlan(view, player, cell, tracking ? destination : null, dispute, fault, report);

            float y = frame.yMax - 32f;
            string detail = mall.IncomingRunners > 0 ? "Gold diamonds  ·  Incoming" :
                mall.DefendingDuck ? "Gold  ·  Protect the duck" :
                mall.NightActive && !tracking ? "Red dots  ·  Mutants" : tracking ? distance < 0f ? label : $"{label}  ·  {Mathf.RoundToInt(distance)} m" :
                mall.ActiveThief is { } suspect ? $"Thief  ·  {suspect.Target.Shop.ShopName}" :
                mall.SafeActive ? $"Safe  ·  {mall.BlockId(mall.MapCellAt(mall.SafePoint))}  ·  {mall.SafeSeconds}s" :
                dispute != null ? "Dispute  ·  Office" : fault != null ? $"Robot  ·  {fault.Shop.ShopName}" :
                report != null ? $"Report  ·  {report.Shop.ShopName}" : null;
            if (detail != null)
            {
                MapText(new Rect(frame.x + 11f, y, w - (turn ? 44f : 22f), 28f), detail, mapNote, 13);
                if (turn) DrawRouteArrow(new Vector2(frame.xMax - 19f, y + 14f), angle);
            }
            else
            {
                float step = (w - 12f) / 3f;
                Legend(0, "Leased", MallMinimap.Leased);
                Legend(1, "Vacant", MallMinimap.Vacant);
                Legend(2, "Kiosk", Mint);
                void Legend(int i, string key, Color tint)
                {
                    float left = frame.x + 9f + i * step;
                    if (i == 2) Diamond(new Vector2(left + 4, y + 14), tint);
                    else Rounded(new Rect(left, y + 10, 9, 9), tint, 2);
                    GUI.Label(new Rect(left + 13, y, step - 10, 28), key, mapKey);
                }
            }
        }

        private static void MapText(Rect rect, string text, GUIStyle style, int size)
        {
            var content = new GUIContent(text);
            style.fontSize = size;
            while (style.fontSize > 10 && style.CalcSize(content).x > rect.width) style.fontSize--;
            style.clipping = TextClipping.Clip;
            GUI.Label(rect, content, style);
        }

        private void DrawLocalPlan(Rect view, Vector2 player, Vector2Int cell, Vector3? target,
            MallTenant dispute, MallTenant fault, MallTenant report)
        {
            const float span = MallLayout.SectionSize;
            Vector2 size = view.size;
            float scale = size.x / 69f;
            Vector2 half = size * 0.5f;
            var center = new Vector2(Follow(player.x, mapWest, mapEast, half.x),
                Follow(player.y, mapSouth, mapNorth, half.y));
            var screen = new Rect(view.x + 6f, view.y + 6f, size.x - 12f, size.y - 12f);
            float side = span * scale;
            // Never scale the neighborhood down to fit distant expansions.
            for (int z = cell.y - 1; z <= cell.y + 1; z++)
            for (int x = cell.x - 1; x <= cell.x + 1; x++)
            {
                var key = new Vector2Int(x, z);
                if (!mapCells.Contains(key)) continue;
                var tile = new Rect(Position((Vector2)key * span) - Vector2.one * (side * 0.5f), Vector2.one * side);
                if (!tile.Overlaps(view)) continue;
                var cropped = Rect.MinMaxRect(Mathf.Max(tile.x, view.x), Mathf.Max(tile.y, view.y),
                    Mathf.Min(tile.xMax, view.xMax), Mathf.Min(tile.yMax, view.yMax));
                var uv = new Rect((cropped.x - tile.x) / side, (tile.yMax - cropped.yMax) / side,
                    cropped.width / side, cropped.height / side);
                GUI.DrawTextureWithTexCoords(cropped, minimap.Floor(key), uv);
                if (mall.PostCounterAt(key,out var scan))
                {
                    var p=World(scan);
                    if (view.Contains(p-new Vector2(9,8)) && view.Contains(p+new Vector2(9,8)))
                    {
                        Rounded(new Rect(p.x-9,p.y-8,18,16),Night,4);
                        ParcelIcon(p.x,p.y,StarGold,Night,.63f);
                    }
                }
                if (mall.FindBooth(key,out var booth))
                {
                    var point=World(booth);
                    if (view.Contains(point-new Vector2(10,7)) && view.Contains(point+new Vector2(10,7)))
                    {
                        Rounded(new Rect(point.x-10,point.y-7,20,14),Night,4);
                        Ticket(point.x,point.y,.536f,StarGold,Night);
                    }
                }
            }

            foreach (var gate in minimap.Gates)
            {
                if (gate.IsLinked) continue;
                Vector2 p = World(gate.transform.position);
                if (!screen.Contains(p)) continue;
                bool expand = gate == mall.TargetExpansion;
                var bar = gate.Direction.x == 0 ? new Vector2(13, 3) : new Vector2(3, 13);
                Rounded(new Rect(p - bar / 2, bar), expand ? Brass : Mint, 1);
                if (expand)
                    Paint(new Rect(p.x - bar.y / 2, p.y - bar.x / 2, bar.y, bar.x), Brass);
            }
            foreach (var pad in minimap.Kiosks)
            {
                var p = World(pad.transform.position);
                if (screen.Contains(p)) Diamond(p, !pad.Built ? Muted : pad.Slot.IsOccupied ? Mint : MallMinimap.Vacant);
            }
            foreach (var machine in minimap.Vending)
            {
                var p = World(machine.transform.position);
                if (!screen.Contains(p)) continue;
                Rounded(new Rect(p.x - 3, p.y - 4, 6, 8), Night, 1);
                Paint(new Rect(p.x - 2, p.y - 3, 4, 6), new Color(1f, 0.53f, 0.40f));
            }
            if (mall.Magnet)
            {
                var drops=mall.CoinPoints;
                for(int i=0;i<drops.Count;i++)
                {
                    var point=World(drops[i]);
                    if (!screen.Contains(point)) continue;
                    Rounded(new Rect(point.x-4,point.y-4,8,8),Night,4);
                    Rounded(new Rect(point.x-3,point.y-3,6,6),StarGold,3);
                    Paint(new Rect(point.x-.7f,point.y-2,1.4f,4),Night);
                }
            }
            if (mall.RallyRunning)
            {
                foreach (var card in mall.Club)
                {
                    if (!card.InMall || card.Full || card.Guest.Shop==null) continue;
                    var at=World(card.Guest.transform.position);
                    if (!screen.Contains(at)) continue;
                    var tint=card.Cheered ? Mint : ClubGold;
                    Rounded(new Rect(at.x-5,at.y-5,10,9),Night,3);
                    Rounded(new Rect(at.x-4,at.y-4,8,6),tint,2);
                    Rounded(new Rect(at.x-6,at.y+1,12,2),tint,1);
                }
            }
            Pin(Position(minimap.OfficeDesk), dispute != null ? Brass : Mint);
            if (report != null) Pin(World(report.Bay.ShopOrigin.position), new Color(1f, 0.43f, 0.38f));
            if (fault != null) Pin(World(fault.Bay.ShopOrigin.position), new Color(0.45f, 0.84f, 1f));

            Patrol(mall.PatrolPosition, AlphaBlue);
            Patrol(mall.ReliefPosition, BravoGreen);
            Patrol(mall.ResponderPosition, Brass);
            if (mall.BiscuitPosition is { } dog)
            {
                var p=World(dog);
                if (screen.Contains(p) && (p-Position(player)).sqrMagnitude>10*10)
                    PawPrint(p.x,p.y,.46f,mall.BagInMouth ? ClubGold : Cream,Night);
            }
            var cursor = Position(player);
            if (target is { } destination)
            {
                var corners = mapWalkRoute.Corners;
                Vector2 from = cursor;
                for (int i = 1; i < corners.Count; i++)
                {
                    Vector2 to = World(corners[i]);
                    RouteSegment(from, to, screen, Brass);
                    from = to;
                }
                Pin(World(destination), Brass);
            }
            foreach (var vial in mall.Vials)
            {
                var p = World(vial.Point);
                if (!screen.Contains(p)) continue;
                Rounded(new Rect(p.x-6,p.y-6,12,12),Night,4);
                var tint = vial.Left < 2.5f ? Brass : Mint;
                Paint(new Rect(p.x-4,p.y-1.5f,8,3),tint);
                Paint(new Rect(p.x-1.5f,p.y-4,3,8),tint);
            }
            if (mall.DefendingDuck)
            {
                Pin(World(mall.DuckPosition), Brass);
                for (int i=0; i<mall.IncomingRunners; i++)
                {
                    var p = World(mall.RunnerWarning(i));
                    if (screen.Contains(p)) Diamond(p, Brass);
                }
            }
            if (mall.SafeActive)
            {
                var p = World(mall.SafePoint);
                if (screen.Contains(p)) Diamond(p, Brass);
            }
            Vector2? seller = null, protectedModel = null;
            Color hostile = new(1f,.26f,.22f);
            foreach (var unit in mall.Hostiles)
            {
                if (unit == null || unit.Out) continue;
                var point = World(unit.transform.position);
                if (unit.SellingWarranty) seller = point;
                else if (unit.Coverage > 0) protectedModel = point;
                else Pin(point, hostile);
            }
            if (seller is { } source && protectedModel is { } buyer)
            {
                RouteSegment(source, buyer, screen, AlphaBlue);
                if (screen.Contains(buyer))
                {
                    Rounded(new Rect(buyer.x-8,buyer.y-8,16,16),AlphaBlue,8);
                    Pin(buyer,hostile);
                }
                if (screen.Contains(source))
                {
                    var matrix = GUI.matrix;
                    GUI.matrix = RotateHud(matrix, source, 45);
                    Paint(new Rect(source.x-6,source.y-6,12,12), Night);
                    Paint(new Rect(source.x-4,source.y-4,8,8), AlphaBlue);
                    GUI.matrix = matrix;
                }
            }
            if (mall.VaultActive)
            {
                var point = World(mall.VaultPoint);
                if (screen.Contains(point))
                {
                    Rounded(new Rect(point.x-8,point.y-8,16,16),Night,3);
                    Rounded(new Rect(point.x-6,point.y-6,12,12),Brass,2);
                    Rounded(new Rect(point.x-4,point.y-4,8,8),Night,4);
                    Paint(new Rect(point.x-1,point.y-3,2,4),Cream);
                }
                var exit = World(mall.VaultExit);
                if (screen.Contains(exit)) Diamond(exit,Brass);
            }
            if (mall.ActiveThief is { } suspect)
            {
                var point = World(suspect.Position);
                if (screen.Contains(point))
                {
                    var oldMatrix = GUI.matrix;
                    GUI.matrix = RotateHud(oldMatrix, point, 45f);
                    Paint(new Rect(point.x - 5, point.y - 5, 10, 10), new Color(1f, .29f, .19f));
                    Paint(new Rect(point.x - 3, point.y - 3, 6, 6), Color.black);
                    GUI.matrix = oldMatrix;
                }
            }
            var old = GUI.matrix;
            GUI.matrix = RotateHud(old, cursor, minimap.Bearing(mall.PlayerHeading));
            GUI.DrawTexture(new Rect(cursor.x - 32, cursor.y - 32, 64, 64), minimap.Marker);
            GUI.matrix = old;

            float Follow(float axis, int min, int max, float radius)
            {
                float low = (min - 0.5f) * span - 5f + radius / scale;
                float high = (max + 0.5f) * span + 5f - radius / scale;
                return low < high ? Mathf.Clamp(axis, low, high) : (low + high) * 0.5f;
            }
            Vector2 Position(Vector2 point) => view.center + new Vector2(point.x - center.x, center.y - point.y) * scale;
            Vector2 World(Vector3 point) => Position(minimap.Point(point));
            void Patrol(Vector3? position, Color color)
            {
                if (!position.HasValue) return;
                var p = World(position.Value);
                if (!screen.Contains(p)) return;
                Rounded(new Rect(p.x - 4.5f, p.y - 5, 9, 10), Night, 2);
                Rounded(new Rect(p.x - 3, p.y - 3.5f, 6, 7), color, 1);
                Paint(new Rect(p.x - 2, p.y - 1, 4, 2), Night);
            }
            void Pin(Vector2 point, Color color)
            {
                if (!screen.Contains(point)) return;
                Rounded(new Rect(point.x - 6, point.y - 6, 12, 12), Night, 6);
                Rounded(new Rect(point.x - 4, point.y - 4, 8, 8), color, 4);
            }
        }

        // Clip in HUD coordinates before rotating. Rotated IMGUI groups clip in
        // transformed space and can spill outside the map at non-unit HUD scales.
        private static void RouteSegment(Vector2 from, Vector2 to, Rect bounds, Color color)
        {
            var delta = to - from;
            float start = 0f, end = 1f;
            if (!Clip(from.x, delta.x, bounds.xMin, bounds.xMax) ||
                !Clip(from.y, delta.y, bounds.yMin, bounds.yMax)) return;
            from += delta * start;
            delta *= end - start;

            bool Clip(float p, float step, float min, float max)
            {
                if (Mathf.Abs(step) < 0.001f) return p >= min && p <= max;
                float a = (min - p) / step, b = (max - p) / step;
                start = Mathf.Max(start, Mathf.Min(a, b));
                end = Mathf.Min(end, Mathf.Max(a, b));
                return end > start;
            }
            var old = GUI.matrix;
            GUI.matrix = RotateHud(old, from, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            Paint(new Rect(from.x - 1f, from.y - 2f, delta.magnitude + 2f, 4f), Night);
            Paint(new Rect(from.x - 1f, from.y - 1f, delta.magnitude + 2f, 2f), color);
            GUI.matrix = old;
        }

        private static Matrix4x4 RotateHud(Matrix4x4 matrix, Vector2 pivot, float angle) =>
            matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, angle), Vector3.one) * Matrix4x4.Translate(-pivot);

        private static void Diamond(Vector2 center, Color color)
        {
            var old = GUI.matrix;
            GUI.matrix = RotateHud(old, center, 45f);
            Paint(new Rect(center.x - 4, center.y - 4, 8, 8), Night);
            Paint(new Rect(center.x - 2.5f, center.y - 2.5f, 5, 5), color);
            GUI.matrix = old;
        }

        private void RefreshMapCells()
        {
            hasRouteCalculation = false;
            routeCells.Clear();
            mapCells.Clear();
            mapCells.Add(Vector2Int.zero);
            mapCells.Add(MallLayout.OfficeGrid);
            foreach (var cell in mall.ExpansionCells)
                mapCells.Add(cell);

            mapWest = mapEast = mapSouth = mapNorth = 0;
            foreach (var cell in mapCells)
            {
                mapWest = Mathf.Min(mapWest, cell.x);
                mapEast = Mathf.Max(mapEast, cell.x);
                mapSouth = Mathf.Min(mapSouth, cell.y);
                mapNorth = Mathf.Max(mapNorth, cell.y);
            }
        }

        private void UpdateMapRoute(Vector2Int start, Vector2Int end)
        {
            if (hasRouteCalculation && start == routeStart && end == routeEnd)
                return;
            hasRouteCalculation = true;
            routeStart = start;
            routeEnd = end;
            routeCells.Clear();
            routeParents.Clear();
            routeFrontier.Clear();
            if (!mapCells.Contains(start) || !mapCells.Contains(end))
                return;

            routeFrontier.Enqueue(start);
            routeParents.Add(start, start);
            while (routeFrontier.Count > 0)
            {
                var current = routeFrontier.Dequeue();
                if (current == end)
                {
                    for (var cell = end; cell != start; cell = routeParents[cell])
                        routeCells.Add(cell);
                    routeCells.Add(start);
                    return;
                }
                foreach (var direction in RouteDirections)
                {
                    var neighbor = current + direction;
                    if (mapCells.Contains(neighbor) && routeParents.TryAdd(neighbor, current))
                        routeFrontier.Enqueue(neighbor);
                }
            }
        }
    }
}

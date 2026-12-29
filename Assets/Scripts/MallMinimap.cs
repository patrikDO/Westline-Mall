using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal MallMinimap BuildMinimap() =>
            new(layout.Geometry, slots, leases, office.MeetingSpot.position, MapRevision);
    }

    // The mall has a single walkable storey. Rasterize its actual navigation floor once
    // per visible block, keeping doors, cubicles and corridors aligned with the route.
    internal sealed class MallMinimap
    {
        internal static readonly Color32 Leased = new(47, 142, 126, 255);
        internal static readonly Color32 Vacant = new(78, 100, 119, 255);
        private static readonly Color32 Aisle = new(174, 201, 193, 255);
        private static readonly Color32 Office = new(148, 181, 202, 255);
        private const float Size = MallLayout.SectionSize;
        private const int Density = 5;
        private const int Pixels = (int)Size * Density;
        private readonly Matrix4x4 worldToMall;
        private readonly Vector3[] vertices;
        private readonly int[] indices;
        private readonly Dictionary<Vector2Int, Texture2D> tiles = new();
        private readonly Dictionary<Vector2Int, List<int>> triangles = new();
        private readonly List<(Rect area, ShopSlot slot, string name)> shops = new();

        internal readonly int Revision;
        internal readonly MallKioskPad[] Kiosks;
        internal readonly MallVendingMachine[] Vending;
        internal readonly MallExpansionGate[] Gates;
        internal readonly Vector2 OfficeDesk;
        internal readonly Texture2D Marker;

        internal MallMinimap(Transform geometry, List<ShopSlot> slots, List<MallTenant> tenants,
            Vector3 desk, int revision)
        {
            Revision = revision;
            worldToMall = geometry.worldToLocalMatrix;
            OfficeDesk = Point(desk);
            Kiosks = geometry.GetComponentsInChildren<MallKioskPad>();
            Vending = geometry.GetComponentsInChildren<MallVendingMachine>();
            Gates = geometry.GetComponentsInChildren<MallExpansionGate>();
            Marker = CreateMarker();
            var names = new Dictionary<ShopSlot, string>();
            foreach (var tenant in tenants)
                names[tenant.Bay] = tenant.Shop.ShopName;
            foreach (var slot in slots)
            {
                if (slot.KioskOnly) continue;
                var extent = slot.Dimensions;
                if (Sideways(slot.ShopOrigin)) extent = new Vector2(extent.y, extent.x);
                var area = new Rect(Point(slot.ShopOrigin.position) - extent * 0.5f, extent);
                shops.Add((area, slot, names.TryGetValue(slot, out var name) ? name : "For lease"));
            }

            var mesh = NavMesh.CalculateTriangulation();
            vertices = mesh.vertices;
            indices = mesh.indices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = worldToMall.MultiplyPoint3x4(vertices[i]);
            // Include triangles on both sides of an open seam.
            for (int i = 0; i < indices.Length; i += 3)
            {
                var a = vertices[indices[i]];
                var b = vertices[indices[i + 1]];
                var c = vertices[indices[i + 2]];
                if (Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > 0.55f) continue;
                var min = Vector3.Min(a, Vector3.Min(b, c));
                var max = Vector3.Max(a, Vector3.Max(b, c));
                for (int z = Cell(min.z); z <= Cell(max.z); z++)
                for (int x = Cell(min.x); x <= Cell(max.x); x++)
                {
                    var cell = new Vector2Int(x, z);
                    if (!triangles.TryGetValue(cell, out var list))
                        triangles[cell] = list = new List<int>();
                    list.Add(i);
                }
            }
        }

        private static int Cell(float coordinate) => Mathf.FloorToInt(coordinate / Size + 0.5f);
        private bool Sideways(Transform t) => Mathf.Abs(worldToMall.MultiplyVector(t.forward).x) > 0.5f;
        private static Vector2 Flat(Vector3 v) => new(v.x, v.z);
        internal Vector2 Point(Vector3 world) => Flat(worldToMall.MultiplyPoint3x4(world));
        internal float Bearing(Vector3 forward)
        {
            var direction = worldToMall.MultiplyVector(forward);
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        internal string ShopAt(Vector2 position)
        {
            foreach (var shop in shops)
                if (shop.area.Contains(position)) return shop.name;
            return null;
        }

        internal Texture2D Floor(Vector2Int cell)
        {
            if (tiles.TryGetValue(cell, out var texture)) return texture;
            var origin = ((Vector2)cell - Vector2.one * 0.5f) * Size;
            var tile = new Rect(origin, Vector2.one * Size);
            var pixels = new Color32[Pixels * Pixels];
            var floor = cell == MallLayout.OfficeGrid ? Office : Aisle;
            if (triangles.TryGetValue(cell, out var faces))
                foreach (int i in faces)
                    FillTriangle(pixels, Pixel(i), Pixel(i + 1), Pixel(i + 2), floor);

            foreach (var (area, slot, _) in shops)
            {
                if (!area.Overlaps(tile)) continue;
                Color32 tint = slot.IsOccupied ? Leased : Vacant;
                Color32 fixture = Color.Lerp(tint, new Color(0.06f, 0.13f, 0.16f), 0.35f);
                var inset = Vector2.one * 0.34f;
                Fill(Rect.MinMaxRect(area.xMin + inset.x, area.yMin + inset.y,
                    area.xMax - inset.x, area.yMax - inset.y), tint, fixture);
                Door(slot.Frontage);
                if (slot.SideFrontage != null) Door(slot.SideFrontage);
            }
            texture = Upload(pixels, Pixels, "Minimap floor");
            tiles[cell] = texture;
            return texture;

            Vector2 Pixel(int i) => (Flat(vertices[indices[i]]) - origin) * Density;
            void Door(Transform door)
            {
                var size = Sideways(door) ? new Vector2(1.35f, 2.8f) : new Vector2(2.8f, 1.35f);
                Color32 light = new(230, 245, 227, 255);
                Fill(new Rect(Point(door.position) - size * 0.5f, size), light, light);
            }
            void Fill(Rect rect, Color32 open, Color32 solid)
            {
                var low = Vector2Int.RoundToInt((rect.min - origin) * Density);
                var high = Vector2Int.RoundToInt((rect.max - origin) * Density);
                for (int y = Mathf.Max(0, low.y); y < Mathf.Min(Pixels, high.y); y++)
                for (int x = Mathf.Max(0, low.x); x < Mathf.Min(Pixels, high.x); x++)
                {
                    int p = y * Pixels + x;
                    pixels[p] = pixels[p].a == 0 ? solid : open;
                }
            }
        }

        private static void FillTriangle(Color32[] pixels, Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            if (a.y > b.y) (a, b) = (b, a);
            if (b.y > c.y) (b, c) = (c, b);
            if (a.y > b.y) (a, b) = (b, a);
            for (int y = Edge(a.y); y < Edge(c.y); y++)
            {
                float row = y + 0.5f;
                float left = Cross(a, c, row);
                float right = row < b.y ? Cross(a, b, row) : Cross(b, c, row);
                if (left > right) (left, right) = (right, left);
                int end = Edge(right);
                for (int x = Edge(left); x < end; x++)
                    pixels[y * Pixels + x] = color;
            }

            static int Edge(float v) => Mathf.Clamp(Mathf.CeilToInt(v - 0.5f), 0, Pixels);
            static float Cross(Vector2 p, Vector2 q, float y) => p.x + (q.x - p.x) * ((y - p.y) / (q.y - p.y));
        }

        // A fixed screen-size arrow and sight cone stay legible at every map scale.
        private static Texture2D CreateMarker()
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs(x + 0.5f - size / 2) / 2f;
                float v = (y + 0.5f - size / 2) / 2f;
                float r = Mathf.Sqrt(u * u + v * v);
                Color32 color = default;
                if (u < v * 0.70f && r < 31f)
                    color = new Color32(255, 204, 82, (byte)(168 * (1f - r / 31f)));
                if (r < 10.5f) color = new Color32(255, 255, 231, 255);
                if (r < 9f) color = new Color32(12, 31, 42, 255);
                if (v <= 7.6f - u * 2f && v > -2.5f - u * 0.52f)
                    color = new Color32(255, 198, 56, 255);
                pixels[y * size + x] = color;
            }
            return Upload(pixels, size, "Player bearing");
        }

        private static Texture2D Upload(Color32[] colors, int size, string name)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return texture;
        }

        internal void Dispose()
        {
            foreach (var tile in tiles.Values) Object.Destroy(tile);
            Object.Destroy(Marker);
        }
    }
}

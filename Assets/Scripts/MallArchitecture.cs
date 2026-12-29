using System.Collections.Generic;
using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal static class MallArchitecture
    {
        public const float FixtureLightIntensity = 0.43f;
        internal static readonly Color FixtureLightColor = new(1f, 0.89f, 0.72f);
        private const float GateWidth = 6.8f;
        internal const float CrossWidth = 18f;
        internal const float BenchRadius = 22.25f;
        internal const float KioskRadius = 12.65f;
        internal const float VendingRadius = 17.55f;
        private const float ShopWallHeight = 5.14f;
        private const float ShopWallThickness = 0.26f;
        private const float ConcourseCeiling = 7.4f;
        private const float SkylightHeight = 9f;
        internal const float RetailCeilingHeight = 5.75f;
        internal const float RaisedCeilingHeight = 8.40f;

        internal sealed class RetailRoof
        {
            public Transform Panels;
            public Transform Pendants;
            public GameObject Cameras;
            public readonly List<Transform> Walls = new();
            public readonly List<Transform> Caps = new();
            public bool Raised { get; private set; }
            public bool CamerasFitted => Cameras.activeSelf;

            public void Raise()
            {
                if (Raised)
                    return;
                Raised = true;
                float lift = RaisedCeilingHeight - RetailCeilingHeight;
                Panels.localPosition += Vector3.up * lift;
                foreach (var cap in Caps)
                    cap.localPosition += Vector3.up * lift;
                foreach (var wall in Walls)
                {
                    wall.localPosition += Vector3.up * (lift * 0.5f);
                    wall.localScale += Vector3.up * lift;
                }
                Pendants.gameObject.SetActive(true);
            }

            public void FitCameras() => Cameras.SetActive(true);
        }

        public static MallExpansionGate[] Build(Transform geometry, MallArt art, Vector2Int grid, float size, ExpansionKind kind,
            RetailRoof roof, Vector2Int approach, bool exhibitionOnLeft, out Light[] fixtureLights,
            out OfficeSign sign)
        {
            bool courtyard = kind == ExpansionKind.Courtyard;
            string section = courtyard ? "COURTYARD" : MallLayout.Label(grid);
            bool foodCourt = kind == ExpansionKind.FoodCourt;
            bool anchor = kind == ExpansionKind.Anchor;
            bool playCenter = kind == ExpansionKind.PlayCenter;
            bool expoHall = kind == ExpansionKind.ExpoHall;
            bool transit = kind == ExpansionKind.TransitLobby;
            bool cross = !courtyard && kind == ExpansionKind.Retail;
            float halfSize = size / 2f;
            float ceiling = courtyard || anchor || expoHall ? ConcourseCeiling : RetailCeilingHeight;
            float perimeterHeight = courtyard ? SkylightHeight : ceiling + 0.24f;
            Block(geometry, "Continuous terrazzo floor", new(0, -0.14f, 0),
                new(size, 0.28f, size), art.Floor, true);

            if (courtyard)
            {
                BuildCourtyardCeiling(geometry, art, size);
                BuildCourtyardBays(geometry, art, section, halfSize);
                MallCommunityCalendar.Build(geometry, art);
                MallKioskPad.Build(geometry, art, grid, courtyard: true);
            }
            else
            {
                var panels = roof == null ? geometry : roof.Panels = Group(geometry, "Retail ceiling panels", Vector3.zero);
                if (!anchor) BuildConcourseCeiling(panels, art, size, ceiling, cross || foodCourt ? CrossWidth : 9f);
                if (foodCourt)
                    BuildFoodCourt(geometry, art, section, halfSize);
                else if (anchor)
                    BuildAnchorBay(geometry, art, section, approach, size);
                else if (playCenter)
                    MallPlayCenter.Build(geometry, art, approach);
                else if (expoHall)
                    MallExpoHall.Build(geometry, art, grid, approach, exhibitionOnLeft);
                else if (transit)
                    MallTransitLobby.Build(geometry, art, grid, approach);
                else if (cross)
                {
                    BuildCrossBays(geometry, art, section, halfSize, ceiling, roof);
                    BuildPendants(geometry, art, roof);
                    BuildRetailAisles(geometry, art, grid);
                }
            }

            if (foodCourt)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Block(geometry,"Aisle edge",new(s*9, .007f, 0),new(.12f,.012f,size),art.Teal);
                    Block(geometry,"Aisle edge",new(0,.007f,s*9),new(size,.012f,.12f),art.Teal);
                }
            }
            else if (!cross && !anchor)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Block(geometry, "Terrazzo border", new(side * 3.18f, 0.006f, 0),
                        new(0.11f, 0.012f, size), art.Teal);
                    Block(geometry, "Promenade border", new(0, 0.007f, side * 3.18f),
                        new(size, 0.014f, 0.11f), art.Teal);
                    Planter(geometry, art, new(side * 3.65f, 0, -3.75f));
                    Planter(geometry, art, new(side * 3.65f, 0, 3.75f));
                    Bench(geometry, art, new(side * 8.8f, 0, 3.85f), 0f);
                }
            }

            sign = new OfficeSign(roof?.Panels ?? geometry, art, courtyard ? SkylightHeight : anchor ? ceiling : ceiling - 0.18f);
            if (grid == Vector2Int.zero)
            {
                MallPromotionDisplay.Build(geometry, art, -11.5f, 0f, roof);
                MallPromotionDisplay.Build(geometry, art, 11.5f, 180f, roof);
            }

            var lights = new List<Light>(5) { FillLight(geometry, new(0, 4.25f, 0), 15f) };
            for (int side = -1; side <= 1; side += 2)
            {
                if (cross)
                {
                    lights.Add(FillLight(geometry, new(side * 14f, 4.25f, 0), 15f));
                    lights.Add(FillLight(geometry, new(0, 4.25f, side * 14f), 15f));
                }
                else
                {
                    lights.Add(FillLight(geometry, new(side * 13.5f, 4.25f, 13.5f), 22f));
                    lights.Add(FillLight(geometry, new(side * 13.5f, 4.25f, -13.5f), 22f));
                }
            }
            fixtureLights = lights.ToArray();

            return new[]
            {
                Gate(geometry, art, grid, Vector2Int.up, "NORTH", 0f, halfSize, ceiling, perimeterHeight, roof),
                Gate(geometry, art, grid, Vector2Int.down, "SOUTH", 180f, halfSize, ceiling, perimeterHeight, roof),
                Gate(geometry, art, grid, Vector2Int.left, "WEST", -90f, halfSize, ceiling, perimeterHeight, roof),
                Gate(geometry, art, grid, Vector2Int.right, "EAST", 90f, halfSize, ceiling, perimeterHeight, roof)
            };
        }

        private static void BuildRetailAisles(Transform geometry, MallArt art, Vector2Int cell)
        {
            MallPromenade.Mosaic(geometry,art,cell);
            // Each arm has a narrow central island and two uninterrupted walking lanes.
            for (int i = 0; i < 4; i++)
            {
                var arm = Group(geometry, "Promenade " + (i + 1), Vector3.zero, (i + 1) * 90f);
                MallKioskPad.Build(arm, art, cell, i + 1);
                if (i < 2)
                    MallVendingMachine.Build(arm, art);
                var details = Group(arm, "Island inlay", Vector3.zero);
                Block(details, "Bench apron", new(0, 0.013f, BenchRadius), new(2.54f, 0.022f, 4.82f), art.Wood);
                Block(details, "Inset stone", new(0, 0.026f, BenchRadius), new(2.41f, 0.012f, 4.68f), art.Plaster);
                Block(details, "Shared back", new(0, 0.64f, BenchRadius), new(0.17f, 0.92f, 3.19f), art.Teal, true);
                Block(details, "Oak cap", new(0, 1.1f, BenchRadius), new(0.21f, 0.09f, 3.24f), art.Wood);
                for (int s = -1; s <= 1; s += 2)
                {
                    float edge = CrossWidth * 0.5f - 0.82f;
                    float length = MallLayout.StarterSize * 0.5f - edge;
                    Block(details, "Promenade edging", new(s * edge, 0.005f, edge + length / 2f),
                        new(0.135f, 0.012f, length), art.Teal);
                    Block(details, "Fine brass border", new(s * (edge - 0.19f), 0.006f, edge + length / 2f),
                        new(0.044f, 0.013f, length), art.Mustard);
                    Bench(arm, art, new(s * 0.48f, 0, BenchRadius), -s * 90f);
                    Block(details, "Seat end", new(0, 0.38f, BenchRadius + s * 1.5f), new(1.64f, 0.72f, 0.18f), art.Ink, true);
                }
                MallPromenade.Garden(details,art,i);
                art.BatchFixtures(details, releaseWithScope: true);
            }
        }

        private static void Bench(Transform parent, MallArt art, Vector3 position, float yaw)
        {
            var bench = Group(parent, "Oak bench", position, yaw);
            Block(bench, "Seat", new(0, 0.46f, 0), new(2.7f, 0.13f, 0.62f), art.Wood, true);
            for (int slat = -1; slat <= 1; slat++)
                Block(bench, "Seat slat", new(0, 0.531f, slat * 0.19f), new(2.68f, 0.027f, 0.174f), art.Wood);
            for (int side = -1; side <= 1; side += 2)
                Block(bench, "Bench foot", new(side * 1.02f, 0.2f, 0), new(0.16f, 0.4f, 0.54f), art.Ink, true);
            MallCustomerSeat.BuildBenchSeat(bench);
            art.BatchFixtures(bench, releaseWithScope: true);
        }

        private static void BuildPendants(Transform geometry, MallArt art, RetailRoof roof)
        {
            roof.Pendants = Group(geometry, "High concourse pendants", Vector3.zero);
            roof.Cameras = Group(roof.Pendants, "Passive security cameras", Vector3.zero).gameObject;
            const float lampHeight = 6.25f;
            float length = RaisedCeilingHeight - lampHeight;
            foreach (var (x, z) in new[] { (0, 14), (0, -14), (14, 0), (-14, 0) })
            {
                var lamp = Group(roof.Pendants, "Suspended luminaire", new(x, lampHeight, z));
                for (int side = -1; side <= 1; side += 2)
                    Block(lamp, "Suspension cable", new(side * 0.82f, length / 2f, 0),
                        new(0.033f, length, 0.033f), art.Ink);
                Block(lamp, "Pendant frame", Vector3.zero, new(2.36f, 0.20f, 0.78f), art.Ink);
                Block(lamp, "Pendant diffuser", new(0, -0.10f, 0), new(2.24f, 0.055f, 0.66f), art.Lamp);
            }
            const float corner = CrossWidth * 0.5f - 0.55f;
            foreach (var x in new[] { -corner, corner })
            foreach (var z in new[] { -corner, corner })
            {
                float yaw = Mathf.Atan2(-x, -z) * Mathf.Rad2Deg;
                var fixture = Group(roof.Cameras.transform, "Concourse camera", new(x, RaisedCeilingHeight - 0.83f, z), yaw);
                Block(fixture, "Camera plate", new(0, 0.61f, 0), new(0.34f, 0.09f, 0.34f), art.Ink);
                Block(fixture, "Camera stem", new(0, 0.33f, 0), new(0.083f, 0.6f, 0.083f), art.Ink);
                var camera = Group(fixture, "Tilted camera body", Vector3.zero);
                camera.localRotation = Quaternion.Euler(28f, 0, 0);
                Block(camera, "Camera enclosure", Vector3.zero, new(0.26f, 0.22f, 0.49f), art.Cream);
                Block(camera, "Camera lens", new(0, 0, 0.255f), new(0.14f, 0.14f, 0.047f), art.Ink);
                Block(camera, "Camera status dot", new(0.099f, -0.062f, 0.25f), new(0.035f, 0.035f, 0.026f), art.Mint);
            }
            roof.Cameras.SetActive(false);
            roof.Pendants.gameObject.SetActive(false);
        }

        private static void BuildCourtyardCeiling(Transform geometry, MallArt art, float size)
        {
            float halfSize = size / 2f;
            const float skylightEdge = 5.25f;
            for (int side = -1; side <= 1; side += 2)
            {
                Ceiling(geometry, "Ceiling wing", new(side * (halfSize + skylightEdge) / 2f, ConcourseCeiling + 0.125f, 0),
                    new(halfSize - skylightEdge + 0.05f, 0.25f, size), art.Cream);
                Block(geometry, "Clerestory glazing", new(side * skylightEdge, (ConcourseCeiling + SkylightHeight) / 2f, 0),
                    new(0.18f, SkylightHeight - ConcourseCeiling, size), art.Mint, true);
                Block(geometry, "Clerestory sill", new(side * skylightEdge, ConcourseCeiling, 0),
                    new(0.46f, 0.31f, size), art.Teal);
                for (int x = -21; x <= 21; x += 7)
                {
                    if (x == 0) continue;
                    const float ceilingHeight = ConcourseCeiling;
                    Block(geometry, "East-west pendant stem", new(x, (5f + ceilingHeight) / 2f, side * 1.8f),
                        new(0.06f, ceilingHeight - 5f, 0.06f), art.Ink);
                    Block(geometry, "East-west pendant", new(x, 4.97f, side * 1.8f),
                        new(1.42f, 0.17f, 0.47f), art.Ink);
                    Block(geometry, "East-west diffuser", new(x, 4.87f, side * 1.8f),
                        new(1.3f, 0.04f, 0.38f), art.Lamp);
                }
            }

            Ceiling(geometry, "Skylight glazing", new(0, SkylightHeight + 0.12f, 0),
                new(skylightEdge * 2f, 0.24f, size), art.Mint);
            for (int beam = -24; beam <= 24; beam += 6)
            {
                if (beam == 0) continue;
                Block(geometry, "Skylight crossbeam", new(0, SkylightHeight - 0.13f, beam),
                    new(skylightEdge * 2f + 0.24f, 0.27f, 0.22f), art.Ink);
                for (int side = -1; side <= 1; side += 2)
                {
                    Block(geometry, "Clerestory mullion", new(side * skylightEdge, (ConcourseCeiling + SkylightHeight) / 2f, beam),
                        new(0.23f, SkylightHeight - ConcourseCeiling, 0.18f), art.Ink);
                    Block(geometry, "Pendant stem", new(side * 2.65f, 6.93f, beam), new(0.055f, 3.88f, 0.055f), art.Ink);
                    Block(geometry, "Pendant housing", new(side * 2.65f, 4.97f, beam), new(1.1f, 0.15f, 0.46f), art.Ink);
                    Block(geometry, "Pendant diffuser", new(side * 2.65f, 4.87f, beam), new(1.01f, 0.044f, 0.39f), art.Lamp);
                }
            }
        }

        private static void BuildConcourseCeiling(Transform geometry, MallArt art, float size, float height, float walkWidth)
        {
            Ceiling(geometry, "Concourse ceiling", new(0, height + 0.12f, 0), new(size, 0.24f, size), art.Cream);
            float armLength = size / 2f - walkWidth / 2f;
            float armCenter = size / 4f + walkWidth / 4f;
            Ceiling(geometry, "Central ceiling panel", new(0, height - 0.09f, 0),
                new(walkWidth, 0.18f, walkWidth), art.Mint);
            foreach (int yaw in new[] { 0, 90, 180, 270 })
            {
                var arm = Group(geometry, "Concourse arm", Vector3.zero, yaw);
                if(walkWidth>=CrossWidth) MallPromenade.Coffers(arm,art,walkWidth,height,armLength,armCenter);
                Ceiling(arm, "Promenade ceiling panel", new(0, height - 0.09f, armCenter),
                    new(walkWidth, 0.18f, armLength), art.Mint);
                for (int side = -1; side <= 1; side += 2)
                    Block(arm, "Ceiling panel trim", new(side * walkWidth / 2f, height - 0.18f, armCenter),
                        new(0.13f, 0.12f, armLength), art.Teal);
                for (float z = 6.5f; z < size / 2f - 1.4f; z += 5.25f)
                {
                    Block(arm, "Promenade light housing", new(0, height - 0.27f, z),
                        new(2.1f, 0.16f, 0.58f), art.Ink);
                    Block(arm, "Promenade diffuser", new(0, height - 0.365f, z),
                        new(1.95f, 0.05f, 0.47f), art.Lamp);
                }
            }
        }

        internal sealed class OfficeSign
        {
            private readonly Transform stencil;
            internal Vector2Int Direction { get; private set; }

            internal OfficeSign(Transform ceiling, MallArt art, float underside)
            {
                stencil = Group(ceiling, "Painted office arrow", new(0, underside - 0.012f, 0));
                art.PaintArrow(stencil, art.Ink, 1.12f, 0);
                art.PaintArrow(stencil, art.Mustard, 1f, 0.007f);
                var caption = art.Lettering(stencil, "OFFICE", new(0, -0.016f, -0.77f), 0.057f, art.Ink.color);
                caption.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
                for (int i = 0; i < 2; i++)
                    Block(stencil, "Tail stripe", new(0, 0, -2.25f - 0.33f * i), new(2.03f, 0.007f, 0.17f), art.Ink)
                        .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            internal void PointTo(Vector2Int direction)
            {
                if (Direction == direction) return;
                Direction = direction;
                stencil.localRotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.y));
            }
        }

        private static void BuildCrossBays(Transform parent, MallArt art, string section, float halfSize, float ceiling, RetailRoof roof)
        {
            const float hallEdge = CrossWidth / 2f;
            const float cornerSize = 11.4f;
            float wingDepth = halfSize - hallEdge;
            float wallBayWidth = wingDepth - cornerSize;
            float inner = hallEdge + cornerSize / 2f;
            float outer = halfSize - wallBayWidth / 2f;
            float middle = (hallEdge + halfSize) / 2f;
            var corners = new[]
            {
                ("A1", "S1", "E2", 90f, art.Coral),
                ("A2", "W1", "S2", 180f, art.Mint),
                ("B1", "E1", "N2", 0f, art.Mustard),
                ("B2", "N1", "W2", -90f, art.Mint)
            };

            // The inside corner touches both arms. One wall bay continues each storefront row.
            foreach (var (address, _, _, yaw, trim) in corners)
            {
                var rotation = Quaternion.Euler(0, yaw, 0);
                CreateBay(parent, art, section, address, rotation * new Vector3(inner, 0, inner), yaw + 90f,
                    cornerSize, cornerSize, 0, cornerSize, trim, secondEntrance: true);
            }

            float headerHeight = ceiling - ShopWallHeight + 0.04f;
            float headerY = ceiling - headerHeight / 2f;
            foreach (var (address, across, along, yaw, trim) in corners)
            {
                var rotation = Quaternion.Euler(0, yaw, 0);
                CreateBay(parent, art, section, across, rotation * new Vector3(outer, 0, inner), yaw,
                    wallBayWidth, cornerSize, 0, wallBayWidth, trim);
                CreateBay(parent, art, section, along, rotation * new Vector3(inner, 0, outer), yaw + 90f,
                    wallBayWidth, cornerSize, 0, wallBayWidth, trim);

                Block(parent, "Service core", rotation * new Vector3(outer, ShopWallHeight / 2f, outer),
                    new(wallBayWidth - 0.05f, ShopWallHeight, wallBayWidth - 0.05f), art.Plaster, true);

                var wing = Group(parent, $"{address} corridor headers", Vector3.zero, yaw);
                roof.Walls.Add(Block(wing, "Header above storefronts", new(middle, headerY, hallEdge),
                    new(wingDepth, headerHeight, 0.26f), art.Plaster, true).transform);
                roof.Walls.Add(Block(wing, "Header above corner bay", new(hallEdge, headerY, middle),
                    new(0.26f, headerHeight, wingDepth), art.Plaster, true).transform);
            }
        }

        private static void BuildCourtyardBays(Transform parent, MallArt art, string section, float halfSize)
        {
            // Keep all twelve bays and the open court while clearing the whole incoming aisle.
            const float cornerSize = 12.25f;
            const float wallDepth = 7.70f;
            float cornerCenter = halfSize - cornerSize / 2f;
            // The shallower wall bays leave the inner part of each corner shop's front exposed.
            float cornerFront = cornerSize - wallDepth;
            float doorOffset = wallDepth / 2f;
            CreateBay(parent, art, section, "A1", new(cornerCenter, 0, -cornerCenter), 90f,
                cornerSize, cornerSize, -doorOffset, cornerFront, art.Coral);
            CreateBay(parent, art, section, "A2", new(-cornerCenter, 0, -cornerCenter), -90f,
                cornerSize, cornerSize, doorOffset, cornerFront, art.Mint);
            CreateBay(parent, art, section, "B1", new(cornerCenter, 0, cornerCenter), 90f,
                cornerSize, cornerSize, doorOffset, cornerFront, art.Mustard);
            CreateBay(parent, art, section, "B2", new(-cornerCenter, 0, cornerCenter), -90f,
                cornerSize, cornerSize, -doorOffset, cornerFront, art.Mint);

            float width = halfSize - cornerSize - CrossWidth / 2f;
            float sideCenter = CrossWidth / 2f + width / 2f;
            float wallCenter = halfSize - wallDepth / 2f;
            foreach (var (edge, yaw, trim) in new[] { ("N", 0f, art.Mint), ("S", 180f, art.Coral),
                ("E", 90f, art.Mustard), ("W", -90f, art.Mint) })
            {
                var rotation = Quaternion.Euler(0, yaw, 0);
                CreateBay(parent, art, section, $"{edge}1", rotation * new Vector3(-sideCenter, 0, wallCenter), yaw,
                    width, wallDepth, 0f, width, trim);
                CreateBay(parent, art, section, $"{edge}2", rotation * new Vector3(sideCenter, 0, wallCenter), yaw,
                    width, wallDepth, 0f, width, trim);
            }
        }

        private static void BuildFoodCourt(Transform geometry, MallArt art, string section, float halfSize)
        {
            // Keep F1 and F2 on their original walls so existing leases survive the remodel.
            var colors = new[] { art.Coral, art.Teal, art.Mustard, art.Leaf };
            for (int i = 0; i < 8; i++)
            {
                int side = i % 4;
                float yaw = new[] { 90f, -90f, 0f, 180f }[side];
                var offset = new Vector3(i < 4 ? -15.2f : 15.2f, 0, halfSize - 3.05f);
                var stand = Group(geometry, "Market stall", Quaternion.Euler(0,yaw,0) * offset, yaw);
                var trim = colors[(side + i / 4) % colors.Length];
                var shell = Group(stand, "Kitchen", Vector3.zero);
                Block(shell, "Tiled wall",new(0,1.95f,2.78f),new(10.9f,3.9f,.25f),art.Cream,true);
                Block(shell, "Service fascia",new(0,3.55f,.68f),new(10.9f,.76f,4.6f),trim,true);
                Block(shell, "Menu rail",new(0,3.16f,-1.52f),new(10.8f,.07f,.11f),art.Lamp);
                Block(shell, "Worktop",new(0,.53f,2.20f),new(9.8f,1.06f,.83f),art.Wood,true);
                Block(shell, "Kitchen tile",new(0,.016f,.68f),new(10.65f,.027f,4.58f),art.Plaster);
                for (int s=-1;s<=1;s+=2)
                {
                    Block(shell, "Tile pier",new(s*5.20f,1.59f,.67f),new(.50f,3.18f,4.42f),art.Ink,true);
                    Block(shell, "Inlay",new(s*5.20f,1.58f,-1.56f),new(.22f,3.15f,.08f),trim);
                    Block(shell, "Menu",new(s*3.19f,2.24f,2.59f),new(2.64f,1.14f,.075f),art.Ink);
                    for(int line=0;line<4;line++)
                    {
                        Block(shell,"Menu line",new(s*3.19f-.32f,2.57f-line*.22f,2.54f),
                            new(1.31f,.072f,.014f),line==0 ? trim : art.Cream);
                        Block(shell,"Menu price",new(s*3.19f+.84f,2.57f-line*.22f,2.54f),
                            new(.31f,.072f,.014f),art.Mustard);
                    }
                    Block(shell, "Side counter",new(s*3.92f,.50f,0),new(1.95f,1f,.8f),trim,true);
                    Block(shell, "Stone top",new(s*3.92f,1.02f,0),new(2.05f,.08f,.92f),art.Cream);
                    for(int cup=0;cup<5;cup++)
                        Shape(PrimitiveType.Cylinder,shell,"Cup stack",new(s*3.6f + cup*.19f,1.24f,.02f),
                            new(.145f,.18f,.145f),cup%2==0 ? art.Cream : art.Teal);
                }
                art.BatchFixtures(shell, releaseWithScope:true);
                var vacancy = Group(stand,"Available counter", Vector3.zero);
                Block(vacancy,"Hatch shutter", new(0,1.55f,-.04f), new(5.9f,3.1f,.1f),art.Navy);
                for (int j=0;j<10;j++)
                    Block(vacancy,"Shutter rib",new(0,.13f+.30f*j,-.103f),new(5.85f,.035f,.02f),art.Ink);
                Block(vacancy,"Sign",new(0,1.64f,-.14f),new(3.5f,.77f,.08f),art.Ink);
                var sign = art.Lettering(vacancy,"FOR LEASE",new(0,1.64f,-.197f),.079f,art.Cream.color);
                var click = MallOffice.InteractionTarget(vacancy,new(5.96f,3.14f,.2f));
                click.center = new Vector3(0,1.57f,-.08f);
                var frontage = Group(stand,"Order here", new(0,0,-1.1f));
                stand.gameObject.AddComponent<ShopSlot>().Configure($"{section}-F{i+1}",stand,frontage,null,
                    vacancy.gameObject,sign,null,10.6f,4.2f,ShopBayUse.Cafe);
            }

            // Four dining islands sit outside the two unobstructed 18 m aisles.
            foreach (int x in new[] { -1,1 })
            foreach (int z in new[] { -1,1 })
            {
                var area = Group(geometry, "Bistro", new(x*13.9f,0,z*13.9f));
                Block(area,"Tile border",new(0,.011f,0),new(9.6f,.021f,9.6f),art.Teal);
                Block(area,"Tile inset",new(0,.024f,0),new(9.38f,.009f,9.38f),art.Plaster);
                for(int i=0;i<4;i++)
                {
                    var table=Group(area,"Food court table",new(i%2==0 ? -2.22f:2.22f,0,i<2 ? -2.28f:2.28f));
                    Block(table,"Tabletop",new(0,.78f,0),new(2.45f,.12f,1.06f),art.Wood,true);
                    Block(table,"Pedestal",new(0,.39f,0),new(.34f,.78f,.56f),art.Ink,true);
                    Block(table,"Napkin holder",new(.86f,.913f,0),new(.245f,.146f,.186f),art.Ink);
                    Block(table,"Napkins",new(.86f,.995f,0),new(.195f,.075f,.058f),art.Cream);
                    Block(table,"Condiment tray",new(-.83f,.859f,0),new(.34f,.036f,.22f),art.Walnut);
                    for(int sauce=-1;sauce<=1;sauce+=2)
                    {
                        float bx=-.83f+.074f*sauce;
                        Shape(PrimitiveType.Cylinder,table,"Sauce",new(bx,.974f,0),new(.104f,.099f,.104f),
                            sauce==1? art.Coral:art.Mustard);
                        Shape(PrimitiveType.Cylinder,table,"Cap",new(bx,1.087f,0),new(.072f,.019f,.072f),art.Cream);
                        Shape(PrimitiveType.Cylinder,table,"Spout",new(bx,1.12f,0),new(.025f,.02f,.025f),art.Cream);
                    }
                    for(int seat=-1;seat<=1;seat+=2)
                    {
                        Block(table,"Seat",new(0,.44f,seat*.94f),new(2.15f,.14f,.5f),i%2==0?art.Teal:art.Coral,true);
                        Block(table,"Leg",new(0,.21f,seat*.94f),new(.48f,.42f,.41f),art.Ink,true);
                        MallCustomerSeat.Build(table,art,seat);
                    }
                    Block(table,"Pendant",new(0,3.81f,0),new(1.25f,.12f,.55f),art.Lamp);
                    Block(table,"Light shade",new(0,3.94f,0),new(1.5f,.21f,.74f),art.Mustard);
                    Block(table,"Suspension",new(0,4.85f,0),new(.056f,1.69f,.056f),art.Ink);
                    art.BatchFixtures(table, releaseWithScope:true);
                }
                Planter(geometry, art, new(x*21.8f,0,z*21.8f));
            }
        }

        private static void BuildAnchorBay(Transform parent, MallArt art, string section, Vector2Int approach, float size)
        {
            // One undivided tenant footprint. The main entrance faces the original connection.
            var bay = Group(parent, "Full-block store", Vector3.zero, Mathf.Atan2(-approach.x, -approach.y) * Mathf.Rad2Deg);
            Ceiling(bay, "Store ceiling", new(0, ConcourseCeiling + 0.12f, 0), new(size, 0.24f, size), art.Cream);
            var lights = Group(bay, "Store lighting", Vector3.zero);
            for (int i = -3; i <= 3; i++)
            for (int j = -3; j <= 3; j++)
            {
                if (i == 0 && j == 0) continue;
                Block(lights, "Light strip", new(i * 7.1f, 7.32f, j * 7.1f), new(4.38f, 0.16f, 0.46f), art.Ink);
                Block(lights, "Diffuser", new(i * 7.1f, 7.224f, j * 7.1f), new(4.24f, 0.041f, 0.35f), art.Lamp);
            }
            art.BatchFixtures(lights, releaseWithScope: true);
            var entry = Group(bay, "Main entrance", new(0, 0, -size / 2f + 1.1f));
            var vacancy = Group(bay, "Single store lease", entry.localPosition);
            for (int s = -1; s <= 1; s += 2)
            {
                Block(vacancy, "Cable", new(s * 3.3f, 5.54f, 0), new(0.045f, 3.72f, 0.045f), art.Ink);
                Block(vacancy, "Lease stand", new(s * 5.5f, 0.88f, 0), new(1.12f, 1.76f, 0.22f), art.Teal, true);
                foreach (float yaw in new[] { 0f, 180f })
                {
                    var card = Group(vacancy, "Lease card", new(s * 5.5f, 1.44f, 0), yaw);
                    art.Lettering(card, "LEASE", new(0, 0, -0.125f), 0.041f, art.Cream.color);
                    MallOffice.InteractionTarget(Group(card, "Apply", new(0, 0, -0.17f)), new(1.12f, 0.69f, 0.09f));
                }
            }
            Block(vacancy, "For lease", new(0, 3.76f, 0), new(8.2f, 1.15f, 0.18f), art.Ink);
            var outside = art.Lettering(vacancy, "FOR LEASE", new(0, 3.76f, -0.102f), 0.128f, art.Cream.color);
            var inside = art.Lettering(vacancy, "FOR LEASE", new(0, 3.76f, 0.102f), 0.128f, art.Cream.color);
            inside.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            bay.gameObject.AddComponent<ShopSlot>().Configure($"{section}-ANCHOR", bay, entry, null, vacancy.gameObject,
                outside, inside, size, size, ShopBayUse.Anchor);
        }

        public static void Connect(MallArt art, MallExpansionGate gate, MallExpansionGate neighbor)
        {
            float gap = Vector3.Distance(gate.transform.position, neighbor.transform.position);
            if (gap < 0.02f)
                return;

            var passage = Group(gate.transform, "Connecting passage", new(0, 0, gap / 2f));
            Block(passage, "Passage floor", new(0, -0.14f, 0), new(CrossWidth + 0.34f, 0.28f, gap), art.Floor, true);
            var slab = Ceiling(passage, "Passage ceiling", Vector3.zero, new(CrossWidth, 0.2f, gap), art.Mint);
            gate.JoinCeilings(slab, neighbor);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(passage, "Passage wall", new(side * (CrossWidth / 2f + 0.11f), 4.65f, 0),
                    new(0.22f, 9.3f, gap + 0.04f), art.Plaster, true);
                float edge = CrossWidth * 0.5f - 0.82f;
                Block(passage, "Passage floor trim", new(side * edge, 0.005f, 0), new(0.135f, 0.012f, gap), art.Teal);
                Block(passage, "Fine brass border", new(side * (edge - 0.19f), 0.006f, 0),
                    new(0.044f, 0.013f, gap), art.Mustard);
            }
        }

        private static Light FillLight(Transform parent, Vector3 position, float range)
        {
            var fill = Group(parent, "Warm fixture light", position).gameObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = FixtureLightColor;
            fill.range = range;
            fill.intensity = FixtureLightIntensity;
            return fill;
        }

        private static MallExpansionGate Gate(Transform parent, MallArt art, Vector2Int grid, Vector2Int direction,
            string name, float yaw, float halfSize, float ceiling, float wallHeight, RetailRoof roof)
        {
            const float width = GateWidth;
            const float span = CrossWidth;
            float run = halfSize + 0.1f - span / 2f;
            float center = span / 2f + run / 2f;
            var edge = Group(parent, $"{name} wall", new Vector3(direction.x, 0, direction.y) * halfSize, yaw);
            foreach (int side in new[] { -1, 1 })
                BuildPerimeterWall(edge, art, side * center, run, ceiling, wallHeight, roof);

            var frame = Group(edge, $"{name} expansion gate", Vector3.zero);
            var surround = Group(frame, "Removable end wall", Vector3.zero);
            foreach (int side in new[] { -1, 1 })
                BuildPerimeterWall(surround, art, side * (span + width) / 4f, (span - width) / 2f, ceiling, wallHeight, roof);
            Block(surround, "Portal lintel", new(0, 4.29f, 0), new(width, 2.22f, 0.36f), art.Plaster, true);
            var infill = Block(surround, "Wall above portal", new(0, (wallHeight + 5.4f) / 2f, 0),
                new(width, wallHeight - 5.4f, 0.34f), art.Plaster, true);
            roof?.Walls.Add(infill.transform);
            Block(surround, "Sign fascia", new(0, 3.46f, -0.21f), new(width, 0.49f, 0.15f), art.Ink);
            var sign = art.Lettering(surround, "", new(0, 3.46f, -0.295f), 0.072f, art.Cream.color);
            var officeSign = Group(surround, "Office route plaque", new(0, 3.92f, -0.22f));
            Block(officeSign, "Plaque backing", Vector3.zero, new(3.05f, 0.35f, 0.16f), art.Teal);
            art.Lettering(officeSign, "OFFICE AHEAD", new(0, 0.012f, -0.086f), 0.048f, art.Cream.color);
            officeSign.gameObject.SetActive(false);
            var doors = Group(frame, "Exit doors", Vector3.zero);
            // Keep the walkable arrival point inside the boundary. No outside geometry
            // or retracting barriers are needed when public traffic changes.
            Block(doors, "Door backing", new(0, 1.59f, 0), new(width, 3.18f, 0.18f), art.Ink, true);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * width / 4f;
                Block(doors, "Exit leaf", new(x, 1.57f, -0.103f), new(1.61f, 3.1f, 0.057f), art.Teal);
                Block(doors, "Privacy panel", new(x, 2.15f, -0.14f), new(1.31f, 1.45f, 0.04f), art.Frost);
                Block(doors, "Push plate", new(x, 1.13f, -0.14f), new(1.39f, 0.21f, 0.055f), art.Ink);
                Block(doors, "Push bar", new(x, 1.13f, -0.205f), new(1.27f, 0.095f, 0.102f), art.Cream);
                Block(doors, "Kick plate", new(x, 0.19f, -0.14f), new(1.58f, 0.31f, 0.043f), art.Ink);
            }
            Block(doors, "Entry mat", new(0, 0.014f, -1f), new(5.96f, 0.022f, 1.76f), art.Teal);
            MallOffice.InteractionTarget(Group(doors, "Building plans", new(0, 1.58f, -0.28f)), new(width, 3.16f, 0.08f));
            art.BatchFixtures(doors, releaseWithScope: true);
            var marker = Group(frame, "Visitor point", new(0, 0.05f, -0.91f), 180f);
            var gate = frame.gameObject.AddComponent<MallExpansionGate>();
            gate.Configure(grid, direction, doors.gameObject, sign, marker, null, officeSign.gameObject);
            gate.ConfigureEndWall(surround.gameObject, ceiling - 0.18f, roof);
            return gate;
        }

        private static void BuildPerimeterWall(Transform edge, MallArt art, float center, float width, float ceiling,
            float wallHeight, RetailRoof roof)
        {
            var wall = Block(edge, "Perimeter wall", new(center, wallHeight / 2f, 0),
                new(width, wallHeight, 0.34f), art.Plaster, true);
            var cap = Block(edge, "Perimeter wall cap", new(center, ceiling - 0.23f, -0.21f),
                new(width, 0.26f, 0.14f), art.Teal);
            roof?.Walls.Add(wall.transform);
            roof?.Caps.Add(cap.transform);
        }

        internal static Transform Ceiling(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var surface = Block(parent, name, position, size, material, true);
            surface.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.layer = MallGrappleAnchor.CeilingLayer;
            surface.AddComponent<MallGrappleAnchor>();
            return surface.transform;
        }

        private static void CreateBay(Transform parent, MallArt art, string section, string address, Vector3 position,
            float yaw, float width, float depth, float doorOffset, float frontageWidth, Material trim, bool secondEntrance = false,
            ShopBayUse use = ShopBayUse.Retail)
        {
            var bay = Group(parent, $"Shop bay {address}", position, yaw);
            float halfWidth = width / 2f;
            float halfDepth = depth / 2f;
            const float wallHeight = ShopWallHeight;
            const float wallThickness = ShopWallThickness;
            Block(bay, "Shop flooring", new(0, 0.016f, 0), new(width - 0.12f, 0.02f, depth - 0.08f), art.Plaster);
            Ceiling(bay, "Shop ceiling", new(0, wallHeight + 0.055f, 0), new(width, 0.14f, depth), art.Cream);
            Block(bay, "Stockroom wall", new(0, wallHeight / 2f, halfDepth - wallThickness / 2f),
                new(width, wallHeight, wallThickness), art.Plaster, true);
            Block(bay, "Stockroom dado", new(0, 0.6f, halfDepth - 0.28f),
                new(width - 2f * wallThickness, 1.2f, 0.055f), art.Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                if (side == 1 && secondEntrance)
                    continue;

                Block(bay, "Side wall", new(side * (halfWidth - wallThickness / 2f), wallHeight / 2f, 0),
                    new(wallThickness, wallHeight, depth), art.Plaster, true);
                Block(bay, "Side dado", new(side * (halfWidth - 0.28f), 0.6f, 0),
                    new(0.05f, 1.2f, depth - 2f * wallThickness), art.Wood);
            }

            var vacancy = Group(bay, "Vacancy signs", Vector3.zero);
            var frontage = BuildStorefront(bay, vacancy, art, new(0, 0, -halfDepth), 0,
                width, frontageWidth, doorOffset, trim, out var primaryVacancy);
            Transform sideFrontage = null;
            TextMesh sideVacancy = null;
            if (secondEntrance)
            {
                sideFrontage = BuildStorefront(bay, vacancy, art, new(halfWidth, 0, 0), -90f,
                    depth, depth, 0f, trim, out sideVacancy);
                Block(bay, "Corner storefront post", new(halfWidth, wallHeight / 2f, -halfDepth),
                    new(0.32f, wallHeight, 0.32f), art.Ink, true);
            }

            string leaseAddress = section == "HUB" ? address : $"{section}-{address}";
            bay.gameObject.AddComponent<ShopSlot>().Configure(leaseAddress, bay, frontage, sideFrontage, vacancy.gameObject,
                primaryVacancy, sideVacancy, width, depth, use);

            for (float z = -halfDepth + 3.2f; z < halfDepth - 1.6f; z += 5f)
                Block(bay, "Shop ceiling fixture", new(0, 5.09f, z), new(4.2f, 0.065f, 0.34f), art.Lamp);
            art.BatchFixtures(bay, vacancy, releaseWithScope: true);
        }

        private static Transform BuildStorefront(Transform bay, Transform vacancy, MallArt art,
            Vector3 position, float yaw, float width, float frontageWidth, float doorOffset, Material trim, out TextMesh headline)
        {
            var wall = Group(bay, "Storefront wall", position, yaw);
            float halfWidth = width / 2f;
            const float wallHeight = ShopWallHeight;
            const float wallThickness = ShopWallThickness;
            const float doorHalfWidth = 1.38f;
            for (int side = -1; side <= 1; side += 2)
            {
                float glassWidth = frontageWidth / 2f - doorHalfWidth;
                float glassCenter = doorOffset + side * (doorHalfWidth + glassWidth / 2f);
                Block(wall, "Storefront window", new(glassCenter, 1.83f, 0),
                    new(glassWidth, 2.68f, 0.1f), art.Glass, true);
                Block(wall, "Window kickplate", new(glassCenter, 0.32f, -0.05f),
                    new(glassWidth, 0.64f, 0.22f), art.Ink, true);
                Block(wall, "Window ledge", new(glassCenter, 0.67f, -0.045f),
                    new(glassWidth, 0.11f, 0.29f), trim);
                Block(wall, "Door jamb", new(doorOffset + side * (doorHalfWidth + 0.08f), 1.6f, 0),
                    new(0.16f, 3.2f, 0.3f), art.Ink, true);
                Block(wall, "Window rail", new(glassCenter, 1.87f, -0.06f),
                    new(glassWidth, 0.065f, 0.11f), art.Ink);
                if (glassWidth > 2f)
                    Block(wall, "Window mullion", new(glassCenter, 1.72f, -0.06f),
                        new(0.085f, 2.21f, 0.12f), art.Ink);

                float frontageEdge = doorOffset + side * frontageWidth / 2f;
                float solidWidth = halfWidth - side * frontageEdge;
                if (solidWidth > 0.01f)
                    Block(wall, "Wall beside storefront", new(frontageEdge + side * solidWidth / 2f, wallHeight / 2f, 0),
                        new(solidWidth, wallHeight, wallThickness), art.Plaster, true);
            }

            Block(wall, "Storefront fascia", new(doorOffset, 3.6f, 0), new(frontageWidth, 0.97f, 0.4f), trim, true);
            Block(wall, "Wall above storefront", new(doorOffset, (4.08f + wallHeight) / 2f, 0),
                new(frontageWidth, wallHeight - 4.08f, wallThickness), art.Plaster, true);
            Block(wall, "Window lintel", new(doorOffset, 3.15f, -0.1f), new(frontageWidth, 0.14f, 0.42f), art.Ink);
            Block(wall, "Sign light strip", new(doorOffset, 4.07f, -0.24f),
                new(frontageWidth, 0.055f, 0.07f), art.Lamp);
            Block(wall, "Storefront cornice", new(doorOffset, 4.18f, -0.11f),
                new(frontageWidth, 0.13f, 0.28f), art.Wood);
            Block(wall, "Brass threshold", new(doorOffset, 0.012f, 0),
                new(doorHalfWidth * 2f, 0.017f, 0.18f), art.Mustard);
            float cardX = doorOffset - (frontageWidth / 2f + doorHalfWidth) / 2f;

            var anchor = position + wall.localRotation * new Vector3(doorOffset, 0, 0);
            var frontage = Group(bay, "Tenant frontage", anchor, yaw);
            var sign = Group(vacancy, "Vacancy sign", anchor, yaw);
            frontage.localScale = sign.localScale = new Vector3(Mathf.Min(1f, (frontageWidth - 0.22f) / 6.9f), 1, 1);
            headline = art.Lettering(sign, "FOR LEASE", new(0, 3.63f, -0.23f), 0.103f, art.Ink.color);
            var leaseCard = Group(vacancy, "Bay lease card", wall.localPosition +
                wall.localRotation * new Vector3(cardX, 1.69f, -0.16f), yaw);
            Block(leaseCard, "Available bay card", Vector3.zero, new(0.68f, 0.41f, 0.058f), art.Cream);
            art.Lettering(leaseCard, "LEASE BAY", new(0, 0, -0.034f), 0.030f, art.Ink.color);
            MallOffice.InteractionTarget(leaseCard, new(0.76f, 0.53f, 0.17f));
            return frontage;
        }

        internal static void Planter(Transform parent, MallArt art, Vector3 position)
        {
            var planter = Group(parent, "Rubber plant", position);
            Shape(PrimitiveType.Cylinder, planter, "Ceramic base", new(0, 0.28f, 0), new(0.64f, 0.28f, 0.64f), art.Coral, true);
            Shape(PrimitiveType.Cylinder, planter, "Pot top", new(0, 0.55f, 0), new(0.71f, 0.06f, 0.71f), art.Cream);
            Shape(PrimitiveType.Cylinder, planter, "Soil", new(0, 0.61f, 0), new(0.57f, 0.017f, 0.57f), art.Soil);
            Block(planter, "Stem", new(0, 1.03f, 0), new(0.055f, 0.87f, 0.055f), art.Wood);
            for (int i = 0; i < 6; i++)
            {
                var branch = Group(planter, "Leaf branch", new(0, 0.83f + i * 0.13f, 0), i * 107f);
                var leaf = Shape(PrimitiveType.Sphere, branch, "Leaf", new(0.19f, 0.07f, 0),
                    new(0.48f, 0.066f, 0.26f), i % 2 == 0 ? art.Leaf : art.Mint);
                leaf.transform.localRotation = Quaternion.Euler(0f, 0f, 26f);
            }
            art.BatchFixtures(planter, releaseWithScope: true);
        }
    }
}

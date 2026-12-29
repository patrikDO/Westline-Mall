using System.Collections.Generic;
using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // A single freestanding administration building. Only the bridge endpoints
    // share the retail grid. Closed expansion doors are on the building itself.
    internal static class MallOfficeBuilding
    {
        private const float HalfX = 21.6f;
        private const float HalfZ = 13.8f;
        private const float Height = 4.48f;
        private const float Opening = 4.6f;

        internal static bool Contains(Vector3 local) =>
            Mathf.Abs(local.x) < HalfX - 0.3f && Mathf.Abs(local.z) < HalfZ - 0.3f;

        internal static MallExpansionGate[] Build(Transform root, MallArt art, out Light[] fixtures)
        {
            var shell = Group(root, "Westline administration building", Vector3.zero);
            Block(shell, "Office carpet", new(0, -0.14f, 0), new(HalfX * 2, 0.28f, HalfZ * 2), art.Carpet, true);
            MallArchitecture.Ceiling(shell, "Acoustic ceiling", new(0, Height + 0.08f, 0),
                new(HalfX * 2, 0.16f, HalfZ * 2), art.Stone);
            Block(shell, "Lobby runner", new(0, 0.006f, 0), new(2 * HalfX, 0.009f, 3.67f), art.Wool);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(shell, "Runner border", new(0, 0.011f, side * 1.82f), new(2 * HalfX, 0.008f, 0.054f), art.Linen);
                Block(shell, "Passage carpet", new(0, 0.006f, side * (HalfZ + 1.85f) / 2f),
                    new(3.65f, 0.009f, HalfZ - 1.85f), art.Wool);
            }

            var lamps = new List<Light>();
            for (int x = -10; x <= 10; x++)
            {
                Block(shell, "Ceiling grid", new(x * 2.1f, Height - 0.017f, 0),
                    new(0.032f, 0.032f, 2 * HalfZ), art.Linen);
                if (x % 2 != 0 || x == 10)
                    continue;
                for (int z = -2; z <= 2; z++)
                {
                    var p = new Vector3(x * 2.1f + 1.05f, Height - 0.05f, z * 4.2f);
                    Block(shell, "Recessed housing", p, new(1.62f, 0.092f, 0.85f), art.Wool);
                    Block(shell, "Opal light", p - Vector3.up * 0.055f, new(1.52f, 0.035f, 0.76f), art.Lamp);
                    if (z == 0 && x % 4 == 0)
                        lamps.Add(OfficeLight(shell, p - Vector3.up * 0.48f, 11.8f));
                }
            }
            for (int z = -6; z <= 6; z++)
                Block(shell, "Ceiling grid", new(0, Height - 0.014f, z * 2.1f + 1.05f),
                    new(HalfX * 2, 0.023f, 0.035f), art.Linen);

            var gates = new[]
            {
                Wall(root, shell, art, Vector2Int.left, "WEST", -90, HalfX, HalfZ),
                Wall(root, shell, art, Vector2Int.up, "NORTH", 0, HalfZ, HalfX),
                Wall(root, shell, art, Vector2Int.right, "EAST", 90, HalfX, HalfZ),
                Wall(root, shell, art, Vector2Int.down, "SOUTH", 180, HalfZ, HalfX)
            };
            art.BatchFixtures(shell);
            fixtures = lamps.ToArray();
            return gates;
        }

        private static Light OfficeLight(Transform parent, Vector3 point, float range)
        {
            var lamp = Group(parent, "Office fill", point).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = range;
            return lamp;
        }

        private static MallExpansionGate Wall(Transform root, Transform shell, MallArt art, Vector2Int direction,
            string label, float yaw, float offset, float span)
        {
            var position = new Vector3(direction.x, 0, direction.y) * offset;
            var wall = Group(shell, label + " curtain wall", position, yaw);
            float bay = (span - Opening / 2f) / (span == HalfX ? 6 : 4);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < (span == HalfX ? 6 : 4); i++)
                {
                    float x = side * (Opening / 2f + (i + 0.5f) * bay);
                    Block(wall, "Window base", new(x, 0.40f, 0), new(bay, 0.8f, 0.19f), art.Stone, true);
                    Block(wall, "Walnut sill", new(x, 0.8f, -0.055f), new(bay, 0.068f, 0.33f), art.Walnut);
                    Block(wall, "Frosted light panel", new(x, 2.38f, 0), new(bay, 3.16f, 0.091f), art.Frost, true);
                    Block(wall, "Window head", new(x, 4.18f, 0), new(bay, 0.64f, 0.19f), art.Stone, true);
                    Block(wall, "Aluminum mullion", new(x + side * bay / 2, 2.38f, -0.065f),
                        new(0.11f, 3.16f, 0.14f), art.Navy);
                    for (int j = 0; j < 4 + i % 3; j++)
                        Block(wall, "Blind", new(x, 3.81f - j * 0.104f, -0.123f),
                            new(bay - 0.11f, 0.053f, 0.105f), art.Linen);
                }
                Block(wall, "Portal edge", new(side * Opening / 2, 1.72f, 0), new(0.16f, 3.44f, 0.24f), art.Navy, true);
            }
            Block(wall, "Door transom", new(0, 3.82f, 0), new(Opening + 0.2f, 1.32f, 0.28f), art.Walnut, true);
            Block(wall, "Brass inlay", new(0, 3.19f, -0.146f), new(Opening, 0.05f, 0.025f), art.Bronze);
            var portal = Group(root, label + " link", position, yaw);
            var sign = art.Lettering(portal, "", new(0, 3.51f, -0.163f), 0.049f, art.Cream.color);
            var plaque = Group(portal, "Route marker", new(0, 3.98f, -0.16f));
            plaque.gameObject.SetActive(false);
            var doors = Group(portal, "Double doors", Vector3.zero);
            Block(doors, "Door backing", new(0, 1.59f, 0.09f), new(Opening, 3.18f, 0.035f), art.Navy, true);
            for (int s = -1; s <= 1; s += 2)
            {
                Block(doors, "Oak leaf", new(s * Opening / 4f, 1.57f, 0), new(Opening / 2f - 0.012f, 3.14f, 0.14f), art.Walnut, true);
                Block(doors, "Frosted light", new(s * 1.16f, 2.1f, -0.076f), new(1.78f, 1.5f, 0.028f), art.Frost);
                Block(doors, "Handle", new(s * 0.21f, 1.15f, -0.134f), new(0.05f, 0.71f, 0.096f), art.Bronze);
            }
            MallOffice.InteractionTarget(Group(doors, "Link plans", new(0, 1.58f, -0.21f)), new(Opening, 3.16f, 0.10f));
            var point = Group(portal, "Link threshold", new(0, 0.05f, -1.01f), 180f);
            var arrival = direction == Vector2Int.left ? Group(portal, "Applicant entrance", new(0, 0.05f, 3.1f), 180f) : null;
            var gate = portal.gameObject.AddComponent<MallExpansionGate>();
            gate.Configure(MallLayout.OfficeGrid, direction, doors.gameObject, sign, point, arrival, plaque.gameObject);
            return gate;
        }

        internal static void Connect(MallArt art, MallExpansionGate source, MallExpansionGate other)
        {
            float length = Vector3.Distance(source.transform.position, other.transform.position);
            var link = Group(source.transform, "Glazed office link", new(0, 0, length / 2));
            Block(link, "Oak bridge", new(0, -0.14f, 0), new(6.96f, 0.28f, length), art.Walnut, true);
            Block(link, "Wool runner", new(0, 0.01f, 0), new(3.66f, 0.014f, length), art.Wool);
            MallArchitecture.Ceiling(link, "Ceiling", new(0, 3.33f, 0), new(6.96f, 0.23f, length), art.Stone);
            int count = Mathf.CeilToInt(length / 2.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                Block(link, "Enclosed walkway panel", new(s * 3.4f, 1.6f, 0), new(0.10f, 3.27f, length), art.Frost, true);
                Block(link, "Kick plate", new(s * 3.4f, 0.31f, 0), new(0.16f, 0.62f, length), art.Navy);
                Block(link, "Handrail", new(s * 3.33f, 1.04f, 0), new(0.109f, 0.082f, length), art.Bronze);
                for (int i = 0; i <= count; i++)
                    Block(link, "Window joint", new(s * 3.4f, 1.64f, length * (i / (float)count - 0.5f)),
                        new(0.15f, 3.24f, 0.12f), art.Navy);
                Block(link, "Ribbon light", new(s * 2.28f, 3.18f, 0), new(0.11f, 0.083f, length), art.Lamp);
            }
            var office = source.Section == MallLayout.OfficeGrid ? source : other;
            var entry = Group(link, "Office entrance", link.InverseTransformPoint(office.transform.position),
                source == office ? 180 : 0);
            Block(entry, "Entry sign", new(0, 2.95f, -0.15f), new(4.61f, 0.48f, 0.2f), art.Navy, true);
            art.Lettering(entry, "WESTLINE   /   ADMINISTRATION", new(0, 2.95f, -0.259f), 0.044f, art.Cream.color);
            art.BatchFixtures(link, releaseWithScope: true);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // Department origins are at the aisle threshold. Local +Z always points inside.
    internal sealed class MallOfficeAnnex
    {
        internal readonly Transform Workshop, Accounting, Marketing, Security, Facilities, Leasing, Investigations, Trader;
        private readonly GameObject demandBoard;
        private readonly List<Transform> newRooms = new();
        private readonly List<Light> lights = new();
        private MallStaffDesk[] desks;

        internal MallOfficeAnnex(Transform section, MallOffice owner, MallArt art)
        {
            var root = Group(section, "Office departments", Vector3.zero);
            Accounting = Room("Accounting", -17.55f, art.Mint);
            Trader = Room("Trader", 0.92f, art.Coral);
            Workshop = Room("Workshop", 9.17f, art.Mustard);
            Leasing = Room("Leasing", 17.2f, art.Packaging[3]);
            Security = Room("Security", -16.65f, art.Packaging[3], false);
            Marketing = Room("Marketing", -7.55f, art.Coral, false);
            Facilities = Room("Facilities", 7.1f, art.Mustard, false);
            Investigations = Room("Investigations", 16.25f, art.Packaging[4], false);
            demandBoard = owner.BuildDemandBoard(Marketing, art);
            demandBoard.SetActive(false);

            Transform Room(string title, float x, Material accent, bool north = true)
            {
                var room = title == "Trader"
                    ? Group(root, title, new(x, 0, 10.5f), 90f)
                    : Group(root, title, new(x, 0, north ? 3.05f : -3.05f), north ? 0 : 180f);
                BuildShell(room, title, accent, art);
                var light = Group(room, "Desk light", new(0.45f, 2.73f, 2.52f)).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 7.45f;
                light.color = new Color(1f, 0.94f, 0.85f);
                lights.Add(light);
                var equipment = Group(room, title + " equipment", Vector3.zero);
                if (title != "Marketing" && title != "Trader")
                    FileShelf(equipment, new(-2.35f, 0, 6.72f), art, accent);
                Furnish(equipment, title, art, accent);
                art.BatchFixtures(equipment);
                equipment.gameObject.SetActive(false);
                return equipment;
            }
        }

        internal void SetLighting(float power)
        {
            foreach (var light in lights)
                light.intensity = 0.77f * power;
        }

        // Keep the office of an existing employee even if the original provider moves out.
        internal bool Apply(MallProgression progress, Func<ShopKind, bool> leased)
        {
            bool changed = false;
            Show(Accounting, progress.AccountantHired || leased(ShopKind.Accounting));
            Show(Workshop, progress.WatchBuilt || Array.Exists(MallProgression.Recipe(PrototypeRecipe.FlashlightWatch).Sources,
                kind => progress.HasOpened(kind) || leased(kind)));
            Show(Leasing, progress.CoordinatorHired || leased(ShopKind.Leasing));
            Show(Trader, progress.Tier >= 4);
            Show(Security, progress.GuardHired || leased(ShopKind.Security));
            Show(Marketing, progress.AnalystHired || leased(ShopKind.Marketing));
            Show(Facilities, progress.ContractorHired || leased(ShopKind.Hardware));
            Show(Investigations, progress.InvestigatorHired || leased(ShopKind.Investigations));
            demandBoard.SetActive(progress.AnalystHired);
            desks ??= Accounting.parent.parent.GetComponentsInChildren<MallStaffDesk>(true);
            foreach (var desk in desks)
            {
                var (filled, equipment) = desk.Role switch
                {
                    OfficeRole.Trader => (false, Trader.gameObject.activeSelf),
                    OfficeRole.Workshop => (false, Workshop.gameObject.activeSelf),
                    OfficeRole.Accountant => (progress.AccountantHired, Accounting.gameObject.activeSelf),
                    OfficeRole.Analyst => (progress.AnalystHired, Marketing.gameObject.activeSelf),
                    OfficeRole.Coordinator => (progress.CoordinatorHired, Leasing.gameObject.activeSelf),
                    OfficeRole.Contractor => (progress.ContractorHired, Facilities.gameObject.activeSelf),
                    OfficeRole.Investigator => (progress.InvestigatorHired, Investigations.gameObject.activeSelf),
                    OfficeRole.Chief => (progress.SecurityChiefHired, Security.gameObject.activeSelf),
                    OfficeRole.Guard => (progress.GuardHired, false),
                    OfficeRole.Relief => (progress.ReliefGuardHired, false),
                    OfficeRole.Technician => (progress.TechnicianHired, false),
                    OfficeRole.Collections => (progress.CollectionsClerkHired, false),
                    _ => (false, false)
                };
                desk.UpdateDesk(filled, equipment);
            }
            return changed;

            void Show(Transform room, bool open)
            {
                if (room.gameObject.activeSelf == open)
                    return;
                changed = true;
                room.gameObject.SetActive(open);
                if (open)
                    newRooms.Add(room);
            }
        }

        // Automatic leasing can furnish a room while the player is standing in its footprint.
        internal void ClearNewPartitions(FirstPersonController player)
        {
            if (newRooms.Count == 0)
                return;
            var capsule = player.GetComponent<CharacterController>();
            foreach (var room in newRooms)
            {
                var here = room.InverseTransformPoint(player.transform.position);
                if (!room.gameObject.activeSelf || Mathf.Abs(here.x) > 4.3f || here.z < -0.6f || here.z > 7.8f)
                    continue;
                foreach (var item in room.GetComponentsInChildren<Collider>())
                {
                    if (!item.enabled || item.isTrigger || !item.bounds.Intersects(capsule.bounds))
                        continue;
                    var threshold = room.TransformPoint(new Vector3(0, 0, -1.15f));
                    player.RestoreCheckpointPose(threshold, room.eulerAngles.y, 0);
                    break;
                }
            }
            newRooms.Clear();
        }

        private static void BuildShell(Transform room, string title, Material accent, MallArt art)
        {
            var trim = Group(room, "Partition and fittings", Vector3.zero);
            bool trader = title == "Trader";
            float half = trader ? 1.94f : 3.69f;
            float depth = trader ? 4.28f : 7.2f;
            Block(trim, "Work area", new(0, 0.013f, depth / 2), new(half * 2, 0.023f, depth), art.Wool);
            Block(trim, "Pinboard backing", new(0, 1.46f, depth), new(half * 2 + 0.12f, 2.92f, 0.14f), art.Linen, true);
            Block(trim, "Top rail", new(0, 2.93f, depth), new(half * 2 + 0.16f, 0.083f, 0.19f), art.Navy);
            Block(trim, "Cable channel", new(0, 0.22f, depth - 0.075f), new(half * 2, 0.35f, 0.06f), art.Navy);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * half;
                bool tall = title == "Marketing" && s == 1 || title == "Workshop" || title == "Facilities";
                Block(trim, "Fabric screen", new(x, 0.73f, depth / 2), new(0.14f, 1.46f, depth), art.Linen, true);
                Block(trim, "Walnut cap", new(x, 1.47f, depth / 2), new(0.17f, 0.076f, depth), art.Walnut);
                Block(trim, "Plinth", new(x, 0.12f, depth / 2), new(0.16f, 0.24f, depth), art.Navy);
                for (int i = 0; i <= 3; i++)
                    Block(trim, "Stile", new(x, 0.745f, depth * i / 3f), new(0.174f, 1.49f, 0.055f), art.Navy);
                if (tall)
                {
                    var panel = new Vector3(x, 2.29f, depth / 2 + 0.42f);
                    Block(trim, "Equipment panel", panel, new(0.114f, 1.58f, depth - 0.84f), art.Stone, true);
                    // Facilities faces the lobby. Mount the sign above the existing walnut rail.
                    if (title == "Facilities" && s == 1)
                        BrandWall(trim, panel + Vector3.right * 0.058f, depth - 0.84f, art);
                    Block(trim, "Upper trim", new(x, 3.09f, depth / 2 + 0.42f),
                        new(0.15f, 0.062f, depth - 0.84f), art.Navy);
                }
                if (trader)
                    continue;
                Block(trim, "Modesty screen", new(s * 2.85f, 0.76f, 0), new(1.80f, 1.52f, 0.14f), art.Navy, true);
                Block(trim, "Frosted panel", new(s * 2.85f, 1.72f, 0), new(1.76f, 0.4f, 0.08f), art.Frost, true);
                Block(trim, "Trim", new(s * 2.85f, 1.50f, 0), new(1.83f, 0.07f, 0.19f), art.Walnut);
                Block(trim, "Accent", new(s * 2.85f, 0.22f, -0.075f), new(1.8f, 0.09f, 0.03f), accent);
                Block(trim, "End post", new(s * 1.94f, 0.96f, 0), new(0.066f, 1.92f, 0.15f), art.Navy);
            }
            var plaque = Group(trim, "Room number", trader ? new(0, 2.41f, depth - 0.16f) : new(-2.85f, 1.18f, -0.106f));
            Block(plaque, "Nameplate", Vector3.zero, new(1.69f, 0.4f, 0.066f), art.Stone);
            Block(plaque, "Index", new(-0.785f, 0, -0.04f), new(0.117f, 0.4f, 0.017f), accent);
            MallOffice.Fit(art.Lettering(plaque, title.ToUpperInvariant(), new(0.057f, 0, -0.041f),
                0.032f, art.Navy.color), 1.46f, 0.31f);
            if (title is "Facilities" or "Investigations")
                Divider(0, 4.06f, 3.64f);
            else if (title == "Security")
            {
                Divider(-2.5f, 2.91f, 2.12f, 90);
                Divider(2.5f, 2.91f, 2.12f, 90);
            }
            art.BatchFixtures(trim);

            void Divider(float x, float z, float size, float yaw = 0)
            {
                var divider = Group(trim, "Cubicle divider", new(x, 0, z), yaw);
                Block(divider, "Acoustic panel", new(0, 0.72f, 0), new(0.12f, 1.44f, size), art.Navy, true);
                Block(divider, "Frosted strip", new(0, 1.54f, 0), new(0.07f, 0.20f, size), art.Frost);
                Block(divider, "Trim", new(0, 1.45f, 0), new(0.16f, 0.055f, size), art.Walnut);
            }
        }

        private static void BrandWall(Transform trim, Vector3 face, float width, MallArt art)
        {
            var wall = Group(trim, "Westline reception sign", face, -90f);
            Block(wall, "Sign backing", new(0, 0, -0.018f), new(width, 1.54f, 0.036f), art.Navy);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 6; i++)
                    Block(wall, "Oak slat", new(side * (width / 2 - 0.085f - i * 0.135f), 0, -0.066f),
                        new(0.068f, 1.53f, 0.06f), art.Walnut);
            art.Lettering(wall, "WESTLINE", new(0, 0.16f, -0.046f), 0.092f, art.Cream.color);
            art.Lettering(wall, "ADMINISTRATION", new(0, -0.30f, -0.046f), 0.043f, art.Bronze.color);
        }

        private static void Furnish(Transform room, string title, MallArt art, Material accent)
        {
            var display = Group(room, "Back wall fittings", title == "Trader" ? new(-1.34f, 1.98f, 3.42f) : new(1.2f, 1.98f, 7f));
            switch (title)
            {
                case "Security":
                case "Accounting":
                    bool lockers = title == "Security";
                    Block(display, "Steel cabinet", new(0, -0.85f, -0.17f), new(2.14f, 2.19f, 0.51f), art.Ink, true);
                    int rows = lockers ? 1 : 5;
                    for (int i = 0; i < 4; i++)
                    for (int j = 0; j < rows; j++)
                    {
                        float height = 2.10f / rows;
                        var door = Group(display, lockers ? "Locker" : "Cash drawer",
                            new((i - 1.5f) * 0.52f, 0.20f - (j + 0.5f) * height, -0.44f));
                        Block(door, "Door", Vector3.zero, new(0.493f, height - 0.025f, 0.05f), lockers ? art.Wool : art.Navy);
                        Block(door, "Handle", new(lockers ? -0.16f : 0, -0.052f, -0.047f), new(0.15f, 0.04f, 0.05f), art.Ink);
                        Block(door, "Label", new(0, height * 0.19f, -0.033f), new(0.17f, 0.073f, 0.013f), art.Cream);
                        if (lockers)
                            for (int k = 0; k < 3; k++)
                                Block(door, "Vent", new(0, 0.85f - k * 0.082f, -0.033f), new(0.30f, 0.035f, 0.012f), art.Ink);
                    }
                    break;
                case "Investigations":
                case "Leasing":
                    Block(display, "Frame", Vector3.zero, new(3.1f, 1.53f, 0.1f), art.Ink);
                    Block(display, "Pin board", new(0, 0, -0.06f), new(2.95f, 1.40f, 0.04f), art.Walnut);
                    for (int i = 0; i < 4; i++)
                    {
                        var paper = Group(display, "File", new(-1.03f + i * 0.68f, i % 2 == 0 ? 0.12f : -0.13f, -0.09f));
                        paper.localRotation = Quaternion.Euler(0, 0, 4f - i * 3f);
                        Block(paper, "Sheet", Vector3.zero, new(0.52f, 0.78f, 0.012f), art.Cream);
                        Block(paper, "Photo", new(0, 0.106f, -0.012f), new(0.38f, 0.32f, 0.012f), i % 2 == 0 ? art.Navy : accent);
                        for (int line = 0; line < 3; line++)
                            Block(paper, "Note", new(0, -0.14f - line * 0.074f, -0.012f), new(0.36f - line * 0.03f, 0.021f, 0.012f), art.Soil);
                        Block(paper, "Pin", new(0, 0.32f, -0.015f), new(0.07f, 0.07f, 0.045f), art.Coral);
                    }
                    break;
                case "Marketing":
                    Block(display, "Print frame", Vector3.zero, new(2.55f, 1.41f, 0.08f), art.Ink);
                    Block(display, "Sky", new(0, 0, -0.044f), new(2.39f, 1.24f, 0.018f), art.Mint);
                    Shape(PrimitiveType.Cylinder, display, "Sun", new(0.58f, 0.18f, -0.059f), new(0.63f, 0.009f, 0.63f), art.Mustard)
                        .transform.localRotation = Quaternion.Euler(90, 0, 0);
                    for (int i = 0; i < 3; i++)
                        Block(display, "Horizon", new(0, -0.5f + i * 0.2f, -0.08f), new(2.39f, 0.20f, 0.01f), i == 0 ? art.Navy : i == 1 ? art.Coral : art.Cream);
                    break;
                case "Trader":
                    for (int i = 0; i < 3; i++)
                    {
                        var trunk = Group(display, "Equipment case", new(i == 1 ? 2.68f : 0, i < 2 ? -1.59f : -0.89f, -0.48f));
                        Block(trunk, "Shell", Vector3.zero, new(1.16f, 0.69f, 0.74f), art.Ink, true);
                        Block(trunk, "Trim", new(0, 0.14f, -0.38f), new(1.16f, 0.035f, 0.022f), accent);
                        for (int s = -1; s <= 1; s += 2)
                            Block(trunk, "Latch", new(s * 0.34f, 0.14f, -0.395f), new(0.11f, 0.14f, 0.032f), art.Mustard);
                    }
                    break;
            }
        }

        internal static void FileShelf(Transform parent, Vector3 center, MallArt art, Material accent)
        {
            var shelf = Group(parent, "Oak file cabinet", center);
            Block(shelf, "Cabinet", new(0, 0.48f, 0), new(1.87f, 0.90f, 0.60f), art.Walnut, true);
            Block(shelf, "Cubby", new(0, 0.51f, -0.304f), new(1.72f, 0.72f, 0.016f), art.Soil);
            Block(shelf, "Shelf", new(0, 0.49f, -0.32f), new(1.78f, 0.05f, 0.07f), art.Walnut);
            for (int i = 0; i < 11; i++)
            {
                var binder = Group(shelf, "File", new(-0.732f + i % 6 * 0.141f, i < 6 ? 0.319f : 0.671f, -0.344f));
                Block(binder, "Spine", Vector3.zero, new(0.127f, 0.29f, 0.053f), i % 3 == 0 ? accent : art.Ink);
                Block(binder, "Label", new(0, 0.044f, -0.031f), new(0.084f, 0.085f, 0.012f), art.Cream);
            }
            for (int r = 0; r < 2; r++)
            {
                Block(shelf, "Archive box", new(0.492f, 0.307f + r * 0.36f, -0.34f), new(0.62f, 0.26f, 0.067f), art.Plaster);
                Block(shelf, "Pull", new(0.492f, 0.31f + r * 0.36f, -0.381f), new(0.23f, 0.046f, 0.024f), art.Ink);
            }
        }
    }
}

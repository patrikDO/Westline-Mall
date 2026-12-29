using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal static class MallShopBanner
    {
        // Use the tenant's entry tier, even after the player advances or moves a lease.
        internal static Material Background(MallArt art, ShopKind kind) =>
            MallProgression.LeaseRequirement(kind).Tier switch
            {
                1 => art.Ink,
                2 => art.BannerPurple,
                3 => art.BannerGold,
                _ => art.BannerIce
            };

        internal static void Build(Transform face, MallArt art, ShopKind kind, string name, string category, Material trim)
        {
            bool warehouse = ShopSlot.NeedsAnchor(kind);
            float width = warehouse ? 10.6f : 6.9f;
            var panel = Background(art, kind);
            bool lightPanel = MallProgression.LeaseRequirement(kind).Tier >= 3;
            var type = lightPanel ? art.Black : art.Cream;
            var detail = lightPanel ? art.Black : art.Mint;
            Block(face, warehouse ? "Warehouse fascia" : "Shop signboard", new(0, 3.64f, -0.245f),
                new(width, 0.81f, 0.13f), panel);
            MallOffice.Fit(art.Lettering(face, name.ToUpperInvariant(), new(0, 3.77f, -0.321f),
                0.083f, type.color), width - 1.66f, 0.39f);
            MallOffice.Fit(art.Lettering(face, category.ToUpperInvariant(), new(0, 3.445f, -0.321f),
                0.036f, detail.color), width - 1.82f, 0.187f);
            var stripe = lightPanel ? art.Ink : trim == art.Ink ? art.Mustard : trim;
            Block(face, "Shop color strip", new(0, 3.294f, -0.322f), new(width - 0.22f, 0.045f, 0.018f), stripe);
            Marks(face, kind, panel, type, lightPanel ? art.Ink : art.Mustard, width / 2 - 0.44f, 3.675f, -0.33f, 0.55f);
        }

        internal static TextMesh BuildKiosk(Transform face, MallArt art, ShopKind kind, string name, string category)
        {
            var panel = Background(art, kind);
            bool lightPanel = MallProgression.LeaseRequirement(kind).Tier >= 3;
            var type = lightPanel ? art.Black : art.Cream;
            var detail = lightPanel ? art.Black : art.Mint;
            Block(face, "Kiosk signboard", new(0, 2.34f, 0), new(2.76f, 0.56f, 0.13f), panel);
            var rear = Group(face, "Back of canopy", new(0, 2.34f, 0.074f), 180f);
            MallOffice.Fit(art.Lettering(face, name.ToUpperInvariant(), new(0, 2.435f, -0.074f),
                0.062f, type.color), 1.94f, 0.244f);
            MallOffice.Fit(art.Lettering(rear, name.ToUpperInvariant(), new(0, 0.095f, 0),
                0.062f, type.color), 1.94f, 0.244f);
            Marks(face, kind, panel, type, type, 1.16f, 2.35f, -0.079f, 0.32f);
            Marks(rear, kind, panel, type, type, 1.16f, 0.01f, -0.005f, 0.32f);
            art.Lettering(rear, category.ToUpperInvariant(), new(0, -0.138f, 0), 0.032f, detail.color);
            return art.Lettering(face, "OPEN", new(0, 2.202f, -0.074f), 0.038f, detail.color);
        }

        // Local coordinates are in a ten-unit square. MallShop batches the shapes with
        // the rest of the frontage, then duplicates it for the second door of a corner bay.
        private static void Marks(Transform face, ShopKind kind, Material panel, Material ink,
            Material accent, float offset, float y, float z, float size)
        {
            var logo = Group(face, kind + " emblem", new(-offset, y, z));
            logo.localScale = Vector3.one * (size / 10f);
            float layer = 0;
            void Bar(float x, float h, float w, float height, float angle = 0, Material color = null)
            {
                layer -= 0.038f;
                Block(logo, "Stroke", new(x, h, layer), new(w, height, 0.13f), color ?? ink)
                    .transform.localRotation = Quaternion.Euler(0, 0, angle);
            }
            void Dot(float x, float h, float diameter, Material color = null)
            {
                layer -= 0.038f;
                Shape(PrimitiveType.Cylinder, logo, "Dot", new(x, h, layer),
                    new(diameter, 0.065f, diameter), color ?? ink).transform.localRotation = Quaternion.Euler(90, 0, 0);
            }

            switch (kind)
            {
                case ShopKind.Pets:
                    Dot(0,-1.13f,4.34f,accent);
                    Dot(-1.17f,-1.99f,2.81f,accent);
                    Dot(1.17f,-1.99f,2.81f,accent);
                    for (int toe=0;toe<4;toe++)
                        Dot((toe-1.5f)*2.1f,toe==0 || toe==3 ? .96f:2.55f,1.83f);
                    break;
                case ShopKind.Records:
                    Dot(0,0,7.55f);
                    Dot(0,0,6.25f,panel);
                    Dot(0,0,5.36f);
                    Dot(0,0,3.09f,accent);
                    Dot(0,0,1.14f,panel);
                    Bar(3.1f,2.63f,2.35f,.78f,32,accent);
                    break;
                case ShopKind.Courier:
                    Bar(.9f,0,6.2f,5.4f);
                    Bar(.9f,.15f,1.1f,5.3f,0,panel);
                    Bar(-3.44f,1.21f,1.8f,.62f,0,accent);
                    Bar(-3.76f,0,2.42f,.62f,0,accent);
                    Bar(-3.44f,-1.21f,1.8f,.62f,0,accent);
                    break;
                case ShopKind.Collectibles:
                    Bar(0,-.8f,7,5,0);
                    Bar(-2.3f,1.9f,2.4f,2.4f,-20); Bar(2.3f,1.9f,2.4f,2.4f,20);
                    Bar(-1.6f,-.4f,1,1.45f,0,panel); Bar(1.6f,-.4f,1,1.45f,0,panel);
                    Bar(0,-1.8f,1.8f,.7f,0,accent);
                    break;
                case ShopKind.Cards:
                    Bar(-1.5f, 0, 4.8f, 7.1f, 16, accent);
                    Bar(1, -0.2f, 5.5f, 7.5f, -10, panel);
                    Bar(1.4f, 0, 4.8f, 7.1f, -10);
                    Bar(1.4f, 0, 2.1f, 2.1f, 35, panel);
                    break;
                case ShopKind.Pantry:
                    Bar(0, -1.6f, 7, 4.6f); Bar(0, 1, 9, 1.3f);
                    Bar(-1.8f, 2.5f, 1, 4, -38, accent); Bar(1.8f, 2.5f, 1, 4, 38, accent);
                    for (int i = -2; i <= 2; i += 2) Bar(i, -1.5f, 0.87f, 2.6f, 0, panel);
                    break;
                case ShopKind.Electronics:
                    Bar(-1, 1.9f, 2.4f, 5.6f, -36); Bar(0, 0, 6.8f, 1.6f);
                    Bar(1, -1.9f, 2.4f, 5.6f, -36);
                    break;
                case ShopKind.Cafe:
                    Dot(2.2f, -0.35f, 3.9f); Dot(2.2f, -0.35f, 2, panel);
                    Bar(-1, -0.8f, 6, 4.4f); Bar(0, -4, 9, 0.86f);
                    Bar(-2, 3, 1, 2, -18, accent); Bar(0.5f, 3, 1, 2, -18, accent);
                    break;
                case ShopKind.Pizza:
                    Bar(0, 3, 9, 1.7f); Bar(0, 1, 7, 1.8f); Bar(0, -1, 5, 2.2f); Bar(0, -3, 2.7f, 1.8f);
                    Dot(-1.6f, 1, 1.5f, panel); Dot(0.6f, -1.3f, 1.4f, panel);
                    break;
                case ShopKind.Noodles:
                    Bar(0, 0, 9, 1.3f); Bar(0, -1.8f, 7, 2.1f); Bar(0, -3.6f, 4, 1);
                    Bar(-1.4f, 2.7f, 1, 3, -17); Bar(1.4f, 2.7f, 1, 3, 17);
                    break;
                case ShopKind.Gelato:
                    Dot(0, 2, 5.6f); Bar(0, -1, 5, 1.2f);
                    Bar(0, -2.4f, 3, 1.4f); Bar(0, -3.9f, 1.5f, 1.4f);
                    break;
                case ShopKind.Deli:
                    Bar(0, 2.5f, 7.6f, 2.3f); Bar(0, 0, 9, 1.2f, 0, accent);
                    Bar(0, -2.3f, 7.6f, 1.9f);
                    break;
                case ShopKind.Jeweler:
                    Bar(0, 0, 3.6f, 10, 0, accent); Dot(0, 0, 7.4f); Dot(0, 0, 5.3f, panel);
                    Bar(0, 0.9f, 0.8f, 2); Bar(0.8f, -0.3f, 2, 0.8f, -24);
                    break;
                case ShopKind.HomeGoods:
                    Bar(0, -1.3f, 6.6f, 5.5f); Bar(-2, 2.2f, 6.2f, 1.5f, 38, accent);
                    Bar(2, 2.2f, 6.2f, 1.5f, -38, accent); Bar(0, -2.5f, 2.1f, 3.2f, 0, panel);
                    break;
                case ShopKind.Accounting:
                    Bar(-3, -2, 2, 3); Bar(0, -0.7f, 2, 5.6f); Bar(3, 0.5f, 2, 8, 0, accent);
                    break;
                case ShopKind.Components:
                    for (int i = -2; i <= 2; i += 2) { Bar(i, 0, 1, 9); Bar(0, i, 9, 1); }
                    Bar(0, 0, 6, 6); Bar(0, 0, 3.6f, 3.6f, 0, panel); Bar(0, 0, 1.8f, 1.8f, 0, accent);
                    break;
                case ShopKind.Marketing:
                    Bar(-3.5f, 0, 1.3f, 2.4f); Bar(-1.2f, 0, 2, 4.1f);
                    Bar(1, 0, 1.7f, 6.2f); Bar(3, 0, 1.4f, 9, 0, accent); Bar(-1, -2.6f, 1.4f, 3.4f, 18);
                    break;
                case ShopKind.Security:
                    Bar(0, 1.3f, 7.5f, 5.6f); Bar(0, -1.1f, 5.3f, 5.3f, 45);
                    Bar(-1.3f, -0.3f, 3, 1.2f, -46, panel); Bar(1, 0.3f, 4.3f, 1.2f, 46, panel);
                    break;
                case ShopKind.Hardware:
                    Bar(-1, -1.1f, 1.8f, 7.6f, -31); Bar(1.25f, 2.3f, 7.3f, 2.7f, -31, accent);
                    break;
                case ShopKind.Leasing:
                    Dot(-2, 1.9f, 5.4f); Dot(-2, 1.9f, 2.3f, panel);
                    Bar(1.6f, -1.7f, 1.6f, 7, 45); Bar(1.6f, -3.4f, 1.5f, 2.7f, -45);
                    break;
                case ShopKind.LiftEquipment:
                    Bar(0, 2, 1.4f, 6); Dot(0, -1.6f, 6.2f); Dot(0, -1.6f, 3.1f, panel);
                    Bar(2.4f, 0.5f, 3, 3.6f, 0, panel);
                    break;
                case ShopKind.Robotics:
                    Bar(0, 0, 1, 7); Dot(0, 3.7f, 1.9f); Bar(0, -1, 8, 5.7f);
                    Dot(-1.9f, -0.6f, 1.7f, panel); Dot(1.9f, -0.6f, 1.7f, panel);
                    break;
                case ShopKind.Investigations:
                    Dot(-1, 1, 6.8f); Dot(-1, 1, 4, panel); Bar(2.8f, -2.8f, 1.7f, 4.5f, 45);
                    break;
                case ShopKind.Tabletop:
                    Bar(0, 0, 7.7f, 7.7f);
                    for (int i = -2; i <= 2; i += 2) Dot(i, i, 1.55f, panel);
                    Dot(-2, 2, 1.55f, panel); Dot(2, -2, 1.55f, panel);
                    break;
                case ShopKind.Arcade:
                    Bar(0, -2.6f, 9, 2.5f); Bar(-1.7f, 0, 1.1f, 5, 14);
                    Dot(-2.3f, 2.8f, 3.2f, accent); Bar(2, -0.4f, 2, 1);
                    break;
                case ShopKind.RoleplayClub:
                    Bar(0, -1, 7, 6);
                    for (int i = -3; i <= 3; i += 3) Bar(i, 3, 2, 2.5f);
                    Dot(0, -1.7f, 2.5f, panel); Bar(0, -3, 2.5f, 2.2f, 0, panel);
                    break;
                case ShopKind.LanternAtelier:
                    Dot(0, 0, 6.6f); Bar(0, 4, 4.3f, 1); Bar(0, -4, 4.3f, 1);
                    Bar(-1, 0, 0.8f, 5, 0, panel); Bar(1, 0, 0.8f, 5, 0, panel);
                    break;
                case ShopKind.Pharmacy:
                    Bar(0, 0, 7, 3); Bar(0, 0, 3, 7); Dot(0, 0, 1.6f, panel);
                    break;
                case ShopKind.Outfitter:
                    Bar(0, 2, 7.6f, 3); Bar(0, -.4f, 6.4f, 2); Bar(0, -2.5f, 4, 2);
                    Bar(0, 1, 1.1f, 5.7f, 0, panel);
                    break;
                case ShopKind.Apparel:
                    Bar(0, -3.5f, 9, 1); Bar(-1.5f, -0.5f, 6, 3.4f);
                    Bar(-2.8f, 1.6f, 3.4f, 2.4f); Bar(1, -1, 6.6f, 1.9f, -8);
                    Bar(-0.7f, 0, 1, 2, -28, panel);
                    break;
                case ShopKind.Department:
                    Bar(0, -1, 8, 6); Bar(0, 2.7f, 4.6f, 3, 0, panel);
                    Bar(-2.3f, 2.7f, 1, 3.6f); Bar(2.3f, 2.7f, 1, 3.6f); Bar(0, 4.4f, 5.5f, 1);
                    break;
                case ShopKind.Superstore:
                    Bar(0, 0, 8, 4); Bar(-4, 2, 1.2f, 5, 15);
                    Dot(-2.3f, -3.5f, 1.6f); Dot(2.3f, -3.5f, 1.6f);
                    break;
                case ShopKind.Warehouse:
                    for (int i = -1; i <= 1; i += 2) Bar(i * 2.35f, -2.2f, 4, 4);
                    Bar(0, 2.45f, 4, 4); Bar(0, 3.5f, 1.15f, 2, 0, panel);
                    break;
                case ShopKind.ResearchLab:
                    Bar(0, 1, 3.4f, 6); Bar(0, 4, 5.2f, 1.25f);
                    Bar(0, -3, 8.2f, 2.4f); Bar(0, -1.5f, 6, 2.2f); Dot(1.2f, -2, 1.55f, panel);
                    break;
                case ShopKind.JuiceKiosk:
                    Dot(0, -1, 7.4f); Bar(1.4f, 3.7f, 3.6f, 1.55f, 25);
                    Dot(-1.3f, 0, 1.7f, panel);
                    break;
                case ShopKind.ShoeKiosk:
                    Bar(0, 2, 9, 2.8f);
                    for (int i = -3; i <= 3; i += 2) Bar(i, -1.85f, 1.2f, 3.7f, -11);
                    break;
            }
            var second = Object.Instantiate(logo, face, false);
            second.localPosition = new(offset, y, z);
        }
    }
}

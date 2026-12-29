using UnityEngine;
using UnityEngine.AI;
using static Westline.MallArt;

namespace Westline
{
    internal enum ShopKind
    {
        Cards, Pantry, Electronics, Cafe, Jeweler, HomeGoods, Accounting, Components, Marketing, Security, Hardware,
        Leasing, LiftEquipment, Robotics, JuiceKiosk, Warehouse, Investigations, ResearchLab, Tabletop, RoleplayClub,
        LanternAtelier, Apparel, ShoeKiosk, Deli, Arcade, Department, Superstore, Pharmacy, Outfitter, Pizza, Noodles, Gelato, Collectibles, Courier, Records, Pets
    }

    internal static partial class MallFixtures
    {
        public static MallShop BuildShop(Transform templates, MallArt art, ShopKind kind)
        {
            if (ShopSlot.NeedsKiosk(kind) || kind is ShopKind.Pizza or ShopKind.Noodles or ShopKind.Gelato)
                return BuildKiosk(templates, art, kind);
            if (ShopSlot.NeedsAnchor(kind))
                return BuildBigBox(templates, art, kind);

            var (name, category, ticket, paint, shelfLabels) = kind switch
            {
                ShopKind.Pets => ("Fetch & Co.", "Pet supplies", 1350, art.Teal,
                    new[] { "TREATS", "KIBBLE", "GOOD DOGS" }),
                ShopKind.Records => ("Side B Records", "Vinyl & live sets", 1850, art.BannerPurple,
                    new[] { "NEW DROPS", "BASS BINS", "DEEP CUTS" }),
                ShopKind.Courier => ("Zip Post", "Parcels & express delivery", 1650, art.Coral,
                    new[] { "LOCAL", "EXPRESS", "LOST & FOUND" }),
                ShopKind.Collectibles => ("Pocket Parade", "Designer toys & charms", 2150, art.Teal,
                    new[] { "SERIES ONE", "POCKET PALS", "CAPSULES" }),
                ShopKind.Pantry => ("Corner Pantry", "Convenience store", 800, art.Coral, new[] { "SNACKS", "DRINKS", "PANTRY" }),
                ShopKind.Electronics => ("Relay Electronics", "Electronics", 2000, art.Packaging[3], new[] { "AUDIO", "DEVICES", "CABLES" }),
                ShopKind.Cafe => ("Daybreak Café", "Coffee & bakery", 1000, art.Wood, new[] { "COFFEE", "TEA", "PASTRIES" }),
                ShopKind.Deli => ("Meadow Deli", "Sandwich deli", 1450, art.Leaf, new[] { "SANDWICHES", "SOUPS", "SIDES" }),
                ShopKind.Jeweler => ("Minute & Co.", "Jeweler", 1800, art.Mustard, new[] { "WATCHES", "RINGS", "ACCESSORIES" }),
                ShopKind.HomeGoods => ("Hearth Home Goods", "Home goods", 1400, art.Leaf, new[] { "LIGHTING", "KITCHEN", "HOUSEWARES" }),
                ShopKind.Accounting => ("Westline Accounting", "Accounting practice", 1500, art.Ink, new[] { "BOOKKEEPING", "TAX SERVICE", "RECORDS" }),
                ShopKind.Components => ("Circuit Supply", "Computer components", 2200, art.Packaging[4], new[] { "PROCESSORS", "MEMORY", "CONNECTORS" }),
                ShopKind.Marketing => ("Signal & Co.", "Marketing agency", 1600, art.Packaging[3], new[] { "RESEARCH", "PROMOTIONS", "REPORTS" }),
                ShopKind.Security => ("North Gate Security", "Security services", 1600, art.Ink, new[] { "PATROLS", "CAMERAS", "SUPPLIES" }),
                ShopKind.Hardware => ("House Depot", "Hardware & building supplies", 1900, art.Mustard, new[] { "TOOLS", "FIXTURES", "FASTENERS" }),
                ShopKind.Leasing => ("Common Ground Leasing", "Retail & property services", 1750, art.Teal, new[] { "FLOOR PLANS", "AGREEMENTS", "ADVICE" }),
                ShopKind.LiftEquipment => ("Liftline Workshop", "Lifting & rigging equipment", 2400, art.Coral, new[] { "CABLES", "WINCHES", "MOUNTS" }),
                ShopKind.Robotics => ("Switchyard Robotics", "Automation & demonstrators", 3200, art.Packaging[4], new[] { "SERVICE KITS", "PROTOTYPES", "CONTROLLERS" }),
                ShopKind.Investigations => ("Cornerstone Investigations", "Retail investigations", 2300, art.Packaging[4],
                    new[] { "CASE FILES", "RECEIPTS", "RECORDS" }),
                ShopKind.ResearchLab => ("Threadline AI Research", "Applied AI research", 3600, art.Packaging[3],
                    new[] { "SENSORS", "RESEARCH", "INTERFACES" }),
                ShopKind.Tabletop => ("Guild Table", "Tabletop club", 1750, art.Packaging[4],
                    new[] { "CAMPAIGNS", "BOARD GAMES", "TABLE KITS" }),
                ShopKind.Pharmacy => ("Pulse Pharmacy", "Wellness lab", 1320, art.Teal, new[] { "VITAMINS", "TONICS", "RESEARCH" }),
                ShopKind.Outfitter => ("Bastion Outfitters", "Field equipment", 2340, art.Navy, new[] { "GEAR", "PROTECTION", "SUPPLIES" }),
                ShopKind.Arcade => ("Switchback Arcade", "Arcade & day passes", 1400, art.Packaging[4], System.Array.Empty<string>()),
                ShopKind.RoleplayClub => ("Lantern Keep", "Costume & roleplay club", 2250, art.Coral,
                    new[] { "COSTUMES", "CAMPAIGNS", "PROPS" }),
                ShopKind.LanternAtelier => ("Moonpaper Atelier", "Lanterns & enchanted props", 2700, art.Packaging[4],
                    new[] { "LANTERNS", "CHARMS", "SET PIECES" }),
                ShopKind.Apparel => ("Stride & Stitch", "Sneakers & streetwear", 1650, art.Mustard,
                    new[] { "SNEAKERS", "STREETWEAR", "ACCESSORIES" }),
                _ => ("Comet Cards", "Trading cards & tabletop", 1200, art.Teal, new[] { "STARTER DECKS", "BOOSTERS", "COLLECTORS" })
            };
            var shop = Group(templates, name, Vector3.zero);
            var frontage = Group(shop, "Storefront displays", Vector3.zero);
            MallShopBanner.Build(frontage, art, kind, name, category, paint);
            // A layered window plinth on the glass side of the door, away from both entrances.
            var window=Group(frontage,"Window display",new(-2.76f,0,.257f));
            Block(window,"Showcase base",new(0,.73f,0),new(2.14f,.16f,.363f),art.Walnut);
            Block(window,"Display light",new(0,.814f,0),new(2.09f,.024f,.344f),art.Lamp);
            for(int i=-1;i<=1;i++)
            {
                float h=i==0 ? .31f : .13f;
                Block(window,"Pedestal",new(i*.595f,.83f+h*.5f,0),new(.48f,h,.311f),paint);
                Product(window,art,kind,new(i*.595f,1.015f+h,0),i+2);
            }
            Block(frontage,"Entrance canopy",new(0,3.119f,-.378f),new(3.14f,.119f,.682f),art.Walnut);
            Block(frontage,"Canopy trim",new(0,3.105f,-.713f),new(3.17f,.068f,.054f),art.Bronze);
            for(int i=-1;i<=1;i++)
                Shape(PrimitiveType.Cylinder,frontage,"Downlight",new(i*.91f,3.052f,-.475f),new(.214f,.014f,.214f),art.Lamp);
            Block(frontage, "Welcome mat", new(0, 0.034f, 0.9f), new(2.6f, 0.019f, 1.15f), paint);
            Block(frontage, "Open window sign", new(3f, 1.63f, -0.12f), new(1.05f, 0.39f, 0.065f), paint);
            var hoursSign = art.Lettering(frontage, "OPEN", new(3f, 1.64f, -0.163f), 0.045f, art.Cream.color);

            var interior = Group(shop, "Shop interior", Vector3.zero);
            var shelves = Group(interior, "Wall shelving", Vector3.zero);
            var arcadeBrowse = kind == ShopKind.Arcade ? MallArcadeCabinet.BuildRow(shelves, art) : null;
            for (int i = 0; i < shelfLabels.Length; i++)
            {
                var shelf = Group(shelves, $"Display wall {i + 1}", new((i - 1) * 3.02f, 0, 3.92f));
                Block(shelf, "Shelf backing", new(0, 1.37f, 0.33f), new(2.66f, 2.74f, 0.11f), paint, true);
                Block(shelf, "Lower cabinet", new(0, 0.31f, 0.03f), new(2.66f, 0.62f, 0.69f), art.Wood, true);
                for (int row = 0; row < 3; row++)
                {
                    float level = 0.68f + row * 0.61f;
                    Block(shelf, "Oak shelf", new(0, level, -0.02f), new(2.7f, 0.084f, 0.82f), art.Wood);
                    for (int col = 0; col < 5; col++)
                        Product(shelf, art, kind, new((col - 2) * 0.48f, level + 0.22f, -0.13f), i + row * 2 + col);
                }

                Block(shelf, "Category panel", new(0, 2.55f, 0.14f), new(2.66f, 0.35f, 0.18f), art.Ink);
                art.Lettering(shelf, shelfLabels[i], new(0, 2.55f, 0.037f), 0.041f, art.Cream.color);
            }

            bool gameClub = kind is ShopKind.Tabletop or ShopKind.RoleplayClub;
            var display = Group(interior, gameClub ? "Demo game table" : "Island display", new(-1.3f, 0, -0.06f));
            if (gameClub)
            {
                Block(display, "Gaming table top", new(0, 0.85f, 0), new(1.94f, 0.13f, 1.64f), art.Wood, true);
                foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    Block(display, "Gaming table leg", new(x * 0.78f, 0.39f, z * 0.61f), new(0.12f, 0.79f, 0.12f), art.Ink, true);
            }
            else
            {
                Block(display, "Display cabinet", new(0, 0.48f, 0), new(1.8f, 0.96f, 1.5f), paint, true);
                Block(display, "Oak display top", new(0, 1.0f, 0), new(1.94f, 0.095f, 1.64f), art.Wood);
            }
            MallDemoRobot demonstrator = SetUpIsland(display, art, kind);

            var desk = Group(interior, "Checkout counter", new(3.69f, 0, -2.3f));
            Block(desk, "Till cabinet", new(0, 0.48f, 0), new(1.13f, 0.96f, 2.4f), paint, true);
            Block(desk, "Till top", new(0, 1.0f, 0), new(1.26f, 0.09f, 2.54f), art.Wood);
            Block(desk, "Till base", new(0.18f, 1.08f, 0.28f), new(0.48f, 0.11f, 0.47f), art.Ink);
            Block(desk, "Till display", new(0.18f, 1.28f, 0.28f), new(0.1f, 0.31f, 0.51f), art.Ink);
            var terminal = TillScreen(desk, art, new(0.117f, 1.28f, 0.28f), 90f);
            Block(desk, "Scanner rim", new(-0.17f, 1.055f, -0.24f), new(0.53f, 0.022f, 0.41f), art.Ink);
            Block(desk, "Scanner glass", new(-0.17f, 1.07f, -0.24f), new(0.45f, 0.012f, 0.33f), art.Teal);
            Block(desk, "Scan line", new(-0.17f, 1.079f, -0.24f), new(0.40f, 0.006f, 0.022f), art.Coral);
            Block(desk, "Receipt printer", new(0.14f, 1.14f, 0.80f), new(0.33f, 0.19f, 0.29f), art.Ink);
            Block(desk, "Receipt roll", new(0.11f, 1.27f, 0.80f), new(0.014f, 0.105f, 0.16f), art.Cream)
                .transform.localRotation = Quaternion.Euler(0, 0, 15f);
            Block(desk, "Checkout sign", new(-0.59f, 0.66f, 0), new(0.09f, 0.33f, 1.58f), art.Ink);
            var checkoutSign = art.Lettering(desk, "CHECKOUT", new(-0.65f, 0.655f, 0), 0.038f, art.Cream.color);
            checkoutSign.transform.localRotation = Quaternion.Euler(0, 90, 0);

            var browse = arcadeBrowse ?? new[]
            {
                Group(shelves, "Browse center shelf", new(0, 0, 2.57f)),
                Group(shelves, "Browse right shelf", new(2.89f, 0, 2.57f)),
                Group(shelves, "Browse left shelf", new(-2.89f, 0, 2.57f)),
                Group(display, "Browse island south", new(0, 0, -1.42f)),
                Group(display, "Browse island east", new(1.60f, 0, 0.06f)),
                Group(display, "Browse island north", new(0, 0, 1.46f)),
                Group(shelves, "Browse far shelf", new(1.47f, 0, 2.65f)),
                Group(display, "Browse island west", new(-1.64f, 0, 0.01f))
            };
            var checkout = Group(desk, "Checkout point", new(-1.07f, 0, 0.25f));
            var tenantSpot = Group(interior, "Tenant's shop spot", new(-2.59f, 0, -2.85f), 180f);
            var cashier = MallPeople.Build(Group(shop, "Cashier", new(4.61f, 0, -2.12f), -90f), art, true);
            cashier.Dress((int)kind + 1, paint, art.Skin[((int)kind + 2) % art.Skin.Length]);
            var receipt = art.Lettering(shop, "", new(2.68f, 2.17f, -2.05f), 0.066f, art.Teal.color);
            var component = shop.gameObject.AddComponent<MallShop>();
            component.Configure(browse, checkout, tenantSpot, cashier, frontage, interior, shelves, display,
                receipt, terminal, hoursSign, name, category, ticket, kind, demonstrator, paint);
            return component;
        }

        private static TextMesh TillScreen(Transform desk, MallArt art, Vector3 position, float yaw)
        {
            var panel = Group(desk, "Customer display", position, yaw);
            Block(panel, "Screen glass", Vector3.zero, new(0.43f, 0.216f, 0.018f), art.Teal);
            var screen = art.Lettering(panel, "CLOSED", new(0, 0, -0.012f), 0.0135f, art.Cream.color);
            screen.name = "Checkout total";
            screen.lineSpacing = 0.96f;
            return screen;
        }

        private static void FitKitchen(Transform stand, MallArt art, ShopKind kind, Material trim)
        {
            var prep = Group(stand, "Kitchen pass", new(0, 1.06f, 2.21f));
            Block(prep, "Rail",new(0,1.7f,.12f),new(3.65f,.15f,.38f),art.Ink);
            Block(prep, "Heat lamp",new(0,1.61f,-.025f),new(3.50f,.035f,.14f),art.Lamp);
            if (kind == ShopKind.Pizza)
            {
                Block(prep,"Pizza oven",new(0,.54f,0),new(2.12f,1.08f,.78f),trim);
                for(int deck=0;deck<2;deck++)
                {
                    float y=.29f+deck*.5f;
                    Block(prep,"Oven door",new(0,y,-.41f),new(1.97f,.412f,.084f),art.Ink);
                    Block(prep,"Heated window",new(-.12f,y,-.456f),new(1.5f,.213f,.016f),art.Wood);
                    Block(prep,"Heating coil",new(-.12f,y-.09f,-.469f),new(1.49f,.039f,.015f),art.Lamp);
                    Block(prep,"Temperature dial",new(.79f,y,-.5f),new(.157f,.16f,.10f),art.Cream);
                }
                for(int i=0;i<7;i++)
                    Block(prep,"Takeaway box",new(-1.42f,.044f+i*.088f,0),new(.54f,.076f,.54f),
                        i%2==0?art.Cream:art.Wood).transform.localRotation=Quaternion.Euler(0,i%2*6,0);
            }
            else if (kind == ShopKind.Noodles)
            {
                Block(prep,"Hob",new(0,.064f,0),new(3.1f,.128f,.64f),art.Navy);
                for (int i=-1;i<=1;i++)
                {
                    float x=.91f*i;
                    Shape(PrimitiveType.Cylinder,prep,"Stockpot",new(x,.403f,0),new(.586f,.275f,.586f),art.Stone);
                    Shape(PrimitiveType.Cylinder,prep,"Lid",new(x,.688f,0),new(.627f,.032f,.627f),art.Ink);
                    Block(prep,"Grip",new(x,.741f,0),new(.14f,.07f,.08f),art.Wood);
                    for(int s=-1;s<=1;s+=2)
                        Block(prep,"Handle",new(x+s*.335f,.521f,0),new(.14f,.056f,.17f),art.Ink);
                }
                for(int i=-2;i<=2;i++)
                {
                    float x=i*.639f;
                    Block(prep,"Curtain",new(x,1.32f,-.04f),new(.60f,.555f,.038f),art.Coral);
                    Block(prep,"Curtain hem",new(x,1.11f,-.064f),new(.60f,.044f,.012f),art.Cream);
                }
            }
            else
            {
                for(int i=-1;i<=1;i++)
                {
                    float x=i*.94f;
                    Block(prep,"Dispenser",new(x,.61f,.13f),new(.795f,1.214f,.50f),art.Ink);
                    Block(prep,"Flavor",new(x,.976f,-.16f),new(.695f,.375f,.12f),
                        i==0?trim:i<0?art.Coral:art.Cream);
                    Block(prep,"Pull handle",new(x,.61f,-.204f),new(.075f,.22f,.16f),art.Stone);
                    Block(prep,"Drip tray",new(x,.10f,-.196f),new(.695f,.078f,.33f),art.Stone);
                }
            }
        }

        // The same dish goes in the display and on the customer's tray.
        internal static Transform MakeDish(Transform parent, MallArt art, ShopKind kind, Vector3 point)
        {
            var dish = Group(parent, "House special", point);
            void Disc(string name, float y, float diameter, float height, Material color) =>
                Shape(PrimitiveType.Cylinder, dish, name, new(0, y, 0), new(diameter, height / 2, diameter), color);
            if (kind == ShopKind.Pizza)
            {
                Disc("Pan", .009f, .26f, .018f, art.Ink);
                Disc("Crust", .034f, .246f, .036f, art.Wood);
                Disc("Tomato", .052f, .214f, .009f, art.Coral);
                Disc("Cheese", .058f, .201f, .009f, art.Mustard);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * .4f;
                    Shape(PrimitiveType.Cylinder, dish, "Pepperoni", new(.066f*Mathf.Sin(a), .065f, .066f*Mathf.Cos(a)),
                        new(.044f,.004f,.044f), art.Coral);
                }
            }
            else if (kind == ShopKind.Noodles)
            {
                Disc("Bowl base", .027f, .136f, .054f, art.Navy);
                Disc("Bowl", .073f, .196f, .062f, art.Coral);
                Disc("Rim", .106f, .216f, .018f, art.Cream);
                Disc("Broth", .116f, .184f, .009f, art.Wood);
                for (int i = -1; i <= 1; i++)
                    Block(dish, "Noodles", new(.021f,.126f,i*.029f), new(.096f,.011f,.016f),
                        i == 1 ? art.Leaf : art.Mustard).transform.localRotation = Quaternion.Euler(0,i*14,0);
                for (int i = 0; i < 2; i++)
                    Block(dish, "Chopstick", new(-.064f - i*.023f,.190f,.026f),new(.009f,.185f,.009f),art.Wood)
                        .transform.localRotation = Quaternion.Euler(-12,0,16+i*11);
            }
            else if (kind == ShopKind.Gelato)
            {
                Disc("Cup", .047f,.136f,.094f,art.Teal);
                Disc("Rim", .094f,.15f,.017f,art.Cream);
                Shape(PrimitiveType.Sphere, dish, "Berry scoop",new(-.033f,.124f,0),Vector3.one*.095f,art.Coral);
                Shape(PrimitiveType.Sphere, dish, "Mint scoop",new(.035f,.126f,0),Vector3.one*.099f,art.Mint);
                Shape(PrimitiveType.Sphere, dish, "Vanilla scoop",new(.009f,.18f,0),Vector3.one*.092f,art.Cream);
                Block(dish, "Wafer", new(-.052f,.189f,.035f), new(.035f,.156f,.017f),art.Mustard)
                    .transform.localRotation = Quaternion.Euler(-9,0,20);
                Shape(PrimitiveType.Sphere, dish, "Cherry", new(.009f,.231f,0),Vector3.one*.034f,art.Coral);
            }
            else
            {
                Block(dish, "Sandwich bottom", new(0,.025f,0), new(.172f,.035f,.121f), art.Cream);
                Block(dish, "Sandwich filling", new(0,.047f,0), new(.179f,.018f,.125f), art.Leaf);
                Block(dish, "Sandwich top", new(0,.07f,0), new(.173f,.035f,.119f), art.Mustard);
            }
            return dish;
        }

        // Use the existing left counter so a staff order never competes with the public queue.
        private static void LunchSign(Transform stand, MallArt art, ShopKind kind, Material trim)
        {
            var meal = LunchMenu.Dish(LunchMenu.Special(kind));
            var sign = Group(stand, "Lunch club", new(-3.92f, 2.06f, -.17f));
            for (int i = -1; i <= 1; i += 2)
                Block(sign, "Sign post", new(i*.83f,-.51f,.075f), new(.06f,1.01f,.06f), art.Ink);
            Block(sign, "Board", Vector3.zero, new(2.12f,1f,.11f), art.Ink);
            Block(sign, "Menu", new(0,-.158f,-.066f), new(2.02f,.585f,.035f), art.Cream);
            for (int i = 0; i < 8; i++)
                Block(sign, "Striped trim", new((i-3.5f)*.265f,.507f,-.025f),
                    new(.265f,.112f,.245f), i%2 == 0 ? trim : art.Cream);
            MallOffice.Fit(art.Lettering(sign, "L U N C H   C L U B", new(0,.291f,-.063f),
                .035f, art.Mint.color), 1.81f,.163f);
            MallOffice.Fit(art.Lettering(sign, meal.Name, new(0,-.049f,-.089f),
                .041f, art.Ink.color), 1.82f,.212f);
            MallOffice.Fit(art.Lettering(sign, "ORDER HERE", new(0,-.311f,-.089f),
                .03f, art.Teal.color), 1.62f,.125f);
            var pickup = Group(stand, "Lunch pickup", new(-3.92f,1.41f,-.324f));
            MallOffice.InteractionTarget(pickup, new(2.12f,2.42f,.4f));
            var display = Group(stand, "Order from display", new(0,1.103f,-.195f));
            MallOffice.InteractionTarget(display, new(2.83f,.42f,.45f));
        }

        internal static MallShop BuildKiosk(Transform templates, MallArt art, ShopKind kind)
        {
            bool kitchen = ShopSlot.ServesFood(kind);
            bool juice = kind == ShopKind.JuiceKiosk || kitchen;
            var (name, category, ticket, paint) = juice
                ? ("Citrus Cart", "Juice kiosk", 100, art.Coral) : ("Lace & Polish", "Shoe-care kiosk", 125, art.Leaf);
            if (kind == ShopKind.Cafe) (name, category, ticket, paint) = ("Daybreak Café", "Coffee & bakery", 1000, art.Wood);
            if (kind == ShopKind.Deli) (name, category, ticket, paint) = ("Meadow Deli", "Sandwich deli", 1450, art.Leaf);
            if (kind == ShopKind.Pizza) (name, category, ticket, paint) = ("Crust Issues", "Pan pizza", 1300, art.Coral);
            if (kind == ShopKind.Noodles) (name, category, ticket, paint) = ("Slurp Circuit", "Noodle bar", 1750, art.Navy);
            if (kind == ShopKind.Gelato) (name, category, ticket, paint) = ("Cone Patrol", "Gelato", 850, art.Mint);
            var shop = Group(templates, name, Vector3.zero);
            var face = Group(shop, "Kiosk front", Vector3.zero);
            var sign = MallShopBanner.BuildKiosk(face, art, kind, kitchen ? category : name, category);
            var island = Group(shop, kitchen ? "Kitchen counter" : kind == ShopKind.JuiceKiosk ? "Juice counter" : "Shoe-care counter", Vector3.zero);
            Block(island, "Kiosk counter", new(0, 0.47f, 0), new(2.76f, 0.94f, 0.70f), kitchen ? paint : art.Teal, true);
            Block(island, "Countertop", new(0, 1.00f, 0), new(2.85f, 0.12f, 0.81f), art.Wood);
            Block(island, "Plinth", new(0, 0.12f, 0), new(2.78f, 0.18f, 0.73f), art.Ink);
            Block(island, "Counter trim", new(0, 0.91f, 0), new(2.80f, 0.06f, 0.76f), paint);
            for (int i = -6; i <= 6; i++)
                Block(island, "Counter slat", new(i * 0.205f, 0.54f, -0.354f), new(0.032f, 0.67f, 0.028f), art.Ink);
            var canopy = Group(island, "Striped shade", new(0, 2.69f, 0));
            for (int i = 0; i < 8; i++)
                Block(canopy, "Canopy stripe", new((i - 3.5f) * 0.37f, 0, 0),
                    new(0.37f, 0.090f, 2.21f), i % 2 == 0 ? (kind == ShopKind.JuiceKiosk ? art.Mustard : paint) : art.Cream);
            for (int side = -1; side <= 1; side += 2)
                Block(island, "Canopy post", new(side * 1.28f, 1.43f, 0.23f), new(0.09f, 2.46f, 0.09f), art.Ink);
            for (int i = 0; i < (ShopSlot.NeedsKitchen(kind) ? 3 : 5); i++)
            {
                float x = -1.05f + i * 0.23f;
                if (ShopSlot.NeedsKitchen(kind))
                {
                    var dish = MakeDish(island, art, kind, new(-.98f + i*.415f,1.061f,-.08f));
                    dish.localRotation = Quaternion.Euler(0, i*23-18, 0);
                    dish.localScale = Vector3.one * 1.38f;
                }
                else if (juice)
                {
                    Shape(PrimitiveType.Cylinder, island, "Juice cup", new(x, 1.18f, -0.15f), new(0.15f, 0.11f, 0.15f), paint);
                    Shape(PrimitiveType.Cylinder, island, "Cup lid", new(x, 1.29f, -0.15f), new(0.16f, 0.016f, 0.16f), art.Cream);
                }
                else
                {
                    Shape(PrimitiveType.Cylinder, island, "Polish tin", new(x, 1.115f, -0.15f), new(0.17f, 0.055f, 0.17f), paint);
                    Shape(PrimitiveType.Cylinder, island, "Tin label", new(x, 1.169f, -0.15f), new(0.13f, 0.012f, 0.13f), art.Cream);
                }
            }
            if (!juice)
            {
                Block(island, "Shoe brush handle", new(-0.67f, 1.16f, 0.18f), new(0.42f, 0.08f, 0.15f), art.Wood);
                Block(island, "Shoe brush bristles", new(-0.56f, 1.11f, 0.18f), new(0.23f, 0.08f, 0.13f), art.Ink);
            }
            Block(island, "Kiosk till", new(0.81f, 1.19f, 0.08f), new(0.5f, 0.27f, 0.25f), art.Ink);
            var terminal = TillScreen(island, art, new(0.81f, 1.19f, -0.055f), 0f);
            var counter = Group(island, "Kiosk checkout", new(0.78f, 0, -0.76f));
            var tenant = Group(island, "Kiosk owner spot", new(1.8f, 0, 0.77f), 180f);
            var browse = new[]
            {
                Group(island, juice ? "Browse cups" : "Browse care kits", new(-0.96f, 0, -0.92f)),
                Group(island, "Browse menu", new(-1.46f, 0, -0.76f))
            };
            var cashier = MallPeople.Build(Group(island, "Cashier", new(0.76f, 0, 0.68f), 180f), art, true);
            cashier.Dress(juice ? 4 : 8, paint, art.Skin[2]);
            var receipt = art.Lettering(shop, "", new(0.79f, 1.75f, 0), 0.063f, art.Teal.color);
            // Food stalls are built directly under a live bay. Configure the
            // receipt before Awake runs, just as it does on an instantiated kiosk.
            shop.gameObject.SetActive(false);
            var result = shop.gameObject.AddComponent<MallShop>();
            result.Configure(browse, counter, tenant, cashier, face, island, island, island, receipt, terminal, sign,
                name, category, ticket, kind, null, paint);
            if (kitchen)
            {
                Block(shop,"Fascia inset",new(0,3.53f,-1.633f),new(7.45f,.634f,.05f),MallShopBanner.Background(art,kind));
                MallOffice.Fit(art.Lettering(shop, name.ToUpperInvariant(),new(0,3.53f,-1.665f),
                    .096f,(MallProgression.LeaseRequirement(kind).Tier >= 3 ? art.Black : art.Cream).color),6.9f,.43f);
                string motto = kind switch
                {
                    ShopKind.Pizza => "WE KNEAD THE DOUGH",
                    ShopKind.Noodles => "LOUD SLURPING WELCOME",
                    ShopKind.Gelato => "FREEZE!  SPOONS UP",
                    ShopKind.Deli => "A BIG DILL",
                    _ => "BEANS ON DUTY"
                };
                Block(island, "Counter plaque", new(0,.52f,-.384f),new(2.19f,.352f,.042f),art.Ink);
                MallOffice.Fit(art.Lettering(island, motto, new(0,.52f,-.411f),.038f,art.Cream.color),1.98f,.194f);
                FitKitchen(island, art, kind, paint);
                LunchSign(island, art, kind, paint);
                art.BatchFixtures(island, cashier.transform, releaseWithScope: true);
            }
            shop.gameObject.SetActive(true);
            return result;
        }

        private static MallDemoRobot SetUpIsland(Transform island, MallArt art, ShopKind kind)
        {
            if (kind == ShopKind.Pets)
            {
                BiscuitArt.Display(island,art);
                return null;
            }
            if (kind == ShopKind.Records)
            {
                BeatBoxArt.DJBooth(island,art);
                return null;
            }
            if (kind == ShopKind.Courier)
            {
                ParcelDesk.Counter(island,art);
                return null;
            }
            if (kind == ShopKind.Collectibles)
            {
                PocketFigures.Display(island, art);
                return null;
            }
            if (kind is ShopKind.Robotics or ShopKind.ResearchLab)
                return MallDemoRobot.Build(island, art, kind == ShopKind.ResearchLab);

            if (kind == ShopKind.Arcade)
            {
                Block(island, "Arcade passes stand", new(0, 1.26f, -0.19f), new(1.46f, 0.41f, 0.10f), art.Ink);
                art.Lettering(island, "TRY A DEMO", new(0, 1.26f, -0.247f), 0.059f, art.Mint.color);
                for (int i = 0; i < 3; i++)
                {
                    var tickets = Group(island, "Arcade pass stack", new((i - 1) * 0.48f, 1.105f, 0.33f), i * 11f - 14f);
                    Block(tickets, "Pass envelopes", Vector3.zero, new(0.25f, 0.10f, 0.35f), art.Cream);
                    Block(tickets, "Stamp strip", new(0, 0.052f, 0.088f), new(0.25f, 0.009f, 0.095f), art.Coral);
                }
                return null;
            }

            if (kind == ShopKind.Apparel)
            {
                Block(island, "Shoe riser", new(-0.49f, 1.09f, 0.04f), new(0.71f, 0.15f, 0.54f), art.Ink);
                Product(island, art, kind, new(-0.57f, 1.25f, 0.11f), 1);
                Product(island, art, kind, new(-0.34f, 1.25f, -0.01f), 2);
                var outfit = Group(island, "Streetwear display", new(0.48f, 1.06f, 0.19f));
                Block(outfit, "Display stand", new(0, 0.19f, 0.03f), new(0.08f, 0.38f, 0.09f), art.Ink);
                art.Beveled(outfit, "Display jacket", new(0, 0.51f, 0), new(0.48f, 0.47f, 0.21f), art.Packaging[3]);
                Block(outfit, "Jacket zipper", new(0, 0.49f, -0.116f), new(0.028f, 0.40f, 0.025f), art.Cream);
                return null;
            }

            if (kind is ShopKind.Tabletop or ShopKind.RoleplayClub)
            {
                Block(island, "Campaign mat", new(0, 0.925f, 0), new(1.62f, 0.026f, 1.31f), art.Teal);
                for (int row = 0; row < 4; row++)
                for (int column = 0; column < 5; column++)
                    Block(island, "Map tile", new(-0.56f + column * 0.28f, 0.944f, -0.45f + row * 0.29f),
                        new(0.25f, 0.032f, 0.26f), (row + column) % 3 == 0 ? art.Mustard : art.Mint);
                for (int i = 0; i < 4; i++)
                {
                    var pawn = Group(island, "Game piece", new(-0.59f + i * 0.41f, 0.979f, i % 2 == 0 ? 0.13f : -0.21f));
                    Shape(PrimitiveType.Cylinder, pawn, "Piece base", new(0, 0.02f, 0),
                        new(0.096f, 0.018f, 0.096f), art.Ink);
                    Block(pawn, "Piece marker", new(0, 0.080f, 0), new(0.056f, 0.099f, 0.058f), art.Packaging[i]);
                }
                if (kind == ShopKind.RoleplayClub)
                {
                    Block(island, "Story host's pennant pole", new(0.72f, 1.49f, 0.41f), new(0.036f, 1.10f, 0.037f), art.Ink);
                    Block(island, "Club pennant", new(0.47f, 1.88f, 0.42f), new(0.48f, 0.29f, 0.035f), art.Mustard);
                }
                return null;
            }

            if (kind is ShopKind.Accounting or ShopKind.Marketing or ShopKind.Security or ShopKind.Leasing or ShopKind.Investigations)
            {
                Block(island, "Reception monitor", new(-0.44f, 1.44f, 0.03f), new(0.52f, 0.34f, 0.10f), art.Ink);
                Block(island, "Monitor display", new(-0.44f, 1.44f, -0.026f), new(0.43f, 0.25f, 0.017f), art.Mint);
                Block(island, "Monitor stand", new(-0.44f, 1.18f, 0.03f), new(0.13f, 0.23f, 0.10f), art.Ink);
                Block(island, "Pamphlet tray", new(0.48f, 1.105f, -0.27f), new(0.54f, 0.105f, 0.48f), art.Teal);
                Block(island, "Pamphlets", new(0.48f, 1.185f, -0.27f), new(0.41f, 0.062f, 0.33f), art.Cream);
                Block(island, "Reception plaque", new(0, 0.78f, -0.762f), new(0.98f, 0.21f, 0.053f), art.Ink);
                art.Lettering(island, "RECEPTION", new(0, 0.78f, -0.797f), 0.033f, art.Cream.color);
                return null;
            }

            if (kind is ShopKind.Cafe or ShopKind.Jeweler or ShopKind.Deli)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Block(island, "Display case ends", new(side * 0.88f, 1.28f, 0), new(0.075f, 0.50f, 1.48f), art.Glass);
                    Block(island, "Display case front", new(0, 1.28f, side * 0.73f), new(1.78f, 0.50f, 0.042f), art.Glass);
                    Block(island, "Display case rail", new(0, 1.51f, side * 0.72f), new(1.86f, 0.058f, 0.063f), art.Ink);
                }
                Block(island, "Display case lid", new(0, 1.54f, 0), new(1.79f, 0.05f, 1.42f), art.Glass);
            }

            if (kind is ShopKind.Hardware or ShopKind.LiftEquipment)
            {
                Block(island, "Bench tool rail", new(0, 1.37f, 0), new(1.82f, 0.66f, 0.13f), art.Wood);
            }

            for (int i = 0; i < 3; i++)
            {
                Product(island, art, kind, new((i - 1) * 0.52f, 1.23f, -0.36f), i + 2);
                Product(island, art, kind, new((i - 1) * 0.52f, 1.23f, 0.37f), i + 4);
            }
            return null;
        }

        public static MallCustomer BuildCustomer(Transform templates, MallArt art)
        {
            var customer = Group(templates, "Customer", Vector3.zero);
            var visual = MallPeople.Build(customer, art, false);
            AddWalker(customer);
            var component = customer.gameObject.AddComponent<MallCustomer>();
            component.Configure(visual);
            return component;
        }

        public static MallTenant BuildTenant(Transform parent, MallArt art, string name, MallShop template, int maxShare,
            int style, string id = null)
        {
            var root = Group(parent, name, Vector3.zero);
            root.gameObject.SetActive(false);

            root.gameObject.layer = 2;
            var interaction = root.gameObject.AddComponent<CapsuleCollider>();
            interaction.isTrigger = true;
            interaction.height = 1.9f;
            interaction.radius = 0.42f;
            interaction.center = Vector3.up * 0.95f;

            var agent = AddWalker(root);
            agent.enabled = false;
            agent.speed = 3.25f;
            agent.avoidancePriority = 22;
            var tenant = root.gameObject.AddComponent<MallTenant>();
            tenant.Configure(template, maxShare, id ?? $"starter:{template.Kind}", art, style);
            return tenant;
        }

        private static NavMeshAgent AddWalker(Transform person)
        {
            var agent = person.gameObject.AddComponent<NavMeshAgent>();
            agent.radius = 0.28f;
            agent.height = 1.87f;
            agent.acceleration = 12f;
            agent.angularSpeed = 660f;
            agent.stoppingDistance = 0.2f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            return agent;
        }

        private static void Product(Transform parent, MallArt art, ShopKind kind, Vector3 position, int style)
        {
            if (kind == ShopKind.Pets)
            {
                BiscuitArt.Treat(parent,art,position-Vector3.up*.145f,style);
                return;
            }
            if (kind == ShopKind.Records)
            {
                BeatBoxArt.Album(parent,art,position,style);
                return;
            }
            if (kind == ShopKind.Courier)
            {
                ParcelDesk.Box(parent,art,position,.39f,style);
                return;
            }
            if (kind == ShopKind.Collectibles)
            {
                PocketFigures.Capsule(parent, art, position, style);
                return;
            }
            if (kind == ShopKind.Cards)
            {
                CardBox(parent, art, position, style);
                return;
            }

            var color = art.Packaging[style % art.Packaging.Length];
            var item = Group(parent, "Shelf product", position);
            switch (kind)
            {
                case ShopKind.Pharmacy:
                    art.Beveled(item, "Tonic", Vector3.zero, new(.162f,.224f,.155f), art.Cream);
                    Block(item, "Cap", new(0,.126f,0), new(.123f,.053f,.12f), art.Teal);
                    Block(item, "Label", new(0,0,-.079f), new(.155f,.077f,.008f), color);
                    break;
                case ShopKind.Outfitter:
                    art.Beveled(item, "Plate carrier", Vector3.zero, new(.284f,.229f,.16f), art.Navy);
                    for (int i = -1; i <= 1; i++)
                        Block(item, "Pouch", new(i*.087f,-.033f,-.093f), new(.075f,.095f,.046f), art.Black);
                    Block(item, "Patch", new(0,.061f,-.080f), new(.11f,.033f,.01f), art.Mustard);
                    break;
                case ShopKind.Apparel when style % 3 == 0:
                    art.Beveled(item, "Folded sweatshirt", new(0, -0.03f, 0), new(0.33f, 0.12f, 0.21f), color);
                    Block(item, "Size tag", new(-0.096f, -0.01f, -0.112f), new(0.08f, 0.044f, 0.014f), art.Cream);
                    break;
                case ShopKind.Apparel:
                    item.localRotation = Quaternion.Euler(0, style % 2 == 0 ? -28f : 16f, 0);
                    art.Beveled(item, "Sneaker sole", new(0, -0.075f, 0), new(0.16f, 0.05f, 0.29f), art.Cream);
                    art.Beveled(item, "Sneaker upper", new(0, -0.011f, 0), new(0.151f, 0.107f, 0.273f), color);
                    Block(item, "Lace strip", new(0, 0.047f, -0.02f), new(0.086f, 0.02f, 0.092f), art.Ink);
                    break;
                case ShopKind.LanternAtelier:
                    BuildPaperLantern(item, art, color);
                    break;
                case ShopKind.Tabletop:
                case ShopKind.RoleplayClub:
                    Block(item, "Boxed tabletop game", Vector3.zero, new(0.38f, 0.32f, 0.15f), color);
                    Block(item, "Game box label", new(0, 0.034f, -0.079f), new(0.29f, 0.126f, 0.018f), art.Cream);
                    break;
                case ShopKind.Pantry when style % 2 == 0:
                    Shape(PrimitiveType.Cylinder, item, "Beverage can", new(0, -0.025f, 0), new(0.19f, 0.143f, 0.19f), color);
                    Shape(PrimitiveType.Cylinder, item, "Aluminum lid", new(0, 0.122f, 0), new(0.192f, 0.01f, 0.192f), art.Cream);
                    break;
                case ShopKind.Pantry:
                    Block(item, "Snack carton", Vector3.zero, new(0.3f, 0.35f, 0.19f), color);
                    Block(item, "Carton label", new(0, 0.025f, -0.099f), new(0.22f, 0.12f, 0.013f), art.Cream);
                    break;
                case ShopKind.Electronics:
                case ShopKind.Components:
                case ShopKind.Robotics:
                case ShopKind.ResearchLab:
                    Block(item, "Device stand", new(0, -0.137f, 0), new(0.33f, 0.076f, 0.24f), art.Ink);
                    Block(item, "Demo device", new(0, 0.042f, 0), new(0.22f, 0.282f, 0.09f), art.Ink);
                    Block(item, "Demo screen", new(0, 0.05f, -0.049f), new(0.173f, 0.211f, 0.016f), color);
                    break;
                case ShopKind.Jeweler:
                    Block(item, "Jewelry box", new(0, -0.075f, 0), new(0.29f, 0.17f, 0.25f), art.Ink);
                    Block(item, "Watch band", new(0, 0.035f, 0), new(0.078f, 0.06f, 0.17f), color);
                    Shape(PrimitiveType.Cylinder, item, "Watch face", new(0, 0.065f, 0), new(0.095f, 0.02f, 0.095f), art.Cream);
                    break;
                case ShopKind.HomeGoods:
                    Block(item, "Housewares carton", Vector3.zero, new(0.28f, 0.32f, 0.22f), art.Cream);
                    Block(item, "Product label", new(0, 0.028f, -0.115f), new(0.21f, 0.14f, 0.015f), color);
                    break;
                case ShopKind.Hardware:
                    Block(item, "Tool case", new(0, -0.019f, 0), new(0.35f, 0.23f, 0.21f), style % 2 == 0 ? art.Mustard : art.Teal);
                    Block(item, "Case handle", new(0, 0.122f, 0), new(0.13f, 0.066f, 0.046f), art.Ink);
                    Block(item, "Case latch", new(0, 0.004f, -0.113f), new(0.063f, 0.077f, 0.025f), art.Ink);
                    break;
                case ShopKind.LiftEquipment:
                    Shape(PrimitiveType.Cylinder, item, "Cable spool", Vector3.zero, new(0.27f, 0.11f, 0.27f), art.Ink);
                    Shape(PrimitiveType.Cylinder, item, "Spool flange", new(0, 0.109f, 0), new(0.30f, 0.022f, 0.30f), art.Coral);
                    Shape(PrimitiveType.Cylinder, item, "Spool core", new(0, 0.139f, 0), new(0.105f, 0.018f, 0.105f), art.Wood);
                    break;
                case ShopKind.Accounting:
                case ShopKind.Marketing:
                case ShopKind.Security:
                case ShopKind.Leasing:
                case ShopKind.Investigations:
                    Block(item, "Ledger binder", Vector3.zero, new(0.22f, 0.35f, 0.22f), color);
                    Block(item, "Binder label", new(0, 0.055f, -0.115f), new(0.14f, 0.10f, 0.015f), art.Cream);
                    break;
                case ShopKind.Cafe when style % 2 == 0:
                    Shape(PrimitiveType.Cylinder, item, "Coffee cup", new(0, -0.036f, 0), new(0.185f, 0.139f, 0.185f), art.Cream);
                    Shape(PrimitiveType.Cylinder, item, "Cup sleeve", new(0, -0.024f, 0), new(0.191f, 0.07f, 0.191f), art.Wood);
                    Shape(PrimitiveType.Cylinder, item, "Lid", new(0, 0.109f, 0), new(0.198f, 0.014f, 0.198f), art.Ink);
                    break;
                case ShopKind.Cafe:
                    Block(item, "Pastry tray", new(0, -0.145f, 0), new(0.34f, 0.06f, 0.28f), art.Cream);
                    for (int side = -1; side <= 1; side += 2)
                        Shape(PrimitiveType.Sphere, item, "Bun", new(side * 0.078f, -0.08f, 0), new(0.14f, 0.128f, 0.17f), art.Mustard);
                    break;
                case ShopKind.Deli:
                    Block(item, "Lunch box", new(0, -0.08f, 0), new(0.35f, 0.18f, 0.27f), art.Cream);
                    Block(item, "Box sleeve", new(0.015f, -0.078f, -0.142f), new(0.16f, 0.145f, 0.022f),
                        style % 2 == 0 ? art.Leaf : art.Mustard);
                    Block(item, "Box tab", new(0.04f, 0.02f, -0.075f), new(0.13f, 0.022f, 0.11f), art.Wood);
                    break;
            }
        }

        internal static void BuildPaperLantern(Transform lantern, MallArt art, Material paint)
        {
            Shape(PrimitiveType.Sphere, lantern, "Paper shade", Vector3.zero, new(0.28f, 0.29f, 0.28f), paint);
            foreach (int side in new[] { -1, 1 })
                Shape(PrimitiveType.Cylinder, lantern, "Brass rim", Vector3.up * (side * 0.102f),
                    new(0.15f, 0.015f, 0.15f), art.Mustard);
            Block(lantern, "Candle bead", new(0, -0.045f, -0.137f), new(0.045f, 0.071f, 0.025f), art.Lamp);
            Block(lantern, "Hanging tab", new(0, 0.160f, 0), new(0.047f, 0.095f, 0.048f), art.Ink);
        }

        private static void CardBox(Transform parent, MallArt art, Vector3 position, int color)
        {
            var box = Group(parent, "Card pack", position);
            Block(box, "Foil wrapper", Vector3.zero, new(0.32f, 0.35f, 0.17f), art.Packaging[color % art.Packaging.Length]);
            Block(box, "Title band", new(0, -0.09f, -0.092f), new(0.26f, 0.074f, 0.011f), art.Ink);
            Star(box, art, new(0, 0.039f, -0.095f), art.Cream, 0.31f);
        }

        private static void Star(Transform parent, MallArt art, Vector3 position, Material material, float scale = 1f)
        {
            var star = Group(parent, "Comet mark", position);
            var diamond = Block(star, "Diamond", Vector3.zero, new Vector3(0.23f, 0.23f, 0.025f) * scale, material);
            diamond.transform.localRotation = Quaternion.Euler(0, 0, 45);
            Block(star, "Comet tail", new Vector3(-0.2f, -0.032f, 0) * scale, new Vector3(0.26f, 0.038f, 0.024f) * scale, material);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal static partial class MallFixtures
    {
        // A tenant owns all fixtures, stock and counters. Ending a lease leaves the entire shell clear.
        private static MallShop BuildBigBox(Transform templates, MallArt art, ShopKind kind)
        {
            var (name, line, ticket, paint, counterSpot) = kind switch
            {
                ShopKind.Warehouse => ("House Depot Warehouse", "Building supplies", 3800, art.Mustard, new Vector3(6.6f,0,-13)),
                ShopKind.Department => ("Rowan & Finch", "Department store", 4200, art.Teal, new Vector3(7.2f,0,-10.2f)),
                ShopKind.Superstore => ("Freshway Market", "Supercenter", 3100, art.Leaf, new Vector3(6.9f,0,-16)),
                _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
            };
            var shop = Group(templates, name, Vector3.zero);
            var face = Group(shop, "Store entrance", Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
                Block(face, "Suspension", new(s*4.75f,5.67f,0), new(0.045f,3.44f,0.045f), art.Ink);
            Block(face, "Store header", new(0,3.64f,0), new(10.72f,0.96f,0.39f), art.Ink);
            MallShopBanner.Build(face, art, kind, name, line, paint);
            var reverse = Group(face, "Inside letterboard", Vector3.zero, 180);
            art.Lettering(reverse, name.ToUpperInvariant(), new(0,3.64f,-0.212f), 0.105f, art.Cream.color);
            Block(face, "Shop hours post", new(5.48f,1.62f,0), new(0.15f,3.24f,0.16f), art.Ink, true);
            Block(face, "Shop hours", new(5.48f,1.65f,0), new(1.46f,0.5f,0.22f), art.Ink);
            var hours = art.Lettering(face, "OPEN", new(5.48f,1.65f,-0.13f), 0.051f, art.Cream.color);

            var interior = Group(shop, "Sales floor", Vector3.zero);
            var stock = Group(interior, line, Vector3.zero);
            var stops = new List<Transform>();
            Block(stock, "Store floor", new(0,0.013f,0), new(49.66f,0.024f,49.66f),
                kind == ShopKind.Department ? art.Linen : kind == ShopKind.Superstore ? art.Stone : art.Plaster);
            for (int i = 0; i < 4; i++)
            {
                var side = Group(stock, "Brand wall", Vector3.zero, i * 90f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var wall = Group(side, "Department band", new(s*17f,4.84f,24.68f));
                    Block(wall, "Color band", Vector3.zero, new(15.65f,1.5f,0.14f), paint);
                    Block(wall, "Reveal", new(0,-0.85f,0), new(15.65f,0.16f,0.16f), art.Ink);
                    Block(wall, "Stripe", new(0,0.89f,0), new(15.65f,0.11f,0.16f), art.Cream);
                    if (s > 0)
                        art.Lettering(wall, name.ToUpperInvariant(), new(0,0,-0.082f), 0.154f,
                            (kind == ShopKind.Warehouse ? art.Ink : art.Cream).color);
                    else
                        for (int stripe = -2; stripe <= 2; stripe++)
                            Block(wall, "Brand detail", new(stripe*0.97f,0,-0.084f),new(0.53f,1.27f,0.025f),art.Cream)
                                .transform.localRotation = Quaternion.Euler(0,0,-24);
                }
            }
            switch (kind)
            {
                case ShopKind.Warehouse: WarehouseAisles(stock, art, stops); break;
                case ShopKind.Department: DepartmentGalleries(stock, art, stops); break;
                case ShopKind.Superstore: MarketAisles(stock, art, stops); break;
            }

            var counter = Group(interior, "Main checkout", counterSpot);
            Block(counter, "Cash desk", new(0,0.5f,0), new(1.2f,1,3.8f), paint, true);
            Block(counter, "Worktop", new(0,1.04f,0), new(1.34f,0.12f,3.94f), art.Ink);
            Block(counter, "Packing station", new(0,1.106f,1.08f), new(1.14f,0.02f,1.44f), art.Stone);
            Block(counter, "Terminal", new(0,1.29f,0), new(0.42f,0.38f,0.51f), art.Ink);
            var terminal = TillScreen(counter, art, new(-0.22f,1.29f,0), 90f);
            var checkout = Group(counter, "Pay point", new(-1.19f,0,0));
            var owner = Group(interior, "Store manager", counterSpot + new Vector3(-1.7f,0,-3.55f), 180f);
            var cashier = MallPeople.Build(Group(counter, "Cashier", new(1.06f,0,0), -90f), art, true);
            cashier.Dress((int)kind, paint, art.Skin[4]);
            var receipt = art.Lettering(shop, "", counterSpot + new Vector3(-0.5f,2f,0), 0.071f, art.Teal.color);
            Block(counter, "Till post", new(0,2.24f,1.72f), new(0.095f,2.46f,0.095f), art.Ink);
            StoreLabel(counter, art, "CHECKOUT", new(0,3.36f,1.72f), 3.1f);
            var result = shop.gameObject.AddComponent<MallShop>();
            result.Configure(stops.ToArray(), checkout, owner, cashier, face, interior, stock, counter,
                receipt, terminal, hours, name, line, ticket, kind, null, paint);
            return result;
        }

        private static void StoreLabel(Transform parent, MallArt art, string title, Vector3 position, float width)
        {
            var label = Group(parent, title, position);
            Block(label, "Header", Vector3.zero, new(width,0.59f,0.12f), art.Ink);
            for (int s = -1; s <= 1; s += 2)
            {
                var text = art.Lettering(label, title, new(0,0,s*0.075f), 0.069f, art.Cream.color);
                if (s > 0) text.transform.localRotation = Quaternion.Euler(0,180,0);
                MallOffice.Fit(text,width-0.28f,0.42f);
            }
        }

        private static void WarehouseAisles(Transform floor, MallArt art, List<Transform> stops)
        {
            string[] labels = { "TIMBER", "TOOLS", "LIGHTING", "FASTENERS", "FLOORING", "FIXTURES", "PAINT", "GARDEN" };
            int index = 0;
            foreach (int side in new[] { -1, 1 })
            foreach (float x in new[] { -19f, -11f, 11f, 19f })
            {
                var rack = Group(floor, labels[index], new(x,0,side*13.3f), side > 0 ? 0 : 180);
                Block(rack,"Pallet shelf",new(0,1.61f,0),new(2.24f,3.22f,15.5f),art.Ink,true);
                for (int j=-2; j<=2; j++)
                    for (int s=-1; s<=1; s+=2)
                        Block(rack,"Steel upright",new(s*1.19f,1.85f,j*3.87f),new(0.15f,3.7f,0.15f),art.Coral);
                for (int row=0; row<4; row++)
                {
                    Block(rack,"Steel beam",new(0,0.18f+row*1.12f,0),new(2.45f,0.16f,15.56f),art.Mustard);
                    if (row==3) break;
                    for (int j=0; j<4; j++)
                    {
                        float z=(j-1.5f)*3.87f;
                        bool boards = index is 0 or 4;
                        var paint = boards ? art.Wood : art.Packaging[(row+j+index)%art.Packaging.Length];
                        Block(rack,boards?"Boards":"Crate",new(0,0.695f+row*1.12f,z),new(2.34f,0.86f,3.59f),paint);
                        for (int s=-1; s<=1; s+=2)
                            Block(rack,boards?"Binding":"Shipping label",new(s*1.18f,0.74f+row*1.12f,z),new(0.02f,boards?0.81f:0.34f,boards?0.13f:1.1f),art.Cream);
                    }
                }
                StoreLabel(rack,art,labels[index],new(0,3.88f,-7.68f),3.38f);
                StoreLabel(rack,art,labels[index],new(0,3.88f,7.68f),3.38f);
                // End caps face the customer coming from the main aisle.
                for (int row = 0; row < 3; row++)
                {
                    float y = 0.23f + row * 1.12f;
                    Block(rack,"End shelf",new(0,y,-7.84f),new(2.24f,0.12f,0.43f),art.Mustard);
                    for (int j=-1; j<=1; j++)
                    {
                        var color = art.Packaging[(index+row+1)%art.Packaging.Length];
                        if (index is 3 or 6)
                        {
                            Shape(PrimitiveType.Cylinder,rack,"Paint tin",new(j*.68f,y+.4f,-7.8f),
                                new(.55f,.33f,.55f),color);
                            Shape(PrimitiveType.Cylinder,rack,"Tin lid",new(j*.68f,y+.73f,-7.8f),
                                new(.58f,.025f,.58f),art.Cream);
                        }
                        else
                        {
                            Block(rack,"Tool case",new(j*.68f,y+.42f,-7.83f),new(.58f,.71f,.36f),color);
                            Block(rack,"Sticker",new(j*.68f,y+.5f,-8.02f),new(.35f,.15f,.025f),art.Cream);
                        }
                    }
                }
                stops.Add(Group(rack,"Pick supplies",new(-2.16f,0,0)));
                index++;
            }
            for(int s=-1;s<=1;s+=2)
            {
                Block(floor,"Freight lane",new(s*3.94f,0.032f,0),new(0.14f,0.012f,49.5f),art.Mustard);
                for(int i=0;i<9;i++)
                    Block(floor,"Lane dash",new((i-4)*5.64f,0.034f,s*3.83f),new(2.88f,0.01f,0.13f),art.Mustard);
            }
        }

        private static void DepartmentGalleries(Transform floor, MallArt art, List<Transform> stops)
        {
            foreach(int sx in new[] { -1,1 })
            foreach(int sz in new[] { -1,1 })
            {
                var gallery = Group(floor, "Gallery", new(sx*15.4f,0,sz*14.6f), sz < 0 ? 180f : 0f);
                bool home = sx==sz;
                Block(gallery,"Gallery rug",new(0,0.034f,0),new(14.8f,0.018f,16.7f),home?art.Wool:art.Carpet);
                for (int s = -1; s <= 1; s += 2)
                {
                    Block(gallery,"Pendant wire",new(s*3.37f,5.66f,-4.01f),new(.032f,3.48f,.032f),art.Bronze);
                    Shape(PrimitiveType.Cylinder,gallery,"Brass pendant",new(s*3.37f,3.96f,-4.01f),
                        new(1.68f,.18f,1.68f),art.Bronze);
                    Shape(PrimitiveType.Cylinder,gallery,"Linen shade",new(s*3.37f,3.74f,-4.01f),
                        new(1.56f,.066f,1.56f),art.Lamp);
                }
                var feature = Group(gallery,"Accessories",new(0,0,-6.7f));
                Block(feature,"Display platform",new(0,.25f,0),new(2.35f,.5f,1.66f),art.Bronze,true);
                for (int i = -1; i <= 1; i++)
                {
                    float height = i == 0 ? 1.36f : .92f;
                    Block(feature,"Plinth",new(i*.71f,height*.5f,0),new(.65f,height,.72f),art.Cream);
                    art.Beveled(feature,"Bag",new(i*.71f,height+.32f,0),new(.61f,.64f,.46f),i==0 ? art.Mustard : art.Coral,true);
                    Block(feature,"Handle",new(i*.71f,height+.74f,0),new(.27f,.18f,.063f),art.Walnut);
                }
                Block(gallery,"Oak partition",new(0,1.85f,6.55f),new(12.85f,3.7f,0.27f),art.Walnut,true);
                for (int i=-7;i<=7;i++)
                    Block(gallery,"Fluting",new(i*0.83f,1.84f,6.34f),new(0.11f,3.66f,0.15f),art.Wood);
                StoreLabel(gallery,art,home?"LIVING":"FASHION",new(0,3.01f,6.19f),5.25f);
                for (int s=-1;s<=1;s+=2)
                {
                    var set=Group(gallery,home?"Lounge":"Collection",new(s*3.37f,0,2.93f));
                    var color = s>0 ? art.Teal : art.Coral;
                    if (home)
                    {
                        Block(set,"Sofa base",new(0,0.4f,0),new(4.52f,0.72f,1.76f),color,true);
                        art.Beveled(set,"Backrest",new(0,1.04f,0.62f),new(4.53f,1.15f,0.55f),color);
                        for (int i=-1;i<=1;i++)
                            art.Beveled(set,"Cushion",new(i*1.39f,0.77f,-0.24f),new(1.34f,0.27f,1.16f),art.Linen);
                        for(int a=-1;a<=1;a+=2)
                            art.Beveled(set,"Armrest",new(a*2.16f,0.89f,0),new(.36f,.71f,1.75f),color);
                    }
                    else
                    {
                        Block(set,"Plinth",new(0,0.17f,0),new(4.65f,0.34f,1.41f),art.Wood,true);
                        for (int a=-1;a<=1;a+=2)
                            Block(set,"Brass rail",new(a*2.2f,1.17f,0),new(0.075f,2.14f,0.075f),art.Bronze);
                        Block(set,"Rack",new(0,2.2f,0),new(4.52f,0.09f,0.09f),art.Bronze);
                        for(int i=0;i<12;i++)
                        {
                            var shirt=Group(set,"Jacket",new((i-5.5f)*0.36f,1.51f,0),26);
                            Block(shirt,"Hanger",new(0,0.61f,0),new(.04f,.2f,.04f),art.Bronze);
                            art.Beveled(shirt,"Coat",Vector3.zero,new(.23f,1.16f,1.03f),art.Jackets[(i/3+sx+2)%art.Jackets.Length],true);
                        }
                    }
                    stops.Add(Group(set,"Browse",new(0,0,-1.89f)));
                    var table=Group(gallery,"Collection table",new(s*3.37f,0,-4.01f));
                    Block(table,"Base",new(0,0.41f,0),new(3.73f,0.82f,2.08f),art.Walnut,true);
                    Block(table,"Tabletop",new(0,0.88f,0),new(4.1f,0.14f,2.32f),art.Wood);
                    for(int i=-1;i<=1;i++)
                    {
                        if(home)
                        {
                            Block(table,"Lamp base",new(i*1.19f,1.36f,0),new(.16f,.82f,.16f),art.Bronze);
                            art.Beveled(table,"Lamp shade",new(i*1.19f,1.86f,0),new(.89f,.54f,.89f),art.Lamp,true);
                        }
                        else for(int k=0;k<4;k++)
                            art.Beveled(table,"Knitwear",new(i*1.19f,1.07f+k*.2f,0),new(.94f,.18f,1.28f),k%2==0?color:art.Cream);
                    }
                }
            }
        }

        private static void MarketAisles(Transform floor, MallArt art, List<Transform> stops)
        {
            var faces = new List<(Vector3, Vector3)>();
            foreach (int s in new[] { -1, 1 })
                for (int k=0;k<4;k++)
                for (int j=0;j<14;j++)
                    faces.Add((new Vector3((j-6.5f)*1.08f,.53f+k*.6f,s*.884f),new Vector3(.51f,.18f,.019f)));
            var tags = faces.ToArray();
            var fruitPile = new List<(Vector3, Vector3)>();
            for (int layer=0;layer<3;layer++)
            {
                int radius=5-layer;
                for(int x=-radius;x<=radius;x++)
                for(int z=-radius;z<=radius;z++)
                {
                    if(layer<2 && Mathf.Abs(x)<radius && Mathf.Abs(z)<radius) continue;
                    fruitPile.Add((new Vector3(x*.36f,1.16f+layer*.235f,z*.36f),new Vector3(.37f,.34f,.37f)));
                }
            }
            var produce = fruitPile.ToArray();
            foreach(int side in new[] {-1,1})
            {
                for (int i=0; i<4; i++)
                {
                    var shelf=Group(floor,"Grocery aisle",new(side*14.3f,0,5.6f+i*5f));
                    Block(shelf,"Gondola",new(0,1.06f,0),new(15.4f,2.12f,1.57f),art.Teal,true);
                    for(int k=0;k<4;k++)
                    {
                        Block(shelf,"Edge",new(0,.18f+k*.6f,0),new(15.55f,.11f,1.86f),art.Cream);
                        for(int j=0;j<14;j++)
                        {
                            var color=art.Packaging[(i+j/2+k)%art.Packaging.Length];
                            Block(shelf,"Multipack",new((j-6.5f)*1.08f,.48f+k*.6f,0),new(1.01f,.48f,1.74f),color);
                        }
                    }
                    // Repeat one shared mesh for the package graphics on both faces.
                    art.CompoundBeveled(shelf, "Grocery labels", art.Cream, tags);
                    StoreLabel(shelf,art,new[]{"PANTRY","BAKERY","COFFEE","DAIRY"}[i],new(0,2.82f,0),3.2f);
                    stops.Add(Group(shelf,"Shop aisle",new(0,0,-1.75f)));
                }
                for(int j=0;j<2;j++)
                for(int k=0;k<2;k++)
                {
                    var bin=Group(floor,"Produce island",new(side*(12.1f+7.3f*j),0,-7.35f-9f*k));
                    Block(bin,"Produce bin",new(0,.54f,0),new(4.22f,1.08f,4.4f),art.Wood,true);
                    var fruit=(j+k*2) switch {0=>art.Coral,1=>art.Mustard,2=>art.Leaf,_=>art.BannerPurple};
                    art.CompoundBeveled(bin,"Market produce",fruit,produce);
                    Block(bin,"Top rail",new(0,1.07f,0),new(4.29f,.16f,4.45f),art.Walnut);
                    for(int slat=0;slat<3;slat++)
                        Block(bin,"Box slat",new(0,.2f+slat*.3f,0),new(4.24f,.15f,4.42f),art.Walnut);
                    Block(bin,"Price rail",new(0,1.1f,-2.21f),new(4.28f,.28f,.12f),art.Teal);
                    stops.Add(Group(bin,"Pick produce",new(0,0,-3.21f)));
                }
            }
        }
    }
}

using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private GUIStyle lunchName, lunchDetail, lunchTag;

        private void DrawLunchCard()
        {
            lunchName ??= Style(16, FontStyle.Bold, Night);
            lunchDetail ??= Style(13, FontStyle.Normal, Pencil);
            lunchTag ??= Centered(12, Night);
            if (DeviceKey(new Rect(406,42,142,34),$"Menu   {mall.StampCount}/5",!foodColumn)) foodColumn=false;
            if (DeviceKey(new Rect(556,42,186,34),"The Daily Bite",foodColumn)) foodColumn=true;
            if (foodColumn) { DrawDailyBite(); return; }
            Rounded(new Rect(215,87,642,72), Night, 10);
            GUI.Label(new Rect(232,96,482,27), mall.LunchCardHint, action);
            string detail = mall.ActiveLunch == Lunch.None ? "Click a food court counter to order. One perk at a time." :
                $"{LunchMenu.Dish(mall.ActiveLunch).Name}    /    {Mathf.CeilToInt(mall.LunchRemaining)}s left";
            GUI.Label(new Rect(232,124,456,24), detail, caption);
            Rounded(new Rect(725,102,112,42), Mint, 8);
            GUI.Label(new Rect(725,102,112,42), mall.LunchPrice + "   /   " + mall.LunchDuration + "s", keyDark);

            for (int i = 0; i < LunchMenu.Count; i++)
            {
                var dish = (Lunch)(i+1);
                var item = LunchMenu.Dish(dish);
                var vendor = mall.LunchVendor(dish);
                bool active = mall.ActiveLunch == dish;
                bool tried = mall.HasStamp(dish);
                float y = 170 + 69 * i;
                Rounded(new Rect(215, y, 642, 63), active ? Sea : Color.white, 8);
                if (active) Rounded(new Rect(218, y + 3, 636, 57), new(.87f,1,.94f), 6);
                Rounded(new Rect(225, y + 8, 47, 47), Night, 9);
                DrawMealIcon(249, y + 31, dish);
                GUI.Label(new Rect(284, y + 7, 181, 24), item.Name, lunchName);
                GUI.Label(new Rect(284, y + 31, 343, 23), item.Effect, lunchDetail);
                if (tried && !mall.Delivers(dish))
                {
                    Rounded(new Rect(446, y + 9, 73, 20), Mint, 6);
                    GUI.Label(new Rect(446, y + 9, 73, 20), active ? "Active" : "Tried", lunchTag);
                }
                if (mall.Delivers(dish))
                {
                    bool ready=vendor!=null && mall.LunchUnavailable(vendor.Shop,dish)==null;
                    if (DeviceKey(new Rect(415,y+5,119,30),active ? "Active" : ready ? "Order "+mall.LunchPrice :
                        mall.Phase!=MallPrototype.DayPhase.Trading || vendor==null ? "Closed" : "On hold",true,false,ready)
                        && mall.OrderRemotely(dish)) return;
                }
                GUI.Label(new Rect(552, y + 7, 195, 24), mall.Supplier(item.Kind), deviceText);
                GUI.Label(new Rect(552, y + 31, 194, 23), mall.LunchLocation(dish, vendor), lunchDetail);
                if (vendor != null && mall.Progression.MinimapBuilt &&
                    DeviceKey(new Rect(751, y + 12, 94, 39), "Track") && mall.TrackLunch(vendor)) return;
            }
        }

        private static void DrawMealIcon(float x, float y, Lunch dish, float scale = 1)
        {
            Color crust = new(.96f,.64f,.28f), sauce = new(1f,.35f,.27f), cheese = new(1f,.82f,.29f);
            Color coffee = new(.53f,.31f,.21f), leaf = new(.4f,.84f,.42f);
            void Mark(float dx, float dy, float w, float h, Color tint, float radius = 1) =>
                Rounded(new Rect(x + (dx-w*.5f)*scale, y + (dy-h*.5f)*scale, w*scale, h*scale), tint, radius*scale);

            switch (dish)
            {
                case Lunch.Coffee:
                    Mark(0, 1, 21, 30, Cream, 3);
                    Mark(0, -13, 26, 6, crust, 2);
                    Mark(0, -16, 20, 3, crust);
                    Mark(0, 2, 23, 16, coffee, 2);
                    Mark(-2, 3, 5, 8, crust, 3);
                    Mark(2, 0, 5, 8, crust, 3);
                    break;
                case Lunch.Club:
                    Mark(0, 10, 33, 9, crust, 4);
                    Mark(0, 5, 34, 5, sauce);
                    Mark(-1, 1, 38, 5, leaf, 2);
                    Mark(0, -3, 33, 5, cheese, 2);
                    Mark(0, -9, 35, 11, Cream, 5);
                    Mark(0, -8, 24, 3, crust);
                    break;
                case Lunch.Pizza:
                    Mark(0, 0, 37, 37, crust, 19);
                    Mark(0, 0, 31, 31, cheese, 16);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * Mathf.PI * .4f;
                        Mark(9 * Mathf.Sin(a), -9 * Mathf.Cos(a), 7, 7, sauce, 4);
                    }
                    Mark(0, 0, 5, 5, sauce, 3);
                    break;
                case Lunch.Noodles:
                    for (int i = 0; i < 3; i++) Mark(-10 + i*5, -6, 3, 12 + 4*i, cheese);
                    Mark(8, -8, 3, 18, crust);
                    Mark(13, -7, 3, 17, crust);
                    Mark(0, 6, 32, 18, sauce, 8);
                    Mark(0, 0, 37, 5, Cream, 2);
                    Mark(0, 15, 15, 4, Cream);
                    Mark(0, 7, 8, 3, cheese);
                    break;
                case Lunch.Gelato:
                    Mark(0, -10, 17, 17, Cream, 9);
                    Mark(0, -17, 7, 7, sauce, 4);
                    Mark(-8, -2, 17, 17, new(1,.53f,.65f), 9);
                    Mark(8, -2, 17, 17, Mint, 9);
                    Mark(0, 10, 26, 15, Sea, 4);
                    Mark(0, 4, 32, 5, Cream);
                    Mark(0, 11, 10, 4, Mint);
                    break;
            }
        }
    }
}

using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private PocketPal chosenPal = PocketPal.Nibbles;
        private GUIStyle palName, palEffect;

        private void DrawCharms()
        {
            palName ??= Centered(17,Night);
            palEffect ??= Centered(13,Pencil);
            bool ready = mall.CanHostRush;
            bool featured = mall.FeaturedToy != PocketPal.None;
            bool done = mall.FanSales >= MallPrototype.ToyGoal;
            bool owned = mall.OwnCharm(chosenPal);
            var host = mall.ToyOwner;
            int count = 0;
            for (int i=1; i<=PocketFigures.Count; i++)
                if (mall.OwnCharm((PocketPal)i)) count++;
            GUI.Label(new Rect(553,48,192,24), $"COLLECTED    {count} / {PocketFigures.Count}",deviceSmall);

            string status = host == null ? "Open Pocket Parade" :
                featured ? $"Toy rush    /    {mall.FeaturedToy}" : "Pocket Parade    /    Toy rush";
            string hint = host == null ? mall.ToyRecruitStatus() :
                featured ? done ? "Rush complete. Come back tomorrow." :
                    mall.ToyFansActive ? $"{mall.FanSales} / {MallPrototype.ToyGoal} fan sales    ·    Six collectors invited" :
                    "The fans went home. Try again tomorrow." :
                host.Shop.OnStrike ? "Settle the strike to reopen." :
                mall.Phase != MallPrototype.DayPhase.Trading ? "Start a rush during trading." :
                !host.AtDestination ? "Waiting for the owner." :
                !ready ? $"Start with at least {MallPrototype.ToyCutoff}s left." :
                owned ? "Three fan sales pay an extra $18." :
                "Three fan sales unlock your chosen charm.";
            Rounded(new Rect(215,87,642,72),Night,10);
            GUI.Label(new Rect(232,96,450,27),status,action);
            GUI.Label(new Rect(232,124,452,24),hint,caption);
            if (host == null)
            {
                bool focused = mall.RecruitmentFocus == ShopKind.Collectibles;
                if (DeviceKey(new Rect(664,103,176,40), "Recruit shop", focused, true,
                    mall.CanFocusDirectoryShop(ShopKind.Collectibles) && !mall.RecruitmentPaused))
                    mall.SetRecruitmentFocus(focused ? (ShopKind?)null : ShopKind.Collectibles);
            }
            else if (DeviceKey(new Rect(664,103,176,40), "Track shop",false,true,mall.Progression.MinimapBuilt))
            {
                mall.SelectWaypoint(MapDestination.ToyShop);
                mall.CloseTablet();
                return;
            }
            for (int i=0; i<PocketFigures.Count; i++)
            {
                var pal = (PocketPal)(i+1);
                float x = 215 + (i%3)*217, y = 171 + (i/3)*132;
                var rect = new Rect(x,y,208,124);
                bool picked = chosenPal == pal, worn = mall.WornCharm == pal;
                Rounded(rect, picked ? Sea : rect.Contains(Event.current.mousePosition) ? new(.44f,.68f,.65f) : Soft,11);
                Rounded(new Rect(x+3,y+3,202,118),picked ? new(.89f,1f,.94f) : Color.white,9);
                Rounded(new Rect(x+9,y+9,190,64),Night,7);
                DrawPalIcon(x+104,y+43,pal);
                var badge = worn ? Mint : mall.OwnCharm(pal) ? Soft : new Color(.78f,.83f,.84f);
                string tag = worn ? "Worn" : mall.OwnCharm(pal) ? "Owned" : "Locked";
                Rounded(new Rect(x+137,y+13,58,21),badge,5);
                GUI.Label(new Rect(x+137,y+12,58,22),tag,keyDark);
                GUI.Label(new Rect(x+2,y+75,204,22),pal.ToString(),palName);
                GUI.Label(new Rect(x+2,y+96,204,21),PocketFigures.Effect(pal),palEffect);
                if (GUI.Button(rect,GUIContent.none,GUIStyle.none))
                {
                    chosenPal = pal;
                    return;
                }
            }
            string clip = mall.WornCharm == PocketPal.None ? "Empty" : mall.WornCharm.ToString();
            GUI.Label(new Rect(215,435,316,26),$"Charm clip   /   {clip}",deviceText);
            if (DeviceKey(new Rect(215,469,130,42),"Wear",mall.WornCharm == chosenPal,false,owned))
                mall.WearCharm(chosenPal);
            if (DeviceKey(new Rect(353,469,130,42),"Remove",false,false,mall.WornCharm != PocketPal.None))
                mall.WearCharm(PocketPal.None);
            if (DeviceKey(new Rect(501,469,356,42),$"Start toy rush   ·   {chosenPal}",true,false,ready) &&
                mall.StartToyRush(chosenPal)) mall.CloseTablet();
        }

        // Flat, front-facing silhouettes echo the six figures in the physical display.
        private static void DrawPalIcon(float x, float y, PocketPal pal, float scale=1f)
        {
            var color = pal switch
            {
                PocketPal.Nibbles => new Color(1,.50f,.37f),
                PocketPal.Hops => new Color(.42f,.82f,.52f),
                PocketPal.Byte => new Color(.52f,.82f,.99f),
                PocketPal.Toast => new Color(.86f,.52f,.29f),
                PocketPal.Bonk => new Color(.9f,.93f,1),
                _ => new Color(1,.79f,.24f)
            };
            void Mark(float dx, float dy, float w, float h, Color tint, float r=2) =>
                Rounded(new Rect(x+(dx-w/2)*scale,y+(dy-h/2)*scale,w*scale,h*scale),tint,r*scale);
            Mark(0,17,29,15,color,6);
            Mark(0,19,16,9,Cream,4);
            Mark(0,-2,46,32,color,8);
            if (pal == PocketPal.Toast)
            {
                Mark(0,-14,52,15,color,7);
                Mark(0,-2,37,25,Cream,5);
                Mark(6,-21,14,6,new(1f,.83f,.26f));
            }
            if (pal == PocketPal.Byte)
            {
                Mark(0,-3,39,19,Night,5);
                Mark(0,-21,3,9,color);
                Mark(0,-25,9,7,DangerRed,3);
            }
            if (pal == PocketPal.Puddle)
            {
                Mark(0,-20,9,10,color,4);
                Mark(0,4,22,7,DangerRed,3);
            }
            for (int s=-1;s<=1;s+=2)
            {
                if (pal==PocketPal.Nibbles) Mark(s*15,-18,13,15,color,4);
                if (pal==PocketPal.Hops) Mark(s*12,-16,18,18,color,9);
                if (pal==PocketPal.Byte) Mark(s*23,-3,6,13,Sea);
                if (pal==PocketPal.Bonk)
                {
                    Mark(s*12,-19,10,23,color,5);
                    Mark(s*12,-21,4,13,new(.96f,.6f,.6f));
                }
                float eyes = pal==PocketPal.Hops ? -15 : -5;
                Mark(s*11,eyes,6,8,pal==PocketPal.Byte?Mint:Night);
                if (pal!=PocketPal.Byte) Mark(s*11-1,eyes-2,2,2,Color.white,0);
                Mark(s*10,23,12,6,pal==PocketPal.Puddle?DangerRed:color,3);
            }
            if (pal!=PocketPal.Puddle) Mark(0,4,8,3,pal==PocketPal.Byte?Mint:Night);
        }
    }
}

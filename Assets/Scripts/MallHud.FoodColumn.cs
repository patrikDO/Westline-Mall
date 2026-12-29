using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private bool foodColumn, missedWindow;
        private readonly List<Vector2Int> courts=new();
        private int courtSession=-1, courtIndex;
        private readonly MallTenant[] menuTenants=new MallTenant[LunchMenu.Count];
        private readonly MallWalkRoute criticRoute=new();
        private GUIStyle biteTitle, biteHint, biteQuote, biteSmall;

        private static void DrawBiteStar(float x,float y,Color gold)
        {
            // A small block-printed star, independent of installed font glyphs.
            void Row(float top,float left,float width) => Paint(new Rect(x+left,y+top,width,3),gold);
            Row(-10,-1.5f,3);
            Row(-7,-3,6);
            Row(-4,-10,20);
            Row(-1,-7,14);
            Row(2,-5,10);
            Row(5,-6,4);
            Row(5,2,4);
        }

        private static void DrawBitePortrait(float x,float y)
        {
            if (Event.current.type!=EventType.Repaint) return;
            Color coral=new(.97f,.39f,.3f), skin=new(.89f,.64f,.45f), purple=new(.44f,.32f,.66f);
            void Box(float a,float b,float w,float h,Color c,float r=1) =>
                Rounded(new Rect(x+a,y+b,w,h),c,r);
            Box(-52,-52,104,104,StarGold,52);
            Box(-48,-48,96,96,Tile,48);
            Box(-34,22,68,21,purple,11);
            Box(-19,22,38,6,Cream);
            Box(-9,28,18,7,coral);
            Box(-5,32,10,12,coral);
            Box(-36,-4,72,11,skin,5);
            Box(-27,-21,54,45,skin,12);
            Box(-27,-23,54,9,Night,3);
            Box(-40,-38,70,21,coral,10);
            Box(-29,-43,50,10,coral,5);
            Box(-6,-47,8,7,coral,3);
            Box(6,-38,19,14,Cream);
            Box(9,-35,13,2,Night);
            Box(9,-30,8,2,Night);
            Box(-25,-5,50,3,Night);
            for(int i=-1;i<=1;i+=2)
            {
                Box(i*13-11,-13,22,21,Night,9);
                Box(i*13-8,-10,16,15,Cream,7);
                Box(i*13-2,-8,6,11,Night,3);
            }
            Box(-4,13,11,3,Night);
            Box(6,10,4,4,Night);
        }

        private void DrawDailyBite()
        {
            if (courtSession!=mall.TabletSession || courts.Count!=mall.CourtCount)
            {
                courtSession=mall.TabletSession;
                missedWindow=false;
                mall.ListCourts(courts);
                int local=courts.IndexOf(mall.MapCellAt(mall.PlayerPosition));
                courtIndex=local<0 ? Mathf.Clamp(courtIndex,0,Mathf.Max(0,courts.Count-1)) : local;
            }
            biteQuote ??= new GUIStyle(Centered(15,Cream)) {wordWrap=true,fontStyle=FontStyle.Normal};
            biteSmall ??= Centered(13,StarGold);
            bool done=mall.Published, active=mall.ReviewingFood;
            Rounded(new Rect(215,87,210,427),Night,11);
            GUI.Label(new Rect(222,97,196,26),"THE DAILY BITE",biteSmall);
            DrawBitePortrait(320,183);
            GUI.Label(new Rect(224,241,192,27),"Kit Crumb",blockText);
            for(int i=0;i<3;i++)
                DrawBiteStar(291+i*29,284,!done || i<mall.Stars ? StarGold : Occupied);
            string quote=done ? "\""+mall.ReviewText+"\"" : active ?
                "“A little "+mall.SideDish.ToLowerInvariant()+" on the side, please.”" :
                "“Bring me a side from another stall for a shot at three stars.”";
            GUI.Label(new Rect(232,299,176,88),quote,biteQuote);
            Paint(new Rect(231,393,178,1),Occupied);
            GUI.Label(new Rect(222,404,196,27),$"Delivery   {mall.FeaturedCount} / 5",blockText);
            GUI.Label(new Rect(231,432,178,66),mall.FeaturedCount==5 ? "All meals last 90 seconds." :
                mall.FeaturedCount==0 ? "Three stars unlock orders from the Menu tab." :
                "Order from Menu. Unlock all five for 90s meals.",biteQuote);

            if (courts.Count==0)
            {
                Rounded(new Rect(439,87,418,427),Color.white,10);
                GUI.Label(new Rect(472,222,352,40),"No food courts yet",itemHeader);
                GUI.Label(new Rect(472,265,333,76),"Build a food court and lease a stall to invite Kit for lunch.",deviceNote);
                return;
            }

            if (courts.Count>1)
            {
                if (DeviceKey(new Rect(751,88,48,36),"<")) courtIndex=(courtIndex+courts.Count-1)%courts.Count;
                if (DeviceKey(new Rect(809,88,48,36),">")) courtIndex=(courtIndex+1)%courts.Count;
            }
            var court=courts[courtIndex];
            GUI.Label(new Rect(441,87,305,36),"Food court   /   "+mall.BlockId(court),itemHeader);
            int choices=0;
            for(int i=1;i<=LunchMenu.Count;i++)
            {
                var t=menuTenants[i-1]=mall.CourtKitchen((Lunch)i,court);
                if (t!=null && t.Shop.ServingLunch) choices++;
            }
            string note=done ? mall.ReviewStoreOpen ?
                $"{mall.KitchenName}    /    +{mall.Stars*2} readers tomorrow" : "Reviewed stall closed. No readers due." :
                active ? !mall.HasSide ? "Pick up a side at "+mall.ReviewGoal :
                mall.AtTable ? $"Serve Kit at the table   /   {mall.ReviewLeft}s left" : "Meet Kit at the table." :
                missedWindow ? "Kit can't get here before closing." :
                !mall.ReviewWindow ? "Invite Kit before the last minute of trading." :
                mall.KitHeadingOut ? "Kit is heading out. Close the tablet and try again soon." :
                !mall.CanInvite ? "Full house. Try again in a moment." :
                choices==0 ? "Kit needs an open stall." :
                choices==1 ? "Water earns two stars. Try two stalls for three." :
                "Pick one dish for today's review.";
            GUI.Label(new Rect(442,123,415,32),note,deviceNote);
            for(int i=1;i<=LunchMenu.Count;i++)
            {
                var dish=(Lunch)i;
                var item=LunchMenu.Dish(dish);
                var vendor=menuTenants[i-1];
                bool serving=vendor!=null && vendor.Shop.ServingLunch;
                bool chosen=(active || done) && mall.ReviewMeal==dish && vendor?.TenantId==mall.ReviewKitchen;
                float y=161+(i-1)*72;
                Rounded(new Rect(439,y,418,65),chosen ? Mint : Color.white,9);
                Rounded(new Rect(448,y+9,47,47),serving ? Night : Pencil,8);
                DrawMealIcon(471,y+32,dish,.95f);
                GUI.Label(new Rect(505,y+8,189,24),item.Name,lunchName);
                GUI.Label(new Rect(505,y+32,221,23),vendor?.Shop.ShopName ?? mall.Supplier(item.Kind),lunchDetail);
                if (mall.Delivers(dish))
                {
                    Rounded(new Rect(691,y+18,30,30),Night,15);
                    DrawBiteStar(706,y+33,StarGold);
                }
                string button=chosen ? done ? "Reviewed" : "Invited" : vendor==null ? "No stall" :
                    !serving ? "Closed" : done || active ? "Tomorrow" : "Invite";
                if (DeviceKey(new Rect(731,y+12,115,41),button,true,false,serving && mall.CanInvite))
                {
                    if (mall.InviteCritic(vendor)) return;
                    missedWindow=true;
                }
            }
        }

        private void DrawCriticGuide(float y)
        {
            biteTitle ??= new GUIStyle(action);
            biteHint ??= new GUIStyle(caption);
            Rounded(new Rect(24,y,318,75),Ink,8);
            if (!mall.ReviewingFood)
            {
                if (mall.Published)
                {
                    for(int i=0;i<3;i++) DrawBiteStar(49+i*24,y+19,i<mall.Stars ? StarGold : Occupied);
                    string news=mall.NewDelivery ? "Delivery   /   Tab   ·   Lunch" : mall.KitchenName;
                    MapText(new Rect(118,y+7,205,22),news,biteTitle,15);
                    MapText(new Rect(40,y+28,286,23),"\""+mall.ReviewText+"\"",biteTitle,14);
                    string extra=mall.ReviewStoreOpen ? $"+{mall.Stars*2} readers tomorrow" : "Reviewed stall closed";
                    GUI.Label(new Rect(41,y+50,282,21),extra,caption);
                }
                else
                {
                    MapText(new Rect(41,y+9,281,25),mall.ReviewHeadline,biteTitle,17);
                    GUI.Label(new Rect(41,y+39,274,26),"The Daily Bite    /    Tab   ·   Lunch",caption);
                }
                return;
            }
            var target=mall.ReviewTarget;
            if (!mall.ReadWayfinding(criticRoute,target,out float angle,out float distance))
            {
                var toward=Vector3.ProjectOnPlane(target-mall.PlayerPosition,Vector3.up);
                distance=toward.magnitude;
                angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(mall.PlayerHeading,Vector3.up),toward,Vector3.up);
            }
            Rounded(new Rect(34,y+10,51,55),Tile,6);
            if ((mall.FacingCritic && mall.CanServeCritic || mall.CollectSideHere) && mall.Pairing!=Lunch.None)
                DrawMealIcon(59,y+37,mall.Pairing);
            else
            {
                DrawRouteArrow(new Vector2(59.5f,y+27),angle);
                deliverySmall ??= Centered(12,Cream);
                GUI.Label(new Rect(34,y+39,51,21),$"{Mathf.RoundToInt(distance)} m",deliverySmall);
            }
            string title=!mall.HasSide ? "Pick up "+mall.SideDish : mall.AtTable ? "Serve Kit Crumb" : "Kit is ordering";
            string hint=!mall.HasSide ? mall.ReviewGoal : mall.AtTable ? mall.SideDish : "Meet Kit at the table";
            if (mall.AtTable) hint+="   /   "+mall.ReviewLeft+"s";
            MapText(new Rect(96,y+8,234,26),title,biteTitle,17);
            MapText(new Rect(96,y+33,234,23),hint,biteHint,14);
            if (mall.AtTable)
                Rounded(new Rect(96,y+60,226f*mall.ReviewLeft/MallPrototype.ReviewSeconds,4),StarGold,2);
        }
    }
}

using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private static void PawPrint(float x,float y,float s,Color color,Color ground)
        {
            Rounded(new Rect(x-16*s,y-16*s,s*32,s*32),ground,16*s);
            Rounded(new Rect(x-7*s,y-1*s,14*s,10*s),color,6*s);
            for(int i=0;i<4;i++)
            {
                float a=(i-1.5f)*.78f;
                Rounded(new Rect(x+(9.7f*Mathf.Sin(a)-2.35f)*s,y-(9*Mathf.Cos(a)+2.9f)*s,4.7f*s,5.8f*s),color,s*2.4f);
            }
        }

        private void DrawDogTag(float width,float height)
        {
            if (mall.BiscuitPosition is not { } at || mall.FacingBiscuit || mall.AtPetStand ||
                (!mall.BagInMouth && !mall.InPursuit && mall.EquippedGadget!=PrototypeRecipe.Whistle) ||
                !mall.CombatScreen(at+Vector3.up*1.4f,out var p)) return;
            float x=width*p.x, y=height*(1-p.y);
            if (p.z<1.15f || y<124 || y>height-90) return;
            PawPrint(x,y+.96f*Mathf.Sin(Time.time*5),.84f,mall.BagInMouth ? ClubGold :
                mall.InPursuit ? DangerRed:Mint,Night);
        }

        private void DogCard(bool owned)
        {
            if (!owned)
            {
                PawPrint(594,323,.88f,ClubGold,Night);
                GUI.Label(new Rect(619,307,218,32),"Fetch & Co.   ·   "+MallPrototype.Money(MallPrototype.AdoptCost),deviceText);
                bool focused=mall.RecruitmentFocus==ShopKind.Pets;
                var shop=mall.PetStore;
                string info=shop!=null ? "Meet Dot or click the dog display in "+mall.BlockId(mall.MapCellAt(shop.Shop.DisplayPosition))+"." :
                    !mall.Progression.CanLease(ShopKind.Pets) ? "Reach Tier 2 and open Corner Pantry." :
                    mall.RecruitmentPaused ? "Resume offers at the leasing computer." :
                    focused ? "Check the offers in the office." : "Lease a regular shop to Dot Barker.";
                GUI.Label(new Rect(577,342,250,82),info,deviceNote);
                if (shop!=null)
                {
                    if (mall.Progression.MinimapBuilt && DeviceKey(new Rect(577,449,257,42),"Track store",true))
                        mall.TrackPetShop();
                }
                else if (mall.CanFocusDirectoryShop(ShopKind.Pets) && !mall.RecruitmentPaused &&
                    DeviceKey(new Rect(577,449,257,42),focused ? "Stop recruiting" : "Recruit Fetch & Co.",true))
                    mall.SetRecruitmentFocus(focused ? (ShopKind?)null:ShopKind.Pets);
                return;
            }

            Rounded(new Rect(576,298,258,139),Night,9);
            PawPrint(604,324,.91f,Night,mall.GoldCollar ? ClubGold:Mint);
            GUI.Label(new Rect(627,309,197,28),mall.HoundResting ? "Biscuit   /   Resting" : "Biscuit",action);
            for(int i=0;i<3;i++)
                Rounded(new Rect(628+64*i,340,58,5),i<mall.BagsToday ? ClubGold : Pencil,2);
            GUI.Label(new Rect(588,351,239,22),$"Bags today   {mall.BagsToday} / 3     Catches   {mall.ThievesStopped}",caption);
            GUI.Label(new Rect(588,373,239,22),mall.GoldCollar ? $"Gold collar   ·   {mall.BagsFound} finds" :
                $"Gold collar   ·   {mall.BagsFound} / {MallPrototype.CollarGoal} finds",receiptStyle);
            bool canTrack=mall.Progression.MinimapBuilt && mall.AwakeDog && !mall.NightActive &&
                mall.Delivery==null && !mall.ReviewingFood;
            if (DeviceKey(new Rect(587,400,canTrack ? 110 : 236,30),
                mall.NightActive ? "Off duty" : mall.HoundResting ? "Call Biscuit" : "Rest",false,true,!mall.NightActive))
                mall.RestDog(!mall.HoundResting);
            if (canTrack && DeviceKey(new Rect(704,400,119,30),"Track",mall.TrackedDestination==MapDestination.Biscuit,true))
            {
                mall.SelectWaypoint(MapDestination.Biscuit);
                mall.CloseTablet();
            }
        }
    }
}

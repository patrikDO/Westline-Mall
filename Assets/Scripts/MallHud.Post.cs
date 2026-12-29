using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private readonly MallWalkRoute parcelPath=new();
        private GUIStyle deliverySmall,dispatchName,dispatchMessage;

        private static void ParcelIcon(float x,float y,Color paper,Color tape,float u)
        {
            Rounded(new Rect(x-10*u,y-7*u,20*u,15*u),paper,1.5f*u);
            Paint(new Rect(x-2*u,y-7*u,4*u,6*u),tape);
            Paint(new Rect(x-7*u,y+3*u,5*u,2*u),tape);
        }

        private void DrawDispatchCard(float y)
        {
            dispatchName ??= new GUIStyle(action);
            dispatchMessage ??= new GUIStyle(receiptStyle);
            if (mall.Delivery is not { } job)
            {
                Rounded(new Rect(24,y,318,40),Ink,7);
                ParcelIcon(46,y+20,StarGold,Ink,1);
                MapText(new Rect(66,y+4,263,32),mall.PostNotice,dispatchMessage,14);
                return;
            }
            var at=mall.DropPoint;
            bool turn=mall.ReadWayfinding(parcelPath,at,out float angle,out float distance);
            if (!turn)
            {
                var toward=Vector3.ProjectOnPlane(at-mall.PlayerPosition,Vector3.up);
                distance=toward.magnitude;
                angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(mall.PlayerHeading,Vector3.up),toward,Vector3.up);
            }
            Rounded(new Rect(24,y,318,75),Ink,8);
            var icon=new Rect(34,y+10,51,55);
            Rounded(icon,Tile,6);
            DrawRouteArrow(new Vector2(59.5f,y+27),angle);
            deliverySmall ??= Centered(12,Cream);
            GUI.Label(new Rect(34,y+39,51,21),$"{Mathf.RoundToInt(distance)} m",deliverySmall);
            MapText(new Rect(96,y+6,234,25),mall.Destination,dispatchName,17);
            var bonus=job.Remaining>0 ? $"Tip   {mall.TipSeconds}s" : "Before close";
            GUI.Label(new Rect(96,y+31,231,22),$"{mall.BlockId(mall.MapCellAt(at))}   /   {job.Done+1} of {job.Count}   /   {bonus}",caption);
            for(int i=0;i<job.Count;i++)
            {
                float step=230f/job.Count;
                Rounded(new Rect(96+i*step,y+58,step-4,5),i<job.Done ? Mint : i==job.Done ? StarGold : Tile,2);
            }
        }

        private void DrawPost()
        {
            mall.PreparePost();
            var job=mall.Delivery;
            bool selecting=job==null && mall.PostStatus==null;
            bool hasShop=mall.PostOffice!=null;
            int total=mall.Progression.Deliveries;
            bool earned=total>=PostRun.StampGoal;
            string place=mall.AtPlatform ? "Shuttle station" : "Zip Post";
            string heading=job!=null ? job.Service+"   /   "+MallPrototype.Money(job.Fee) :
                selecting ? place+"   /   Pick a run" : mall.PostStatus;
            string line=job!=null ? job.Remaining>0 ?
                $"Finish in {mall.TipSeconds}s for a {MallPrototype.Money(job.Bonus)} tip." : "Finish before closing for base pay." :
                mall.Delivered ? "One run per day. New parcels tomorrow." :
                selecting ? "Run through each ring. Finish before closing." :
                !hasShop ? mall.Progression.CanLease(ShopKind.Courier) ? mall.RecruitmentFocus==ShopKind.Courier && mall.WaitingOffers>=MallOffice.OfferCapacity ? "Office full. Review a lease offer first." : "Lease a regular shop bay to Zip Post." :
                    "Open Corner Pantry to unlock the courier." :
                "Collect parcels at the scanner and race to the shops.";
            Rounded(new Rect(215,88,642,76),Night,10);
            ParcelIcon(253,126,StarGold,Night,1.67f);
            GUI.Label(new Rect(290,96,411,28),heading,action);
            GUI.Label(new Rect(290,127,459,24),line,caption);
            if (job!=null && DeviceKey(new Rect(672,105,168,41),"Return parcels",false,true))
            {
                mall.ReturnPost();
                return;
            }

            if (selecting)
            {
                for(int i=0;i<3;i++)
                {
                    var offer=mall.OfferFor(i);
                    float y=176+79*i;
                    bool can=offer!=null && offer.Minimum<=mall.SecondsRemaining;
                    Rounded(new Rect(215,y,642,72),can ? Color.white : Soft,8);
                    Rounded(new Rect(228,y+12,48,48),can ? Sea : Tile,7);
                    GUI.Label(new Rect(228,y+12,48,48),(i+1).ToString(),keyLight);
                    string name=offer==null ? i==0 ? "Local" : i==1 ? "Express" : "Freight" :
                        $"{offer.Service}   /   {offer.Metres} m   /   {MallPrototype.Money(offer.Fee)}";
                    string detail=offer==null ? i==2 && !mall.AtPlatform ? "Pick up at the shuttle station" : "Needs more open shops" :
                        !can ? "Too close to closing" : $"+{MallPrototype.Money(offer.Bonus)} tip within {Mathf.Min(mall.SecondsRemaining,offer.Deadline)}s";
                    GUI.Label(new Rect(293,y+9,375,26),name,deviceText);
                    GUI.Label(new Rect(293,y+35,385,25),detail,deviceNote);
                    if (can && DeviceKey(new Rect(690,y+15,151,42),i==0 ? "Take 1 parcel" : $"Take {i+1} parcels",true))
                    {
                        mall.TakePost(i);
                        return;
                    }
                    if (i==2 && !mall.AtPlatform && mall.HasTransitLobby &&
                        DeviceKey(new Rect(690,y+15,151,42),"Track station",true))
                    {
                        TrackPost(MapDestination.Station);
                        return;
                    }
                }
            }
            else if (job!=null)
            {
                for(int i=0;i<job.Count;i++)
                {
                    float y=176+79*i;
                    Rounded(new Rect(215,y,642,72),job.Done==i ? Mint : Color.white,8);
                    Rounded(new Rect(228,y+12,48,48),Sea,7);
                    GUI.Label(new Rect(228,y+12,48,48),(i+1).ToString(),keyLight);
                    GUI.Label(new Rect(293,y+9,411,26),mall.AddressName(job,i),deviceText);
                    GUI.Label(new Rect(293,y+35,375,25),PostRun.Cargo(job.Day,i,job.Count),deviceNote);
                    GUI.Label(new Rect(691,y+18,140,36),i<job.Done ? "Delivered" : i==job.Done ? "Up next" : "In transit",keyDark);
                }
            }
            else
            {
                Rounded(new Rect(215,176,642,112),Color.white,10);
                GUI.Label(new Rect(235,188,367,29),"Zip Post",itemHeader);
                bool focus=mall.RecruitmentFocus==ShopKind.Courier;
                bool recruit=mall.CanFocusDirectoryShop(ShopKind.Courier) && !mall.RecruitmentPaused;
                string store=hasShop ? "One or two parcels. Look for the counter in the shop." :
                    !mall.Progression.CanLease(ShopKind.Courier) ? "Tier 3   /   Corner Pantry" :
                    mall.RecruitmentPaused ? "Resume offers at the leasing computer." :
                    !mall.Progression.AnalystHired ? "Watch for a lease offer in the office." :
                    focus ? "Recruiting. Check offers at the office." : "Ask your analyst to look for this tenant.";
                GUI.Label(new Rect(235,222,387,54),store,deviceNote);
                if (DeviceKey(new Rect(654,210,184,43),hasShop ? "Track shop" : focus ? "Stop recruiting" : "Recruit shop",true,false,hasShop||recruit))
                {
                    if(hasShop) { TrackPost(MapDestination.PostOffice); return; }
                    mall.SetRecruitmentFocus(focus ? (ShopKind?)null : ShopKind.Courier);
                }
                Rounded(new Rect(215,298,642,111),Color.white,10);
                GUI.Label(new Rect(235,310,380,30),"Shuttle station",itemHeader);
                GUI.Label(new Rect(235,343,387,49),mall.HasTransitLobby ? "Up to three parcels. $5 extra for platform pickups." :
                    "Tier 4   /   Build a shuttle station for freight runs.",deviceNote);
                if (DeviceKey(new Rect(654,332,184,43),"Track station",false,false,mall.HasTransitLobby))
                {
                    TrackPost(MapDestination.Station);
                    return;
                }
            }

            Rounded(new Rect(215,422,642,89),earned ? Mint : Soft,10);
            GUI.Label(new Rect(235,433,330,27),"Return stamp",deviceText);
            GUI.Label(new Rect(235,460,370,40),earned ? "Mark the floor. Click again to return." :
                $"{total} of {PostRun.StampGoal} parcels delivered",deviceNote);
            if(!earned)
            {
                for(int i=0;i<PostRun.StampGoal;i++)
                {
                    var tint=i<total ? Sea : Color.white;
                    Rounded(new Rect(585+51*i,444,43,43),tint,9);
                    ParcelIcon(606+51*i,465,i<total ? Mint : Tile,tint,1.22f);
                }
            }
            else if(DeviceKey(new Rect(654,445,184,42),"Equip stamp",true))
            {
                mall.EquipGadget(PrototypeRecipe.ReturnStamp);
                mall.CloseTablet();
            }
        }

        private void TrackPost(MapDestination location)
        {
            mall.SelectWaypoint(location);
            mall.CloseTablet();
        }
    }
}

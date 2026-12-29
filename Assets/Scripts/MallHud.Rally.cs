using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private static readonly Color ClubGold=new(1f,.79f,.34f);
        private static ShopKind[] brands=>MallPrototype.ClubBrands;
        private int rallySession=-1, rallyPage, rallySlot, rallySeconds, albumPage;
        private List<MallTenant> clubStores;
        private bool showAlbum;
        private GUIStyle clubLabel, clubName, clubLight, clubDark, clubCount, ticketText, ticketNote;

        private static void Seal(float x,float y,float size,Color color,Color check,bool filled)
        {
            float r=size*.5f;
            Rounded(new Rect(x-r,y-r,size,size),color,r);
            if (!filled)
            {
                Rounded(new Rect(x-r+2,y-r+2,size-4,size-4),check,r);
                return;
            }
            var old=GUI.matrix;
            GUI.matrix=RotateHud(old,new(x,y),-45f);
            Rounded(new Rect(x-r*.52f,y-r*.47f,r*.24f,r*.7f),check,1);
            Rounded(new Rect(x-r*.52f,y,r*1.23f,r*.25f),check,1);
            GUI.matrix=old;
        }

        private void DrawClubMarkers(float width,float height)
        {
            if (!mall.RallyBooked) return;
            foreach (var c in mall.Club)
            {
                if (!c.InMall || c.Guest.Body.Down ||
                    !mall.CombatScreen(c.Guest.Body.HeadPosition+Vector3.up*.38f,out var pt) || pt.z>22f) continue;
                float x=pt.x*width, y=(1-pt.y)*height;
                if (y<110 && (x<360 || x>width-222) || y<88 && Mathf.Abs(width*.5f-x)<160 && mall.RallyMessage!=null) continue;
                float flash=c.Ink==0 ? 0 : Mathf.Clamp01(1-(Time.time-c.LastStamp)*1.75f);
                float scale=Mathf.Clamp(10f/pt.z,.65f,1);
                float size=scale*(1+flash*.24f);
                Rounded(new Rect(x-33*size,y-12*size,66*size,24*size),c.Cheered ? Mint : ClubGold,11*size);
                Rounded(new Rect(x-31*size,y-10*size,62*size,20*size),Night,10*size);
                for(int i=0;i<3;i++)
                {
                    bool ink=(c.Ink&(1<<i))!=0;
                    Seal(x+(i-1)*18*size,y,14*size,ink ? ClubGold : Pencil,Night,ink);
                }
            }
        }

        private void DrawRally()
        {
            clubName ??= new GUIStyle(deviceText) { wordWrap=false };
            clubLabel ??= new GUIStyle(deviceSmall) { wordWrap=false };
            ticketText ??= new GUIStyle(action) { wordWrap=false };
            ticketNote ??= new GUIStyle(caption) { wordWrap=false };
            clubLight ??= Centered(13,Cream);
            clubDark ??= Centered(13,Night);
            clubCount ??= Style(24,FontStyle.Bold,Cream);
            bool live=mall.RallyBooked;
            if (rallySession!=mall.TabletSession)
            {
                rallySession=mall.TabletSession;
                mall.PlanRally();
                clubStores=mall.RallyChoices();
                rallySeconds=live ? 0 : mall.RallyTime();
                rallySlot=Mathf.Clamp(rallySlot,0,Math.Max(0,mall.RallyStops.Count-1));
                rallyPage=Mathf.Min(rallyPage,Mathf.Max(0,(clubStores.Count-1)/8));
            }
            if (DeviceKey(new Rect(445,42,137,34),live ? "Scorecard" : "Route",!showAlbum)) showAlbum=false;
            if (DeviceKey(new Rect(590,42,155,34),$"Album   {mall.ClubStamps} / {brands.Length}",showAlbum)) showAlbum=true;
            if (showAlbum) { DrawAlbum(); return; }
            GUI.Label(new Rect(216,85,535,28),live ? "TODAY’S ROUTE" : "THREE DIFFERENT STORES   /   PICK A STOP TO EDIT",deviceSmall);
            if (!live && DeviceKey(new Rect(737,83,120,28),"Quick pick"))
            {
                mall.PlanRally(true);
                rallyPage=rallySlot=0;
                rallySeconds=mall.RallyTime();
            }
            for(int i=0;i<3;i++)
            {
                float x=216+216*i;
                var r=new Rect(x,118,209,69);
                bool active=!live && i==rallySlot;
                bool available=i<mall.RallyStops.Count;
                var owner=available ? mall.RallyStops[i] : null;
                var accent=active ? Sea : Night;
                Rounded(r,active ? Sea : !live && available && r.Contains(Event.current.mousePosition) ? Mint : Soft,9);
                Rounded(new(x+3,121,203,63),active ? new Color(.87f,.99f,.9f) : Color.white,7);
                Rounded(new(x+11,128,26,24),accent,6);
                GUI.Label(new Rect(x+11,128,26,24),(i+1).ToString(),keyLight);
                if (available)
                {
                    var kind=owner.Template.Kind;
                    GUI.Label(new Rect(x+46,127,140,25),"BLOCK   "+mall.RallyBlock(owner),deviceSmall);
                    if (mall.Stamped(kind)) Seal(x+185,140,18,Sea,Cream,true);
                    MapText(new Rect(x+12,153,186,22),owner.Template.ShopName,clubName,15);
                    if (!live && GUI.Button(r,GUIContent.none,GUIStyle.none))
                    {
                        rallySlot=i;
                        rallyPage=Mathf.Max(0,clubStores.IndexOf(owner)/8);
                    }
                }
                else GUI.Label(new Rect(x+13,152,186,23),"Lease a new brand",deviceText);
            }
            if (live) DrawClubScores();
            else DrawClubChoices();
            DrawClubTicket(live);
        }

        private void ClubPager(ref int page,int total,float x,float y)
        {
            total=Math.Max(total,1);
            if (DeviceKey(new Rect(x,y,47,30),"<",false,false,page>0)) page--;
            GUI.Label(new Rect(x+48,y,70,30),$"{page+1} / {total}",keyDark);
            if (DeviceKey(new Rect(x+119,y,47,30),">",false,false,page+1<total)) page++;
            var e=Event.current;
            if (e.type==EventType.ScrollWheel && total>1)
            {
                page=Mathf.Clamp(page+Math.Sign(e.delta.y),0,total-1);
                e.Use();
            }
        }

        private void ClubBrand(float x,float y,float width,ShopKind kind,string name,string note,bool selected,bool hover)
        {
            int tier=MallProgression.LeaseRequirement(kind).Tier;
            bool earned=mall.Stamped(kind);
            Rounded(new(x,y,width,55),selected ? Sea : hover ? Mint : Soft,7);
            Rounded(new(x+2,y+2,width-4,51),selected || hover ? new Color(.86f,.97f,.89f) : Color.white,6);
            Rounded(new(x+8,y+8,27,23),mall.BannerColor(kind),5);
            GUI.Label(new Rect(x+8,y+8,27,23),"T"+tier,tier<3 ? clubLight : clubDark);
            MapText(new(x+42,y+3,width-49,28),name,clubName,14);
            Seal(x+21,y+41,14,earned ? Sea : Soft,Color.white,earned);
            MapText(new(x+42,y+29,width-49,21),note,clubLabel,12);
        }

        private void DrawClubChoices()
        {
            GUI.Label(new Rect(216,204,250,30),$"Choose stop {rallySlot+1}",deviceText);
            ClubPager(ref rallyPage,(clubStores.Count+7)/8,470,204);
            for (int i=0;i<8;i++)
            {
                int index=8*rallyPage+i;
                if (index>=clubStores.Count) break;
                var owner=clubStores[index];
                var kind=owner.Shop.Kind;
                int assigned=-1;
                bool duplicate=false;
                for (int slot=0;slot<mall.RallyStops.Count;slot++)
                {
                    if (owner==mall.RallyStops[slot]) assigned=slot;
                    else if (kind==mall.RallyStops[slot].Template.Kind && slot!=rallySlot) duplicate=true;
                }
                string note=assigned>=0 ? $"Stop {assigned+1}" : duplicate ? "Brand in use" :
                    mall.Stamped(kind) ? "Collected" : "New stamp";
                Rect r=new(216+214*(i%2),244+65*(i/2),206,55);
                ClubBrand(r.x,r.y,r.width,kind,owner.Shop.ShopName,mall.RallyBlock(owner)+"   /   "+note,
                    assigned==rallySlot,!duplicate && r.Contains(Event.current.mousePosition));
                if (!duplicate && GUI.Button(r,GUIContent.none,GUIStyle.none) && mall.ChangeStop(rallySlot,owner))
                    rallySeconds=mall.RallyTime();
            }
            if (clubStores.Count==0)
                GUI.Label(new Rect(218,286,365,55),"Start by signing your first lease.",deviceNote);
        }

        private void DrawClubTicket(bool live)
        {
            int size=live ? mall.Club.Length : mall.ClubSize;
            Rounded(new Rect(649,205,208,303),Night,11);
            GUI.Label(new Rect(665,216,180,25),live ? "SPONSOR PAID" : "SPONSOR BONUS",caption);
            GUI.Label(new Rect(665,242,184,32),live ? MallPrototype.Money(mall.RallyPaid) :
                "Up to "+MallPrototype.Money((mall.RallyRate+mall.CheerBonus)*size),clubCount);
            for (int k=0;k<16;k++) Paint(new Rect(662+k*12,286,7,2),Pencil);
            Rounded(new Rect(641,279,16,16),ScreenPaper,8);
            Rounded(new Rect(849,279,16,16),ScreenPaper,8);
            MapText(new Rect(665,299,178,26),live ? $"{mall.Finishers} of {size} finished" :
                $"{size} guests   /   {MallPrototype.Money(mall.RallyRate)} each",ticketText,16);
            GUI.Label(new Rect(665,329,183,23),"3 purchases to finish",caption);
            MapText(new Rect(665,353,178,23),"Cheer for +"+MallPrototype.Money(mall.CheerBonus)+" each",ticketNote,14);
            if (!live)
            {
                string warning=mall.RallyStops.Count<3 ? "Need 3 store types" :
                    mall.Phase!=MallPrototype.DayPhase.Trading ? "Open the mall first" :
                    rallySeconds<0 ? "Change the route" :
                    mall.SecondsRemaining<rallySeconds ? $"Need {rallySeconds}s left" : null;
                MapText(new Rect(665,401,178,28),warning ?? $"Allow {rallySeconds}s   /   Once a day",ticketNote,14);
                if (DeviceKey(new Rect(663,446,180,46),"Start rally",true,true,warning==null) &&
                    mall.LaunchRally()) mall.CloseTablet();
            }
            else
            {
                bool running=mall.RallyRunning;
                MapText(new Rect(665,401,182,28),running ? "Click a gold hat" : "Back tomorrow!",ticketNote,14);
                if (running && mall.Progression.MinimapBuilt && mall.Delivery==null && !mall.ReviewingFood)
                {
                    bool follow=mall.TrackedDestination==MapDestination.Rally;
                    if (DeviceKey(new Rect(663,446,180,46),follow ? "Stop tracking" : "Track guests",true,true))
                    {
                        mall.SelectWaypoint(follow ? MapDestination.None : MapDestination.Rally);
                        mall.CloseTablet();
                    }
                }
                else if (DeviceKey(new Rect(663,446,180,46),"View album",true,true)) showAlbum=true;
            }
        }

        private void DrawClubScores()
        {
            GUI.Label(new Rect(216,203,252,26),"Club members",deviceText);
            GUI.Label(new Rect(489,203,110,26),"STAMPS",deviceSmall);
            int row=0;
            foreach (var c in mall.Club)
            {
                float y=235+55*row++;
                Rounded(new(216,y,420,50),c.Full ? new Color(.81f,.94f,.84f) : Color.white,7);
                GUI.Label(new Rect(230,y+2,220,26),mall.ClubName(c),deviceText);
                string where=c.Full ? "Finished" : c.Visitor==0 ? "On the way" :
                    !c.InMall || c.Guest.Shop==null ? "Missed a stamp" : c.Guest.Shop.ShopName;
                MapText(new Rect(230,y+25,213,20),where,clubLabel,12);
                if (c.Cheered && !c.Full) GUI.Label(new Rect(391,y+2,84,26),"CHEERED",deviceSmall);
                for(int i=0;i<3;i++)
                {
                    bool ink=(c.Ink&(1<<i))!=0;
                    Seal(487+i*29,y+25,22,ink ? Sea : Soft,Color.white,ink);
                }
                if (c.Full) GUI.Label(new Rect(572,y+11,60,27),"+"+MallPrototype.Money(mall.Fee(c)),keyDark);
            }
        }

        private void DrawAlbum()
        {
            int count=mall.ClubStamps;
            Rounded(new Rect(216,95,641,93),Night,10);
            GUI.Label(new Rect(230,103,605,27),"Finish a route to stamp all three brands.",action);
            for(int i=0;i<3;i++)
            {
                int need=6*(i+1);
                float x=230+i*205;
                Rounded(new Rect(x,140,198,34),count>=need ? ClubGold : Tile,5);
                GUI.Label(new Rect(x,140,198,34),need+"   /   "+(i==2 ? "Double sponsor pay" : $"{i+4} guests"),
                    count>=need ? clubDark : clubLight);
            }
            string hint=mall.ClubComplete ? "Royal club   /   Crowns and $6 cheers" :
                !mall.RallyBooked && count<18 && mall.RallyStops.Count==3 ?
                $"Click an available brand for stop {rallySlot+1}." : $"{MallPrototype.RoyalGoal} stamps   /   Crowns and $6 cheers next rally";
            GUI.Label(new Rect(216,202,440,32),hint,deviceText);
            ClubPager(ref albumPage,(brands.Length+11)/12,691,204);
            for(int i=0;i<12 && i+albumPage*12<brands.Length;i++)
            {
                var kind=brands[i+albumPage*12];
                var r=new Rect(216+216*(i%3),245+65*(i/3),209,55);
                var owner=clubStores.Find(t=>t.Template.Kind==kind);
                foreach (var picked in mall.RallyStops)
                    if (picked.Template.Kind==kind) owner=picked;
                bool can=!mall.RallyBooked && owner!=null && mall.RallyStops.Count==3;
                ClubBrand(r.x,r.y,r.width,kind,mall.Supplier(kind),
                    mall.Stamped(kind) ? "Collected" : owner!=null ? "Available" : "No open store",
                    can && mall.RallyStops[rallySlot]==owner,can && r.Contains(Event.current.mousePosition));
                if (can && GUI.Button(r,GUIContent.none,GUIStyle.none) && mall.ChangeStop(rallySlot,owner))
                {
                    rallyPage=clubStores.IndexOf(owner)/8;
                    rallySeconds=mall.RallyTime();
                    showAlbum=false;
                    return;
                }
            }
        }
    }
}

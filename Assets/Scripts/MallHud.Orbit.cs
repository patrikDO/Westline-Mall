using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private GUIStyle tossHint, tossLabel, tossGold;
        private static readonly Color StarGold=new(1,.79f,.32f);

        private static void Ticket(float x,float y,float scale,Color tint,Color paper)
        {
            Rounded(new Rect(x-13*scale,y-8*scale,26*scale,16*scale),tint,2*scale);
            for(int s=-1;s<=1;s+=2)
                Rounded(new Rect(x+(13*s-3)*scale,y-3*scale,6*scale,6*scale),paper,3*scale);
            for(int i=0;i<3;i++)
                Paint(new Rect(x+4*scale,y+(i*4-5)*scale,scale*1.4f,2*scale),paper);
        }

        private void DrawTickets()
        {
            var game=mall.Orbit;
            bool found=mall.FindOrbit(out var position);
            bool trading=mall.Phase==MallPrototype.DayPhase.Trading;
            Rounded(new Rect(215,90,642,76),Night,10);
            Ticket(256,128,1.77f,StarGold,Night);
            GUI.Label(new Rect(296,98,350,32),$"{mall.Tickets} tickets",title);
            GUI.Label(new Rect(296,132,403,24),!found ? "Build a play center to play Orbit Toss" :
                trading ? "Orbit Toss   /   Play center "+mall.BlockId(mall.MapCellAt(position)) :
                "Orbit Toss opens during trading",caption);
            bool tracked=mall.TrackedDestination==MapDestination.OrbitToss && mall.MapVisible;
            if (found && mall.Progression.MinimapBuilt &&
                DeviceKey(new Rect(684,108,153,40),tracked ? "Stop tracking" : "Track game",tracked,true))
            {
                mall.SelectWaypoint(tracked ? MapDestination.None : MapDestination.OrbitToss);
                mall.CloseTablet();
                return;
            }
            Rounded(new Rect(215,180,307,331),Color.white,12);
            Rounded(new Rect(225,190,287,92),Night,9);
            for(int i=0;i<3;i++)
            {
                float x=275+i*93;
                float y=i==1 ? 223 : 232;
                Color tint=i==0 ? Mint : i==1 ? StarGold : DangerRed;
                Rounded(new Rect(x-18,y-18,36,34),Cream,16);
                Rounded(new Rect(x-15,y-12,30,21),Night,10);
                for(int s=-1;s<=1;s+=2) Rounded(new Rect(x-2+s*6,y-7,4,9),tint,2);
                Rounded(new Rect(x-27,y+7,54,10),tint,5);
                GUI.Label(new Rect(x-28,y+18,56,24),i==0 ? "+1" : i==1 ? "+3" : "0",keyLight);
            }
            GUI.Label(new Rect(237,295,266,24),game.BonusPaid ? "DAILY BONUS   /   EARNED" : "DAILY BONUS   /   +5 TICKETS",deviceSmall);
            GUI.Label(new Rect(237,320,272,36),game.Challenge,itemHeader);
            GUI.Label(new Rect(237,361,260,64),"Click the saucers. Your best score today earns tickets. Try again to beat it.",deviceNote);
            Rounded(new Rect(229,438,279,59),Soft,6);
            for(int i=0;i<2;i++)
            {
                float x=243+135*i;
                GUI.Label(new Rect(x,444,122,19),i==0 ? "TODAY" : "ALL TIME",deviceSmall);
                GUI.Label(new Rect(x,465,122,26),i==0 ? game.Best.ToString() : game.Record.ToString(),deviceText);
            }

            Rounded(new Rect(534,180,323,331),Color.white,12);
            GUI.Label(new Rect(552,192,287,32),"Prize counter",itemHeader);
            Prize(0, OrbitRound.GuestPass, "Family pass", "+4 guests with family shops");
            Prize(1, OrbitRound.SodaPass, "Jumbo cup", "Drinks last 15s longer");
            Prize(2, OrbitRound.Launcher, "Star launcher", "Fire bouncing foam balls");
            Prize(3, OrbitRound.Gravity, mall.GoldStar ? "Gold Gravity Star" : "Gravity Star", "Bounces pull enemies in");

            void Prize(int index, int threshold, string name, string detail)
            {
                float y=228+index*57;
                bool earned=mall.Tickets>=threshold;
                Rounded(new Rect(547,y,297,53),earned ? Mint : ScreenPaper,8);
                Rounded(new Rect(556,y+6,46,41),earned ? Sea : Soft,9);
                GUI.Label(new Rect(556,y+6,46,41),threshold.ToString(),earned ? keyLight : keyDark);
                GUI.Label(new Rect(614,y+2,224,24),name,deviceText);
                GUI.Label(new Rect(614,y+24,224,25),detail,deviceNote);
            }
            if (mall.Tickets>=OrbitRound.Launcher)
            {
                if(DeviceKey(new Rect(548,462,295,36),"Equip launcher",true))
                {
                    mall.EquipGadget(PrototypeRecipe.StarLauncher);
                    mall.CloseTablet();
                }
            }
            else GUI.Label(new Rect(551,464,302,34),"Prizes unlock automatically.",deviceNote);
        }

        private void DrawOrbit(float width,float height)
        {
            tossHint ??= Centered(16,Cream);
            tossLabel ??= Centered(13,Mint);
            tossGold ??= Centered(15,StarGold);
            var g=mall.Orbit;
            bool trading=mall.Phase==MallPrototype.DayPhase.Trading;
            float mid=width*.5f;
            if (mall.DamageFlash>0)
                Paint(new Rect(0,0,width,height),new Color(.94f,.12f,.08f,mall.DamageFlash*.27f));
            Rounded(new Rect(mid-294,16,588,60),Ink,11);
            Ticket(mid-265,46,1.2f,StarGold,Ink);
            GUI.Label(new Rect(mid-241,20,146,24),$"Score  {g.Score}",action);
            GUI.Label(new Rect(mid-241,44,146,24),$"Best  {g.Best}",caption);
            GUI.Label(new Rect(mid-134,20,268,24),g.BonusPaid ? "Daily bonus earned" : g.Cleared ? "Bonus ready" : g.Challenge,tossHint);
            GUI.Label(new Rect(mid-134,45,268,22),g.BonusPaid ? $"{mall.Tickets} tickets" :
                g.Cleared ? "+5 after 8 throws" : $"{g.Progress} / {g.Need}    ·    +5 tickets",tossGold);
            GUI.Label(new Rect(mid+157,20,120,24),trading ? $"Day {mall.Day}   {mall.SecondsRemaining/60}:{mall.SecondsRemaining%60:00}" : "Closed",caption);
            for (int i=0;i<OrbitRound.Throws;i++)
                Rounded(new Rect(mid+157+i*15,49,11,11),i<g.Shots ? Tile : StarGold,6);

            var center=new Vector2(mid,height*.5f);
            Rounded(new Rect(center-Vector2.one*6,Vector2.one*12),Night,6);
            Rounded(new Rect(center-Vector2.one*3,Vector2.one*6),mall.TossReady ? Cream : StarGold,3);
            for(int i=0;i<4;i++)
            {
                Vector2 v=i<2 ? Vector2.right : Vector2.up;
                var p=center+v*(i%2==0 ? -14 : 14);
                var size=Vector2.one*2+v*7;
                Paint(new Rect(p-size*.5f-Vector2.one,size+Vector2.one*2),Night);
                Paint(new Rect(p-size*.5f,size),Cream);
            }
            Rounded(new Rect(mid-194,height-80,388,63),Ink,10);
            string note=!trading ? "Opens during trading" : mall.SecondsRemaining<=1 ? "Last call" :
                mall.OrbitNotice ?? (g.Shots==0 ? "Click to throw   ·   8 balls" : "Click to throw");
            MapText(new Rect(mid-186,height-75,372,30),note,tossHint,16);
            GUI.Label(new Rect(mid-188,height-46,376,23),trading ? "Gold +3     /     Mint +1     /     Red 0" :
                "Tab   /   Tickets",tossLabel);
        }
    }
}

using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private static void MothIcon(float x,float y)
        {
            var gold=new Color(1f,.79f,.35f);
            var purple=new Color(.69f,.44f,.95f);
            for(int s=-1;s<=1;s+=2)
            {
                Rounded(new Rect(x+s*23-16,y-21,32,27),gold,11);
                Rounded(new Rect(x+s*23-14,y-19,28,23),purple,9);
                Rounded(new Rect(x+s*26-6,y-13,12,12),Night,6);
                Rounded(new Rect(x+s*26-3,y-10,6,6),gold,3);
                Rounded(new Rect(x+s*17-11,y+3,22,15),purple,7);
                Rounded(new Rect(x+s*9-2,y-25,4,14),gold,2);
                Rounded(new Rect(x+s*9-4,y-28,8,8),gold,4);
            }
            Rounded(new Rect(x-9,y,18,27),gold,9);
            Rounded(new Rect(x-16,y-14,32,27),Night,12);
            Rounded(new Rect(x-11,y-7,8,10),Cream,4);
            Rounded(new Rect(x+3,y-7,8,10),Cream,4);
        }

        private static void TillIcon(float x,float y)
        {
            Rounded(new Rect(x-26,y-23,52,42),DangerRed,5);
            Rounded(new Rect(x-32,y+7,64,23),DangerRed,4);
            Rounded(new Rect(x-20,y-18,40,17),Ink,3);
            Rounded(new Rect(x-24,y+11,48,13),Ink,2);
            Rounded(new Rect(x-7,y+16,14,4),Brass,1);
            for(int j=0;j<5;j++) Rounded(new Rect(x-22+j*9,y+2,7,5),Cream,1);
            for(int i=0;i<3;i++)
            {
                Paint(new Rect(x-14+3*i,y-14+2*i,5,4),Mint);
                Paint(new Rect(x+9-3*i,y-14+2*i,5,4),Mint);
            }
            Paint(new Rect(x-18,y-36,15,14),Cream);
            for(int i=0;i<3;i++) Paint(new Rect(x-15,y-34+4*i,8-i,2),Night);
        }

        private void DrawShiftCards(bool cleared,bool won)
        {
            for (int i=0;i<6;i++)
            {
                float x=215+325*(i%2), y=172+96*(i/2);
                bool complete=i switch {0=>cleared,1=>won,2=>mall.PopBoots,3=>mall.ArcWatch,4=>mall.Magnet,_=>mall.Progression.PulseOwned};
                bool available=mall.CanChoose(i), selected=mall.ChosenShift==i;
                int price=i switch {2=>mall.SodaPrize,3=>mall.LightsPrize,4=>MallPrototype.TillPay,5=>MallPrototype.InvasionPrize,_=>mall.NightPrize(i==1)};
                bool gold=i==5 ? mall.Progression.GoldPulse : i==4 ? mall.GoldMagnet : mall.GoldFor(i);
                string name=i switch {0=>"Cleanup",1=>"Duck & Cover",2=>"Pop Off",3=>"Lights Out",4=>"Final Sale",_=>"UFO Clearance"};
                string need=i switch {1=>"Win Cleanup",2=>"Win Duck & Cover",3=>"Win Pop Off",4=>"Win Lights Out",_=>"Win Final Sale"};
                string goal=i switch
                {
                    0=>"Blast three mutant waves",
                    1=>"Stop the gold runners",
                    2=>"Jump rings and blast cans",
                    3=>"Shine on moths and breakers",
                    4=>"Send six coins back to Tillzilla",
                    _=>"Shoot and reflect alien fire"
                };
                string prize=i switch
                {
                    0=>"Faster Jet Fists",
                    1=>"Quack Pack",
                    2=>"Pop boots",
                    3=>"Arc watch",
                    4=>mall.GoldMagnet || mall.Overtime ? "Gold magnet" : "Coin magnet",
                    _=>mall.Progression.GoldPulse || mall.Overtime ? "Gold blaster" : "Pulse blaster"
                };
                var card=new Rect(x,y,317,91);
                bool enabled=available && !mall.NightActive;
                bool over=enabled && card.Contains(Event.current.mousePosition);
                Rounded(card,selected?Sea:over?Brass:Soft,10);
                Rounded(new Rect(x+3,y+3,311,85),selected?Mint:!available?ScreenPaper:over?Cream:Color.white,8);
                Rounded(new Rect(x+9,y+6,89,79),i==0 ? Sea : i==1 ? new Color(.25f,.19f,.35f) : Night,8);
                if(i==5) SaucerIcon(x+53,y+46);
                else if(i==4) TillIcon(x+53,y+48);
                else if(i==3) MothIcon(x+53,y+46);
                else if(i==2)
                {
                    CanIcon(x+53,y+45);
                    if(mall.NoSpills) Medal(x+83,y+20);
                }
                else if(i==1) DuckIcon(x+14,y+9);
                else
                {
                    for(int j=0;j<3;j++)
                    {
                        float r=j*10;
                        Rounded(new Rect(x+17+r,y+9+r,73-2*r,73-2*r),Mint,37-r);
                        Rounded(new Rect(x+21+r,y+13+r,65-2*r,65-2*r),Sea,33-r);
                    }
                    Paint(new Rect(x+14,y+40,78,11),Sea);
                    Paint(new Rect(x+48,y+40,11,11),Brass);
                }
                GUI.Label(new Rect(x+108,y+4,204,23),name,itemHeader);
                GUI.Label(new Rect(x+108,y+25,205,20),goal,deviceNote);
                GUI.Label(new Rect(x+108,y+45,205,20),available ?
                    (gold ? "GOLD" : complete ? "CLEARED" : selected ? "SELECTED" : "PRIZE")+"    /    "+
                    MallPrototype.Money(mall.NightPay(price)) : need.ToUpperInvariant(),deviceSmall);
                GUI.Label(new Rect(x+108,y+64,205,21),prize,deviceText);
                if (enabled && GUI.Button(card,GUIContent.none,GUIStyle.none)) mall.PickShift(i);
            }
            Rounded(new Rect(215,461,642,50),Night,9);
            bool bonus=mall.ChosenShift==5 && mall.Progression.PulseOwned;
            GUI.Label(new Rect(229,465,314,20),mall.Blitz ? $"Blitz   ·   Best {mall.BestClearance} waves" : mall.ArcWatch ? "Overtime   ·   Double pay" : "Overtime",action);
            GUI.Label(new Rect(229,485,314,21),mall.Blitz ? (mall.FastVent ? "Fast cooling unlocked" : "+$50 per extra wave") : mall.ArcWatch ? "One hit ends the run" : "Win Lights Out to unlock",caption);
            bool can=mall.ArcWatch && !mall.NightActive;
            if(DeviceKey(new Rect(bonus?477:548,469,bonus?120:144,34),"Standard",!mall.Overtime && !mall.Blitz,true,can)) mall.PickOvertime(false);
            if(DeviceKey(new Rect(bonus?604:701,469,bonus?121:144,34),"Overtime",mall.Overtime,true,can)) mall.PickOvertime(true);
            if(bonus && DeviceKey(new Rect(732,469,113,34),"Blitz",mall.Blitz,true,can)) mall.PickBlitz();
        }

        private GUIStyle tillAction;
        private void DrawTill(float width,float height)
        {
            if (mall.DamageFlash>0)
                Paint(new Rect(0,0,width,height),new Color(.94f,.12f,.08f,mall.DamageFlash*.29f));
            float x=(width-320)*.5f,y=24;
            Rounded(new Rect(x,y,320,64),Ink,10);
            GUI.Label(new Rect(x+16,y+6,180,28),"TILLZILLA",action);
            GUI.Label(new Rect(x+196,y+6,116,28),$"{6-mall.TillHits} HP   /   {mall.NightSeconds}s",caption);
            for(int j=0;j<6;j++)
                Rounded(new Rect(x+16+j*49,y+40,44,10),j<6-mall.TillHits?DangerRed:Tile,3);
            float side=Mathf.Min(180,x-32);
            Rounded(new Rect(18,y,side,64),Ink,9);
            GUI.Label(new Rect(30,y+6,side-16,26),mall.Overtime ? "OVERTIME" : $"HP   {mall.Health}",receiptStyle);
            if (mall.Overtime) GUI.Label(new Rect(30,y+31,side-12,25),"No hits",caption);
            else {
                Rounded(new Rect(30,y+40,side-24,9),Tile,4);
                Rounded(new Rect(30,y+40,(side-24)*.01f*mall.Health,9),mall.Health>33?Mint:DangerRed,4);
            }
            Rounded(new Rect(width-18-side,y,side,34),Ink,6);
            GUI.Label(new Rect(width-side-7,y+4,side-8,26),"Tab   /   End run",caption);

            y=height-107;
            bool scan=mall.BossMove==TillMove.Scan;
            bool pitch=mall.BossMove==TillMove.Pitch;
            bool danger=scan && mall.ScanLead>0 || mall.BossMove==TillMove.Mark && mall.InBag;
            bool jump=scan && mall.ScanLead is >0 and <=.51f;
            bool send=mall.CanReturn && mall.FacingTill && mall.JetReady;
            bool turn=!mall.FacingTill && mall.BossMove is TillMove.Wind or TillMove.Pitch;
            Color color=danger?DangerRed:send?Mint:Brass;
            Rounded(new Rect(x,y,320,79),Ink,12);
            Rounded(new Rect(x+8,y+8,304,41),send||jump?Mint:danger?DangerRed:Tile,7);
            if(turn) DrawRouteArrow(new Vector2(x+287,y+28),mall.TillDirection);
            tillAction??=Centered(19,Cream);
            tillAction.normal.textColor=send || danger?Night:Cream;
            GUI.Label(new Rect(x+8,y+8,304,41),mall.TillHint,tillAction);
            Paint(new Rect(x+14,y+60,292,7),Tile);
            if(pitch)
            {
                float start=292*mall.WindowStart;
                Paint(new Rect(x+14+start,y+60,292-start,7),Mint);
                Paint(new Rect(x+11+292*mall.BossProgress,y+55,6,17),Cream);
            }
            else
            {
                float amount=scan?Mathf.Clamp01(1-mall.ScanLead/1.5f):
                    danger?mall.BossProgress:mall.NightFraction;
                if(amount>0) Paint(new Rect(x+14,y+60,292*amount,7),color);
            }
            DrawPunchContact(width,height);
        }

        private void DrawBlackout(float x,float y)
        {
            bool turn=mall.ReadWayfinding(mapWalkRoute,mall.BreakerTarget,out float angle,out float distance);
            if (!turn)
            {
                var to=Vector3.ProjectOnPlane(mall.BreakerTarget-mall.PlayerPosition,Vector3.up);
                distance=to.magnitude;
                angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(mall.PlayerHeading,Vector3.up),to,Vector3.up);
            }
            bool beam=mall.Watch.Lit;
            bool danger=mall.InStrike;
            string actionText=!mall.Watch.Equipped ? "Equip watch   ·   1" :
                !beam ? "Click for light" : mall.GridClear ? "Light the bolt" :
                mall.Watching>=0 ? "Hold steady" : "Shine on the moths";
            if (distance>15 || distance>12.8f && mall.Watching<0 && !mall.GridClear) actionText=$"Breaker   ·   {mall.BreakerBlock}   /   {Mathf.RoundToInt(distance)} m";
            if (danger) actionText=$"Move!   ·   {mall.StrikeLead:0.0}s";
            Color accent=danger ? new Color(1,.49f,.38f) : Mint;
            Rounded(new Rect(x,y,250,82),Ink,9);
            MapText(new Rect(x+14,y+5,169,21),$"LIGHTS OUT   /   {mall.LitPanels+1} of 3",nightHeader,13);
            GUI.Label(new Rect(x+199,y+5,48,21),$"{mall.NightSeconds}s",caption);
            Paint(new Rect(x+14,y+30,222,6),Tile);
            float progress=danger ? 1-mall.StrikeLead/1.44f : mall.ChargeReadout;
            if (progress>0) Paint(new Rect(x+14,y+30,222*progress,6),accent);
            nightText ??= new GUIStyle(receiptStyle);
            MapText(new Rect(x+14,y+40,193,27),actionText,nightText,17);
            if (danger)
            {
                Rounded(new Rect(x+211,y+41,24,24),accent,12);
                Paint(new Rect(x+221,y+45,4,9),Ink);
                Paint(new Rect(x+221,y+56,4,4),Ink);
            }
            else DrawRouteArrow(new Vector2(x+224,y+54),angle);
            Paint(new Rect(x+14,y+72,222*mall.NightFraction,3),mall.NightSeconds<=15 ? DangerRed : Brass);
        }
    }
}

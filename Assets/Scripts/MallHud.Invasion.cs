using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private GUIStyle fleetLabel,orbitStatus;
        private static void SaucerIcon(float x,float y)
        {
            var purple=new Color(.58f,.39f,.89f);
            Rounded(new Rect(x-13,y+15,26,9),Mint,6);
            Rounded(new Rect(x-36,y+4,72,14),purple,7);
            Rounded(new Rect(x-25,y,50,13),purple,6);
            for(int i=0;i<5;i++)
                Rounded(new Rect(x-28+i*12,y+7,7,5),Cream,3);
            for(int s=-1;s<2;s+=2)
            {
                Rounded(new Rect(x+s*11-2,y-24,4,11),Sea,2);
                Rounded(new Rect(x+s*11-4,y-29,8,8),Brass,4);
            }
            Rounded(new Rect(x-17,y-20,34,27),Mint,14);
            for(int s=-1;s<2;s+=2)
                Rounded(new Rect(x+s*7-3,y-13,6,9),Night,3);
        }

        private void DrawInvasion(float w,float h)
        {
            var state=mall.Fleet;
            bool overtime=mall.Overtime;
            float mid=w*.5f;
            Color danger=new(1,.43f,.36f), blue=new(.43f,.84f,1f);
            if(mall.DamageFlash>0)
                Paint(new(0,0,w,h),new Color(1,.12f,.08f,mall.DamageFlash*.24f));
            Rounded(new(20,20,159,60),Ink,9);
            GUI.Label(new Rect(34,25,134,27),overtime ? "OVERTIME" : $"HP    {mall.Health}",receiptStyle);
            if(overtime) GUI.Label(new Rect(34,49,134,24),"No hits",caption);
            else
            {
                Rounded(new(34,58,128,8),Tile,4);
                Rounded(new(34,58,mall.Health*1.28f,8),mall.Health>30 ? Mint:danger,4);
            }
            Rounded(new(w-168,20,148,36),Ink,9);
            GUI.Label(new Rect(w-152,25,130,26),"Tab   /   End run",caption);
            Rounded(new(mid-152,20,304,60),Ink,10);
            GUI.Label(new Rect(mid-135,24,205,26),mall.Blitz ? $"BLITZ    /    {mall.ClearedWaves} cleared":"UFO CLEARANCE",action);
            GUI.Label(new Rect(mid+82,24,67,26),mall.NightSeconds+"s",receiptStyle);
            for(int j=0;j<3;j++)
            {
                float x=mid-135+j*91;
                Rounded(new(x,56,86,9),Tile,5);
                if(j<=state.Wave) Rounded(new(x,56,86,9),j<state.Wave?Mint:Brass,5);
            }

            bool flying=state.Flying, guard=mall.Deflecting;
            if (guard)
            {
                // Show the time remaining on both edges while keeping the target in view.
                for(int side=0;side<2;side++)
                for(int i=-3;i<=3;i++)
                {
                    float left=13+Mathf.Abs(i)*4.4f;
                    float thickness=4+3*state.Guard/MallPrototype.GuardWindow;
                    Rounded(new(side==0 ? left:w-left-thickness,h*.5f-14+i*34,thickness,28),
                        Mathf.Abs(i)+1<state.Guard*6 ? Mint:blue,3);
                }
            }
            bool alarm=mall.RaidThreat && (flying || state.Hull[state.Shooter]>0);
            int aimed=mall.AimedShip();
            for(int i=0;i<mall.Ships;i++)
            {
                if(state.Hull[i]==0 || !mall.CombatScreen(mall.InvaderPoint(i)+Vector3.up*(mall.Flagship(i)?1.82f:1.16f),out var uv,false)) continue;
                float x=w*uv.x,y=h*(1-uv.y);
                if(y<88 || y>h-66) continue;
                bool charging=state.Shooter==i && state.Locked && !flying;
                float span=mall.Flagship(i)?116:60;
                var tint=mall.Protected(i)?blue:charging?danger:Brass;
                Rounded(new(x-span*.5f-4,y-7,span+8,15),Night,6);
                Rounded(new(x-span*.5f,y-3,span*state.Hull[i]/mall.MaxHull(i),7),tint,4);
            }
            float cx=w*.5f,cy=h*.5f;
            bool protectedTarget=aimed>=0 && mall.Protected(aimed);
            Color cursor=protectedTarget?blue:mall.BeamHit?Brass:aimed>=0?Mint:Cream;
            float r=guard?22:mall.BeamHit?13:9;
            for(int i=0;i<4;i++)
            {
                float x=cx+(i==0?-r-5:i==1?r+5:0),y=cy+(i==2?-r-5:i==3?r+5:0);
                float dx=i<2?5:1.3f,dy=i<2?1.3f:5;
                Paint(new(x-dx-1,y-dy-1,dx*2+2,dy*2+2),Night);
                Paint(new(x-dx,y-dy,dx*2,dy*2),guard?blue:cursor);
            }
            Rounded(new(cx-3,cy-3,6,6),Night,3);
            Rounded(new(cx-1.7f,cy-1.7f,3.4f,3.4f),cursor,2);

            float bar=h-96;
            bool turn=Mathf.Abs(mall.FleetHeading)>63;
            bool cooling=mall.Cooling>0;
            bool ready=state.Recharge<=0;
            bool now=flying && state.Delay<.73f && ready;
            string status= !mall.FleetReady ? "Take us to your manager." :
                state.Intermission>0 ? "Wave clear!" :
                mall.Repelled ? "Reflected!   Full charge" :
                guard ? "Shield up!" :
                alarm ? now ? "Right-click NOW" : ready ? "Incoming!   Dodge or reflect" : "Dodge!   Move sideways" :
                turn ? "Face the saucers" :
                protectedTarget ? "Shoot the escorts first" :
                cooling ? "Cooling down…" :
                state.Wave==2 && mall.Protected(1) ? "Break the two escorts" :
                state.Wave==2 ? "Crown exposed!" : "Hold left click to fire";
            bool alert=alarm && !guard && !mall.Repelled;
            Rounded(new(mid-199,bar-4,398,84),Ink,12);
            Rounded(new(mid-191,bar+4,382,34),alert ? now ? Mint:danger : Tile,7);
            fleetLabel??=Centered(18,Cream);
            fleetLabel.normal.textColor=alert ? Night:Cream;
            GUI.Label(new Rect(mid-186,bar+4,372,34),status,fleetLabel);
            if(turn && !alert) DrawRouteArrow(new Vector2(mid+165,bar+21),mall.FleetHeading);
            orbitStatus??=Centered(13,Cream);
            GUI.Label(new Rect(mid-191,bar+39,179,23),"PULSE   /   Hold",orbitStatus);
            GUI.Label(new Rect(mid+7,bar+39,184,23),ready || guard ? "REFLECT   /   Right-click" :
                $"REFLECT   /   {state.Recharge:0.0}s",orbitStatus);
            float step=179f/mall.PulseMax;
            for(int i=0;i<mall.PulseMax;i++)
                Rounded(new(mid-191+i*step,bar+63,step-3,8),cooling ? danger:i<mall.PulseLeft ? Mint:Tile,3);
            Rounded(new(mid+9,bar+63,182,8),Tile,4);
            Rounded(new(mid+9,bar+63,182*(guard ? state.Guard/MallPrototype.GuardWindow :
                1-state.Recharge/MallPrototype.GuardDelay),8),guard?Mint:blue,4);
        }
    }
}

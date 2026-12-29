using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private GUIStyle setCount,setText,beatLabel,showName,showNote;
        private static readonly Color Plum=new(.35f,.24f,.52f);
        private static readonly Color Apricot=new(1,.56f,.39f);

        private static void AlbumMark(float x,float y,Color color,float size=1)
        {
            void Dot(float r,Color c) => Rounded(new Rect(x-size*r,y-size*r,size*2*r,size*2*r),c,size*r);
            Dot(13,color);
            Dot(11,Night);
            Dot(6,color);
            Dot(2,Night);
        }

        private void DrawBeatDetails(bool owned)
        {
            if (owned)
            {
                Rounded(new Rect(576,301,258,134),Night,9);
                AlbumMark(601,325,mall.GoldBox ? StarGold : Mint);
                GUI.Label(new Rect(627,312,201,26),mall.GoldBox ? "Gold Beat Box" :
                    $"Encores   {mall.ShowDays} / {MallPrototype.GoldShows}",action);
                string progress=mall.GoldBox ? "Stronger hits   ·   6s recharge" :
                    mall.ShowToday ? "Next encore tomorrow" : "6 beats   ·   3 dancers   ·   3 days";
                GUI.Label(new Rect(590,341,238,22),progress,caption);
                GUI.Label(new Rect(590,369,234,25),"Best tips   "+MallPrototype.Money(mall.BestTips),receiptStyle);
                if(mall.RecordShop==null || mall.RecordShop.Shop.OnStrike)
                    GUI.Label(new Rect(590,398,233,24),"Reopen Side B for tips",caption);
                else if(mall.CrowdBlock is { } cell)
                {
                    if(DeviceKey(new Rect(588,397,234,31),"Find crowd   ·   "+mall.BlockId(cell),true)) mall.FindAudience();
                }
                else GUI.Label(new Rect(590,398,233,24),"Beat your best to earn more.",caption);
                return;
            }
            var store=mall.RecordShop;
            GUI.Label(new Rect(577,304,254,26),"Side B Records   ·   $36",deviceText);
            bool canApply=mall.Progression.CanLease(ShopKind.Records);
            bool focus=mall.RecruitmentFocus==ShopKind.Records;
            bool canFocus=mall.CanFocusDirectoryShop(ShopKind.Records) && !mall.RecruitmentPaused;
            string info=store!=null ? "Click Bea or the turntables in "+mall.BlockId(mall.MapCellAt(store.Shop.DisplayPosition))+"." :
                !canApply ? "Reach Tier 2 and open Relay Electronics." :
                mall.RecruitmentPaused ? "Resume offers at the leasing computer." :
                focus ? "Check the offers in the office." : "Lease a regular bay to Bea Sharp.";
            GUI.Label(new Rect(577,338,251,83),info,deviceNote);
            if(store!=null)
            {
                if(mall.Progression.MinimapBuilt && DeviceKey(new Rect(577,449,257,42),"Track store",true)) mall.TrackRecords();
            }
            else if(canFocus && DeviceKey(new Rect(577,449,257,42),focus ? "Stop recruiting" : "Recruit Side B",true))
                mall.SetRecruitmentFocus(focus ? (ShopKind?)null : ShopKind.Records);
        }

        private void DrawBeatStrip(float width,float height)
        {
            showName ??= Centered(18,Cream);
            showNote ??= Centered(14,Mint);
            float x=width*.5f-173f;
            float y=Mathf.Min(height*.623f,interactionBottom-110);
            if (!mall.BeatPlaying)
            {
                Rounded(new Rect(x,y+18,346,67),Ink,10);
                GUI.Label(new Rect(x+6,y+24,334,28),mall.ShowHeadline,showName);
                GUI.Label(new Rect(x+6,y+53,334,23),mall.ShowDetails,showNote);
                return;
            }
            beatLabel ??= Centered(15,Cream);
            setText ??= Centered(13,Muted);
            setCount ??= Centered(14,Night);
            float now=mall.BeatTime;
            float flash=mall.BeatFlash;
            var accent=flash>0 ? mall.CleanTap ? Mint : Apricot : StarGold;
            Rounded(new Rect(x,y,346,100),Night,11);
            string crowd=mall.NightActive ? "BASS BLAST" : mall.PaidSet ? mall.Audience+" dancing" : "Practice";
            GUI.Label(new Rect(x+7,y+4,100,26),crowd,setText);
            Rounded(new Rect(x+258,y+8,74,23),accent,6);
            GUI.Label(new Rect(x+258,y+8,74,23),$"{mall.NotesHit} / 8",setCount);
            string message=flash>0 ? mall.BeatReaction : "Click on the line";
            GUI.Label(new Rect(x+101,y+4,149,26),message,beatLabel);
            Rounded(new Rect(x+13,y+37,320,40),Plum,6);
            const float spacing=65;
            float line=x+104;
            float half=spacing*MallPrototype.BeatWindow;
            Rounded(new Rect(line-half,y+37,half*2,40),Sea,4);
            Paint(new Rect(line-1,y+31,2,51),accent);
            for(int i=0;i<MallPrototype.BeatCount;i++)
            {
                float cx=line+spacing*(i-now);
                bool hit=(mall.BeatMask & 1<<i)!=0;
                bool missed=!hit && ((mall.AttemptMask & 1<<i)!=0 || now-i>MallPrototype.BeatWindow);
                if (cx>=x+25 && cx<=x+321)
                    AlbumMark(cx,y+57,hit ? Mint : missed ? Apricot : Mathf.Abs(i-now)<=MallPrototype.BeatWindow ?
                        StarGold : Cream,Mathf.Abs(i-now)<=MallPrototype.BeatWindow ? 1.28f : 1);
                Rounded(new Rect(x+16+i*40,y+86,34,5),hit ? Mint : missed ? Apricot : Occupied,2);
            }
            for(int i=0;i<3;i++)
            {
                Paint(new Rect(line-7+i*2,y+29+i*2,14-i*4,2),accent);
                Paint(new Rect(line-7+i*2,y+82-i*2,14-i*4,2),accent);
            }
        }
    }
}

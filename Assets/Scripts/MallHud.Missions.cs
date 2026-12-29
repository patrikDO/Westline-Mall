using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private GUIStyle modelTitle, modelLabel, modelDetail;
        private enum Mission { Models, Flash, Double, Outbreak }
        private Mission mission;

        private void DrawModelStatus(float width)
        {
            string note = mall.ModelNotice;
            if (note == null && !mall.ModelsTracked && !mall.OutbreakTracked) return;
            float w = Mathf.Min(288, width < 880 ? width - 24 : width - 600);
            float x = (width - w) * .5f + (width < 880 ? 0 : 49);
            float y = width < 880 ? 145 : 22;
            string title, detail;
            if (mall.OutbreakTracked)
            {
                title = mall.OutbreakLive ? $"Vials   {mall.Secured}/8     ·     {mall.OutbreakTime}s" :
                    "Outbreak   /   "+mall.BlockId(mall.OutbreakBlock);
                detail = mall.OutbreakCue;
            }
            else if (mall.ModelsTracked)
            {
                title = mall.SweepCue == "JUMP!" ? "JUMP!" :
                    mall.TagCue ?? mall.SweepCue ??
                    (mall.FlashActive ? "Flash Sale    /    " : "Floor Models    /    ") + mall.BlockId(mall.ModelBlock);
                detail = mall.ModelsFighting ? $"Wave {mall.ModelRound} of {mall.ModelWaves}     ·     {mall.ModelTime}s" :
                    "Reach the center crossing";
                if (mall.DoubleDown)
                {
                    if (mall.PrizeOffered)
                    {
                        title = $"Cash out   ·   ${mall.PrizeAt(mall.ModelRound)}";
                        detail = $"Tab for options   ·   Banks in {mall.ModelTime}s";
                    }
                    else
                    {
                        if (!mall.ModelsFighting || mall.TagCue == null && mall.SweepCue == null)
                            title = "Double Down   /   " + mall.BlockId(mall.ModelBlock);
                        if (mall.ModelsFighting)
                            detail = $"Round {mall.ModelRound}/3    ·    ${mall.PrizeAt(mall.ModelRound)}    ·    {mall.ModelTime}s";
                    }
                }
                if (mall.FlashActive)
                {
                    if (mall.FlashTransfer) title = "Go to " + mall.BlockId(mall.ModelBlock);
                    detail = !mall.ModelsFighting ? "Reach the first crossing" :
                        mall.FlashTransfer && mall.ExpressLeft > 0 ? $"{mall.ModelTime}s left    ·    +$50 within {mall.ExpressLeft}s" :
                        mall.ExpressHit ? $"Express!   +$50    ·    {mall.ModelTime}s left" :
                        $"Block {mall.FlashStage} of 3    ·    {mall.ModelTime}s left";
                }
            }
            else
            {
                int split = note.IndexOf('\n');
                title = note.Substring(0, split);
                detail = note.Substring(split + 1);
            }
            Rounded(new Rect(x,y,w,58), Night, 8);
            Color accent = mall.OutbreakTracked ? (mall.OutbreakLive && mall.OutbreakTime <= 10 ? DangerRed : Mint) :
                mall.PrizeOffered ? Mint : mall.ModelsFighting && (mall.ModelTime <= 10 || mall.SweepCue == "JUMP!" || mall.TagCue == "Dodge the tag!") ? DangerRed : Brass;
            Rounded(new Rect(x+4,y+9,4,40), accent, 2);
            GUI.Label(new Rect(x+17,y+5,w-20,23), title, action);
            GUI.Label(new Rect(x+17,y+29,w-20,21), detail, caption);
            if (mall.OutbreakLive)
            {
                float step = (w-25) / MallPrototype.VialGoal;
                for (int i=0; i<MallPrototype.VialGoal; i++)
                    Rounded(new Rect(x+13+i*step,y+52,step-3,4),i<mall.Secured ? Mint : Tile,2);
            }
            if (mall.ModelsFighting)
                Rounded(new Rect(x+13,y+54,(w-26)*Mathf.Clamp01(mall.ModelTime/(float)mall.ModelLimit),3),accent,1);
        }

        private void DrawNormalModels()
        {
            bool ready = mall.CanTrackModels, tracked = mall.ModelsTracked;
            bool qualified = mall.Progression.Tier >= 4 && mall.Progression.JetFistsBuilt && mall.RetailSites >= 2;
            string badge = !qualified ? "TIER 4" : mall.ModelsWon ? "CLEARED" :
                mall.ModelRevisit ? "REPLAY" : "NEW BLOCK";
            string instruction = mall.Progression.Tier < 4 ? "Unlocks at Tier 4" :
                !mall.Progression.JetFistsBuilt ? "Build Jet Fists" :
                mall.RetailSites < 2 ? "Build a second retail block" :
                mall.ModelsWon ? "Back tomorrow" :
                tracked ? "Cancel mission" : ready ? $"Track   ·   Earn ${mall.ModelPayout}" :
                mall.Phase == MallPrototype.DayPhase.Trading ? "Too close to closing" : "Available during the day";

            Rounded(new Rect(215,90,642,170), Night, 12);
            GUI.Label(new Rect(237,103,400,21),badge + (qualified ? "    /    " + mall.BlockId(mall.ModelBlock) : ""), modelLabel);
            GUI.Label(new Rect(236,126,400,36),"Floor Models",modelTitle);
            GUI.Label(new Rect(237,165,448,25),mall.ModelsFighting ?
                $"Wave {mall.ModelRound} of {mall.ModelWaves}   ·   {mall.ModelTime}s left" +
                    (mall.SweepBonus + mall.TagBonus > 0 ? $"   ·   +${mall.SweepBonus + mall.TagBonus} on win" : "") :
                !mall.ModelsWon && mall.ModelWins >= MallPrototype.WarrantyBlocks && (!mall.TaggersEnabled || mall.Day%2==0) ?
                    mall.Progression.MesmerizerBuilt ? "Ray the Warranty seller to steal a shield." :
                    "Knock out the Warranty seller to break the shield." :
                mall.TaggersEnabled && !mall.ModelsWon ? "Right-click with Jet Fists to return pink tags. +$35." :
                mall.SweepEnabled && !mall.ModelsWon ? "Jump the sweeper to shock mannequins. +$25 on win." :
                tracked ? "Meet the mannequins at the crossing." :
                mall.ModelsWon ? "The mannequins have clocked out." :
                mall.JetSlamBuilt ? "Jump, aim down and right click to counter a slam." :
                $"Blast through {mall.ModelWaves} waves of rogue mannequins.",modelDetail);
            if (DeviceKey(new Rect(237,201,256,40),instruction, ready, true, ready || tracked))
            {
                if (tracked) mall.CloseModelDay();
                else mall.TrackModels();
            }
            // Sale-tag foreman, with a punched ticket and scanner stripes.
            Rounded(new Rect(682,105,152,140), Tile, 10);
            Rounded(new Rect(699,201,118,44), Occupied, 12);
            Rounded(new Rect(743,174,30,40), Night, 3);
            Rounded(new Rect(723,133,70,64), Cream, 14);
            Rounded(new Rect(717,152,82,24), Night, 6);
            for (int i=0;i<3;i++) Rounded(new Rect(729+i*22,115+(i==1?0:5),14,20),Brass,2);
            Rounded(new Rect(725,131,66,7),Brass,2);
            Rounded(new Rect(727,161,62,6), DangerRed, 3);
            Rounded(new Rect(752,159,12,10), Cream, 4);
            Rounded(new Rect(739,183,38,4), Pencil, 2);
            Rounded(new Rect(732,211,52,25), Cream, 3);
            for(int i=0;i<11;i++) Rounded(new Rect(737+i*4,215, i%3==0 ? 3 : 1,17), Night, 0);
        }

        private void DrawFlashSale()
        {
            bool tracked = mall.FlashActive;
            bool ready = mall.CanTrackFlash;
            string button = tracked ? "Cancel mission" :
                !mall.FlashUnlocked ? $"Defend 3 blocks    ·    {mall.ModelWins}/3" :
                mall.ModelsWon ? "Back tomorrow" :
                ready ? $"Track    ·    Earn ${mall.ModelPayout + MallPrototype.FlashPremium}" :
                mall.Phase != MallPrototype.DayPhase.Trading ? "Available during the day" :
                mall.SecondsRemaining < MallPrototype.FlashSeconds ? "Need 90s before closing" : "Route unavailable";
            int bonus = mall.ExpressBonus + mall.SweepBonus + mall.TagBonus;
            string detail = mall.ModelsWon ? "One mission per day. See you tomorrow!" :
                mall.ModelsFighting ? $"Block {mall.FlashStage}/3   ·   {mall.ModelTime}s left" +
                    (bonus > 0 ? $"   ·   +${bonus} on win" : "") :
                !mall.FlashUnlocked ? "Clear three different blocks in Floor Models." :
                "Reach the next fight in 12s for +$50 and 15 HP.";
            Rounded(new Rect(215,90,642,170),Night,12);
            GUI.Label(new Rect(237,103,360,21),"3 BLOCKS    /    90 SECONDS",modelLabel);
            GUI.Label(new Rect(236,126,360,36),"Flash Sale",modelTitle);
            GUI.Label(new Rect(237,165,360,25),detail,modelDetail);
            if (DeviceKey(new Rect(237,201,286,40),button,ready,true,ready || tracked))
            {
                if (tracked) mall.CloseModelDay();
                else mall.TrackFlashSale();
                return;
            }

            Rounded(new Rect(596,105,238,140),Tile,10);
            GUI.Label(new Rect(601,114,228,22),mall.TwinBosses ? "FINALE   /   TWO BOSSES" : "FINALE   /   ONE BOSS",keyLight);
            Rounded(new Rect(639,167,152,4),Brass,2);
            for (int i=0; i<3; i++)
            {
                bool cleared = tracked && i+1 < mall.FlashStage;
                bool target = tracked && i+1 == mall.FlashStage;
                float x = 612+i*75;
                if (target) Rounded(new Rect(x-4,141,64,56),Cream,10);
                Rounded(new Rect(x,145,56,48),cleared ? Mint : target || i==2 ? Brass : new Color(.80f,.73f,1f),7);
                GUI.Label(new Rect(x,145,56,48),mall.FlashStop(i),keyDark);
            }
            GUI.Label(new Rect(600,204,230,25),mall.ModelRevisit && mall.FlashUnlocked ? "Replay route" : "Defend the final block",keyLight);
        }

        private void DrawDoubleDown()
        {
            bool active = mall.DoubleDown, choose = mall.PrizeOffered, ready = mall.CanDoubleDown;
            bool locked = mall.ModelWins < MallPrototype.DoubleBlocks;
            int round = Mathf.Max(1,mall.ModelRound);
            string button = active ? "Cancel mission" :
                locked ? $"Defend 6 blocks    ·    {mall.ModelWins}/6" :
                mall.ModelsWon ? "Back tomorrow" :
                ready ? $"Track    ·    {mall.BlockId(mall.ModelBlock)}" :
                mall.Phase != MallPrototype.DayPhase.Trading ? "Available during the day" : "Need 65s before closing";
            string detail = choose ? "Lose the next fight and forfeit this prize." :
                locked ? "Defend six different retail blocks to enter." :
                mall.ModelsWon ? "New blocks pay more than replays." :
                mall.ModelsFighting ? $"Round {round}   ·   {mall.ModelTime}s left   ·   ${mall.PrizeAt(round)} on offer" :
                "Beat a boss. Bank the prize or fight two for double.";
            Rounded(new Rect(215,90,642,170),Night,12);
            GUI.Label(new Rect(237,103,390,21),choose ? $"ROUND {round} CLEAR    /    TIMER PAUSED" :
                mall.BossBest>0 ? $"BEST   ${mall.BossBest}    /    30 SECONDS PER ROUND" :
                "BOSS RUSH    /    30 SECONDS PER ROUND",modelLabel);
            GUI.Label(new Rect(236,126,375,36),choose ? $"Keep ${mall.PrizeAt(round)}?" : "Double Down",modelTitle);
            GUI.Label(new Rect(237,165,385,25),detail,modelDetail);

            // A row of visors shows the next formation before risking a payout.
            Rounded(new Rect(628,105,206,140),Tile,10);
            int count = choose ? round+1 : round;
            for(int i=0;i<count;i++)
            {
                float x=730+(i-(count-1)*.5f)*58;
                float y=152+Mathf.Abs(i-(count-1)*.5f)*9;
                Rounded(new Rect(x-24,y+26,48,21),Occupied,6);
                Rounded(new Rect(x-21,y-12,42,40),Cream,8);
                Rounded(new Rect(x-24,y-1,48,15),Night,5);
                Rounded(new Rect(x-18,y+5,36,4),DangerRed,2);
                for(int k=-1;k<=1;k++) Rounded(new Rect(x-4+13*k,y-26+Mathf.Abs(k)*4,8,17),Brass,2);
                Rounded(new Rect(x-20,y-13,40,4),Brass,1);
            }
            GUI.Label(new Rect(633,208,196,23),count==1 ? "ONE BOSS" : count==2 ? "TWO BOSSES" : "THREE BOSSES",keyLight);

            if (choose)
            {
                if (DeviceKey(new Rect(237,201,164,40),"Cash out",true,true))
                    mall.ChoosePrize(false);
                else if (DeviceKey(new Rect(411,201,195,40),mall.CanRaise ?
                    $"Risk it for ${mall.PrizeAt(round+1)}" : "Need 30s left",false,true,mall.CanRaise))
                    mall.ChoosePrize(true);
            }
            else if (DeviceKey(new Rect(237,201,270,40),button,ready,true,ready || active))
            {
                if (active) mall.CloseModelDay();
                else mall.TrackDoubleDown();
            }
            GUI.Label(new Rect(216,271,326,24),mall.ModelsWon ? "Replay prizes" : "Round prizes",deviceText);
            GUI.Label(new Rect(546,271,310,24),"Jet Fists    /    Hot Swap",deviceText);
            for (int i=1;i<=3;i++)
            {
                float x=215+(i-1)*106;
                bool current=active && round==i;
                Rounded(new Rect(x,301,99,80),current ? Mint : Soft,9);
                GUI.Label(new Rect(x+6,315,87,20),i==1?"1 BOSS":i+" BOSSES",keyDark);
                GUI.Label(new Rect(x+6,339,87,25),"$"+mall.PrizeAt(i),keyDark);
            }
            Rounded(new Rect(541,301,316,80),mall.Siphon ? Mint : Soft,9);
            GUI.Label(new Rect(552,306,294,20),mall.Siphon ? "INSTALLED" : "CLEAR ALL THREE ROUNDS",deviceSmall);
            GUI.Label(new Rect(552,327,294,22),"Siphon",deviceText);
            GUI.Label(new Rect(552,350,294,24),"Boosted hits heal 15 HP per cell.",deviceNote);
        }

        private void DrawOutbreak()
        {
            bool tracking = mall.OutbreakTracked;
            bool play = mall.CanTrackOutbreak;
            string block = mall.BlockId(mall.OutbreakBlock);
            string actionText = tracking ? "Cancel Outbreak" :
                mall.ModelWins < 2 ? $"Defend 2 blocks   ·   {mall.ModelWins}/2" :
                !mall.OutbreakUnlocked ? "Upgrade Pulse Pharmacy to Lv. 3" :
                mall.OutbreakWon ? "Back tomorrow" :
                !mall.LabOpen ? "Open Pulse Pharmacy" :
                mall.ServiceActive ? "Finish your service run" :
                mall.Phase!=MallPrototype.DayPhase.Trading ? "Available during the day" :
                !play ? "Too close to closing" : $"Track   ·   ${mall.CleanupPay} + $75 perfect";
            Rounded(new Rect(215,90,642,170),Night,12);
            GUI.Label(new Rect(237,103,406,21),mall.OutbreakWon ? "CLEARED" :
                !mall.OutbreakUnlocked ? "PULSE PHARMACY    /    LEVEL 3" :
                (mall.RushOutbreak ? "RUSH" : mall.FreshLab ? "NEW BLOCK" : "REPLAY") +
                "    /    " + block + $"    /    {mall.OutbreakSeconds} SEC",modelLabel);
            GUI.Label(new Rect(236,126,405,36),"Outbreak",modelTitle);
            string detail = mall.OutbreakLive ? $"{mall.Secured}/8 collected   ·   {mall.OutbreakTime}s left" :
                tracking ? "Head for the green crosses in "+block+"." :
                mall.OutbreakWon ? "All eight vials accounted for." : "Collect 8 vials. Miss one and a brute takes its place.";
            GUI.Label(new Rect(237,165,439,25),detail,modelDetail);
            if (DeviceKey(new Rect(237,201,274,40),actionText,play,true,play||tracking))
            {
                if (tracking) mall.StopOutbreak();
                else mall.TrackOutbreak();
            }
            if (!mall.OutbreakWon) GUI.Label(new Rect(524,209,145,23),$"{mall.VialLife}s per vial",modelLabel);

            // Draw the same cross and expiry ring the player will see at the crossing.
            Rounded(new Rect(682,105,152,140),Tile,10);
            Rounded(new Rect(700,117,116,116),Sea,58);
            Rounded(new Rect(706,123,104,104),Night,52);
            Rounded(new Rect(737,138,42,77),Cream,10);
            Rounded(new Rect(740,145,36,67),Mint,8);
            Rounded(new Rect(733,135,50,16),Brass,4);
            Rounded(new Rect(737,162,42,35),Tile,3);
            Paint(new Rect(754,167,8,25),Mint);
            Paint(new Rect(745,176,26,7),Mint);
            for (int i=0; i<4; i++) Paint(new Rect(740+i*11,138,3,10),Night);
        }

        private void DrawMissions()
        {
            modelTitle ??= Style(27,FontStyle.Bold,Cream);
            modelLabel ??= Style(13,FontStyle.Bold,Brass);
            modelDetail ??= Style(15,FontStyle.Normal,Mint);
            if (mall.ModelsTracked) mission = mall.DoubleDown ? Mission.Double : mall.FlashActive ? Mission.Flash : Mission.Models;
            if (mall.OutbreakTracked) mission = Mission.Outbreak;
            void Select(Mission id,float x,float width,string name)
            {
                bool chosen = mission==id;
                if (DeviceKey(new Rect(x,42,width,34),name,chosen,false,
                    !mall.ModelsTracked && !mall.OutbreakTracked || chosen)) mission=id;
            }
            Select(Mission.Models,341,107,"Floor Models");
            Select(Mission.Flash,454,88,"Flash Sale");
            Select(Mission.Double,548,110,"Double Down");
            Select(Mission.Outbreak,664,91,"Outbreak");
            if (mission==Mission.Outbreak) DrawOutbreak();
            else if (mission==Mission.Double) DrawDoubleDown();
            else if (mission==Mission.Flash) DrawFlashSale();
            else DrawNormalModels();

            if (mission==Mission.Outbreak)
            {
                GUI.Label(new Rect(216,271,300,24),"Pulse stim    /    Upgrades",deviceText);
                GUI.Label(new Rect(588,271,269,24),mall.CleanBlocks==mall.RetailSites && mall.CleanBlocks>0 ?
                    "Expand for new blocks" : mall.RushOutbreak ? "Rush   ·   +$100 per win" : $"{mall.CleanBlocks} / 3 blocks cleared",keyDark);
                WireCard(215,mall.CleanBlocks>0,"FIRST WIN","Shock Dose",mall.Progression.StimOwned ?
                    "Shock enemies within 8 m as you heal." : "Buy the stim at Pulse Pharmacy.");
                WireCard(541,mall.CleanBlocks>=3,"3 DIFFERENT BLOCKS","Gold Shock Dose","11 m radius and 170 damage.");
            }
            else if (mission==Mission.Flash)
            {
                GUI.Label(new Rect(216,271,300,24),"Grapple    /    Upgrades",deviceText);
                GUI.Label(new Rect(614,271,243,24),$"{mall.WireWins} of 3 different finales won",keyDark);
                WireCard(215,mall.LiveWire,"FIRST WIN","Live Wire","Right-click to shock a line of enemies.");
                WireCard(541,mall.GoldWire,"3 DIFFERENT FINALES","Gold Live Wire","Wider arc and 150 damage per hit.");
            }
            else if (mission==Mission.Models)
            {
                GUI.Label(new Rect(216,271,300,24),"Jet Fists    /    Upgrades",deviceText);
                string progress = mall.ModelWins >= mall.RetailSites && mall.RetailSites > 0 ?
                    "Expand for new blocks" : $"{mall.ModelWins} of {mall.RetailSites} retail blocks defended";
                GUI.Label(new Rect(628,271,229,24),progress,keyDark);
                Upgrade(215,1,"Arc coils","2 chain hits");
                Upgrade(378,2,"Jet Slam","Jump + aim down");
                Upgrade(541,3,"Quick charge","1.55s   ·   3 hits");
                Upgrade(704,6,"Gold coils","110 dmg   ·   4 hits");
            }

            Rounded(new Rect(215,393,642,2),Soft,1);
            GUI.Label(new Rect(216,405,276,26),"Lease approvals",deviceText);
            bool staff = mall.Progression.CoordinatorHired;
            bool change = mall.Phase is MallPrototype.DayPhase.Ready or MallPrototype.DayPhase.Trading or MallPrototype.DayPhase.WaitingForLease;
            if (!staff)
            {
                GUI.Label(new Rect(216,441,626,42),"Hire the leasing coordinator through Common Ground Leasing.",deviceNote);
                return;
            }
            if (mall.Progression.AnalystHired && DeviceKey(new Rect(681,401,176,32),
                mall.RecruitmentPaused ? "Resume offers" : "Pause offers", mall.RecruitmentPaused, false, change))
                mall.ToggleRecruitmentPause();
            Mode(215,"Manual",AutomaticLeasing.Manual);
            Mode(432,"New types",AutomaticLeasing.NewShopTypes);
            Mode(649,"All offers",AutomaticLeasing.AllOffers);
            GUI.Label(new Rect(216,488,640,28), !change ? "Available after collections" :
                mall.RecruitmentPaused ? "Incoming offers paused" :
                mall.LeasingMode == AutomaticLeasing.AllOffers ? "Your coordinator signs untouched offers between fights." :
                mall.LeasingMode == AutomaticLeasing.NewShopTypes ? "Your coordinator signs the first of each shop type." :
                "You sign each lease.",deviceNote);

            void Mode(float x, string label, AutomaticLeasing mode)
            {
                if (DeviceKey(new Rect(x,442,208,39),label,mall.LeasingMode == mode,false,change)) mall.SetLeasingMode(mode);
            }
            void WireCard(float x,bool installed,string goal,string label,string text)
            {
                Rounded(new Rect(x,301,316,80),installed ? Mint : Soft,9);
                GUI.Label(new Rect(x+11,306,294,20),installed ? "INSTALLED" : goal,deviceSmall);
                GUI.Label(new Rect(x+11,327,294,22),label,deviceText);
                GUI.Label(new Rect(x+11,350,294,24),text,deviceNote);
            }
            void Upgrade(float x,int count,string label,string bonus)
            {
                bool installed = mall.ModelWins >= count;
                Rounded(new Rect(x,301,153,80),installed ? Mint : Soft,9);
                GUI.Label(new Rect(x+11,306,133,20),installed ? "INSTALLED" : count == 1 ? "1 BLOCK" : count+" BLOCKS",deviceSmall);
                GUI.Label(new Rect(x+11,327,133,22),label,deviceText);
                GUI.Label(new Rect(x+11,350,133,24),bonus,deviceNote);
            }
        }
    }
}

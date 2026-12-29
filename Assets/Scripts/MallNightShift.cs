using System.Linq;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal int NightWins { get; private set; }
        private int lastNightWin;
        private bool selectedDefense, pickOvertime, overtimeHit;
        internal bool Overtime => pickOvertime && ArcWatch;
        internal int GoldShifts { get; private set; }
        internal bool GoldFor(int game) => (GoldShifts & (1<<game))!=0;
        internal int NightPay(int basePay) => Overtime ? 2*basePay : basePay;
        internal MallExpoHall ClosestExpo
        {
            get
            {
                MallExpoHall nearest = null;
                float best = float.PositiveInfinity;
                foreach (var hall in expoHalls.Values)
                {
                    float d = (hall.BookingTarget.bounds.center - PlayerPosition).sqrMagnitude;
                    if (d >= best) continue;
                    best = d;
                    nearest = hall;
                }
                return nearest;
            }
        }
        internal int ChosenShift => Invaded ? 5 : TillActive ? 4 : BlackoutActive ? 3 : SodaActive ? 2 :
            NightActive ? DefendingDuck ? 1 : 0 :
            Magnet && pickFleet ? 5 : ArcWatch && selectTill ? 4 : PopBoots && selectBlackout ? 3 :
            progression.QuackPackOwned && selectSoda ? 2 : NightWins>0 && selectedDefense ? 1 : 0;
        internal bool CanChoose(int shift) => shift switch
        {
            0=>true, 1=>NightWins>0, 2=>progression.QuackPackOwned, 3=>PopBoots, 4=>ArcWatch, 5=>Magnet, _=>false
        };
        internal void PickShift(int shift)
        {
            if (NightActive || !CanChoose(shift)) return;
            pickFleet=shift==5;
            if (!pickFleet) pickBlitz=false;
            selectTill=shift==4;
            selectBlackout=shift==3;
            selectSoda=shift==2;
            selectedDefense=shift==1;
        }
        internal void PickOvertime(bool active)
        {
            if (!NightActive && ArcWatch) { pickOvertime=active; pickBlitz=false; }
        }

        private MallExpoHall arena;
        private int round;
        private float roundAt, nightEndsAt, messageUntil;
        private string nightResult;
        internal bool JustWonBoots { get; private set; }
        private const int NightRounds = 3;
        // The next wave and its warnings must use exactly the same entrance order.
        private int WaveEntrance(int wave, int slot, bool defense)
        {
            // Wave two sends its runners from opposite ends and its bruiser from the side.
            if (defense && wave == 2 && slot != 0) slot = 3 - slot;
            return (wave + NightWins + slot) % 4;
        }

        internal int IncomingRunners => DefendingDuck && roundAt > 0 ? round + 1 : 0;

        internal Vector3 RunnerWarning(int index)
        {
            var side = RouteForWave(WaveEntrance(round+1,index,true));
            return arena.transform.TransformPoint(new Vector3(side.x,0,side.y) * (17f + 2f*index));
        }

        internal int NightPrize(bool defense) => 9000 + Mathf.Min(NightWins, 5) * 1500 + (defense ? 4000 : 0);
        internal bool NightActive => arena != null;
        internal bool NightWonToday => lastNightWin > 0 && lastNightWin == Day;
        internal int NightSeconds => Mathf.CeilToInt(TimeLeft(nightEndsAt));
        internal string NightMessage => !NightActive ? (Time.time < messageUntil ? nightResult : null) :
            Invaded && Blitz ? $"Blitz   ·   {ClearedWaves} cleared   ·   {NightSeconds}s" :
            Invaded ? $"UFO Clearance   ·   {fleet.Wave+1}/3   ·   {NightSeconds}s" :
            TillActive ? $"Tillzilla   ·   {TillHits}/6   ·   {NightSeconds}s" :
            BlackoutActive ? $"Breaker {round+1}/3   ·   {NightSeconds}s" :
            SodaActive ? $"Can {round+1}/3   ·   {CanHealth} {(CanHealth==1 ? "hit" : "hits")}   ·   {NightSeconds}s" :
            roundAt > 0 ? $"Wave {round + 1} in {Mathf.CeilToInt(TimeLeft(roundAt))}s   ·   {NightSeconds}s left" :
            $"Wave {round} / 3   ·   {hostiles.Count(e => !e.Out)} left   ·   {NightSeconds}s";
        internal float NightFraction => Mathf.Clamp01(TimeLeft(nightEndsAt) / (Invaded ? FleetLimit : TillActive ? TillLimit : BlackoutActive ? blackout.Duration : SodaActive ? SodaTime : 100f));

        private void NightOptions(MallExpoHall hall)
        {
            if (hall == null || Phase != DayPhase.Ready || Collecting) return;
            if (NightActive)
            {
                ActionTitle = Invaded ? "UFO Clearance" : TillActive ? "Final Sale" : BlackoutActive ? "Lights Out" : SodaActive ? "Pop Off" : DefendingDuck ? "Duck & Cover" : "Night shift";
                ActionInfo = NightMessage;
                Choose("Back to the fight", CloseActions);
                Choose("End run", () => { EndNight(false); CloseActions(); });
                return;
            }
            if (progression.Tier < 4) return;
            ActionTitle = "Expo desk";
            if (NightWonToday) { ActionInfo += "\nNight shift cleared."; return; }
            if (!progression.JetFistsBuilt) { ActionInfo += "\nNight shift needs Jet Fists."; return; }
            bool boss=ChosenShift==4, aliens=ChosenShift==5;
            bool dark=ChosenShift==3, pop=ChosenShift==2, defense=ChosenShift==1;
            if (pop && !HasNextCommunityEvent) ActionInfo = "Dodge every ring   ·   +" + Money(CleanBonus);
            if (dark && !HasNextCommunityEvent) ActionInfo = "Moths ate the power. Again.";
            if (boss && !HasNextCommunityEvent) ActionInfo=Magnet ? "Today's special   ·   "+TillSpecial :
                "Tillzilla refuses all returns.";
            if (aliens && !HasNextCommunityEvent) ActionInfo=Blitz ? "Survive 75s. Clear three waves." : "Take us to your manager.";
            ActionInfo += Blitz ? "\n+$50 per extra wave   ·   Six for faster cooling" : aliens ? "\nHold click to fire   ·   Right-click to reflect" : boss ? "\nRight-click on green   ·   Dodge the bags" : dark ? "\nShine on moths, then charge each breaker" : pop ? "\nChase 3 cans  ·  Jump the rings and blast" :
                defense ? "\nGuard the duck  ·  Blast gold runners first" :
                NightWins == 0 ? "\nCleanup  ·  3 waves for faster Jet Fists" : "\n3 waves in 100s  ·  Stay in the hall";
            if (Blitz) Commit("Start Blitz   ·   Win $410+",()=>StartInvasion(hall));
            else if (aliens) Commit($"Start UFO Clearance   ·   Win {Money(NightPay(InvasionPrize))}",()=>StartInvasion(hall));
            else if (boss) Commit($"Start Final Sale   ·   Win {Money(NightPay(TillPay))}",()=>StartTill(hall));
            else if (dark) Commit($"Start Lights Out   ·   Win {Money(NightPay(LightsPrize))}", () => StartBlackout(hall),progression.WatchBuilt);
            else if (pop) Commit($"Start Pop Off   ·   Win {Money(NightPay(SodaPrize))}", () => StartSoda(hall));
            else
            {
                string label = defense ? "Start defense" : NightWins > 0 ? "Start cleanup" : "Start night shift";
                Commit($"{label}   ·   Win {Money(NightPay(NightPrize(defense)))}", () => StartNight(hall, defense));
            }
            // Keep the shift action first, with daytime booking in a separate row.
            if (choices.Count==2) (choices[0],choices[1])=(choices[1],choices[0]);
            if (NightWins == 0) return;
            GroupOptions(Blitz ? $"Blitz   /   Best   {BestClearance} waves" : aliens ? (Overtime ? "UFO Clearance   /   Gold blaster" : "UFO Clearance   /   Pulse blaster") :
                boss ? (Magnet ? "Final Sale   /   Return six coins" : "Final Sale   /   Unlock the coin magnet") :
                dark && !ArcWatch ? "Night shift   /   Unlock the Arc watch" :
                pop && !PopBoots ? "Night shift   /   Unlock a double jump" :
                defense && !progression.QuackPackOwned ? "Night shift   /   Unlock the Quack Pack" : "Night shift",
                ArcWatch || progression.QuackPackOwned && !PopBoots ? 3 : 2);
            Pick("Cleanup", ChosenShift==0, () => PickShift(0));
            Pick("Duck & Cover", defense, () => PickShift(1));
            if (progression.QuackPackOwned) Pick("Pop Off", pop, () => PickShift(2));
            if (PopBoots) Pick("Lights Out", dark, () => PickShift(3));
            if (ArcWatch)
            {
                Pick("Final Sale", boss, () => PickShift(4));
                if (Magnet) Pick("UFO Clearance",aliens,()=>PickShift(5));
                bool bonus=aliens && progression.PulseOwned;
                GroupOptions(Blitz ? "Blitz   /   Most waves in 75 seconds" : "Overtime   /   One hit ends the run",bonus?3:2);
                Pick("Standard", !Overtime && !Blitz, () => PickOvertime(false));
                Pick(bonus?"Overtime ×2":"Overtime   ·   2x pay", Overtime, () => PickOvertime(true));
                if(bonus) Pick("Blitz", Blitz, PickBlitz);
            }
        }

        internal bool StartNight(MallExpoHall hall, bool defense = false)
        {
            if (Phase != DayPhase.Ready || Collecting || NightActive || NightWonToday || progression.Tier < 4 ||
                defense && NightWins == 0 || hall == null || !expoHalls.ContainsValue(hall) ||
                MapCellAt(PlayerPosition) != hall.Cell || !EquipGadget(PrototypeRecipe.JetFists)) return false;
            arena = hall;
            overtimeHit=false;
            immuneUntil=Time.time;
            round = 0;
            if (defense) ShowDuck(100);
            roundAt = Time.time + 4f;
            nightEndsAt = Time.time + 100f;
            nextBlast = Time.time;
            Health = 100;
            return true;
        }

        private void UpdateNight()
        {
            if (Invaded) { UpdateInvasion(); return; }
            if (TillActive)
            {
                UpdateTill();
                return;
            }
            if (BlackoutActive)
            {
                UpdateBlackout();
                return;
            }
            if (SodaActive)
            {
                UpdateSoda();
                return;
            }
            if (DefendingDuck && DuckHealth == 0 || Time.time >= nightEndsAt || Phase != DayPhase.Ready || MapCellAt(PlayerPosition) != arena.Cell)
            {
                EndNight(false);
                return;
            }
            if (roundAt > 0)
            {
                if (Time.time < roundAt) return;
                roundAt = 0;
                round++;
                bool defense = DefendingDuck;
                int count = defense ? round + (round > 1 ? 1 : 0) : round + Mathf.Min(2, NightWins / 2);
                int spawned = 0;
                for (int i=0; i<count; i++)
                {
                    bool runner = defense && i < round;
                    var side = RouteForWave(WaveEntrance(round,i,defense));
                    float distance = runner ? 17f + i * 2f : 17f;
                    var local = new Vector3(side.x * distance + side.y * (i >= 4 ? 4f : 0f),
                        0f, side.y * distance + side.x * (i >= 4 ? 4f : 0f));
                    var point = arena.transform.TransformPoint(local);
                    var enemy = MallEnemy.Spawn(layout, art, point, HostileKind.Mutant, seconds: 110f, runner: runner);
                    if (enemy == null) continue;
                    hostiles.Add(enemy);
                    spawned++;
                }
                if (spawned == 0 || defense && spawned != count) EndNight(false);
                return;
            }
            if (hostiles.Exists(e => e != null && !e.Out)) return;
            if (round == NightRounds) EndNight(true);
            else
            {
                Health = Mathf.Min(100, Health + 15);
                roundAt = Time.time + 4.5f;
            }
        }

        private static Vector2Int RouteForWave(int side) => side switch
        {
            0 => Vector2Int.up, 1 => Vector2Int.right, 2 => Vector2Int.down, _ => Vector2Int.left
        };

        private void EndNight(bool won)
        {
            if (!NightActive) return;
            freightAt = 0;
            FinishBowl();
            overtimeHit=false;
            bool fleetWin=Invaded;
            bool timed=fleetWin && Blitz;
            int clears=ClearedWaves;
            int fleetPay=timed ? BlitzPrize:InvasionPrize;
            if (won && timed) BestClearance=Mathf.Max(BestClearance,clears);
            if (fleetWin) CloseSky(won);
            bool tillWin=TillActive;
            if (tillWin)
            {
                till=null;
                tillArt.Close();
                nextBlast=Time.time;
            }
            bool restoredPower = BlackoutActive;
            if (restoredPower) StopBlackout();
            bool popped = SodaActive;
            bool perfect = CleanRun;
            if (popped)
            {
                can.Root.gameObject.SetActive(false);
                soda = null;
            }
            bool defended = DefendingDuck;
            if (defended) duckPad.gameObject.SetActive(false);
            arena = null;
            foreach (var enemy in hostiles)
                if (enemy != null) enemy.Retire();
            hostiles.Clear();
            JustWonBoots = false;
            messageUntil = Time.time + 5;
            nightResult = defended && DuckHealth <= 0 ? "Duck down!  ·  Retry at desk" : "Run over  ·  Retry at expo desk";
            DuckHealth = 0;
            if (!won) return;
            bool newArc = restoredPower && !ArcWatch;
            if (restoredPower) ArcWatch=true;
            int reward = NightPay(fleetWin ? fleetPay : tillWin ? TillPay : restoredPower ? LightsPrize : popped ? SodaPrize : NightPrize(defended));
            if (perfect) reward+=CleanBonus;
            bool gilded=false;
            if(tillWin)
            {
                Magnet=true;
                if (Overtime) GoldMagnet=true;
            }
            else if (Overtime && !fleetWin)
            {
                int previous=GoldShifts;
                GoldShifts |= 1 << (restoredPower ? 3 : popped ? 2 : defended ? 1 : 0);
                gilded=previous!=GoldShifts && GoldShifts==15;
            }
            if (perfect) NoSpills = true;
            bool newBoots = popped && !PopBoots;
            if (newBoots)
            {
                JustWonBoots = true;
                UnlockBoots();
            }
            bool newGadget = defended && !progression.QuackPackOwned;
            if (newGadget)
            {
                progression.QuackPackOwned = true;
                EquipGadget(PrototypeRecipe.QuackPack);
            }
            lastNightWin = Day;
            NightWins++;
            CashCents += reward;
            nightResult = timed ? $"{clears} waves   ·   +{Money(reward)}" : fleetWin ? $"{(Overtime ? "Gold blaster" : "Pulse blaster")}  ·  +{Money(reward)}" :
                tillWin ? $"{(Overtime ? "Gold magnet" : "Coin magnet")}  ·  +{Money(reward)}" :
                gilded ? $"Gold watch  ·  +{Money(reward)}" :
                Overtime ? $"Overtime  ·  +{Money(reward)}" : restoredPower ? $"{(newArc ? "Arc watch unlocked" : "Power restored")}  ·  +{Money(reward)}" :
                newBoots ? $"Tap Space twice  ·  +{Money(reward)}" :
                perfect ? $"No spills!  ·  +{Money(reward)}" : popped ? $"Cans crushed  ·  +{Money(reward)}" : newGadget ? $"Quack Pack  ·  +{Money(reward)}" :
                defended ? $"Duck safe  ·  +{Money(reward)}" : NightWins == 1 ? $"Jet cooldown 2s  ·  +{Money(reward)}" : $"Shift cleared  ·  +{Money(reward)}";
            nextBlast = Time.time;
            RefreshLedger();
            SavePlanningCheckpoint();
        }

        private void CaptureNight(MallCheckpoint save)
        {
            save.ChosenShift=ChosenShift;
            save.PreferOvertime=Overtime;
            save.Till=till;
            SaveFleet(save);
            CaptureCoins(save);
            save.NightWins = NightWins;
            save.LastNightWin = lastNightWin;
            save.PopBoots = PopBoots;
            save.NoSpills = NoSpills;
            save.SodaActive = SodaActive;
            save.Soda = soda;
            save.Overtime=NightActive && Overtime;
            save.GoldShifts=GoldShifts;
            save.BlackoutActive=BlackoutActive;
            save.Blackout=blackout;
            save.ArcWatch=ArcWatch;
            save.ArcCooldown=TimeLeft(arcReady);
            if (!NightActive) return;
            save.DuckHealth = DuckHealth;
            save.NightHall = arena.Cell;
            save.NightRound = round;
            save.NightTime = TimeLeft(nightEndsAt)-(Invaded ? TimeLeft(fleetResume) : TillActive ? TimeLeft(resumeTill) : 0);
            save.NightDelay = TimeLeft(roundAt);
            save.NightEnemies = hostiles.Where(e => e != null && !e.Out)
                .Select(e => new MallCheckpoint.Hostile { Position=e.transform.position, Health=e.Health, Mutant=true, Runner=e.Runner, AttackDelay=e.AttackDelay, Bowled=bowled.Contains(e) })
                .ToArray();
        }

        private void RestoreNight(MallCheckpoint save)
        {
            if (save.PopBoots && progression.QuackPackOwned)
            {
                UnlockBoots();
                NoSpills = save.NoSpills;
                ArcWatch = save.Version>=30 && save.ArcWatch;
                if (ArcWatch && save.GoldShifts is >=0 and <=15) GoldShifts=save.GoldShifts;
                if (ArcWatch && save.ArcCooldown is >=0 and <=3.5f)
                    arcReady=Time.time+save.ArcCooldown;
            }
            NightWins = Mathf.Clamp(save.NightWins, 0, Day);
            lastNightWin = Mathf.Clamp(save.LastNightWin, 0, Day);
            if (save.Version>=33)
            {
                RestoreCoins(save);
                RestoreBlaster(save);
                PickShift(save.ChosenShift);
                PickOvertime(save.PreferOvertime);
                if (save.Version>=36 && save.Blitz) PickBlitz();
            }
            if (save.NightTime <= 0 || !float.IsFinite(save.NightTime) || !float.IsFinite(save.NightDelay) ||
                save.NightRound is < 0 or > NightRounds || save.NightEnemies == null ||
                save.NightEnemies.Length > 5 || Phase != DayPhase.Ready || NightWonToday ||
                !expoHalls.TryGetValue(save.NightHall, out var hall)) return;
            if (save.DuckHealth is < 0 or > 100 || save.DuckHealth % 10 != 0 ||
                save.DuckHealth > 0 && NightWins == 0) return;
            pickOvertime=!Blitz && ArcWatch && save.Overtime;
            // JsonUtility writes a default object even when the run was null.
            // For a live shift the saved selection is always the active game.
            if (save.Version>=36 && save.ChosenShift==5)
            {
                RestoreFleet(save,hall);
                return;
            }
            if (save.Version>=33 && save.ChosenShift==4)
            {
                RestoreTill(save,hall);
                return;
            }
            if (save.Version>=30 && save.BlackoutActive)
            {
                RestoreBlackout(save,hall);
                return;
            }
            if (save.SodaActive)
            {
                RestoreSoda(save, hall);
                return;
            }
            arena = hall;
            if (save.DuckHealth > 0)
            {
                selectedDefense = true;
                ShowDuck(save.DuckHealth);
            }
            round = save.NightRound;
            nightEndsAt = Time.time + Mathf.Min(100,save.NightTime);
            roundAt = save.NightDelay > 0 || round == 0 ? Time.time + Mathf.Clamp(save.NightDelay,.1f,4.5f) : 0;
            foreach (var unit in save.NightEnemies)
            {
                if (unit == null || !float.IsFinite(unit.Position.sqrMagnitude) || unit.Health is < 1 or > 150 ||
                    !float.IsFinite(unit.AttackDelay) || unit.Runner && (!DefendingDuck || unit.Health > 75))
                { EndNight(false); return; }
                var enemy = MallEnemy.Spawn(layout, art, unit.Position, HostileKind.Mutant, unit.Health, 110f, unit.Runner);
                if (enemy == null) { EndNight(false); return; }
                if (unit.Bowled) bowled.Add(enemy);
                enemy.AttackDelay = unit.AttackDelay;
                hostiles.Add(enemy);
            }
        }
    }

    public sealed partial class MallHud
    {
        private GUIStyle nightText, nightHeader;

        private void DrawNights()
        {
            var expo = mall.ClosestExpo;
            bool cleared = mall.NightWins > 0, won = mall.Progression.QuackPackOwned;
            string status = mall.Invaded ? mall.NightMessage : mall.TillActive ? $"Final Sale   /   {mall.TillHits} of 6 returns" : mall.BlackoutActive ? $"Lights Out   /   Breaker {mall.LitPanels+1} of 3   /   {mall.BreakerBlock}" :
                mall.SodaActive ? $"Pop Off   /   Can {mall.CansPopped+1} of 3   /   Block {mall.SodaBlock}" :
                mall.NightActive ? "In progress   /   Stay inside the hall" :
                mall.NightWonToday ? "Shift cleared   /   Come back tomorrow" :
                expo == null ? "Build an expo hall to host a night shift" :
                !mall.Progression.JetFistsBuilt ? "Build Jet Fists at the prototype desk" :
                mall.Phase != MallPrototype.DayPhase.Ready || mall.Collecting ? "Opens after closing and collections" :
                "Ready   /   Start at the expo desk";
            Rounded(new Rect(215,90,642,72),Night,10);
            GUI.Label(new Rect(233,98,430,32),status,action);
            GUI.Label(new Rect(233,129,430,22),mall.Invaded ? "Hold click to fire. Right-click to reflect." :
                mall.TillActive ? "Right-click as the coin turns green." :
                mall.BlackoutActive ? "Shine on moths, then aim at the lightning bolt." :
                mall.SodaActive ? "Right-click to hit. Jump over the foam." :
                mall.NightActive ? "One win each day   /   Retry for free" :
                mall.Blitz ? "Survive 75s. Clear three waves. Six for faster cooling." :
                mall.ChosenShift==5 ? "Hold click to fire. Right-click to reflect." :
                mall.ChosenShift==4 && mall.Magnet ? mall.MagnetSummary :
                mall.ArcWatch && mall.GoldShifts==15 ? "Four perfect shifts   /   Gold watch earned" :
                "Select a shift here, then start at the desk.",caption);
            if (mall.NightActive && DeviceKey(new Rect(672,106,168,40),"End run", false, true))
            {
                mall.AbandonNight();
                mall.CloseTablet();
                return;
            }
            bool track = expo != null && mall.Progression.MinimapBuilt && !mall.NightActive;
            if (track && DeviceKey(new Rect(672,106,168,40),$"Track desk   ·   {mall.BlockId(expo.Cell)}", false, true))
            {
                mall.SelectWaypoint(MapDestination.ExpoDesk);
                mall.CloseTablet();
                return;
            }
            DrawShiftCards(cleared,won);
        }

        private static void Medal(float x,float y)
        {
            Rounded(new Rect(x-8,y+4,16,16),DangerRed,1);
            Rounded(new Rect(x-13,y-13,26,26),Brass,13);
            Rounded(new Rect(x-9,y-9,18,18),Night,9);
            Rounded(new Rect(x-5,y-5,10,10),Brass,5);
        }

        private static void CanIcon(float x,float y)
        {
            var red = new Color(1,.36f,.26f);
            Rounded(new Rect(x-10,y-39,20,18),Cream,7);
            Rounded(new Rect(x-5,y-35,10,12),Night,4);
            Rounded(new Rect(x-23,y-29,46,64),red,7);
            foreach (int side in new[] {-1,1})
            {
                Rounded(new Rect(x-22,y+side*31,44,5),Cream,2);
                Rounded(new Rect(x+side*10-7,y-13,14,16),Cream,7);
                Rounded(new Rect(x+side*8-3,y-9,6,8),Night,3);
                Rounded(new Rect(x+side*30-7,y-2,14,18),red,7);
                Rounded(new Rect(x+side*37-4,y-23,8,8),Brass,4);
                Rounded(new Rect(x+side*44-2,y-9,4,4),Mint,2);
            }
            Rounded(new Rect(x-9,y+7,18,5),Night,2);
            Rounded(new Rect(x-15,y+19,30,4),Brass,2);
        }

        private void DrawSoda(float x,float y)
        {
            var target = mall.SodaTarget;
            if (!mall.ReadWayfinding(mapWalkRoute,target,out float turn,out float meters))
            {
                meters = mall.CanDistance;
                turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(mall.PlayerHeading,Vector3.up),
                    Vector3.ProjectOnPlane(target-mall.PlayerPosition,Vector3.up),Vector3.up);
            }
            float lead=mall.RingLead;
            bool danger=lead<1.2f;
            var color=danger ? new Color(1,.43f,.29f) : Mint;
            Rounded(new Rect(x,y,250,82),Ink,8);
            MapText(new Rect(x+14,y+5,126,21),$"POP OFF   {mall.CansPopped+1}/3",nightHeader,13);
            if (mall.CleanRun) GUI.Label(new Rect(x+151,y+5,45,21),"+$50",receiptStyle);
            GUI.Label(new Rect(x+199,y+5,48,21),$"{mall.NightSeconds}s",caption);
            int total=2+mall.CansPopped;
            for(int i=0;i<total;i++)
                Rounded(new Rect(x+14+i*224f/total,y+30,224f/total-4,6),i<mall.CanHealth ? color : Tile,2);
            bool jet=mall.EquippedGadget==PrototypeRecipe.JetFists;
            string note=lead<.46f ? "Jump!" : danger ? "Ring coming" :
                jet && mall.CanInRange ? mall.JetReady ? "Right-click to blast" : mall.CanName :
                meters<14 && !jet ? "Punch or equip Jet Fists" : $"Can   /   {mall.SodaBlock}   ·   {Mathf.RoundToInt(meters)} m";
            nightText ??= new GUIStyle(receiptStyle);
            MapText(new Rect(x+14,y+40,198,28),note,nightText,17);
            DrawRouteArrow(new Vector2(x+224,y+54),turn);
            Paint(new Rect(x+14,y+72,220 * mall.NightFraction,3),mall.NightSeconds<=15 ? DangerRed : Brass);
        }

        private static readonly string[] duckPixels =
        {
            "   * * *       ",
            "   GGGGG       ",
            "   GGGGG       ",
            "  YYYYYYY      ",
            "  Y#YYYYY      ",
            "OOYYYYYYY    Y ",
            " OOOYYYYYYYYYYY",
            "   YYYGGGGGGYY ",
            "  YYYYYGGGGYYY ",
            "   YYYYYYYYYY  ",
            "    YYYYYYYY   ",
            " **         ** "
        };

        private static void DuckIcon(float x, float y)
        {
            for (int i=0; i<duckPixels.Length; i++)
            for (int j=0; j<duckPixels[i].Length; j++)
            {
                char c = duckPixels[i][j];
                if (c == ' ') continue;
                var tint = c switch { 'G' => Brass, 'O' => DangerRed, '#' => Night, '*' => Mint, _ => new Color(1f,.85f,.36f) };
                Rounded(new Rect(x+6*j-6,y+6*i,6.4f,6.4f), tint,0);
            }
        }

        private void DrawNight(float width)
        {
            string rush = mall.ToyNotice;
            string club=mall.NightActive ? null : mall.RallyMessage;
            string dog=mall.NightActive ? null : mall.DogNotice;
            string message = dog ?? club ?? rush ?? mall.NightMessage;
            if (message == null) return;
            float left = (width - 250) * .5f;
            float y = width < 975 ? 141f : 24f;
            nightHeader ??= new GUIStyle(caption) { wordWrap = false };
            if (mall.BlackoutActive)
            {
                DrawBlackout(left,y);
                return;
            }
            if (mall.SodaActive)
            {
                DrawSoda(left,y);
                return;
            }
            bool duck = mall.DefendingDuck;
            Rounded(new Rect(left,y,250,duck ? 85 : 59), Ink,7);
            string title = dog!=null ? "BISCUIT" : club!=null ? "STAMP RALLY" : rush == null && !mall.NightActive && mall.JustWonBoots ? "POP BOOTS UNLOCKED" :
                rush != null ? mall.ToyFansActive ? "CLICK FANS TO SIGN TOYS" : "POCKET PARADE" : duck ? "DUCK & COVER" :
                mall.NightActive && mall.NightSeconds > 96 ? "CLEANUP ON AISLE AAAH" : "NIGHT SHIFT";
            MapText(new Rect(left+13,y+4,duck ? 141 : 223,21),title,nightHeader,13);
            if (duck)
            {
                MapText(new Rect(left+157,y+4,86,21),$"Duck {mall.DuckHealth}%",nightHeader,13);
                Paint(new Rect(left+13,y+29,224,6),Tile);
                Paint(new Rect(left+13,y+29,2.24f*mall.DuckHealth,6),mall.DuckHealth <= 30 ? DangerRed : Mint);
                y += 26;
            }
            nightText ??= new GUIStyle(receiptStyle);
            MapText(new Rect(left+13,y+23,228,26),message,nightText,15);
            if (mall.NightActive)
                Paint(new Rect(left+8,y+52,234 * mall.NightFraction,3),mall.NightSeconds <= 15 ? Color.red : Brass);
        }
    }
}

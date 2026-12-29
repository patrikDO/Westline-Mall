using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    [System.Serializable]
    internal sealed class BeatSave
    {
        public int Best, Shows, LastShow, Hits, Attempts, Contacts, LastRush;
        public bool Playing, Trading;
        public float Recharge, Elapsed;
        public int[] Dancers;
    }

    public sealed partial class MallPrototype
    {
        internal const int BeatCount=8, CrowdLimit=8, GoldShows=3;
        internal const float BeatWindow=.31f;
        internal static int BeatPrice => MallProgression.Recipe(PrototypeRecipe.BeatBox).PriceCents;
        internal MallTenant RecordShop => leases.Find(t=>t.Shop.Kind==ShopKind.Records);
        internal bool BeatPlaying { get; private set; }
        internal bool ShowBeatScore => !BeatPlaying && Time.time<setResultUntil;
        internal int BeatMask { get; private set; }
        internal int AttemptMask { get; private set; }
        internal int ShowDays { get; private set; }
        internal int BestTips { get; private set; }
        internal bool GoldBox => ShowDays==GoldShows;
        internal bool ShowToday => lastShow==Day;
        internal bool PaidSet => paidSet && RecordShop is { } shop && !shop.Shop.OnStrike;
        internal float BeatTime => (Time.time-beatStart)/BeatPeriod-2;
        internal int Tempo => 96+(Day-1)%3*12;
        internal float BeatPeriod => 60f/Tempo;
        internal float BoxRecharge => TimeLeft(nextSet);
        internal int Audience => dancers.Count;
        internal float BeatFlash => Mathf.Clamp01(1-(Time.time-lastTap)*4.8f);
        internal bool CleanTap { get; private set; }
        internal string BeatReaction { get; private set; }
        internal string ShowHeadline { get; private set; }
        internal string ShowDetails { get; private set; }
        internal int NotesHit
        {
            get
            {
                int n=0;
                for(int bits=BeatMask;bits!=0;bits&=bits-1) n++;
                return n;
            }
        }

        private readonly List<MallCustomer> dancers=new(CrowdLimit);
        private float beatStart,nextSet,setResultUntil,lastTap=-20;
        private int lastStep,lastShow,contacts,lastRush;
        private bool paidSet;
        private float Recovery => GoldBox ? 6 : 9;
        private const float LastBeat=BeatCount-.5f;
        private bool Booked => Phase==DayPhase.Trading && !sentVisitorsHome && SecondsRemaining>=15;
        internal string BeatHint => BeatPlaying ? $"{Tempo} BPM   /   Scroll to stop" :
            BoxRecharge>0 ? $"Recharging   ·   {BoxRecharge:0.0}s" :
            NightActive ? "Click   ·   Blast to the beat" :
            !Booked || RecordShop==null || RecordShop.Shop.OnStrike ? "Click   ·   Practice set" :
            nearbyDancers==0 ? "Click near a crowd" : nearbyDancers==1 ? "1 dancer   ·   Click to play" :
            $"{nearbyDancers} dancers   ·   Click to play";

        private int nearbyDancers;
        private float scoutAgain;
        private readonly Dictionary<Vector2Int,int> potentialCrowds=new();
        private int crowdSession=-1;
        private Vector2Int? busyFloor;
        internal Vector2Int? CrowdBlock
        {
            get
            {
                if (!TabletOpen || !progression.MinimapBuilt || !progression.BeatBoxOwned || !Booked ||
                    BeatPlaying || Delivery!=null || ReviewingFood) return null;
                if(crowdSession==TabletSession) return busyFloor;
                crowdSession=TabletSession;
                potentialCrowds.Clear();
                busyFloor=null;
                int largest=0;
                foreach(var guest in visitors)
                {
                    if(guest==null || !guest.CanDance) continue;
                    var cell=MapCellAt(guest.transform.position);
                    if (cell==MallLayout.OfficeGrid) continue;
                    potentialCrowds.TryGetValue(cell,out int count);
                    potentialCrowds[cell]=++count;
                    if(count>largest)
                    {
                        largest=count;
                        busyFloor=cell;
                    }
                }
                return busyFloor;
            }
        }

        internal bool FindAudience()
        {
            if (CrowdBlock is not { } cell || !EquipGadget(PrototypeRecipe.BeatBox)) return false;
            GuideToBlock(cell);
            CloseTablet();
            return true;
        }

        private void CountAudience()
        {
            if (Time.time<scoutAgain || !Booked || BoxRecharge>0) return;
            scoutAgain=Time.time+.35f;
            nearbyDancers=0;
            foreach(var v in visitors)
            {
                if (v==null || !v.CanDance || !InEarshot(v.transform.position,15)) continue;
                if (++nearbyDancers==CrowdLimit) break;
            }
        }

        private bool CanSellBox(MallTenant owner) => !progression.BeatBoxOwned && owner!=null &&
            owner.Shop!=null && owner.Shop.Kind==ShopKind.Records && leases.Contains(owner) && owner.AtDestination &&
            !owner.Shop.OnStrike && !Collecting && Phase is DayPhase.Ready or DayPhase.Trading;

        internal bool BuyBeatBox(MallTenant owner)
        {
            if (!CanSellBox(owner) || CashCents<BeatPrice) return false;
            progression.BeatBoxOwned=true;
            CashCents-=BeatPrice;
            EquipGadget(PrototypeRecipe.BeatBox);
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        private void RecordShopChoices(MallTenant owner)
        {
            if (!progression.BeatBoxOwned && !owner.Shop.OnStrike)
            {
                ActionInfo="Play for tips. Drop the bass on troublemakers.";
                Purchase("Buy Beat Box",BeatPrice,()=>BuyBeatBox(owner),CanSellBox(owner));
            }
            else if (progression.BeatBoxOwned && !owner.Shop.OnStrike)
            {
                ActionInfo=$"Best tips   {Money(BestTips)}    /    Encores   {ShowDays} of {GoldShows}";
                Commit("Equip Beat Box",()=>EquipGadget(PrototypeRecipe.BeatBox));
            }
        }

        internal bool TrackRecords()
        {
            if (!TabletOpen || !progression.MinimapBuilt || RecordShop is not { } shop) return false;
            directoryWaypoint=shop;
            tracking=MapDestination.Directory;
            MapVisible=true;
            CloseTablet();
            return true;
        }

        private void ResetShowDay()
        {
            if (BeatPlaying) EndSet(false);
            BestTips=0;
            setResultUntil=0;
        }

        private bool InEarshot(Vector3 at,float range)
        {
            var pos=PlayerPosition;
            return (pos-at).sqrMagnitude<=range*range &&
                !Physics.Linecast(pos+Vector3.up*1.22f,at+Vector3.up*1.22f,1,QueryTriggerInteraction.Ignore);
        }

        internal bool StartSet()
        {
            if (IsPaused || EquippedGadget!=PrototypeRecipe.BeatBox || BeatPlaying || BoxRecharge>0) return false;
            BeatPlaying=true;
            BeatMask=AttemptMask=contacts=0;
            paidSet=Booked && RecordShop is { } shop && !shop.Shop.OnStrike;
            beatStart=Time.time;
            setResultUntil=0;
            lastStep=-3;
            lastTap=-20;
            BeatReaction="";
            if (Booked)
            {
                foreach(var v in visitors)
                {
                    if (v==null || !v.CanDance || !InEarshot(v.transform.position,15)) continue;
                    v.JoinSet();
                    dancers.Add(v);
                    if(dancers.Count==CrowdLimit) break;
                }
            }
            UpdateBeatBox();
            return true;
        }

        // Each beat accepts a single attempt. An early click cannot be repeated for full credit.
        internal bool TapBeat()
        {
            if (!BeatPlaying || IsPaused) return false;
            float now=BeatTime;
            int index=Mathf.FloorToInt(now+.5f);
            if (index<0 || index>=BeatCount || (AttemptMask & (1<<index))!=0) return false;
            AttemptMask|=1<<index;
            lastTap=Time.time;
            CleanTap=Mathf.Abs(now-index)<=BeatWindow;
            if (!CleanTap)
            {
                BeatReaction=now<index ? "Early" : "Late";
                return false;
            }
            BeatMask|=1<<index;
            int count=0;
            foreach (var enemy in hostiles)
                if (SoundWave(enemy)) count++;
            if (SoundWave(ThiefBody)) count++;
            contacts+=count;
            BeatReaction=count>0 ? $"Blast ×{count}" : Mathf.Abs(now-index)<.12f ? "Perfect" : "Nice";
            PlayAccent(index);
            return true;
        }

        private bool SoundWave(MallEnemy enemy)
        {
            if (enemy==null || !enemy.Dangerous || !InEarshot(enemy.transform.position,10)) return false;
            Vector3 away=Vector3.ProjectOnPlane(enemy.transform.position-PlayerPosition,Vector3.up).normalized;
            // Use the shared combat path for stagger, knockouts, charm healing and stolen goods.
            return HitPerson(enemy.GetComponent<MallPersonVisual>(),away*4.5f+Vector3.up*2.4f,false,GoldBox ? 25 : 20);
        }

        private void UpdateBeatBox()
        {
            if (boombox==null || !boombox.gameObject.activeSelf) return;
            if (!BeatPlaying) CountAudience();
            if (BeatPlaying)
            {
                for (int i=dancers.Count-1;i>=0;i--)
                {
                    var v=dancers[i];
                    if (v!=null && v.Dancing && !v.Body.Down && (v.transform.position-PlayerPosition).sqrMagnitude<20*20) continue;
                    if(v!=null) v.LeaveSet();
                    dancers.RemoveAt(i);
                }
                float beat=BeatTime;
                if (beat>=LastBeat) EndSet(true);
                else
                {
                    int step=Mathf.FloorToInt(beat);
                    if (step>lastStep)
                    {
                        lastStep=step;
                        PlayStep(step);
                    }
                }
            }
            AnimateBeatBox();
        }

        private void EndSet(bool finished)
        {
            if (!BeatPlaying) return;
            BeatPlaying=false;
            int n=dancers.Count;
            bool paid=finished && PaidSet && Phase==DayPhase.Trading && !sentVisitorsHome;
            // A perfect set gives the record shop real footfall. Guests still have to reach the till.
            bool rush=paid && n>=3 && NotesHit==BeatCount && lastRush!=Day && SecondsRemaining>=30;
            int fans=0;
            foreach(var v in dancers)
            {
                if (v==null) continue;
                v.LeaveSet();
                if (rush && fans<3 && v.CanDance && v.ExtraStop(RecordShop.Shop)) fans++;
            }
            if (fans>0) lastRush=Day;
            dancers.Clear();
            ClearStage();
            nextSet=Time.time+Recovery;
            if (!finished) return;
            int hits=NotesHit;
            int score=paid ? 50*hits*n : 0;
            int earned=Mathf.Max(0,score-BestTips);
            if (earned>0)
            {
                BestTips=score;
                CashCents+=earned;
                RefreshLedger();
            }
            bool encore=paid && hits>=6 && n>=3 && !ShowToday && !GoldBox;
            if (encore)
            {
                lastShow=Day;
                ShowDays++;
                if (GoldBox)
                {
                    nextSet=Time.time+Recovery;
                    GoldTrim();
                }
            }
            ShowHeadline=encore ? GoldBox ? "Gold Beat Box unlocked!" : $"Encore   {ShowDays} / {GoldShows}" :
                hits==8 ? "No skips!" : hits==0 ? "A bold use of silence" : $"{hits} of 8 on beat";
            string result=contacts>0 ? contacts==1 ? "1 enemy hit" : $"{contacts} enemy hits" : !paid ? "Practice" :
                fans>0 ? $"{fans} to Side B" :
                n==0 ? "Try a busy aisle" : $"{n} dancing";
            ShowDetails=$"{hits}/8   ·   {result}"+(earned>0 ? "   ·   +"+Money(earned) : paid && n>0 ? "   ·   Best "+Money(BestTips) : "");
            setResultUntil=Time.time+2.75f;
            PlayFinish(hits>=6);
        }

        private void SaveMusic(MallCheckpoint save)
        {
            if (!progression.BeatBoxOwned) return;
            save.Music=new BeatSave {
                Best=BestTips, Shows=ShowDays, LastShow=lastShow, Hits=BeatMask, Attempts=AttemptMask, Contacts=contacts, LastRush=lastRush,
                Playing=BeatPlaying, Trading=paidSet, Recharge=BoxRecharge,
                Elapsed=BeatPlaying ? Mathf.Max(0,Time.time-beatStart) : 0,
                Dancers=dancers.FindAll(d=>d!=null && d.Dancing).ConvertAll(d=>d.VisitNumber).ToArray()
            };
        }

        private void LoadMusic(MallCheckpoint save)
        {
            if (save.Version<32 || !progression.BeatBoxOwned || save.Music is not { } music) return;
            if (music.Best is >=0 and <=3200) BestTips=music.Best;
            if (music.LastRush>=0 && music.LastRush<=Day) lastRush=music.LastRush;
            if (music.LastShow>=0 && music.LastShow<=Day && music.Shows>=0 && music.Shows<=GoldShows &&
                music.Shows<=music.LastShow)
            {
                ShowDays=music.Shows;
                lastShow=music.LastShow;
                if(GoldBox) GoldTrim();
            }
            if (float.IsFinite(music.Recharge)) nextSet=Time.time+Mathf.Clamp(music.Recharge,0,Recovery);
            if (!music.Playing || EquippedGadget!=PrototypeRecipe.BeatBox || !float.IsFinite(music.Elapsed) ||
                music.Elapsed<0 || music.Elapsed>(LastBeat+2)*BeatPeriod || music.Hits is <0 or >255 ||
                music.Attempts is <0 or >255 || (music.Hits & ~music.Attempts)!=0 ||
                music.Dancers==null || music.Dancers.Length>CrowdLimit) return;
            beatStart=Time.time-music.Elapsed;
            lastStep=Mathf.FloorToInt(BeatTime);
            int available=Mathf.Clamp(Mathf.FloorToInt(BeatTime+.5f)+1,0,BeatCount);
            if ((music.Attempts>>available)!=0) return;
            BeatPlaying=true;
            paidSet=music.Trading && Phase==DayPhase.Trading;
            BeatMask=music.Hits;
            AttemptMask=music.Attempts;
            contacts=Mathf.Clamp(music.Contacts,0,256);
            if (Phase!=DayPhase.Trading) return;
            foreach(var v in visitors)
            {
                if (v==null || !v.CanDance || System.Array.IndexOf(music.Dancers,v.VisitNumber)<0) continue;
                v.JoinSet();
                dancers.Add(v);
                if (dancers.Count==CrowdLimit) break;
            }
        }
    }
}

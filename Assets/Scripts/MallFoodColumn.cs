using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    // Reader traffic belongs to yesterday's issue. Today's invitation must not replace it.
    [System.Serializable]
    internal sealed class BiteColumn
    {
        public int Day, Stars, Favorites, Readers;
        public string Kitchen, Side, Featured;
        public Lunch Meal, Pairing;
        public bool Packed;
        public float NextReader;
    }

    public sealed partial class MallPrototype
    {
        internal const int ReviewSeconds=28;
        private BiteColumn paper=new();
        private MallTenant pressKitchen, sideKitchen;
        private MallCustomer critic;
        private float nextReader, bulletinEnds;
        private string headline;
        internal bool FacingCritic { get; private set; }
        internal bool ReviewingFood => critic!=null && paper.Day==Day && paper.Stars==0;
        internal bool Published => paper.Day==Day && paper.Stars>0;
        internal int Stars => paper.Stars;
        internal int ReadersLeft => paper.Readers;
        internal bool HasSide => ReviewingFood && paper.Packed;
        internal Lunch ReviewMeal => paper.Meal;
        internal Lunch Pairing => paper.Pairing;
        internal bool NewDelivery { get; private set; }
        internal bool ShowReview => Time.time<bulletinEnds;
        internal string ReviewHeadline => headline;
        internal int LunchDuration => paper.Favorites==LunchMenu.FullCard ? 90 : LunchMenu.Duration;
        internal bool Delivers(Lunch dish) => dish!=Lunch.None && (paper.Favorites & LunchMenu.Stamp(dish))!=0;
        internal int FeaturedCount
        {
            get
            {
                int n=0;
                for(int i=1;i<=LunchMenu.Count;i++) if(Delivers((Lunch)i)) n++;
                return n;
            }
        }
        internal string ReviewKitchen => paper.Kitchen;
        internal string KitchenName => ShopForReport(paper.Kitchen);
        internal string SideDish => paper.Pairing==Lunch.None ? "iced water" : LunchMenu.Dish(paper.Pairing).Name;
        internal int ReviewLeft => ReviewingFood && critic.AtLunch ?
            Mathf.Min(Mathf.CeilToInt(critic.TimeAtLunch),Mathf.Max(0,SecondsRemaining-7)) : 0;
        internal bool AtTable => ReviewingFood && critic.AtLunch;
        internal bool CanServeCritic => AtTable && !critic.Body.Down && HasSide;
        internal bool CollectSideHere => ReviewingFood && !HasSide && TargetStorefront!=null &&
            sideKitchen?.Shop==TargetStorefront && TargetStorefront.ServingLunch;
        internal string CriticPrompt => CanServeCritic ? SideDish+"   /   On the house" :
            HasSide ? "I'll try that at my table." : "Any chance of "+SideDish.ToLowerInvariant()+"?";
        internal Vector3 ReviewTarget => !HasSide ? sideKitchen.Shop.transform.TransformPoint(-3.92f,0,-1.42f) :
            critic.AtLunch ? critic.DiningSeat.Approach : critic.transform.position;
        internal string ReviewGoal => !HasSide ? sideKitchen.Shop.ShopName : "Kit Crumb";
        internal bool ReviewStoreOpen => pressKitchen!=null && leases.Contains(pressKitchen);
        internal string ReviewText => paper.Stars switch
        {
            1 => "Still waiting for my side. Send help.",
            2 => "The water was very wet. I'd order it again.",
            _ => paper.Meal switch
            {
                Lunch.Coffee => "I can hear the escalators thinking.",
                Lunch.Club => "A club worth joining. No paperwork.",
                Lunch.Gelato => "My last thought was delicious.",
                Lunch.Noodles => "I saw the sun. It was in the broth.",
                _ => "I ate the evidence. Send another slice."
            }
        };
        internal bool ReviewWindow => Phase==DayPhase.Trading && SecondsRemaining>=60 && !sentVisitorsHome;
        // An early reopening can leave yesterday's critic walking to the exit.
        internal bool KitHeadingOut => !ReviewingFood && !Published && visitors.Exists(v=>v!=null && v.Reviewer);
        internal bool CanInvite => ReviewWindow && !ReviewingFood && !Published && !KitHeadingOut &&
            visitors.Count<=dailyVisitorCapacity;
        internal int CourtCount => foodCourts.Count;

        internal void ListCourts(List<Vector2Int> list)
        {
            list.Clear();
            list.AddRange(foodCourts);
            list.Sort((a,b)=>string.CompareOrdinal(BlockId(a),BlockId(b)));
        }

        internal MallTenant CourtKitchen(Lunch meal,Vector2Int court)
        {
            MallTenant best=null;
            foreach (var t in leases)
            {
                if(!t.Bay.FoodOnly || LunchMenu.Special(t.Shop.Kind)!=meal ||
                    MapCellAt(t.Shop.CheckoutPosition)!=court) continue;
                if (best==null || t.Shop.ServingLunch &&
                    (!best.Shop.ServingLunch || t.Shop.WaitingCustomers<best.Shop.WaitingCustomers)) best=t;
            }
            return best;
        }

        private MallTenant PairKitchen(MallTenant restaurant)
        {
            var court=MapCellAt(restaurant.Shop.CheckoutPosition);
            int first=(Day+(int)LunchMenu.Special(restaurant.Shop.Kind))%LunchMenu.Count;
            for(int j=0;j<LunchMenu.Count;j++)
            {
                var meal=(Lunch)(1+(first+j)%LunchMenu.Count);
                if (LunchMenu.Special(restaurant.Shop.Kind)==meal) continue;
                var other=CourtKitchen(meal,court);
                if (other!=null && other.Shop.ServingLunch) return other;
            }
            return restaurant;
        }

        private void AnnounceReview(string text)
        {
            headline=text;
            bulletinEnds=Time.time+6.5f;
        }

        private void AssignSide(MallTenant side)
        {
            sideKitchen=side;
            paper.Side=side.TenantId;
            paper.Pairing=side==pressKitchen ? Lunch.None : LunchMenu.Special(side.Shop.Kind);
        }

        // Extra arrivals, using the same doors, shopping queue, price checks, tables and pooled visitors.
        private MallCustomer SendFoodGuest(MallTenant kitchen,bool reviewing)
        {
            var counter=kitchen.Shop.CheckoutPosition;
            var door=layout.VisitorEntry(counter);
            if (!NavMesh.SamplePosition(door.position,out var start,1.25f,NavMesh.AllAreas)) return null;
            var path=new NavMeshPath();
            if (!MallWalkRoute.HasPath(start.position,counter,path)) return null;
            var corners=path.corners;
            float distance=0;
            for(int i=1;i<corners.Length;i++) distance+=Vector3.Distance(corners[i-1],corners[i]);
            if (SecondsRemaining<distance/(reviewing ? 4.6f : 2.15f)+(reviewing ? 44 : 14)) return null;
            var guest=TakeVisitor(start.position,door.rotation);
            int index=customerIndex++;
            if (!guest.BeginVisit(this,new[]{kitchen.Shop},index,reviewing ? art.BannerPurple : art.Mustard,
                art.Skin[reviewing ? 1 : index%art.Skin.Length],null,appearance:reviewing ? 1 : index))
            {
                guest.Depart();
                visitorPool.Push(guest);
                return null;
            }
            guest.JoinFoodColumn(reviewing);
            visitors.Add(guest);
            CountArrival();
            return guest;
        }

        internal bool InviteCritic(MallTenant kitchen)
        {
            if (!TabletOpen || !CanInvite || kitchen==null || !leases.Contains(kitchen) || !kitchen.Bay.FoodOnly ||
                !kitchen.Shop.ServingLunch || LunchMenu.Special(kitchen.Shop.Kind)==Lunch.None) return false;
            var guest=SendFoodGuest(kitchen,true);
            if (guest==null) return false;
            critic=guest;
            pressKitchen=kitchen;
            paper.Day=Day;
            paper.Kitchen=kitchen.TenantId;
            paper.Meal=LunchMenu.Special(kitchen.Shop.Kind);
            paper.Stars=0;
            paper.Packed=false;
            AssignSide(PairKitchen(kitchen));
            bulletinEnds=0;
            CloseTablet();
            ShowPressMarker();
            OrbitSound(true,1.06f);
            return true;
        }

        private bool AtReviewer(Collider hit)
        {
            FacingCritic=ReviewingFood && !critic.Body.Down &&
                (hit==pressTarget || hit.GetComponentInParent<MallCustomer>()==critic);
            return FacingCritic;
        }

        private bool TakeSide()
        {
            if (IsPaused || !CollectSideHere) return false;
            paper.Packed=true;
            ShowSide();
            sideKitchen.Shop.PlayLunchChime();
            return true;
        }

        private bool ServeCritic()
        {
            if (IsPaused || !FacingCritic || !CanServeCritic) return false;
            PublishBite(paper.Pairing==Lunch.None ? 2 : 3);
            return true;
        }

        // Scoring requires a paid meal and a real table. No rating for a walkout.
        internal void FinishCriticMeal(MallCustomer diner)
        {
            if (ReviewingFood && diner==critic && diner.AtLunch) PublishBite(1);
        }

        private void PublishBite(int score)
        {
            if (!AtTable || Published) return;
            bool first=score==3 && !Delivers(paper.Meal);
            paper.Stars=score;
            if (first)
            {
                paper.Favorites|=LunchMenu.Stamp(paper.Meal);
                foreach(var t in leases)
                    if (t.Bay.FoodOnly && LunchMenu.Special(t.Shop.Kind)==paper.Meal) AddBiteAward(t.Shop);
            }
            critic.FinishReview();
            NewDelivery=first;
            AnnounceReview("The Daily Bite");
            EndReviewArt(score);
            FacingCritic=false;
            OrbitSound(true,1+.17f*score);
        }

        private void StopReview(string reason)
        {
            if (!ReviewingFood) return;
            var guest=critic;
            EndReviewArt(0);
            critic=null;
            paper.Day=0;
            paper.Packed=false;
            FacingCritic=false;
            AnnounceReview(reason);
            if (guest!=null && guest.isActiveAndEnabled && guest.Reviewer) guest.FinishVisit();
        }

        private void EndFoodLease(MallTenant tenant)
        {
            if (tenant.TenantId==paper.Featured) paper.Readers=0;
            if (!ReviewingFood) return;
            if (tenant==pressKitchen) StopReview("Kitchen closed");
            else if (tenant==sideKitchen && !HasSide) AssignSide(PairKitchen(pressKitchen));
        }

        private void NewFoodDay()
        {
            int count=paper.Day==Day-1 ? paper.Stars*2 : 0;
            paper=new BiteColumn { Favorites=paper.Favorites, Readers=count, Featured=paper.Kitchen };
            nextReader=Time.time+4;
            bulletinEnds=0;
            critic=null;
            EndReviewArt(0);
        }

        private void CloseFoodReview()
        {
            if (AtTable) PublishBite(1);
            else if (ReviewingFood) StopReview("Kit missed closing time");
            paper.Readers=0;
        }

        private void UpdateFoodReview()
        {
            UpdateReviewArt();
            if (paper.Readers>0 && Time.time>=nextReader && !sentVisitorsHome && visitors.Count<dailyVisitorCapacity)
            {
                nextReader=Time.time+4.2f;
                var vendor=leases.Find(t=>t.TenantId==paper.Featured);
                if (vendor==null || vendor.Shop.OnStrike || SecondsRemaining<=18) paper.Readers=0;
                else if (vendor.Shop.ServingLunch && SendFoodGuest(vendor,false)!=null) paper.Readers--;
            }
            if (!ReviewingFood) return;
            if (sentVisitorsHome || SecondsRemaining<=7) { CloseFoodReview(); return; }
            if (!critic.Reviewer || !critic.isActiveAndEnabled || (!critic.HasTray && !critic.IsVisiting(pressKitchen.Shop)))
                StopReview("No table review   ·   Try again");
        }

        private void SaveReview(MallCheckpoint save)
        {
            paper.NextReader=TimeLeft(nextReader);
            save.FoodReview=paper;
        }

        private void LoadReview(MallCheckpoint save)
        {
            if (save.Version<31 || save.FoodReview is not { } data) return;
            if (data.Favorites is >0 and <=LunchMenu.FullCard)
            {
                paper.Favorites=data.Favorites;
                foreach(var t in leases)
                    if (t.Bay.FoodOnly) AddBiteAward(t.Shop);
            }
            if (data.Readers is >0 and <=6 && !string.IsNullOrEmpty(data.Featured) && float.IsFinite(data.NextReader))
            {
                paper.Readers=data.Readers;
                paper.Featured=data.Featured;
                nextReader=Time.time+Mathf.Clamp(data.NextReader,0,5);
            }
            if (data.Day!=Day || data.Day<1 || data.Stars is <0 or >3 || (int)data.Meal is <1 or >5 ||
                (int)data.Pairing is <0 or >5 || string.IsNullOrEmpty(data.Kitchen)) return;
            paper.Day=data.Day;
            paper.Meal=data.Meal;
            paper.Stars=data.Stars;
            paper.Kitchen=data.Kitchen;
            paper.Side=data.Side;
            paper.Pairing=data.Pairing;
            paper.Packed=data.Packed;
            pressKitchen=leases.Find(t=>t.TenantId==data.Kitchen);
            sideKitchen=leases.Find(t=>t.TenantId==data.Side);
        }

        private void RestoreReader(MallCustomer diner,MallCheckpoint.Shopper visit)
        {
            if (visit.Reader)
            {
                diner.Body.Dress(visit.OutfitIndex, art.Mustard, art.Skin[visit.OutfitIndex%art.Skin.Length], true);
                diner.JoinFoodColumn(false);
            }
            else if (visit.Reviewer && paper.Day==Day && critic==null && pressKitchen!=null &&
                visit.RageHealth==0 && (visit.HasSeat || diner.IsVisiting(pressKitchen.Shop)))
            {
                critic=diner;
                diner.Body.Dress(1,art.BannerPurple,art.Skin[1],true);
                diner.JoinFoodColumn(true);
            }
        }

        private void CheckRestoredReview()
        {
            if (!ReviewingFood) return;
            if (Phase!=DayPhase.Trading || !pressKitchen.Bay.FoodOnly ||
                LunchMenu.Special(pressKitchen.Shop.Kind)!=paper.Meal)
            {
                StopReview("Visit postponed");
                return;
            }
            if (!HasSide && (sideKitchen==null || !sideKitchen.Bay.FoodOnly))
                AssignSide(PairKitchen(pressKitchen));
            ShowPressMarker();
            if (HasSide) ShowSide();
        }
    }
}

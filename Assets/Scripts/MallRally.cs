using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    [Serializable]
    internal sealed class RallyCard
    {
        // Zero means waiting at the door. Positive numbers are visit IDs + 1. Departed cards stay in the results.
        public int Visitor, Ink;
        public bool Cheered;
        [NonSerialized] internal MallCustomer Guest;
        [NonSerialized] internal float LastStamp, WaveUntil;
        internal bool Full => Ink==7;
        internal bool InMall => Guest!=null && Guest.Card==this && Guest.isActiveAndEnabled;
    }

    [Serializable]
    internal sealed class RallyBook
    {
        public int[] Album;
        public string[] Stops;
        public RallyCard[] Cards;
        public float Next;
        public int Rate;
        public bool Royal;
    }

    public sealed partial class MallPrototype
    {
        private readonly HashSet<ShopKind> stamps=new();
        private readonly List<MallTenant> rallyStops=new(3);
        private static readonly string[] clubNames={"Penny Pinch","Max Points","Al B. Back","Mona Lot","Bill Fold"};
        private float nextClubGuest, rallyMessageUntil;
        private string rallyMessage;
        private MallCustomer targetClub;
        private int rallyRate;
        internal static readonly ShopKind[] ClubBrands=Enum.GetValues(typeof(ShopKind)).Cast<ShopKind>()
            .Where(k=>!ShopSlot.NeedsKiosk(k) && !ShopSlot.NeedsKitchen(k))
            .OrderBy(k=>MallProgression.LeaseRequirement(k).Tier).ThenBy(k=>k).ToArray();
        private bool royalClub;
        // Keep the original finish line when new stores join the catalogue.
        internal const int RoyalGoal=29;
        internal bool ClubComplete => stamps.Count>=RoyalGoal;
        internal int CheerBonus => (RallyBooked ? royalClub : ClubComplete) ? 600 : 200;
        internal IReadOnlyList<MallTenant> RallyStops => rallyStops;
        internal RallyCard[] Club {get; private set;}=Array.Empty<RallyCard>();
        internal int ClubStamps => stamps.Count;
        internal bool Stamped(ShopKind kind) => stamps.Contains(kind);
        internal bool RallyBooked => Club.Length>0;
        internal bool RallyRunning
        {
            get
            {
                if (Phase==DayPhase.Trading && !sentVisitorsHome)
                    foreach (var c in Club)
                        if (!c.Full && (c.Visitor==0 || c.InMall && c.Guest.Shop!=null)) return true;
                return false;
            }
        }
        internal int ClubSize => ClubStamps>=12 ? 5 : ClubStamps>=6 ? 4 : 3;
        internal int ClubRate => ClubStamps>=18 ? 1200 : 600;
        internal int RallyRate => RallyBooked ? rallyRate : ClubRate;
        internal int RallyPaid => Club.Sum(c=>c.Full ? Fee(c) : 0);
        internal int Finishers => Club.Count(c=>c.Full);
        internal string RallyMessage => Time.time<rallyMessageUntil ? rallyMessage : null;
        internal bool CanCheer => targetClub!=null && targetClub.CanCheer;
        internal string CheerName => ClubName(targetClub.Card);
        internal string ClubName(RallyCard card)
        {
            int n=Array.IndexOf(Club,card);
            return n<0 ? "Club guest" : clubNames[n];
        }
        internal int Fee(RallyCard card) => RallyRate+(card.Cheered ? CheerBonus : 0);

        private void BeginRallyDay()
        {
            Club=Array.Empty<RallyCard>();
            rallyStops.Clear();
            rallyMessageUntil=0;
            if (tracking==MapDestination.Rally) tracking=MapDestination.None;
        }

        // A stand gets foot traffic by design. Rally contracts are for full stores.
        private static bool ClubStore(MallTenant t) => t!=null && t.Shop!=null && t.Bay!=null &&
            !t.Bay.KioskOnly && !t.Bay.FoodOnly && !t.Shop.OnStrike && !t.Shop.CheckoutInterrupted &&
            !t.Shop.CashierDown && t.Shop.isActiveAndEnabled;
        internal List<MallTenant> RallyChoices() => leases.Where(ClubStore)
            .OrderBy(t=>Stamped(t.Shop.Kind)).ThenBy(t=>t.Shop.ShopName).ThenBy(t=>t.TenantId).ToList();
        internal string RallyBlock(MallTenant t) => t.Bay==null ? "Closed" : BlockId(MapCellAt(t.Bay.ShopOrigin.position));

        internal void PlanRally(bool replace=false)
        {
            if (RallyBooked) return;
            if (replace) rallyStops.Clear();
            rallyStops.RemoveAll(t=>!ClubStore(t));
            // Prefer new stamps, then nearby checkouts. The manager can override every stop.
            while (rallyStops.Count<3)
            {
                MallTenant best=null;
                float cost=float.PositiveInfinity;
                foreach (var t in leases)
                {
                    if (!ClubStore(t) || rallyStops.Exists(r=>r.Template.Kind==t.Shop.Kind)) continue;
                    Vector3 target=t.Shop.CheckoutPosition;
                    var from=rallyStops.Count==0 ? layout.VisitorEntry(target).position :
                        rallyStops[rallyStops.Count-1].Shop.CheckoutPosition;
                    float score=Vector3.Distance(from,target)+(Stamped(t.Shop.Kind) ? 10000f : 0);
                    if (score>=cost) continue;
                    best=t;
                    cost=score;
                }
                if (best==null) break;
                rallyStops.Add(best);
            }
        }

        internal bool ChangeStop(int slot,MallTenant store)
        {
            if (RallyBooked || !ClubStore(store) || slot<0 || slot>=rallyStops.Count) return false;
            int clash=rallyStops.FindIndex(t=>t.Template.Kind==store.Template.Kind);
            if (clash>=0 && clash!=slot)
            {
                if (rallyStops[clash]!=store) return false;
                rallyStops[clash]=rallyStops[slot];
            }
            rallyStops[slot]=store;
            return true;
        }

        internal int RallyTime()
        {
            if (rallyStops.Count!=3 || !rallyStops.TrueForAll(ClubStore)) return -1;
            Vector3 from=layout.VisitorEntry(rallyStops[0].Shop.CheckoutPosition).position;
            float length=0;
            var path=new NavMeshPath();
            foreach (var store in rallyStops)
            {
                var to=store.Shop.CheckoutPosition;
                if (!MallWalkRoute.HasPath(from,to,path)) return -1;
                var points=path.corners;
                for (int i=1;i<points.Length;i++) length+=Vector3.Distance(points[i-1],points[i]);
                from=to;
            }
            // Include the seven-second exit call, staggered starts, browsing and register time.
            return Mathf.CeilToInt(39+length/3.55f+3.5f*(ClubSize-1));
        }

        internal bool LaunchRally()
        {
            if (RallyBooked || Phase!=DayPhase.Trading || sentVisitorsHome) return false;
            int seconds=RallyTime();
            if (seconds<0 || SecondsRemaining<seconds) return false;
            Club=Enumerable.Range(0,ClubSize).Select(_=>new RallyCard()).ToArray();
            rallyRate=ClubRate;
            royalClub=ClubComplete;
            plannedArrivalsToday+=Club.Length;
            nextClubGuest=Time.time;
            ClubMessage("Click a gold hat to cheer!");
            return true;
        }

        private void ClubMessage(string message)
        {
            rallyMessage=message;
            rallyMessageUntil=Time.time+4.5f;
        }

        private void UpdateRally()
        {
            if (!RallyBooked) return;
            if (tracking==MapDestination.Rally && !RallyRunning)
                tracking=MapDestination.None;
            if (Time.time<nextClubGuest) return;
            RallyCard card=null;
            foreach (var candidate in Club)
                if (candidate.Visitor==0) { card=candidate; break; }
            if (card==null) return;
            if (Phase!=DayPhase.Trading || sentVisitorsHome || SecondsRemaining<18 ||
                rallyStops.Exists(t=>t.Shop==null))
            {
                foreach (var waiting in Club)
                    if (waiting.Visitor==0) { waiting.Visitor=-1; plannedArrivalsToday--; }
                return;
            }
            nextClubGuest=Time.time+.7f;
            if (visitors.Count>=dailyVisitorCapacity+Club.Length || !rallyStops.TrueForAll(ClubStore)) return;
            var entry=layout.VisitorEntry(rallyStops[0].Shop.CheckoutPosition);
            int rank=Array.IndexOf(Club,card);
            if (!NavMesh.SamplePosition(entry.position+entry.right*((rank%3-1)*.65f),out var floor,1.4f,NavMesh.AllAreas)) return;
            var guest=TakeVisitor(floor.position,entry.rotation);
            int number=customerIndex++;
            if (!guest.BeginVisit(this,rallyStops.Select(t=>t.Shop).ToArray(),number,art.Teal,
                art.Skin[(number+number/7)%art.Skin.Length],null,appearance:number+number/3+number/9))
            {
                guest.Depart();
                visitorPool.Push(guest);
                return;
            }
            card.Visitor=number+1;
            guest.JoinClub(card);
            visitors.Add(guest);
            CountArrival();
            nextClubGuest=Time.time+3.5f;
        }

        private void DressClub(MallCustomer guest)
        {
            int id=guest.VisitNumber;
            guest.Body.Dress(id+id/3+id/9,art.Teal,art.Skin[(id+id/7)%art.Skin.Length],true);
        }

        internal void StampPurchase(MallCustomer guest,MallShop shop)
        {
            var card=guest.Card;
            if (card==null || card.Full || !card.InMall || !Array.Exists(Club,c=>c==card)) return;
            int index=rallyStops.IndexOf(shop.Owner);
            if (index<0 || (card.Ink & (1<<index))!=0) return;
            card.Ink|=1<<index;
            card.LastStamp=Time.time;
            card.WaveUntil=Time.time+.7f;
            if (!card.Full) return;
            int size=ClubSize;
            int rate=ClubRate;
            bool complete=ClubComplete;
            foreach (var stop in rallyStops) stamps.Add(stop.Template.Kind);
            CashCents+=Fee(card);
            RefreshLedger();
            ClubMessage(!complete && ClubComplete ? "Royal club unlocked!" :
                size!=ClubSize ? $"Next rally   ·   {ClubSize} guests!" : rate!=ClubRate ? "Double sponsor pay unlocked!" :
                Finishers==Club.Length ? $"Clean sweep!   +{Money(RallyPaid)} total" :
                $"{ClubName(card)}   +{Money(Fee(card))}");
        }

        private bool TargetClubMember(Collider hit)
        {
            if (!RallyBooked || Phase!=DayPhase.Trading) return false;
            var guest=hit.GetComponentInParent<MallCustomer>();
            if (guest==null || !guest.CanCheer) return false;
            targetClub=guest;
            return true;
        }

        private bool Cheer()
        {
            if (!CanCheer) return false;
            targetClub.Cheer();
            ClubMessage(Array.IndexOf(Club,targetClub.Card) switch
            {
                0=>"I trained for this at a buffet!",
                1=>"My coupons have coupons!",
                2=>"I’ll be back. With a trolley.",
                3=>"Finally, a sport with receipts!",
                _=>"Please tell my wallet I love it."
            });
            return true;
        }

        private bool RallyPoint(out Vector3 position,out string label)
        {
            foreach (var card in Club)
                if (card.InMall && !card.Full && !card.Cheered && card.Guest.CanCheer)
                {
                    position=card.Guest.transform.position;
                    label="Cheer   ·   "+ClubName(card);
                    return true;
                }
            foreach (var card in Club)
                if (card.InMall && !card.Full && card.Guest.Shop!=null)
                {
                    position=card.Guest.transform.position;
                    label="Rally   ·   "+ClubName(card);
                    return true;
                }
            label="Rally   ·   First stop";
            position=Vector3.zero;
            if (!RallyRunning || !Club.Any(c=>c.Visitor==0) || !ClubStore(rallyStops[0])) return false;
            position=rallyStops[0].Shop.CheckoutPosition;
            return true;
        }

        private Transform clubHat, royalHat;
        internal Transform ClubHat(Transform parent)
        {
            ref Transform style=ref (royalClub ? ref royalHat : ref clubHat);
            if (style==null)
            {
                style=MallArt.Group(transform,"Stamp club visor",Vector3.zero);
                MallArt.Shape(PrimitiveType.Cylinder,style,"Crown",Vector3.zero,new(.429f,.083f,.411f),art.BannerGold);
                MallArt.Shape(PrimitiveType.Cylinder,style,"Band",new(0,-.05f,0),new(.443f,.029f,.423f),art.Navy);
                MallArt.Shape(PrimitiveType.Cylinder,style,"Peak",new(0,-.069f,.135f),new(.445f,.013f,.333f),art.BannerGold);
                MallArt.Shape(PrimitiveType.Sphere,style,"Button",new(0,.087f,0),new(.075f,.05f,.075f),art.Navy);
                for (int i=-1;i<=1;i++)
                    MallArt.Shape(PrimitiveType.Sphere,style,"Pin",new(.061f*i,-.047f,.213f-.009f*i*i),
                        new(.033f,.033f,.021f),art.Mint);
                if (royalClub)
                {
                    MallArt.Shape(PrimitiveType.Cylinder,style,"Crown",new(0,.114f,0),new(.328f,.044f,.328f),art.BannerGold);
                    for (int i=0;i<8;i++)
                    {
                        var pin=MallArt.Group(style,"Point",Vector3.zero,i*45f);
                        MallArt.Block(pin,"Crown point",new(0,.166f,.148f),new(.087f,.087f,.025f),art.BannerGold)
                            .transform.localRotation=Quaternion.Euler(0,0,45);
                        MallArt.Shape(PrimitiveType.Sphere,pin,"Jewel",new(0,.128f,.169f),new(.041f,.041f,.027f),
                            i%2==0 ? art.BannerIce : art.Coral);
                    }
                }
                art.BatchFixtures(style);
                style.gameObject.layer=2;
                var hit=style.gameObject.AddComponent<CapsuleCollider>();
                hit.center=new(0,-.53f,0);
                hit.height=1.41f;
                hit.radius=.295f;
                hit.isTrigger=true;
                style.gameObject.SetActive(false);
            }
            var hat=Instantiate(style,parent,false);
            hat.localPosition=new(0,.49f,0);
            hat.gameObject.SetActive(true);
            return hat;
        }

        private void SaveRally(MallCheckpoint save)
        {
            save.Rally=new RallyBook
            {
                Album=stamps.Select(kind=>(int)kind).OrderBy(id=>id).ToArray(),
                Cards=Club, Stops=rallyStops.Select(t=>t.TenantId).ToArray(),
                Rate=RallyRate, Royal=royalClub, Next=TimeLeft(nextClubGuest)
            };
        }

        private void LoadRally(MallCheckpoint save)
        {
            if (save.Version<34 || save.Rally is not { } book) return;
            foreach (int id in book.Album ?? Array.Empty<int>())
                if (Array.IndexOf(ClubBrands,(ShopKind)id)>=0) stamps.Add((ShopKind)id);
            if (book.Stops==null || book.Stops.Length!=3) return;
            if (book.Stops.Any(string.IsNullOrEmpty)) return;
            var stops=book.Stops.Select(id=>tenants.Find(t=>t.TenantId==id)).ToArray();
            if (stops.Any(t=>t==null) || stops.Select(t=>t.Template.Kind).Distinct().Count()!=3) return;
            rallyStops.AddRange(stops);
            if (book.Cards==null || book.Cards.Length is <3 or >5 || book.Rate is not (600 or 1200) ||
                book.Cards.Any(c=>c==null || c.Ink is <0 or >7 || c.Visitor==0 && c.Ink!=0)) return;
            if (book.Cards.Length>ClubSize || book.Rate>ClubRate ||
                book.Cards.Where(c=>c.Visitor>0).GroupBy(c=>c.Visitor).Any(g=>g.Count()>1)) return;
            Club=book.Cards;
            rallyRate=book.Rate;
            royalClub=book.Royal && ClubComplete;
            nextClubGuest=Time.time+(book.Next is >=0 and <=3.5f ? book.Next : 0);
            foreach (var card in Club)
            {
                if (card.Visitor<=0 || card.Full) continue;
                var guest=visitors.Find(v=>v.VisitNumber==card.Visitor-1);
                if (guest==null || guest.Card!=null || guest.Reviewer || guest.Reader || guest.WearingToy)
                    card.Visitor=-1;
                else { DressClub(guest); guest.JoinClub(card); }
            }
        }
    }
}

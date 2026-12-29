using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static Westline.MallArt;

namespace Westline
{
    [System.Serializable]
    internal sealed class PostRun
    {
        internal const int StampGoal=5;
        public int Day, Done, Metres;
        public string[] Tenants, Bays;
        public bool Platform;
        public float Remaining;
        internal int Count => Tenants.Length;
        internal int Fee => 100*(Count*7 + Mathf.Min(18,Metres/35) + (Platform ? 5 : 0));
        internal int Bonus => 500*Count;
        internal int Deadline => 5+Count*3+Mathf.CeilToInt(Metres/(Platform ? 9f : 7.4f));
        internal int Minimum => 3+Count*2+Mathf.CeilToInt(Metres/16f);
        internal string Service => Count==1 ? "Local" : Count==2 ? "Express" : "Freight";
        internal static string Cargo(int day,int stop,int count) => ((day+stop*5+count)%10) switch
        {
            0=>"Emergency confetti", 1=>"One left shoe", 2=>"Pre-owned air",
            3=>"Decaf espresso", 4=>"Do not shake", 5=>"Definitely socks",
            6=>"Backup moustache", 7=>"Self-sealing tape", 8=>"Tiny grand piano", _=>"One nervous egg"
        };
    }

    public sealed partial class MallPrototype
    {
        internal MallTenant PostOffice => leases.Find(t=>t.Shop.Kind==ShopKind.Courier);
        internal ParcelDesk TargetPost { get; private set; }
        internal PostRun Delivery { get; private set; }
        internal int DeliveredDay { get; private set; }
        internal bool Delivered => DeliveredDay==Day && Day>0;
        internal bool DeliveryRequested { get; private set; }
        internal Vector3 DropPoint { get; private set; }
        internal MallTenant Recipient => stopsForPost[Delivery.Done];
        internal int TipSeconds => Delivery==null ? 0 : Mathf.Min(SecondsRemaining,Mathf.CeilToInt(Delivery.Remaining));
        internal string Destination => Recipient.Shop.ShopName;
        internal string PostNotice => postMessageUntil>Time.time ? postMessage : null;
        private float postMessageUntil;
        private string postMessage;
        private readonly MallTenant[] stopsForPost=new MallTenant[3];
        private readonly PostRun[] postOffers=new PostRun[3];
        private int postSession=-1;
        private Vector3 lastCourierPosition;
        private ParcelDesk pickUp;
        internal bool AtPlatform { get; private set; }
        internal PostRun OfferFor(int index) => postOffers[index];

        private ParcelDesk NearestPlatform()
        {
            ParcelDesk best=null;
            float distance=float.PositiveInfinity;
            foreach (var lobby in transitLobbies.Values)
            {
                float d=(lobby.Post.Approach-PlayerPosition).sqrMagnitude;
                if (d>=distance) continue;
                best=lobby.Post;
                distance=d;
            }
            return best;
        }

        // The terminal is part of a shop instance. It can change when the lease moves.
        private ParcelDesk storeScanner;
        private void RefreshPostCounter()
        {
            storeScanner=PostOffice?.Shop.GetComponentInChildren<ParcelDesk>(true);
        }

        internal bool PostCounterAt(Vector2Int cell,out Vector3 point)
        {
            point=default;
            if (transitLobbies.TryGetValue(cell,out var station)) point=station.Post.transform.position;
            else if (storeScanner!=null && storeScanner.gameObject.activeInHierarchy && MapCellAt(storeScanner.transform.position)==cell)
                point=storeScanner.transform.position;
            else return false;
            return true;
        }
        private bool FindDesk(bool platform,out Vector3 point)
        {
            var desk=platform ? NearestPlatform() : storeScanner;
            point=desk==null ? default : desk.Approach;
            return desk!=null;
        }

        internal void PreparePost()
        {
            if (postSession==TabletSession) return;
            postSession=TabletSession;
            System.Array.Clear(postOffers,0,postOffers.Length);
            var platform=NearestPlatform();
            bool Here(ParcelDesk desk) => desk!=null && (desk.Approach-PlayerPosition).sqrMagnitude<14.44f;
            AtPlatform=Here(platform);
            var store=storeScanner;
            pickUp=AtPlatform ? platform : Here(store) ? store : null;
            if (Delivery!=null || PostStatus!=null) return;
            // Plan only when the player opens the page at a dispatch desk.
            var path=new NavMeshPath();
            var bridge=new List<Vector3>();
            var candidates=new List<MallTenant>();
            foreach (var t in leases)
                if (t.Shop.Kind!=ShopKind.Courier && !t.Shop.OnStrike && t.Bay.Frontage!=null &&
                    !t.Bay.KioskOnly && !t.Bay.FoodOnly) candidates.Add(t);
            var from=PlayerPosition;
            var kinds=new HashSet<ShopKind>();
            var ids=new List<string>();
            var bays=new List<string>();
            float total=0;
            for (int leg=0;leg<(AtPlatform ? 3 : 2) && candidates.Count>0;leg++)
            {
                float Approx(MallTenant t)=>(t.Bay.Frontage.position-from).sqrMagnitude;
                // One nearby handoff first. Vary the subsequent stops with the day.
                candidates.Sort((a,b)=>Approx(a).CompareTo(Approx(b)));
                int start=leg==0 ? 0 : (int)(((long)Day*7+leg*11)%candidates.Count);
                bool found=false;
                // Prefer different names so two branches of one brand aren't confused.
                for(int j=0;j<candidates.Count*2;j++)
                {
                    var tenant=candidates[(j+start)%candidates.Count];
                    if (kinds.Contains(tenant.Shop.Kind)!=(j>=candidates.Count)) continue;
                    if(!DropFloor(tenant,out var at)) continue;
                    IReadOnlyList<Vector3> points;
                    if(MallWalkRoute.HasPath(from,at,path)) points=path.corners;
                    else if(layout.TryBuildSectionRoute(from,at,out _,bridge)) points=bridge;
                    else continue;
                    float length=0;
                    for(int k=1;k<points.Count;k++) length+=Vector3.Distance(points[k-1],points[k]);
                    if(length<4) continue;
                    total+=length;
                    from=at;
                    kinds.Add(tenant.Shop.Kind);
                    ids.Add(tenant.TenantId);
                    bays.Add(tenant.Bay.Address);
                    postOffers[leg]=new PostRun {Day=Day, Platform=AtPlatform, Metres=Mathf.CeilToInt(total),
                        Tenants=ids.ToArray(), Bays=bays.ToArray()};
                    candidates.Remove(tenant);
                    found=true;
                    break;
                }
                if (!found) break;
            }
        }

        internal string PostStatus => Delivered ? "Today's mail is out" :
            Phase!=DayPhase.Trading ? "Pick up during trading" :
            PostOffice==null ? "Open Zip Post first" :
            PostOffice.Shop.OnStrike ? "Zip Post is on strike" :
            pickUp==null ? "Visit a pickup counter" :
            AtPlatform && !TransitAllowed ? "Platform closed. Try Zip Post." : null;

        private static bool DropFloor(MallTenant t,out Vector3 point)
        {
            point=default;
            if (t?.Bay==null || t.Bay.Frontage==null) return false;
            var door=t.Bay.Frontage;
            var at=door.position-door.forward*1.48f;
            if (!NavMesh.SamplePosition(at,out var hit,1.35f,NavMesh.AllAreas)) return false;
            point=hit.position;
            return true;
        }

        internal string AddressName(PostRun route,int index)
        {
            var t=leases.Find(v=>v.TenantId==route.Tenants[index]);
            return t==null ? "Closed" : t.Shop.ShopName+"   ·   "+BlockId(MapCellAt(t.Bay.ShopOrigin.position));
        }

        internal bool TakePost(int index)
        {
            if (!TabletOpen || postSession!=TabletSession || Delivery!=null || PostStatus!=null ||
                (uint)index>=3 || postOffers[index] is not { } offer ||
                (pickUp.Approach-PlayerPosition).sqrMagnitude>=14.44f || SecondsRemaining<offer.Minimum) return false;
            offer.Remaining=Mathf.Min(SecondsRemaining,offer.Deadline);
            if (!StartPost(offer)) return false;
            postMessageUntil=0;
            CloseTablet();
            OrbitSound(true,1.18f);
            return true;
        }

        private bool StartPost(PostRun run)
        {
            if (run==null || Phase!=DayPhase.Trading || run.Day!=Day || Delivered || PostOffice==null ||
                run.Tenants==null || run.Bays==null || run.Count is <1 or >3 || run.Count!=run.Bays.Length ||
                run.Count==3 && !run.Platform || run.Done<0 || run.Done>=run.Count ||
                run.Metres is <1 or >100000 || !float.IsFinite(run.Remaining) ||
                run.Remaining<0 || run.Remaining>run.Deadline) return false;
            for(int i=run.Done;i<run.Count;i++)
            {
                var tenant=leases.Find(t=>t.TenantId==run.Tenants[i]);
                if (tenant==null || tenant.Shop.Kind==ShopKind.Courier || tenant.Bay.Address!=run.Bays[i]) return false;
                stopsForPost[i]=tenant;
            }
            Delivery=run;
            if (ShowStop()) return true;
            Delivery=null;
            return false;
        }

        private bool ShowStop()
        {
            if(!DropFloor(Recipient,out var at)) return false;
            DropPoint=at;
            lastCourierPosition=PlayerPosition;
            ShowParcel();
            return true;
        }

        private void EndPost(string message)
        {
            Delivery=null;
            if (parcel!=null) parcel.gameObject.SetActive(false);
            if (dropRing!=null) dropRing.gameObject.SetActive(false);
            postMessage=message;
            postMessageUntil=Time.time+4.7f;
        }

        internal void ReturnPost()
        {
            if (Delivery==null) return;
            EndPost("Parcels returned   ·   Try again today");
            CloseTablet();
        }

        // The directory can end a lease during OnGUI, before the next simulation tick.
        private void CancelPostForClosedShop(MallTenant tenant)
        {
            if (Delivery is not { } run) return;
            if (PostOffice==null) { EndPost("Zip Post closed   ·   Mail returned"); return; }
            for (int i=run.Done;i<run.Count;i++)
                if (stopsForPost[i]==tenant)
                {
                    EndPost("Shop unavailable   ·   Pick a new run");
                    return;
                }
        }

        private void UpdatePost()
        {
            AnimateStamp();
            AnimateHandoff();
            if (Delivery==null) return;
            var run=Delivery;
            if (Phase!=DayPhase.Trading || Time.time>=phaseEndsAt)
            {
                EndPost("Closing time   ·   Mail returned");
                return;
            }
            if (PostOffice==null) { EndPost("Zip Post closed   ·   Mail returned"); return; }
            for (int i=run.Done;i<run.Count;i++)
            {
                var stop=stopsForPost[i];
                if (stop==null || stop.Shop==null || stop.Bay==null || stop.Bay.Address!=run.Bays[i] || stop.Shop.OnStrike)
                {
                    EndPost("Shop unavailable   ·   Pick a new run");
                    return;
                }
            }
            run.Remaining=Mathf.Max(0,run.Remaining-Time.deltaTime);
            AnimateParcel();
            // Count a ring crossed between frames on the scooter, but never along a teleport.
            Vector3 location=PlayerPosition, step=location-lastCourierPosition;
            var nearest=location;
            if (step.sqrMagnitude is >.000001f and <64f)
                nearest=lastCourierPosition+step*Mathf.Clamp01(Vector3.Dot(DropPoint-lastCourierPosition,step)/step.sqrMagnitude);
            lastCourierPosition=location;
            var gap=nearest-DropPoint;
            if (Mathf.Abs(gap.y)>2.25f || gap.x*gap.x+gap.z*gap.z>4f) return;
            HandOff();
            run.Done++;
            OrbitSound(true,1.1f+.19f*run.Done);
            if (run.Done<run.Count)
            {
                if (!ShowStop()) EndPost("Route changed   ·   Pick a new run");
                return;
            }
            int pay=run.Fee+(run.Remaining>0 ? run.Bonus : 0);
            CashCents+=pay;
            DeliveredDay=Day;
            bool owned=progression.HasPrototype(PrototypeRecipe.ReturnStamp);
            progression.Deliveries+=run.Count;
            string extra=!owned && progression.HasPrototype(PrototypeRecipe.ReturnStamp) ? "Return stamp unlocked" :
                run.Remaining>0 ? "Express tip included" : "Signed and sealed";
            EndPost($"+{Money(pay)}   ·   {extra}");
            RefreshLedger();
        }

        private void SavePost(MallCheckpoint save)
        {
            save.DeliveredDay=DeliveredDay;
            save.Delivery=Delivery;
            save.ReturnPlaced=ReturnPlaced;
            save.ReturnPoint=returnPoint;
            save.ReturnYaw=returnYaw;
            save.ReturnPitch=returnPitch;
            save.ReturnCooldown=TimeLeft(stampReady);
        }

        private void LoadPost(MallCheckpoint save)
        {
            if(save.Version<29) return;
            DeliveredDay=save.DeliveredDay==Day ? Day : 0;
            // Unity writes an empty inline object for a null run.
            if (!Delivered && save.Delivery is { Day: >0 } && !StartPost(save.Delivery))
                EndPost("Route changed   ·   Mail returned");
            RestoreStamp(save);
        }
    }
}

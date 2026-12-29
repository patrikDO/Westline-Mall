using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int ToyGoal = 3;
        internal const int ToyGuests = 6;
        internal const int ToyCutoff = 65;
        private const int RepeatPrize = 1800;
        private int ownedCharms;
        private int fansDue;
        private float nextFan, toyNoticeUntil;
        private string toyNotice;
        private MallCustomer targetFan;
        internal bool CanSignFan => targetFan != null && targetFan.CanSign;

        private bool TargetCollector(Collider collider)
        {
            if (FeaturedToy == PocketPal.None || Phase != DayPhase.Trading) return false;
            var fan = collider.GetComponentInParent<MallCustomer>();
            if (fan == null || !fan.CanSign) return false;
            targetFan = fan;
            return true;
        }
        private readonly Transform[] fanHats = new Transform[PocketFigures.Count+1];
        internal PocketPal WornCharm { get; private set; }
        internal PocketPal FeaturedToy { get; private set; }
        internal int FanSales { get; private set; }
        internal MallTenant ToyOwner => leases.Find(t => t.Shop.Kind == ShopKind.Collectibles);
        internal string ToyRecruitStatus()
        {
            var shop = System.Array.Find(founderTenants,t => t.Template.Kind == ShopKind.Collectibles);
            if (!progression.CanLease(ShopKind.Collectibles) || FindOffer(ShopKind.Collectibles) != null ||
                !VacantBayTypes().Retail || AdvertisedShare > shop.MaxShare)
                return CatalogueStatus(shop);
            if (RecruitmentPaused) return "Resume offers at the office computer.";
            if (!progression.AnalystHired) return "Wait for an offer or hire the market analyst.";
            if (System.Array.IndexOf(offers,null) < 0) return "Make room for an offer in the office.";
            return RecruitmentFocus == ShopKind.Collectibles ? "Watch for an offer in the office." :
                "Recruit for a regular shop bay.";
        }
        internal bool OwnCharm(PocketPal pal) => pal > PocketPal.None && (int)pal <= PocketFigures.Count &&
            (ownedCharms & (1 << ((int)pal - 1))) != 0;
        internal bool CanHostRush => Phase == DayPhase.Trading && SecondsRemaining >= ToyCutoff &&
            FeaturedToy == PocketPal.None && progression.Tier >= 4 && ToyOwner is { } host &&
            !host.Shop.OnStrike && host.AtDestination;

        internal bool ToyFansActive
        {
            get
            {
                if (FeaturedToy == PocketPal.None || Phase != DayPhase.Trading || FanSales >= ToyGoal) return false;
                if (fansDue > 0) return true;
                foreach (var visitor in visitors)
                    if (visitor != null && visitor.ShoppingForToy) return true;
                return false;
            }
        }

        internal string ToyNotice => Time.time < toyNoticeUntil ? toyNotice : ToyFansActive ?
            $"{FeaturedToy}   ·   {FanSales} / {ToyGoal} fan sales" : null;

        internal void WearCharm(PocketPal pal)
        {
            if (pal != PocketPal.None && !OwnCharm(pal) || WornCharm == pal) return;
            WornCharm = pal;
            SavePlanningCheckpoint();
        }

        private void ResetToyRush()
        {
            FeaturedToy = PocketPal.None;
            fansDue = FanSales = 0;
            toyNoticeUntil = 0;
        }

        internal bool StartToyRush(PocketPal pal)
        {
            if (!CanHostRush || pal <= PocketPal.None || (int)pal > PocketFigures.Count) return false;
            FeaturedToy = pal;
            fansDue = ToyGuests;
            nextFan = Time.time;
            plannedArrivalsToday += ToyGuests;
            return true;
        }

        private void CancelFanArrivals()
        {
            plannedArrivalsToday -= fansDue;
            fansDue = 0;
        }

        private void UpdateToyRush()
        {
            if (fansDue <= 0 || Time.time < nextFan) return;
            nextFan = Time.time + .84f;
            var owner = ToyOwner;
            if (owner == null || SecondsRemaining < 15f)
            {
                CancelFanArrivals();
                return;
            }
            if (owner.Shop.OnStrike || visitors.Count >= dailyVisitorCapacity + ToyGuests) return;
            var entry = layout.VisitorEntry(owner.Shop.CheckoutPosition);
            int ticket = ToyGuests - fansDue + 1;
            Vector3 position = entry.position + entry.right * ((ticket % 3 - 1) * .75f);
            if (!NavMesh.SamplePosition(position, out var start, 1.2f, NavMesh.AllAreas)) return;
            var guest = TakeVisitor(start.position,entry.rotation);
            int index = customerIndex++;
            if (!guest.BeginVisit(this, new[] { owner.Shop }, index, PocketFigures.PaintFor(art,FeaturedToy),
                art.Skin[index % art.Skin.Length], null, fanTicket: ticket))
            {
                guest.Depart();
                visitorPool.Push(guest);
                return;
            }
            visitors.Add(guest);
            fansDue--;
            CountArrival();
        }

        internal Transform FanHat(Transform parent)
        {
            var hatTemplate = fanHats[(int)FeaturedToy];
            if (hatTemplate == null)
            {
                hatTemplate = fanHats[(int)FeaturedToy] = MallArt.Group(transform, "Collector cap", Vector3.zero);
                MallArt.Shape(PrimitiveType.Cylinder,hatTemplate,"Brim",Vector3.zero,new(.46f,.031f,.46f),art.Navy);
                MallArt.Shape(PrimitiveType.Cylinder,hatTemplate,"Trim",new(0,.041f,0),new(.384f,.019f,.384f),art.Mint);
                var figure = PocketFigures.Build(hatTemplate,art,FeaturedToy,new(0,.05f,0),.38f);
                figure.localRotation = Quaternion.Euler(0,180,0);
                art.BatchFixtures(hatTemplate);
                var autograph = MallArt.Group(hatTemplate, "Gold edition", Vector3.zero);
                MallArt.Shape(PrimitiveType.Cylinder,autograph,"Gold band",new(0,.035f,0),new(.493f,.052f,.493f),art.Mustard);
                for (int i=0; i<3; i++)
                {
                    var star = MallArt.Block(autograph,"Sparkle",new((i-1)*.19f,.47f-.089f*Mathf.Abs(i-1),0),
                        new(.078f,.078f,.078f),art.Mustard);
                    star.transform.localRotation = Quaternion.Euler(0,20,45);
                }
                autograph.gameObject.SetActive(false);
                hatTemplate.gameObject.layer = 2;
                var hit = hatTemplate.gameObject.AddComponent<SphereCollider>();
                hit.isTrigger = true;
                hit.center = Vector3.up * .18f;
                hit.radius = .244f;
                hatTemplate.gameObject.SetActive(false);
            }
            var cap = Instantiate(hatTemplate,parent,false);
            cap.localPosition = new(0,.5f,0);
            cap.gameObject.SetActive(true);
            return cap;
        }

        internal void ToySold()
        {
            if (FeaturedToy == PocketPal.None || FanSales >= ToyGoal) return;
            if (++FanSales < ToyGoal) return;
            if (!OwnCharm(FeaturedToy))
            {
                bool first = ownedCharms == 0;
                ownedCharms |= 1 << ((int)FeaturedToy - 1);
                if (first) WornCharm = FeaturedToy;
                toyNotice = first ? $"{FeaturedToy} equipped  ·  Tab" : $"{FeaturedToy} unlocked  ·  Tab";
            }
            else
            {
                CashCents += RepeatPrize;
                toyNotice = $"Encore  ·  +{Money(RepeatPrize)}";
                RefreshLedger();
            }
            toyNoticeUntil = Time.time + 6;
        }

        private void CaptureToys(MallCheckpoint save)
        {
            save.CharmMask = ownedCharms;
            save.WornCharm = (int)WornCharm;
            save.FeaturedToy = (int)FeaturedToy;
            save.FanSales = FanSales;
            save.FansDue = fansDue;
            if (fansDue > 0) save.FanDelay = TimeLeft(nextFan);
        }

        private void RestoreToys(MallCheckpoint save)
        {
            ownedCharms = save.CharmMask & PocketFigures.FullSet;
            WornCharm = OwnCharm((PocketPal)save.WornCharm) ? (PocketPal)save.WornCharm : PocketPal.None;
            if (save.FeaturedToy < 1 || save.FeaturedToy > PocketFigures.Count) return;
            FeaturedToy = (PocketPal)save.FeaturedToy;
            FanSales = Mathf.Clamp(save.FanSales,0,ToyGoal);
            fansDue = Mathf.Clamp(save.FansDue,0,ToyGuests);
            nextFan = Time.time + Mathf.Clamp(save.FanDelay,0,1);
        }
    }
}

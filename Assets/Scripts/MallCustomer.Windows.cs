using UnityEngine;

namespace Westline
{
    public sealed partial class MallCustomer
    {
        private float windowUntil, scanAt, browseDuration;
        private bool reordered, pickedUp;
        private Transform window;

        private float TimeToBrowse()
        {
            if (!shop.SellsGoods || shop.Owner.Bay.FoodOnly || shop.HostsGroupPlay ||
                shop.Kind is ShopKind.Arcade or ShopKind.Collectibles) return shop.BrowsingSeconds;
            int interest=mall.InterestIn(shop);
            // Some customers know what they came for. Others compare the merchandise.
            bool hurried=shop.CheckoutLineFull || (visitorIndex + mall.Day)%5==0;
            if (hurried) return 1.22f;
            return 1.48f + .17f*(visitorIndex%4) + .13f*Mathf.Min(5,interest);
        }

        private void NoticeWindows()
        {
            if (shop==null || !agent.isOnNavMesh || rayDirected) return;
            float remaining=(destination-transform.position).sqrMagnitude;
            if(remaining<18)
            {
                var target=browsingTarget;
                target.y=transform.position.y+1.29f;
                visual.LookToward(target);
                return;
            }
            if(Time.time>=scanAt)
            {
                scanAt=Time.time+1.45f+(visitorIndex%5)*.145f;
                window=mall.InterestingWindow(transform,shop,out var store);
                windowUntil=Time.time+.79f+.12f*(visitorIndex%4);
                if(store!=null && store!=shop && remaining>196 && !reordered && Card==null &&
                    fanTicket==0 && !Reviewer && !Reader && comparisonShop==null && expoSponsor==null &&
                    nextStop>0 && nextStop<itinerary.Length && !store.CheckoutLineFull &&
                    (shop.WaitingCustomers>store.WaitingCustomers ||
                     mall.InterestIn(store)>mall.InterestIn(shop) && visitorIndex%2==0))
                {
                    // Visit a tempting window first, but keep the original budget and planned stops.
                    int later=System.Array.IndexOf(itinerary,store,nextStop);
                    var original=shop;
                    if(later>=0 && itinerary[nextStop-1]==original && EnterShop(store,checkTime:true))
                    {
                        itinerary=(MallShop[])itinerary.Clone();
                        itinerary[later]=original;
                        itinerary[nextStop-1]=store;
                        reordered=true;
                    }
                }
            }
            if (window!=null && Time.time<windowUntil)
                visual.LookToward(window.position+Vector3.up*1.84f,.88f);
        }
    }

    public sealed partial class MallPrototype
    {
        internal int InterestIn(MallShop shop) => demand.EffectiveScore(MallDemand.DemandLine(shop.Kind));

        // Staggered checks per walker. Only nearby, visible fronts can draw a glance.
        internal Transform InterestingWindow(Transform walker,MallShop planned,out MallShop chosen)
        {
            Vector3 position=walker.position;
            Vector3 forward=walker.forward;
            float best=0;
            Transform window=null;
            MallShop candidate=null;
            foreach(var lease in leases)
            {
                var bay=lease.Bay;
                if(bay==null || lease.Shop==null || lease.Shop.OnStrike || lease.Shop.CheckoutInterrupted)continue;
                Consider(bay.Frontage,lease.Shop);
                if(bay.SideFrontage!=null)Consider(bay.SideFrontage,lease.Shop);
            }
            chosen=candidate;
            return window;

            void Consider(Transform front,MallShop shop)
            {
                if(front==null)return;
                var offset=front.position-position;
                offset.y=0;
                float squared=offset.sqrMagnitude;
                if(squared>114 || squared<1 || Vector3.Dot(forward,offset)<-.45f ||
                    Vector3.Dot(offset,front.forward)<.35f)return;
                float score=110-squared+InterestIn(shop)*7+(shop==planned?20:0)-shop.WaitingCustomers*8;
                if(score<=best)return;
                Vector3 eyes=position+Vector3.up*1.58f;
                if(Physics.Linecast(eyes,eyes+offset-front.forward*.44f,1<<0,QueryTriggerInteraction.Ignore))return;
                best=score;
                window=front;
                candidate=shop;
            }
        }
    }
}

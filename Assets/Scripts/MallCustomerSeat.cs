using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallCustomerSeat : MonoBehaviour
    {
        private MallCustomer diner;
        private GameObject tray;
        private MallArt kitchenArt;
        private ShopKind order, platedOrder;
        private Transform dish, bite, cup;
        private Vector3 cupRest;
        private float servedAt;
        private static readonly Vector3 PlaceSetting = new(0, .807f, 1.28f);
        private float droppedAt = -1f, caughtAt = -1f;
        private Vector3 droppedFrom, landing;
        private Quaternion droppedFacing;
        private Vector3 sittingOffset = new(0, -0.34f, 0.64f);

        internal bool Available => diner == null;
        internal bool HasTable => tray != null;
        internal Vector3 Approach => transform.position;
        internal Vector3 SittingPosition => transform.TransformPoint(sittingOffset);
        internal float StaySeconds => HasTable ? 12f : 2.6f;

        internal static void BuildBenchSeat(Transform bench)
        {
            var position = Group(bench, "Bench seating point", new(0, 0.05f, -1.03f), 180f);
            var seat = position.gameObject.AddComponent<MallCustomerSeat>();
            seat.sittingOffset = new Vector3(0, -0.34f, -1.03f);
        }

        internal static void Build(Transform table, MallArt art, int side)
        {
            var position = Group(table, "Dining seat", new(0, 0.05f, side * 1.58f), side > 0 ? 180f : 0f);
            var seat = position.gameObject.AddComponent<MallCustomerSeat>();
            var lunch = Group(position, "Dining tray", PlaceSetting);
            Block(lunch, "Tray", Vector3.zero, new(.486f, .028f, .316f), art.Teal);
            Block(lunch, "Liner", new(0,.015f,0), new(.46f,.005f,.29f), art.Cream);
            var drink = Group(lunch, "Cafe drink", new(.152f, .018f, -.014f));
            Shape(PrimitiveType.Cylinder, drink, "Paper cup", new(0, 0.077f, 0), new(0.12f, 0.075f, 0.12f), art.Cream);
            Shape(PrimitiveType.Cylinder, drink, "Cup sleeve", new(0, 0.067f, 0), new(0.127f, 0.032f, 0.127f), art.Coral);
            Shape(PrimitiveType.Cylinder, drink, "Cup lid", new(0, 0.154f, 0), new(0.127f, 0.012f, 0.127f), art.Ink);
            seat.cup = drink;
            seat.cupRest = drink.localPosition;
            seat.kitchenArt = art;
            seat.tray = lunch.gameObject;
            seat.tray.SetActive(false);
        }

        internal void Reserve(MallCustomer customer, ShopKind kind)
        {
            diner = customer;
            order = kind;
            if (!HasTable) return;
            if (dish == null || platedOrder != order)
            {
                if (dish != null) { dish.gameObject.SetActive(false); Destroy(dish.gameObject); }
                dish = MallFixtures.MakeDish(tray.transform, kitchenArt, order, new(-.078f,.018f,0));
                platedOrder = order;
                if (bite != null) { cup.SetLocalPositionAndRotation(cupRest, Quaternion.identity);
            bite.gameObject.SetActive(false); Destroy(bite.gameObject); }
                bite = MakeBite(kitchenArt, order);
            }
            bite.gameObject.SetActive(false);
            tray.SetActive(true);
            droppedAt = caughtAt = -1f;
            customer.Body.ClearPurchase();
            Carry();
        }

        // The tray stays owned by its reserved seat. Releasing the seat always clears it,
        // even if the diner is interrupted, redirected by a gadget or pooled at closing.
        internal void Carry()
        {
            if (!HasTable || diner == null) return;
            if (diner.Body.Down)
            {
                if (droppedAt < 0)
                {
                    droppedAt = Time.time;
                    droppedFrom = tray.transform.position;
                    droppedFacing = tray.transform.rotation;
                    landing = Physics.Raycast(droppedFrom, Vector3.down, out var floor, 2f, 1, QueryTriggerInteraction.Ignore)
                        ? floor.point + Vector3.up * .025f : new Vector3(droppedFrom.x,.05f,droppedFrom.z);
                }
                const float gravity = 14f, lift = 2.7f;
                float span = (lift + Mathf.Sqrt(lift*lift + 2*gravity*Mathf.Max(0,droppedFrom.y-landing.y))) / gravity;
                float t = Mathf.Min(Time.time - droppedAt, span);
                var point = droppedFrom + Vector3.up * (t * (lift - .5f*gravity*t));
                tray.transform.SetPositionAndRotation(t >= span ? landing : point,
                    droppedFacing * Quaternion.Euler(0, 0, 360f * Mathf.Min(1, t / (span * .78f))));
                return;
            }
            if (droppedAt >= 0)
            {
                droppedAt = -1f;
                caughtAt = Time.time;
            }
            var hands = diner.Body.CarryLunch();
            float catchUp = caughtAt < 0 ? 1 : Mathf.SmoothStep(0, 1, (Time.time - caughtAt) / .36f);
            tray.transform.SetPositionAndRotation(catchUp >= 1 ? hands :
                Vector3.Lerp(landing, hands, catchUp) + Vector3.up * (.5f * Mathf.Sin(Mathf.PI * catchUp)),
                diner.transform.rotation);
        }

        internal void Serve(MallCustomer customer)
        {
            if (diner != customer || !HasTable) return;
            tray.transform.SetLocalPositionAndRotation(PlaceSetting, Quaternion.identity);
            servedAt=Time.time;
            bite.gameObject.SetActive(true);
            UpdateBite();
        }

        // Keep the utensil owned by the table across pooling, scene reloads and knockdowns.
        internal void UpdateBite()
        {
            if (!HasTable || bite == null || diner == null) return;
            diner.Body.Dine(Time.time-servedAt,bite,cup,dish.position,tray.transform.TransformPoint(cupRest));
        }

        // Reuse the hand prop for the next diner with the same order.
        private Transform MakeBite(MallArt art, ShopKind kind)
        {
            var prop = Group(tray.transform, "Bite", Vector3.zero);
            if (kind == ShopKind.Noodles)
            {
                for (int i = -1; i <= 1; i += 2)
                    Block(prop, "Chopstick", new(i*.016f,0,.044f),new(.012f,.012f,.226f),art.Wood)
                        .transform.localRotation = Quaternion.Euler(0,-i*4,0);
                for (int i = -1; i <= 1; i++)
                    Block(prop,"Noodle",new(i*.012f,.023f,.137f),new(.01f,.074f+.012f*i,.01f),art.Mustard);
            }
            else if (kind == ShopKind.Gelato)
            {
                Block(prop,"Spoon handle",new(0,0,.038f),new(.021f,.013f,.19f),art.Cream);
                Shape(PrimitiveType.Sphere,prop,"Spoon",new(0,0,.134f),new(.063f,.018f,.071f),art.Cream);
                Shape(PrimitiveType.Sphere,prop,"Scoop",new(0,.024f,.138f),new(.055f,.057f,.061f),art.Mint);
            }
            else if (kind == ShopKind.Pizza)
            {
                Block(prop,"Crust",new(0,0,.033f),new(.143f,.05f,.046f),art.Wood);
                for(int i=0;i<3;i++)
                    Block(prop,"Slice",new(0,0,.074f+i*.04f),new(.115f-i*.035f,.031f,.042f),art.Mustard);
                Block(prop,"Topping",new(0,.017f,.088f),new(.04f,.012f,.041f),art.Coral);
            }
            else
            {
                Block(prop,"Bread",new(0,0,.08f),new(.127f,.087f,.12f),art.Mustard);
                Block(prop,"Filling",new(0,0,.08f),new(.131f,.021f,.124f),art.Leaf);
            }
            return prop;
        }

        internal void Release(MallCustomer customer)
        {
            if (diner == customer)
            {
                diner = null;
                if (HasTable) tray.SetActive(false);
            }
        }
    }
}

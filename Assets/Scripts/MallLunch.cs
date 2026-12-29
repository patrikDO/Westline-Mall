using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // Persisted by number. The order is also the order on the lunch card.
    internal enum Lunch { None, Coffee, Club, Pizza, Noodles, Gelato }

    internal static class LunchMenu
    {
        internal const int Count = 5;
        internal const int FullCard = (1 << Count) - 1;
        internal const int Price = 300, Duration = 60, Samples = 5;

        internal static Lunch Special(ShopKind kind) => kind switch
        {
            ShopKind.Cafe => Lunch.Coffee,
            ShopKind.Deli => Lunch.Club,
            ShopKind.Pizza => Lunch.Pizza,
            ShopKind.Noodles => Lunch.Noodles,
            ShopKind.Gelato => Lunch.Gelato,
            _ => Lunch.None
        };

        internal static (ShopKind Kind, string Name, string Effect, string Short) Dish(Lunch meal) => meal switch
        {
            Lunch.Coffee => (ShopKind.Cafe, "Rocket roast", "Jump twice as high", "Jump height ×2"),
            Lunch.Club => (ShopKind.Deli, "Club sandwich", "Take 50% less damage", "Damage taken −50%"),
            Lunch.Pizza => (ShopKind.Pizza, "Walking pizza", "Lure up to 5 passersby to the pizzeria", "Pizza fans"),
            Lunch.Noodles => (ShopKind.Noodles, "Volcano noodles", "Deal 25 extra damage per punch", "Punch +25"),
            Lunch.Gelato => (ShopKind.Gelato, "Brain freeze", "Halve ray and Jet Fists recharge times", "Recharge −50%"),
            _ => default
        };

        internal static int Stamp(Lunch dish) => 1 << ((int)dish - 1);
        internal static bool Valid(MallCheckpoint save)
        {
            if (save.LunchStamps is < 0 or > FullCard || save.LastLunchDay < 0 || save.LastLunchDay > save.Day ||
                (save.LunchStamps == 0) != (save.LastLunchDay == 0) ||
                save.LunchDish is < 0 or > Count || !float.IsFinite(save.LunchSeconds) ||
                save.LunchSeconds is < 0 or > 90 || save.LunchSeconds>Duration &&
                (save.Version<31 || save.FoodReview?.Favorites!=FullCard) || save.PizzaFans is < 0 or > Samples) return false;
            if (save.LunchDish == 0) return save.LunchSeconds == 0 && save.PizzaFans == 0;
            return save.LunchSeconds > 0 && (save.LunchStamps & Stamp((Lunch)save.LunchDish)) != 0 &&
                (save.PizzaFans == 0 || save.LunchDish == (int)Lunch.Pizza);
        }
    }

    public sealed partial class MallPrototype
    {
        private Lunch lunch;
        private bool justStamped;
        internal bool ShowingStamp => justStamped && heldMeal != null;
        private int lunchStamps, lastLunchDay;
        private float lunchEnd, nextSampleOffer;
        internal int PizzaFans { get; private set; }
        internal float LunchRemaining => Mathf.Min(LunchDuration, TimeLeft(lunchEnd));
        internal Lunch ActiveLunch => Time.time < lunchEnd ? lunch : Lunch.None;
        internal bool HasStamp(Lunch dish) => dish != Lunch.None && (lunchStamps & LunchMenu.Stamp(dish)) != 0;
        internal int StampCount
        {
            get
            {
                int count = 0;
                for (int i = 1; i <= LunchMenu.Count; i++) if (HasStamp((Lunch)i)) count++;
                return count;
            }
        }
        internal bool FullLunchCard => lunchStamps == LunchMenu.FullCard;
        internal bool FreeLunch => FullLunchCard && lastLunchDay < Day;
        internal string LunchPrice => FreeLunch ? "Free" : Money(LunchMenu.Price);
        internal string LunchCardHint => FreeLunch ? "Your first lunch today is free." : FullLunchCard ?
            "Next free lunch tomorrow." : "Try all five for a free lunch every day.";
        internal Lunch CounterMeal => TargetStorefront != null && TargetStorefront.Owner?.Bay?.FoodOnly == true
            ? LunchMenu.Special(TargetStorefront.Kind) : Lunch.None;

        internal MallTenant LunchVendor(Lunch meal)
        {
            MallTenant best = null;
            float nearest = float.MaxValue;
            foreach (var tenant in leases)
            {
                if (!tenant.Bay.FoodOnly || LunchMenu.Special(tenant.Shop.Kind) != meal) continue;
                float distance = (tenant.Shop.CheckoutPosition - PlayerPosition).sqrMagnitude;
                if (!tenant.Shop.ServingLunch) distance += 1e8f;
                if (distance >= nearest) continue;
                best = tenant;
                nearest = distance;
            }
            return best;
        }

        internal string LunchLocation(Lunch meal, MallTenant tenant)
        {
            if (tenant != null)
            {
                string block = BlockId(MapCellAt(tenant.Shop.CheckoutPosition));
                return tenant.Shop.OnStrike ? block + "  ·  On strike" : block + "  ·  Food court";
            }
            var kind = LunchMenu.Dish(meal).Kind;
            var requirement = MallProgression.LeaseRequirement(kind);
            if (progression.Tier < requirement.Tier) return $"Tier {requirement.Tier}";
            if (requirement.PreviousShop is { } previous && !progression.HasOpened(previous))
                return "Open " + Supplier(previous);
            if (foodCourts.Count == 0) return "Build a food court";
            if (FindOffer(kind) != null) return "Offer in office";
            if (!VacantBayTypes().Dining) return "Needs a stall";
            if (RecruitmentPaused) return "Offers paused";
            int max = System.Array.Find(founderTenants, owner => owner.Template.Kind == kind).MaxShare;
            return AdvertisedShare > max ? $"Set base cut to {max}% or less" : "Invite at a stall";
        }

        internal bool TrackLunch(MallTenant vendor)
        {
            if (!TabletOpen || !progression.MinimapBuilt || vendor == null || !leases.Contains(vendor) ||
                !vendor.Bay.FoodOnly) return false;
            directoryWaypoint = vendor;
            tracking = MapDestination.Directory;
            MapVisible = true;
            CloseTablet();
            return true;
        }

        internal string LunchUnavailable(MallShop shop, Lunch dish)
        {
            if (shop.OnStrike) return "On strike. Speak to the owner.";
            if (Phase != DayPhase.Trading) return "Kitchen closed until tomorrow.";
            if (!shop.ServingLunch) return "Waiting for the cashier.";
            if (ActiveLunch == dish) return $"Already active  ·  {Mathf.CeilToInt(LunchRemaining)}s left";
            if (dish == Lunch.Pizza && SecondsRemaining < 24) return "Too late for another pizza stop.";
            if (!FreeLunch && CashCents < LunchMenu.Price) return $"Need {Money(LunchMenu.Price - CashCents)} more.";
            return null;
        }

        private void LunchChoices(MallShop shop, Lunch dish)
        {
            var item = LunchMenu.Dish(dish);
            ActionTitle = item.Name;
            ActionInfo = $"{shop.ShopName}   /   {LunchDuration}s\n{item.Effect}";
            var unavailable = LunchUnavailable(shop, dish);
            ActionNotice = unavailable ?? (ActiveLunch != Lunch.None ? "Replaces " + LunchMenu.Dish(ActiveLunch).Name : null);
            Commit($"Order   ·   {LunchPrice}", () => OrderLunch(shop), unavailable == null);
            Choose($"Lunch card   ·   {StampCount} / {LunchMenu.Count}", () => { CloseActions(); OpenTablet(lunch: true); });
            Choose("The Daily Bite   ·   Critic", () => { CloseActions(); OpenTablet(lunch: true, reviews: true); });
        }

        // Staff meals go through the side counter. No checkout slot or owner cut.
        internal bool OrderLunch(MallShop shop)
        {
            var dish = CounterMeal;
            if (!ActionsOpen || shop == null || shop != TargetStorefront || dish == Lunch.None ||
                !leases.Contains(shop.Owner) || LunchUnavailable(shop, dish) != null) return false;

            return ServeStaffLunch(shop,dish);
        }

        internal bool OrderRemotely(Lunch dish)
        {
            if (!TabletOpen || !Delivers(dish)) return false;
            var vendor=LunchVendor(dish);
            if (vendor==null || LunchUnavailable(vendor.Shop,dish)!=null) return false;
            CloseTablet();
            return ServeStaffLunch(vendor.Shop,dish);
        }

        private bool ServeStaffLunch(MallShop shop,Lunch dish)
        {
            if (!FreeLunch) CashCents -= LunchMenu.Price;
            lastLunchDay = Day;
            justStamped = !HasStamp(dish);
            lunchStamps |= LunchMenu.Stamp(dish);
            StartLunch(dish, LunchDuration, 0);
            ShowLunch(dish);
            shop.PlayLunchChime();
            RefreshLedger();
            return true;
        }

        private void StartLunch(Lunch meal, float seconds, int fans)
        {
            lunch = meal;
            lunchEnd = Time.time + seconds;
            PizzaFans = fans;
            nextSampleOffer = Time.time + .5f;
            player.CoffeeUntil = meal == Lunch.Coffee ? lunchEnd : 0;
        }

        private void OfferPizza()
        {
            if (ActiveLunch != Lunch.Pizza || PizzaFans >= LunchMenu.Samples || Time.time < nextSampleOffer ||
                SecondsRemaining < 24 || sentVisitorsHome) return;
            nextSampleOffer = Time.time + .5f;
            var counter = LunchVendor(Lunch.Pizza)?.Shop;
            if (counter == null || !counter.ServingLunch || counter.CheckoutLineFull) return;
            var block = MapCellAt(PlayerPosition);
            foreach (var guest in visitors)
            {
                if (guest == null || !guest.CanSample || guest.ShoppingForToy ||
                    (guest.transform.position - PlayerPosition).sqrMagnitude > 64f ||
                    MapCellAt(guest.transform.position) != block ||
                    !TimeForVisit(guest.transform.position, counter.CheckoutPosition, 3f) || !guest.ExtraStop(counter)) continue;
                PizzaFans++;
                nextSampleOffer = Time.time + 2f;
                break;
            }
        }

        private Transform heldMeal;
        private readonly Transform[] trays = new Transform[LunchMenu.Count];
        private float mealShownAt;
        private void ShowLunch(Lunch dish)
        {
            if (heldMeal != null) heldMeal.gameObject.SetActive(false);
            int index = (int)dish - 1;
            if (trays[index] == null)
            {
                var tray = trays[index] = Group(player.View.transform, "Staff meal", Vector3.zero);
                art.Beveled(tray, "Cuff", new(-.055f,-.083f,-.172f), new(.119f,.106f,.163f), art.Navy);
                art.Beveled(tray, "Palm", new(-.052f,-.036f,-.13f), new(.118f,.065f,.121f), art.Skin[0]);
                art.Beveled(tray, "Thumb", new(-.085f,.012f,-.155f), new(.046f,.054f,.076f), art.Skin[0])
                    .transform.localRotation = Quaternion.Euler(-23, -13, 0);
                art.Beveled(tray, "Lunch tray", Vector3.zero, new(.31f,.022f,.297f), art.Teal);
                Block(tray, "Liner", new(0,.013f,0), new(.289f,.003f,.273f), art.Cream);
                if (dish == Lunch.Coffee)
                {
                    void Cup(string name, float y, float diameter, float height, Material paint) =>
                        Shape(PrimitiveType.Cylinder, tray, name, new(0,y,0), new(diameter,height*.5f,diameter), paint);
                    Cup("Coffee", .104f, .13f, .18f, art.Cream);
                    Cup("Sleeve", .105f, .137f, .095f, art.Wood);
                    Cup("Lid", .20f, .149f, .019f, art.Ink);
                    Cup("Foam", .211f, .122f, .006f, art.Cream);
                    Block(tray, "Sip slot", new(0,.216f,-.04f), new(.043f,.002f,.012f), art.Ink);
                    Block(tray, "Roast", new(0,.106f,-.069f), new(.028f,.053f,.01f), art.Ink)
                        .transform.localRotation = Quaternion.Euler(0,0,28);
                }
                else MallFixtures.MakeDish(tray, art, LunchMenu.Dish(dish).Kind, new(0,.016f,0));
                art.BatchFixtures(tray);
            }
            heldMeal = trays[index];
            heldMeal.gameObject.SetActive(true);
            mealShownAt = Time.time;
            UpdateLunchTray();
        }

        private void UpdateLunchTray()
        {
            if (heldMeal == null) return;
            float t = Time.time - mealShownAt;
            if (t >= 1.8f || swingStart >= mealShownAt || firedAt >= mealShownAt)
            {
                heldMeal.gameObject.SetActive(false);
                heldMeal = null;
                return;
            }
            if (fist != null && fist.gameObject.activeSelf)
            {
                mealShownAt = Time.time;
                t = 0;
            }
            float show = Mathf.SmoothStep(0, 1, Mathf.Min(t / .26f, (1.8f - t) / .32f));
            float bite = Mathf.Sin(Mathf.Clamp01((t - 1.04f) * 2.5f) * Mathf.PI);
            heldMeal.localPosition = new(-.307f + .044f * bite, -.54f + .333f * show + .042f * bite, .565f - .118f * bite);
            heldMeal.localRotation = Quaternion.Euler(-15f * show, 14f, -9f + 9f * show);
        }
    }
}

using UnityEngine;

namespace Westline
{
    internal readonly struct OpeningHint
    {
        internal readonly string Title;
        internal readonly string Detail;
        internal readonly Vector3? Destination;

        internal OpeningHint(string title, string detail, Vector3? destination = null)
        {
            Title = title;
            Detail = detail;
            Destination = destination;
        }
    }

    public sealed partial class MallPrototype
    {
        internal OpeningHint OpeningGuide()
        {
            if (!ShowOpeningGuide || Day > 5 || Day > 1 && progression.Tier >= 2 ||
                Phase is DayPhase.Unavailable or DayPhase.Foreclosed)
                return default;

            Vector3 officeMeeting = applicant != null && applicant.AtDestination ? applicant.transform.position : office.MeetingSpot.position;
            if (Phase == DayPhase.WaitingForLease)
                return applicant != null && applicant.AtDestination
                    ? new("Review your first offer", "Click the applicant to choose a bay and negotiate your cut.", officeMeeting)
                    : new("Head to the owner's office", "Follow the east promenade. An applicant will meet you there.", officeMeeting);

            if (Day > 1 && Phase is (DayPhase.Trading or DayPhase.Ready))
                return FirstUnlockGuide();

            if (Phase == DayPhase.Trading && Day == 1)
            {
                if (GrossCents > 0)
                {
                    if (applicant != null && applicant.AtDestination && Time.time - firstSaleTime >= 4f)
                        return new($"Offer from {applicant.Template.ShopName}", "Meet the next applicant in the office. You can also sign after closing.", officeMeeting);
                    return new("Your first sale is in the till", "Collect your share from the owner in the office after closing.");
                }
                if (leases.Count > 0)
                {
                    var firstShop = leases[0];
                    return new($"Visit {firstShop.Shop.ShopName}", "Watch shoppers browse and buy from the cashier.",
                        firstShop.Bay.Frontage.position - firstShop.Bay.Frontage.forward);
                }
            }

            if (CanReopen)
                return new("Open the mall for day two", "Use Mall Lights. Any remaining cuts are collected automatically.",
                    office.SwitchApproach);

            return default;
        }

        private OpeningHint FirstUnlockGuide()
        {
            var stations = office.ProgressionStations;
            if (!progression.AccountantHired && HasAccountingPractice && CashCents >= MallProgression.AccountantPriceCents)
                return new("Hire the accountant", $"Accounting is left of the owner's office. Click the desk card to hire for {Money(MallProgression.AccountantPriceCents)}.",
                    stations.AccountantApproach);

            var watchRecipe = MallProgression.Recipe(PrototypeRecipe.FlashlightWatch);
            if (applicant != null && applicant.AtDestination)
            {
                var shop = applicant.Template;
                if (!progression.AccountantHired && shop.Kind == ShopKind.Accounting ||
                    !progression.WatchBuilt && System.Array.IndexOf(watchRecipe.Sources, shop.Kind) >= 0 &&
                    !progression.OwnsComponent(shop.Kind) && !IsShopTypeOpen(shop.Kind))
                    return new($"Review the {shop.ShopName} offer", "Click the applicant to sign the lease.",
                        applicant.transform.position);
            }

            if (!progression.WatchBuilt)
            {
                if (progression.PartsOwned(PrototypeRecipe.FlashlightWatch) == watchRecipe.Sources.Length &&
                    CashCents >= watchRecipe.PriceCents)
                    return new("Build the flashlight watch", $"Follow the aisle east to the Workshop. Click the desk to build for {Money(watchRecipe.PriceCents)}.",
                        stations.PrototypeApproach);

                foreach (var kind in watchRecipe.Sources)
                {
                    var part = MallProgression.Component(kind);
                    if (progression.OwnsComponent(kind) || CashCents < part.PriceCents)
                        continue;
                    foreach (var tenant in leases)
                    {
                        if (tenant.Shop.Kind != kind)
                            continue;
                        return new($"Buy {part.Name.ToLowerInvariant()}", $"Click the owner of {tenant.Shop.ShopName} to buy for {Money(part.PriceCents)}.",
                            tenant.Shop.TenantSpot.position);
                    }
                }
            }

            if (Phase == DayPhase.Ready)
                return new("Open for another day", "Flip the office light switch to keep trading and collecting your cut.", office.SwitchApproach);

            return new("Check your Tier 1 goals", $"Watch parts come from {Supplier(ShopKind.Pantry)}, {Supplier(ShopKind.Jeweler)} and {Supplier(ShopKind.HomeGoods)}.",
                stations.ChecklistApproach);
        }
    }
}

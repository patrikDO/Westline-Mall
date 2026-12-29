using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    internal enum DirectorySort { Name, Block, Cut, Visits, Sales, Refusals, Tier, Demand }

    public sealed partial class MallPrototype
    {
        // The directory pauses trading, so the rows can be prepared once when it opens.
        internal sealed class DirectoryListing
        {
            internal MallTenant Tenant;
            internal MallShop Shop;
            internal string Block, Part, Detail, Status, SearchText;
            internal int Tier, Demand;
        }

        private readonly List<DirectoryListing> directoryLeases = new();
        private readonly List<DirectoryListing> directoryTypes = new();
        private readonly List<DirectoryListing> directoryResults = new();
        private MallTenant directoryWaypoint;
        internal bool TargetDirectory { get; private set; }
        internal bool DirectoryOpen { get; private set; }
        internal int DirectorySession { get; private set; }
        internal bool CatalogueOpen { get; private set; }
        internal DirectorySort DirectoryOrder { get; private set; }
        internal bool DirectoryDescending { get; private set; }
        internal string DirectoryQuery { get; private set; } = "";
        internal bool PartsOnly { get; private set; }
        internal IReadOnlyList<DirectoryListing> DirectoryResults => directoryResults;
        internal int DirectoryPage { get; private set; }
        internal const int DirectoryPageSize = 8;
        internal int DirectoryPages => Math.Max(1, (directoryResults.Count + DirectoryPageSize - 1) / DirectoryPageSize);

        internal bool OpenDirectory()
        {
            if (IsPaused || reloadingScene || TitleOpen) return false;
            CloseLeasingComputer();
            LedgerOpen = false;
            ReviewingLease = null;
            PromotionPlannerOpen = false;
            DirectoryOpen = true;
            DirectorySession++;
            SetPaused(true);
            directoryLeases.Clear();
            directoryTypes.Clear();
            foreach (var lease in leases) directoryLeases.Add(MakeListing(lease, false));
            foreach (var profile in founderTenants) directoryTypes.Add(MakeListing(profile, true));
            DirectoryOrder = DirectorySort.Name;
            DirectoryDescending = false;
            FilterDirectory("", false, false);
            return true;
        }

        internal void CloseDirectory()
        {
            if (!DirectoryOpen) return;
            DirectoryOpen = false;
            directoryResults.Clear();
            directoryLeases.Clear();
            directoryTypes.Clear();
            SetPaused(false);
        }

        private DirectoryListing MakeListing(MallTenant tenant, bool catalogue)
        {
            var shop = catalogue ? tenant.Template : tenant.Shop;
            var part = MallProgression.Component(shop.Kind);
            string block = catalogue ? "" : BlockId(layout.CellAt(tenant.Bay.ShopOrigin.position));
            string owner = catalogue ? "" : tenant.DisplayName;
            string detail = catalogue ? shop.Category : owner;
            if (part.Name != null)
            {
                string cost = progression.OwnsComponent(shop.Kind) ? "Owned" : Money(part.PriceCents);
                detail = catalogue ? $"{part.Name}   /   {cost}" : $"{owner}   /   {part.Name}";
            }
            return new DirectoryListing
            {
                Tenant = tenant, Shop = shop, Block = block, Part = part.Name, Detail = detail,
                Tier = MallProgression.LeaseRequirement(shop.Kind).Tier,
                Demand = demand.EffectiveScore(MallDemand.DemandLine(shop.Kind)),
                Status = catalogue ? CatalogueStatus(tenant) : "",
                SearchText = $"{shop.ShopName} {part.Name} {shop.Category} {owner} {block}".Replace('é', 'e')
            };
        }

        internal void FilterDirectory(string query, bool catalogue, bool partsOnly)
        {
            if (!DirectoryOpen) return;
            if (catalogue != CatalogueOpen)
            {
                DirectoryOrder = DirectorySort.Name;
                DirectoryDescending = false;
            }
            CatalogueOpen = catalogue;
            DirectoryQuery = query;
            PartsOnly = partsOnly;
            var search = query.Trim().Replace('é', 'e').Replace('É', 'E');
            directoryResults.Clear();
            foreach (var entry in catalogue ? directoryTypes : directoryLeases)
            {
                if (partsOnly && entry.Part == null) continue;
                if (search.Length == 0 || entry.SearchText.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                    directoryResults.Add(entry);
            }
            directoryResults.Sort(CompareListings);
            DirectoryPage = 0;
        }

        internal void SortDirectory(DirectorySort order)
        {
            DirectoryDescending = DirectoryOrder == order ? !DirectoryDescending :
                order is not (DirectorySort.Name or DirectorySort.Block or DirectorySort.Tier);
            DirectoryOrder = order;
            directoryResults.Sort(CompareListings);
            DirectoryPage = 0;
        }

        private int CompareListings(DirectoryListing a, DirectoryListing b)
        {
            int metric = DirectoryOrder switch
            {
                DirectorySort.Block => string.CompareOrdinal(a.Block, b.Block),
                DirectorySort.Cut => a.Tenant.AgreedShare.CompareTo(b.Tenant.AgreedShare),
                DirectorySort.Visits => a.Shop.VisitorCount.CompareTo(b.Shop.VisitorCount),
                DirectorySort.Sales => a.Shop.CompletedSales.CompareTo(b.Shop.CompletedSales),
                DirectorySort.Refusals => a.Shop.PriceWalkouts.CompareTo(b.Shop.PriceWalkouts),
                DirectorySort.Tier => a.Tier.CompareTo(b.Tier),
                DirectorySort.Demand => a.Demand.CompareTo(b.Demand),
                _ => string.Compare(a.Shop.ShopName, b.Shop.ShopName, StringComparison.OrdinalIgnoreCase)
            };
            if (metric != 0) return DirectoryDescending ? -metric : metric;
            int name = string.CompareOrdinal(a.Shop.ShopName, b.Shop.ShopName);
            return name != 0 ? name : string.CompareOrdinal(a.Tenant.TenantId, b.Tenant.TenantId);
        }

        internal void SetDirectoryPage(int page) => DirectoryPage = Mathf.Clamp(page, 0, DirectoryPages - 1);
        private static int Wrap(int index, int count) => (index % count + count) % count;

        private string CatalogueStatus(MallTenant profile)
        {
            var kind = profile.Template.Kind;
            var requirement = MallProgression.LeaseRequirement(kind);
            if (progression.Tier < requirement.Tier) return $"Unlocks at Tier {requirement.Tier}";
            if (kind == ShopKind.Accounting && !progression.AccountingUnlocked)
                return $"Open {MallProgression.ShopsForAccounting} different shop types";
            if (requirement.PreviousShop is { } previous && !progression.HasOpened(previous))
                return $"Open {Supplier(previous)} first";
            if (FindOffer(kind) is { } offer) return offer.AtDestination ? "In the office" : "On the way to the office";
            if (CanPlaceApplicant(kind, VacantBayTypes()))
            {
                if (!tenants.Exists(t => t.Template.Kind == kind && t.Shop == null)) return "All owners have leases";
                if (AdvertisedShare > profile.MaxShare) return $"Set your cut to {profile.MaxShare}% or less";
                return "Matching bay available";
            }
            if (ShopSlot.NeedsKiosk(kind)) return "Needs a vacant kiosk";
            if (ShopSlot.NeedsAnchor(kind)) return "Needs a big box";
            if (ShopSlot.NeedsKitchen(kind)) return "Needs a food court bay";
            return "Needs a vacant shop";
        }

        internal bool CanFocusDirectoryShop(ShopKind kind) =>
            Recruiting && progression.AnalystHired && progression.CanLease(kind);

        internal bool TrackDirectoryShop(MallTenant selected)
        {
            if (!DirectoryOpen || CatalogueOpen || !progression.MinimapBuilt || !leases.Contains(selected))
                return false;
            directoryWaypoint = selected;
            tracking = MapDestination.Directory;
            MapVisible = true;
            CloseDirectory();
            return true;
        }

        private void RefreshDirectoryDisplay() =>
            office.WriteDirectory($"{OpenShops} leased {(OpenShops == 1 ? "shop" : "shops")}\nSearch shops & parts");
    }
}

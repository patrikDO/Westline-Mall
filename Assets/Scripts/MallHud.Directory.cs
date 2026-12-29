using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private const float DirectoryWidth = 914, DirectoryHeight = 586;
        private const string SearchControl = "Shop directory search";
        private GUIStyle directoryName, directoryInfo, directoryCell, directoryKey, directoryDarkKey;
        private GUIStyle directorySearch, directoryHint, directoryStatus;
        private int directorySession;

        private void DrawDirectory(float width, float height)
        {
            directoryName ??= Style(15, FontStyle.Bold, Night);
            directoryInfo ??= Style(13, FontStyle.Normal, Pencil);
            directoryCell ??= Centered(15, Night);
            directoryKey ??= Centered(14, Cream);
            directoryDarkKey ??= Centered(14, Night);
            directoryHint ??= Style(14, FontStyle.Normal, Pencil);
            directoryStatus ??= new GUIStyle(Style(14, FontStyle.Normal, Night)) { wordWrap = true };
            directorySearch ??= new GUIStyle(Style(15, FontStyle.Normal, Night))
            {
                clipping = TextClipping.Clip, alignment = TextAnchor.MiddleLeft
            };

            var e = Event.current;
            if (e.type == EventType.Repaint)
                Paint(new Rect(0, 0, width, height), new Color(0.025f, 0.065f, 0.08f, 0.6f));
            float scale = Mathf.Min(1f, (width - 26f) / DirectoryWidth, (height - 26f) / DirectoryHeight);
            GUI.matrix *= Matrix4x4.TRS(new Vector3((width - DirectoryWidth * scale) * 0.5f,
                (height - DirectoryHeight * scale) * 0.5f, 0), Quaternion.identity, Vector3.one * scale);
            var panel = new Rect(0, 0, DirectoryWidth, DirectoryHeight);
            Rounded(panel, Night, 12);
            Rounded(new Rect(7, 61, 900, 518), ScreenPaper, 7);
            if (e.type == EventType.Repaint) DrawStoreIcon(26, 20);
            GUI.Label(new Rect(68, 10, 310, 42), "Shop directory", title);
            GUI.Label(new Rect(643, 15, 148, 30), $"Day {mall.Day}    /    Paused", caption);
            if (DirectoryButton(new Rect(799, 14, 87, 33), "Close", Tile, Occupied, directoryKey))
            {
                GUI.FocusControl(null);
                mall.CloseDirectory();
                return;
            }

            bool catalogue = mall.CatalogueOpen;
            if (FilterButton(new Rect(24, 76, 134, 38), "Leased shops", !catalogue))
                mall.FilterDirectory(mall.DirectoryQuery, false, mall.PartsOnly);
            if (FilterButton(new Rect(164, 76, 123, 38), "All types", catalogue))
                mall.FilterDirectory(mall.DirectoryQuery, true, mall.PartsOnly);
            if (FilterButton(new Rect(763, 76, 125, 38), "Parts only", mall.PartsOnly))
                mall.FilterDirectory(mall.DirectoryQuery, mall.CatalogueOpen, !mall.PartsOnly);
            DrawDirectorySearch();

            if (e.type == EventType.ScrollWheel && panel.Contains(e.mousePosition))
            {
                mall.SetDirectoryPage(mall.DirectoryPage + (e.delta.y > 0 ? 1 : -1));
                e.Use();
            }
            if (e.type == EventType.KeyDown && e.keyCode is KeyCode.PageDown or KeyCode.PageUp)
            {
                mall.SetDirectoryPage(mall.DirectoryPage + (e.keyCode == KeyCode.PageDown ? 1 : -1));
                e.Use();
            }

            catalogue = mall.CatalogueOpen;
            Paint(new Rect(8, 128, 898, 34), Soft);
            DrawDirectoryHeader(23, 257, "Shop", DirectorySort.Name, true);
            if (catalogue)
            {
                DrawDirectoryHeader(295, 76, "Tier", DirectorySort.Tier);
                DrawDirectoryHeader(369, 100, "Demand", DirectorySort.Demand);
                GUI.Label(new Rect(488, 128, 265, 34), "Availability", directoryName);
            }
            else
            {
                DrawDirectoryHeader(296, 81, "Block", DirectorySort.Block);
                DrawDirectoryHeader(377, 98, "Your cut", DirectorySort.Cut);
                DrawDirectoryHeader(475, 86, "Visits", DirectorySort.Visits);
                DrawDirectoryHeader(561, 94, "Sales", DirectorySort.Sales);
                DrawDirectoryHeader(655, 108, "Refusals", DirectorySort.Refusals);
            }

            int count = mall.DirectoryResults.Count;
            int start = mall.DirectoryPage * MallPrototype.DirectoryPageSize;
            int end = Mathf.Min(start + MallPrototype.DirectoryPageSize, count);
            for (int i = start; i < end; i++)
            {
                var item = mall.DirectoryResults[i];
                float top = 162 + (i - start) * 45;
                var row = new Rect(8, top, 898, 45);
                bool over = row.Contains(e.mousePosition);
                Paint(row, over ? new Color(0.85f, 0.94f, 0.88f) : (i % 2 == 0 ? Color.white : ScreenPaper));
                GUI.Label(new Rect(30, top + 2, 267, 22), item.Shop.ShopName, directoryName);
                GUI.Label(new Rect(30, top + 22, 267, 19), item.Detail, directoryInfo);
                var button = new Rect(780, top + 7, 107, 31);
                if (catalogue)
                {
                    var tierBox = new Rect(299, top + 9, 68, 27);
                    Rounded(tierBox, mall.BannerColor(item.Shop.Kind), 5);
                    GUI.Label(tierBox, $"Tier {item.Tier}", item.Tier < 3 ? directoryKey : directoryDarkKey);
                    GUI.Label(new Rect(369, top, 100, 45), item.Demand.ToString(), directoryCell);
                    GUI.Label(new Rect(488, top, 275, 45), item.Status, directoryStatus);
                    if (mall.CanFocusDirectoryShop(item.Shop.Kind))
                    {
                        bool focused = mall.RecruitmentFocus == item.Shop.Kind;
                        if (FilterButton(button, focused ? "Focused" : "Recruit", focused))
                            mall.SetRecruitmentFocus(focused ? (ShopKind?)null : item.Shop.Kind);
                    }
                }
                else
                {
                    if (DirectoryButton(new Rect(306, top + 9, 61, 27), item.Block, Soft, Mint, directoryDarkKey))
                    {
                        string filter = mall.DirectoryQuery == item.Block ? "" : item.Block;
                        mall.FilterDirectory(filter, false, mall.PartsOnly);
                        GUI.FocusControl(null);
                        return;
                    }
                    GUI.Label(new Rect(377, top, 98, 45), $"{item.Tenant.AgreedShare}%", directoryCell);
                    GUI.Label(new Rect(475, top, 86, 45), item.Shop.VisitorCount.ToString(), directoryCell);
                    GUI.Label(new Rect(561, top, 94, 45), item.Shop.CompletedSales.ToString(), directoryCell);
                    GUI.Label(new Rect(655, top, 108, 45), item.Shop.PriceWalkouts.ToString(), directoryCell);
                    if (mall.Progression.MinimapBuilt && DirectoryButton(button, "Track", Sea, Night, directoryKey))
                    {
                        GUI.FocusControl(null);
                        mall.TrackDirectoryShop(item.Tenant);
                        return;
                    }
                }
            }
            if (count == 0)
            {
                bool empty = !catalogue && mall.OpenShops == 0;
                GUI.Label(new Rect(30, 275, 854, 42), empty ? "No shops leased yet" : "No matches", directoryCell);
                if (FilterButton(new Rect(346, 325, 222, 38), !catalogue ? "Search all shop types" : "Clear filters", true))
                    mall.FilterDirectory(catalogue ? "" : mall.DirectoryQuery, true, false);
            }

            Paint(new Rect(24, 522, 864, 1), Soft);
            string range = count == 0 ? "0 results" : $"{start + 1}–{end} of {count}";
            GUI.Label(new Rect(29, 531, 124, 38), range, directoryName);
            string hint = catalogue
                ? !mall.Progression.AnalystHired ? "Hire an analyst to focus recruitment." :
                    mall.RecruitmentPaused ? "New offers are paused." : "Recruit sets your preferred shop type."
                : mall.Progression.MinimapBuilt ? "Click a block to filter shops." : "Build the mall map to track shops.";
            GUI.Label(new Rect(155, 531, 333, 38), hint, directoryHint);
            DrawDirectoryPages();
        }

        private void DrawDirectorySearch()
        {
            var query = mall.DirectoryQuery;
            var box = new Rect(302, 76, 449, 38);
            bool focused = GUI.GetNameOfFocusedControl() == SearchControl;
            Rounded(box, focused ? Sea : Soft, 7);
            Rounded(new Rect(304, 78, 445, 34), Color.white, 6);
            var input = new Rect(317, 78, 364, 34);
            GUI.SetNextControlName(SearchControl);
            var text = GUI.TextField(input, query, 42, directorySearch);
            if (directorySession != mall.DirectorySession && Event.current.type == EventType.Repaint)
            {
                directorySession = mall.DirectorySession;
                GUI.FocusControl(SearchControl);
            }
            if (text != query) mall.FilterDirectory(text, mall.CatalogueOpen, mall.PartsOnly);
            if (text.Length == 0)
                GUI.Label(new Rect(320, 78, 422, 34), mall.CatalogueOpen ?
                    "Search shops, categories or parts" : "Search shops, owners, parts or blocks", directoryHint);
            else if (DirectoryButton(new Rect(685, 81, 60, 28), "Clear", Soft, Mint, directoryDarkKey))
            {
                GUI.FocusControl(null);
                mall.FilterDirectory("", mall.CatalogueOpen, mall.PartsOnly);
            }
        }

        private void DrawDirectoryHeader(float x, float w, string name, DirectorySort order, bool left = false)
        {
            var rect = new Rect(x, 128, w, 34);
            bool current = mall.DirectoryOrder == order;
            if (rect.Contains(Event.current.mousePosition)) Paint(rect, Mint);
            var text = left ? new Rect(x + 7, 128, w - 7, 34) : rect;
            GUI.Label(text, name + (current ? (mall.DirectoryDescending ? "  ▼" : "  ▲") : ""),
                left ? directoryName : directoryDarkKey);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) mall.SortDirectory(order);
        }

        private void DrawDirectoryPages()
        {
            int pages = mall.DirectoryPages;
            if (pages < 2) return;
            int page = mall.DirectoryPage;
            int first = Mathf.Clamp(page - 2, 0, Mathf.Max(0, pages - 5));
            int count = Mathf.Min(5, pages);
            float x = 888 - 156 - count * 40;
            if (page > 0 && FilterButton(new Rect(x, 534, 84, 32), "Previous", false))
                mall.SetDirectoryPage(page - 1);
            for (int i = 0; i < count; i++)
            {
                int index = first + i;
                if (FilterButton(new Rect(x + 90 + 40 * i, 534, 34, 32), (index + 1).ToString(), index == page))
                    mall.SetDirectoryPage(index);
            }
            if (page + 1 < pages && FilterButton(new Rect(822, 534, 66, 32), "Next", false))
                mall.SetDirectoryPage(page + 1);
        }

        private bool FilterButton(Rect rect, string text, bool selected) =>
            selected ? DirectoryButton(rect, text, Sea, Night, directoryKey)
                : DirectoryButton(rect, text, Soft, Mint, directoryDarkKey);

        private static bool DirectoryButton(Rect rect, string text, Color normal, Color hover, GUIStyle label)
        {
            Rounded(rect, rect.Contains(Event.current.mousePosition) ? hover : normal, 6);
            GUI.Label(rect, text, label);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }
}

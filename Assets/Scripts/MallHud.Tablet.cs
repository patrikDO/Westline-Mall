using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private const float DeviceWidth = 902, DeviceHeight = 558;
        private static readonly Color ScreenPaper = new(0.95f, 0.955f, 0.91f);
        private static readonly Color Sea = new(0.09f, 0.39f, 0.36f);
        private static readonly Color Soft = new(0.83f, 0.89f, 0.85f);
        private static readonly Color Pencil = new(0.29f, 0.39f, 0.40f);
        private static readonly ShopKind[] Supplies =
        {
            ShopKind.Pantry, ShopKind.Jeweler, ShopKind.HomeGoods, ShopKind.Electronics,
            ShopKind.Marketing, ShopKind.Components, ShopKind.Security, ShopKind.Hardware,
            ShopKind.LiftEquipment, ShopKind.Warehouse, ShopKind.Robotics, ShopKind.Apparel
        };
        private GUIStyle deviceTitle, deviceText, deviceNote, keyLight, keyDark, deviceSmall, blockText, itemHeader;
        private enum TabletPage { Map, Items, Waypoints, Patrols, Nights, Charms, Lunch, Tickets, Post, Rally, Missions, Leases }
        private static readonly Color AlphaBlue = new(.40f,.77f,1f), BravoGreen = new(.39f,.93f,.67f);
        private static readonly Color DangerRed = new(1f,.33f,.26f);
        private TabletPage page;
        private int itemGroup, chosenItem;
        private Vector2Int mapFocus, selectedBlock;
        private readonly System.Collections.Generic.Dictionary<Vector2Int, int> vacanciesByBlock = new();
        private int tabletSession = -1;

        private static void Rounded(Rect rect, Color color, float radius)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        private bool DeviceKey(Rect rect, string label, bool primary = false, bool onDark = false, bool enabled = true)
        {
            bool over = enabled && rect.Contains(Event.current.mousePosition);
            var fill = !enabled ? Soft : primary ? (over ? Tile : Sea) :
                onDark ? (over ? Occupied : Tile) : (over ? Mint : Soft);
            Rounded(rect, fill, 7);
            GUI.Label(rect, label, enabled && (onDark || primary) ? keyLight : keyDark);
            return enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void DrawTablet(float width, float height)
        {
            deviceTitle ??= Style(26, FontStyle.Bold, Night);
            deviceText ??= Style(15, FontStyle.Bold, Night);
            deviceNote ??= new GUIStyle(Style(14, FontStyle.Normal, Pencil)) { wordWrap = true };
            deviceSmall ??= Style(12, FontStyle.Bold, Sea);
            itemHeader ??= new GUIStyle(Style(21, FontStyle.Bold, Night)) { wordWrap = true };
            keyDark ??= Centered(14, Night);
            keyLight ??= Centered(14, Cream);
            blockText ??= Centered(17, Cream);

            if (tabletSession != mall.TabletSession)
            {
                quotedPads = 0;
                tabletSession = mall.TabletSession;
                mapFocus = selectedBlock = mall.MapCellAt(mall.PlayerPosition);
                if (!mall.HasBuiltSection(mapFocus)) mapFocus = selectedBlock = Vector2Int.zero;
                if (mall.PatrolRequested) page = TabletPage.Patrols;
                if (mall.CharmsRequested) page = TabletPage.Charms;
                if (mall.LunchRequested)
                {
                    page = TabletPage.Lunch;
                    foodColumn = mall.ReviewRequested;
                }
                if (mall.DeliveryRequested) page=TabletPage.Post;
                if (mall.PrizeOffered) page=TabletPage.Missions;
                if (mall.Invaded || mall.TillActive) page=TabletPage.Nights;
                if (page == TabletPage.Patrols && mapFocus == MallLayout.OfficeGrid)
                    mapFocus = selectedBlock = mall.Alpha?.Sector ?? Vector2Int.zero;
                if (itemGroup == 0 && mall.EquippedGadget is { } equipped) chosenItem = (int)equipped;
            }
            if (Event.current.type == EventType.Repaint)
                Paint(new Rect(0, 0, width, height), new Color(0.02f, 0.07f, 0.09f, 0.6f));
            float scale = Mathf.Min(1f, (width - 26f) / DeviceWidth, (height - 26f) / DeviceHeight);
            GUI.matrix *= Matrix4x4.TRS(new Vector3((width - DeviceWidth * scale) / 2, (height - DeviceHeight * scale) / 2, 0),
                Quaternion.identity, new Vector3(scale, scale, 1f));

            if (page != TabletPage.Map || selectedBlock != quoteBlock) quotedPads = 0;
            Rounded(new Rect(4, 7, 902, 558), new Color(0, 0, 0, 0.27f), 34);
            Rounded(new Rect(0, 0, 902, 558), Occupied, 32);
            Rounded(new Rect(3, 3, 896, 552), new Color(0.033f, 0.065f, 0.074f), 30);
            Rounded(new Rect(19, 20, 864, 518), Night, 16);
            Rounded(new Rect(187, 20, 696, 518), ScreenPaper, 16);
            Rounded(new Rect(187, 20, 24, 518), ScreenPaper, 0);
            Rounded(new Rect(447, 6, 8, 8), Tile, 4);
            Rounded(new Rect(450, 7, 3, 3), Muted, 1);
            Rounded(new Rect(394, 545, 114, 5), Occupied, 3);
            if (Event.current.type == EventType.Repaint) DrawStoreIcon(38, 50);
            GUI.Label(new Rect(75, 45, 108, 31), "Westline", action);
            bool coordinator = mall.Progression.CoordinatorHired;
            if (!coordinator) GUI.Label(new Rect(38, 91, 125, 25), "MANAGER", caption);
            float row = coordinator ? 80f : 109f;
            void Tab(TabletPage tab) { Sidebar(tab, row); row += mall.Progression.Tier >= 4 ? 29f : 32f; }
            Tab(TabletPage.Map);
            if (mall.Progression.Tier >= 3) Tab(TabletPage.Missions);
            else if (page == TabletPage.Missions) page = TabletPage.Map;
            if (coordinator) Tab(TabletPage.Leases);
            else if (page == TabletPage.Leases) page = TabletPage.Map;
            Tab(TabletPage.Items);
            Tab(TabletPage.Rally);
            if (mall.Progression.MinimapBuilt) Tab(TabletPage.Waypoints);
            else if (page == TabletPage.Waypoints) page = TabletPage.Map;
            if (mall.Progression.Tier >= 2)
            {
                Tab(TabletPage.Lunch);
                Tab(TabletPage.Tickets);
            }
            else if (page is TabletPage.Lunch or TabletPage.Tickets) page = TabletPage.Map;
            if (mall.Progression.Tier>=3) Tab(TabletPage.Post);
            else if (page==TabletPage.Post) page=TabletPage.Map;
            if (mall.Alpha != null) Tab(TabletPage.Patrols);
            else if (page == TabletPage.Patrols) page = TabletPage.Map;
            if (mall.Progression.Tier >= 4)
            {
                Tab(TabletPage.Nights);
                Tab(TabletPage.Charms);
            }
            else if (page is TabletPage.Nights or TabletPage.Charms) page = TabletPage.Map;
            GUI.Label(new Rect(38, 433, 135, 24), $"Day {mall.Day}   /   Tier {mall.Progression.Tier}", caption);
            GUI.Label(new Rect(38, 462, 140, 25), MallPrototype.Money(mall.CashCents), action);
            GUI.Label(new Rect(38, 496, 132, 20), "TIME PAUSED", caption);
            GUI.Label(new Rect(216, 39, 370, 40), page == TabletPage.Map ? "Mall map" : page == TabletPage.Rally ? "Stamp Rally" : page.ToString(), deviceTitle);
            if (DeviceKey(new Rect(763, 42, 94, 34), "Close"))
            {
                mall.CloseTablet();
                return;
            }
            if (page == TabletPage.Missions) DrawMissions();
            else if (page == TabletPage.Leases) DrawTabletLeases();
            else if (page == TabletPage.Rally) DrawRally();
            else if (page == TabletPage.Post) DrawPost();
            else if (page == TabletPage.Lunch) DrawLunchCard();
            else if (page == TabletPage.Tickets) DrawTickets();
            else if (page == TabletPage.Items) DrawTabletItems();
            else if (page == TabletPage.Waypoints) DrawWaypoints();
            else if (page == TabletPage.Nights) DrawNights();
            else if (page == TabletPage.Charms) DrawCharms();
            else DrawTabletMap();
        }

        private void Sidebar(TabletPage tab, float y)
        {
            Rect rect = new(31, y, 144, mall.Progression.Tier >= 4 ? 27 : 30);
            bool active = tab == page;
            Rounded(rect, active ? Mint : rect.Contains(Event.current.mousePosition) ? Occupied : Tile, 8);
            var tint = active ? Night : Cream;
            y -= 8f;
            for (int i = 0; i < 3; i++)
            {
                if (tab == TabletPage.Missions)
                {
                    if (i==0) Rounded(new Rect(46,y+14,19,16),tint,3);
                    if (i==1) Rounded(new Rect(49,y+17,13,5),active?Mint:Tile,2);
                    if (i==2) Rounded(new Rect(51,y+25,9,2),active?Mint:Tile,1);
                }
                else if (tab == TabletPage.Leases)
                {
                    if (i == 0) Rounded(new Rect(48,y+13,16,19),tint,3);
                    else Rounded(new Rect(51,y+14+i*5,12-i*2,2),active ? Mint : Night,1);
                }
                else if (tab==TabletPage.Rally)
                {
                    if (i==0) Rounded(new Rect(52,y+13,9,11),tint,4);
                    if (i==1) Rounded(new Rect(46,y+22,21,6),tint,2);
                    if (i==2) Rounded(new Rect(45,y+30,23,2),tint,1);
                }
                else if (tab==TabletPage.Post)
                {
                    if (i==0) ParcelIcon(56,y+23,tint,active ? Mint : rect.Contains(Event.current.mousePosition) ? Occupied : Tile,1);
                }
                else if (tab == TabletPage.Tickets)
                {
                    if (i==0) Ticket(56,y+23,.88f,tint,active ? Mint : rect.Contains(Event.current.mousePosition) ? Occupied : Tile);
                }
                else if (tab == TabletPage.Nights)
                {
                    if (i == 0) Rounded(new Rect(46,y+13,20,20), tint,10);
                    if (i == 1) Rounded(new Rect(53,y+10,16,16), active ? Mint : rect.Contains(Event.current.mousePosition) ? Occupied : Tile,8);
                }
                else if (tab == TabletPage.Lunch)
                {
                    if (i == 0) Rounded(new Rect(46,y+19,21,11), tint,5);
                    if (i == 1) Rounded(new Rect(44,y+18,25,4), tint,2);
                    if (i == 2) Rounded(new Rect(51,y+29,11,3), tint,1);
                }
                else if (tab == TabletPage.Charms)
                {
                    if (i == 0) Rounded(new Rect(49,y+18,15,15), tint,5);
                    else Rounded(new Rect(46+(i-1)*14,y+13,7,9),tint,4);
                }
                else if (tab == TabletPage.Patrols) Rounded(new Rect(47 + i*3, y + 13 + i*6, 19 - i*6, 6), tint, 2);
                else if (tab == TabletPage.Waypoints) Rounded(new Rect(47 + 7 * i, y + 19 + (i == 1 ? -5 : 0), 5, 5), tint, 2);
                else if (tab == TabletPage.Items) Rounded(new Rect(47, y + 15 + i * 7, 19 - i * 2, 3), tint, 1);
                else Rounded(new Rect(47 + 7 * i, y + (i == 1 ? 16 : 13), 5, 17), tint, 1);
            }
            GUI.Label(new Rect(77, y + 5f, 94, 36), tab.ToString(), active ? deviceText : action);
            if (tab == TabletPage.Leases && mall.WaitingOffers > 0)
            {
                var badge = new Rect(146, rect.center.y-9, 20, 18);
                Rounded(badge, Brass, 5);
                GUI.Label(badge, mall.WaitingOffers.ToString(), keyDark);
            }
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                page = tab;
                if (page == TabletPage.Patrols && selectedBlock == MallLayout.OfficeGrid)
                    mapFocus = selectedBlock = mall.Alpha?.Sector ?? Vector2Int.zero;
            }
        }

        private void DrawWaypoints()
        {
            bool active = mall.TryGetMapDestination(out _, out var current);
            bool prizes = mall.HasPlayCenter;
            bool expo = mall.ClosestExpo != null;
            bool toys = mall.ToyOwner != null;
            bool zip=mall.PostOffice!=null, shuttle=mall.HasTransitLobby;
            int rows=6+((prizes ? 1 : 0)+(expo ? 1 : 0)+(toys ? 1 : 0)+(zip?1:0)+(shuttle?1:0)+(mall.Magnet?1:0)+(mall.RallyRunning?1:0)+(mall.AwakeDog?1:0)+1)/2;
            float spacing=366f/rows;
            int slot = 0;
            Route(MapDestination.None, "Off");
            Route(MapDestination.Office, "Office");
            Route(MapDestination.Payout, "Payments");
            Route(MapDestination.Security, mall.SafeActive ? "Security   ·   Safe" : "Security");
            Route(MapDestination.Robotics, mall.ServiceActive ? "Service   ·   " + mall.ServiceBlock : mall.CanChargePatch ? "Robots   ·   Charge Patch" : mall.HotSwapAvailable ? "Robots   ·   Boost Jet Fists" : "Robots");
            Route(MapDestination.Community, "Event");
            Route(MapDestination.LowTraffic, "Low traffic");
            Route(MapDestination.Leasing, "Leasing");
            Route(MapDestination.Directory, "Directory");
            Route(MapDestination.BusyBay, "Busy checkout");
            Route(MapDestination.QuietWing, "Quiet block");
            Route(MapDestination.LedgerWing, "Tracked block");
            if (prizes) Route(MapDestination.OrbitToss, "Orbit Toss");
            if (expo) Route(MapDestination.ExpoDesk, "Expo desk");
            if (toys) Route(MapDestination.ToyShop, "Pocket Parade");
            if (zip) Route(MapDestination.PostOffice,"Zip Post");
            if (shuttle) Route(MapDestination.Station,"Shuttle station");
            if (mall.Magnet) Route(MapDestination.Coins,$"Coins   ·   {mall.CoinsToday} collected");
            if (mall.RallyRunning) Route(MapDestination.Rally,"Stamp Rally");
            if (mall.AwakeDog) Route(MapDestination.Biscuit,"Biscuit");
            string offer = mall.ServiceOfferText();
            var key = new Rect(668,474,188,36);
            if (mall.ServiceActive)
            {
                bool shared = mall.Delivery != null || mall.ReviewingFood;
                string job = $"Service   ·   {mall.ServiceBlock}   ·   {mall.ServiceLeft}s";
                GUI.Label(new Rect(216,474,shared ? 230 : 434,36), shared ? job : job + "   ·   " + mall.ServiceLabel, deviceText);
                if (DeviceKey(shared ? new Rect(464,474,188,36) : key,"Hand back")) mall.HandBackService();
            }
            else if (offer != null)
            {
                GUI.Label(new Rect(216,474,434,36),offer,deviceText);
                if (DeviceKey(key,"Service run   ·   45s",true)) mall.TakeService();
            }
            else GUI.Label(new Rect(216, 474, 434, 36), mall.Delivery!=null ? "Delivering to "+current : active ? current : "No waypoint selected", deviceText);
            if (mall.Delivery!=null && DeviceKey(key,"View delivery",true)) page=TabletPage.Post;
            if (mall.ReviewingFood && mall.Delivery==null && DeviceKey(key,"View critic",true))
            {
                page=TabletPage.Lunch;
                foodColumn=true;
            }
            if (mall.NightRoute && DeviceKey(key,"View night",true)) page=TabletPage.Nights;

            void Route(MapDestination destination, string title)
            {
                bool enabled = destination == MapDestination.None || mall.TryGetMapDestination(destination, out _, out _);
                bool selected = active ? mall.TrackedDestination == destination : destination == MapDestination.None;
                if (mall.Delivery!=null || mall.NightRoute || mall.ReviewingFood) enabled=selected=false;
                if (mall.ServiceActive)
                {
                    selected = destination == MapDestination.Robotics && mall.Delivery == null &&
                        !mall.ReviewingFood && !mall.VaultActive && !mall.ModelsTracked;
                    enabled = false;
                }
                var rect = new Rect(216 + slot % 2 * 324, 98 + slot / 2 * spacing, 314, spacing - 7);
                slot++;
                Rounded(rect, selected ? Sea : !enabled ? Soft : rect.Contains(Event.current.mousePosition) ? Mint : Color.white, 7);
                GUI.Label(new Rect(rect.x + 18, rect.y, rect.width - 32, rect.height), title, selected ? action : enabled ? deviceText : deviceNote);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && enabled && !selected)
                    mall.SelectWaypoint(destination);
            }
        }

        private GUIStyle queueLight, queueDark;

        private void DrawLeaseQueue()
        {
            queueLight ??= Centered(12,Mint);
            queueDark ??= Centered(12,Night);
            for (int i=0; i<mall.FillCount; i++)
            {
                var (block, share, left) = mall.FillAt(i);
                bool active = i == 0;
                Rect card = new(354+101*i,33,95,52);
                if (selectedBlock == block)
                    Rounded(new Rect(card.x-2,card.y-2,99,56),Night,9);
                bool hover = card.Contains(Event.current.mousePosition);
                Rounded(card,active ? hover ? Tile : Sea : hover ? Mint : Soft,7);
                string state = active ? mall.FillPaused ? "Paused" : "Filling" : i == 1 ? "Next" : "Then";
                GUI.Label(new Rect(card.x,35,95,21),$"{state}  {mall.BlockId(block)}",active ? keyLight : keyDark);
                GUI.Label(new Rect(card.x,55,95,21),$"{left} left  ·  {share}%",active ? queueLight : queueDark);
                if (active)
                {
                    Rounded(new Rect(card.x+7,78,81,3),Tile,1);
                    Rounded(new Rect(card.x+7,78,81*mall.FillProgress,3),Brass,1);
                }
                if (GUI.Button(card,GUIContent.none,GUIStyle.none))
                    mapFocus = selectedBlock = block;
            }
            if (DeviceKey(new Rect(658,42,91,34),mall.FillCount > 1 ? "Stop all" : "Stop"))
                mall.StopBlockFill();
        }

        private static readonly Rect BuildKiosksButton = new(673,473,184,38);
        private Vector2Int quoteBlock;
        private int quotedPads;

        private void DrawBlockOrders(string title,string shops,string guide)
        {
            var cell = selectedBlock;
            bool retail = mall.CanFillRetail(cell), court = mall.IsFoodCourt(cell);
            int index = mall.FillIndex(cell);
            int cut = index >= 0 ? mall.FillAt(index).share : mall.AdvertisedShare;
            bool full = index < 0 && mall.FillCount >= MallPrototype.MaxBlockOrders;
            bool canAdd = mall.CanManageTabletLeases && !mall.RecruitmentPaused && !full;

            GUI.Label(new(216,396,218,31), title, itemHeader);
            GUI.Label(new(217,427,216,30), shops, deviceNote);
            if (mall.Progression.MinimapBuilt)
            {
                if (DeviceKey(new(433,398,106,34),"Track block",true)) mall.GuideToBlock(cell);
                if (mall.Progression.TeleporterBuilt && DeviceKey(new(546,398,123,34),"Set teleporter"))
                {
                    if (mall.SetTeleportDestination(cell)) mall.CloseTablet();
                    return;
                }
                if (DeviceKey(new(676,398,87,34),"Pin map",mall.MapVisible) && !mall.MapVisible ||
                    DeviceKey(new(770,398,87,34),"Hide map",!mall.MapVisible) && mall.MapVisible)
                    mall.TogglePinnedMap();
                if (guide != null) GUI.Label(new(434,431,423,32),guide,deviceNote);
            }

            if (!court && !retail && mall.CourtyardCell != cell) return;
            Rounded(new(215,462,642,2),Soft,1);
            int pads = mall.UnbuiltKiosks(cell);
            int price = pads * MallPrototype.KioskConstructionPriceCents;
            string bill = MallPrototype.Money(price);
            bool afford = mall.ExpansionPermitted && mall.CashCents >= price;
            if (quoteBlock != cell || pads != quotedPads) quotedPads = 0;
            // The original button becomes Cancel. A second tap can never buy
            // a bank of kiosks, even at a low frame rate.
            if (quotedPads > 0)
            {
                GUI.Label(new(396,473,272,38),$"Build {pads} kiosk{(pads>1?"s":"")} in {mall.BlockId(cell)}?",keyDark);
                if (DeviceKey(new(216,473,176,38),$"Confirm   ·   {bill}",true,false,afford && mall.CanManageTabletLeases))
                {
                    mall.PrepareKiosks(cell,pads);
                    quotedPads = 0;
                }
                if (DeviceKey(BuildKiosksButton,"Cancel")) quotedPads = 0;
                return;
            }
            GUI.Label(new(217,471,155,22),$"Auto-fill at {cut}%",deviceText);
            string status = mall.RecruitmentPaused ? "Offers paused" : full ? "Queue full" :
                index >= 0 ? (mall.FillPaused ? "Paused" : index == 0 ? "Filling now" : $"Queue #{index+1}") :
                !mall.CanManageTabletLeases ? "On hold" : mall.FastLeasing(cell) ? "2× leasing" : "Coordinator";
            GUI.Label(new(217,492,155,20),status,deviceSmall);

            if (court)
            {
                GroupButton(ShopBayUse.Cafe, new(376,473,177,38), "stall");
                return;
            }
            if (retail) GroupButton(ShopBayUse.Retail,new(376,473,137,38),"shop");
            GroupButton(ShopBayUse.Kiosk,new(retail ? 520 : 376,473,146,38),"kiosk");
            if (pads == 0) return;
            string action = !mall.ExpansionPermitted ? "Pay overdue bills" : !afford ? $"Need {bill}" :
                $"Build {pads} kiosk{(pads>1?"s":"")}   ·   {bill}";
            if (DeviceKey(BuildKiosksButton,action,enabled:afford && mall.CanManageTabletLeases))
            {
                quotedPads = pads;
                quoteBlock = cell;
            }

            void GroupButton(ShopBayUse use,Rect rect,string noun)
            {
                var (free,queued) = mall.GroupVacancies(cell,use);
                bool on = queued > 0;
                int count = on ? queued : free;
                string label = $"{count} {noun}{(count==1?"":"s")}";
                int max = mall.GroupLimit(use);
                if (!on && free>0 && max<cut)
                {
                    DeviceKey(rect, max == 0 ? "Locked" : $"{noun}s max {max}%", enabled:false);
                    return;
                }
                bool enabled = on || canAdd && free>0;
                bool hover = enabled && rect.Contains(Event.current.mousePosition);
                Rounded(rect,on ? hover ? Tile : Sea : hover ? Mint : Soft,7);
                float x = rect.x+11, y = rect.center.y-8;
                Rounded(new(x,y,31,16),on ? Mint : enabled ? Pencil : Muted,8);
                Rounded(new(x+(on ? 17 : 2),y+2,12,12),on ? Sea : ScreenPaper,6);
                GUI.Label(new(rect.x+42,rect.y,rect.width-44,rect.height),label,on ? keyLight : keyDark);
                if (!enabled || !GUI.Button(rect,GUIContent.none,GUIStyle.none)) return;
                quotedPads = 0;
                if (on) mall.StopGroupFill(cell,use);
                else mall.StartBlockFill(cell,use);
            }
        }

        private void DrawTabletMap()
        {
            if (mapCells.Count != mall.SectionCount) RefreshMapCells();
            Vector2Int here = mall.MapCellAt(mall.PlayerPosition);
            bool patrol = page == TabletPage.Patrols;
            bool leasing = !patrol && mall.Progression.CoordinatorHired;
            if (leasing) mall.CountFreeStorefronts(vacanciesByBlock);
            if (leasing && mall.Filling) DrawLeaseQueue();
            bool guide = mall.TryGetMapDestination(out var destination, out var label) && !patrol;
            if (guide) UpdateMapRoute(here, mall.MapCellAt(destination));
            else if (hasRouteCalculation) { hasRouteCalculation = false; routeCells.Clear(); }

            Rect field = new(214, 96, 643, 292);
            Rounded(field, Soft, 11);
            GUI.Label(new Rect(230, 103, 170, 22), "NORTH", deviceSmall);
            if (patrol)
            {
                Rounded(new Rect(324, 108, 11, 11), DangerRed, 3);
                GUI.Label(new Rect(342, 101, 158, 25), "Active threat", deviceSmall);
                GUI.Label(new Rect(495, 101, 180, 25), "Select a patrol block", deviceSmall);
            }
            if (leasing)
            {
                Rounded(new Rect(324, 108, 11, 11), Sea, 5);
                GUI.Label(new Rect(342, 101, 164, 25), "Vacancies", deviceSmall);
                if (mall.ModelWins > 0)
                {
                    Rounded(new Rect(571,110,17,6),Brass,2);
                    GUI.Label(new Rect(594,101,111,25),"2× leasing",deviceSmall);
                }
            }
            Rounded(new Rect(709, 108, 11, 11), Brass, 5);
            GUI.Label(new Rect(727, 101, 121, 25), "Your location", deviceSmall);
            int cols = Mathf.Min(11, mapEast - mapWest + 1), rows = Mathf.Min(5, mapNorth - mapSouth + 1);
            int west = Mathf.Clamp(mapFocus.x - cols / 2, mapWest, mapEast - cols + 1);
            int south = Mathf.Clamp(mapFocus.y - rows / 2, mapSouth, mapNorth - rows + 1);
            float tile = Mathf.Min(115f, 570f / cols, 238f / rows);
            Vector2 At(Vector2Int c) => field.center + new Vector2((c.x - west - (cols - 1) / 2f) * tile,
                (south + (rows - 1) / 2f - c.y) * tile + 9f);
            bool Visible(Vector2Int c) => c.x >= west && c.x < west + cols && c.y >= south && c.y < south + rows;
            if (Event.current.type == EventType.Repaint)
            {
                for (int i = 0; i < 30; i++)
                    for (int j = 0; j < 12; j++)
                        Paint(new Rect(field.x + 30 + i * 20, field.y + 37 + j * 20, 2, 2), new Color(0.73f,0.81f,0.77f));
                foreach (var cell in mapCells)
                {
                    if (!Visible(cell)) continue;
                    foreach (var d in OfficeLinks)
                    {
                        var neighbor = cell + d;
                        if (!mapCells.Contains(neighbor) || !Visible(neighbor)) continue;
                        var a = At(cell);
                        var b = At(neighbor);
                        Paint(new Rect(Vector2.Min(a,b) - Vector2.one * 3, Vector2.Max(a,b) - Vector2.Min(a,b) + Vector2.one * 6),
                            routeCells.Contains(cell) && routeCells.Contains(neighbor) ? Sea : Muted);
                    }
                }
            }
            foreach (var cell in mapCells)
            {
                if (!Visible(cell)) continue;
                Vector2 p = At(cell);
                float side = tile - 11;
                var r = new Rect(p.x - side/2, p.y - side/2, side, side);
                bool over = r.Contains(Event.current.mousePosition);
                if (cell == selectedBlock || over)
                    Rounded(new Rect(r.x-3,r.y-3,side+6,side+6), over ? Cream : Sea, 9);
                bool office = cell == MallLayout.OfficeGrid;
                Rounded(r, office ? new Color(0.24f,0.34f,0.50f) : cell == selectedBlock ? Sea : Tile, 6);
                GUI.Label(new Rect(r.x, r.y - (side > 76 ? 11 : 0), side, side),
                    office && side < 76 ? "HQ" : mall.BlockId(cell), side > 47 ? blockText : keyLight);
                if (side > 76 && !office)
                    GUI.Label(new Rect(r.x, p.y + 4, side, 23), mall.BlockName(cell), keyLight);
                if (leasing && vacanciesByBlock.ContainsKey(cell))
                {
                    int order = mall.FillIndex(cell);
                    if (order >= 0)
                    {
                        Rounded(new Rect(r.x-6,r.y-6,19,19),Night,9);
                        Rounded(new Rect(r.x-5,r.y-5,17,17),order==0 ? Mint : Color.white,8);
                        GUI.Label(new Rect(r.x-6,r.y-7,19,20),(order+1).ToString(),queueDark);
                    }
                    else
                    {
                        Rounded(new Rect(r.x-4,r.y-4,17,17),Color.white,8);
                        Rounded(new Rect(r.x-1,r.y-1,11,11),Sea,5);
                    }
                    if (mall.FastLeasing(cell))
                        Rounded(new Rect(r.center.x-9,r.yMax-5,18,4),Brass,2);
                }
                if (cell == here)
                {
                    Rounded(new Rect(r.xMax - 13, r.y - 4, 17, 17), Night, 8);
                    Rounded(new Rect(r.xMax - 10, r.y - 1, 11, 11), Brass, 5);
                }
                if (patrol)
                {
                    GuardBadge(mall.PatrolPosition, "A", AlphaBlue, 0);
                    GuardBadge(mall.ReliefPosition, "B", BravoGreen, 1);
                    GuardBadge(mall.ResponderPosition, "+", Brass, 2);
                    if (mall.DangerIn(cell))
                    {
                        Rounded(new Rect(r.x - 3, r.y - 5, 18, 18), DangerRed, 6);
                        GUI.Label(new Rect(r.x - 3, r.y - 6, 18, 18), "!", keyDark);
                    }
                }
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) selectedBlock = cell;

                void GuardBadge(Vector3? position, string letter, Color color, int slot)
                {
                    if (position == null || mall.MapCellAt(position.Value) != cell) return;
                    float x = r.center.x + (slot - 1) * Mathf.Min(19f, side * .41f) - 8f;
                    Rounded(new Rect(x-1, r.yMax - 10, 18, 18), Night, 6);
                    Rounded(new Rect(x, r.yMax - 9, 16, 16), color, 5);
                    GUI.Label(new Rect(x, r.yMax - 10, 16, 17), letter, keyDark);
                }
            }

            if (west > mapWest && DeviceKey(new Rect(218, 231, 30, 36), "<")) mapFocus.x = west + cols/2 - 1;
            if (west + cols <= mapEast && DeviceKey(new Rect(823, 231, 30, 36), ">")) mapFocus.x = west + cols/2 + 1;
            if (south > mapSouth && DeviceKey(new Rect(516, 360, 38, 25), "S")) mapFocus.y = south + rows/2 - 1;
            if (south + rows <= mapNorth && DeviceKey(new Rect(516, 99, 38, 25), "N")) mapFocus.y = south + rows/2 + 1;
            bool live = mall.Progression.MinimapBuilt;
            string title = selectedBlock == MallLayout.OfficeGrid ? "Administration" :
                $"{mall.BlockId(selectedBlock)}   /   {mall.BlockName(selectedBlock)}";
            if (patrol)
            {
                DrawPatrolControls(title);
                return;
            }
            string shops = selectedBlock == MallLayout.OfficeGrid ? "Leasing and staff" : $"{mall.ShopsInBlock(selectedBlock)} leased";
            if (leasing)
            {
                if (vacanciesByBlock.TryGetValue(selectedBlock,out int vacant)) shops += $"  /  {vacant} vacant";
                DrawBlockOrders(title,shops,guide ? label : null);
                return;
            }
            GUI.Label(new Rect(216, 399, 310, 28), title, itemHeader);
            GUI.Label(new Rect(217, 430, 213, 31), shops, deviceNote);
            if (live)
            {
                if (DeviceKey(new Rect(587, 406, 127, 38), "Track block", true)) mall.GuideToBlock(selectedBlock);
                if (mall.Progression.TeleporterBuilt && DeviceKey(new Rect(723, 406, 133, 38), "Set teleporter"))
                {
                    if (mall.SetTeleportDestination(selectedBlock)) mall.CloseTablet();
                    return;
                }
                if (DeviceKey(new Rect(216, 473, 105, 37), "Pin map", mall.MapVisible) && !mall.MapVisible ||
                    DeviceKey(new Rect(327, 473, 105, 37), "Hide map", !mall.MapVisible) && mall.MapVisible)
                    mall.TogglePinnedMap();
                GUI.Label(new Rect(452, 469, 404, 44), guide ? label : "No waypoint selected", deviceNote);
            }
            else GUI.Label(new Rect(217, 472, 610, 40), "Build the Tier 2 mall map to pin directions while walking.", deviceNote);
        }

        private void DrawPatrolControls(string title)
        {
            bool canPost = selectedBlock != MallLayout.OfficeGrid;
            GUI.Label(new Rect(216,395,320,28),title,itemHeader);
            string incident = mall.IncidentAt(selectedBlock);
            string note = !canPost ? "Choose a public block" : incident ?? $"{mall.ShopsInBlock(selectedBlock)} leased";
            GUI.Label(new Rect(540,395,175,28),note,deviceText);
            if (incident != null && mall.Phase == MallPrototype.DayPhase.Trading)
            {
                bool assigned = mall.IsCovered(selectedBlock);
                bool ready = !assigned && mall.GuardAvailable;
                if (DeviceKey(new Rect(709,393,148,31),assigned ? "Dispatched" :
                    ready ? "Send guard" : "Guards busy",true,enabled:ready))
                    mall.SendPatrol(selectedBlock);
            }
            Row(mall.Alpha, false, 430);
            if (mall.Bravo != null) Row(mall.Bravo, true, 476);
            else GUI.Label(new Rect(218,474,630,40), "Second patrol  ·  Hire a relief guard at Security", deviceNote);

            void Row(MallGuard officer, bool relief, float y)
            {
                if (officer == null) return;
                string sector = mall.BlockId(officer.Sector);
                var cell = mall.MapCellAt(officer.Position);
                bool moving = officer.OnDuty && officer.Available && cell != officer.Sector;
                string status = !officer.OnDuty ? "Recovering" :
                    officer.Pursuing ? "Chasing thief" : officer.Responding ? "Responding" :
                    officer.Assignment != null ? "Checking report" :
                    moving ? (officer.Posted ? $"Heading to post {sector}" : $"Heading to {sector}") : "Patrolling";
                Rounded(new Rect(216,y,32,35),relief ? BravoGreen : AlphaBlue,7);
                GUI.Label(new Rect(216,y,32,35),relief ? "B":"A",keyDark);
                GUI.Label(new Rect(259,y,133,35),$"{(relief ? "Bravo" : "Alpha")}  /  {mall.BlockId(cell)}",deviceText);
                GUI.Label(new Rect(390,y,176,35),officer.Posted && !moving ? $"{status}  ·  Post {sector}" : status,deviceNote);
                bool here = officer.Posted && officer.Sector == selectedBlock;
                if (DeviceKey(new Rect(574,y,178,35),canPost ? $"Post at {mall.BlockId(selectedBlock)}" : "Post here",
                    here,enabled:canPost) && !here) mall.PostGuard(relief,selectedBlock);
                if (DeviceKey(new Rect(760,y,96,35),"Roam",!officer.Posted) && officer.Posted)
                    mall.PostGuard(relief,null);
            }
        }

        private void DrawTabletItems()
        {
            Category(0, "Gadgets");
            Category(1, "Parts");
            Category(2, "Upgrades");
            int count = itemGroup == 0 ? MallPrototype.GadgetCount : itemGroup == 1 ? Supplies.Length : 8;
            float stride = Mathf.Min(46, 369f / count);
            for (int i = 0; i < count; i++)
            {
                var entry = Item(i);
                var rect = new Rect(215, 144 + i * stride, 324, stride - 3);
                bool active = chosenItem == i;
                Rounded(rect, active ? Sea : rect.Contains(Event.current.mousePosition) ? Mint : Soft, 6);
                GUI.Label(new Rect(rect.x + 12, rect.y, 185, rect.height), entry.name, active ? action : deviceText);
                string status = entry.owned ? "Unlocked" : "Locked";
                if (itemGroup == 0 && mall.EquippedGadget == (PrototypeRecipe)i) status = "Equipped";
                GUI.Label(new Rect(rect.x + 220, rect.y, 98, rect.height), status, active ? keyLight : keyDark);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) chosenItem = i;
            }
            var current = Item(chosenItem);
            Rounded(new Rect(556, 144, 300, 367), Color.white, 12);
            bool loan=mall.Invaded && itemGroup==0 && chosenItem==(int)PrototypeRecipe.Pulse && !current.owned;
            GUI.Label(new Rect(577, 162, 248, 24), $"TIER {current.tier}   /   {(loan ? "ON LOAN" : current.owned ? "UNLOCKED" : "LOCKED")}", deviceSmall);
            GUI.Label(new Rect(577, 189, 257, 50), current.name, itemHeader);
            GUI.Label(new Rect(577, 241, 254, 55), current.info, deviceNote);
            if (itemGroup == 0)
            {
                var item = (PrototypeRecipe)chosenItem;
                var plan = MallProgression.Recipe(item);
                if (current.owned)
                {
                    if (item == PrototypeRecipe.GuardRadio && mall.Progression.Tier >= 4)
                    {
                        bool open = mall.Phase == MallPrototype.DayPhase.Trading;
                        string state = !mall.PatchInstalled ? "Locked" : mall.PatchShield ? "Shield up" :
                            mall.PatchReady ? "Charged" : "Empty";
                        GUI.Label(new Rect(577,309,260,26),$"{mall.PatchName}   ·   {state}",deviceText);
                        GUI.Label(new Rect(577,337,252,58), !mall.PatchInstalled ?
                            "Defend one block in Floor Models to unlock a rescue drone." :
                            mall.PatchShield ? "Shield active for three seconds." :
                            !mall.PatchReady ? "Recalibrate a faulty robot yourself to charge the drone." :
                            !open ? "On standby until the mall opens." :
                            $"Rescues you at 30 HP. One charge heals {mall.PatchHeal} HP and shocks enemies within {mall.PatchRange} m.",deviceNote);
                        var button = new Rect(577,399,258,34);
                        if (!mall.PatchInstalled)
                        {
                            if (DeviceKey(button,"View missions")) page = TabletPage.Missions;
                        }
                        else if (mall.PatchReady && open)
                        {
                            bool ready = mall.CanSendPatch;
                            if (DeviceKey(button,ready ? "Use charge now" : "Auto rescue",ready,false,ready) &&
                                mall.SendPatch()) return;
                        }
                        else if (mall.CanChargePatch && !mall.NightActive && !mall.ReviewingFood &&
                            mall.Delivery == null && !mall.ModelsTracked &&
                            DeviceKey(button,"Track faulty robot"))
                        {
                            mall.SelectWaypoint(MapDestination.Robotics);
                            page = TabletPage.Map;
                        }
                    }
                    if (item == PrototypeRecipe.Mesmerizer)
                    {
                        GUI.Label(new Rect(577, 309, 252, 24), "50% lease · Full payout", deviceText);
                        GUI.Label(new Rect(577,333,252,40),"Shoppers spend their remaining budget at the nearest open shop.",deviceNote);
                        if (mall.ModelWins >= MallPrototype.WarrantyBlocks)
                            GUI.Label(new Rect(577,373,255,22),"Warranty seller   ·   Steal shield",deviceText);
                        if (mall.BetaWaveUnlocked)
                            GUI.Label(new Rect(577, 393, 252, 24), $"Beta Wave · {MallPrototype.BetaWaveRadius} m on impact", deviceText);
                    }
                    if (item==PrototypeRecipe.Stim)
                    {
                        GUI.Label(new Rect(577,309,260,26),mall.GoldDose ? "Gold Shock Dose" :
                            mall.ShockDose ? "Shock Dose" : "Shock Dose   ·   Locked",deviceText);
                        GUI.Label(new Rect(577,337,252,58),mall.ShockDose ?
                            $"Each dose hits enemies within {mall.DoseRange} m for {mall.DoseDamage} damage." :
                            "Clear an Outbreak to add a shockwave to every dose.",deviceNote);
                        if (DeviceKey(new Rect(577,399,258,34),"View Outbreak"))
                        {
                            page=TabletPage.Missions;
                            mission=Mission.Outbreak;
                        }
                    }
                    if (item==PrototypeRecipe.BeatBox) DrawBeatDetails(true);
                    if (item==PrototypeRecipe.Whistle) DogCard(true);
                    if (item==PrototypeRecipe.Grapple)
                    {
                        GUI.Label(new Rect(577,309,260,26),mall.LiveWire ? $"{mall.WireName}   ·   {mall.WireDamage} dmg" :
                            "Live Wire   ·   Locked",deviceText);
                        GUI.Label(new Rect(577,337,252,58),mall.LiveWire ?
                            "Line up enemies and right-click. Hit two or more to recharge faster." :
                            "Win a Flash Sale to electrify the grapple.",deviceNote);
                        if (mall.Progression.Tier>=3 && DeviceKey(new Rect(577,399,258,34),mall.LiveWire && !mall.GoldWire ?
                            $"Gold   ·   {mall.WireWins}/3 different finales" : "View Flash Sale"))
                        {
                            mission = Mission.Flash;
                            page = TabletPage.Missions;
                        }
                    }
                    if (item==PrototypeRecipe.Teleporter)
                    {
                        GUI.Label(new Rect(577,309,260,26),mall.SpecialDelivery ?
                            $"{mall.FreightName}   ·   {mall.FreightRadius} m" : "Special Delivery",deviceText);
                        GUI.Label(new Rect(577,339,254,58),mall.SpecialDelivery ?
                            $"Right-click an enemy to drop a crate for {mall.FreightDamage} damage. Stops boss slams." :
                            $"Defend {MallPrototype.FreightBlocks} blocks to drop crates on enemies.   {mall.ModelWins}/{MallPrototype.FreightBlocks}",deviceNote);
                        if (!mall.GoldFreight && DeviceKey(new Rect(577,399,258,34),mall.SpecialDelivery ?
                            $"Gold Delivery   ·   {mall.ModelWins}/{MallPrototype.GoldFreightBlocks} blocks" : "View missions"))
                            page=TabletPage.Missions;
                    }
                    if (item==PrototypeRecipe.QuackPack)
                    {
                        GUI.Label(new Rect(577,309,260,26),mall.BowlName,deviceText);
                        GUI.Label(new Rect(577,339,254,58),!mall.Duckpin ?
                            $"Defend {MallPrototype.DuckpinBlocks} blocks to bowl through enemies.   {mall.ModelWins}/{MallPrototype.DuckpinBlocks}" :
                            "Right-click to bowl. Bank off walls for more damage. Three KOs refill both duck powers and Jet Fists.",deviceNote);
                        if (!mall.GoldenDuck && DeviceKey(new Rect(577,399,258,34),mall.Duckpin ?
                            $"Gold Duckpin   ·   {mall.ModelWins}/{MallPrototype.GoldenDuckBlocks} blocks" : "View missions"))
                            page=TabletPage.Missions;
                    }
                    if (item==PrototypeRecipe.Scooter)
                    {
                        GUI.Label(new Rect(577,309,260,26),mall.GoldBumper ? "Gold bumper   ·   16 m" :
                            mall.TurboBumper ? "Turbo bumper   ·   24 m" : "Turbo bumper",deviceText);
                        GUI.Label(new Rect(577,339,254,58),!mall.TurboBumper ?
                            $"Defend {MallPrototype.BumperBlocks} blocks in Floor Models to ram enemies.   {mall.ModelWins}/{MallPrototype.BumperBlocks}" :
                            mall.Cashback ? "Ram two to recharge Jet Fists. Cashback restores 50% charge on a knockout." :
                            "Ram two to refill Jet Fists. Crack a safe on gold and catch the Vault Runner for Cashback.",deviceNote);
                        if (!mall.GoldBumper && DeviceKey(new Rect(577,399,258,34),mall.TurboBumper ?
                            $"Gold bumper   ·   {mall.ModelWins}/{MallPrototype.GoldBumperBlocks} blocks" : "View missions"))
                            page=TabletPage.Missions;
                    }
                    if (item==PrototypeRecipe.StarLauncher)
                    {
                        GUI.Label(new Rect(577,309,260,26),mall.GoldStar ? "Gold Gravity Star" : mall.GravityStar ?
                            "Gravity Star" : $"Gravity Star   ·   {mall.Tickets} / {OrbitRound.Gravity}",deviceText);
                        GUI.Label(new Rect(577,339,252,58),!mall.GravityStar ? "Earn tickets at Orbit Toss to pull enemies into your bank shots." :
                            mall.GoldStar ? "Bounces pull enemies within 9 m and burst for 125 damage." :
                            mall.Progression.Tier < 4 ? "Bounce to pull enemies within 6 m. Tier 4 unlocks the gold challenge." :
                            $"6 m pull, 80 damage. Defend {MallPrototype.GoldStarBlocks} blocks for gold ({mall.ModelWins}/{MallPrototype.GoldStarBlocks}).",deviceNote);
                        if (!mall.GoldStar && (!mall.GravityStar || mall.Progression.Tier >= 4) &&
                            DeviceKey(new Rect(577,399,258,34),mall.GravityStar ? "View missions" : "View tickets"))
                            page=mall.GravityStar ? TabletPage.Missions : TabletPage.Tickets;
                    }
                    if (item==PrototypeRecipe.JetFists)
                    {
                        GUI.Label(new Rect(577,309,260,26),mall.JetSlamBuilt ? "Jet Slam   ·   " + (mall.ArcRank==3 ? "9 m" : "7 m") :
                            mall.ArcRank>0 ? "Arc coils" : "Floor Models",deviceText);
                        GUI.Label(new Rect(577,340,246,62),mall.ArcRank==0 ? "Defend a retail block in Missions to unlock chain lightning." :
                            mall.Rebound ? "Jump, aim down and right click. Rebound refills your fists on a double knockout." :
                            mall.JetSlamBuilt ? "Jump, aim down and right click. Slam a thief’s safe on gold for Rebound." :
                            "Blasts chain to two enemies. Defend one more block for Jet Slam.",deviceNote);
                        bool service = mall.ServiceActive || mall.ServiceOfferText() != null;
                        if (DeviceKey(new Rect(577,399,service ? 125 : 258,34),service ? "Missions" : "View missions"))
                            page=TabletPage.Missions;
                        if (service && DeviceKey(new Rect(710,399,125,34),"Service run",true))
                            page=TabletPage.Waypoints;
                    }
                    if (item==PrototypeRecipe.Pulse)
                    {
                        GUI.Label(new Rect(577,310,253,24),mall.FastVent?"Fast cooling unlocked":"Blitz   /   Clear six waves",deviceText);
                        GUI.Label(new Rect(577,337,253,60),mall.FastVent ? "Cooling takes 0.85 seconds." :
                            "Win with six waves in Blitz for faster cooling.",deviceNote);
                    }
                    if (item==PrototypeRecipe.ReturnStamp && mall.ReturnPlaced &&
                        DeviceKey(new Rect(577,318,258,39),"Clear return point")) mall.ClearReturn();
                    bool map = item == PrototypeRecipe.Minimap;
                    bool held = mall.EquippedGadget == item;
                    bool active = map ? mall.MapVisible : held;
                    bool use = DeviceKey(new Rect(577, 449, 124, 42), map ? "Pin map" : "Equip", active);
                    bool away = DeviceKey(new Rect(709, 449, 124, 42), map ? "Hide map" : "Put away", !active);
                    if (use && !active || away && active)
                    {
                        if (map) mall.TogglePinnedMap();
                        else if (held) mall.HolsterGadget();
                        else mall.EquipGadget(item);
                        mall.CloseTablet();
                    }
                }
                else if (item==PrototypeRecipe.BeatBox) DrawBeatDetails(false);
                else if (item==PrototypeRecipe.Whistle) DogCard(false);
                else if (item==PrototypeRecipe.Pulse)
                {
                    GUI.Label(new Rect(577,307,252,60),loan ? "Clear the invasion to keep the blaster." : mall.Magnet ? "Win UFO Clearance at the expo desk." :
                        "Win Final Sale to open UFO Clearance.",deviceNote);
                    if (DeviceKey(new Rect(577,449,257,42),"View nights"))
                    {
                        mall.PickShift(5);
                        page=TabletPage.Nights;
                    }
                }
                else if (item==PrototypeRecipe.ReturnStamp)
                {
                    GUI.Label(new Rect(577,307,252,60),$"Zip Post   ·   {mall.Progression.Deliveries} / {PostRun.StampGoal} parcels",deviceNote);
                    if (mall.Progression.Tier>=3 && DeviceKey(new Rect(577,449,257,42),"View deliveries")) page=TabletPage.Post;
                }
                else if (item == PrototypeRecipe.StarLauncher)
                {
                    GUI.Label(new Rect(577,307,252,60),$"Orbit Toss   ·   {mall.Tickets} / {OrbitRound.Launcher} tickets",deviceNote);
                    if (mall.Progression.Tier>=2 && DeviceKey(new Rect(577,449,257,42),"View tickets")) page=TabletPage.Tickets;
                }
                else if (item == PrototypeRecipe.QuackPack)
                {
                    GUI.Label(new Rect(577,307,252,60), "Win Duck & Cover at the expo desk after closing.", deviceNote);
                    if (mall.Progression.Tier >= 4 && DeviceKey(new Rect(577,449,257,42), "View nights")) page = TabletPage.Nights;
                }
                else if (item == PrototypeRecipe.Stim)
                    GUI.Label(new Rect(577, 307, 252, 60), "Sold by Pulse Pharmacy at shop level 3.", deviceNote);
                else
                {
                    GUI.Label(new Rect(577, 296, 256, 22), "PROTOTYPE PARTS", deviceSmall);
                    for (int i = 0; i < plan.Sources.Length; i++)
                    {
                        var source = plan.Sources[i];
                        bool owned = mall.Progression.OwnsComponent(source);
                        var row = new Rect(577, 320 + 42 * i, 256, 39);
                        Rounded(row, owned ? Mint : Soft, 5);
                        GUI.Label(new Rect(row.x + 10, row.y + 1, 187, 20), MallProgression.Component(source).Name, deviceText);
                        GUI.Label(new Rect(row.x + 10, row.y + 19, 235, 18), mall.Supplier(source), deviceSmall);
                        if (owned) GUI.Label(new Rect(row.x + 199, row.y, 54, row.height), "Owned", deviceSmall);
                        if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                        {
                            chosenItem = System.Array.IndexOf(Supplies, source);
                            itemGroup = 1;
                            return;
                        }
                    }
                    GUI.Label(new Rect(577, 449, 259, 42), $"Prototype desk   ·   {MallPrototype.Money(plan.PriceCents)}", deviceText);
                }
            }
            else if (itemGroup == 1)
            {
                var part = Supplies[chosenItem];
                var data = MallProgression.Component(part);
                GUI.Label(new Rect(577, 315, 244, 67), current.owned ? "Permanent purchase" :
                    $"Buy from the owner for {MallPrototype.Money(data.PriceCents)}. Look for the gold exclamation mark.", deviceNote);
                if (DeviceKey(new Rect(577, 449, 257, 42), "View gadgets"))
                {
                    itemGroup = 0;
                    chosenItem = 0;
                }
            }
            else GUI.Label(new Rect(577, 317, 244, 72), current.owned ? "Installed" :
                chosenItem == 4 ? "Clear Night shift at the expo desk after closing." :
                chosenItem == 5 ? "Buy from Bastion Outfitters at shop level 3." :
                chosenItem == 6 ? "Tap Space twice to jump higher." :
                chosenItem == 7 ? "Win Lights Out after Pop Off." :
                "Visit the prototype trader to take the challenge.", deviceNote);

            if (itemGroup==2 && chosenItem is 4 or 6 or 7 && mall.Progression.Tier>=4 &&
                DeviceKey(new Rect(577,449,257,42),"View nights")) page=TabletPage.Nights;

            void Category(int index, string text)
            {
                if (!DeviceKey(new Rect(215 + 122 * index, 92, 114, 36), text, itemGroup == index)) return;
                itemGroup = index;
                chosenItem = 0;
            }
        }

        private (string name, int tier, bool owned, string info) Item(int index)
        {
            if (itemGroup == 1)
            {
                var source = Supplies[index];
                return (MallProgression.Component(source).Name, MallProgression.LeaseRequirement(source).Tier,
                    mall.Progression.OwnsComponent(source), mall.Supplier(source));
            }
            if (itemGroup == 2)
                return index switch
                {
                    0 => ("Quantum grapple", 4, mall.QuantumGrappleUnlocked, "Press H to blink to a wall or ceiling."),
                    1 => ("Beta wave", 4, mall.BetaWaveUnlocked, $"Ray shots pulse {MallPrototype.BetaWaveRadius} m from impact. Aim at the floor to catch a crowd."),
                    2 => ("Lantern resonator", 4, mall.LanternTrial == TraderTrial.UpgradeOwned, "Call a procession at the events booth with the watch beam on."),
                    3 => ("Dispatch beacon", 4, mall.DispatchBeaconUnlocked, "Broadcast a call for guards with H."),
                    4 => ("Jet overdrive", 4, mall.NightWins > 0, "Your Jet Fists recharge in two seconds."),
                    6 => ("Pop boots", 4, mall.PopBoots, mall.PopBoots ? "Tap Space again in midair for a second jump." : "Win Pop Off at the expo desk after Duck & Cover."),
                    7 => (mall.GoldShifts==15 ? "Gold Arc watch" : "Arc watch",4,mall.ArcWatch,
                        "Keep a hostile in the flashlight beam to zap them. Recharges in 3.5 seconds."),
                    _ => ("Body armor", 4, mall.Progression.ArmorOwned, "Automatically halves incoming damage.")
                };
            var tool = (PrototypeRecipe)index;
            var recipe = MallProgression.Recipe(tool);
            string use = tool switch
            {
                PrototypeRecipe.FlashlightWatch => mall.ArcWatch ? "Click for light. Keep a hostile in the beam for an electric shock." : "Click to toggle your flashlight.",
                PrototypeRecipe.Minimap => "Press M to show or hide the minimap. Pick a route under Waypoints.",
                PrototypeRecipe.GuardRadio => "Call a guard for local threats, reports or disputes.",
                PrototypeRecipe.Grapple => "Hold left click or G on a wall or ceiling. Release to let go.",
                PrototypeRecipe.Mesmerizer => "Fire with G at offers, disputes, shoppers or faulty robots. Five bars means ready.",
                PrototypeRecipe.Scooter => "Hold left click to accelerate. Release to coast. Space to hop off.",
                PrototypeRecipe.QuackPack => $"Click to give up to {(mall.WornCharm == PocketPal.Puddle ? "six" : "four")} nearby shoppers an extra stop. Recharges in 30 seconds.",
                PrototypeRecipe.ReturnStamp => "Click to mark the floor. Click again from anywhere to return to that spot.",
                PrototypeRecipe.Pulse => mall.Progression.GoldPulse ? "Hold click to fire at threats. Gold core holds 13 pulses." :
                    "Hold click to fire at threats. Rest between bursts to cool.",
                PrototypeRecipe.Whistle => "Click to fetch lost bags or chase trouble. Click Biscuit to collect.",
                PrototypeRecipe.BeatBox => "Click to start. Click on the beat to earn tips and hit nearby enemies.",
                PrototypeRecipe.StarLauncher => "Click to fire. Direct hits deal 50 damage, bounces deal 100.",
                PrototypeRecipe.Stim => "Click to restore health and boost speed and punches for 14 seconds.",
                PrototypeRecipe.JetFists when mall.Siphon => "Right click to blast. Repair a robot yourself for three boosts that heal 15 HP each.",
                PrototypeRecipe.JetFists => $"Right click to blast a crowd away. Recharges in {(mall.ArcRank>=2 ? "1.55" : mall.NightWins>0 ? "2" : "3")} seconds.",
                _ => "Set a block on the Map page. Click to travel. Recharges in 6 seconds."
            };
            return (recipe.Name, recipe.RequiredTier, mall.Progression.HasPrototype(tool), use);
        }
    }
}

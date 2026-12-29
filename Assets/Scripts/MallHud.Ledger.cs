using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private GUIStyle receiptStyle, columnValue, positiveValue, warningValue, compactAmount;

        private float DrawCashPanel(float left)
        {
            columnValue ??= new GUIStyle(Style(13, FontStyle.Bold, Cream)) { alignment = TextAnchor.MiddleRight };
            positiveValue ??= new GUIStyle(Style(13, FontStyle.Bold, Mint)) { alignment = TextAnchor.MiddleRight };
            warningValue ??= new GUIStyle(Style(13, FontStyle.Bold, Brass)) { alignment = TextAnchor.MiddleRight };
            compactAmount ??= Style(23, FontStyle.Bold, Mint);
            bool settled = !mall.Collecting && mall.Phase is MallPrototype.DayPhase.Ready or MallPrototype.DayPhase.Foreclosed;
            bool collecting = mall.Collecting;
            bool waiting = mall.Phase == MallPrototype.DayPhase.WaitingForLease;
            int rows = 1 + (mall.ArrearsCents > 0 ? 1 : 0) + (mall.DrinkRemaining > 0 ? 1 : 0) +
                (mall.ActiveLunch != Lunch.None ? 1 : 0);
            float panelHeight = 72f + rows * 20f;
            Paint(new Rect(left, 24f, 218f, panelHeight), Ink);
            GUI.Label(new Rect(left + 14f, 31f, 190f, 20f), "CASH ON HAND", caption);
            string cash = MallPrototype.Money(mall.CashCents);
            GUI.Label(new Rect(left + 14f, 49f, 190f, 35f), cash, cash.Length > 10 ? compactAmount : amount);
            Paint(new Rect(left + 14f, 86f, 190f, 1f), Occupied);
            float y = 90f;
            if (settled)
            {
                int net = mall.CollectedCents + mall.VendingCents - mall.OperatingBillCents;
                Row($"Day {mall.Day} net", net, net < 0 ? warningValue : positiveValue);
            }
            else if (waiting) Row("Estimated bill", mall.OperatingBillCents, columnValue);
            else Row(collecting ? "Still due" : "Your cut due", mall.CutDueCents, positiveValue);
            if (mall.DrinkRemaining > 0)
            {
                GUI.Label(new Rect(left + 14f, y, 193f, 20f),
                    $"Speed +{MallPrototype.DrinkSpeedPercent}%     {Mathf.CeilToInt(mall.DrinkRemaining)}s", receiptStyle);
                y += 20f;
            }
            var meal = mall.ActiveLunch;
            if (meal != Lunch.None)
            {
                DrawMealIcon(left + 24, y + 10, meal, .48f);
                string perk = meal == Lunch.Pizza ? $"Pizza fans  {mall.PizzaFans}/{LunchMenu.Samples}" : LunchMenu.Dish(meal).Short;
                if (mall.ShowingStamp) perk = mall.FullLunchCard ? "Lunch card full!" : $"New stamp   {mall.StampCount} / {LunchMenu.Count}";
                GUI.Label(new Rect(left + 38f, y, 139f, 20f), perk, caption);
                GUI.Label(new Rect(left + 166f, y, 38f, 20f), $"{Mathf.CeilToInt(mall.LunchRemaining)}s", positiveValue);
                y += 20f;
            }
            if (mall.ArrearsCents > 0)
                Row($"Overdue  ·  {mall.DaysInArrears}d", mall.ArrearsCents, warningValue);
            return 34f + panelHeight;

            void Row(string label, int value, GUIStyle style)
            {
                GUI.Label(new Rect(left + 14f, y, 106f, 20f), label, caption);
                GUI.Label(new Rect(left + 118f, y, 86f, 20f), MallPrototype.Money(value), style);
                y += 20f;
            }
        }

        private void DrawOwnerReport(float width, float height)
        {
            string headline;
            string detail;
            switch (mall.OwnerReport)
            {
                case MapDestination.Office:
                    headline = $"Overdue operating bill  ·  {MallPrototype.Money(mall.ArrearsCents)}";
                    detail = $"{mall.DaysInArrears} {(mall.DaysInArrears == 1 ? "day" : "days")} overdue  ·  Details at the wall ledger";
                    break;
                case MapDestination.Payout when mall.NextDispute is { } dispute:
                    headline = $"Payment dispute  ·  {dispute.Shop.ShopName}";
                    detail = $"{mall.PendingDisputes} open  ·  Owner returns to the office";
                    break;
                case MapDestination.Payout when mall.NextTradingStrike is { } strike:
                    headline = $"{mall.TradingStrikeCount} shops on strike";
                    detail = $"{strike.Shop.ShopName}";
                    break;
                case MapDestination.Security when mall.NextSecurityReport is { } report:
                    headline = $"Shoplifting report  ·  {report.Shop.ShopName}";
                    detail = $"{(mall.GuardRespondingTo(report) ? "Guard responding" : $"{mall.OpenSecurityReports} open")}";
                    break;
                case MapDestination.Robotics when mall.NextRoboticsIssue is { } fault:
                    headline = $"Demonstrator fault  ·  {fault.Shop.ShopName}";
                    string repair = mall.TechnicianRepairing ? "Technician repairing the demonstrator" :
                        mall.TechnicianResponding ? "Technician responding" : "Visit the store to restore checkout";
                    detail = $"{repair}";
                    break;
                default:
                    Prompt(width, height, "No open reports");
                    return;
            }

            string controls = mall.OwnerReportCount > 1 ? "Q/R  Browse reports" : "";
            if (mall.CanTrackOwnerReport)
                controls += controls.Length > 0 ? "     T  Track on map" : "T  Track on map";
            Panel(width, height, "OWNER'S REPORTS", headline, detail, controls);
        }

        private void DrawLedger(float width, float height)
        {
            if (!mall.LedgerOpen)
            {
                Prompt(width, height, "E   Review settled days");
                return;
            }

            var history = mall.RecentDays;
            string browse = history.Count > 1 ? "Q/R  Browse days     " : "";
            if (mall.LedgerDisplay == LedgerView.Estimate)
            {
                DrawBillEstimate(width, height);
                return;
            }
            if (mall.LedgerDisplay == LedgerView.SettledBill)
            {
                DrawBill(width, height, history[mall.LedgerDayIndex], browse);
                return;
            }
            if (mall.LedgerDisplay == LedgerView.Wings && mall.LedgerWing is { } wing)
            {
                DrawWingFigures(width, height, history[mall.LedgerDayIndex].Day, wing);
                return;
            }
            if (history.Count == 0)
            {
                Panel(width, height, "MALL LEDGER", "No settled days recorded",
                    "Daily figures appear after closing", "Y  Bill estimate     E  Close");
                return;
            }

            int selected = mall.LedgerDayIndex;
            var result = history[selected];
            var quiet = mall.Progression.AnalystHired ? result.TradeReview : null;
            var activity = result.Traffic;
            string guests = activity.PlannedArrivals > activity.Arrivals ?
                $"Guests {activity.Arrivals} of {activity.PlannedArrivals} planned" : $"Guests {activity.Arrivals}";
            string traffic = result.HasTrafficDetails ?
                $"{guests}  ·  Visits {activity.Visits}  ·  Purchases {activity.Purchases}  ·  Peak {activity.PeakVisitors}" : "";
            if (result.HasTrafficDetails && activity.HasOpeningVisitorCount && activity.OpeningVisitors > 0)
                traffic += $"  ·  {activity.OpeningVisitors} already inside at opening";
            string busiest = result.QueueReview is { } busy ? $"  ·  Most at {mall.ShopForReport(busy.TenantId)} ({busy.Walkouts})" : "";
            string queue = result.HasTrafficDetails && activity.QueueWalkouts > 0 ? $"Queue walkouts {activity.QueueWalkouts}{busiest}" : "";
            string pricing = result.HasTrafficDetails && activity.PriceRefusals > 0 ?
                $"Price refusals {activity.PriceRefusals}  ·  Compared branches {activity.PriceComparisons}  ·  Bought cheaper {activity.RecoveredPurchases}" : "";
            string lowSales = quiet == null ? "" : $"{mall.ShopForReport(quiet.TenantId)} earned {MallPrototype.Money(quiet.EarnedCents)}  ·  Bay cost {MallPrototype.Money(quiet.DailyShopCostCents)}";
            string quietWing = mall.Progression.AnalystHired && result.WingReview is { } slow ? $"Quiet block {mall.BlockId(slow.Cell)}" : "";
            string wingKey = mall.LedgerWingCount > 0 ? "I  Wings     " : "";
            string controls = browse + "T  Bill     Y  Estimate     " + wingKey + "E  Close";
            string balance = result.OverdueCents > 0 ? $"Overdue {MallPrototype.Money(result.OverdueCents)}" :
                $"Closing cash {MallPrototype.Money(result.CashCents)}";
            string netTotal = $"Operating net {MallPrototype.Money(result.OperatingNetCents)}  ·  {balance}";
            string billTotal = $"Collected {MallPrototype.Money(result.CollectedCents)}  ·  Bill {MallPrototype.Money(result.OperatingBillCents)}";
            if (result.VendingCents > 0)
                billTotal += $"  ·  Vending {MallPrototype.Money(result.VendingCents)}";
            float panelWidth = InteractionWidth(width, 410f);
            float textWidth = panelWidth - 32f;
            float totalHeight = MeasureLine(billTotal, wrappedAction, textWidth, 26f);
            float netHeight = MeasureLine(netTotal, controlsStyle, textWidth, 20f);
            float trafficHeight = MeasureLine(traffic, controlsStyle, textWidth, 24f);
            float queueHeight = MeasureLine(queue, controlsStyle, textWidth, 24f);
            float pricingHeight = MeasureLine(pricing, controlsStyle, textWidth, 24f);
            float quietHeight = MeasureLine(lowSales, controlsStyle, textWidth, 24f);
            float wingHeight = MeasureLine(quietWing, controlsStyle, textWidth, 24f);
            float keysHeight = MeasureLine(controls, controlsStyle, textWidth, 21f);
            float panelHeight = 94f + totalHeight + netHeight + trafficHeight + queueHeight + pricingHeight + quietHeight + wingHeight + keysHeight;
            var panel = InteractionFrame(width, height, panelWidth, panelHeight);
            Paint(panel, Ink);
            Paint(new Rect(panel.x, panel.y, 4f, panel.height), Mint);
            float left = panel.x + 16f;
            GUI.Label(new Rect(left, panel.y + 9f, 141f, 21f), $"SETTLED DAY {result.Day}", caption);
            GUI.Label(new Rect(left + 143f, panel.y + 9f, textWidth - 143f, 21f),
                $"Shop sales {MallPrototype.Money(result.SalesCents)}", caption);
            GUI.Label(new Rect(left, panel.y + 34f, textWidth, totalHeight), billTotal, wrappedAction);
            GUI.Label(new Rect(left, panel.y + 34f + totalHeight, textWidth, netHeight), netTotal, controlsStyle);

            float scale = 100f;
            foreach (var day in history)
                scale = Mathf.Max(scale, Mathf.Abs(day.OperatingNetCents));
            float baseline = panel.y + 59f + totalHeight + netHeight;
            float stride = Mathf.Min(37f, textWidth / history.Count);
            float barWidth = Mathf.Min(24f, stride - 8f);
            Paint(new Rect(left, baseline, stride * history.Count, 1f), Muted);
            for (int i = 0; i < history.Count; i++)
            {
                int net = history[i].OperatingNetCents;
                float size = Mathf.Max(1f, Mathf.Abs(net) / scale * 16f);
                Color color = net >= 0 ? Mint : new Color(0.95f, 0.53f, 0.43f);
                float x = left + i * stride + 4f;
                Paint(new Rect(x, net >= 0 ? baseline - size : baseline + 1f, barWidth, size), color);
                if (i == selected)
                    Paint(new Rect(x, baseline + 19f, barWidth, 2f), Cream);
            }

            float row = baseline + 28f;
            Label(traffic, trafficHeight);
            Label(queue, queueHeight);
            Label(pricing, pricingHeight);
            Label(lowSales, quietHeight);
            Label(quietWing, wingHeight);
            Label(controls, keysHeight);

            void Label(string text, float lineHeight)
            {
                if (lineHeight <= 0f)
                    return;
                GUI.Label(new Rect(left, row, textWidth, lineHeight), text, controlsStyle);
                row += lineHeight;
            }
        }

        private void DrawWingFigures(float width, float height, int day, MallWingResult wing)
        {
            string browse = mall.LedgerWingCount > 1 ? "Q/R  Browse wings     " : "";
            string track = mall.Progression.MinimapBuilt ? "T  Track     " : "";
            string bays = wing.Bays == 1 ? "1 bay" : $"{wing.Bays} bays";
            Panel(width, height, $"DAY {day}  /  WING FIGURES", mall.BlockId(wing.Cell),
                $"Visits {wing.Visits}  ·  Purchases {wing.Purchases}  ·  Shop sales {MallPrototype.Money(wing.SalesCents)}",
                browse + track + "I  Ledger     E  Close",
                $"Earned cut {MallPrototype.Money(wing.EarnedCutCents)}  ·  Bay costs {MallPrototype.Money(wing.BayCostCents)} for {bays}");
        }

        private void DrawBill(float width, float height, MallDayResult result, string browse)
        {
            string controls = browse + "T  Ledger     Y  Estimate     E  Close";
            string heading = $"DAY {result.Day}  /  OPERATING BILL";
            if (!result.HasBillDetails)
            {
                Panel(width, height, heading, MallPrototype.Money(result.OperatingBillCents),
                    "This day saved the total bill", controls);
                return;
            }

            var bill = result.BillDetails;
            Panel(width, height, heading, MallPrototype.Money(bill.TotalCents),
                BillPropertyCosts(bill), controls, BillStaffAndServices(bill));
        }

        private void DrawBillEstimate(float width, float height)
        {
            const string controls = "Y  Ledger     E  Close";
            if (mall.Phase == MallPrototype.DayPhase.Foreclosed)
            {
                Panel(width, height, "OPERATING BILL", "Mall foreclosed",
                    $"Final overdue balance {MallPrototype.Money(mall.ArrearsCents)}", controls);
                return;
            }

            var bill = mall.CurrentBillEstimate;
            bool next = mall.Phase == MallPrototype.DayPhase.Ready;
            string heading = $"DAY {(next ? mall.Day + 1 : mall.Day)}  /  BILL ESTIMATE";
            int due = bill.TotalCents + mall.ArrearsCents;
            string total = mall.ArrearsCents > 0
                ? $"{MallPrototype.Money(due)} due  ·  Includes {MallPrototype.Money(mall.ArrearsCents)} overdue"
                : $"{MallPrototype.Money(due)} estimated";
            int gap = due - mall.CashCents;
            string cash = gap > 0 ? $"{MallPrototype.Money(gap)} needed beyond cash on hand" :
                $"{MallPrototype.Money(-gap)} cash left if paid now";
            Panel(width, height, heading, total, $"{BillPropertyCosts(bill)}\n{BillStaffAndServices(bill)}", controls, cash);
        }

        private static string BillPropertyCosts(MallOperatingBill bill) =>
            $"Base {MallPrototype.Money(bill.BaseCents)}  ·  Sections {MallPrototype.Money(bill.SectionsCents)}  ·  Bays {MallPrototype.Money(bill.BaysCents)}";

        private static string BillStaffAndServices(MallOperatingBill bill)
        {
            string extended = bill.ExtendedHoursCents > 0 ? $"  ·  Extended hours {MallPrototype.Money(bill.ExtendedHoursCents)}" : "";
            return $"Wages {MallPrototype.Money(bill.WagesCents)}  ·  Services {MallPrototype.Money(bill.ServicesCents)}{extended}";
        }
    }
}

using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private GUIStyle choicePrimary, choiceSecondary, choiceDisabled, choiceTitle, choiceDetail, choiceNotice, clickTag;

        private GUIStyle lightTier, darkTier, offerTitle, goldTitle, selectedOption;

        private MallTenant OfferInView => mall.TargetTenant == mall.Applicant ? mall.Applicant : null;

        private void DrawTier(Rect rect, MallTenant tenant)
        {
            var kind = tenant.Template.Kind;
            int tier = MallProgression.LeaseRequirement(kind).Tier;
            lightTier ??= Centered(13, Cream);
            darkTier ??= Centered(13, Night);
            Paint(rect, mall.BannerColor(kind));
            GUI.Label(rect, $"TIER {tier}", tier < 3 ? lightTier : darkTier);
        }

        private void DrawActionHint(float width, string prompt)
        {
            clickTag ??= Centered(12, Night);
            string detail = mall.ActionDetail;
            float textWidth = Mathf.Clamp(Mathf.Max(action.CalcSize(new GUIContent(prompt)).x,
                caption.CalcSize(new GUIContent(detail ?? "")).x) + 8f, 165f, 386f);
            float heading = MeasureLine(prompt, wrappedAction, textWidth, 24f);
            float lines = MeasureLine(detail, controlsStyle, textWidth, 19f);
            float h = heading + lines + 20f;
            float left = (width - textWidth - 106f) * 0.5f;
            float top = interactionBottom - h;
            Paint(new Rect(left, top, textWidth + 106f, h), Ink);
            var badge = new Rect(left + 14f, top + (h - 24f) * 0.5f, 57f, 24f);
            if (OfferInView is { } offer)
                DrawTier(badge, offer);
            else
            {
                Paint(badge, Mint);
                GUI.Label(badge, mall.WaitingForPayout ? "INFO" : "CLICK", clickTag);
            }
            GUI.Label(new Rect(left + 85f, top + 10f, textWidth, heading), prompt, wrappedAction);
            if (lines > 0f)
                GUI.Label(new Rect(left + 85f, top + heading + 10f, textWidth, lines), detail, controlsStyle);
        }

        private GUIStyle offerTabName, offerTabRate, optionText, activeOptionText, darkOptionText;

        // Fixed slots keep the current value visible and prevent a second click from toggling it.
        private bool OptionButton(Rect rect, string label, bool selected, bool enabled = true, ShopKind? shop = null)
        {
            if (Event.current.type == EventType.Repaint)
            {
                optionText ??= new GUIStyle(Centered(14, Cream)) { wordWrap = true };
                activeOptionText ??= new GUIStyle(optionText) { normal = { textColor = Mint } };
                choiceDisabled ??= new GUIStyle(Centered(14, Muted)) { wordWrap = true };
                bool hover = enabled && rect.Contains(Event.current.mousePosition);
                var style = selected ? activeOptionText : enabled ? optionText : choiceDisabled;
                if (shop is { } kind && enabled)
                {
                    darkOptionText ??= new GUIStyle(Centered(14, Night)) { wordWrap = true };
                    style = MallProgression.LeaseRequirement(kind).Tier >= 3 ? darkOptionText : optionText;
                    var fill = mall.BannerColor(kind);
                    if (selected)
                    {
                        // The dark keyline keeps the selection distinct on the two light tiers.
                        Paint(new Rect(rect.x - 2, rect.y - 2, rect.width + 4, rect.height + 4), Mint);
                        Paint(rect, Night);
                        Paint(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), fill);
                    }
                    else Paint(rect, hover ? Color.Lerp(fill, Color.white, 0.15f) : fill);
                }
                else
                {
                    Paint(rect, selected ? Mint : hover ? Occupied : Tile);
                    if (selected)
                        Paint(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), new Color(0.12f, 0.32f, 0.30f));
                }
                GUI.Label(new Rect(rect.x + 4, rect.y, rect.width - 8, rect.height), label, style);
            }
            return GUI.Button(rect, GUIContent.none, GUIStyle.none) && enabled && !selected;
        }

        private bool DrawOfferTabs(Rect area, MallTenant active, int count)
        {
            offerTabName ??= new GUIStyle(Centered(13, Cream)) { wordWrap = true };
            offerTabRate ??= Centered(12, Mint);
            float width = (area.width - (count - 1) * 6f) / count;
            int index = 0;
            foreach (var visitor in mall.Offers)
            {
                if (visitor == null || !visitor.AtDestination) continue;
                var card = new Rect(area.x + index++ * (width + 6f), area.y, width, area.height);
                if (Event.current.type == EventType.Repaint)
                {
                    bool selected = visitor == active;
                    Paint(card, selected ? Mint : card.Contains(Event.current.mousePosition) ? Occupied : Tile);
                    if (selected)
                        Paint(new Rect(card.x + 2, card.y + 2, width - 4, card.height - 4), Night);
                    int tier = MallProgression.LeaseRequirement(visitor.Template.Kind).Tier;
                    GUI.Label(new Rect(card.x + 4, card.y + 4, width - 8, 35), visitor.Template.ShopName, offerTabName);
                    GUI.Label(new Rect(card.x + 3, card.y + 39, width - 6, 18),
                        $"Tier {tier}   ·   {visitor.DraftShare}%", offerTabRate);
                }
                if (GUI.Button(card, GUIContent.none, GUIStyle.none) && mall.CanPressAction && visitor != active)
                    return mall.ReviewOffer(visitor);
            }
            return false;
        }

        private void DrawActions(float width, float height)
        {
            choicePrimary ??= Centered(16, Night);
            choiceSecondary ??= new GUIStyle(Centered(15, Cream)) { wordWrap = true };
            choiceDisabled ??= new GUIStyle(Centered(14, Muted)) { wordWrap = true };
            choiceTitle ??= new GUIStyle(title) { wordWrap = true };
            choiceDetail ??= new GUIStyle(controlsStyle) { fontSize = 15 };
            choiceNotice ??= Style(14, FontStyle.Bold, Brass);

            const float panelWidth = 456f, inner = panelWidth - 44f;
            bool plan = mall.TargetExpansion != null;
            bool meal = mall.CounterMeal != Lunch.None && mall.TargetTenant == null;
            float textWidth = plan ? inner - 118f : meal ? inner - 76f : inner;
            var offer = OfferInView;
            offerTitle ??= new GUIStyle(Style(19, FontStyle.Bold, Cream)) { wordWrap = true };
            goldTitle ??= new GUIStyle(Style(19, FontStyle.Bold, Night)) { wordWrap = true };
            float heading = offer != null ? MeasureLine(mall.ActionTitle, offerTitle, inner - 102f, 25f) + 18f
                : MeasureLine(mall.ActionTitle, choiceTitle, textWidth, 30f);
            float info = MeasureLine(mall.ActionInfo, choiceDetail, textWidth, 23f);
            float notice = string.IsNullOrEmpty(mall.ActionNotice) ? 0f : 25f;
            float body = Mathf.Max(heading + 6f + info, plan ? 100f : 0f);
            var groups = mall.OptionGroups;
            int count = groups.Count == 0 ? mall.Choices.Count : groups[0].Start;
            int rows = count == 0 ? 0 : 1 + count / 2;
            // Reserve the same space even if a different build price shows a shortfall.
            if (plan) { body = 100f; notice = 25f; }
            else if (mall.TargetPrototypeDesk) { body = 122f; notice = 25f; }
            else if (mall.TargetTrader || mall.TargetCommunityCalendar || mall.TargetAnalystDesk)
            {
                body = 82f;
                notice = 25f;
            }
            else if (mall.TargetOwnerReports || mall.TargetComputer) body = 82f;
            else if (offer != null) { body = 132f; notice = 25f; }
            int offerCount = offer != null ? mall.WaitingOffers : 0;
            float tabHeight = offerCount > 1 ? 70f : 0f;
            float h = 60f + tabHeight + body + notice + 18f + rows * 50f + 14f;
            int End(int g) => g + 1 < groups.Count ? groups[g+1].Start : mall.Choices.Count;
            float GroupHeight(int g) => 26f + 44f * ((End(g) - groups[g].Start + groups[g].Columns - 1) / groups[g].Columns);
            float sideWidth = 0f;
            for (int g = 0; g < groups.Count; g++)
            {
                if (groups[g].Beside)
                {
                    sideWidth = 540f;
                    h = Mathf.Max(h, 82f + GroupHeight(g));
                }
                else h += GroupHeight(g);
            }
            float total = panelWidth + sideWidth;
            float fit = Mathf.Min(1f, Mathf.Min((width - 24f) / total, (height - 24f) / h));
            GUI.matrix *= Matrix4x4.Scale(new Vector3(fit, fit, 1f));
            width /= fit;
            height /= fit;
            // Keep the person in view while talking, even at a larger HUD scale.
            float x = mall.TargetTenant != null && width >= 1040f
                ? width - total - 38f : (width - total) * 0.5f;
            float y = (height - h) * 0.5f;
            float left = x + 22f, top = y + 60f + tabHeight;
            if (Event.current.type == EventType.Repaint)
            {
                Paint(new Rect(0, 0, width, height), new Color(0.03f, 0.08f, 0.09f, mall.TargetTenant != null ? 0.30f : 0.55f));
                Paint(new Rect(x + 4, y + 6, total, h), new Color(0, 0, 0, 0.24f));
                Paint(new Rect(x, y, total, h), Night);
                Paint(new Rect(x, y, total, 4f), mall.ConfirmingTermination ? Brass : Mint);
                DrawStoreIcon(left, y + 19f);
                GUI.Label(new Rect(left + 40f, y + 18f, inner - 110f, 24f),
                    $"DAY {mall.Day}     /     {MallPrototype.Money(mall.CashCents)}     /     PAUSED", caption);
                if (meal)
                {
                    Rounded(new Rect(left + inner - 64f, top, 64, 64), Tile, 10);
                    DrawMealIcon(left + inner - 32, top + 32, mall.CounterMeal, 1.36f);
                }
                if (plan) DrawExpansionPlan(new Rect(left + inner - 100f, top, 100f, 100f),
                    mall.TargetExpansion, mall.ExpansionSelection == ExpansionKind.Courtyard, mall.ExpansionSelection);
                if (offer != null)
                {
                    int tier = MallProgression.LeaseRequirement(offer.Template.Kind).Tier;
                    Color color = mall.BannerColor(offer.Template.Kind);
                    var type = tier < 3 ? Cream : Night;
                    Paint(new Rect(left, top, inner, heading), color);
                    GUI.Label(new Rect(left + 12f, top, inner - 102f, heading), mall.ActionTitle, tier < 3 ? offerTitle : goldTitle);
                    Paint(new Rect(left + inner - 83f, top + 9f, 1f, heading - 18f), type);
                    DrawTier(new Rect(left + inner - 80f, top, 80f, heading), offer);
                }
                else GUI.Label(new Rect(left, top, textWidth, heading), mall.ActionTitle, choiceTitle);
                if (info > 0) GUI.Label(new Rect(left, top + heading + 6f, textWidth, info), mall.ActionInfo, choiceDetail);
                if (!string.IsNullOrEmpty(mall.ActionNotice))
                    GUI.Label(new Rect(left, top + body + 3f, inner, notice), mall.ActionNotice, choiceNotice);
            }
            if (offerCount > 1 && DrawOfferTabs(new Rect(left, y + 59, inner, 62), offer, offerCount)) return;
            if (ChoiceButton(new Rect(left + inner + sideWidth - 64f, y + 14f, 64f, 32f), "Close", false, true))
            {
                mall.CloseActions();
                return;
            }

            float buttons = top + body + notice + 18f;
            for (int i = 0; i < count; ++i)
            {
                var choice = mall.Choices[i];
                bool full = i == 0 || i == count - 1 && i % 2 == 1;
                float offset = i > 0 && i % 2 == 0 ? (inner + 8f) / 2f : 0f;
                var rect = new Rect(left + offset, buttons + ((i + 1) / 2) * 50f, full ? inner : (inner - 8f) / 2f, 42f);
                if (i == 0 && mall.FocusDoneOnOpen && Event.current.type == EventType.Repaint)
                {
                    mall.FocusDoneOnOpen = false;
                    if (choice.Enabled && choice.Label == "Done")
                        PointAtDone(GUI.matrix.MultiplyPoint3x4(rect.center));
                }
                if (ChoiceButton(rect, choice.Label, i == 0, choice.Enabled, choice.Selected))
                    mall.SelectAction(i);
            }

            float groupY = buttons + rows * 50f;
            for (int g = 0; g < groups.Count; g++)
            {
                var group = groups[g];
                float gx = group.Beside ? left + inner + 22f : left;
                float gy = group.Beside ? top : groupY;
                float span = group.Beside ? sideWidth - 22f : inner;
                if (group.Beside && Event.current.type == EventType.Repaint)
                    Paint(new Rect(gx - 11f, gy, 1f, h - 80f), Tile);
                GUI.Label(new Rect(gx, gy, span, 22f), group.Title, caption);
                float stride = (span + 6f) / group.Columns;
                for (int i = group.Start; i < End(g); i++)
                {
                    int k = i - group.Start;
                    var rect = new Rect(gx + k % group.Columns * stride, gy + 24f + k / group.Columns * 44f, stride - 6f, 38f);
                    var choice = mall.Choices[i];
                    if (OptionButton(rect, choice.Label, choice.Selected, choice.Enabled, choice.Shop) && mall.CanPressAction)
                        mall.SelectAction(i);
                }
                if (!group.Beside) groupY += GroupHeight(g);
            }
        }

        // Legacy input has no pointer warp. Only move within our focused Windows player.
        private static void PointAtDone(Vector2 pixel)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (!Application.isFocused || Cursor.lockState != CursorLockMode.None) return;
            var window = GetActiveWindow();
            if (window == System.IntPtr.Zero || window != GetForegroundWindow() ||
                !GetClientRect(window, out var bounds) || bounds.right <= 0 || bounds.bottom <= 0) return;
            var point = new ClientPoint
            {
                x = Mathf.RoundToInt(pixel.x * bounds.right / Screen.width),
                y = Mathf.RoundToInt(pixel.y * bounds.bottom / Screen.height)
            };
            if (point.x >= 0 && point.y >= 0 && point.x < bounds.right && point.y < bounds.bottom &&
                ClientToScreen(window, ref point) && window == GetForegroundWindow())
                SetCursorPos(point.x, point.y);
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct ClientPoint { public int x, y; }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct ClientBounds { public int left, top, right, bottom; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern System.IntPtr GetActiveWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern System.IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool GetClientRect(System.IntPtr window, out ClientBounds bounds);
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool ClientToScreen(System.IntPtr window, ref ClientPoint point);
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
#endif

        private bool ChoiceButton(Rect rect, string label, bool primary, bool enabled, bool selected = false)
        {
            if (Event.current.type == EventType.Repaint)
            {
                bool hover = enabled && rect.Contains(Event.current.mousePosition);
                Color main = mall.ConfirmingTermination ? Brass : Mint;
                if (selected)
                {
                    selectedOption ??= new GUIStyle(Centered(15, Mint)) { wordWrap = true };
                    Paint(rect, Mint);
                    Paint(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), new Color(0.12f, 0.32f, 0.30f));
                    GUI.Label(new Rect(rect.x + 5f, rect.y, rect.width - 10f, rect.height), label, selectedOption);
                }
                else
                {
                    Paint(rect, !enabled ? Tile : primary ? hover ? Paper : main : hover ? Occupied : Tile);
                    GUI.Label(rect, label, !enabled ? choiceDisabled : primary ? choicePrimary : choiceSecondary);
                }
            }
            // Ignore the mouse-down that opened the overlay, even if it landed over a button.
            if (Event.current.type == EventType.MouseDown && !mall.CanPressAction) return false;
            return enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }
}

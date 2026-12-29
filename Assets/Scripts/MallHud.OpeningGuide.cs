using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private readonly MallWalkRoute openingRoute = new();

        private Rect DrawOpeningGuide(float screenWidth, float controlsTop)
        {
            var hint = mall.OpeningGuide();
            if (hint.Title == null)
                return default;

            bool hasDirection = TryOpeningDirection(hint.Destination, out float angle);
            float width = Mathf.Min(336f, screenWidth * 0.38f);
            float left = hasDirection ? 83f : 40f;
            float textWidth = width - (left - 24f) - 14f;
            var detail = new GUIContent(hint.Detail);
            float titleHeight = MeasureLine(hint.Title, wrappedAction, textWidth, 24f);
            float textHeight = controlsStyle.CalcHeight(detail, textWidth);
            float height = Mathf.Max(63f, 20f + titleHeight + textHeight);
            float top = controlsTop - height - 14f;
            var panel = new Rect(24f, top, width, height);
            Paint(panel, Ink);
            Paint(new Rect(24f, top, 4f, height), Mint);
            GUI.Label(new Rect(left, top + 8f, textWidth, titleHeight), hint.Title, wrappedAction);
            GUI.Label(new Rect(left, top + 10f + titleHeight, textWidth, textHeight), detail, controlsStyle);

            if (hasDirection)
            {
                float mid = panel.center.y;
                DrawRouteArrow(new Vector2(54f, mid - 11f), angle);
                routeDistanceStyle ??= Centered(12, Mint);
                GUI.Label(new Rect(28f, mid + 2f, 52f, 20f), $"{Mathf.RoundToInt(openingDistance)} m", routeDistanceStyle);
            }
            return panel;
        }

        private float openingDistance;
        private GUIStyle routeDistanceStyle;

        private bool TryOpeningDirection(Vector3? destination, out float angle) =>
            mall.ReadWayfinding(openingRoute, destination, out angle, out openingDistance);

        private static void DrawRouteArrow(Vector2 center, float angle)
        {
            var old = GUI.matrix;
            GUI.matrix = RotateHud(old, center, angle);
            Paint(new Rect(center.x - 1.4f, center.y - 7f, 2.8f, 15f), Mint);
            var tip = center + Vector2.up * -7f;
            var arrow = GUI.matrix;
            GUI.matrix = RotateHud(arrow, tip, 42f);
            Paint(new Rect(tip.x - 1.4f, tip.y - 1f, 2.8f, 9f), Mint);
            GUI.matrix = RotateHud(arrow, tip, -42f);
            Paint(new Rect(tip.x - 1.4f, tip.y - 1f, 2.8f, 9f), Mint);
            GUI.matrix = old;
        }
    }
}

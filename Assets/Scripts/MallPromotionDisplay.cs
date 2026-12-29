using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallPromotionDisplay : MonoBehaviour
    {
        private TextMesh timing;
        private TextMesh category;

        internal static void Build(Transform parent, MallArt art, float position, float yaw, MallArchitecture.RetailRoof roof)
        {
            var frame = Group(parent, "Promotion board", new(0, 3.69f, position), yaw);
            var display = frame.gameObject.AddComponent<MallPromotionDisplay>();
            float rodLength = MallArchitecture.RetailCeilingHeight - 4.12f;
            for (int side = -1; side <= 1; side += 2)
            {
                var rod = Block(frame, "Sign suspension", new(side * 1.53f, 0.43f + rodLength * 0.5f, 0),
                    new(0.052f, rodLength, 0.052f), art.Ink);
                roof.Walls.Add(rod.transform);
            }
            Block(frame, "Board frame", Vector3.zero, new(4.5f, 0.88f, 0.15f), art.Ink);
            Block(frame, "Category panel", new(0, -0.091f, -0.082f), new(4.27f, 0.54f, 0.018f), art.Teal);
            display.timing = art.Lettering(frame, "", new(0, 0.261f, -0.091f), 0.051f, art.Mint.color);
            display.category = art.Lettering(frame, "", new(0, -0.079f, -0.101f), 0.098f, art.Cream.color);
            frame.gameObject.SetActive(false);
        }

        internal void Show(string line, int day, bool active, string wing)
        {
            if (line != null)
            {
                string when = active ? "TODAY'S PROMOTION" : $"PROMOTION ON DAY {day}";
                timing.text = wing == null ? when : $"{when}  ·  {wing}";
                category.text = line.ToUpperInvariant();
            }
            gameObject.SetActive(line != null);
        }
    }
}

using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallKioskPad : MonoBehaviour
    {
        private readonly TextMesh[] placards = new TextMesh[2];
        internal Collider Target { get; private set; }
        internal ShopSlot Slot { get; private set; }
        internal Vector2Int Cell { get; private set; }
        internal int Number { get; private set; }
        internal bool Built => Slot.gameObject.activeSelf;

        internal static void Build(Transform parent, MallArt art, Vector2Int cell, int number = 1, bool courtyard = false)
        {
            string section = courtyard ? "COURTYARD" : MallLayout.Label(cell);
            var position = courtyard ? new Vector3(8.65f, 0, 8.6f) : new Vector3(0, 0, MallArchitecture.KioskRadius);
            var site = Group(parent, courtyard ? "Courtyard kiosk pad" : "Retail kiosk pad", position);
            var pad = site.gameObject.AddComponent<MallKioskPad>();
            pad.Cell = cell;
            pad.Number = number;
            var tile = Group(site, "Island footprint", Vector3.zero, courtyard ? 0 : 45f);
            Block(tile, "Bronze perimeter", new(0, 0.008f, 0), new(3.84f, 0.019f, 3.84f), art.Mustard);
            Block(tile, "Inlay", new(0, 0.018f, 0), new(3.62f, 0.011f, 3.62f), art.Teal);
            // The same counter footprint stays on the navigation mesh before and after fit-out.
            // The vacant stand is replaced by the merchant's stocked counter on signing.
            var vacancy = Group(site, "Available kiosk", Vector3.zero);
            Block(vacancy, "Counter", new(0, 0.47f, 0), new(2.76f, 0.94f, 0.70f), art.Teal, true);
            Block(vacancy, "Base", new(0,0.12f,0), new(2.78f,0.18f,0.73f), art.Ink);
            Block(vacancy, "Brass edge", new(0,0.91f,0), new(2.8f,0.06f,0.76f), art.Mustard);
            Block(vacancy, "Oak counter", new(0, 1f, 0), new(2.85f, 0.12f, 0.81f), art.Wood);
            Block(vacancy, "Canopy frame", new(0,2.57f,0), new(2.98f,0.09f,1.67f), art.Ink);
            for (int i = 0; i < 9; i++)
                Block(vacancy, "Awning stripe", new((i - 4) * 0.34f, 2.65f, 0),
                    new(0.34f,0.12f,1.74f), i % 2 == 0 ? art.Teal : art.Cream);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(vacancy, "Post", new(side * 1.31f,1.81f,0), new(0.09f,1.55f,0.1f), art.Ink);
                for (int i = -6; i <= 6; i++)
                    Block(vacancy, "Fluted panels", new(i * 0.205f,0.54f,side * 0.354f),
                        new(0.032f,0.67f,0.028f), art.Ink);
            }
            Block(vacancy, "Counter sign", new(0,1.37f,0), new(1.73f,0.62f,0.095f), art.Cream);
            for (int i = 0; i < 2; i++)
            {
                var face = Group(vacancy, "Kiosk signage", Vector3.zero, i * 180f);
                Block(face, "Header", new(0,2.29f,-0.754f), new(2.89f,0.485f,0.115f), art.Ink);
                Block(face, "Brass edge", new(0,2.06f,-0.817f), new(2.85f,0.031f,0.018f), art.Mustard);
                art.Lettering(face, "KIOSK", new(0,2.31f,-0.82f), 0.073f, art.Cream.color);
                for (int side = -1; side <= 1; side += 2)
                    Block(face, "Diamond", new(side*1.05f,2.31f,-0.821f), new(0.14f,0.14f,0.013f), art.Mustard)
                        .transform.localRotation = Quaternion.Euler(0,0,45f);
                pad.placards[i] = art.Lettering(face, "AVAILABLE", new(0,1.385f,-0.056f), 0.039f, art.Ink.color);
                Block(face, "Rule", new(0,1.181f,-0.054f), new(1.37f,0.021f,0.012f), art.Teal);
            }
            art.BatchFixtures(vacancy, releaseWithScope: true);
            var target = MallOffice.InteractionTarget(vacancy, new(2.94f, 2.67f, 1.7f));
            target.center = Vector3.up * 1.36f;
            pad.Target = target;
            var space = Group(site, courtyard ? "Courtyard kiosk slot" : "Retail kiosk slot", Vector3.zero);
            var frontage = Group(space, "Tenant kiosk frontage", new(0, 0, -1.10f));
            pad.Slot = space.gameObject.AddComponent<ShopSlot>();
            pad.Slot.Configure($"{section}-K{number}", space, frontage, null, vacancy.gameObject, pad.placards[0], pad.placards[1], 3.65f, 2.91f,
                ShopBayUse.Kiosk);
            space.gameObject.SetActive(false);
        }

        internal void ResetSlot()
        {
            Target.transform.SetParent(transform, false);
            Slot.ReopenForLeasing();
            foreach (var placard in placards) placard.text = "AVAILABLE";
            Slot.gameObject.SetActive(false);
        }

        internal void BuildSlot()
        {
            Target.transform.SetParent(Slot.transform, false);
            Slot.ShowLeaseSelection(false);
            Slot.gameObject.SetActive(true);
        }
    }
}

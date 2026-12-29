using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallExpoHall : MonoBehaviour
    {
        private TextMesh schedule;
        private GameObject liveDemonstrations;
        private Transform audience;
        private Transform stage;
        private MallPersonVisual presenter;
        private readonly MallExhibit[] displays = new MallExhibit[3];
        internal MallExhibit Display(int index) => displays[index % displays.Length];

        internal Vector2Int Cell { get; private set; }
        internal Collider BookingTarget { get; private set; }
        internal Vector3 Approach => transform.TransformPoint(new Vector3(-7.8f,0,-6.85f));
        internal Vector3 AudiencePosition => audience.position;
        internal Vector3? DisplayPosition => presenter.gameObject.activeSelf ? stage.position + Vector3.up * 1.22f : null;

        internal static void Build(Transform section, MallArt art, Vector2Int cell, Vector2Int approach, bool exhibitionOnLeft)
        {
            var space = Group(section, "Exhibition hall", Vector3.zero);
            var hall = space.gameObject.AddComponent<MallExpoHall>();
            hall.Cell = cell;

            var booth = Group(space, "Expo booking desk", new(-7.8f, 0, -5.2f));
            Block(booth, "Desk base", new(0, 0.43f, 0), new(2.45f, 0.86f, 0.84f), art.Ink, true);
            Block(booth, "Desk counter", new(0, 0.895f, 0), new(2.62f, 0.10f, 0.99f), art.Wood);
            var board = Group(booth, "Expo schedule", new(0, 1.55f, -0.16f));
            Block(board, "Schedule frame", Vector3.zero, new(2.56f, 1.07f, 0.12f), art.Ink);
            art.Lettering(board, "EXPO HALL", new(0, 0.28f, -0.071f), 0.048f, art.Mint.color);
            hall.schedule = art.Lettering(board, "", new(0, -0.12f, -0.073f), 0.028f, art.Cream.color);
            hall.BookingTarget = MallOffice.InteractionTarget(board, new(2.60f, 1.10f, 0.22f));
            Block(booth, "Registration book", new(0.67f, 0.963f, -0.12f), new(0.49f, 0.038f, 0.36f), art.Cream);

            float yaw = Mathf.Atan2(approach.x, approach.y) * Mathf.Rad2Deg;
            float stageSide = exhibitionOnLeft ? -1f : 1f;
            var showroom = Group(space, "Permanent collection", Vector3.zero, yaw);
            hall.displays[0] = MallExhibit.Build(showroom, art, new(-stageSide*15.7f,0,15.7f), 3);
            hall.displays[1] = MallExhibit.Build(showroom, art, new(15.7f,0,-15.7f), 4);
            hall.displays[2] = MallExhibit.Build(showroom, art, new(-15.7f,0,-15.7f), 5);
            var stagePosition = Quaternion.Euler(0, yaw, 0) * new Vector3(stageSide * 9.6f, 0, 20f);
            hall.stage = Group(space, "Demonstration stage", stagePosition, yaw + stageSide * 90f);
            var stage = hall.stage;
            Block(stage, "Low stage platform", new(0, 0.06f, 0), new(8.6f, 0.12f, 4.4f), art.Teal, true);
            Block(stage, "Stage edge trim", new(0, 0.09f, -2.11f), new(8.57f, 0.13f, 0.18f), art.Mustard);
            Block(stage, "Exhibit backdrop", new(0, 1.58f, 1.92f), new(8.4f, 3.0f, 0.28f), art.Ink, true);
            Block(stage, "Backlit sign panel", new(0, 2.50f, 1.728f), new(5.30f, 0.66f, 0.10f), art.Teal);
            art.Lettering(stage, "TECHNOLOGY EXPO", new(0, 2.50f, 1.662f), 0.082f, art.Cream.color);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(stage, "Backdrop inlay", new(side * 3.22f, 1.53f, 1.75f), new(0.16f, 2.32f, 0.08f), art.Mint);
                Block(stage, "Equipment cabinet", new(side * 2.60f, 0.55f, 0.5f), new(0.92f, 0.86f, 0.71f), art.Plaster, true);
                Block(stage, "Cabinet grille", new(side * 2.60f, 0.56f, 0.13f), new(0.53f, 0.45f, 0.025f), art.Ink);
            }
            Block(stage, "Demo worktop", new(0, 1.02f, -0.19f), new(2.81f, 0.14f, 0.95f), art.Wood, true);
            Block(stage, "Demo counter front", new(0, 0.51f, -0.07f), new(2.49f, 0.96f, 0.69f), art.Plaster, true);
            var exhibition = Group(stage, "Live equipment and exhibitor", Vector3.zero);
            for (int device = -1; device <= 1; device++)
            {
                var unit = Group(exhibition, "Display unit", new(device * 0.83f, 1.12f, -0.28f));
                Block(unit, "Electronics shell", new(0, 0.17f, 0.04f), new(0.51f, 0.33f, 0.47f), art.Ink);
                Block(unit, "Screen casing", new(0, 0.24f, -0.204f), new(0.41f, 0.17f, 0.061f), art.Teal);
                Block(unit, "Screen backlight", new(0, 0.244f, -0.24f), new(0.32f, 0.082f, 0.022f), art.Mint);
                Block(unit, "Status bars", new(device * 0.08f, 0.248f, -0.253f), new(0.077f, 0.032f, 0.018f), art.Cream);
            }
            hall.presenter = MallPeople.Build(Group(exhibition, "Technology exhibitor", new(0.25f, 0.12f, 0.88f), 180f),
                art, false);
            hall.presenter.Dress(7, art.Jackets[4], art.Skin[1]);
            hall.liveDemonstrations = exhibition.gameObject;
            hall.audience = Group(stage, "Expo audience", new(0, 0, -4.4f));
            for (int spot = -1; spot <= 1; spot++)
                Block(hall.audience, "Viewing marker", new(spot * 0.67f, 0.013f, 0), new(0.38f, 0.017f, 0.38f), art.Teal);

            hall.Write("Book an expo\nAfter closing", running: false);
        }

        internal void Write(string detail, bool running)
        {
            schedule.text = detail;
            liveDemonstrations.SetActive(true);
            presenter.gameObject.SetActive(running);
        }

        private void Update()
        {
            if (presenter.gameObject.activeSelf)
                presenter.Work(0.35f + 0.26f * Mathf.Sin(Time.time * 3f));
        }
    }
}

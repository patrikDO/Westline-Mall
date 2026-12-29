using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallPlayCenter : MonoBehaviour
    {
        private Transform carousel;
        private TextMesh sign;
        internal OrbitBooth Booth { get; private set; }
        internal float CheerUntil { get; set; }

        internal static bool GalleryGuest(int visitor) => visitor % 5 == 0;
        private static int Ride(int visitor) => visitor - visitor / 5 - 1;

        private readonly MallExhibit[] attractions = new MallExhibit[3];
        public Vector3 DisplayPosition => carousel.position;
        internal Vector3 DisplayFor(int visitor)
        {
            if (GalleryGuest(visitor)) return Booth.Focus;
            int ride=Ride(visitor)%4;
            return ride==0 ? DisplayPosition : attractions[ride-1].Focus;
        }

        public Vector3 ViewingPosition(int visitor)
        {
            if (GalleryGuest(visitor)) return Booth.Audience(visitor/5);
            int ride=Ride(visitor)%4;
            return ride==0 ? transform.TransformPoint(new Vector3((visitor%3-1)*1.38f,0,-5.2f)) :
                attractions[ride-1].View(visitor);
        }

        public void SetOpen(bool open)
        {
            enabled = open;
            Booth.SetOpen(open);
            foreach (var ride in attractions) ride.enabled = open;
            sign.text = open ? "OPEN  /  FREE PLAY" : "CLOSED";
        }

        private void Update() => carousel.Rotate(Vector3.up, 22f * Time.deltaTime, Space.Self);

        public static void Build(Transform parent, MallArt art, Vector2Int approach)
        {
            float yaw = Mathf.Atan2(approach.x, approach.y) * Mathf.Rad2Deg;
            var offset = Quaternion.Euler(0, yaw, 0) * new Vector3(10.4f, 0, 16.2f);
            var root = Group(parent, "Little Orbit Play Center", offset, yaw + 90f);
            var center = root.gameObject.AddComponent<MallPlayCenter>();
            var room = Group(parent, "Orbit park", Vector3.zero, yaw);
            center.Booth = new OrbitBooth(room,art);
            center.attractions[0] = MallExhibit.Build(room, art, new(-15.6f,0,15.6f), 0);
            center.attractions[1] = MallExhibit.Build(room, art, new(15.6f,0,-15.6f), 1);
            center.attractions[2] = MallExhibit.Build(room, art, new(-15.6f,0,-15.6f), 2);
            var fixedFixtures = Group(root, "Play center fixtures", Vector3.zero);
            Block(fixedFixtures, "Rubber play floor", new(0, 0.012f, 0), new(13.6f, 0.024f, 9.4f), art.Teal);
            Block(fixedFixtures, "Viewing area", new(0, 0.013f, -5.32f), new(6.8f, 0.026f, 1.32f), art.Mint);
            Shape(PrimitiveType.Cylinder, fixedFixtures, "Ride plinth", new(0, 0.16f, 0),
                new(6.15f, 0.16f, 6.15f), art.Ink, solid: true);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Block(fixedFixtures, "Rail upright", new(side * 3.55f, 0.43f, i * 2.05f),
                        new(0.12f, 0.86f, 0.12f), art.Cream);
                }
                Block(fixedFixtures, "Play area rail", new(side * 3.55f, 0.79f, 0),
                    new(0.12f, 0.12f, 4.24f), art.Mustard, solid: true);
                Block(fixedFixtures, "Viewing bench", new(side * 5.03f, 0.43f, -3.16f),
                    new(1.75f, 0.16f, 0.56f), art.Wood, solid: true);
                for (int leg = -1; leg <= 1; leg += 2)
                    Block(fixedFixtures, "Bench leg", new(side * 5.03f + leg * 0.62f, 0.2f, -3.16f),
                        new(0.15f, 0.4f, 0.43f), art.Ink);
            }

            var sign = Group(root, "Play center marquee", new(0, 3.02f, -3.79f));
            for (int side = -1; side <= 1; side += 2)
                Block(fixedFixtures, "Marquee post", new(3f * side, 1.46f, -3.79f),
                    new(0.12f, 2.92f, 0.12f), art.Ink, solid: true);
            Block(fixedFixtures, "Marquee panel", new(0, 3.02f, -3.79f), new(6.18f, 1.04f, 0.17f), art.Ink);
            art.Lettering(sign, "LITTLE ORBIT", new(0, 0.23f, -0.10f), 0.084f, art.Cream.color);
            center.sign = art.Lettering(sign, "", new(0, -0.25f, -0.10f), 0.052f, art.Mint.color);

            center.carousel = Group(root, "Orbit carousel", new(0, 0.32f, 0));
            Shape(PrimitiveType.Cylinder, center.carousel, "Turning deck", new(0, 0.055f, 0),
                new(5.82f, 0.064f, 5.82f), art.Coral);
            Shape(PrimitiveType.Cylinder, center.carousel, "Center column", new(0, 1.05f, 0),
                new(0.39f, 1.05f, 0.39f), art.Cream);
            Shape(PrimitiveType.Sphere, center.carousel, "Orbit globe", new(0, 2.19f, 0),
                new(0.89f, 0.89f, 0.89f), art.Mustard);
            for (int i = 0; i < 3; i++)
            {
                var orbit = Group(center.carousel, "Orbit arm", Vector3.zero, i * 120f);
                var pod = Group(orbit, "Rocket seat", Vector3.forward * 1.87f, 90f);
                var color = i == 0 ? art.Mustard : i == 1 ? art.Mint : art.Teal;
                Block(pod, "Pod strut", new(0, 0.30f, 0), new(0.17f, 0.49f, 0.17f), art.Ink);
                Shape(PrimitiveType.Sphere, pod, "Pod body", new(0, 0.62f, 0), new(0.74f, 0.61f, 1.53f), color);
                Block(pod, "Seat cushion", new(0, 0.88f, -0.13f), new(0.48f, 0.09f, 0.52f), art.Ink);
                Block(pod, "Back rest", new(0, 1.01f, -0.37f), new(0.49f, 0.28f, 0.12f), art.Cream);
                Block(pod, "Tail fin", new(0, 0.85f, -0.66f), new(0.11f, 0.45f, 0.27f), color)
                    .transform.localRotation = Quaternion.Euler(-20f, 0, 0);
            }
            art.BatchFixtures(fixedFixtures, releaseWithScope: true);
            art.BatchFixtures(center.carousel, releaseWithScope: true);
            center.SetOpen(false);
        }
    }
}

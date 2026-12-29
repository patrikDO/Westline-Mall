using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallArcadeCabinet : MonoBehaviour
    {
        [SerializeField] private Transform screenMarker;
        private float demoUntil;

        internal void PlayDemo()
        {
            demoUntil = Time.time + 0.25f;
            if (enabled)
                return;
            screenMarker.gameObject.SetActive(true);
            enabled = true;
        }

        private void Update()
        {
            if (Time.time >= demoUntil)
            {
                screenMarker.gameObject.SetActive(false);
                enabled = false;
                return;
            }
            float step = Time.time * 5f;
            screenMarker.localPosition = new Vector3(Mathf.Sin(step) * 0.40f, 1.58f + Mathf.Cos(step * 0.6f) * 0.18f, -0.438f);
        }

        internal static Transform[] BuildRow(Transform row, MallArt art)
        {
            string[] machines = { "DRIFT CIRCUIT", "TWIN COMETS", "LIGHT RUN" };
            var points = new Transform[machines.Length];
            for (int i = 0; i < machines.Length; i++)
            {
                var paint = i == 0 ? art.Coral : i == 1 ? art.Teal : art.Packaging[4];
                var frame = Group(row, machines[i], new((i - 1) * 2.46f, 0, 3.68f));
                Block(frame, "Cabinet body", new(0, 0.50f, 0), new(1.42f, 1.0f, 0.89f), paint, true);
                Block(frame, "Control shelf", new(0, 1.08f, -0.25f), new(1.49f, 0.15f, 0.69f), art.Ink);
                Block(frame, "Screen housing", new(0, 1.62f, 0.04f), new(1.42f, 1.0f, 0.90f), art.Ink, true);
                Block(frame, "Screen glass", new(0, 1.62f, -0.419f), new(1.22f, 0.70f, 0.022f), art.Teal);
                Block(frame, "Machine marquee", new(0, 2.23f, 0.036f), new(1.48f, 0.31f, 0.94f), paint);
                art.Lettering(frame, machines[i], new(0, 2.23f, -0.446f), 0.032f, art.Cream.color);
                Block(frame, "Coin plate", new(0.34f, 0.63f, -0.457f), new(0.14f, 0.20f, 0.06f), art.Ink);
                Block(frame, "Coin slot", new(0.34f, 0.66f, -0.491f), new(0.062f, 0.013f, 0.012f), art.Cream);
                Shape(PrimitiveType.Cylinder, frame, "Joystick stem", new(-0.40f, 1.20f, -0.39f),
                    new(0.032f, 0.074f, 0.032f), art.Cream);
                Shape(PrimitiveType.Sphere, frame, "Joystick knob", new(-0.40f, 1.27f, -0.39f),
                    new(0.11f, 0.105f, 0.11f), paint);
                for (int lamp = 0; lamp < 3; lamp++)
                {
                    Shape(PrimitiveType.Cylinder, frame, "Play button", new(0.13f + lamp * 0.17f, 1.161f, -0.40f),
                        new(0.092f, 0.017f, 0.092f), lamp == 1 ? art.Coral : art.Mustard);
                    Block(frame, "Screen gate", new((lamp - 1) * 0.32f, 1.61f + (lamp % 2) * 0.13f, -0.433f),
                        new(0.16f, 0.08f, 0.015f), art.Mint);
                }
                var cabinet = frame.gameObject.AddComponent<MallArcadeCabinet>();
                cabinet.screenMarker = Block(frame, "Moving demo marker", new(0, 1.58f, -0.438f),
                    new(0.09f, 0.09f, 0.018f), art.Mustard).transform;
                cabinet.screenMarker.gameObject.SetActive(false);
                cabinet.enabled = false;
                points[i] = Group(frame, "Demo controls approach", new(0, 0, -1.02f));
            }
            return points;
        }
    }
}

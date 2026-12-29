using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallDemoRobot : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private TextMesh badge;
        [SerializeField] private Renderer indicator;
        [SerializeField] private Material normalIndicator;
        [SerializeField] private Material faultIndicator;
        [SerializeField] private Material mutedIndicator;
        [SerializeField] private string idleBadge;
        private bool parked;

        internal bool Faulted { get; private set; }

        internal static MallDemoRobot Build(Transform display, MallArt art, bool research)
        {
            var root = Group(display, research ? "Threadline research array" : "Switchyard demonstrator", new(0, 1.03f, 0));
            var demo = root.gameObject.AddComponent<MallDemoRobot>();
            demo.idleBadge = research ? "LAB ARRAY" : "DEMO";
            var housing = research ? art.Packaging[3] : art.Packaging[4];
            Shape(PrimitiveType.Cylinder, root, "Demo plinth", new(0, 0.09f, 0), new(0.72f, 0.083f, 0.64f), art.Ink);
            Block(root, "Demo body", new(0, 0.35f, 0), new(0.41f, 0.46f, 0.33f), housing);
            for (int side = -1; side <= 1; side += 2)
                Block(root, "Demo tread", new(side * 0.225f, 0.18f, 0), new(0.12f, 0.14f, 0.31f), art.Ink);
            demo.head = Group(root, "Sensor turret", new(0, 0.67f, 0));
            Block(demo.head, "Sensor head", Vector3.zero, new(0.47f, 0.24f, 0.33f), art.Ink);
            demo.indicator = Block(demo.head, "Sensor screen", new(0, 0.017f, -0.174f),
                new(0.33f, 0.104f, 0.031f), art.Mint).GetComponent<Renderer>();
            Block(demo.head, "Radio cap", new(0.14f, 0.176f, 0.01f), new(0.03f, 0.16f, 0.03f), art.Coral);
            if (research)
            {
                Shape(PrimitiveType.Cylinder, demo.head, "Research sensor ring", new(0, 0.116f, 0.028f),
                    new(0.36f, 0.027f, 0.36f), art.Cream);
                Block(demo.head, "Second antenna", new(-0.14f, 0.179f, 0.02f), new(0.034f, 0.16f, 0.034f), art.Mint);
            }
            var panel = Group(root, "Demo status plate", new(0, 0.15f, -0.36f));
            Block(panel, "Demo badge backing", Vector3.zero, new(0.64f, 0.23f, 0.062f), art.Ink);
            demo.badge = art.Lettering(panel, demo.idleBadge, new(0, 0, -0.035f), 0.027f, art.Cream.color);
            demo.normalIndicator = art.Mint;
            demo.faultIndicator = art.Coral;
            demo.mutedIndicator = art.Plaster;

            demo.SetStatus(false, false);
            var target = MallOffice.InteractionTarget(root, new(0.88f, 0.88f, 0.90f));
            target.center = Vector3.up * 0.42f;
            return demo;
        }

        internal void SetStatus(bool faulted, bool quiet)
        {
            Faulted = faulted;
            parked = quiet;
            indicator.sharedMaterial = faulted ? faultIndicator : parked ? mutedIndicator : normalIndicator;
            badge.text = faulted ? "FAULT" : parked ? "OFFLINE" : idleBadge;
            badge.characterSize = badge.text.Length <= 5 ? .019f : badge.text.Length <= 7 ? .014f : .011f;
        }

        private void Update()
        {
            float yaw = parked ? 0f : Mathf.Sin(Time.time * (Faulted ? 8.7f : 1.5f)) * (Faulted ? 36f : 18f);
            float tilt = Faulted ? Mathf.Sin(Time.time * 10.3f) * 13f : 0f;
            head.localRotation = Quaternion.Euler(tilt, yaw, 0f);
        }
    }
}

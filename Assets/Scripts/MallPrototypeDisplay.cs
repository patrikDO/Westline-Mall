using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallPrototypeDisplay
    {
        private readonly GameObject[] exhibits = new GameObject[6];
        private GameObject lantern;
        private GameObject quantum;
        private GameObject betaWave;
        private GameObject beacon;

        internal static MallPrototypeDisplay Build(Transform office, MallArt art)
        {
            var display = new MallPrototypeDisplay();
            var cabinet = Group(office, "Prototype cabinet", new(3.42f, 1.80f, 3.66f), 90f);
            Block(cabinet, "Cabinet frame", Vector3.zero, new(2.66f, 1.32f, 0.25f), art.Wood);
            Block(cabinet, "Recessed backing", new(0, -0.06f, -0.134f), new(2.54f, 1.09f, 0.038f), art.Mint);
            art.Lettering(cabinet, "PROTOTYPES", new(0, 0.576f, -0.163f), 0.028f, art.Cream.color);
            for (int row = 0; row < 2; row++)
            {
                float shelf = row == 0 ? -0.027f : -0.577f;
                Block(cabinet, "Oak shelf", new(0, shelf, -0.266f), new(2.5f, 0.055f, 0.29f), art.Wood);
            }

            var labels = new[] { "WATCH", "MAP", "RADIO", "GRAPPLE", "RAY", "SCOOTER" };
            for (int i = 0; i < labels.Length; i++)
            {
                var slot = Group(cabinet, labels[i] + " slot", new((i % 3 - 1) * 0.83f, i < 3 ? 0.23f : -0.31f, -0.23f));
                art.Lettering(slot, labels[i], new(0, -0.164f, -0.171f), 0.022f, art.Ink.color);
                var model = Group(slot, labels[i] + " exhibit", new(0, 0.035f, -0.041f));
                display.BuildDevice(model, art, (PrototypeRecipe)i);
                art.BatchFixtures(model);
                display.exhibits[i] = slot.gameObject;
                slot.gameObject.SetActive(false);
            }

            return display;
        }

        private void BuildDevice(Transform model, MallArt art, PrototypeRecipe recipe)
        {
            switch (recipe)
            {
                case PrototypeRecipe.FlashlightWatch:
                    var watch = Group(model, "Chronograph", Vector3.zero);
                    watch.localRotation = Quaternion.Euler(-51f, 0, 0);
                    watch.localScale = Vector3.one * 1.85f;
                    MallDevices.Watch(watch, art);
                    lantern = Emblem(model, "Lantern resonator", art.Mustard);
                    break;
                case PrototypeRecipe.Minimap:
                    Block(model, "Display case", Vector3.zero, new(0.29f, 0.214f, 0.09f), art.Ink);
                    Block(model, "Screen", new(0, 0.018f, -0.052f), new(0.24f, 0.148f, 0.022f), art.Mint);
                    Block(model, "Map corridor", new(0, 0.018f, -0.065f), new(0.142f, 0.028f, 0.016f), art.Teal);
                    Block(model, "Map corridor", new(0, 0.018f, -0.065f), new(0.032f, 0.105f, 0.016f), art.Teal);
                    MallDevices.Dial(model, new(-.048f,.018f,-.079f),.023f,.01f,art.Coral);
                    MallDevices.Dial(model, new(0,-.079f,-.047f),.027f,.011f,art.Bronze);
                    break;
                case PrototypeRecipe.GuardRadio:
                    MallDevices.Radio(Group(model, "Handset", new(0,-.05f,0)),art);
                    beacon = Emblem(model, "Dispatch beacon", art.Mustard);
                    break;
                case PrototypeRecipe.Grapple:
                    MallDevices.Grapple(Group(model, "Winch", new(-.045f,.015f,0),75),art);
                    quantum = Emblem(model, "Quantum upgrade", art.Mint);
                    break;
                case PrototypeRecipe.Mesmerizer:
                    MallDevices.Ray(Group(model, "Ray", new(-.055f,.02f,0),80),art,out _);
                    betaWave = Emblem(model, "Beta Wave upgrade", art.Coral);
                    break;
                case PrototypeRecipe.Scooter:
                    Block(model, "Scooter deck", new(0, -0.105f, 0), new(0.31f, 0.047f, 0.091f), art.Teal);
                    Block(model, "Steering tube", new(0.115f, 0.027f, 0), new(0.035f, 0.25f, 0.035f), art.Ink);
                    Block(model, "Bar", new(0.113f, 0.137f, 0), new(0.087f, 0.031f, 0.145f), art.Ink);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var wheel = Shape(PrimitiveType.Cylinder, model, "Wheel", new(0.117f * side, -0.145f, 0),
                            new(0.079f, 0.025f, 0.079f), art.Ink);
                        wheel.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                    }
                    break;
            }
        }

        private static GameObject Emblem(Transform model, string label, Material paint)
        {
            var badge = Block(model, label, new(-0.256f, 0, -0.056f), new(0.11f, 0.11f, 0.045f), paint);
            badge.transform.localRotation = Quaternion.Euler(0, 0, 45f);
            badge.SetActive(false);
            return badge;
        }

        internal void Write(MallProgression progression, bool lanternOwned, bool quantumOwned, bool betaWaveOwned, bool beaconOwned)
        {
            for (int i = 0; i < exhibits.Length; i++)
                exhibits[i].SetActive(progression.HasPrototype((PrototypeRecipe)i));
            lantern.SetActive(lanternOwned);
            quantum.SetActive(quantumOwned);
            betaWave.SetActive(betaWaveOwned);
            beacon.SetActive(beaconOwned);
        }
    }
}

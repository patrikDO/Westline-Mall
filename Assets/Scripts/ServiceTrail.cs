using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // The chevrons follow walkable corners. A closed wall never gets a straight-line shortcut.
    internal sealed class ServiceTrail
    {
        private readonly Transform root, battery;
        private readonly Transform[] arrows = new Transform[15];
        private readonly LineRenderer[] cells = new LineRenderer[3];
        private readonly MallWalkRoute path = new();
        private readonly LineRenderer[] rings = new LineRenderer[2];
        private float finishUntil;
        private Vector3 repairAt;
        private static readonly Color Cyan = new(.05f, .96f, 1f);
        private static readonly Color Edge = new(.035f, .19f, .26f);

        internal ServiceTrail(Transform geometry, MallArt art)
        {
            root = Group(geometry, "Service route", Vector3.zero);
            battery = Group(root, "Spare battery", Vector3.zero);
            art.Beveled(battery, "Housing", Vector3.zero, new(.54f,.31f,.09f), art.Navy);
            Block(battery, "Contact", new(.284f,0,0), new(.06f,.146f,.066f), art.Mustard);
            for (int i = 0; i < cells.Length; i++)
            {
                float x = .15f * (i-1);
                cells[i] = MallDevices.LightBar(battery, art, new(x,-.062f,-.055f), new(x,.062f,-.055f), .105f, Cyan);
            }
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = MallDevices.LightRing(root, art, 1f, .025f, i == 0 ? Cyan : MallDevices.Amber);
                rings[i].enabled = false;
            }
            for (int i = 0; i < arrows.Length; i++)
            {
                var arrow = arrows[i] = Group(root, "Service chevron", Vector3.zero);
                Chevron(arrow, .165f, Edge, 0);
                Chevron(arrow, .085f, Cyan, .006f);
            }

            void Chevron(Transform parent, float width, Color color, float up)
            {
                var line = MallDevices.LightBar(parent, art, new(-.35f,-.135f,0), new(0,.135f,0), width, color);
                line.alignment = LineAlignment.TransformZ;
                line.transform.localRotation = Quaternion.Euler(90f,0,0);
                line.transform.localPosition = Vector3.up * up;
                line.positionCount = 3;
                line.SetPosition(2, new(.35f,-.135f,0));
                line.numCornerVertices = 3;
            }
        }

        internal void Hide()
        {
            finishUntil = 0;
            root.gameObject.SetActive(false);
        }

        internal void Finish(Vector3 robot)
        {
            foreach (var arrow in arrows) arrow.gameObject.SetActive(false);
            repairAt = robot;
            finishUntil = Time.time + .7f;
        }

        internal void TickFinish()
        {
            if (finishUntil == 0) return;
            if (Time.time >= finishUntil)
            {
                Hide();
                return;
            }
            float age = .7f - (finishUntil - Time.time);
            battery.localScale = Vector3.one * Mathf.SmoothStep(1, 0, age / .28f);
            for (int i = 0; i < rings.Length; i++)
            {
                var line = rings[i];
                float t = (age - i * .14f) / .56f;
                line.enabled = t >= 0 && t < 1;
                if (!line.enabled) continue;
                line.transform.position = repairAt + Vector3.up * (.11f + t);
                line.transform.localScale = Vector3.one * (.41f + .12f * Mathf.Sin(t * Mathf.PI));
                line.widthMultiplier = .038f * (1 - t);
            }
        }

        internal void Show(MallPrototype mall, Vector3 goal, Vector3 robot, int reward)
        {
            if (!root.gameObject.activeSelf || finishUntil > 0)
            {
                finishUntil = 0;
                battery.localScale = Vector3.one;
                foreach (var ring in rings) ring.enabled = false;
                root.gameObject.SetActive(true);
            }
            var player = mall.PlayerPosition;
            battery.position = robot + Vector3.up * (1.20f + .045f * Mathf.Sin(Time.time * 4));
            var face = Vector3.ProjectOnPlane(robot - player, Vector3.up);
            if (face.sqrMagnitude > .001f) battery.rotation = Quaternion.LookRotation(face);
            for (int i = 0; i < cells.Length; i++)
                cells[i].startColor = cells[i].endColor = i < reward ? Cyan : reward == 0 ? MallDevices.Amber : Edge;

            int used = 0;
            if (mall.ReadWayfinding(path, goal, out _, out _))
            {
                float floor = root.position.y + .065f;
                float step = 1.45f + Mathf.Repeat(Time.time * 1.45f, 2.4f);
                player.y = floor;
                for (int i = 1; i < path.Corners.Count && used < arrows.Length; i++)
                {
                    Vector3 end = path.Corners[i];
                    end.y = floor;
                    var delta = end - player;
                    float length = delta.magnitude;
                    while (step < length && used < arrows.Length)
                    {
                        var arrow = arrows[used++];
                        if (!arrow.gameObject.activeSelf) arrow.gameObject.SetActive(true);
                        arrow.SetPositionAndRotation(player + delta * (step / length), Quaternion.LookRotation(delta));
                        step += 2.4f;
                    }
                    step -= length;
                    player = end;
                }
            }
            for (; used < arrows.Length; used++)
                if (arrows[used].gameObject.activeSelf) arrows[used].gameObject.SetActive(false);
        }
    }
}

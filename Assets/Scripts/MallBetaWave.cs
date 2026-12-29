using UnityEngine;

namespace Westline
{
    // Pooled world-space effect. The origin never follows the shooter or the person hit.
    internal sealed class MallBetaWave : MonoBehaviour
    {
        private const float Travel = .78f;
        private const float Radius = MallPrototype.BetaWaveRadius;
        private const int Segments = 96;
        private const float EchoDelay = .09f;
        private static readonly Color Lilac = new(.81f, .56f, 1f);
        private readonly LineRenderer[] rings = new LineRenderer[5];
        private float start;

        internal static float Arrival(float distance) => Travel * Mathf.Clamp01(distance / Radius);

        internal static MallBetaWave Build(MallArt art)
        {
            var root = new GameObject("Beta Wave");
            var effect = root.AddComponent<MallBetaWave>();
            for (int i = 0; i < effect.rings.Length; i++)
            {
                var line = MallDevices.LightBar(root.transform, art, Vector3.zero, Vector3.zero, .05f, Color.white);
                effect.rings[i] = line;
                line.loop = true;
                line.numCapVertices = 0;
                line.positionCount = Segments;
                for (int j = 0; j < Segments; j++)
                {
                    float angle = Mathf.PI * 2f * j / Segments;
                    line.SetPosition(j, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)));
                }
            }
            // Two inclined paths keep the wave readable when viewed edge-on.
            effect.rings[2].transform.localRotation = Quaternion.Euler(36, 37, 0);
            effect.rings[3].transform.localRotation = Quaternion.Euler(-36, 37, 0);
            return effect;
        }

        internal void Emit(Vector3 origin)
        {
            transform.position = origin;
            start = Time.time;
            gameObject.SetActive(true);
            LateUpdate();
        }

        private void LateUpdate()
        {
            float age = Time.time - start;
            if (age >= Travel + EchoDelay + .15f)
            {
                gameObject.SetActive(false);
                return;
            }

            for (int i = 0; i < rings.Length; i++)
            {
                var line = rings[i];
                bool echo = i == 1;
                bool arc = i == 2 || i == 3;
                bool glow = i == 4;
                float t = age - (echo ? EchoDelay : 0f);
                line.enabled = t >= 0f && t < Travel + .15f;
                if (!line.enabled) continue;
                float progress = Mathf.Clamp01(t / Travel);
                float r = Mathf.Max(.08f, Radius * progress);
                line.transform.localScale = Vector3.one * r;
                // Lift flat rings clear of the tiles, even on a shot aimed straight at the floor.
                line.transform.localPosition = Vector3.up * (echo ? .10f : .045f);
                float fade = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Travel * .69f, Travel + .15f, t));
                Color color = echo || i == 2 ? Lilac : MallDevices.Aqua;
                color.a = fade * (glow ? .18f : arc ? .57f : .97f);
                line.widthMultiplier = glow ? .32f : arc ? .035f : echo ? .062f : .092f;
                line.startColor = line.endColor = color;
            }
        }
    }
}

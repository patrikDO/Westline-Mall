using UnityEngine;

namespace Westline
{
    // Keep the signal on the affected person after the beam ends or the player switches tools.
    internal sealed class MallRayImpact : MonoBehaviour
    {
        private const float Lifetime = 1.85f;
        private const int Samples = 48;
        private static readonly Color Violet = new(.77f, .60f, 1f);
        private readonly LineRenderer[] bands = new LineRenderer[2];
        private readonly LineRenderer[] glints = new LineRenderer[6];
        private LineRenderer spiral;
        private Transform view;
        private float firedAt;

        internal static void Show(Component target, Transform view, MallArt art, float delay = 0f)
        {
            var root = MallArt.Group(target.transform, "Ray hit", Vector3.zero);
            var effect = root.gameObject.AddComponent<MallRayImpact>();
            effect.view = view;
            effect.firedAt = Time.time + delay;
            LineRenderer Stroke(float width, int points)
            {
                var line = MallDevices.LightBar(root, art, Vector3.zero, Vector3.zero, width, Color.white);
                line.positionCount = points;
                line.enabled = delay <= 0f;
                return line;
            }
            for (int i = 0; i < effect.bands.Length; i++) effect.bands[i] = Stroke(.036f, Samples);
            for (int i = 0; i < effect.glints.Length; i++) effect.glints[i] = Stroke(.019f, 9);
            effect.spiral = Stroke(.032f, Samples);
            effect.LateUpdate();
        }

        private void LateUpdate()
        {
            float age = Time.time - firedAt;
            if (age >= Lifetime || view == null)
            {
                Destroy(gameObject);
                return;
            }

            if (age < 0f) return;
            if (!spiral.enabled)
            {
                spiral.enabled = true;
                foreach (var glint in glints) glint.enabled = true;
            }
            transform.rotation = view.rotation;
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.25f, Lifetime, age));
            float sweep = Mathf.Clamp01(age / .85f);
            float bandAlpha = 1f - Mathf.SmoothStep(0f, 1f, sweep);
            var center = transform.InverseTransformDirection(Vector3.up);
            for (int i = 0; i < bands.Length; i++)
            {
                var band = bands[i];
                band.enabled = sweep < 1f;
                if (!band.enabled) continue;
                Color color = i == 0 ? MallDevices.Aqua : Violet;
                band.startColor = new Color(color.r, color.g, color.b, .05f * bandAlpha);
                band.endColor = new Color(color.r, color.g, color.b, bandAlpha);
                float radius = .38f + .12f * Mathf.Sin(sweep * Mathf.PI);
                for (int j = 0; j < Samples; j++)
                {
                    float p = j / (Samples - 1f);
                    float angle = sweep * 11f + i * Mathf.PI + p * 5.7f;
                    Vector3 ring = new(Mathf.Cos(angle) * radius, .20f + 1.15f * sweep + p * .65f, Mathf.Sin(angle) * radius);
                    band.SetPosition(j, transform.InverseTransformDirection(ring));
                }
            }

            float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / .22f));
            Vector3 crown = center * (2.14f + .055f * Mathf.Sin(age * 5f));
            spiral.startColor = new Color(1, 1, 1, fade);
            spiral.endColor = new Color(.38f, 1, .88f, fade);
            for (int j = 0; j < Samples; j++)
            {
                float p = j / (Samples - 1f);
                float angle = p * 11.2f - age * 5.4f;
                var spoke = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                spiral.SetPosition(j, crown + spoke * ((.02f + .165f * p) * grow));
            }
            for (int i = 0; i < glints.Length; i++)
            {
                var star = glints[i];
                float p = Mathf.Repeat(age * .93f + i * .37f, 1f);
                Vector3 pos = center * (.63f + p * 1.44f) +
                    Vector3.right * ((i % 2 == 0 ? 1 : -1) * (.41f + .09f * Mathf.Sin(i + p * 6f)));
                float brightness = fade * Mathf.Sin(p * Mathf.PI);
                Color tint = i % 3 == 1 ? Violet : MallDevices.Aqua;
                tint.a = brightness;
                star.startColor = star.endColor = tint;
                for (int j = 0; j <= 8; j++)
                {
                    float a = j * Mathf.PI / 4;
                    float r = (j % 2 == 0 ? .074f : .022f) * brightness;
                    star.SetPosition(j, pos + new Vector3(Mathf.Cos(a) * r * .76f, Mathf.Sin(a) * r, 0));
                }
            }
        }

        // Customers return to a pool. Never pass a previous hit to the next visitor.
        private void OnDisable()
        {
            if (!gameObject.activeInHierarchy) Destroy(gameObject);
        }
    }
}

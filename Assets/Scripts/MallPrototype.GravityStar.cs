using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed partial class MallEnemy
    {
        // Keep the foreman's wind-up anchored and preserve the thief's escape route.
        internal void PullToStar(Vector3 offset)
        {
            if (Foreman || visual.Down || !agent.isActiveAndEnabled || !agent.isOnNavMesh) return;
            if (Kind != HostileKind.Thief)
            {
                if (agent.hasPath) agent.ResetPath();
                stagger = Mathf.Max(stagger, Time.time + .12f);
                nextPlan = 0;
            }
            offset.y = 0;
            float distance = offset.magnitude;
            if (distance <= .72f) return;
            var inward = offset / distance;
            float step = Mathf.Min(10f * Time.deltaTime, distance - .72f);
            agent.Move((inward + Vector3.Cross(Vector3.up, inward) * .32f) * step);
        }
    }

    public sealed partial class MallPrototype
    {
        private const float StarCharge = 5f, StarPull = 1.6f, StarFlash = .36f;
        internal const int GoldStarBlocks = 4;
        internal bool GravityStar => Tickets >= OrbitRound.Gravity;
        internal bool GoldStar => GravityStar && ModelWins >= GoldStarBlocks;
        private float StarReach => GoldStar ? 9f : 6f;
        private float nextStar, starEnd;
        private bool starPulling;
        private Transform starRoot, starPlanet;
        private LineRenderer starBand, starEdge, starOrbit;
        private readonly LineRenderer[] streams = new LineRenderer[9];
        private readonly System.Collections.Generic.List<LineRenderer> pullTrails = new();
        private Color StarColor => GoldStar ? MallDevices.Amber : new Color(.77f, .49f, 1f);

        private void BankStar(Vector3 at)
        {
            if (!GravityStar || Time.time < nextStar) return;
            nextStar = Time.time + StarCharge;
            var raised = at + Vector3.up * .52f;
            BeginStar(Physics.Linecast(at, raised, 1, QueryTriggerInteraction.Ignore) ? at : raised, StarPull);
        }

        private void BeginStar(Vector3 at, float duration)
        {
            if (starRoot == null)
            {
                starRoot = Group(transform, "Gravity Star", Vector3.zero);
                starPlanet = Group(starRoot, "Pocket planet", Vector3.zero);
                Shape(PrimitiveType.Sphere, starPlanet, "Core", Vector3.zero, Vector3.one * .65f, art.Navy);
                Shape(PrimitiveType.Sphere, starPlanet, "Equator", Vector3.zero, new(.67f,.18f,.67f), art.Lamp);
                starOrbit = MallDevices.LightRing(starPlanet, art, .58f, .063f, StarColor);
                Shape(PrimitiveType.Sphere, starPlanet, "Moon", Vector3.right * .58f, Vector3.one * .16f, art.Mustard);
                starEdge = MallDevices.LightRing(starRoot, art, 1f, .038f, StarColor);
                for (int i = 0; i < streams.Length; i++)
                {
                    var streak = streams[i] = MallDevices.LightBar(starRoot, art, Vector3.zero, Vector3.zero, .075f, StarColor);
                    streak.positionCount = 14;
                    streak.widthMultiplier = 1;
                    streak.startWidth = .08f;
                    streak.endWidth = .01f;
                }
            }
            starRoot.position = at;
            starRoot.gameObject.SetActive(true);
            starOrbit.startColor = starOrbit.endColor = StarColor;
            starPulling = true;
            starEnd = Time.time + duration;
            DrawStar(duration);
        }

        private void UpdateStar()
        {
            if (starRoot == null || !starRoot.gameObject.activeSelf) return;
            float left = starEnd - Time.time;
            if (starPulling)
            {
                bool burst = left <= 0;
                int trails = 0;
                for (int i = hostiles.Count - 1; i >= 0; --i) Affect(hostiles[i]);
                if (ThiefBody != null && !hostiles.Contains(ThiefBody)) Affect(ThiefBody);
                for (int i = trails; i < pullTrails.Count; i++) pullTrails[i].enabled = false;
                if (burst) starPulling = false;

                void Affect(MallEnemy enemy)
                {
                    if (enemy == null || !enemy.Dangerous) return;
                    var target = enemy.transform.position + Vector3.up;
                    var delta = target - starRoot.position;
                    if (delta.sqrMagnitude > StarReach * StarReach ||
                        Physics.Linecast(starRoot.position, target, 1, QueryTriggerInteraction.Ignore)) return;
                    if (!burst)
                    {
                        if (!enemy.Foreman && !enemy.GetComponent<MallPersonVisual>().Down)
                            DrawPullTrail(trails++, target, left);
                        enemy.PullToStar(-delta);
                        return;
                    }
                    var away = Vector3.ProjectOnPlane(delta, Vector3.up).normalized;
                    if (HitPerson(enemy.GetComponent<MallPersonVisual>(), away * 7f + Vector3.up * 4f,
                        false, GoldStar ? 125 : 80)) contactTime = Time.time;
                }
            }
            if (left <= -StarFlash) starRoot.gameObject.SetActive(false);
            else DrawStar(left);
        }

        // Keep the pull readable when an enemy blocks the player's view of the planet.
        private void DrawPullTrail(int index, Vector3 at, float left)
        {
            if (index == pullTrails.Count)
            {
                var trail = MallDevices.LightBar(starRoot, art, Vector3.zero, Vector3.zero, .053f, StarColor);
                trail.positionCount = 44;
                trail.widthMultiplier = 1;
                trail.startWidth = .09f;
                trail.endWidth = .012f;
                for (int i = 0; i < trail.positionCount; i++)
                {
                    float u = i / (trail.positionCount - 1f);
                    float a = u * 3.6f * Mathf.PI;
                    float r = .54f + .11f * u;
                    trail.SetPosition(i, new Vector3(r * Mathf.Cos(a), .53f - u, r * Mathf.Sin(a)));
                }
                pullTrails.Add(trail);
            }
            var line = pullTrails[index];
            line.enabled = true;
            line.startColor = Color.Lerp(StarColor, Color.white, .47f);
            line.endColor = StarColor;
            line.transform.position = at;
            line.transform.localRotation = Quaternion.Euler(12, -left * 485, -13);
            float size = 1 + .08f * Mathf.Sin(left * 16);
            line.transform.localScale = new Vector3(size, 1, size);
        }

        private void PoseStarBand()
        {
            if (!GravityStar) return;
            if (starBand == null)
            {
                starBand = MallDevices.LightRing(launcher, art, .129f, .009f, StarColor);
                starBand.transform.localPosition = new(0, 0, .284f);
                starBand.transform.localRotation = Quaternion.Euler(72, 0, 20);
            }
            float charge = Mathf.Clamp01(1 - TimeLeft(nextStar) / StarCharge);
            starBand.startColor = starBand.endColor = charge == 1 ? StarColor : Color.Lerp(art.Navy.color, StarColor, charge * .82f);
            starBand.widthMultiplier = charge == 1 ? .011f : .002f + .005f * charge;
        }

        private void DrawStar(float left)
        {
            float t = 1f - Mathf.Clamp01(left / StarPull);
            float blast = Mathf.Clamp01(-left / StarFlash);
            var tint = StarColor;
            starPlanet.localRotation = Quaternion.Euler(21, 0, -24) * Quaternion.Euler(0, t * 900, 0);
            starPlanet.localScale = Vector3.one * ((1 + .16f * Mathf.Sin(36 * t)) * (1 - blast));
            starEdge.transform.localScale = Vector3.one * StarReach * (starPulling ? 1 : blast * (2 - blast));
            starEdge.widthMultiplier = starPulling ? .032f : .2f * (1 - blast);
            starEdge.startColor = starEdge.endColor = starPulling ? tint : Color.Lerp(Color.white, tint, blast);
            for (int i = 0; i < streams.Length; ++i)
            {
                var line = streams[i];
                float phase = Mathf.Repeat(t * 2.4f + i * .36f, 1);
                line.startColor = i % 3 == 1 ? Color.white : tint;
                line.endColor = new Color(tint.r, tint.g, tint.b, 0);
                for (int j = 0; j < line.positionCount; ++j)
                {
                    float u = j / 13f;
                    float r = starPulling ? Mathf.Clamp01(1 - phase + u * .29f) : blast * (1 - .61f * u);
                    float angle = i * (2 * Mathf.PI / streams.Length) + t * 5 - (starPulling ? r * 1.9f : 0);
                    float h = (.15f + .14f * (i % 3)) * Mathf.Sin(i + r * 5);
                    line.SetPosition(j, new Vector3(r * StarReach * Mathf.Cos(angle), h, r * StarReach * Mathf.Sin(angle)));
                }
            }
        }
    }
}

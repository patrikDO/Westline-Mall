using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const float SweepHalfLength = 9f, SweepHalfWidth = 1.58f;
        private const int MaxVaults = 3;
        private MallSweepRig sweepRig;
        // Axis 0 is idle. Otherwise the rig travels along one of the four cardinal axes.
        private int sweepAxis, sweepResult, vaults;
        private float sweepLane, sweepAge, sweepDelay, sweptAt;
        private Vector3 lastRunner;
        private float SweepSpeed => ModelWins >= 6 ? 13f : 9f;
        private float SweepTravel => 2f * SweepHalfLength / SweepSpeed;
        private Vector3 SweepForward => sweepAxis switch
        {
            1 => Vector3.forward, 2 => Vector3.right, 3 => Vector3.back, _ => Vector3.left
        };
        private Vector3 SweepSide => Vector3.Cross(Vector3.up, SweepForward);
        private Vector3 SweepMiddle => ModelCenter + SweepSide * sweepLane;
        private float SweepDistance(float age) => Mathf.Clamp(age * SweepSpeed, 0, 2f * SweepHalfLength);
        internal int SweepBonus => vaults * 25;
        internal bool SweepEnabled => ModelWins >= 3;

        internal string SweepCue
        {
            get
            {
                if (!ModelsFighting || sweepAxis == 0) return null;
                if (sweepResult == 2) return $"Clean sweep   +${SweepBonus}";
                if (sweepResult != 0) return null;
                Vector3 p = PlayerPosition - SweepMiddle;
                if (p.y > 2.25f || Mathf.Abs(Vector3.Dot(p,SweepSide)) > SweepHalfWidth) return "Lane clear";
                float eta = (Vector3.Dot(p,SweepForward) + SweepHalfLength) / SweepSpeed - sweepAge;
                if (eta < 0) return null;
                return eta <= .49f ? "JUMP!" : "Jump the sweeper";
            }
        }

        private void StopSweep()
        {
            sweepAxis = sweepResult = 0;
            sweptAt = sweepAge = sweepDelay = sweepLane = 0;
            sweepRig?.Hide();
        }

        private void StartSweep()
        {
            // Start in front of the camera where possible. Lock the lane when the lights appear.
            var view = PlayerHeading;
            sweepAxis = Mathf.Abs(view.z) >= Mathf.Abs(view.x) ?
                (view.z >= 0 ? 3 : 1) : (view.x >= 0 ? 4 : 2);
            if (Vector3.Dot(PlayerPosition - ModelCenter,SweepForward) < -4.5f)
                sweepAxis = (sweepAxis + 1) % 4 + 1;
            sweepLane = Mathf.Clamp(Vector3.Dot(PlayerPosition - ModelCenter,SweepSide),-6.2f,6.2f);
            sweepAge = -1.24f;
            sweepResult = 0;
            lastRunner = PlayerPosition;
            ShowSweep();
        }

        private void ShowSweep()
        {
            sweepRig ??= new MallSweepRig(transform,art);
            sweepRig.Draw(SweepMiddle, SweepForward, SweepHalfLength, SweepHalfWidth, sweepAge,
                SweepDistance(sweepAge), sweepResult, sweepAge - sweptAt, SweepDistance(sweptAt));
        }

        private void TickSweep()
        {
            if (!SweepEnabled) return;
            if (sweepAxis == 0)
            {
                sweepDelay = Mathf.Max(0, sweepDelay - Time.deltaTime);
                Vector3 offset = PlayerPosition - ModelCenter;
                if (sweepDelay == 0 && Mathf.Max(Mathf.Abs(offset.x),Mathf.Abs(offset.z)) < 7.8f)
                    StartSweep();
                return;
            }
            float previous = sweepAge;
            sweepAge += Time.deltaTime;
            if (sweepResult == 0 && sweepAge >= 0)
            {
                var start = SweepMiddle - SweepForward * SweepHalfLength;
                // Intersect the moving brush with the player's path, even on a long frame.
                var from = lastRunner - start - SweepForward * SweepDistance(previous);
                var to = PlayerPosition - start - SweepForward * SweepDistance(sweepAge);
                if ((PlayerPosition-lastRunner).sqrMagnitude > 16) from = to; // teleports
                float a = Vector3.Dot(from,SweepForward), b = Vector3.Dot(to,SweepForward);
                float t = Mathf.InverseLerp(a,b,0);
                var contact = Vector3.Lerp(from,to,t);
                if (contact.y <= 2.25f && Mathf.Abs(Vector3.Dot(contact,SweepForward)) <= .36f &&
                    Mathf.Abs(Vector3.Dot(contact,SweepSide)) <= SweepHalfWidth)
                {
                    sweptAt = Mathf.Min(sweepAge, SweepTravel);
                    if (contact.y < .45f)
                    {
                        sweepResult = 1;
                        HurtPlayer(26);
                    }
                    else
                    {
                        sweepResult = 2;
                        VaultSweep(start + SweepForward * SweepDistance(sweepAge));
                    }
                }
            }
            lastRunner = PlayerPosition;
            if (sweepAge >= SweepTravel && (sweepResult != 2 || sweepAge - sweptAt >= .43f))
            {
                StopSweep();
                sweepDelay = ModelWins >= 6 ? 2.1f : 3.6f;
            }
            else ShowSweep();
        }

        private void VaultSweep(Vector3 center)
        {
            vaults = Mathf.Min(MaxVaults,vaults+1);
            nextBlast = Time.time;
            // The shock affects rogue displays only, even in a crowd.
            foreach (var e in hostiles)
            {
                if (e == null || e.Kind != HostileKind.Model || !e.Dangerous) continue;
                Vector3 delta = e.transform.position - center;
                if (delta.sqrMagnitude > 25f ||
                    Physics.Linecast(center+Vector3.up, e.transform.position+Vector3.up, 1, QueryTriggerInteraction.Ignore)) continue;
                var visual = e.GetComponent<MallPersonVisual>();
                if (visual == null || visual.Down) continue;
                e.InterruptSlam(center);
                HitPerson(visual,delta.normalized * 6f + Vector3.up * 4f,false,100);
            }
        }

        private static bool ValidSweep(ModelRun m, int wins)
        {
            if (m.Vaults < 0 || m.Vaults > MaxVaults || !ValidTimer(m.SweepDelay) || m.SweepDelay > 3.61f ||
                !float.IsFinite(m.SweepLane) || Mathf.Abs(m.SweepLane) > 6.21f ||
                !float.IsFinite(m.SweepAge) || !ValidTimer(m.SweptAt) || m.SweptAt > 2.01f) return false;
            if (m.SweepAxis == 0)
                return m.SweepResult == 0 && m.SweepAge == 0 && m.SweepLane == 0 && m.SweptAt == 0 &&
                    (wins >= 3 && m.Round > 0 || m.Vaults == 0 && m.SweepDelay == 0);
            return wins >= 3 && m.Round > 0 && m.SweepAxis is >= 1 and <= 4 && m.SweepDelay == 0 &&
                m.SweepAge >= -1.25f && m.SweepAge <= (wins >= 6 ? 1.39f : 2.01f) + (m.SweepResult == 2 ? .44f : 0f) &&
                (m.SweepResult == 0 ? m.SweptAt == 0 :
                    m.SweepResult is 1 or 2 && m.SweptAt <= m.SweepAge && (m.SweepResult != 2 || m.Vaults > 0));
        }

        private void RestoreSweep(ModelRun m)
        {
            vaults = m.Vaults;
            sweepDelay = m.SweepDelay;
            if (m.SweepAxis == 0) return;
            sweepAxis = m.SweepAxis;
            sweepLane = m.SweepLane;
            sweepAge = m.SweepAge;
            // Loading restores feet to the floor. Give the player time to jump again if a brush is imminent.
            if (m.SweepResult == 0)
            {
                float toPlayer = Vector3.Dot(PlayerPosition - SweepMiddle,SweepForward) + SweepHalfLength;
                float eta = toPlayer / SweepSpeed - sweepAge;
                if (toPlayer >= 0 && eta >= 0 && eta < .56f &&
                    Mathf.Abs(Vector3.Dot(PlayerPosition - SweepMiddle,SweepSide)) <= SweepHalfWidth)
                    sweepAge -= .56f - eta;
            }
            sweepResult = m.SweepResult;
            sweptAt = m.SweptAt;
            lastRunner = PlayerPosition;
            ShowSweep();
        }
    }
}

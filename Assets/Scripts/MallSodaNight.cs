using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private bool selectSoda;
        private MallCheckpoint.SodaRun soda;
        private MallSodaCan can;
        private float sodaHitTime;
        private AudioClip sodaClip;
        private AudioSource sodaSound;
        internal bool SodaActive => soda != null;
        internal bool PopBoots => player.PopBoots;
        internal bool NoSpills { get; private set; }
        internal bool CleanRun => SodaActive && !soda.Spilled;
        internal const int CleanBonus = 5000;
        internal Vector3 SodaTarget => soda.Stops[round];
        internal int CansPopped => round;
        internal int CanHealth => soda.HitsLeft;
        internal string SodaBlock => BlockId(MapCellAt(SodaTarget));
        internal int SodaPrize => NightPrize(false) + 8000;
        internal float SodaTime => soda.Duration;
        private float Windup => 1.55f-.22f*round;
        private float WaveSpeed => 8f + round;
        private const float WakeRange = 18f;
        internal float SodaRadius => Mathf.Max(0,soda.Clock-Windup)*WaveSpeed;
        internal float CanDistance => Vector3.ProjectOnPlane(PlayerPosition-SodaTarget,Vector3.up).magnitude;
        internal float RingLead => soda.Clock<0 || soda.Crossed ? float.PositiveInfinity :
            Windup-soda.Clock + CanDistance/WaveSpeed;
        internal bool JetReady => Time.time >= nextBlast;
        internal string CanName => round switch { 0 => "Fizzy Fury", 1 => "Lime Crime", _ => "King Grape" };
        internal bool CanInRange => InCanCone(player.View.transform.position,PlayerHeading);

        // Route through public blocks and place the expo stop first or last.
        // A route gets a walking allowance based on the actual path around fixtures.
        private Vector3[] PlanNightRoute(MallExpoHall hall, bool startAtExpo, out float distance)
        {
            var origin=hall.transform.position;
            var path=new NavMeshPath();
            var corners=new List<Vector3>();
            var cells=new List<Vector2Int>(expansions) { Vector2Int.zero };
            cells.Remove(hall.Cell);
            cells.Sort((a,b) => (a-hall.Cell).sqrMagnitude.CompareTo((b-hall.Cell).sqrMagnitude));
            var stops=new List<Vector3>();
            var from=origin;
            float metres=0;
            distance=0;
            bool Reach(Vector3 a, Vector3 b, out float length)
            {
                length=0;
                IReadOnlyList<Vector3> route;
                if (MallWalkRoute.HasPath(a,b,path)) route=path.corners;
                else if (layout.TryBuildSectionRoute(a,b,out _,corners)) route=corners;
                else return false;
                for (int j=1;j<route.Count;j++) length+=Vector3.Distance(route[j-1],route[j]);
                return true;
            }
            bool Place(Vector3 point)
            {
                if (!NavMesh.SamplePosition(point,out var floor,.65f,NavMesh.AllAreas) ||
                    Physics.CheckCapsule(floor.position+Vector3.up*1.22f,floor.position+Vector3.up*1.65f,
                        1.18f,1,QueryTriggerInteraction.Ignore) || !Reach(from,floor.position,out float length) ||
                    !Reach(floor.position,origin,out _)) return false;
                stops.Add(floor.position);
                metres+=length;
                from=floor.position;
                return true;
            }
            if (startAtExpo && !Place(origin)) return null;
            int needed=startAtExpo ? 3 : 2;
            int count=Mathf.Min(5,cells.Count);
            for (int i=0; i<count && stops.Count<needed; i++)
            {
                var cell=cells[(i+(int)((long)Day+NightWins)%count)%count];
                if (!layout.TryGetSectionCenter(cell,out var middle)) continue;
                if (Place(middle)) continue;
                for(int j=0;j<4;j++)
                {
                    var d=RouteForWave(j);
                    if (Place(middle+new Vector3(d.x,0,d.y)*5.5f)) break;
                }
            }
            // Even an expo next to just one public block has a full course.
            for (int j=0;j<4 && stops.Count<needed;j++)
            {
                var offset=RouteForWave(j);
                Place(origin+new Vector3(offset.x,0,offset.y)*20);
            }
            if (stops.Count!=needed || (!startAtExpo && !Place(origin))) return null;
            distance=metres;
            return stops.ToArray();
        }

        internal bool StartSoda(MallExpoHall hall)
        {
            if (!progression.QuackPackOwned || NightActive || NightWonToday || Phase!=DayPhase.Ready ||
                Collecting || hall==null || !expoHalls.ContainsValue(hall) || MapCellAt(PlayerPosition)!=hall.Cell)
                return false;
            var stops=PlanNightRoute(hall,false,out float distance);
            if (stops==null || !StartNight(hall)) return false;
            var course=new MallCheckpoint.SodaRun
            {
                Stops=stops, HitsLeft=2, Clock=-1,
                Duration=Mathf.Max(65,Mathf.Ceil(35+(distance+12)/4.5f))
            };
            nightEndsAt=Time.time+course.Duration;
            roundAt=0;
            StartCan(course);
            return true;
        }

        private void StartCan(MallCheckpoint.SodaRun course)
        {
            soda=course;
            selectSoda=true;
            selectBlackout=false;
            sodaHitTime=-1;
            can ??= new MallSodaCan(transform,art);
            can.Place(SodaTarget,round);
            can.Pose(PlayerPosition,0,SodaRadius);
            Physics.SyncTransforms();
        }

        private bool InCanCone(Vector3 origin, Vector3 forward)
        {
            if (!SodaActive) return false;
            var point=SodaTarget+Vector3.up*1.39f;
            var offset=point-origin;
            float depth=Vector3.Dot(offset,forward);
            float radius=.88f+depth*.69f;
            return depth>0 && offset.sqrMagnitude<=BlastRange*BlastRange &&
                offset.sqrMagnitude-depth*depth<=radius*radius &&
                (!Physics.Linecast(origin,point,out var hit,1,QueryTriggerInteraction.Ignore) || hit.collider==can.Shell);
        }

        private bool HitCan()
        {
            if (!SodaActive || IsPaused || Time.time>=nightEndsAt || Time.time-sodaHitTime<.29f) return false;
            sodaHitTime=Time.time;
            can.Dent();
            if (--soda.HitsLeft>0)
            {
                SodaPop(.78f + .11f*round);
                return true;
            }
            can.Burst();
            SodaPop(1.48f);
            if (round==2)
            {
                EndNight(true);
                return true;
            }
            round++;
            soda.HitsLeft=round+2;
            soda.Clock=-1;
            soda.Crossed=false;
            StartCan(soda);
            return true;
        }

        private void UpdateSoda()
        {
            if (Time.time>=nightEndsAt || Phase!=DayPhase.Ready)
            {
                if (Phase==DayPhase.Ready) ReturnToExpo("Time's up!");
                else EndNight(false);
                return;
            }
            float distance=CanDistance;
            float old=soda.Clock;
            if (old<0)
            {
                if (distance<=WakeRange) soda.Clock=0;
            }
            else soda.Clock+=Time.deltaTime;
            float radius=SodaRadius;
            if (old<0 && soda.Clock>=0) SodaPop(.64f);
            if (old<Windup && soda.Clock>=Windup) SodaPop(1.1f);
            // Sweep the leading edge. A jump consumes that crossing even if the
            // player lands before the wave finishes, and walls shelter the far side.
            if (!soda.Crossed && radius>0 && radius+.22f>=distance && distance<=WakeRange+.22f)
            {
                soda.Crossed=true;
                Vector3 point=SodaTarget+Vector3.up*.32f;
                if (PlayerPosition.y-SodaTarget.y<.38f &&
                    !Physics.Linecast(point,new Vector3(PlayerPosition.x,point.y,PlayerPosition.z),1,QueryTriggerInteraction.Ignore))
                    HurtPlayer(34+8*round);
                if (!SodaActive) return;
            }
            if (radius>=WakeRange)
            {
                soda.Clock=distance<=WakeRange ? 0 : -1;
                soda.Crossed=false;
                if (soda.Clock==0) SodaPop(.64f);
            }
            float pressure=soda.Clock<=0 || SodaRadius>0 ? 0 : Mathf.Clamp01(soda.Clock/Windup);
            can.Pose(PlayerPosition,pressure,SodaRadius);
        }

        private void RestoreSoda(MallCheckpoint save,MallExpoHall hall)
        {
            var course=save.Soda;
            if (!progression.QuackPackOwned || course?.Stops==null || course.Stops.Length!=3 ||
                save.NightEnemies.Length!=0 || save.DuckHealth!=0 || save.NightRound>2 ||
                course.HitsLeft<1 || course.HitsLeft>save.NightRound+2 ||
                !float.IsFinite(course.Duration) || course.Duration<65 || save.NightTime>course.Duration+.01f ||
                !float.IsFinite(course.Clock) || course.Clock< -1 || course.Clock>3.81f) return;
            foreach(var stop in course.Stops)
                if (!float.IsFinite(stop.sqrMagnitude) || !layout.HasSection(MapCellAt(stop)) ||
                    !NavMesh.SamplePosition(stop,out _,.7f,NavMesh.AllAreas)) return;
            arena=hall;
            round=save.NightRound;
            roundAt=0;
            nightEndsAt=Time.time+save.NightTime;
            StartCan(course);
        }

        private void ReturnToExpo(string reason)
        {
            var desk = arena.Approach;
            EndNight(false);
            HolsterGadget();
            // Only a knockout or timeout moves the player. Voluntary exits leave them in place.
            if (player.RestoreCheckpointPose(desk,0,4))
                nightResult = reason+"  ·  Retry at desk";
        }

        internal void AbandonNight() => EndNight(false);

        private void SodaPop(float pitch)
        {
            if (sodaSound==null)
            {
                sodaSound=gameObject.AddComponent<AudioSource>();
                sodaSound.playOnAwake=false;
                const int rate=24000;
                var samples=new float[4800];
                var rng=new System.Random(882);
                float angle=0;
                for (int i=0;i<samples.Length;i++)
                {
                    float t=i/(float)rate;
                    angle+=2*Mathf.PI*(205+570*(1-Mathf.Exp(-21*t)))/rate;
                    samples[i]=Mathf.Min(1,800*t)*Mathf.Exp(-26*t)*
                        (.73f*Mathf.Sin(angle)+.23f*((float)rng.NextDouble()*2-1));
                }
                sodaClip=AudioClip.Create("Bottle pop",samples.Length,1,rate,false);
                sodaClip.SetData(samples,0);
                sodaSound.clip=sodaClip;
            }
            sodaSound.pitch=pitch;
            sodaSound.volume=.39f;
            sodaSound.Play();
        }

        private void UnlockBoots()
        {
            player.PopBoots=true;
            player.OnAirJump=() => SodaPop(1.74f);
        }
    }
}

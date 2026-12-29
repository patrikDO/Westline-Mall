using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    [System.Serializable]
    internal sealed class BlackoutRun
    {
        public Vector3[] Stops;
        public float Duration, Age, Charge, Delay;
        public int Cleared, Caster = -1, Turn;
        public float[] Exposure = new float[3];
        public Vector3 Strike;

        internal bool Alive(int id) => (Cleared & (1 << id)) == 0;
        internal bool AllClear(int panel) => Cleared == (2 << panel) - 1;
    }

    public sealed partial class MallPrototype
    {
        private bool selectBlackout;
        private BlackoutRun blackout;
        private MothTower tower;
        private Color clearFog;
        private const float LockTime = 1.44f;
        internal bool BlackoutActive => blackout != null;
        internal int LightsPrize => NightPrize(false) + 11500;
        internal int LitPanels => round;
        internal Vector3 BreakerTarget => blackout.Stops[round];
        internal string BreakerBlock => BlockId(MapCellAt(BreakerTarget));
        internal bool GridClear => blackout.AllClear(round);
        internal bool WarningActive => blackout.Caster >= 0;
        internal float StrikeLead => blackout.Delay;
        internal Vector3 LiveStrike => blackout.Strike;
        internal Vector3 PanelAim => BreakerTarget + Vector3.up * 1.38f;
        internal Vector3 MothAim(int i) => tower.Moths[i].Body.position;
        internal bool MothUp(int i) => blackout.Alive(i);
        internal bool InStrike => WarningActive && FlatDistance(PlayerPosition, blackout.Strike) <= StrikeRange;
        internal int Watching { get; private set; } = -1;
        internal float ChargeReadout => GridClear ? blackout.Charge :
            Watching >= 0 ? blackout.Exposure[Watching] : 0;
        internal const float StrikeRange = 2.25f;

        private static float FlatDistance(Vector3 a, Vector3 b) =>
            Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;

        internal bool StartBlackout(MallExpoHall hall)
        {
            if (!PopBoots || !progression.WatchBuilt || NightActive || NightWonToday || Collecting ||
                Phase!=DayPhase.Ready || hall==null || !expoHalls.ContainsValue(hall) ||
                MapCellAt(PlayerPosition)!=hall.Cell) return false;
            var route = PlanNightRoute(hall,true,out float metres);
            if (route==null || !StartNight(hall)) return false;
            var run = new BlackoutRun
            {
                Stops=route, Duration=Mathf.Max(80,Mathf.Ceil(52 + metres/4.4f)), Delay=3.35f
            };
            EquipGadget(PrototypeRecipe.FlashlightWatch);
            if (!watch.Lit) watch.ToggleBeam();
            BeginBlackout(run, run.Duration);
            return true;
        }

        private void BeginBlackout(BlackoutRun run, float seconds)
        {
            blackout=run;
            selectBlackout=true;
            selectSoda=false;
            roundAt=0;
            nightEndsAt=Time.time+seconds;
            clearFog=RenderSettings.fogColor;
            RenderSettings.fogColor=new Color(.047f,.075f,.155f);
            tower ??= new MothTower(transform,art);
            PowerPanel();
        }

        private void PowerPanel()
        {
            Watching=-1;
            tower.Place(BreakerTarget);
            tower.Pose(blackout,round,PlayerPosition);
            UpdateTradingLighting();
            mallAudio.PlayLightSwitch(BreakerTarget);
        }

        private void StopBlackout()
        {
            blackout=null;
            Watching=-1;
            tower.Hide();
            RenderSettings.fogColor=clearFog;
            UpdateTradingLighting();
        }

        // The watch has a forgiving central cone. Solid shop walls always occlude the beam.
        private bool Occluded(Vector3 origin, Vector3 target, bool panel) =>
            Physics.Linecast(origin,target,out var hit,1,QueryTriggerInteraction.Ignore) &&
            !(panel && tower.IsPanel(hit.collider));

        private float BeamScore(Vector3 spot,float radius,bool panel=false)
        {
            if (!watch.Lit) return -1;
            Vector3 eye=player.View.transform.position;
            Vector3 to=spot-eye;
            float d=to.magnitude;
            if (d<.02f || d>15f) return -1;
            float dot=Vector3.Dot(to,PlayerHeading)/d;
            if (dot<.78f || dot<1f-Mathf.Max(.024f,.5f*radius*radius/(d*d)) ||
                Occluded(eye,spot,panel)) return -1;
            return dot;
        }

        private void UpdateBlackout()
        {
            if (Time.time>=nightEndsAt || Phase!=DayPhase.Ready)
            {
                if (Phase==DayPhase.Ready) ReturnToExpo("Time's up!");
                else EndNight(false);
                return;
            }
            float dt=Time.deltaTime;
            var run=blackout;
            run.Age+=dt;
            tower.Pose(run,round,PlayerPosition);
            Watching=-1;
            if (GridClear)
            {
                if (BeamScore(PanelAim,.87f,true)<0) return;
                run.Charge=Mathf.Min(1,run.Charge+dt/1.85f);
                tower.LightMeter(run.Charge);
                if (run.Charge<1) return;
                OrbitSound(true,1.48f);
                if (round==2) { EndNight(true); return; }
                Health=Mathf.Min(100,Health+18);
                round++;
                run.Charge=run.Age=0;
                run.Cleared=0;
                run.Delay=1.5f;
                System.Array.Clear(run.Exposure,0,3);
                PowerPanel();
                return;
            }

            float best=-1;
            for (int i=0;i<=round;i++)
            {
                if (!run.Alive(i)) continue;
                float aim=BeamScore(MothAim(i),.69f);
                if (aim>best) { best=aim; Watching=i; }
            }
            if (Watching>=0)
            {
                int id=Watching;
                run.Exposure[id]=Mathf.Min(1,run.Exposure[id]+dt/.86f);
                if (run.Exposure[id]>=1)
                {
                    run.Cleared |= 1<<id;
                    if (run.Caster==id)
                    {
                        run.Caster=-1;
                        run.Delay=1.16f;
                    }
                    tower.Scatter(id);
                    Watching=-1;
                    OrbitSound(true,GridClear ? 1.63f : 1.29f);
                    if (GridClear) return;
                }
            }
            // A moth targets a patch of floor once. Leave the circle or catch the caster.
            if (!WarningActive)
            {
                if (FlatDistance(PlayerPosition,BreakerTarget)>16 || Occluded(
                    player.View.transform.position,PanelAim,true)) return;
                run.Delay-=dt;
                if (run.Delay>0) return;
                do { run.Caster=run.Turn++ % (round+1); } while (!run.Alive(run.Caster));
                run.Strike=PlayerPosition;
                run.Strike.y=BreakerTarget.y;
                run.Delay=LockTime-.14f*round;
                OrbitSound(false,.71f);
                return;
            }
            run.Delay-=dt;
            if (run.Delay>0) return;
            bool hit=InStrike;
            tower.Discharge(run.Caster,run.Strike);
            run.Caster=-1;
            run.Delay=1.24f-.24f*round;
            OrbitSound(false,.5f);
            if (hit) HurtPlayer(32+5*round);
        }

        internal bool ArcWatch { get; private set; }
        private MallEnemy focusEnemy;
        private float arcReady, arcHold, flashEnds;
        private LineRenderer flashLine;
        private string WatchHint => !watch.Lit ? "Click for light" :
            BlackoutActive ? "Beam on" : !ArcWatch ? "Click to turn off" :
            Time.time<arcReady ? $"Arc   ·   {arcReady-Time.time:0.0}s" :
            focusEnemy!=null ? $"Arc   ·   {Mathf.RoundToInt(100*arcHold/.72f)}%" : "Arc ready   ·   Aim at hostile";

        private void UpdateArcWatch()
        {
            watch.DisplayArc(GoldShifts==15,arcReady-Time.time,arcHold/.72f);
            if (flashLine!=null && flashLine.enabled && Time.time>=flashEnds) flashLine.enabled=false;
            if (!watch.Lit || BlackoutActive || Time.time<arcReady)
            {
                focusEnemy=null;
                arcHold=0;
                return;
            }
            MallEnemy closest=null;
            float best=-1;
            void Consider(MallEnemy enemy)
            {
                if (enemy==null || !enemy.Dangerous) return;
                float score=BeamScore(enemy.Head-Vector3.up*.32f,.42f);
                if (score<=best) return;
                closest=enemy;
                best=score;
            }
            Consider(ThiefBody);
            foreach(var enemy in hostiles) Consider(enemy);
            if (focusEnemy!=closest || closest==null)
            {
                focusEnemy=closest;
                arcHold=0;
            }
            if (closest==null) return;
            arcHold+=Time.deltaTime;
            if (arcHold<.72f) return;
            var target=closest.Head-Vector3.up*.32f;
            arcHold=0;
            if (!HitPerson(closest.GetComponent<MallPersonVisual>(),PlayerHeading*7f+Vector3.up*3,true)) return;
            focusEnemy=null;
            arcReady=Time.time+3.5f;
            if (flashLine==null)
            {
                flashLine=MallDevices.LightBar(transform,art,Vector3.zero,Vector3.zero,.019f,MallDevices.Aqua);
                flashLine.useWorldSpace=true;
                flashLine.positionCount=11;
                flashLine.numCornerVertices=2;
            }
            var start=player.View.transform.TransformPoint(new Vector3(.152f,-.088f,.423f));
            for (int i=0;i<=10;i++)
                flashLine.SetPosition(i,Vector3.Lerp(start,target,i*.1f)+
                    (i%2==0 ? Vector3.zero : player.View.transform.right*(.136f*Mathf.Cos(i*3.7f))+Vector3.up*Mathf.Sin(i*2)*.145f));
            flashLine.enabled=true;
            flashEnds=Time.time+.18f;
            OrbitSound(true,.58f);
        }

        private void RestoreBlackout(MallCheckpoint save, MallExpoHall hall)
        {
            var run=save.Blackout;
            int panel=save.NightRound;
            if (!PopBoots || !progression.WatchBuilt || run?.Stops==null || run.Stops.Length!=3 ||
                run.Exposure==null || run.Exposure.Length!=3 || panel>2 || save.SodaActive ||
                save.NightEnemies.Length!=0 || save.DuckHealth!=0 || run.Turn is <0 or >100000 ||
                !float.IsFinite(run.Duration) || run.Duration is <80 or >3600 || save.NightTime>run.Duration+.02f ||
                !float.IsFinite(run.Age) || run.Age<0 || run.Age>run.Duration+.1f ||
                !float.IsFinite(run.Delay) || run.Delay is <0 or >3.36f ||
                !float.IsFinite(run.Charge) || run.Charge<0 || run.Charge>=1 ||
                run.Cleared<0 || run.Cleared>=(2<<panel) || run.Caster< -1 || run.Caster>panel ||
                run.Caster>=0 && (!run.Alive(run.Caster) || !float.IsFinite(run.Strike.sqrMagnitude) ||
                    FlatDistance(run.Strike,run.Stops[panel])>16.1f) ||
                run.Charge>0 && !run.AllClear(panel)) return;
            for (int i=0;i<3;i++)
            {
                Vector3 spot=run.Stops[i];
                if (!float.IsFinite(spot.sqrMagnitude) || !layout.HasSection(MapCellAt(spot)) ||
                    !UnityEngine.AI.NavMesh.SamplePosition(spot,out _,.75f,UnityEngine.AI.NavMesh.AllAreas) ||
                    !float.IsFinite(run.Exposure[i]) || run.Exposure[i] is <0 or >1 ||
                    run.Alive(i)!=(run.Exposure[i]<1)) return;
            }
            round=panel;
            arena=hall;
            BeginBlackout(run,save.NightTime);
        }
    }
}

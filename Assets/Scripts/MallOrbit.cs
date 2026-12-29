using UnityEngine;

namespace Westline
{
    // The ticket card belongs to the player. All parks share a daily best and the same eight shots.
    [System.Serializable]
    internal sealed class OrbitRound
    {
        internal const int Throws=8, GuestPass=6, SodaPass=20, Launcher=42, Gravity=72, Bonus=5;
        internal const float Travel=.30f;
        public int Day, Shots, Score, Best, Record, Visits, Streak, Gold, Mask;
        public bool Cleared, BonusPaid;
        public float Clock, Flying;
        public Vector2Int Park;
        public Vector3 Origin;
        public Vector2 Aim;

        internal int Pattern => (int)(((long)Day+3L*Visits+Shots*5L)%6);
        internal int Goal => Day%3;
        internal int Need => Goal==0 ? 3 : 5;
        internal string Challenge => Goal switch
        {
            0 => "Hit 3 gold saucers", 1 => "Land 5 in a row", _ => "Hit 5 different pilots"
        };
        internal int Progress
        {
            get
            {
                if (Cleared || BonusPaid) return Need;
                if (Goal==0) return Gold;
                if (Goal==1) return Streak;
                int count=0;
                for(int i=0;i<6;i++) if ((Mask & (1<<i))!=0) count++;
                return count;
            }
        }

        internal static Vector2 Position(int i,float clock)
        {
            float swing=clock*1.84f+i*1.6f;
            return new Vector2((i%3-1)*2.12f+.388f*Mathf.Sin(swing),
                1.504f+(i/3)*1.45f+.144f*Mathf.Cos(swing*1.32f));
        }

        internal static int Value(int i,int pattern) =>
            i==pattern ? 3 : i==(pattern+2)%6 ? 0 : 1;

        internal void NextRack()
        {
            Shots=Score=Streak=Gold=Mask=0;
            Cleared=false;
        }

        internal void ScoreHit(out int slot,out int points)
        {
            slot=-1;
            float closest=.677f*.677f;
            for (int i=0;i<6;i++)
            {
                float dist=(Position(i,Clock)-Aim).sqrMagnitude;
                if (dist>=closest) continue;
                slot=i;
                closest=dist;
            }
            points=slot<0 ? 0 : Value(slot,Pattern);
            if (points==3) Gold++;
            if (points>0) Mask |= 1<<slot;
            Streak=points==0 ? 0 : Streak+1;
            Score+=points;
            Shots++;
            if (!BonusPaid && Progress>=Need) Cleared=true;
        }

        internal bool Valid(int day) =>
            Day==day && Shots is >=0 and <=Throws && Score>=0 && Score<=3*Shots &&
            Best is >=0 and <=24 && Record>=Best && Record<=24 && Visits>=0 && Visits<int.MaxValue &&
            Streak>=0 && Streak<=Shots && Gold>=0 && Gold<=Shots && Mask is >=0 and <=63 &&
            float.IsFinite(Clock) && Clock>=0 && Clock<100000 && Flying is >=0 and <=Travel &&
            (Flying==0 || Shots<Throws && Origin.sqrMagnitude<150 && Aim.sqrMagnitude<36);
    }

    public sealed partial class MallPrototype
    {
        internal OrbitRound Orbit { get; private set; }=new();
        internal int Tickets => progression.Tickets;
        internal MallPlayCenter TargetOrbit { get; private set; }
        private Vector2 tossPoint;
        private float orbitReady, awardUntil;
        private string awardMessage;
        private AudioSource orbitAudio;
        private AudioClip chime, cork;
        internal string OrbitNotice => Time.time<awardUntil ? awardMessage : null;
        internal bool TossReady => Orbit.Flying<=0 && Time.time>=orbitReady && SecondsRemaining>1;
        internal bool HasPlayCenter => playCenters.Count>0;

        internal bool FindOrbit(out Vector3 position)
        {
            position=default;
            float best=float.PositiveInfinity;
            foreach (var center in playCenters.Values)
            {
                var at=center.Booth.Approach;
                float d=(PlayerPosition-at).sqrMagnitude;
                if (d>=best) continue;
                best=d;
                position=at;
            }
            return float.IsFinite(best);
        }

        internal bool FindBooth(Vector2Int cell, out Vector3 location)
        {
            location=default;
            if (!playCenters.TryGetValue(cell,out var park)) return false;
            location=park.Booth.Focus;
            return true;
        }

        // Keep a ready gadget selected. Aiming at the cabinet should never cover a target.
        private readonly System.Collections.Generic.List<Renderer> loweredHands=new();
        private int hiddenChildren=-1;
        private void LowerHandsForToss()
        {
            var wanted=TargetOrbit!=null ? player.View.transform.childCount : -1;
            if (hiddenChildren==wanted) return;
            hiddenChildren=wanted;
            foreach (var hand in loweredHands)
                if (hand!=null) hand.forceRenderingOff=false;
            loweredHands.Clear();
            if (wanted<1) return;
            player.View.GetComponentsInChildren(true,loweredHands);
            loweredHands.RemoveAll(r=>r.forceRenderingOff);
            foreach (var hand in loweredHands) hand.forceRenderingOff=true;
        }

        private void NewOrbitDay()
        {
            Orbit=new OrbitRound { Day=Day, Record=Orbit.Record };
            orbitReady=awardUntil=0;
        }

        private void RestoreOrbit(MallCheckpoint save)
        {
            var restored=save.Orbit;
            if (save.Version<28 || restored==null || !restored.Valid(Day))
            {
                NewOrbitDay();
                return;
            }
            Orbit=restored;
            if (Phase!=DayPhase.Trading || !playCenters.ContainsKey(Orbit.Park)) Orbit.Flying=0;
        }

        private bool AimAtOrbit(Transform camera)
        {
            if (NightActive || !HasPlayCenter || !playCenters.TryGetValue(MapCellAt(PlayerPosition),out var center) ||
                !center.Booth.Aim(camera,out tossPoint)) return false;
            TargetOrbit=center;
            return true;
        }

        internal bool ThrowOrbitBall()
        {
            if (TargetOrbit==null || IsPaused || Phase!=DayPhase.Trading || !TossReady ||
                !TargetOrbit.Booth.Aim(player.View.transform,out tossPoint)) return false;
            if (Orbit.Shots==OrbitRound.Throws) Orbit.NextRack();
            awardUntil=0;
            var start=player.View.transform.TransformPoint(.18f,-.16f,.48f);
            Orbit.Park=MapCellAt(PlayerPosition);
            Orbit.Origin=TargetOrbit.Booth.Root.InverseTransformPoint(start);
            Orbit.Aim=tossPoint;
            Orbit.Flying=OrbitRound.Travel;
            TargetOrbit.Booth.Fly(Orbit.Origin,Orbit.Aim,0);
            OrbitSound(false,1.25f);
            return true;
        }

        private void UpdateOrbit()
        {
            if (!HasPlayCenter) return;
            var game=Orbit;
            float dt=Time.deltaTime;
            if (game.Shots==OrbitRound.Throws && Time.time>=orbitReady) game.NextRack();
            if (game.Flying>0 && playCenters.TryGetValue(game.Park,out var active))
            {
                // Score at the precise impact time even on a long frame.
                float step=Mathf.Min(game.Flying,dt);
                game.Clock+=step;
                dt-=step;
                game.Flying-=step;
                var booth=active.Booth;
                if (game.Flying>0)
                    booth.Fly(game.Origin,game.Aim,1-game.Flying/OrbitRound.Travel);
                else
                {
                    game.ScoreHit(out int slot,out int points);
                    booth.Impact(game.Aim,slot,points);
                    OrbitSound(points>0,points==3 ? 1.57f : points==0 ? .64f : 1.03f);
                    if (points>0) active.CheerUntil=Time.time+1.2f;
                    orbitReady=Time.time+.104f;
                    if (game.Shots==OrbitRound.Throws) FinishOrbit();
                }
            }
            game.Clock+=dt;
            foreach(var center in playCenters.Values)
            {
                var booth=center.Booth;
                if ((PlayerPosition-booth.Focus).sqrMagnitude<40f*40f)
                    booth.Draw(game.Clock,game.Pattern,game.Shots,
                            game.Goal==2 && !game.BonusPaid ? game.Mask : 0);
            }
        }

        private void FinishOrbit()
        {
            var game=Orbit;
            game.Visits++;
            int gain=Mathf.Max(0,game.Score-game.Best)+(game.Cleared && !game.BonusPaid ? OrbitRound.Bonus : 0);
            game.BonusPaid|=game.Cleared;
            game.Best=Mathf.Max(game.Best,game.Score);
            game.Record=Mathf.Max(game.Record,game.Best);
            int before=Tickets;
            progression.Tickets+=gain;
            int cash=Mathf.Max(0,Tickets-Mathf.Max(before,OrbitRound.Launcher))*100;
            if (cash>0)
            {
                CashCents+=cash;
                RefreshLedger();
            }
            string earned=before<OrbitRound.Gravity && GravityStar ? (GoldStar ? "Gold Gravity Star" : "Gravity Star unlocked") :
                before<OrbitRound.Launcher && Tickets>=OrbitRound.Launcher ? "Star launcher unlocked" :
                before<OrbitRound.SodaPass && Tickets>=OrbitRound.SodaPass ? "Longer drinks unlocked" :
                before<OrbitRound.GuestPass && Tickets>=OrbitRound.GuestPass ? "Family pass unlocked" :
                cash>0 ? $"+{Money(cash)}" : null;
            awardMessage = gain==0 ? $"Score {game.Score}   /   Best {game.Best}" :
                $"+{gain} tickets" + (earned==null ? $"   /   {Tickets} total" : $"   ·   {earned}");
            awardUntil=Time.time+4;
            orbitReady=Time.time+1.15f;
        }

        private void OrbitSound(bool bright,float pitch)
        {
            if (orbitAudio==null)
            {
                orbitAudio=gameObject.AddComponent<AudioSource>();
                orbitAudio.playOnAwake=false;
                orbitAudio.volume=.33f;
                chime=Tone(true);
                cork=Tone(false);
            }
            orbitAudio.pitch=pitch;
            orbitAudio.PlayOneShot(bright ? chime : cork);
        }

        private static AudioClip Tone(bool bright)
        {
            const int rate=24000;
            var data=new float[bright ? 6240 : 2900];
            float phase=0;
            for (int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate;
                phase+=2*Mathf.PI*(bright ? t<.065f ? 660 : 990 : 150+420*Mathf.Exp(-31*t))/rate;
                data[i]=Mathf.Min(1,t*650)*Mathf.Exp(-(bright?16:36)*t)*
                    (.66f*Mathf.Sin(phase)+.25f*Mathf.Sin(phase*2));
            }
            var clip=AudioClip.Create(bright ? "Prize bell" : "Foam pop",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
    }
}

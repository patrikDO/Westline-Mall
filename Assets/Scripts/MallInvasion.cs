using System;
using UnityEngine;

namespace Westline
{
    [Serializable]
    internal sealed class InvasionRun
    {
        public int Wave, Shooter, Volley, Blocked, Cleared;
        public float Intermission;
        public int[] Hull;
        public float Flight, Delay, Guard, Recharge;
        public bool Locked, Flying;
        public Vector3 Target, Origin;
    }

    public sealed partial class MallPrototype
    {
        internal const int InvasionPrize=41000;
        internal const float InvasionTime=105f, OrbTime=.92f, GuardWindow=.81f, GuardDelay=3.75f;
        private InvasionRun fleet;
        private SaucerStage sky;
        private PulseGun blaster;
        private bool pickFleet, pickBlitz;
        internal const float BlitzDuration=75;
        internal bool Blitz => pickBlitz && progression.PulseOwned && ChosenShift==5;
        internal int BestClearance {get; private set;}
        internal bool FastVent => BestClearance>=6;
        internal int ClearedWaves => !Invaded ? 0 : fleet.Cleared+(fleet.Intermission>0 ? 1:0);
        internal int BlitzPrize => InvasionPrize+Mathf.Clamp(ClearedWaves-3,0,12)*5000;
        internal void PickBlitz()
        {
            if(NightActive || !progression.PulseOwned || ChosenShift!=5) return;
            pickBlitz=true;
            pickOvertime=false;
        }
        private float FleetLimit => Blitz ? BlitzDuration:InvasionTime;
        private float fleetResume, shotReady, ventUntil, beamAt=-1, reflectedAt=-1, hitAt=-1;
        private int charge;
        internal bool Invaded => fleet!=null;
        internal bool FleetReady => Invaded && Time.time>=fleetResume;
        internal InvasionRun Fleet => fleet;
        internal int PulseMax => progression.GoldPulse ? 13 : 9;
        internal int PulseLeft => PulseMax-charge;
        internal float Cooling => TimeLeft(ventUntil);
        internal bool Deflecting => Invaded && fleet.Guard>0;
        internal bool BeamHit => Time.time-hitAt<.12f;
        internal bool Repelled => Time.time-reflectedAt<.72f;
        internal int Ships => fleet.Wave==1 ? 4 : 3;
        internal bool Flagship(int id) => fleet.Wave==2 && id==1;
        internal bool Protected(int id) => Flagship(id) && (fleet.Hull[0]>0 || fleet.Hull[2]>0);
        internal int MaxHull(int id) => Flagship(id) ? 24 : 5+fleet.Wave;
        internal int FleetHp
        {
            get
            {
                int n=0;
                for(int i=0;i<Ships;i++) n+=fleet.Hull[i];
                return n;
            }
        }
        internal float RaidRadius => Flagship(fleet.Shooter) ? 2.02f:1.54f;
        internal bool RaidThreat => fleet.Locked && FlatDistance(FightPos,fleet.Target)<=RaidRadius;
        internal string PulseHint => Cooling>0 ? $"Cooling   ·   {Cooling:0.0}s" : $"Hold click   ·   {PulseLeft} / {PulseMax}";
        internal Vector3 InvaderPoint(int i) => arena.transform.TransformPoint(Formation(i));
        internal Vector3 IncomingOrb => arena.transform.TransformPoint(Vector3.Lerp(fleet.Origin,fleet.Target,1-fleet.Delay/OrbTime));
        internal float FleetHeading => Vector3.SignedAngle(Vector3.ProjectOnPlane(PlayerHeading,Vector3.up),
            Vector3.ProjectOnPlane(arena.transform.TransformPoint(new(0,2,8))-PlayerPosition,Vector3.up),Vector3.up);

        // The saved clock drives both the ship and its hit volume. Each day swaps formation and direction.
        private Vector3 Formation(int i)
        {
            int wave=fleet.Wave;
            float t=fleet.Flight;
            float beat=t*(.81f+.19f*wave+.087f*Mathf.Min(fleet.Cleared/3,4))+(Day%5)*1.23f+fleet.Cleared*.63f;
            if(Flagship(i)) return new(1.72f*Mathf.Sin(beat*.72f),3.38f+.31f*Mathf.Cos(beat),10.05f);
            float slot=i-(Ships-1)*.5f;
            float phase=beat+i*1.77f;
            float x=slot*(wave==1 ? 3.18f:4.25f)+.86f*Mathf.Cos(phase*.88f);
            float y=2.48f+.69f*Mathf.Sin(phase)+.38f*Mathf.Sin(beat*.75f+i*2.4f);
            float z=7.45f+1.1f*Mathf.Sin(phase*.89f);
            if(Day%3==1) y+=.43f*Mathf.Sin(phase*1.7f);
            if(Day%3==2) z+=.76f*Mathf.Cos(beat+.56f*i);
            return new(Day%2==0?x:-x,Mathf.Max(1.39f,y),z);
        }

        internal bool StartInvasion(MallExpoHall hall)
        {
            if (!Magnet || !StartNight(hall)) return false;
            if(!player.RestoreCheckpointPose(hall.transform.TransformPoint(new(0,0,-1.15f)),hall.transform.eulerAngles.y,-6))
            {
                EndNight(false);
                return false;
            }
            fleet=new InvasionRun { Hull=new int[4] };
            FormWave(0);
            charge=0;
            shotReady=ventUntil=0;
            OpenSky(FleetLimit,false);
            return true;
        }

        private void FormWave(int wave)
        {
            fleet.Cleared=wave;
            wave%=3;
            fleet.Wave=wave;
            fleet.Intermission=0;
            fleet.Shooter=fleet.Volley=0;
            fleet.Locked=fleet.Flying=false;
            fleet.Flight=0;
            fleet.Delay=1.95f;
            fleet.Guard=fleet.Recharge=0;
            for(int i=0;i<4;i++) fleet.Hull[i]=i<Ships ? MaxHull(i) : 0;
        }

        private void OpenSky(float remaining,bool resume)
        {
            round=0;
            roundAt=0;
            pickFleet=true;
            fleetResume=Time.time+(resume ? 1.4f:.85f);
            nightEndsAt=fleetResume+remaining;
            hitAt=reflectedAt=-1;
            sky??=new SaucerStage(transform,art);
            sky.Open(arena.transform);
            EquipGadget(PrototypeRecipe.Pulse);
            DrawFleet();
        }

        private void DrawFleet()
        {
            for(int i=0;i<4;i++)
                sky.Place(i,i<Ships && fleet.Hull[i]>0,i<Ships ? Formation(i):default,Flagship(i),
                    Protected(i),fleet.Locked && !fleet.Flying && fleet.Shooter==i,fleet.Flight);
            sky.Mark(fleet,RaidRadius,Deflecting);
        }

        private void CloseSky(bool won)
        {
            sky.Close();
            fleet=null;
            if(won)
            {
                progression.PulseOwned=true;
                if(Overtime) progression.GoldPulse=true;
            }
            if(!progression.PulseOwned) HolsterGadget();
            charge=0;
            ventUntil=shotReady=0;
        }

        private void SaveFleet(MallCheckpoint save)
        {
            save.Blitz=Blitz;
            save.BestClearance=BestClearance;
            save.Raid=fleet;
            save.Heat=charge;
            save.Cooling=Cooling;
            save.PulseDelay=TimeLeft(shotReady);
        }

        private void RestoreBlaster(MallCheckpoint save)
        {
            if(save.Version<36) return;
            if(progression.PulseOwned) BestClearance=Mathf.Clamp(save.BestClearance,0,64);
            charge=Mathf.Clamp(save.Heat,0,PulseMax);
            ventUntil=Time.time+(save.Cooling is >0 and <=1.75f ? save.Cooling:0);
            shotReady=Time.time+(save.PulseDelay is >0 and <=.18f ? save.PulseDelay:0);
        }

        private void RestoreFleet(MallCheckpoint save,MallExpoHall hall)
        {
            var s=save.Raid;
            if(!Magnet || !progression.JetFistsBuilt || save.NightEnemies.Length!=0 || save.DuckHealth!=0 ||
                save.NightTime>FleetLimit+.04f || save.SodaActive || save.BlackoutActive ||
                s?.Hull==null || s.Hull.Length!=4 || s.Wave is <0 or >2 || s.Cleared is <0 or >64 || s.Cleared%3!=s.Wave ||
                (!Blitz && s.Cleared>2) || !(s.Intermission>=0 && s.Intermission<=.72f) ||
                s.Shooter<0 || s.Shooter>=(s.Wave==1?4:3) || s.Volley is <0 or >256 || s.Blocked is <0 or >128 ||
                !(s.Flight>=0 && s.Flight<=InvasionTime+2) || !(s.Delay>=0 && s.Delay<=3) ||
                !(s.Guard>=0 && s.Guard<=GuardWindow) || !(s.Recharge>=0 && s.Recharge<=GuardDelay) ||
                s.Flying && (!s.Locked || s.Delay>OrbTime) || !(s.Target.sqrMagnitude<90) ||
                !(s.Origin.sqrMagnitude<220)) return;
            fleet=s;
            for(int i=0;i<4;i++)
                if(s.Hull[i]<0 || s.Hull[i]>(i<Ships ? MaxHull(i):0))
                {
                    fleet=null;
                    return;
                }
            if((FleetHp==0)!=(s.Intermission>0) || s.Wave==2 && Protected(1) && s.Hull[1]!=MaxHull(1))
            {
                fleet=null;
                return;
            }
            var local=hall.transform.InverseTransformPoint(PlayerPosition);
            if((Mathf.Abs(local.x)>5.42f || Mathf.Abs(local.z)>2.54f) &&
                !player.RestoreCheckpointPose(hall.transform.position,hall.transform.eulerAngles.y,-6))
            {
                fleet=null;
                return;
            }
            arena=hall;
            OpenSky(Mathf.Min(InvasionTime,save.NightTime),true);
        }

        internal bool Deflect()
        {
            if(!FleetReady || IsPaused || fleet.Recharge>0) return false;
            fleet.Guard=GuardWindow;
            fleet.Recharge=GuardDelay;
            blaster.Cue(3);
            return true;
        }

        private void DamageShip(int id,int amount)
        {
            if(fleet.Hull[id]<=0 || Protected(id)) return;
            hitAt=Time.time;
            fleet.Hull[id]=Mathf.Max(0,fleet.Hull[id]-amount);
            sky.Spark(id,Formation(id),fleet.Hull[id]==0);
            if(fleet.Hull[id]==0) blaster.Cue(1);
            if(FleetHp==0)
            {
                fleet.Intermission=.72f;
                fleet.Guard=0;
                fleet.Locked=fleet.Flying=false;
                if(!Blitz && fleet.Wave==2) nightEndsAt=Mathf.Max(nightEndsAt,Time.time+1);
            }
        }

        private void UpdateInvasion()
        {
            if(!FleetReady) return;
            if(Blitz && Time.time>=nightEndsAt && ClearedWaves>=3)
            {
                EndNight(true);
                return;
            }
            if(Phase!=DayPhase.Ready || Mathf.Abs(FightPos.x)>6 || Mathf.Abs(FightPos.z)>3.1f ||
                Time.time>=nightEndsAt)
            {
                ReturnToExpo(Time.time>=nightEndsAt ? "Out of time" : "Left the ring");
                return;
            }
            float dt=Time.deltaTime;
            fleet.Flight+=dt;
            fleet.Delay=Mathf.Max(0,fleet.Delay-dt);
            fleet.Guard=Mathf.Max(0,fleet.Guard-dt);
            fleet.Recharge=Mathf.Max(0,fleet.Recharge-dt);
            if(fleet.Intermission>0)
            {
                fleet.Intermission-=dt;
                if(fleet.Intermission>0)
                {
                    DrawFleet();
                    return;
                }
                if(fleet.Wave==2 && !Blitz)
                {
                    EndNight(true);
                    return;
                }
                FormWave(fleet.Cleared+1);
                Health=Mathf.Min(100,Health+12);
                ventUntil=shotReady=0;
                charge=0;
                blaster.Cue(2);
            }
            else if(fleet.Delay<=0)
            {
                if(!fleet.Locked)
                {
                    int next=(Day+fleet.Volley++)%Ships;
                    for(int i=0;i<Ships && fleet.Hull[next]==0;i++) next=(next+1)%Ships;
                    fleet.Shooter=next;
                    fleet.Target=new(FightPos.x,1.17f,FightPos.z);
                    fleet.Locked=true;
                    fleet.Delay=1.08f-.13f*fleet.Wave;
                    blaster.Cue(4);
                }
                else if(!fleet.Flying && fleet.Hull[fleet.Shooter]>0)
                {
                    fleet.Origin=Formation(fleet.Shooter);
                    fleet.Flying=true;
                    fleet.Delay=OrbTime;
                }
                else
                {
                    if(fleet.Flying && Deflecting && RaidThreat)
                    {
                        reflectedAt=Time.time;
                        sky.Reflect(fleet.Target,Formation(fleet.Shooter));
                        DamageShip(fleet.Shooter,6);
                        charge=0;
                        ventUntil=0;
                        fleet.Blocked++;
                        blaster.Cue(2);
                    }
                    else if(fleet.Flying && RaidThreat)
                    {
                        HurtPlayer(Flagship(fleet.Shooter)?40:27);
                        if(!Invaded || overtimeHit) return;
                    }
                    fleet.Locked=fleet.Flying=false;
                    fleet.Delay=.91f-fleet.Wave*.17f;
                }
            }
            DrawFleet();
        }

        private void EquipPulse()
        {
            blaster??=new PulseGun(player.View.transform,transform,art);
            blaster.Show(progression.GoldPulse);
        }

        internal int AimedShip()
        {
            if(!Invaded) return -1;
            var view=player.View.transform;
            int id=-1;
            float closest=float.PositiveInfinity;
            for(int i=0;i<Ships;i++)
            {
                if(fleet.Hull[i]==0) continue;
                var toward=InvaderPoint(i)-view.position;
                float depth=Vector3.Dot(view.forward,toward);
                if(depth<=0 || depth>closest) continue;
                var off=view.InverseTransformDirection(toward);
                float radius=Flagship(i)?1.61f:1.09f;
                if(off.x*off.x+off.y*off.y*1.31f>radius*radius) continue;
                id=i;
                closest=depth;
            }
            return id;
        }

        private void CoolBlaster()
        {
            if(charge==0 || Cooling>0) return;
            if(charge>=PulseMax) { charge=0; return; }
            if(Time.time-shotReady<.25f) return;
            int cool=1+Mathf.FloorToInt((Time.time-shotReady-.25f)*5);
            charge=Mathf.Max(0,charge-cool);
            shotReady+=.2f*cool;
        }

        internal bool FirePulse()
        {
            if(IsPaused || EquippedGadget!=PrototypeRecipe.Pulse || blaster==null ||
                Invaded && (!FleetReady || fleet.Intermission>0) || (!Invaded && ActionPrompt!=null)) return false;
            CoolBlaster();
            if(shotReady>Time.time || Cooling>0) return false;
            var view=player.View.transform;
            var ray=new Ray(view.position,view.forward);
            var end=ray.GetPoint(42);
            if(Invaded)
            {
                int id=AimedShip();
                if(id>=0)
                {
                    end=InvaderPoint(id);
                    DamageShip(id,1);
                }
                else end=ray.GetPoint(13);
            }
            else
            {
                float reach=42;
                if(Physics.Raycast(ray,out var wall,reach,1,QueryTriggerInteraction.Ignore))
                {
                    reach=wall.distance;
                    end=wall.point;
                }
                MallEnemy best=null;
                void Check(MallEnemy enemy)
                {
                    if(enemy==null || !enemy.Dangerous) return;
                    var center=enemy.transform.position+Vector3.up*.99f;
                    float deep=Vector3.Dot(center-view.position,view.forward);
                    if(deep<=0 || deep>reach) return;
                    var offset=view.InverseTransformDirection(center-view.position);
                    if(offset.x*offset.x+offset.y*offset.y*.34f>.32f ||
                        Physics.Linecast(view.position,center,1,QueryTriggerInteraction.Ignore)) return;
                    reach=deep;
                    best=enemy;
                    end=center;
                }
                foreach(var foe in hostiles) Check(foe);
                if(ActiveThief!=null) Check(ActiveThief.Enemy);
                if(best!=null && HitPerson(best.GetComponent<MallPersonVisual>(),PlayerHeading*5+Vector3.up*3,false,35))
                    hitAt=Time.time;
            }
            beamAt=Time.time;
            shotReady=Time.time+.151f;
            if(++charge>=PulseMax) ventUntil=Time.time+(FastVent ? .85f:1.65f);
            blaster.Shoot(end);
            return true;
        }

        private void UpdatePulse(bool held)
        {
            CoolBlaster();
            if(blaster==null || EquippedGadget!=PrototypeRecipe.Pulse) return;
            if(held) FirePulse();
            blaster.Tick(Time.time-beamAt,charge,PulseMax,Cooling>0,Deflecting);
        }
    }
}

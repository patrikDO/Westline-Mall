using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal bool JetSlamBuilt => ModelWins >= 2;
        internal bool CanCounterSlam => JetSlamBuilt && EquippedGadget==PrototypeRecipe.JetFists &&
            Time.time>=nextBlast && !TillActive && !Invaded;
        private float SlamRadius => ArcRank == 3 ? 9f : 7f;
        private bool AimingJetSlam => CanCounterSlam && !IsPaused && player.CanJetDive &&
            player.View.transform.forward.y <= -.5f;
        private float slamAt = -10f;
        private Transform slamRoot;
        private readonly LineRenderer[] slamRings = new LineRenderer[3];
        private readonly LineRenderer[] slamSparks = new LineRenderer[14];
        private bool slamCounter, slamRebound;
        private int slamHits;

        private string JetHint
        {
            get
            {
                if (player.JetDiving) return "Jet Slam";
                if (Time.time < siphonUntil) return $"Siphon   ·   +{siphonGain} HP";
                if (slamRebound && Time.time-slamAt < .95f && JetReady) return "Rebound   ·   Ready!";
                if (Time.time-slamAt < Mathf.Min(.9f, blastDuration) && slamHits>0)
                    return slamCounter ? "Slam countered!" : $"Jet Slam   ·   {slamHits} hit";
                if (Time.time<nextBlast) return $"Charging · {nextBlast-Time.time:0.0}s";
                if (NearSafe && InSafeRange()) return "Jump, aim down, right click";
                if (AimingJetSlam) return "Right click · Jet Slam";
                if (JetSlamBuilt && player.CanJetDive) return "Aim down to slam";
                return ArcRank > 0 ? "Right click · Chain blast" : "Right click · Blast";
            }
        }

        private void LandJetSlam()
        {
            if (EquippedGadget!=PrototypeRecipe.JetFists || TillActive || Invaded) return;
            slamAt=Time.time;
            slamHits=0;
            int knockouts=0;
            bool hadRebound = Rebound;
            bool jackpot = CrackSafe();
            slamCounter=false;
            hotSlam=false;
            var floor=PlayerPosition;
            Vector3 origin=floor+Vector3.up;
            // The floor pulse only touches enemies. No collateral damage to the crowd.
            for(int i=hostiles.Count-1;i>=0;--i) Strike(hostiles[i]);
            if(ThiefBody!=null && !hostiles.Contains(ThiefBody)) Strike(ThiefBody);
            // A new runner is outside the opening slam's target list.
            if (jackpot) StartVaultRun(!hadRebound);
            if(slamHits>0) contactTime=slamAt;
            FinishJetAttack(hotSlam, slamCounter);
            slamRebound = Rebound && knockouts >= 2;
            if (slamRebound) nextBlast = Time.time;
            if(slamRoot==null) CreateSlamRings();
            slamRoot.position=floor+Vector3.up*.088f;
            slamRoot.gameObject.SetActive(true);
            AnimateJetSlam();

            void Strike(MallEnemy enemy)
            {
                if (enemy==null || !enemy.Dangerous) return;
                var target=enemy.transform.position+Vector3.up;
                Vector3 delta=target-origin;
                if (Mathf.Abs(delta.y)>2.5f || delta.sqrMagnitude>SlamRadius*SlamRadius ||
                    Physics.Linecast(origin,target,1<<0,QueryTriggerInteraction.Ignore)) return;
                var visual=enemy.GetComponent<MallPersonVisual>();
                if (visual==null || visual.Down) return;
                bool counter=enemy.InterruptSlam(floor);
                var outward=Vector3.ProjectOnPlane(delta,Vector3.up).normalized;
                if (!HitWithJets(visual, outward*8.5f + Vector3.up*5.7f, counter ? 155 : 80, ref hotSlam)) return;
                slamHits++;
                if (enemy.Out) knockouts++;
                slamCounter|=counter;
            }
        }

        private void CreateSlamRings()
        {
            slamRoot=Group(transform,"Jet Slam",Vector3.zero);
            for (int i=0;i<slamRings.Length;i++)
                slamRings[i]=MallDevices.LightRing(slamRoot,art,1f,.1f,MallDevices.Aqua);
            for (int i=0;i<slamSparks.Length;i++)
                slamSparks[i]=MallDevices.LightBar(slamRoot,art,Vector3.zero,Vector3.zero,.054f,MallDevices.Amber);
        }

        private void AnimateJetSlam()
        {
            if (slamRoot==null || !slamRoot.gameObject.activeSelf) return;
            float age=Time.time-slamAt;
            if(age>=.66f) { slamRoot.gameObject.SetActive(false); return; }
            var color=slamRebound ? new Color(.75f,.52f,1f) : hotSlam ? HotPink : slamCounter ? MallDevices.Amber : MallDevices.Aqua;
            for(int i=0;i<slamRings.Length;i++)
            {
                float t=Mathf.Clamp01((age-i*.072f)/.51f);
                var ring=slamRings[i];
                float r=.38f+(SlamRadius-.38f)*(1-(1-t)*(1-t));
                ring.transform.localScale=new Vector3(r,1,r);
                ring.widthMultiplier=(i==0?.21f:.095f)*(1-t);
                var tint=i==1?Color.white:color;
                tint.a=t<=0?0:1-t*t;
                ring.startColor=ring.endColor=tint;
            }
            for(int i=0;i<slamSparks.Length;i++)
            {
                float t=Mathf.Clamp01(age/(.32f+.075f*(i%4)));
                var dir=Quaternion.Euler(0,i*360f/slamSparks.Length,0)*Vector3.forward;
                var spark=slamSparks[i];
                spark.SetPosition(0,dir*(.37f+t*3.1f)+Vector3.up*(t*(1-t)*1.35f));
                spark.SetPosition(1,dir*(.52f+t*4.5f)+Vector3.up*(t*(1-t)*(2+i%3)));
                spark.widthMultiplier=.074f*(1-t);
                spark.startColor=color;
                spark.endColor=Color.white;
            }
        }
    }
}

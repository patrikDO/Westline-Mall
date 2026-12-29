using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const float FoamCooldown=1.15f;
        private const float FoamFlight=1.07f;
        private float nextFoam, foamExpires;
        private Vector3 foamVelocity;
        private bool banked;
        private Transform launcher, projectile, pumpGrip, foamRack;
        private Renderer readyLamp;
        private RaycastHit[] foamContacts;
        private readonly LineRenderer[] foamMeter = new LineRenderer[4];
        private LineRenderer streak;
        internal bool FlyingFoam => projectile!=null && projectile.gameObject.activeSelf;
        internal string LauncherHint => Time.time<nextFoam ? $"Charging  ·  {nextFoam-Time.time:0.0}s" :
            !GravityStar ? "Click to fire   ·   Bank hits 2x" :
            Time.time<nextStar ? $"Fire   ·   Gravity in {nextStar-Time.time:0.0}s" : "Bounce to pull enemies";

        private void EquipLauncher()
        {
            if (launcher==null)
            {
                launcher=Group(player.View.transform,"Star launcher",Vector3.zero);
                launcher.localScale=Vector3.one*.81f;
                MallDevices.Grip(launcher,art);
                var shell=Group(launcher,"Booster",Vector3.zero);
                art.Beveled(shell,"Safety grip",new(0,-.071f,.021f),new(.074f,.184f,.096f),art.Teal);
                MallDevices.Dial(shell,new(0,0,.044f),.182f,.269f,art.Coral);
                MallDevices.Dial(shell,new(0,0,-.037f),.194f,.089f,art.Linen);
                MallDevices.Dial(shell,new(0,0,.22f),.131f,.168f,art.BannerIce);
                MallDevices.Dial(shell,new(0,0,.309f),.196f,.077f,art.Teal);
                MallDevices.Dial(shell,new(0,0,.343f),.207f,.041f,art.Mustard);
                for (int i=-1;i<=1;i+=2)
                {
                    var fin=art.Beveled(shell,"Rocket fin",new(i*.091f,.006f,.027f),
                        new(.052f,.116f,.155f),art.Teal,true);
                    fin.transform.localRotation=Quaternion.Euler(-22,i*-13,0);
                    Block(shell,"Wing tip",new(i*.106f,.01f,.018f),new(.03f,.053f,.11f),art.Mustard);
                }
                MallDevices.Dial(shell,new(0,0,-.095f),.181f,.034f,art.Teal);
                MallDevices.Dial(shell,new(0,0,-.118f),.144f,.028f,art.Navy);
                readyLamp=MallDevices.Dial(launcher,new(0,0,-.135f),.108f,.016f,art.Mint).GetComponent<Renderer>();
                for (int i=0;i<5;i++)
                {
                    float a=i*72*Mathf.Deg2Rad;
                    Block(shell,"Star ray",new(-.021f*Mathf.Sin(a),.021f*Mathf.Cos(a),-.147f),
                        new(.016f,.044f,.004f),art.Ink).transform.localRotation=Quaternion.Euler(0,0,i*72);
                }
                pumpGrip=Group(launcher,"Spring",new(0,0,.18f));
                for(int i=0;i<4;i++)
                {
                    MallDevices.Dial(pumpGrip,new(0,0,i*.022f),.161f,.014f,art.Ink);
                    foamMeter[i]=MallDevices.LightBar(launcher,art,new(-.074f,.062f,-.04f+i*.042f),
                        new(-.074f,.062f,-.014f+i*.042f),.011f,MallDevices.Aqua);
                }
                foamRack=Group(launcher,"Ball hopper",new(0,.097f,.051f));
                for(int i=0;i<3;i++)
                    Shape(PrimitiveType.Sphere,foamRack,"Foam capsule",new(0,0,-.071f+i*.079f),
                        Vector3.one*.075f,i==1 ? art.Mint:art.Mustard);
                for(int side=-1;side<=1;side+=2)
                    Block(shell,"Rack",new(side*.044f,.094f,.054f),new(.016f,.044f,.264f),art.Navy);
                art.BatchFixtures(shell);
            }
            launcher.gameObject.SetActive(true);
            PoseLauncher();
        }

        private void PoseLauncher()
        {
            float u=Mathf.Clamp01(1-TimeLeft(nextFoam)/FoamCooldown);
            float recoil=Mathf.Sin(Mathf.Clamp01(u*4)*Mathf.PI);
            launcher.localPosition=new(.173f,-.179f+.012f*recoil+.003f*Mathf.Sin(Time.time*3),.544f-.048f*recoil);
            launcher.localRotation=Quaternion.Euler(-10*recoil,-10,0);
            pumpGrip.localPosition=new(0,0,.19f-.066f*recoil);
            foamRack.localPosition=new(0,.097f,.051f+.034f*(1-u));
            PoseStarBand();
            readyLamp.sharedMaterial=u>=1 ? art.Mint : art.Mustard;
            for (int i=0;i<4;i++)
                foamMeter[i].startColor=foamMeter[i].endColor=i+1<=4*u ? MallDevices.Aqua : new(.18f,.24f,.31f);
        }

        private void BeginFoam(Vector3 at,Vector3 velocity,float remaining,bool bounced)
        {
            if (projectile==null)
            {
                projectile=Group(transform,"Bounce ball",Vector3.zero);
                Shape(PrimitiveType.Sphere,projectile,"Prize shot",Vector3.zero,Vector3.one*.242f,art.Mustard);
                Shape(PrimitiveType.Sphere,projectile,"Stripe",Vector3.zero,new(.249f,.098f,.249f),art.Coral);
                streak=MallDevices.LightBar(projectile,art,Vector3.zero,Vector3.zero,.082f,MallDevices.Amber);
                streak.endColor=new Color(1,.65f,.11f,0);
                foamContacts=new RaycastHit[20];
            }
            projectile.gameObject.SetActive(true);
            projectile.position=at;
            streak.SetPosition(1,Vector3.zero);
            foamVelocity=velocity;
            banked=bounced;
            foamExpires=Time.time+remaining;
        }

        internal bool FireFoam()
        {
            if (IsPaused || EquippedGadget!=PrototypeRecipe.StarLauncher || Time.time<nextFoam) return false;
            var sight=player.View.transform;
            BeginFoam(sight.position,sight.forward*35f+Vector3.up*.87f,FoamFlight,false);
            nextFoam=Time.time+FoamCooldown;
            OrbitSound(false,.82f);
            return true;
        }

        // Reuse one impact burst. Its lifetime is shorter than the shot cooldown.
        private Transform foamPop, foamTag;
        private TextMesh foamWord;
        private Transform[] foamRays;
        private float popStart;
        private bool trickShot;

        private void PopFoam(Vector3 at)
        {
            if (foamPop==null)
            {
                foamPop=Group(transform,"Prize impact",Vector3.zero);
                foamRays=new Transform[10];
                for (int i=0;i<foamRays.Length;i++)
                    foamRays[i]=Block(foamPop,"Burst",Vector3.zero,Vector3.one,
                        i%3==1 ? art.Mint : i%3==2 ? art.Cream : art.Mustard).transform;
                foamTag=Group(foamPop,"Comic strip",Vector3.zero);
                Block(foamTag,"Backdrop",Vector3.zero,new(1.19f,.345f,.03f),art.Ink);
                foamWord=art.Lettering(foamTag,"BANK!",new(0,0,-.024f),.05f,art.Mustard.color);
            }
            trickShot=banked;
            foamPop.gameObject.SetActive(true);
            var view=player.View.transform;
            foamPop.position=Vector3.MoveTowards(at,view.position,.29f);
            foamPop.localScale=Vector3.one*Mathf.Clamp((view.position-at).magnitude*.16f,.22f,1.44f);
            foamWord.text=trickShot ? "BANK!" : "BOOP";
            foamWord.color=trickShot ? art.Mustard.color : art.Mint.color;
            popStart=Time.time;
            AnimatePop();
        }

        private void AnimatePop()
        {
            float t=(Time.time-popStart)/(trickShot ? .75f : .49f);
            if (t>=1) { foamPop.gameObject.SetActive(false); return; }
            foamPop.rotation=player.View.transform.rotation;
            float s=Mathf.Min(1,.5f+6*t)*Mathf.Clamp01((1-t)*4);
            foamTag.localScale=Vector3.one*(trickShot ? s : .72f*s);
            foamTag.localPosition=new(.84f,.3f+.57f*t,-.15f);
            foamTag.localRotation=Quaternion.Euler(0,0,8+4*Mathf.Sin(t*6.28f));
            for (int i=0;i<foamRays.Length;i++)
            {
                var r=foamRays[i];
                float angle=i*36+24*t;
                var spin=Quaternion.Euler(0,0,angle);
                r.localRotation=spin;
                r.localPosition=spin*Vector3.right*(.26f+(.52f+.12f*(i%3))*t);
                r.localScale=new Vector3(.24f,.062f,.04f)*(1-t);
            }
        }

        private void UpdateLauncher()
        {
            if (foamPop!=null && foamPop.gameObject.activeSelf) AnimatePop();
            if (launcher!=null && launcher.gameObject.activeSelf) PoseLauncher();
            UpdateStar();
            if (!FlyingFoam) return;
            if (Time.time>=foamExpires) { projectile.gameObject.SetActive(false); return; }
            // A swept sphere catches thin shelves even on slow frames. Spend the rest of
            // this frame's travel after a bank and stop at the second surface.
            float left=Time.deltaTime;
            while (left>.00001f)
            {
                float dt=Mathf.Min(.032f,left);
                var dir=foamVelocity.normalized;
                float travel=foamVelocity.magnitude*dt;
                int count=Physics.SphereCastNonAlloc(projectile.position,.116f,dir,foamContacts,travel,~0,
                    QueryTriggerInteraction.Ignore);
                int best=-1;
                for (int i=0;i<count;i++)
                {
                    var c=foamContacts[i];
                    if (c.collider is CharacterController || c.collider.transform.IsChildOf(player.transform)) continue;
                    if (best<0 || c.distance<foamContacts[best].distance) best=i;
                }
                if (best>=0)
                {
                    var hit=foamContacts[best];
                    var person=hit.collider.GetComponentInParent<MallPersonVisual>();
                    if (person!=null)
                    {
                        var away=Vector3.ProjectOnPlane(dir,Vector3.up).normalized;
                        var impulse=away*7.4f+Vector3.up*2.8f;
                        if (HitPerson(person,banked ? impulse*1.35f : impulse,false,banked ? 100 : 50))
                        {
                            contactTime=Time.time;
                            PopFoam(hit.point);
                            OrbitSound(true,banked ? 1.65f : 1.08f);
                        }
                    }
                    else if (SodaActive && hit.collider==can.Shell)
                    {
                        HitCan();
                        projectile.gameObject.SetActive(false);
                        return;
                    }
                    if (person!=null || banked || hit.distance<=0)
                    {
                        projectile.gameObject.SetActive(false);
                        return;
                    }
                    banked=true;
                    projectile.position+=dir*hit.distance+hit.normal*.014f;
                    BankStar(projectile.position);
                    foamVelocity=Vector3.Reflect(foamVelocity,hit.normal)*.82f;
                    left-=dt*hit.distance/travel;
                    OrbitSound(false,1.65f);
                    continue;
                }
                projectile.position+=dir*travel;
                foamVelocity+=Vector3.down*(dt*5f);
                left-=dt;
            }
            projectile.rotation=Quaternion.LookRotation(foamVelocity);
            streak.SetPosition(1,Vector3.back*1.27f);
        }
    }
}

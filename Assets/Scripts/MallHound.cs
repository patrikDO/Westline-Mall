using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    [Serializable]
    internal sealed class HoundSave
    {
        public int Finds, Stops;
        public bool Rest, Carrying, Pursuit;
        public float Recharge;
        public Vector3 Position;
        public string Scent;
        public string[] Returned;
    }

    public sealed partial class MallPrototype
    {
        internal const int AdoptCost=4800, CollarGoal=6, DailyBags=3;
        private BiscuitArt dog;
        private NavMeshAgent paws;
        private Collider dogTarget;
        private Transform whistle, handbag;
        private Renderer whistleLamp;
        private readonly HashSet<string> returnedBags=new();
        private readonly NavMeshPath dogPath=new();
        private float searchAgain, digEnd, petUntil, nextBark, dogMessageUntil, whistleAt=-10;
        private string dogMessage, bagShop;
        private bool sic, carrying, resting, pursuing;
        private Vector3 bagPoint, lastGoal, lastDogPosition;
        private MallEnemy barkTarget;
        private float movingSince, nextTrail;
        private AudioSource dogSpeaker, whistleSpeaker;
        private AudioClip yap, tweet;
        internal bool AtPetStand {get; private set;}
        internal bool FacingBiscuit {get; private set;}
        internal bool BagInMouth => carrying;
        internal bool HoundResting => resting;
        internal bool SearchingBag => bagShop!=null && !carrying;
        internal bool InPursuit => pursuing;
        internal Vector3? BiscuitPosition => AwakeDog ? dog.Root.position : null;
        internal int BagsToday => returnedBags.Count;
        internal int BagsFound {get; private set;}
        internal int ThievesStopped {get; private set;}
        internal bool GoldCollar => BagsFound>=CollarGoal;
        internal int BagReward => (GoldCollar ? 1200:800)+(BagsToday==DailyBags-1 ? 1200:0);
        internal string DogNotice => Time.time<dogMessageUntil ? dogMessage : null;
        internal MallTenant PetStore => leases.Find(t=>t.Shop.Kind==ShopKind.Pets);
        internal bool AwakeDog => dog!=null && dog.Root.gameObject.activeSelf;
        internal string DogPrompt => carrying ? $"Return handbag   ·   +{Money(BagReward)}" : "Pet Biscuit";
        internal string DogHint
        {
            get
            {
                if (NightActive) return "Off duty during night events";
                if (resting) return "Click to call Biscuit";
                if (carrying) return "Click Biscuit for the reward";
                if (pursuing) return "Chasing a thief!";
                if (ActiveThief!=null) return "Click to chase the thief";
                if (barkTarget!=null && barkTarget.Dangerous) return "Bark attack!";
                if (SearchingBag) return "On the scent";
                if (Phase!=DayPhase.Trading) return "Find bags during trading";
                if (BagsToday==DailyBags) return "All bags found today";
                if (SecondsRemaining<16) return "Search again tomorrow";
                return $"Click to fetch   ·   {BagsToday}/{DailyBags}";
            }
        }

        private bool CanAdopt(MallTenant t) => !progression.WhistleOwned && t!=null && t.Shop!=null &&
            t.Shop.Kind==ShopKind.Pets && leases.Contains(t) && t.AtDestination && !t.Shop.OnStrike &&
            !Collecting && !NightActive && Phase is DayPhase.Ready or DayPhase.Trading;

        private void PetOptions(MallTenant owner)
        {
            if (!progression.WhistleOwned)
            {
                ActionInfo=CanAdopt(owner) ? "Finds lost handbags. Takes shoplifting personally." :
                    owner.Shop.OnStrike ? "Resolve the strike first." : "Come back when Dot is here.";
                Purchase("Adopt Biscuit + whistle",AdoptCost,()=>Adopt(owner),CanAdopt(owner));
            }
            else
            {
                ActionInfo=$"Bags found   {BagsFound}      Thieves stopped   {ThievesStopped}";
                Commit("Equip whistle",()=>EquipGadget(PrototypeRecipe.Whistle));
            }
        }

        internal bool Adopt(MallTenant owner)
        {
            if (!CanAdopt(owner) || CashCents<AdoptCost || !SpawnBiscuit(PlayerPosition+PlayerHeading*2.09f)) return false;
            CashCents-=AdoptCost;
            progression.WhistleOwned=true;
            EquipGadget(PrototypeRecipe.Whistle);
            GoodDog("Biscuit is on the payroll!");
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal bool TrackPetShop()
        {
            if (!TabletOpen || !progression.MinimapBuilt || PetStore is not { } store) return false;
            directoryWaypoint=store;
            tracking=MapDestination.Directory;
            MapVisible=true;
            CloseTablet();
            return true;
        }

        private void EquipWhistle()
        {
            if (whistle==null) whistle=BiscuitArt.Whistle(player.View.transform,art,out whistleLamp);
            whistle.gameObject.SetActive(true);
        }

        private bool SpawnBiscuit(Vector3 preferred)
        {
            if (!TryDogPoint(preferred,out var point)) return false;
            if (dog==null)
            {
                dog=new BiscuitArt(transform,art);
                var root=dog.Root.gameObject;
                root.layer=2;
                root.SetActive(false);
                var collider=root.AddComponent<BoxCollider>();
                collider.isTrigger=true;
                collider.center=new Vector3(0,.499f,.08f);
                collider.size=new Vector3(.592f,1.07f,1.17f);
                dogTarget=collider;
                paws=root.AddComponent<NavMeshAgent>();
                paws.height=.83f;
                paws.radius=.274f;
                paws.angularSpeed=725;
                paws.acceleration=29;
                paws.avoidancePriority=51;
                paws.obstacleAvoidanceType=ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                paws.stoppingDistance=.16f;
                paws.autoRepath=true;
                dogSpeaker=root.AddComponent<AudioSource>();
                dogSpeaker.playOnAwake=false;
                dogSpeaker.spatialBlend=.8f;
                dogSpeaker.minDistance=3f;
                dogSpeaker.maxDistance=15f;
                whistleSpeaker=player.View.gameObject.AddComponent<AudioSource>();
                whistleSpeaker.playOnAwake=false;
                yap=MakeDogCue(false);
                tweet=MakeDogCue(true);
                handbag=BiscuitArt.Satchel(transform,art);
                handbag.gameObject.SetActive(false);
            }
            dog.Root.position=point;
            dog.Root.gameObject.SetActive(true);
            if (!paws.isOnNavMesh || !paws.Warp(point))
            {
                dog.Root.gameObject.SetActive(false);
                return false;
            }
            paws.ResetPath();
            lastDogPosition=point;
            movingSince=Time.time;
            nextTrail=0;
            TurnDog(PlayerPosition,360f);
            return true;
        }

        private bool TryDogPoint(Vector3 wish,out Vector3 point)
        {
            bool Sample(Vector3 at,out Vector3 result)
            {
                result=default;
                if (!NavMesh.SamplePosition(at,out var spot,1.5f,NavMesh.AllAreas)) return false;
                result=spot.position;
                return true;
            }
            return Sample(wish,out point) || Sample(PlayerPosition-PlayerHeading*1.9f,out point) ||
                Sample(PlayerPosition,out point);
        }

        internal void RestDog(bool rest)
        {
            if (!progression.WhistleOwned || resting==rest || NightActive) return;
            resting=rest;
            if (rest)
            {
                if (AwakeDog) dog.Root.gameObject.SetActive(false);
                if (handbag!=null) handbag.gameObject.SetActive(false);
                sic=pursuing=false;
                barkTarget=null;
            }
            else if (SpawnBiscuit(PlayerPosition+PlayerHeading*2.09f))
            {
                PositionBag();
                GoodDog("Back on duty!");
            }
            else resting=true;
            SavePlanningCheckpoint();
        }

        private void GoodDog(string words,bool bark=true)
        {
            dogMessage=words;
            dogMessageUntil=Time.time+2.8f;
            if (bark && AwakeDog && dogSpeaker!=null) dogSpeaker.PlayOneShot(yap,.39f);
        }

        internal bool PetBiscuit()
        {
            if (!AwakeDog || IsPaused || NightActive || !FacingBiscuit || Time.time<petUntil-.63f) return false;
            petUntil=Time.time+1.28f;
            if (!carrying)
            {
                GoodDog(((BagsFound+Day)%3) switch
                {
                    0=>"Employee of the month.",
                    1=>"Union break. Three pats.",
                    _=>"Tail speed at maximum."
                });
                return true;
            }
            int reward=BagReward;
            if (bagShop==null || !returnedBags.Add(bagShop)) return false;
            BagsFound++;
            ClearBag();
            CashCents+=reward;
            RefreshLedger();
            GoodDog(BagsFound==CollarGoal ? $"Gold collar!   +{Money(reward)}" :
                BagsToday==DailyBags ? $"All three home!   +{Money(reward)}" : $"Handbag {BagsToday}/{DailyBags}   +{Money(reward)}");
            SavePlanningCheckpoint();
            return true;
        }

        private void ClearBag()
        {
            bagShop=null;
            carrying=false;
            digEnd=0;
            PositionBag();
        }

        private void PositionBag()
        {
            if (handbag==null) return;
            handbag.gameObject.SetActive(bagShop!=null && AwakeDog);
            if (carrying)
            {
                handbag.SetParent(dog.Jaw,false);
                handbag.localPosition=new(0,0,.044f);
                handbag.localRotation=Quaternion.identity;
            }
            else
            {
                handbag.SetParent(transform,false);
                handbag.position=bagPoint+Vector3.up*.31f;
                handbag.localRotation=Quaternion.Euler(0,31,0);
            }
        }

        private void ResetDogDay()
        {
            returnedBags.Clear();
            ClearBag();
            sic=pursuing=false;
            barkTarget=null;
            dogMessageUntil=petUntil=0;
        }

        // Use actual, reachable shop doors. A move or cancellation cannot reroll a paid find.
        private bool TrackScent()
        {
            if (!AwakeDog || !paws.isOnNavMesh || Phase!=DayPhase.Trading || BagsToday>=DailyBags ||
                SecondsRemaining<16 || leases.Count==0) return false;
            int start=(Day*17+BagsFound*7)%leases.Count;
            var here=MapCellAt(PlayerPosition);
            for(int pass=0;pass<2;pass++)
            for(int n=0;n<leases.Count;n++)
            {
                var shop=leases[(n+start)%leases.Count];
                if (shop.Bay.KioskOnly || shop.Bay.FoodOnly || shop.Shop.OnStrike || returnedBags.Contains(shop.TenantId)) continue;
                var door=shop.Bay.Frontage;
                if ((here==MapCellAt(shop.Bay.ShopOrigin.position))!=(pass==0)) continue;
                Vector3 point=door.position-door.forward*1.18f+door.right*1.79f;
                if ((point-PlayerPosition).sqrMagnitude>72f*72f ||
                    !MallWalkRoute.TryPlan(paws,point,dogPath,out var floor,out float walk,1.6f) ||
                    walk>Mathf.Min(98f,(SecondsRemaining-5)*3.65f)) continue;
                if (!paws.SetPath(dogPath)) continue;
                bagShop=shop.TenantId;
                bagPoint=floor;
                digEnd=petUntil=0;
                nextTrail=0;
                PositionBag();
                GoodDog("Scent   ·   "+shop.Shop.ShopName,false);
                return true;
            }
            GoodDog("Try another shopping block",false);
            return false;
        }

        internal bool BlowWhistle()
        {
            if (!progression.WhistleOwned || EquippedGadget!=PrototypeRecipe.Whistle || NightActive ||
                IsPaused || Time.time-whistleAt<.7f) return false;
            if (resting) RestDog(false);
            if (!AwakeDog) return false;
            whistleAt=Time.time;
            whistleSpeaker.PlayOneShot(tweet,.27f);
            petUntil=0;
            if (ActiveThief!=null)
            {
                sic=true;
                nextTrail=0;
                GoodDog("Biscuit is on the case!",false);
                return true;
            }
            if (ClosestThreat(PlayerPosition,MapCellAt(PlayerPosition)) is { } threat)
            {
                barkTarget=threat;
                nextTrail=0;
                GoodDog("Go get ’em!",false);
                return true;
            }
            if (carrying || SearchingBag)
            {
                if (carrying && (dog.Root.position-PlayerPosition).sqrMagnitude>100)
                    SpawnBiscuit(PlayerPosition+PlayerHeading*2.09f);
                GoodDog(carrying ? "Click Biscuit for the reward" : "Already on the scent!");
                return true;
            }
            if ((dog.Root.position-PlayerPosition).sqrMagnitude>256)
                SpawnBiscuit(PlayerPosition+PlayerHeading*2.09f);
            if (Phase!=DayPhase.Trading || SecondsRemaining<16 || BagsToday>=DailyBags)
            {
                GoodDog(DogHint);
                return true;
            }
            return TrackScent();
        }

        private void TurnDog(Vector3 target,float degrees)
        {
            Vector3 turn=target-dog.Root.position;
            turn.y=0;
            if (turn.sqrMagnitude>.01f)
                dog.Root.rotation=Quaternion.RotateTowards(dog.Root.rotation,Quaternion.LookRotation(turn),degrees);
        }

        private void PausePaws(Vector3 at)
        {
            if (paws.hasPath) paws.ResetPath();
            TurnDog(at,Time.deltaTime*520f);
            movingSince=Time.time;
            nextTrail=0;
        }

        private void RunTo(Vector3 goal,float speed)
        {
            paws.speed=speed;
            if ((lastDogPosition-dog.Root.position).sqrMagnitude>.09f)
            {
                lastDogPosition=dog.Root.position;
                movingSince=Time.time;
            }
            if (Time.time-movingSince>6f)
            {
                sic=false;
                barkTarget=null;
                if (SearchingBag)
                {
                    ClearBag();
                    GoodDog("Trail blocked. Try again.",false);
                }
                SpawnBiscuit(PlayerPosition-PlayerHeading*2);
                return;
            }
            if (Time.time<nextTrail) return;
            nextTrail=Time.time+.21f;
            if (paws.hasPath && paws.pathStatus==NavMeshPathStatus.PathComplete && (lastGoal-goal).sqrMagnitude<.15f)
                return;
            if (MallWalkRoute.TryPlan(paws,goal,dogPath,out _,out _,1.65f) && paws.SetPath(dogPath))
                lastGoal=goal;
        }

        private void UpdateBiscuit()
        {
            if (!progression.WhistleOwned || resting) return;
            if (whistle!=null && whistle.gameObject.activeSelf)
            {
                float u=Mathf.Clamp01((Time.time-whistleAt)*2.9f);
                whistle.localPosition=new(.181f,-.164f+.039f*Mathf.Sin(Mathf.PI*u),.49f);
                var mat=carrying ? art.BannerGold : pursuing ? art.Coral : GoldCollar ? art.BannerIce : art.Mint;
                if (whistleLamp.sharedMaterial!=mat) whistleLamp.sharedMaterial=mat;
            }
            if (NightActive)
            {
                if (AwakeDog)
                {
                    dog.Root.gameObject.SetActive(false);
                    handbag.gameObject.SetActive(false);
                }
                return;
            }
            if (!AwakeDog || !paws.isOnNavMesh)
            {
                if (Time.time<searchAgain) return;
                searchAgain=Time.time+1;
                if (!SpawnBiscuit(PlayerPosition+PlayerHeading*2.09f)) return;
                PositionBag();
            }
            if (SearchingBag && Phase!=DayPhase.Trading) ClearBag();
            var pos=dog.Root.position;
            Vector3 foot=PlayerPosition;
            float distance=(foot-pos).sqrMagnitude;
            if (ActiveThief is { } suspect)
            {
                var d=(suspect.Position-pos).sqrMagnitude;
                if (!sic && d<13*13 && !DogBlocked(suspect.Position)) sic=true;
                pursuing=sic;
            }
            else pursuing=sic=false;
            if (barkTarget==null || !barkTarget.Dangerous) barkTarget=null;
            bool dig=false, sit=false;
            if (pursuing)
            {
                var dest=ActiveThief.Position;
                if ((dest-pos).sqrMagnitude<1.88f && !DogBlocked(dest))
                {
                    if (ActiveThief.Stop((dest-pos).normalized*5+Vector3.up*3))
                    {
                        StopThief(false);
                        ThievesStopped++;
                        GoodDog("Arrested by a loaf.");
                    }
                    sic=pursuing=false;
                    PausePaws(dest);
                }
                else RunTo(dest,GoldCollar ? 9:8);
            }
            else if (barkTarget!=null)
            {
                var dest=barkTarget.transform.position;
                if ((dest-pos).sqrMagnitude>5 || DogBlocked(dest)) RunTo(dest,7f);
                else
                {
                    PausePaws(dest);
                    if (Time.time>=nextBark)
                    {
                        nextBark=Time.time+2.3f;
                        if (barkTarget.Hit(55,(dest-pos).normalized*5f+Vector3.up*2f,false))
                            GoodDog("Bark attack!   55");
                    }
                }
            }
            else if (Time.time<petUntil && distance<12f)
            {
                sit=true;
                PausePaws(foot);
            }
            else if (SearchingBag)
            {
                if ((bagPoint-pos).sqrMagnitude>.68f)
                {
                    digEnd=0;
                    RunTo(bagPoint,GoldCollar ? 8.6f : 6.6f);
                }
                else
                {
                    PausePaws(bagPoint);
                    if (digEnd==0) digEnd=Time.time+.85f;
                    if (Time.time>=digEnd)
                    {
                        carrying=true;
                        PositionBag();
                        GoodDog("Found one!   Click Biscuit");
                    }
                    else dig=true;
                }
            }
            else
            {
                if (distance>52*52)
                    SpawnBiscuit(foot-PlayerHeading*2.5f);
                else if (distance>(carrying ? 4.55f:5.7f) || DogBlocked(foot))
                    RunTo(foot,distance<14 ? 3.3f : carrying ? 7.6f : distance>64 ? 10f:5.6f);
                else
                {
                    sit=true;
                    PausePaws(foot);
                }
            }
            dog.Animate(paws.velocity.magnitude,sit,dig,Time.time<petUntil || pursuing,carrying,GoldCollar);
        }

        private bool DogBlocked(Vector3 target) => Physics.Linecast(dog.Root.position+Vector3.up*.56f,
            target+Vector3.up*.66f,1<<0,QueryTriggerInteraction.Ignore);

        private void SaveHound(MallCheckpoint save)
        {
            if (!progression.WhistleOwned) return;
            save.Hound=new HoundSave
            {
                Finds=BagsFound, Stops=ThievesStopped, Rest=resting, Scent=bagShop,
                Position=BiscuitPosition ?? PlayerPosition, Carrying=carrying,
                Returned=new List<string>(returnedBags).ToArray(), Pursuit=sic, Recharge=TimeLeft(nextBark)
            };
        }

        private void LoadHound(MallCheckpoint save)
        {
            if (!progression.WhistleOwned || save.Version<35 || save.Hound is not { } h) return;
            BagsFound=Mathf.Clamp(h.Finds,0,100000000);
            ThievesStopped=Mathf.Clamp(h.Stops,0,100000000);
            resting=h.Rest;
            nextBark=Time.time+(h.Recharge is >=0 and <=2.3f ? h.Recharge : 0);
            sic=h.Pursuit && ActiveThief!=null;
            foreach (var id in h.Returned ?? Array.Empty<string>())
                if (returnedBags.Count<DailyBags && !string.IsNullOrEmpty(id) && tenants.Exists(t=>t.TenantId==id))
                    returnedBags.Add(id);
            if (!resting && !NightActive)
                SpawnBiscuit(float.IsFinite(h.Position.sqrMagnitude) ? h.Position : PlayerPosition);
            if (BagsToday>=DailyBags || string.IsNullOrEmpty(h.Scent) || returnedBags.Contains(h.Scent)) return;
            var shop=tenants.Find(t=>t.TenantId==h.Scent);
            if (shop==null) return;
            if (!h.Carrying)
            {
                if (Phase!=DayPhase.Trading || shop.Bay==null || shop.Shop==null) return;
                var door=shop.Bay.Frontage;
                if (!NavMesh.SamplePosition(door.position-door.forward*1.18f+door.right*1.79f,out var at,1.6f,NavMesh.AllAreas)) return;
                bagPoint=at.position;
            }
            bagShop=h.Scent;
            carrying=h.Carrying;
            PositionBag();
        }

        private static AudioClip MakeDogCue(bool whistleTone)
        {
            const int hz=24000;
            var pcm=new float[whistleTone ? 7360:5620];
            float phase=0;
            for (int i=0;i<pcm.Length;i++)
            {
                float t=i/(float)hz;
                float u=i/(float)pcm.Length;
                float env=Mathf.Sin(u*Mathf.PI);
                phase+=Mathf.PI*2*(whistleTone ? 1160+460*env+15*Mathf.Sin(45*t) :
                    183+228*Mathf.Sin(u*4)+14*Mathf.Sin(244*t))/hz;
                pcm[i]=whistleTone ? .22f*env*Mathf.Sin(phase) :
                    .26f*env*(Mathf.Sin(phase)+.65f*Mathf.Sin(3*phase)+.28f*Mathf.Sin(5*phase))*Mathf.Exp(-u);
            }
            var clip=AudioClip.Create(whistleTone ? "Here, Biscuit!" : "Biscuit bark",pcm.Length,1,hz,false);
            clip.SetData(pcm,0);
            return clip;
        }
    }
}

using UnityEngine;
using UnityEngine.AI;
using static Westline.MallArt;

namespace Westline
{
    internal enum HostileKind { Thief, Angry, Mutant, Model, Vault }

    // Thieves keep their own route. Rage temporarily takes over a shopper's existing body.
    internal sealed partial class MallEnemy : MonoBehaviour
    {
        internal HostileKind Kind { get; private set; }
        internal int Health { get; private set; }
        internal int Maximum { get; private set; }
        internal bool Runner { get; private set; }
        internal float AttackDelay
        {
            get => Mathf.Max(0, nextAttack - Time.time);
            set => nextAttack = Time.time + Mathf.Clamp(value,0,1.7f);
        }
        internal bool Out => Health <= 0;
        internal bool IsVisitor => shopper != null;
        internal bool Dangerous => !Out && !retreating && Time.time < expires && gameObject.activeInHierarchy;
        internal Vector3 Head => visual.HeadPosition;
        internal float Remaining => Mathf.Max(0, expires - Time.time);
        private MallPersonVisual visual;
        private MallCustomer shopper;
        private NavMeshAgent agent;
        private MallAgentWalk walk;
        private float nextPlan, nextAttack, expires, stagger;
        private bool retreating;

        internal static MallEnemy Bind(MallPersonVisual person, HostileKind type, MallLayout layout,
            MallCustomer visitor = null, int health = 0, float seconds = 0)
        {
            var enemy = person.gameObject.AddComponent<MallEnemy>();
            enemy.Kind = type;
            enemy.visual = person;
            enemy.shopper = visitor;
            enemy.agent = person.GetComponent<NavMeshAgent>();
            enemy.walk = new MallAgentWalk(layout, enemy.agent);
            enemy.Maximum = type == HostileKind.Thief ? 50 : type == HostileKind.Angry ? 65 : 150;
            enemy.Health = health > 0 ? Mathf.Min(health, enemy.Maximum) : enemy.Maximum;
            enemy.expires = Time.time + (seconds > 0 ? seconds : type == HostileKind.Angry ? 25f : 76f);
            if (type != HostileKind.Thief)
            {
                enemy.agent.speed = type == HostileKind.Mutant ? 3.7f : 3.2f;
                enemy.agent.acceleration = 17;
                enemy.agent.avoidancePriority = 28;
                enemy.agent.updateRotation = true;
            }
            return enemy;
        }

        internal static MallEnemy Spawn(MallLayout layout, MallArt art, Vector3 point, HostileKind kind,
            int health = 0, float seconds = 0, bool runner = false, bool boss = false)
        {
            if (!NavMesh.SamplePosition(point, out var floor, 2f, NavMesh.AllAreas)) return null;
            bool mutant = kind == HostileKind.Mutant;
            var person = Group(layout.Geometry, mutant ? "Lab escapee" : "Angry shopper", Vector3.zero);
            person.gameObject.SetActive(false);
            person.position = floor.position;
            var model = MallPeople.Build(person, art, false);
            model.Dress(3, runner ? art.Mustard : mutant ? art.BannerPurple : art.Coral, mutant ? art.Leaf : art.Skin[0]);
            if (kind == HostileKind.Model) DressModel(person, model, art, boss);
            if (mutant)
            {
                person.localScale = runner ? new(.94f,1.05f,.96f) : new(1.36f, 1.18f, 1.30f);
                var torso = model.Uniform;
                for (int i = -1; i <= 1; i++)
                {
                    var shard = art.Beveled(torso, "Crystal growth", new(i*.245f,1.52f,-.178f),
                        new(.164f,.54f-.11f*Mathf.Abs(i),.16f), runner ? art.Coral : i == 0 ? art.Mint : art.Teal, true);
                    shard.transform.localRotation = Quaternion.Euler(-26,0,-i*32);
                }
                for (int i = -1; i <= 1; i+=2)
                    art.Beveled(torso,"Shoulder growth",new(i*.28f,1.36f,-.03f),new(.24f,.205f,.29f),art.Leaf);
                Block(torso,"Lab tag",new(.11f,1.15f,.162f),new(.092f,.13f,.018f),art.Mustard);
            }
            var agent = person.gameObject.AddComponent<NavMeshAgent>();
            agent.radius = .28f;
            agent.height = 1.82f;
            agent.stoppingDistance = .42f;
            agent.angularSpeed = 480;
            person.gameObject.SetActive(true);
            if (agent.isOnNavMesh)
            {
                var enemy = Bind(model, kind, layout, null, health, seconds);
                if (kind == HostileKind.Model) enemy.ConfigureModel(art, boss, health);
                if (runner)
                {
                    enemy.Runner = true;
                    enemy.Maximum = 75;
                    enemy.Health = Mathf.Min(enemy.Health, enemy.Maximum);
                    agent.speed = 4.95f;
                    agent.stoppingDistance = .15f;
                }
                return enemy;
            }
            Destroy(person.gameObject);
            return null;
        }

        internal bool Hit(int damage, Vector3 impulse, bool blast)
        {
            if (Out || visual.Down) return false;
            if (Kind == HostileKind.Model && Coverage > 0)
            {
                damage = AbsorbDamage(damage);
                if (damage <= 0) return true;
            }
            Health = Mathf.Max(0, Health - damage);
            if (Foreman && !Out) return true;
            if (Kind == HostileKind.Vault && !Out)
            {
                stagger = Time.time + .85f;
                return true;
            }
            if (Out || blast)
            {
                visual.KnockBack(impulse);
                if (Out) Knockout();
            }
            else
            {
                stagger = Time.time + .38f;
                if (agent.isOnNavMesh) agent.Move(Vector3.ProjectOnPlane(impulse, Vector3.up) * .07f);
            }
            return true;
        }

        internal void Knockout()
        {
            Health = 0;
            Spill();
            if (Kind == HostileKind.Vault) vaultOwner?.FinishVault(this,true);
            if (dangerRing != null) dangerRing.enabled = false;
            if (visual.Down) GetComponent<MallKnockdown>().StayDown(4.2f);
        }

        internal bool Tick(MallPrototype mall)
        {
            if (!gameObject.activeInHierarchy || !agent.isOnNavMesh) return false;
            if (visual.Down) return true;
            if (Carrier) return ChaseManager(mall);
            if (Kind == HostileKind.Vault) return TickVault();
            if (Kind == HostileKind.Model) return !Out && TickModel(mall);
            if (Out || Time.time >= expires)
            {
                if (shopper != null) return false;
                if (!retreating)
                {
                    retreating = true;
                    if (!walk.TryAssign(mall.FindVisitorExit(transform.position).position, out _)) return false;
                }
                visual.Walk(agent.velocity.magnitude, Time.deltaTime);
                return walk.Tick() == MallAgentWalkStatus.Moving;
            }
            visual.Walk(agent.velocity.magnitude, Time.deltaTime);
            if (Time.time < stagger || Time.time < nextPlan) return true;
            nextPlan = Time.time + .24f;
            var pos = transform.position;
            if (Runner && mall.DefendingDuck)
            {
                var target = mall.DuckPosition;
                if ((target - pos).sqrMagnitude >= 1.72f * 1.72f)
                {
                    var approach = Vector3.ProjectOnPlane(pos - target, Vector3.up).normalized;
                    walk.TryAssign(target + approach * 1.15f, out _);
                    return true;
                }
                if (agent.hasPath) agent.ResetPath();
                if (Time.time >= nextAttack)
                {
                    nextAttack = Time.time + 1.7f;
                    visual.BrowseProduct();
                    mall.PeckDuck();
                }
                return true;
            }
            var victim = mall.NightActive ? null : mall.NearestVictim(pos, shopper);
            bool player = mall.NightActive || (mall.PlayerPosition - pos).sqrMagnitude < 8f * 8f;
            var goal = player || victim == null ? mall.PlayerPosition : victim.transform.position;
            if (!player && victim == null && (goal - pos).sqrMagnitude > 22f * 22f)
            {
                if (!agent.hasPath || walk.Tick() != MallAgentWalkStatus.Moving)
                    if (NavMesh.SamplePosition(pos + new Vector3(Random.Range(-14f,14f),0,Random.Range(-14f,14f)),
                        out var roam, 4f, NavMesh.AllAreas)) walk.TryAssign(roam.position, out _);
                return true;
            }
            walk.TryAssign(goal, out _);
            if (Time.time < nextAttack || (goal - pos).sqrMagnitude > 1.85f * 1.85f ||
                Physics.Linecast(pos + Vector3.up, goal + Vector3.up, 1 << 0, QueryTriggerInteraction.Ignore))
                return true;
            nextAttack = Time.time + 1.45f;
            var direction = Vector3.ProjectOnPlane(goal - pos, Vector3.up).normalized;
            if (direction != Vector3.zero) transform.rotation = Quaternion.LookRotation(direction);
            visual.BrowseProduct();
            if (player) mall.HurtPlayer(Kind == HostileKind.Mutant ? 24 : 12);
            else if (victim != null) victim.Scatter(direction);
            return true;
        }

        internal void Retire()
        {
            if (shopper != null)
            {
                shopper.EndRage();
                Destroy(this);
            }
            else
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.AI;
using Zombtoy.Arena;

namespace Zombtoy.Jack
{
    [RequireComponent(typeof(EnemyHealth), typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public sealed class JackTackle : MonoBehaviour
    {
        [Header("Leap")]
        [Min(1)] public int damage = 15;
        [Min(3)] public float range = 11;
        [Min(.1f)] public float windUp = .65f, flight = 1.25f, recovery = .95f;
        [Min(1)] public float arcHeight = 6;
        [Min(1)] public float blastRadius = 2.35f;
        [Min(0)] public float cooldown = 3.5f;
        public GameObject shockWave;
        public Material warningMaterial;
        [Header("Finish and aim")]
        public GameObject classicModel;
        [Range(0, 1)] public float nightChance = .5f;
        [Min(0)] public float lockWeight = 1, trackWeight = 1, leadWeight = 1;
        [Min(0)] public float supplyWeight = 1, supplyRadius = 3.5f;
        [Min(0)] public float leadSeconds = .48f, maxLead = 2.8f;
        public AudioClip winding, spring, drain;
        [Range(0, 1)] public float cueVolume = .7f;
        [Header("Night Knit landing")]
        [Min(0)] public float freezeTime = 2.1f;
        [Min(0)] public int manaDrain = 150;
        [Header("Classic attacks")]
        [Range(0, 1)] public float reduction = .5f;
        [Min(0)] public float weakenTime = 3;
        public GameObject mineModel;
        [Min(1)] public int mineCap = 12, mineDamage = 40;
        [Min(.1f)] public float mineRadius = 2.2f, mineTrigger = .83f;
        [Min(0)] public float armDelay = .65f;

        enum AimMode { Lock, Track, Lead, Supply }
        AimMode aimMode;
        public bool Night { get; private set; }
        Vector3 lastPlayer, velocity;
        AudioSource speaker;
        float nextPlan;

        [Header("Ground")]
        [Min(.1f)] public float hopLength = 2.6f, hopTime = .66f;
        [Min(1)] public int strikeDamage = 8;
        [Min(.5f)] public float reach = 1.65f;

        internal enum Phase { Waiting, Hop, Strike, Winding, Leap, Recover }
        internal Phase State { get; private set; }
        internal Vector3 Landing { get; private set; }
        float elapsed, idle, nextLeap, hopDistance;
        Vector3 start, direction;
        NavMeshAgent agent;
        Rigidbody rigid;
        EnemyHealth health;
        PlayerHealth player;
        JackMechanism toy;
        Transform model;
        CapsuleCollider body;
        LineRenderer ring;
        NavMeshPath path;
        readonly Vector3[] corners = new Vector3[64];
        readonly Collider[] overlaps = new Collider[32];
        readonly RaycastHit[] hits = new RaycastHit[32];
        bool interrupted, kinematic;
        [Min(.05f)] public float strikeTime = .19f;
        [Min(.05f)] public float strikeRecovery = .25f;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            rigid = GetComponent<Rigidbody>();
            body = GetComponent<CapsuleCollider>();
            health = GetComponent<EnemyHealth>();
            speaker = GetComponent<AudioSource>();
            toy = GetComponentInChildren<JackMechanism>();
            Night = !classicModel || nightChance >= 1 || Random.value < nightChance;
            if (!Night)
            {
                var knit = toy.transform.parent.gameObject;
                knit.SetActive(false);
                toy = Instantiate(classicModel, transform, false).GetComponentInChildren<JackMechanism>();
                Destroy(knit);
            }
            model = toy.transform.parent;
            toy.enabled = false;
            toy.motion = JackMechanism.Motion.Loop;
            toy.Sample(5);
            agent.updateRotation = false;
            path = new NavMeshPath();
        }

        void Start()
        {
            player = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerHealth>();
            lastPlayer = health.AimPoint;
        }

        void Enter(Phase phase)
        {
            State = phase;
            elapsed = 0;
            model.localPosition = Vector3.zero;
            if (phase == Phase.Recover || phase == Phase.Waiting) toy.Sample(5);
        }

        void Update()
        {
            if (Time.deltaTime <= 0) return;
            if (health.isDead || !player || player.isDead)
            {
                Cancel();
                if (health.isDead) toy.Sample(0);
                enabled = false;
                return;
            }
            if (!agent.enabled || !agent.isOnNavMesh)
            {
                if (!interrupted) Cancel();
                interrupted = true;
                return;
            }
            if (interrupted)
            {
                Enter(Phase.Recover);
                interrupted = false;
            }
            var movement = Flat(health.AimPoint - lastPlayer) / Time.deltaTime;
            velocity = Vector3.Lerp(velocity, movement, 1 - Mathf.Exp(-12 * Time.deltaTime));
            lastPlayer = health.AimPoint;
            idle += Time.deltaTime;
            if (State != Phase.Winding && State != Phase.Leap)
                toy.Sample(5 + Mathf.PingPong(idle, 2.9f));
            if (!health.CanAttack) return;
            float pace = health.NavAgent_Speed > 0 ? agent.speed / health.NavAgent_Speed : 1;
            elapsed += Time.deltaTime * (State == Phase.Recover ? 1 : pace);
            switch (State)
            {
                case Phase.Waiting:
                    if (elapsed >= .1f) Aim();
                    break;
                case Phase.Hop:
                    float t = Mathf.Clamp01(elapsed / hopTime);
                    model.localPosition = Vector3.up * (.88f * t * (1 - t));
                    float step = Mathf.Min(hopDistance, hopLength * Time.deltaTime * pace / hopTime);
                    agent.Move(direction * step);
                    hopDistance -= step;
                    if (t >= 1 || hopDistance < .001f) Enter(Phase.Waiting);
                    break;
                case Phase.Strike:
                    float swing = Mathf.Clamp01(elapsed / strikeTime);
                    model.localPosition = Vector3.forward * (.26f * Mathf.Sin(Mathf.PI * swing));
                    if (swing >= 1)
                    {
                        if (InReach(transform.position, reach) &&
                            Vector3.Dot(direction, Flat(health.AimPoint - transform.position)) >= 0)
                            Hit(strikeDamage, false);
                        Enter(Phase.Waiting);
                        elapsed = -strikeRecovery;
                    }
                    break;
                case Phase.Winding:
                    float close = Mathf.Clamp01(elapsed / windUp);
                    toy.Sample(close < .7f ? 8 + close / .7f : 1 + 2 * (close - .7f) / .3f);
                    if ((aimMode == AimMode.Track || aimMode == AimMode.Lead) && (Time.time >= nextPlan || close >= 1)) Retarget();
                    if (close >= 1) Launch();
                    break;
                case Phase.Leap:
                    float u = Mathf.Clamp01(elapsed / flight);
                    toy.Sample(3 + 2 * u);
                    transform.position = Arc(u);
                    if (u >= 1) Land();
                    break;
                case Phase.Recover:
                    if (elapsed >= recovery) Enter(Phase.Waiting);
                    break;
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        void Aim()
        {
            elapsed = 0;
            if (!NavMesh.SamplePosition(health.AimPoint, out var target, 2, ArenaSurface.Walkable)) return;
            var delta = Flat(target.position - transform.position);
            direction = delta.sqrMagnitude < .0001f ? transform.forward : delta.normalized;
            if (InReach(transform.position, reach))
            {
                transform.rotation = Quaternion.LookRotation(direction);
                ArenaRun.Attack();
                Enter(Phase.Strike);
                return;
            }

            if (Time.time >= nextLeap && delta.magnitude <= range && Plan(target.position))
            {
                float standard = lockWeight + trackWeight + leadWeight;
                if (!health.Turret && supplyWeight > 0 && Random.value * (standard + supplyWeight) < supplyWeight &&
                    TrySupply(target.position)) aimMode = AimMode.Supply;
                else
                {
                    float roll = Random.value * standard;
                    aimMode = roll < lockWeight ? AimMode.Lock :
                        roll < lockWeight + trackWeight ? AimMode.Track : AimMode.Lead;
                }
                transform.rotation = Quaternion.LookRotation(Flat(Landing - start));
                Enter(Phase.Winding);
                nextPlan = 0;
                if (speaker && winding) speaker.PlayOneShot(winding, cueVolume);
                MarkLanding();
                return;
            }
            if (!agent.CalculatePath(target.position, path)) return;
            int count = path.GetCornersNonAlloc(corners);
            if (count < 2) return;
            delta = Flat(corners[1] - transform.position);
            if (delta.sqrMagnitude < .0001f) return;
            direction = delta.normalized;
            transform.rotation = Quaternion.LookRotation(direction);
            float stop = count == 2 && path.status == NavMeshPathStatus.PathComplete ? 1.2f : 0;
            hopDistance = Mathf.Clamp(delta.magnitude - stop, 0, hopLength);
            Enter(Phase.Hop);
        }

        // Commit the marked spot even if the player collects the pickup mid-windup.
        bool TrySupply(Vector3 center)
        {
            foreach (var c in Physics.OverlapSphere(center, supplyRadius + 1, ~0, QueryTriggerInteraction.Collide))
            {
                if (!c.isTrigger || (!c.TryGetComponent<AmmoItem>(out _) &&
                    !c.TryGetComponent<ManaItem>(out _) && !c.TryGetComponent<HealthPotion>(out _))) continue;
                var point = c.transform.position;
                if (Flat(point - center).sqrMagnitude <= supplyRadius * supplyRadius && Plan(point, true))
                    return true;
            }
            return false;
        }

        void Retarget()
        {
            // Always take a final sample on launch, even between planning ticks.
            nextPlan = Time.time + .075f;
            var target = health.AimPoint;
            if (aimMode == AimMode.Lead)
                target += Vector3.ClampMagnitude(velocity * leadSeconds, maxLead);
            if (!NavMesh.SamplePosition(target, out var hit, .75f, ArenaSurface.Walkable)) return;
            var delta = Flat(hit.position - transform.position);
            if (delta.sqrMagnitude < .01f || delta.sqrMagnitude > range * range) return;
            var previous = Landing;
            if (!Plan(hit.position)) return;
            if (previous != Landing)
            {
                transform.rotation = Quaternion.LookRotation(Flat(Landing - start));
                MarkLanding();
            }
        }

        // Try the near side first, then flank or jump beyond a crowded player.
        static readonly int[] Angles = { 0, 60, -60, 120, -120, 180 };
        bool Plan(Vector3 target, bool exact = false)
        {
            start = transform.position;
            var previous = Landing;
            var facing = Flat(target - start).normalized;
            foreach (int angle in Angles)
            {
                if (exact && angle != 0) break;
                var point = exact ? target : target - Quaternion.Euler(0, angle, 0) * facing * 1.28f;
                if (!NavMesh.SamplePosition(point, out var hit, exact ? 1.25f : .35f, ArenaSurface.Walkable)) continue;
                if (exact && Flat(hit.position - target).sqrMagnitude > .35f * .35f) continue;
                float span = Flat(hit.position - start).magnitude;
                if (span < 2 || span > range || !Vacant(hit.position) ||
                    !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                Landing = hit.position;
                if (ClearArc())
                {
                    direction = facing;
                    return true;
                }
                // A rejected arc must never replace the last telegraphed landing.
                Landing = previous;
            }
            return false;
        }

        Vector3 Arc(float u) => Vector3.Lerp(start, Landing, u) + Vector3.up * (4 * arcHeight * u * (1 - u));

        bool Vacant(Vector3 p)
        {
            int count = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * .53f, p + Vector3.up * 1.05f,
                body.radius, overlaps, ~0, QueryTriggerInteraction.Ignore);
            if (count == overlaps.Length) return false;
            for (int i = 0; i < count; ++i)
                if (!overlaps[i].transform.IsChildOf(transform)) return false;
            return true;
        }

        // Each chord stays within H / n² of the parabola. Inflate by that
        // amount so low props can be vaulted, but the toy cannot cross walls.
        bool ClearArc()
        {
            const int n = 16;
            Vector3 a = start;
            for (int i = 1; i <= n; ++i)
            {
                var b = Arc((float)i / n);
                var d = b - a;
                int count = Physics.CapsuleCastNonAlloc(a + Vector3.up * .53f, a + Vector3.up * 1.05f,
                    body.radius + arcHeight / (n * n), d.normalized, hits, d.magnitude, ~0, QueryTriggerInteraction.Ignore);
                if (Blocked(count)) return false;
                a = b;
            }
            return true;
        }

        bool Blocked(int count)
        {
            if (count == hits.Length) return true;
            for (int i = 0; i < count; ++i)
            {
                var c = hits[i].collider;
                if (!c.GetComponentInParent<EnemyHealth>() && !c.GetComponentInParent<PlayerHealth>()) return true;
            }
            return false;
        }

        bool InReach(Vector3 center, float radius)
        {
            var delta = Flat(health.AimPoint - center);
            if (delta.sqrMagnitude > radius * radius) return false;
            return !Blocked(Physics.RaycastNonAlloc(center + Vector3.up * .55f, delta.normalized,
                hits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore));
        }

        void Launch()
        {
            start = transform.position;
            nextLeap = Time.time + flight + recovery + cooldown;
            if (!Touchdown(out _) || !ClearArc()) { Cancel(); return; }
            ArenaRun.Attack();
            // Park the agent on its last valid polygon. The actual shootable
            // capsule travels with the model and cannot bulldoze a crowd.
            agent.updatePosition = false;
            kinematic = rigid.isKinematic;
            rigid.isKinematic = true;
            body.isTrigger = true;
            if (speaker && spring) speaker.PlayOneShot(spring, cueVolume);
            Enter(Phase.Leap);
        }

        void Ground(Vector3 point)
        {
            if (agent.enabled && agent.isOnNavMesh)
            {
                if (!agent.Warp(point)) agent.Warp(start);
            }
            else transform.position = point;
            agent.updatePosition = true;
            body.isTrigger = health.isDead;
            rigid.isKinematic = kinematic;
        }

        void Cancel()
        {
            if (State == Phase.Leap) Ground(start);
            if (ring) ring.gameObject.SetActive(false);
            Enter(Phase.Recover);
        }

        void OnDisable()
        {
            if (State != Phase.Recover && toy && agent && body && rigid && health) Cancel();
        }

        void OnDestroy()
        {
            if (ring) Destroy(ring.gameObject);
        }

        // The marker stays fixed even when a character enters the landing
        // point. Only the box's resting position may move to make room.
        bool Touchdown(out Vector3 point)
        {
            point = Landing;
            if (Vacant(point)) return true;
            for (int i = 0; i < 12; ++i)
            {
                var offset = Quaternion.Euler(0, 30 * i, 0) * direction * 1.25f;
                if (!NavMesh.SamplePosition(Landing + offset, out var hit, .25f, ArenaSurface.Walkable) ||
                    NavMesh.Raycast(Landing, hit.position, out _, ArenaSurface.Walkable) || !Vacant(hit.position)) continue;
                point = hit.position;
                return true;
            }
            return false;
        }

        void Land()
        {
            if (!Touchdown(out var point)) { Cancel(); return; }
            Ground(point);
            ring.gameObject.SetActive(false);
            Enter(Phase.Recover);
            if (Flat(transform.position - point).sqrMagnitude > .04f) return;
            Pulse(shockWave, Landing, blastRadius);
            if (InReach(Landing, blastRadius)) Hit(damage, true);
            // Leave the mine at takeoff so a landing hit never forces a second hit.
            if (!Night && mineModel) JackMine.Plant(this, player, start);
        }

        void Hit(int amount, bool landing)
        {
            var turret = health.Turret;
            if (turret) { turret.Hit(amount); return; }
            player.TakeDamage(amount, gameObject);
            if (!Night) player.Weaken(weakenTime, reduction);
            else if (landing) player.Freeze(freezeTime, manaDrain, drain);
        }

        internal static void Pulse(GameObject effect, Vector3 center, float radius)
        {
            if (effect)
            {
                var pulse = Instantiate(effect, center + Vector3.up * .13f, Quaternion.identity);
                var particles = pulse.GetComponentInChildren<ParticleSystem>();
                var main = particles.main;
                main.loop = false;
                main.startSize = radius * 2;
                Destroy(pulse, 1.6f);
            }
        }

        void MarkLanding()
        {
            if (!ring)
            {
                ring = new GameObject("Jack landing").AddComponent<LineRenderer>();
                ring.sharedMaterial = warningMaterial;
                ring.loop = true;
                ring.widthMultiplier = .085f;
                ring.startColor = ring.endColor = Night ? new Color(.37f, .83f, 1) : new Color(1, .23f, .15f);
                ring.positionCount = 64;
                ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            ring.gameObject.SetActive(true);
            for (int i = 0; i < ring.positionCount; ++i)
            {
                float a = 2 * Mathf.PI * i / ring.positionCount;
                ring.SetPosition(i, Landing + new Vector3(Mathf.Cos(a) * blastRadius, .12f, Mathf.Sin(a) * blastRadius));
            }
        }
    }
}

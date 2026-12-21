using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Zombtoy.Arena;

namespace Zombtoy.Jack
{
    // The agent owns the ground position. Only the nested knitted toy follows the arc.
    [RequireComponent(typeof(EnemyHealth), typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public sealed class JackTackle : MonoBehaviour
    {
        [Header("Tackle")]
        [Min(1)] public int damage = 15;
        [Min(1)] public float range = 6f;
        [Min(0)] public float overshoot = 1.25f;
        [Min(.1f)] public float windUp = .65f;
        [Min(.1f)] public float flight = .43f;
        [Min(.1f)] public float recovery = .95f;
        [Min(0)] public float arcHeight = .38f;
        [Header("Approach")]
        [Min(.1f)] public float hopLength = 2.6f;
        [Min(.1f)] public float hopTime = .36f;
        [Header("Crowd")]
        [Min(0)] public float shove = 1.6f;
        [Tooltip("World-space capsule radius. Larger toys stop the tackle.")]
        [Min(.1f)] public float heavyRadius = .75f;

        enum Phase { Waiting, Hop, Winding, Tackle, Recover }
        Phase phase;
        float elapsed, distance, travelled;
        Vector3 direction;
        NavMeshAgent agent;
        EnemyHealth health;
        PlayerHealth player;
        JackMechanism toy;
        Transform model;
        CapsuleCollider body;
        NavMeshPath path;
        readonly Vector3[] corners = new Vector3[32];
        readonly HashSet<EnemyHealth> pushed = new HashSet<EnemyHealth>();
        readonly Collider[] contacts = new Collider[32];
        int shootable;
        bool interrupted;

        void Start()
        {
            path = new NavMeshPath();
            agent = GetComponent<NavMeshAgent>();
            body = GetComponent<CapsuleCollider>();
            health = GetComponent<EnemyHealth>();
            player = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerHealth>();
            toy = GetComponentInChildren<JackMechanism>();
            model = toy.transform.parent;
            toy.enabled = false;
            agent.updateRotation = false;
            shootable = LayerMask.GetMask("Shootable");
            SetPhase(Phase.Waiting);
        }

        void SetPhase(Phase next)
        {
            phase = next;
            elapsed = 0;
            travelled = 0;
            if (next == Phase.Waiting || next == Phase.Recover)
            {
                model.localPosition = Vector3.zero;
                toy.Sample(next == Phase.Waiting ? 0 : 5);
            }
        }

        void Update()
        {
            if (Time.deltaTime <= 0) return;
            if (health.isDead || !player || player.isDead)
            {
                model.localPosition = Vector3.zero;
                toy.Sample(0);
                enabled = false;
                return;
            }
            // Tornado temporarily owns the body. Discard any previous launch.
            if (!agent.enabled || !agent.isOnNavMesh)
            {
                interrupted = true;
                return;
            }
            if (interrupted)
            {
                interrupted = false;
                SetPhase(Phase.Recover);
            }
            if (!health.CanAttack) return;
            // Respect the existing ice slow while winding or travelling.
            float pace = health.NavAgent_Speed > 0 ? agent.speed / health.NavAgent_Speed : 1;
            elapsed += Time.deltaTime * (phase == Phase.Recover ? 1 : pace);
            switch (phase)
            {
                case Phase.Waiting:
                    if (elapsed >= .12f) Aim();
                    break;
                case Phase.Hop:
                    Fly(hopTime, .2f);
                    break;
                case Phase.Winding:
                    toy.Sample(1 + 2 * Mathf.Clamp01(elapsed / windUp));
                    if (elapsed >= windUp)
                    {
                        pushed.Clear();
                        ArenaRun.Attack();
                        SetPhase(Phase.Tackle);
                    }
                    break;
                case Phase.Tackle:
                    toy.Sample(3 + Mathf.Clamp01(elapsed / flight));
                    Fly(flight, arcHeight);
                    break;
                case Phase.Recover:
                    toy.Sample(8 + Mathf.Clamp01(elapsed / recovery));
                    if (elapsed >= recovery) SetPhase(Phase.Waiting);
                    break;
            }
        }

        void Aim()
        {
            elapsed = 0;
            if (!NavMesh.SamplePosition(player.transform.position, out var target, 2, ArenaSurface.Walkable)) return;
            Vector3 delta = Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up);
            bool attack = delta.magnitude <= range && !agent.Raycast(target.position, out _);
            if (!attack)
            {
                if (!agent.CalculatePath(target.position, path) || path.GetCornersNonAlloc(corners) < 2) return;
                delta = Vector3.ProjectOnPlane(corners[1] - transform.position, Vector3.up);
            }
            direction = delta.sqrMagnitude < .0001f ? transform.forward : delta.normalized;
            transform.rotation = Quaternion.LookRotation(direction);
            distance = attack ? delta.magnitude + overshoot : Mathf.Min(hopLength, delta.magnitude);
            SetPhase(attack ? Phase.Winding : Phase.Hop);
        }

        void Fly(float duration, float height)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            model.localPosition = Vector3.up * (4 * height * t * (1 - t));
            bool attack = phase == Phase.Tackle;
            // Limit each contact interval even on a long frame. Never slide around a corner.
            float remaining = distance * t - travelled;
            while (remaining > .0001f)
            {
                float step = Mathf.Min(.2f, remaining);
                Vector3 next = agent.nextPosition + direction * step;
                if (agent.Raycast(next, out _) || (attack && Contact(next)))
                {
                    SetPhase(attack ? Phase.Recover : Phase.Waiting);
                    return;
                }
                agent.Move(direction * step);
                travelled += step;
                remaining -= step;
            }
            if (t >= 1) SetPhase(attack ? Phase.Recover : Phase.Waiting);
        }

        bool Contact(Vector3 point)
        {
            int count = Physics.OverlapSphereNonAlloc(point + Vector3.up * .7f, body.radius,
                contacts, shootable, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var other = contacts[i];
                if (other.gameObject == gameObject) continue;
                if (other.gameObject == player.gameObject)
                {
                    player.TakeDamage(damage, gameObject);
                    return true;
                }
                if (!other.TryGetComponent(out EnemyHealth enemy)) return true;
                if (enemy.isDead || !pushed.Add(enemy)) continue;
                if (other is CapsuleCollider capsule &&
                    capsule.radius * Mathf.Max(other.transform.lossyScale.x, other.transform.lossyScale.z) >= heavyRadius)
                    return true;
                if (other.TryGetComponent(out NavMeshAgent victim) && victim.enabled && victim.isOnNavMesh)
                {
                    Vector3 side = transform.right;
                    if (Vector3.Dot(side, other.transform.position - point) < 0) side = -side;
                    Vector3 offset = side * shove;
                    if (victim.Raycast(victim.nextPosition + offset, out var wall))
                        offset = side * Mathf.Max(0, wall.distance - .05f);
                    victim.Move(offset);
                }
            }
            return false;
        }
    }
}

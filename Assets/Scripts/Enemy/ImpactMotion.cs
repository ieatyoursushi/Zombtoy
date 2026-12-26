using UnityEngine;
using UnityEngine.AI;

// Sweep the intended displacement against walkable edges before moving the agent.
public sealed class ImpactMotion : MonoBehaviour
{
    NavMeshAgent agent;
    EnemyHealth health;
    Vector3 remaining;
    float duration;

    public static void Push(EnemyHealth enemy, Vector3 direction, float metres)
    {
        if (metres <= 0 || enemy.isDead || enemy.ResistImpact ||
            !enemy.TryGetComponent<NavMeshAgent>(out var nav) || !nav.isOnNavMesh ||
            !nav.updatePosition) return;
        Vector3 step = Vector3.ProjectOnPlane(direction, Vector3.up).normalized * metres;
        if (nav.Raycast(enemy.transform.position + step, out var edge))
            step = step.normalized * Mathf.Clamp(edge.distance - .08f, 0, metres);
        if (!enemy.TryGetComponent<ImpactMotion>(out var motion))
            motion = enemy.gameObject.AddComponent<ImpactMotion>();
        motion.agent = nav;
        motion.health = enemy;
        motion.remaining = step;
        motion.duration = .2f;
        motion.enabled = true;
    }

    void Update()
    {
        if (health.isDead || !agent.isOnNavMesh || !agent.updatePosition) { enabled = false; return; }
        float dt = Mathf.Min(Time.deltaTime, duration);
        float t = 1 - dt / duration;
        Vector3 next = remaining * (t * t);
        agent.velocity = Vector3.zero;
        agent.Move(remaining - next);
        remaining = next;
        duration -= dt;
        if (duration <= 0) enabled = false;
    }
}

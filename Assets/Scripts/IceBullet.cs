using System.Collections.Generic;
using UnityEngine;

public class IceBullet : MonoBehaviour, IProjectile
{
    public float speed = 5;
    public int DamagePerShot = 25;
    [Min(1)] public int maxTargets = 3;
    [Range(0,1)] public float retention = .85f;
    public float startSeek = 3.4f, maxSeek = 6, growSeconds = .48f;
    public float turnRate = 640, lifetime = 1.6f;
    public float barrel;
    public bool collided { get; set; }
    public float SeekRadius => Mathf.Lerp(startSeek, maxSeek, age / Mathf.Max(.01f, growSeconds));
    readonly HashSet<EnemyHealth> pierced = new HashSet<EnemyHealth>();
    [Header("Frost")]
    [Range(0, 1)] public float slow = .6f;
    [Min(0)] public float slowSeconds = 1.5f;
    public GameObject comet, flake;
    [Range(0, 1)] public float targetBias = .65f;
    [Range(0, .3f)] public float maxLeadSeconds = .14f;
    EnemyHealth locked;
    float age;

    void Awake()
    {
        if (comet) Instantiate(comet, transform, false);
        if (flake) gameObject.AddComponent<FrostOrbit>().Show(flake, 2, .17f, 0, .54f);
    }

    static int Mask => ArenaAim.Mask;

    void FixedUpdate() => velocity();

    public void velocity()
    {
        if (collided) return;
        float dt = Time.fixedDeltaTime;
        age += dt;
        if (age >= lifetime) { Stop(); return; }
        var origin = transform.position - transform.forward * barrel;
        // Include the muzzle in the first sweep so a wall at the grip still blocks the shot.
        if (barrel == 0) Steer(origin, dt);
        float travel = speed * speed * dt + barrel;
        barrel = 0;
        Vector3 forward = transform.forward;
        var contacts = Physics.SphereCastAll(origin,.102f,forward,travel,Mask,QueryTriggerInteraction.Collide);
        System.Array.Sort(contacts, (a,b)=>a.distance.CompareTo(b.distance));
        foreach (var hit in contacts)
        {
            if (hit.collider.transform.IsChildOf(transform) || !ArenaAim.Solid(hit.collider, out var victim)) continue;
            if (!victim) { Stop(); return; }
            if (!pierced.Add(victim)) continue;
            int damage = Mathf.Max(1, Mathf.RoundToInt(DamagePerShot * Mathf.Pow(retention,pierced.Count-1)));
            victim.TakeDamage(damage,hit.point,this);
            victim.Chill(slow, slowSeconds, flake);
            if (pierced.Count >= maxTargets) { Stop(); return; }
        }
        transform.position = origin + forward * travel;
    }

    void Steer(Vector3 origin,float dt)
    {
        float best = float.PositiveInfinity;
        Vector3 dir = transform.forward;
        EnemyHealth choice = null;
        foreach (var c in Physics.OverlapSphere(origin,SeekRadius,Mask,QueryTriggerInteraction.Collide))
        {
            if (!ArenaAim.Solid(c,out var enemy) || !enemy || pierced.Contains(enemy)) continue;
            // Keep the shot level unless the body is entirely above or below it.
            var bounds = c.bounds;
            Vector3 delta = bounds.center - origin;
            delta.y = Mathf.Clamp(origin.y, bounds.min.y + .09f, bounds.max.y - .09f) - origin.y;
            float dot = Vector3.Dot(delta.normalized, transform.forward);
            float rank = delta.magnitude + 3 * (1 - dot);
            if (enemy == locked) rank *= targetBias;
            if (dot < .25f || rank >= best || ArenaAim.Covered(origin, delta)) continue;
            if (enemy.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent) &&
                agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                float lead = Mathf.Min(maxLeadSeconds, delta.magnitude / Mathf.Max(1, speed * speed));
                var predicted = delta + Vector3.ProjectOnPlane(agent.velocity, Vector3.up) * lead;
                if (predicted != delta && !ArenaAim.Covered(origin, predicted)) delta = predicted;
            }
            best = rank;
            choice = enemy;
            dir = delta.normalized;
        }
        locked = choice;
        transform.forward = Vector3.RotateTowards(transform.forward,dir,turnRate*Mathf.Deg2Rad*dt,0);
    }

    void Stop() { collided=true; Destroy(gameObject); }
}

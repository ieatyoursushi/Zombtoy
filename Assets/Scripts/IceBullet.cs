using System.Collections.Generic;
using UnityEngine;

public class IceBullet : MonoBehaviour, IProjectile
{
    public float speed = 5;
    public int DamagePerShot = 25;
    [Min(1)] public int maxTargets = 3;
    [Range(0,1)] public float retention = .85f;
    public float startSeek = 1.5f, maxSeek = 6, growSeconds = .85f;
    public float turnRate = 440, lifetime = 1.6f;
    public bool collided { get; set; }
    public float SeekRadius => Mathf.Lerp(startSeek, maxSeek, age / Mathf.Max(.01f, growSeconds));
    readonly HashSet<EnemyHealth> pierced = new HashSet<EnemyHealth>();
    float age;
    public float barrel;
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
            if (!victim.isDead) { victim.SlowEffect_Duration(1.5f); victim.SlowEffect(.6f); }
            if (pierced.Count >= maxTargets) { Stop(); return; }
        }
        transform.position = origin + forward * travel;
    }

    void Steer(Vector3 origin,float dt)
    {
        float best = float.PositiveInfinity;
        Vector3 dir = transform.forward;
        foreach (var c in Physics.OverlapSphere(origin,SeekRadius,Mask,QueryTriggerInteraction.Collide))
        {
            if (!ArenaAim.Solid(c,out var enemy) || !enemy || pierced.Contains(enemy)) continue;
            Vector3 delta = c.bounds.center-origin;
            delta.y=0;
            float dot = Vector3.Dot(delta.normalized,transform.forward);
            float rank = delta.magnitude + 2*(1-dot);
            if (dot < .35f || rank >= best || ArenaAim.Covered(origin,delta)) continue;
            best = rank;
            dir = delta.normalized;
        }
        transform.forward = Vector3.RotateTowards(transform.forward,dir,turnRate*Mathf.Deg2Rad*dt,0);
    }

    void Stop() { collided=true; Destroy(gameObject); }
}

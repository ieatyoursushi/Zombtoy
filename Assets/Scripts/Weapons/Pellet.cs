using UnityEngine;

// One independent, swept shot. The weapon can be put away while this is in flight.
public sealed class Pellet : MonoBehaviour, IPlayerDamage
{
    const float Radius = .045f;
    readonly EnemyHealth[] struck = new EnemyHealth[3];
    int hits, mask;
    float remaining;
    WeaponDefinition source;

    public void Launch(WeaponDefinition weapon, Vector3 barrel)
    {
        source = weapon;
        remaining = weapon.pelletRange;
        mask = LayerMask.GetMask("Shootable", "Default");
        // The muzzle can extend through a thin barrier or into an enemy at point blank.
        if (Blocked(transform.position - barrel * .72f, barrel, .72f)) Stop();
    }

    static int ByDistance(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);

    bool Blocked(Vector3 start, Vector3 direction, float distance)
    {
        var contacts = Physics.SphereCastAll(start, Radius, direction, distance, mask, QueryTriggerInteraction.Collide);
        System.Array.Sort(contacts, ByDistance);
        foreach (var contact in contacts)
        {
            var body = contact.collider;
            if (body.GetComponentInParent<PlayerHealth>()) continue;
            var enemy = body.GetComponentInParent<EnemyHealth>();
            // Proximity spheres do not take damage. Jack's capsule is a trigger in mid-leap.
            if (body.isTrigger && !(enemy && body is CapsuleCollider)) continue;
            if (!enemy) return true;
            if (enemy.isDead || System.Array.IndexOf(struck, enemy, 0, hits) >= 0) continue;
            int damage = Mathf.RoundToInt(source.pelletDamage * Mathf.Pow(source.damageRetention, hits));
            struck[hits++] = enemy;
            enemy.TakeDamage(damage, contact.point, this);
            if (hits >= Mathf.Clamp(source.penetration, 1, struck.Length)) return true;
        }
        return false;
    }

    void FixedUpdate()
    {
        float distance = Mathf.Min(remaining, source.pelletSpeed * Time.fixedDeltaTime);
        if (Blocked(transform.position, transform.forward, distance)) { Stop(); return; }
        transform.position += transform.forward * distance;
        remaining -= distance;
        if (remaining <= 0) Stop();
    }

    void Stop()
    {
        enabled = false;
        Destroy(gameObject);
    }
}

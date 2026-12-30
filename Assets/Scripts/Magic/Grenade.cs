using UnityEngine;
using System.Collections.Generic;

public sealed class Grenade : MonoBehaviour, IBlast, IPlayerDamage
{
    SpellDefinition spell;
    SpellBook owner;
    Vector3 origin, destination;
    LineRenderer warning;
    float age;
    bool spent;

    public void Throw(SpellBook caster, SpellDefinition definition, Vector3 aim, float distance)
    {
        owner = caster;
        spell = definition;
        origin = caster.transform.position + Vector3.up;
        destination = origin + aim * Mathf.Clamp(distance, 1, spell.range) - Vector3.up * .75f;
        transform.position = origin;
        var amber = new Color(1, .74f, .14f);
        warning = CombatFx.Ring("Grenade radius", spell.arcMaterial, destination, spell.blastRadius, amber);
        CombatFx.Trail(gameObject, spell.arcMaterial, amber);
    }

    void Update()
    {
        if (spent || Time.deltaTime <= 0) return;
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / Mathf.Max(.1f, spell.duration));
        var next = Vector3.Lerp(origin, destination, t) + Vector3.up * (9 * t * (1 - t));
        // Clear low props. A high wall detonates the shell on the near side.
        var delta = next - transform.position;
        float travel = delta.magnitude;
        bool blocked = false;
        foreach (var hit in Physics.SphereCastAll(transform.position, .16f, delta.normalized, travel,
                     ArenaAim.Mask, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= travel || !ArenaAim.Solid(hit.collider, out var enemy) || enemy) continue;
            travel = hit.distance;
            blocked = true;
        }
        transform.position += delta.normalized * travel;
        transform.Rotate(460 * Time.deltaTime, 0, 0);
        if (blocked || t >= 1) Explode();
    }

    public void Explode()
    {
        if (spent) return;
        spent = true;
        var center = transform.position;
        var victims = new HashSet<EnemyHealth>();
        foreach (var c in Physics.OverlapSphere(center, spell.blastRadius, ArenaAim.Mask, QueryTriggerInteraction.Collide))
        {
            if (!ArenaAim.Solid(c, out var enemy) || !enemy || !victims.Add(enemy)) continue;
            var point = c.ClosestPoint(center);
            if (!ArenaAim.Covered(center, point - center))
                enemy.TakeDamage(spell.damage, point, this);
        }
        if (owner) owner.PlayCue(spell.detonation);
        var burst = Instantiate(spell.explosion, center, Quaternion.identity);
        burst.transform.localScale *= spell.visualScale;
        Destroy(burst, 2);
        ExplosionShake.Emit(.09f);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (warning) Destroy(warning.gameObject);
    }
}

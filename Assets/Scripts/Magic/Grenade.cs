using UnityEngine;
using System.Collections.Generic;

public sealed class Grenade : MonoBehaviour, IBlast, IPlayerDamage
{
    SpellDefinition spell;
    SpellBook owner;
    const float Radius = .16f;
    const float Gravity = 27f;
    const float FloorRetention = .36f;
    const float Rebound = .52f;
    const float Fuse = 1.85f;
    const float Skin = .015f;

    Vector3 velocity;
    float age;
    int worldMask, floorContacts;
    bool spent;

    public void Throw(SpellBook caster, SpellDefinition definition, Vector3 aim, float distance)
    {
        worldMask = ArenaAim.Mask | LayerMask.GetMask("Floor");
        owner = caster;
        spell = definition;
        transform.position = caster.transform.position + Vector3.up;
        float approachTime = Mathf.Max(.1f, spell.duration);
        float riseSpeed = Gravity * approachTime * .5f - .75f / approachTime;
        float firstHopTime = (Gravity * approachTime - riseSpeed) * Rebound * 2f / Gravity;
        // Budget horizontal travel through two damped hops so an unobstructed throw finishes near the click.
        float equivalentTravelTime = approachTime + firstHopTime * FloorRetention *
            (1f + Rebound * FloorRetention);
        velocity = aim * (Mathf.Clamp(distance, 1, spell.range) / equivalentTravelTime) +
            Vector3.up * riseSpeed;
        CombatFx.Trail(gameObject, spell.arcMaterial, new Color(1, .74f, .14f));
    }

    void FixedUpdate()
    {
        if (spent || !spell) return;
        float step = Time.fixedDeltaTime;
        age += step;
        var gravity = Vector3.down * Gravity;
        var delta = (velocity + gravity * (.5f * step)) * step;
        float travel = delta.magnitude;
        Vector3 direction = delta.normalized;
        Vector3 normal = Vector3.zero;
        foreach (var hit in Physics.SphereCastAll(transform.position, Radius, direction, travel,
                     worldMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= travel || Vector3.Dot(direction, hit.normal) >= 0 ||
                !ArenaAim.Solid(hit.collider, out var enemy) || enemy) continue;
            travel = hit.distance;
            normal = hit.normal;
        }

        transform.position += direction * travel + normal * Skin;
        velocity += gravity * step;
        transform.Rotate(460 * step, 0, 0);
        if (normal != Vector3.zero)
        {
            bool ground = normal.y > .55f;
            if (ground) floorContacts++;
            Vector3 tangent = Vector3.ProjectOnPlane(velocity, normal);
            velocity = tangent * (ground ? FloorRetention : .72f) -
                Vector3.Project(velocity, normal) * Rebound;
        }

        if (floorContacts >= 3 || age >= Fuse) Explode();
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
}

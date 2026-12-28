using UnityEngine;

// Trace from the grip so the barrel cannot reach through cover at close range.
public static class ArenaAim
{
    public static readonly int Mask = LayerMask.GetMask("Default", "Shootable");

    public static bool Solid(Collider c, out EnemyHealth enemy)
    {
        enemy = c.GetComponentInParent<EnemyHealth>();
        if (c.isTrigger && !(enemy && c is CapsuleCollider)) return false;
        return !c.GetComponentInParent<PlayerHealth>() && (!enemy || !enemy.isDead);
    }

    public static EnemyHealth Trace(Vector3 origin, Vector3 forward, float range, out Vector3 end, bool pierceWalls = false)
    {
        end = origin + forward * range;
        EnemyHealth target = null;
        foreach (var hit in Physics.RaycastAll(origin, forward, range, Mask, QueryTriggerInteraction.Collide))
        {
            if (hit.distance >= range || !Solid(hit.collider, out var enemy) || (pierceWalls && !enemy)) continue;
            end = hit.point;
            range = hit.distance;
            target = enemy;
        }
        return target;
    }

    public static bool Covered(Vector3 origin, Vector3 offset)
    {
        foreach (var hit in Physics.RaycastAll(origin, offset.normalized, offset.magnitude, Mask,
                     QueryTriggerInteraction.Ignore))
            if (Solid(hit.collider, out var enemy) && !enemy) return true;
        return false;
    }
}

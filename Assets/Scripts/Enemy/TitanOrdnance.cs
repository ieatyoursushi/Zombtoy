using System;
using UnityEngine;

public sealed class TitanOrdnance : MonoBehaviour
{
    EnemyTargetShooting boss;
    PlayerHealth hero;
    Vector3 start, end;
    float age, travelTime, radius;
    int damage;
    Action<Vector3> landed;
    static int CollisionMask => ArenaAim.Mask | LayerMask.GetMask("Floor");

    public void Launch(EnemyTargetShooting owner, PlayerHealth target, Vector3 destination, float duration,
        float splash, int amount, Action<Vector3> impact = null)
    {
        boss = owner;
        hero = target;
        start = transform.position;
        end = destination;
        travelTime = duration;
        radius = splash;
        damage = amount;
        landed = impact;
    }

    void Update()
    {
        if (!boss || !boss.isActiveAndEnabled || !hero || hero.isDead)
        {
            Destroy(gameObject);
            return;
        }
        if (Time.deltaTime <= 0) return;
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / travelTime);
        var next = Vector3.Lerp(start, end, t);
        next += Vector3.up * (8 * t * (1 - t));
        var delta = next - transform.position;
        float length = delta.magnitude;
        float distance = length;
        bool hit = false, direct = false;
        foreach (var contact in Physics.SphereCastAll(transform.position, .29f,
                     delta.normalized, length, CollisionMask, QueryTriggerInteraction.Ignore))
        {
            var collider = contact.collider;
            if (contact.distance > distance || collider.GetComponentInParent<EnemyHealth>()) continue;
            hit = true;
            distance = contact.distance;
            direct = collider.GetComponentInParent<PlayerHealth>() == hero;
        }
        transform.position += delta.normalized * distance;
        transform.Rotate(0, 420 * Time.deltaTime, 180 * Time.deltaTime);
        if (hit || t >= 1)
        {
            Vector3 point = transform.position;
            Vector3 offset = Vector3.ProjectOnPlane(hero.transform.position - point, Vector3.up);
            bool near = offset.sqrMagnitude <= radius * radius &&
                Mathf.Abs(hero.transform.position.y + .6f - point.y) < 1.6f;
            if (direct || (near && !ArenaAim.Covered(point + Vector3.up * .24f, offset)))
                hero.TakeDamage(damage, boss.gameObject);
            SpellTurret.Splash(point + Vector3.up * .24f, radius, damage);
            boss.Impact(point);
            landed?.Invoke(point);
            Destroy(gameObject);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

public sealed class SpellTurret : MonoBehaviour, IPlayerDamage
{
    static readonly List<SpellTurret> Active = new();
    static readonly Color Mint = new(.2f, 1, .78f);
    SpellDefinition spell;
    SpellBook owner;
    Transform head;
    AudioSource speaker;
    LineRenderer healthBar, baseRing;
    int hp;
    float expires, nextShot;
    EnemyHealth target;

    public int Health => hp;
    public void Deploy(SpellBook caster, SpellDefinition definition)
    {
        spell = definition;
        owner = caster;
        head = transform.Find("Swivel");
        hp = spell.turretHealth;
        TauntChance = spell.tauntChance;
        expires = Time.time + spell.duration;
        nextShot = Time.time + .35f;
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.spatialBlend = .7f;
        speaker.maxDistance = 18;
        speaker.outputAudioMixerGroup = caster.GetComponent<AudioSource>()?.outputAudioMixerGroup;
        baseRing = CombatFx.Ring("Sentry base", spell.arcMaterial, transform.position + Vector3.up * .1f, .57f, Mint);
        baseRing.transform.SetParent(transform, true);
        healthBar = new GameObject("Sentry health").AddComponent<LineRenderer>();
        healthBar.transform.SetParent(transform, false);
        healthBar.sharedMaterial = spell.arcMaterial;
        healthBar.startWidth = healthBar.endWidth = .08f;
        healthBar.startColor = healthBar.endColor = Mint;
        Active.Add(this);
        Destroy(gameObject, spell.duration);
    }

    internal static IReadOnlyList<SpellTurret> Targets => Active;
    internal bool Alive => isActiveAndEnabled && hp > 0 && Time.time < expires;
    public float TauntChance
    {
        get => tauntChance;
        set => tauntChance = Mathf.Clamp01(value);
    }
    float tauntChance;
    // A stable roll per pair avoids frame-by-frame rerolls and leaves the spawn RNG alone.
    bool Taunts(EnemyHealth actor)
    {
        uint seed = unchecked((uint)actor.GetInstanceID() * 2654435761u + (uint)GetInstanceID());
        seed ^= seed >> 16;
        seed = unchecked(seed * 2246822519u);
        return (seed >> 8) < tauntChance * 16777216f;
    }

    internal static void Splash(Vector3 center, float radius, int damage)
    {
        foreach (var turret in Active)
        {
            if (!turret || !turret.Alive) continue;
            var delta = turret.transform.position + Vector3.up * .45f - center;
            if (Mathf.Abs(delta.y) > radius) continue;
            if (delta.x*delta.x + delta.z*delta.z <= radius*radius && !ArenaAim.Covered(center,delta))
                turret.Hit(damage);
        }
    }

    public static SpellTurret CloserTarget(Vector3 enemy, Vector3 player, EnemyHealth actor = null)
    {
        float best = (enemy - player).sqrMagnitude;
        SpellTurret choice = null;
        foreach (var turret in Active)
        {
            if (!turret || !turret.Alive || (actor && !turret.Taunts(actor))) continue;
            var delta = turret.transform.position - enemy;
            float distance = delta.sqrMagnitude;
            if (distance >= best || distance > turret.spell.turretReach * turret.spell.turretReach ||
                ArenaAim.Covered(enemy + Vector3.up * .5f, delta)) continue;
            best = distance;
            choice = turret;
        }
        return choice;
    }

    public void Hit(int damage)
    {
        if (hp <= 0) return;
        hp = Mathf.Max(0, hp - damage);
        if (hp > 0) return;
        if (owner) owner.PlayCue(spell.detonation);
        Destroy(gameObject);
    }

    void Update()
    {
        if (!owner || !owner.isActiveAndEnabled) { Destroy(gameObject); return; }
        Vector3 origin = transform.position + Vector3.up * .68f;
        healthBar.SetPosition(0, origin + Vector3.up * .42f - Vector3.right * .42f);
        healthBar.SetPosition(1, origin + Vector3.up * .42f +
            Vector3.right * (.84f * hp / spell.turretHealth - .42f));
        if (Time.time < nextShot) return;
        nextShot = Time.time + spell.shotInterval;
        target = null;
        float best = spell.turretReach * spell.turretReach;
        Vector3 point = default;
        foreach (var contact in Physics.OverlapSphere(origin, spell.turretReach, ArenaAim.Mask))
        {
            if (!(contact is CapsuleCollider) || !contact.TryGetComponent<EnemyHealth>(out var actor) ||
                actor.isDead) continue;
            var delta = contact.bounds.center - origin;
            if (delta.sqrMagnitude >= best || ArenaAim.Covered(origin, delta)) continue;
            target = actor;
            best = delta.sqrMagnitude;
            point = contact.bounds.center;
        }
        if (!target) return;
        if (head) head.rotation = Quaternion.LookRotation(point - origin);
        if (spell.shotSound) speaker.PlayOneShot(spell.shotSound, .35f);
        var tracer = new GameObject("Turret tracer").AddComponent<LineRenderer>();
        tracer.sharedMaterial = spell.arcMaterial;
        tracer.startWidth = .07f;
        tracer.endWidth = .025f;
        tracer.startColor = tracer.endColor = Mint;
        tracer.SetPosition(0, origin);
        tracer.SetPosition(1, point);
        Destroy(tracer.gameObject, .085f);
        target.TakeDamage(spell.damage, point, this);
    }

    void OnDestroy() => Active.Remove(this);
}

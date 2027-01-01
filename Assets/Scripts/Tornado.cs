using UnityEngine;
using System.Collections.Generic;

public class Tornado : MonoBehaviour, IPlayerDamage
{
    public bool pullEnemies = true;
    public GameObject coll;
    public float lifespan, speed = 4f;
    public int damageDrain;
    public float pullStrength = 15f;

    readonly HashSet<GameObject> carried = new();
    readonly HashSet<EnemyHealth> hit = new();
    static readonly List<Tornado> vortices = new();
    void OnEnable() => vortices.Add(this);
    void OnDisable() => vortices.Remove(this);

    // Test the swept segment before damage, including fast shots and trigger-only prefabs.
    internal static Tornado Intercept(Vector3 from, Vector3 step)
    {
        foreach (var vortex in vortices)
        {
            var center = vortex.transform.position + Vector3.up * 1.5f;
            float t = Mathf.Clamp01(Vector3.Dot(center-from, step) / Mathf.Max(.00001f, step.sqrMagnitude));
            if ((from + step*t - center).sqrMagnitude <= 16) return vortex;
        }
        return null;
    }
    internal void Consume(Transform shot)
    {
        shot.SetParent(transform, true);
        Destroy(shot.gameObject, .33f);
        StartCoroutine(Swallow(shot));
    }

    System.Collections.IEnumerator Swallow(Transform shot)
    {
        var start = shot.localPosition;
        var scale = shot.localScale;
        for (float age = 0; shot && age < .32f; age += Time.deltaTime)
        {
            float t = age / .32f;
            shot.localPosition = Quaternion.Euler(0,420*t,0) * start * (1-t) + Vector3.up * (3*t);
            shot.localScale = scale * (1-t);
            yield return null;
        }
    }

    SpellBook caster;
    SpellDefinition spell;
    float returned;
    const float Tick = .2f;

    public void Bind(SpellBook owner, SpellDefinition definition)
    {
        caster = owner;
        spell = definition;
    }

    void Start()
    {
        InvokeRepeating(nameof(Twist), .1f, Tick);
        Destroy(gameObject, lifespan);
        GetComponent<AudioSource>().Play();
    }

    void Update()
    {
        transform.Translate(Vector3.forward * (speed * Time.deltaTime));
    }

    void OnTriggerEnter(Collider col)
    {
        if (!pullEnemies || !(col is CapsuleCollider) || !col.TryGetComponent<EnemyHealth>(out var health)
            || health.isDead || health.sizeClass != EnemyHealth.Weight.Normal || !carried.Add(col.gameObject)) return;
        if (!col.TryGetComponent<TornadoPull>(out var pull)) pull = col.gameObject.AddComponent<TornadoPull>();
        pull.Enter();
    }

    void OnTriggerExit(Collider col)
    {
        if (col is CapsuleCollider && carried.Remove(col.gameObject) &&
            col.TryGetComponent<TornadoPull>(out var pull)) pull.Exit();
    }

    void Twist()
    {
        hit.Clear();
        var center = transform.position;
        foreach (var col in Physics.OverlapSphere(center, 10, LayerMask.GetMask("Shootable"), QueryTriggerInteraction.Collide))
        {
            if (!(col is CapsuleCollider) || !col.TryGetComponent<EnemyHealth>(out var enemy) ||
                enemy.isDead || !hit.Add(enemy)) continue;
            // One payment per body per damaging core tick. The wide fringe never refunds.
            bool core = (col.ClosestPoint(center) - center).sqrMagnitude <= 16;
            int before = enemy.currentHealth;
            enemy.TakeDamage(2 + (core ? damageDrain : 0), col.ClosestPoint(center), this);
            if (enemy.sizeClass != EnemyHealth.Weight.Normal && !enemy.isDead)
                enemy.SlowEffect(1 - (spell ? spell.giantSlow : .3f), spell ? spell.giantSlowSeconds : 8);
            if (!core || enemy.currentHealth == before) continue;
            if (caster && caster.isActiveAndEnabled && returned < spell.manaCap)
            {
                float payment = Mathf.Min(spell.manaPerHit, spell.manaCap - returned);
                caster.Restore(payment);
                returned += payment;
            }
            if (enemy.sizeClass == EnemyHealth.Weight.Normal) enemy.SlowEffect(.2f, .3f);
        }
        foreach (var enemy in carried)
            if (enemy && enemy.TryGetComponent<Rigidbody>(out var body) && !body.isKinematic)
                body.AddForce((center - enemy.transform.position).normalized * pullStrength, ForceMode.Acceleration);
    }

    void OnDestroy()
    {
        foreach (var enemy in carried)
            if (enemy && enemy.TryGetComponent<TornadoPull>(out var pull)) pull.Exit();
    }
}

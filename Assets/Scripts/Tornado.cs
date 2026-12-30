using UnityEngine;
using UnityEngine.AI;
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
    readonly Dictionary<EnemyProjectile, float> deflected = new();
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
        foreach (var shot in deflected.Keys)
        {
            if (!shot || shot.hit) continue;
            Vector3 toward = Vector3.ProjectOnPlane(transform.position - shot.transform.position, Vector3.up);
            if (toward.sqrMagnitude > .001f) shot.transform.rotation = Quaternion.LookRotation(toward);
        }
    }

    void OnTriggerEnter(Collider col)
    {
        if (col.TryGetComponent<EnemyProjectile>(out var shot) && deflected.TryAdd(shot, shot.speed))
            shot.speed = 2.7f;
        if (!pullEnemies || !(col is CapsuleCollider) || !col.TryGetComponent<EnemyHealth>(out var health)
            || health.isDead || health.sizeClass != EnemyHealth.Weight.Normal || !carried.Add(col.gameObject)) return;
        if (!col.TryGetComponent<TornadoPull>(out var pull)) pull = col.gameObject.AddComponent<TornadoPull>();
        pull.Enter();
    }

    void OnTriggerExit(Collider col)
    {
        if (col.TryGetComponent<EnemyProjectile>(out var shot) && deflected.Remove(shot, out float original)
            && !shot.hit) shot.speed = original;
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
            if (!core || enemy.currentHealth == before) continue;
            if (caster && caster.isActiveAndEnabled && returned < spell.manaCap)
            {
                float payment = Mathf.Min(spell.manaPerHit, spell.manaCap - returned);
                caster.Restore(payment);
                returned += payment;
            }
            if (enemy.isDead) continue;
            enemy.SlowEffect(.2f, .3f);
            if (pullEnemies && enemy.sizeClass != EnemyHealth.Weight.Normal) Drag(enemy);
        }
        foreach (var enemy in carried)
            if (enemy && enemy.TryGetComponent<Rigidbody>(out var body) && !body.isKinematic)
                body.AddForce((center - enemy.transform.position).normalized * pullStrength, ForceMode.Acceleration);
    }

    void Drag(EnemyHealth enemy)
    {
        if (!spell || enemy.ImmuneToControl || !enemy.TryGetComponent<NavMeshAgent>(out var nav) || !nav.isOnNavMesh || !nav.updatePosition) return;
        Vector3 toward = Vector3.ProjectOnPlane(transform.position - enemy.transform.position, Vector3.up);
        float strength = enemy.sizeClass == EnemyHealth.Weight.Titan ? spell.titanDrag : spell.giantDrag;
        float step = Tick * strength * Mathf.Clamp01(1 - toward.magnitude / 4);
        if (step <= 0) return;
        var delta = Vector3.ClampMagnitude(toward, step);
        if (!nav.Raycast(enemy.transform.position + delta, out _)) nav.Move(delta);
    }

    void OnDestroy()
    {
        foreach (var enemy in carried)
            if (enemy && enemy.TryGetComponent<TornadoPull>(out var pull)) pull.Exit();
        foreach (var pair in deflected)
            if (pair.Key && !pair.Key.hit) pair.Key.speed = pair.Value;
    }
}

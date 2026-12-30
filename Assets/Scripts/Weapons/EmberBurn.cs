using UnityEngine;

// A fresh hit extends one burn. It never restarts the tick clock or stacks another emitter.
public sealed class EmberBurn : MonoBehaviour, IPlayerDamage
{
    EnemyHealth victim;
    int damage;
    float next, until;
    GameObject embers;

    public void Ignite(EnemyHealth target, int tick, GameObject effect)
    {
        if (target.ImmuneToControl) return;
        victim = target;
        damage = tick;
        until = Time.time + 2.05f;
        if (enabled && embers) return;
        enabled = true;
        next = Time.time + .5f;
        embers = Instantiate(effect, transform.position + Vector3.up * .26f, Quaternion.identity, transform);
        embers.transform.localScale = Vector3.one * .36f;
    }

    void Update()
    {
        if (!victim || victim.isDead || victim.ImmuneToControl) { enabled = false; return; }
        if (Time.time < next) return;
        victim.TakeDamage(damage, transform.position + Vector3.up * .55f, this);
        next += .5f;
        if (next > until || victim.isDead) enabled = false;
    }

    void OnDisable() { if (embers) Destroy(embers); }
}

using System.Collections.Generic;
using UnityEngine;

// A patch only refreshes the flamethrower effect. EmberBurn owns the tick cadence.
public sealed class FireTrail : MonoBehaviour
{
    struct Patch { public GameObject visual; public float until; }
    readonly List<Patch> trail = new List<Patch>();
    readonly Collider[] contacts = new Collider[48];
    SpellDefinition spell;
    float expires, next;
    Vector3 previous;
    PlayerHealth player;
    public void Begin(SpellDefinition definition, float end)
    {
        spell = definition;
        player = GetComponent<PlayerHealth>();
        expires = end;
        enabled = true;
        Drop(transform.position);
    }
    void Drop(Vector3 at)
    {
        previous = at;
        var fire = Instantiate(spell.emberPrefab, at+Vector3.up*.08f,Quaternion.identity);
        fire.transform.localScale = Vector3.one*.42f;
        trail.Add(new Patch { visual=fire, until=Time.time + spell.trailSeconds });
    }
    void Update()
    {
        if (Time.timeScale == 0 || Time.time < next) return;
        next = Time.time + .12f;
        if (!player.isDead && Time.time < expires && Vector3.Distance(transform.position,previous) > .65f)
            Drop(transform.position);
        for (int i=trail.Count-1; i>=0; --i)
        {
            var patch = trail[i];
            if (!patch.visual || Time.time >= patch.until)
            {
                if (patch.visual) Destroy(patch.visual);
                trail.RemoveAt(i);
                continue;
            }
            int count = Physics.OverlapSphereNonAlloc(patch.visual.transform.position+Vector3.up*.3f,
                .67f, contacts, ArenaAim.Mask, QueryTriggerInteraction.Collide);
            for (int j=0;j<count;j++)
            {
                if (!ArenaAim.Solid(contacts[j],out var enemy) || !enemy) continue;
                if (!enemy.TryGetComponent<EmberBurn>(out var burn)) burn=enemy.gameObject.AddComponent<EmberBurn>();
                burn.Ignite(enemy,spell.burnTick,spell.emberPrefab);
            }
        }
        if (trail.Count == 0) enabled=false;
    }
    void OnDestroy() { foreach(var patch in trail) if(patch.visual) Destroy(patch.visual); }
}

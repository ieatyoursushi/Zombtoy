using System.Collections.Generic;
using UnityEngine;

// The caster supplies aim and pays mana. Only successful targeted spells consume it.
public sealed class SpellActions : MonoBehaviour, IPlayerDamage
{
    SpellDefinition shield;
    Animator caster;
    int breathLayer = -1;
    float breathAt;

    void Awake()
    {
        caster = GetComponent<Animator>();
        if (caster && caster.runtimeAnimatorController) breathLayer = caster.GetLayerIndex("Gale");
    }
    GameObject flames;
    Material domeMaterial;
    float expires, nextBurn;
    readonly HashSet<EnemyHealth> visited = new HashSet<EnemyHealth>();
    public bool Protected => shield && Time.time < expires;
    static int SolidMask => LayerMask.GetMask("Shootable", "Default");

    public int AfterShield(int incoming) => Protected ?
        Mathf.CeilToInt(incoming * (1 - shield.reduction)) : incoming;

    public bool Cast(SpellDefinition spell, Vector3 aim, float distance = float.PositiveInfinity, Vector3 location = default)
    {
        switch (spell.effect)
        {
            case SpellEffect.Vortex:
                if (breathLayer >= 0)
                {
                    breathAt = Time.time;
                    caster.Play("Gale.Breath", breathLayer, 0);
                }
                StartCoroutine(Blow(spell, aim));
                return true;
            case SpellEffect.Grenade:
                var shell = Instantiate(spell.prefab, transform.position, Quaternion.LookRotation(aim));
                shell.AddComponent<Grenade>().Throw(GetComponent<SpellBook>(), spell, aim, distance);
                return true;
            case SpellEffect.Turret:
                var sentry = Instantiate(spell.prefab, location, Quaternion.LookRotation(aim));
                sentry.AddComponent<SpellTurret>().Deploy(GetComponent<SpellBook>(), spell);
                return true;
            case SpellEffect.Chain:
                return Lightning(spell, aim);
            case SpellEffect.Shield:
                Ignite(spell);
                return true;
            case SpellEffect.Dash:
                return Dash(spell, aim);
            default:
                return false;
        }
    }

    System.Collections.IEnumerator Blow(SpellDefinition spell, Vector3 aim)
    {
        var wind = CombatFx.Ring("Draw breath", spell.arcMaterial, transform.position, 1, Color.cyan, .055f);
        wind.transform.SetParent(transform, true);
        float start = Time.time;
        var owner = GetComponent<SpellBook>();
        while (Time.time - start < .32f)
        {
            if (!isActiveAndEnabled || !owner.isActiveAndEnabled)
            {
                Destroy(wind.gameObject);
                yield break;
            }
            float t = (Time.time - start) / .32f;
            float blow = Mathf.InverseLerp(.58f, 1, t);
            wind.transform.SetPositionAndRotation(transform.position + Vector3.up * 1.22f +
                aim * (.32f + 1.4f * blow), Quaternion.LookRotation(aim) * Quaternion.Euler(90, 0, 0));
            wind.transform.localScale = Vector3.one * (.08f + Mathf.Abs(t - .58f) * 1.45f);
            yield return null;
        }
        Destroy(wind.gameObject);
        if (!isActiveAndEnabled || !owner.isActiveAndEnabled) yield break;
        var vortex = Instantiate(spell.prefab, transform.position, Quaternion.LookRotation(aim));
        vortex.GetComponent<Tornado>().Bind(owner, spell);
    }

    void Ignite(SpellDefinition spell)
    {
        ClearShield();
        shield = spell;
        expires = Time.time + spell.duration;
        nextBurn = Time.time;
        flames = new GameObject("Fire Shield");
        flames.transform.SetParent(transform, false);
        flames.transform.localPosition = Vector3.up * .66f;
        var effect = Instantiate(spell.prefab, flames.transform, false);
        effect.transform.localPosition = Vector3.zero;
        effect.transform.localRotation = Quaternion.Euler(90, 0, 0);
        effect.transform.localScale = Vector3.one * spell.visualScale;

        if (spell.dome)
        {
            var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shell.name = "Ember dome";
            shell.GetComponent<Collider>().enabled = false;
            shell.transform.SetParent(flames.transform, false);
            shell.transform.localPosition = Vector3.down * .27f;
            shell.transform.localScale = new Vector3(2*spell.range, 3.32f, 2*spell.range);
            domeMaterial = new Material(spell.dome);
            shell.GetComponent<Renderer>().sharedMaterial = domeMaterial;
        }
        if (spell.emberPrefab)
        {
            if (!TryGetComponent<FireTrail>(out var trail)) trail = gameObject.AddComponent<FireTrail>();
            trail.Begin(spell, expires);
        }
        var glow = flames.AddComponent<Light>();
        glow.range = 3.9f;
        glow.color = new Color(1, .38f, .06f);
        glow.intensity = 2;
        // Show the contact radius even against a dark floor and between particle bursts.
        for (int arc = 0; arc < 3; arc++)
        {
            var rim = new GameObject("Flame").AddComponent<LineRenderer>();
            rim.transform.SetParent(flames.transform, false);
            rim.useWorldSpace = false;
            rim.sharedMaterial = spell.arcMaterial;
            rim.startWidth = .026f;
            rim.endWidth = .108f;
            rim.positionCount = 18;
            for (int j = 0; j < rim.positionCount; j++)
            {
                float angle = arc * Mathf.PI * 2 / 3 + j * .11f;
                rim.SetPosition(j, new Vector3(Mathf.Sin(angle) * spell.range,
                    -.15f + .1f * Mathf.Sin(2 * angle), Mathf.Cos(angle) * spell.range));
            }
        }
    }

    void Update()
    {
        if (breathLayer >= 0 && breathAt > 0)
        {
            float t = Time.time - breathAt;
            caster.SetLayerWeight(breathLayer, Mathf.Clamp01(Mathf.Min(t / .06f, (.55f - t) / .14f)));
            if (t >= .55f) breathAt = 0;
        }
        if (!flames || Time.timeScale == 0) return;
        if (!Protected) { ClearShield(); return; }
        flames.transform.Rotate(Vector3.up, 105 * Time.deltaTime);
        if (Time.time < nextBurn) return;
        nextBurn = Time.time + .33f;
        visited.Clear();
        Vector3 center = transform.position + Vector3.up * .7f;
        foreach (var contact in Physics.OverlapSphere(center, shield.range, SolidMask, QueryTriggerInteraction.Collide))
        {
            var enemy = Body(contact);
            if (enemy && visited.Add(enemy))
                enemy.TakeDamage(shield.damage, contact.ClosestPoint(center), this);
        }
    }

    void OnDisable()
    {
        if (caster && breathLayer >= 0) caster.SetLayerWeight(breathLayer, 0);
        breathAt = 0;
        ClearShield();
    }

    void ClearShield()
    {
        if (domeMaterial) Destroy(domeMaterial);
        if (flames) Destroy(flames);
        expires = 0;
    }

    static EnemyHealth Body(Collider c)
    {
        if (c.isTrigger && !(c is CapsuleCollider)) return null;
        var enemy = c.GetComponentInParent<EnemyHealth>();
        return enemy && !enemy.isDead ? enemy : null;
    }

    bool Solid(Collider c) => !c.isTrigger && !c.transform.IsChildOf(transform) &&
        !c.GetComponentInParent<EnemyHealth>() && !c.GetComponentInParent<Rocket>() &&
        !c.GetComponentInParent<IceBullet>();

    bool Occluded(Vector3 origin, Vector3 delta)
    {
        foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, SolidMask,
                     QueryTriggerInteraction.Ignore))
            if (Solid(hit.collider)) return true;
        return false;
    }

    bool Lightning(SpellDefinition spell, Vector3 aim)
    {
        visited.Clear();
        var from = transform.position + Vector3.up * .8f;
        for (int i = 0; i < spell.targets; ++i)
        {
            var radius = i == 0 ? spell.range : spell.jumpRange;
            EnemyHealth closest = null;
            Vector3 end = from;
            float best = float.PositiveInfinity;
            foreach (var contact in Physics.OverlapSphere(from, radius, SolidMask, QueryTriggerInteraction.Collide))
            {
                var enemy = Body(contact);
                if (!enemy || visited.Contains(enemy)) continue;
                var delta = contact.bounds.center - from;
                var flat = Vector3.ProjectOnPlane(delta, Vector3.up);
                float dot = Vector3.Dot(aim, flat.normalized);
                if (i == 0 && dot < .74f && flat.magnitude > 1.1f) continue;
                float score = delta.magnitude + (i == 0 ? (1 - dot) * radius * 2 : 0);
                if (score >= best || Occluded(from, delta)) continue;
                best = score;
                closest = enemy;
                end = contact.bounds.center;
            }
            if (!closest) break;
            visited.Add(closest);
            Arc(spell, from, end);
            closest.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(spell.damage * Mathf.Pow(spell.retention, i))), end, this);
            if (!closest.isDead) ArcStun.Apply(closest, spell, i == 0);
            from = end;
        }
        return visited.Count > 0;
    }

    void Arc(SpellDefinition spell, Vector3 from, Vector3 to)
    {
        var hit = Instantiate(spell.prefab, to, Quaternion.identity);
        hit.transform.localScale *= spell.visualScale;
        Destroy(hit, 1.6f);
        var bolt = new GameObject("Arc").AddComponent<LineRenderer>();
        bolt.sharedMaterial = spell.arcMaterial;
        bolt.startWidth = .085f;
        bolt.endWidth = .032f;
        bolt.positionCount = 9;
        var side = Vector3.Cross(Vector3.up, to - from).normalized;
        for (int i = 0; i <= 8; i++)
        {
            var p = Vector3.Lerp(from, to, i / 8f);
            if (i > 0 && i < 8) p += side * (.18f * Mathf.Sin(i * 7.9f)) + Vector3.up * (.18f * Mathf.Cos(i * 3f));
            bolt.SetPosition(i, p);
        }
        Destroy(bolt.gameObject, .22f);
    }

    bool Dash(SpellDefinition spell, Vector3 aim)
    {
        var capsule = GetComponent<CapsuleCollider>();
        var center = transform.TransformPoint(capsule.center);
        var offset = Vector3.up * (capsule.height * .5f - capsule.radius);
        float travel = spell.range;
        // The planked arena floor is on Shootable and rises slightly above the player origin.
        // Lift the foot of the sweep clear of the boards, retaining the full body radius.
        var foot = center - offset + Vector3.up * .12f;
        foreach (var hit in Physics.CapsuleCastAll(foot, center + offset, capsule.radius,
                     aim, travel, SolidMask, QueryTriggerInteraction.Ignore))
            if (Solid(hit.collider)) travel = Mathf.Min(travel, hit.distance - .06f);
        if (travel < .12f) return false;
        var trail = Instantiate(spell.prefab, transform.position + Vector3.up * .18f,
            Quaternion.Euler(90, 0, 0));
        var streak = new GameObject("Dash trail").AddComponent<LineRenderer>();
        streak.sharedMaterial = spell.arcMaterial;
        streak.startWidth = .025f;
        streak.endWidth = .16f;
        var start = transform.position + Vector3.up * .49f;
        streak.positionCount = 2;
        streak.SetPosition(0, start);
        streak.SetPosition(1, start + aim * travel);
        Destroy(streak.gameObject, .16f);
        trail.transform.localScale *= spell.visualScale;
        Destroy(trail, 1.1f);
        var body = GetComponent<Rigidbody>();
        body.position += aim * travel;
        return true;
    }
}

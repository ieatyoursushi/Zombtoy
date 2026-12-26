using System.Collections.Generic;
using UnityEngine;

// Both attacks sweep a facing arc. Cover blocks each target independently.
[RequireComponent(typeof(AudioSource))]
public sealed class SweepFire : MonoBehaviour, IWeaponFire
{
    public GameObject jetPrefab, burnPrefab;
    public Material slashMaterial;
    public bool IsConfigured => enabled && ((jetPrefab && burnPrefab) || slashMaterial);
    readonly HashSet<EnemyHealth> seen = new HashSet<EnemyHealth>();
    LineRenderer crescent;
    GameObject jet;
    AudioSource sound;
    float until;

    void Awake()
    {
        sound = GetComponent<AudioSource>();
        if (jetPrefab)
        {
            jet = Instantiate(jetPrefab, transform, false);
            jet.transform.localPosition = Vector3.zero;
            jet.transform.localRotation = Quaternion.identity;
            jet.SetActive(false);
            // Keep the imported flame texture and colour curves. Spread the stream over its damage cone.
            var plume = jet.GetComponent<ParticleSystem>();
            var main = plume.main;
            main.startLifetime = .42f;
            var flow = plume.velocityOverLifetime;
            flow.enabled = false;
            var shape = plume.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = .055f;
            var emission = plume.emission;
            emission.rateOverTime = 92;
            return;
        }
        crescent = gameObject.AddComponent<LineRenderer>();
        crescent.sharedMaterial = slashMaterial;
        crescent.positionCount = 33;
        crescent.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(.56f, 1), new Keyframe(1, 0));
        crescent.startColor = Color.cyan;
        crescent.endColor = Color.white;
        crescent.enabled = false;
    }

    public void Fire(WeaponDefinition weapon)
    {
        Vector3 front = transform.forward;
        Vector3 origin = transform.position - front * weapon.muzzleOffset.z;
        if (jet)
        {
            until = Time.time + weapon.shotInterval + .045f;
            if (!jet.activeSelf)
            {
                var plume = jet.GetComponent<ParticleSystem>();
                var main = plume.main;
                main.startSpeed = Mathf.Max(.1f, weapon.reach - weapon.muzzleOffset.z) / main.startLifetime.constant;
                var shape = plume.shape;
                shape.angle = weapon.arc * .5f;
                jet.SetActive(true);
            }
            if (!sound.isPlaying) sound.Play();
        }
        else
        {
            until = Time.time + .21f;
            sound.Play();
            crescent.enabled = true;
            for (int i = 0; i < crescent.positionCount; ++i)
            {
                float t = i / (crescent.positionCount - 1f);
                var dir = Quaternion.AngleAxis((t - .5f) * weapon.arc, Vector3.up) * front;
                crescent.SetPosition(i, origin + dir * (weapon.reach * .84f) + Vector3.up * (.43f - t * .41f));
            }
        }

        seen.Clear();
        float threshold = Mathf.Cos(weapon.arc * .5f * Mathf.Deg2Rad);
        foreach (var body in Physics.OverlapSphere(origin, weapon.reach, ArenaAim.Mask, QueryTriggerInteraction.Collide))
        {
            if (!ArenaAim.Solid(body, out var enemy) || !enemy || !seen.Add(enemy)) continue;
            var towards = body.bounds.center - origin;
            towards.y = 0;
            if (towards.sqrMagnitude > .04f && Vector3.Dot(front, towards.normalized) < threshold) continue;
            if (ArenaAim.Covered(origin, towards)) continue;
            enemy.TakeDamage(weapon.directDamage, body.ClosestPoint(origin), this);
            if (jet && !enemy.isDead)
            {
                if (!enemy.TryGetComponent<EmberBurn>(out var burn)) burn = enemy.gameObject.AddComponent<EmberBurn>();
                burn.Ignite(enemy, weapon.burnDamage, burnPrefab);
            }
        }
    }

    void LateUpdate()
    {
        if (jet && jet.activeSelf && Time.time >= until)
        {
            jet.SetActive(false);
            sound.Stop();
        }
        if (crescent && crescent.enabled)
        {
            crescent.widthMultiplier = .24f * Mathf.Clamp01((until - Time.time) / .17f);
            if (Time.time >= until) crescent.enabled = false;
        }
    }

    void OnDisable()
    {
        if (jet) jet.SetActive(false);
        if (crescent) crescent.enabled = false;
        if (sound) sound.Stop();
    }
}

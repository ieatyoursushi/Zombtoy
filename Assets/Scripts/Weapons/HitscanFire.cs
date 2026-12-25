using UnityEngine;

// The original fixed shotgun pattern stays here until M7.2 replaces it with pellets.
[RequireComponent(typeof(AudioSource), typeof(LineRenderer), typeof(ParticleSystem))]
public sealed class HitscanFire : MonoBehaviour, IWeaponFire
{
    [System.Serializable]
    public struct Trace
    {
        public Vector3 offset;
        public Vector3 direction;
        [Min(0)] public float range;
        [Min(1)] public int damage;
        public LineRenderer line;
    }

    public Trace[] pattern;
    public float flashSeconds;
    ParticleSystem particles;
    AudioSource sound;
    Light flash;
    int mask;
    float hideAt;

    public bool IsConfigured => enabled && pattern != null && pattern.Length > 0 &&
        System.Array.TrueForAll(pattern, ray => ray.line && ray.range > 0 && ray.damage > 0 &&
            ray.direction.sqrMagnitude > 0);

    void Awake()
    {
        mask = LayerMask.GetMask("Shootable");
        particles = GetComponent<ParticleSystem>();
        sound = GetComponent<AudioSource>();
        flash = GetComponent<Light>();
        HideFlash();
    }

    public void Fire()
    {
        sound.Play();
        particles.Stop();
        particles.Play();
        if (flash) flash.enabled = true;
        hideAt = Time.time + flashSeconds;
        foreach (var trace in pattern)
        {
            var origin = transform.TransformPoint(trace.offset);
            var direction = transform.TransformDirection(trace.direction);
            var end = origin + direction * trace.range;
            if (Physics.Raycast(origin, direction, out var hit, trace.range, mask))
            {
                end = hit.point;
                var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
                if (enemy) enemy.TakeDamage(trace.damage, end, this);
            }
            trace.line.SetPosition(0, origin);
            trace.line.SetPosition(1, end);
            trace.line.enabled = true;
        }
    }

    void Update()
    {
        if (hideAt > 0 && Time.time >= hideAt) HideFlash();
    }

    void HideFlash()
    {
        hideAt = 0;
        if (flash) flash.enabled = false;
        foreach (var trace in pattern) trace.line.enabled = false;
    }

    void OnDisable()
    {
        HideFlash();
        if (particles) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}

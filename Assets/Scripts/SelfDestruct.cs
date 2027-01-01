using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SelfDestruct : MonoBehaviour, IBlast
{
    public ParticleSystem explodeParticles;
    public GameObject explosionParticles;
    public EnemyHealth enemyHealth;
    public int BlaseDamage;
    public AudioSource BlastAudio;
    [Min(.05f)] public float ignite = .75f;
    [Min(.1f)] public float activationRadius = 1.8f;
    [Min(.1f)] public float blastRadius = 3;
    [SerializeField] AudioClip fuseSound;
    [SerializeField] Transform key, head;
    NavMeshAgent agent;
    PlayerHealth player;
    AudioSource fuse;
    Material shell;
    Light glow;
    Quaternion rest;
    Vector3 keyPosition, headPosition, shaft;
    float elapsed;
    bool exploded, stopped;
    Transform locked;
    public bool IsArming => elapsed > 0 && !exploded;

    void Start()
    {
        explosionParticles.SetActive(false);
        enemyHealth = GetComponent<EnemyHealth>();
        agent = GetComponent<NavMeshAgent>();
        player = GameObject.FindGameObjectWithTag("Player")?.GetComponent<PlayerHealth>();
        if (!BlastAudio) BlastAudio = GameObject.Find("BlastAudio")?.GetComponent<AudioSource>();
        fuse = gameObject.AddComponent<AudioSource>();
        fuse.outputAudioMixerGroup = GetComponent<AudioSource>()?.outputAudioMixerGroup;
        fuse.clip = fuseSound;
        fuse.spatialBlend = .6f;
        fuse.minDistance = 3;
        if (key)
        {
            rest = key.localRotation;
            keyPosition = key.localPosition;
            shaft = key.childCount > 0 ? key.GetChild(0).localPosition.normalized : Vector3.up;
        }
        if (head) headPosition = head.localPosition;
        var skin = GetComponentInChildren<SkinnedMeshRenderer>();
        if (skin)
        {
            shell = skin.material;
            shell.SetTexture("_EmissionMap", shell.mainTexture);
            shell.EnableKeyword("_EMISSION");
        }
        glow = new GameObject("Fuse glow").AddComponent<Light>();
        glow.transform.SetParent(head ? head : transform, false);
        glow.range = 3;
        glow.color = new Color(1,.28f,.04f);
        glow.enabled = false;
    }

    void FixedUpdate()
    {
        if (exploded) return;
        var turret = enemyHealth.Turret;
        var target = turret ? turret.transform : player ? player.transform : null;
        if (locked != target) ResetFuse();
        if (!player || player.isDead || !target || !enemyHealth.CanAttack ||
            (target.position - transform.position).sqrMagnitude > activationRadius * activationRadius ||
            ArenaAim.Covered(transform.position + Vector3.up * .55f, target.position - transform.position))
        {
            if (IsArming) ResetFuse();
            return;
        }
        if (!IsArming)
        {
            locked = target;
            if (fuseSound)
            {
                fuse.pitch = Mathf.Clamp(fuseSound.length / Mathf.Max(.05f, ignite), .25f, 3);
                fuse.Play();
            }
        }
        if (agent && agent.isActiveAndEnabled && agent.isOnNavMesh && !agent.isStopped)
        {
            stopped = true;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
        elapsed += Time.fixedDeltaTime;
        if (elapsed >= ignite) Explode();
    }

    void LateUpdate()
    {
        if (!IsArming) return;
        float t = Mathf.Clamp01(elapsed / ignite);
        float pulse = (.65f + .35f * Mathf.Sin(28*t*t)) * t;
        if (key)
        {
            key.localRotation = rest * Quaternion.AngleAxis(720*t*t, shaft);
            key.localPosition = keyPosition + rest * shaft * (.14f*t);
        }
        if (head) head.localPosition = headPosition - Vector3.up * (.18f*t);
        if (shell) shell.SetColor("_EmissionColor", new Color(1,.23f,.03f) * (1.3f*pulse));
        glow.enabled = true;
        glow.intensity = pulse * 4;
    }

    internal void ResetFuse()
    {
        elapsed = 0;
        locked = null;
        if (stopped && agent && agent.isActiveAndEnabled && agent.isOnNavMesh) agent.isStopped = false;
        stopped = false;
        if (fuse) fuse.Stop();
        if (key) { key.localRotation = rest; key.localPosition = keyPosition; }
        if (head) head.localPosition = headPosition;
        if (shell) shell.SetColor("_EmissionColor", Color.black);
        if (glow) glow.enabled = false;
    }

    void OnDisable() { if (IsArming) ResetFuse(); }
    void OnDestroy() { if (shell) Destroy(shell); }

    public void Explode()
    {
        if (!IsArming || elapsed < ignite || !enemyHealth.CanAttack) return;
        exploded = true;
        ResetFuse();
        Zombtoy.Arena.ArenaRun.Attack();
        ExplosionShake.Emit(.12f);
        var center = transform.position + Vector3.up * .45f;
        explosionParticles.SetActive(true);
        explodeParticles.Play();
        if (BlastAudio) BlastAudio.Play();
        var offset = player.transform.position - transform.position;
        if (offset.sqrMagnitude <= blastRadius*blastRadius && !ArenaAim.Covered(center, offset))
            player.TakeDamage(BlaseDamage, gameObject);
        SpellTurret.Splash(center, blastRadius, BlaseDamage);
        var victims = new HashSet<EnemyHealth>();
        foreach (var col in Physics.OverlapSphere(center, blastRadius))
        {
            var other = col.GetComponentInParent<EnemyHealth>();
            if (other && other != enemyHealth && victims.Add(other) &&
                (col.ClosestPoint(center)-center).sqrMagnitude <= blastRadius*blastRadius)
                other.TakeDamage(BlaseDamage / 6, other.transform.position, this);
        }
        enemyHealth.TakeDamage(enemyHealth.currentHealth, transform.position, this);
    }
}

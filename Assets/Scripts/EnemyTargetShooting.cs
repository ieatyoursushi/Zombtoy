using System.Collections;
using UnityEngine;

// Both Titans use the same range trigger and crosshair. Only the wind-up tracks the player.
public class EnemyTargetShooting : MonoBehaviour
{
    public GameObject Projectile;
    public Transform shootPoint;
    [Min(.1f)] public float cooldown = 2;
    public range Range;
    public GameObject Player;
    public GameObject groundTarget;
    public bool rocketBattery;
    public Material warning;
    public AudioClip windUp, release;
    [Min(.45f)] public float lockTime = 1;
    [Min(.4f)] public float flight = .8f;
    [Min(1)] public int pulseDamage = 45;
    [Range(0, 1)] public float overdrive = .5f;

    EnemyHealth health;
    PlayerHealth target;
    AudioSource speaker;
    GameObject effects;
    int volley;
    MaterialPropertyBlock sight;
    Renderer reticle;
    bool Alive => target && !target.isDead && !health.isDead;
    bool CanAim => Alive && Range.inRange && health.CanAttack;
    bool Charged => health.currentHealth <= health.startingHealth * overdrive;
    static readonly Color Amber = new(1, .51f, .1f);
    static readonly Color Pink = new(1, .18f, .53f);
    static readonly Color Mint = new(.2f, 1, .92f);
    const float Radius = 2.35f;

    void OnEnable()
    {
        if (speaker) StartCoroutine(Cycle());
    }

    void Start()
    {
        health = GetComponent<EnemyHealth>();
        if (!Player) Player = GameObject.FindWithTag("Player");
        if (Player) target = Player.GetComponent<PlayerHealth>();
        if (!target || !groundTarget || !groundTarget.transform.IsChildOf(transform) ||
            groundTarget == gameObject || groundTarget.GetComponent<Collider>() || !warning || !Range || !Projectile)
        {
            Debug.LogError("Titan needs a player, a dedicated noncolliding sight and attack references.", this);
            enabled = false;
            return;
        }
        groundTarget.SetActive(false);
        sight = new MaterialPropertyBlock();
        reticle = groundTarget.GetComponent<Renderer>();
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.outputAudioMixerGroup = GetComponent<AudioSource>().outputAudioMixerGroup;
        StartCoroutine(Cycle());
    }

    IEnumerator Cycle()
    {
        while (Alive)
        {
            while (Alive && !CanAim) yield return null;
            if (!Alive) break;
            effects = new GameObject("Titan warnings");
            if (windUp) speaker.PlayOneShot(windUp, .55f);
            bool alternate = volley % 2 == 1;
            if (!rocketBattery && alternate) yield return Wave();
            else yield return MarkedShot(alternate);
            Clear();
            yield return new WaitForSeconds(Charged ? cooldown * .72f : cooldown);
        }
    }

    LineRenderer Ring(Vector3 position, float radius, Color color)
    {
        var ring = CombatFx.Ring("Titan ring", warning, position, radius, color, .11f);
        ring.transform.SetParent(effects.transform, true);
        return ring;
    }

    void Fire()
    {
        volley++;
        Zombtoy.Arena.ArenaRun.Attack();
        if (release) speaker.PlayOneShot(release, .43f);
    }

    IEnumerator MarkedShot(bool flank)
    {
        // The battery alternates a single rocket with a pair straddling a safe lane.
        bool pair = rocketBattery && flank;
        float size = rocketBattery ? 3 : Radius;
        var first = Ring(Vector3.zero, size, rocketBattery ? Amber : Pink);
        var second = pair ? Ring(Vector3.zero, size, Amber) : null;
        groundTarget.SetActive(true);
        Renderer partner = pair ? Instantiate(reticle, effects.transform, true) : null;
        sight.SetColor("_Color", rocketBattery ? Amber : Pink);
        Vector3 mark = default;
        for (float t = 0; t < lockTime; t += Time.deltaTime)
        {
            if (!CanAim) yield break;
            mark = target.transform.position + Vector3.up * .12f;
            var offset = pair ? Vector3.Cross(Vector3.up, mark - transform.position).normalized * 4.3f : Vector3.zero;
            first.transform.position = mark + offset;
            if (second) second.transform.position = mark - offset;
            groundTarget.transform.position = first.transform.position;
            sight.SetFloat("_Lock", t / lockTime);
            reticle.SetPropertyBlock(sight);
            if (partner)
            {
                partner.transform.position = second.transform.position;
                partner.SetPropertyBlock(sight);
            }
            yield return null;
        }
        groundTarget.SetActive(false);
        if (partner) partner.enabled = false;
        if (!CanAim) yield break;
        Fire();
        if (rocketBattery)
        {
            RocketAt(first.transform.position);
            if (second) RocketAt(second.transform.position);
            yield return new WaitForSeconds(1.18f);
            yield break;
        }

        var ball = Instantiate(Projectile, shootPoint.position, Quaternion.identity, effects.transform);
        CombatFx.Trail(ball, warning, Pink);
        var origin = ball.transform.position;
        float elapsed = 0;
        while (elapsed < flight && Alive)
        {
            float t = elapsed / flight;
            ball.transform.position = Vector3.Lerp(origin, mark, t) + Vector3.up * (7 * t * (1 - t));
            ball.transform.Rotate(0, 480 * Time.deltaTime, 0);
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (!Alive) yield break;
        ball.transform.position = mark;
        Hurt(mark, 0, Radius);
        if (release) speaker.PlayOneShot(release, .52f);
        if (!Charged) { yield return new WaitForSeconds(.12f); yield break; }

        // Charged echo inverts the danger. Retreat beyond the second ring or cut back inside.
        first.startColor = first.endColor = Mint;
        Ring(mark, 5.6f, Pink);
        var sweep = Ring(mark, Radius, Pink);
        for (float t = 0; t < 1; t += Time.deltaTime)
        {
            if (!Alive) yield break;
            sweep.transform.localScale = Vector3.one * Mathf.Lerp(5.6f, Radius, t);
            yield return null;
        }
        if (!Alive) yield break;
        Hurt(mark, Radius, 5.6f);
        if (release) speaker.PlayOneShot(release, .4f);
    }

    void RocketAt(Vector3 point)
    {
        var direction = point - shootPoint.position;
        Instantiate(Projectile, shootPoint.position, Quaternion.LookRotation(direction));
    }

    IEnumerator Wave()
    {
        // Leave a stationary opening facing the player's position at the start of the tell.
        Vector3 center = transform.position + Vector3.up * .14f;
        Vector3 axis = Vector3.ProjectOnPlane(target.transform.position - center, Vector3.up).normalized;
        if (axis == Vector3.zero) axis = transform.forward;
        float gap = Charged ? 22 : 34;
        var wave = Ring(center, 2.7f, Pink);
        wave.loop = false;
        for (int i = 0; i < wave.positionCount; i++)
            wave.SetPosition(i, Quaternion.AngleAxis(Mathf.Lerp(gap, 360 - gap,
                i / (wave.positionCount - 1f)), Vector3.up) * axis);
        for (float t = 0; t < lockTime; t += Time.deltaTime)
        {
            if (!CanAim) yield break;
            wave.startWidth = wave.endWidth = .08f + .18f * t / lockTime;
            yield return null;
        }
        if (!CanAim) yield break;
        if (!CanAim) yield break;
        Fire();
        bool hit = false;
        float radius = 2.7f;
        while (Alive && radius < 15)
        {
            float previous = radius;
            radius += (Charged ? 9 : 7) * Time.deltaTime;
            wave.transform.localScale = Vector3.one * radius;
            Vector3 delta = Vector3.ProjectOnPlane(target.transform.position - center, Vector3.up);
            if (!hit && delta.magnitude >= previous - .32f && delta.magnitude <= radius + .32f &&
                Vector3.Angle(axis, delta) > gap) hit = Hurt(center, 0, radius + .32f);
            yield return null;
        }
    }

    bool Hurt(Vector3 center, float inner, float outer)
    {
        var delta = Vector3.ProjectOnPlane(target.transform.position - center, Vector3.up);
        if (delta.magnitude < inner || delta.magnitude > outer ||
            ArenaAim.Covered(center + Vector3.up * .58f, delta)) return false;
        target.TakeDamage(pulseDamage, gameObject);
        return true;
    }

    void Clear()
    {
        if (effects) Destroy(effects);
        if (groundTarget && groundTarget != gameObject && groundTarget.transform.IsChildOf(transform))
            groundTarget.SetActive(false);
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (speaker) speaker.Stop();
        Clear();
    }
}

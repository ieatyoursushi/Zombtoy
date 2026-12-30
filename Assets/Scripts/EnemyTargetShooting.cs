using System.Collections;
using UnityEngine;

// Each attack follows a visible warning. A committed projectile keeps its original aim.
public class EnemyTargetShooting : MonoBehaviour
{
    public GameObject Projectile;
    public Transform shootPoint;
    [Min(.1f)] public float cooldown = 2;
    public range Range;
    public GameObject Player;
    public GameObject groundTarget;
    [Header("Arsenal")]
    public bool rocketBattery;
    public GameObject rocket, smallRocket, duck, detonation;
    public AudioClip launch, blast, beamCue, shieldCue;
    [Min(1)] public int barrageEvery = 2;
    [Range(0, 12)] public int barrageCount = 6;
    [Range(15, 170)] public float barrageAngle = 110;
    [Range(0, .5f)] public float fullArsenalAt = .25f;
    [SerializeField, Range(0, .8f)] float shieldReduction = .25f;
    [SerializeField] bool shieldStatusImmunity = true;
    public Transform forehead, leftEar, rightEar, leftEye, rightEye;
    public Shader shieldShader;

    public bool Fortified => !rocketBattery && rocket && Charged;
    public bool ResistsControl => Fortified && shieldStatusImmunity;
    public float DamageFactor => Fortified ? 1 - shieldReduction : 1;
    int centeredRockets;
    internal bool Braced { get; private set; }
    GameObject shield;
    Material shieldMaterial;
    static readonly Color Cyan = new(.18f, .92f, 1);
    static readonly Color Violet = new(.65f, .42f, 1);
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

    void Awake() => health = GetComponent<EnemyHealth>();

    void Start()
    {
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
            if (rocketBattery)
            {
                yield return MarkedShot(true, volley % 2 == 1);
            }
            else
            {
                bool full = Fortified && health.currentHealth <= health.startingHealth * fullArsenalAt;
                int attack = volley % (full ? 7 : Fortified ? 5 : 4);
                switch (attack)
                {
                    case 0: yield return MarkedShot(true, false); break;
                    case 1: yield return MarkedShot(false, false); break;
                    case 2: yield return Wave(); break;
                    case 3: yield return MarkedShot(true, true); break;
                    case 4: yield return Beam(forehead, null, Cyan, false); break;
                    case 5: yield return Beam(leftEye, rightEye, Violet, false); break;
                    case 6: yield return Beam(leftEar, rightEar, Cyan, true); break;
                }
            }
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

    IEnumerator MarkedShot(bool rockets, bool pair)
    {
        // Flanking rockets leave a corridor between two separate crosshairs.
        float size = rockets ? 3 : Radius;
        var first = Ring(Vector3.zero, size, rockets ? Amber : Cyan);
        var second = pair ? Ring(Vector3.zero, size, Amber) : null;
        var bomb = !rockets && duck ? Instantiate(duck, effects.transform) : null;
        groundTarget.SetActive(true);
        Renderer partner = pair ? Instantiate(reticle, effects.transform, true) : null;
        sight.SetColor("_Color", rockets ? Amber : Cyan);
        Vector3 mark = default;
        for (float t = 0; t < lockTime; t += Time.deltaTime)
        {
            if (!CanAim) yield break;
            mark = target.transform.position + Vector3.up * .12f;
            if (bomb)
            {
                float raise = Mathf.SmoothStep(0, 1, t / lockTime);
                Vector3 hand = Vector3.Lerp(new Vector3(.47f, .66f, .33f),
                    new Vector3(.43f, 1.17f, .56f), raise);
                bomb.transform.SetPositionAndRotation(transform.TransformPoint(hand), transform.rotation);
            }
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
        if (rockets)
        {
            RocketAt(first.transform.position);
            if (second) RocketAt(second.transform.position);
            if (!rocketBattery && !pair && smallRocket && barrageCount > 0 && ++centeredRockets % barrageEvery == 0)
                yield return Barrage(mark);
            else yield return new WaitForSeconds(1.18f);
            yield break;
        }

        if (bomb)
        {
            CombatFx.Trail(bomb, warning, Cyan);
            var shot = bomb.AddComponent<TitanOrdnance>();
            shot.Launch(this, target, mark, flight, true, Radius, pulseDamage, point => mark = point);
            yield return new WaitWhile(() => shot && Alive);
            if (!Alive || !Fortified) yield break;
            mark.y = target.transform.position.y + .12f;
            yield return Echo(mark, first);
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

        yield return Echo(mark, first);
    }

    IEnumerator Echo(Vector3 mark, LineRenderer first)
    {
        // The outer ring is dangerous. Cut back inside it or keep retreating.
        first.startColor = first.endColor = Mint;
        first.transform.position = mark;
        Ring(mark, 5.6f, Violet);
        var sweep = Ring(mark, Radius, Violet);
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
        var projectile = Instantiate(rocket ? rocket : Projectile, shootPoint.position, Quaternion.LookRotation(direction));
        if (launch) speaker.PlayOneShot(launch, .6f);
        if (blast && projectile.TryGetComponent<EnemyProjectile>(out var legacy)) legacy.impactCue = blast;
    }

    IEnumerator Wave()
    {
        // Leave a stationary opening facing the player's position at the start of the tell.
        Vector3 center = transform.position + Vector3.up * .14f;
        Vector3 axis = Vector3.ProjectOnPlane(target.transform.position - center, Vector3.up).normalized;
        if (axis == Vector3.zero) axis = transform.forward;
        float gap = Charged ? 22 : 34;
        var wave = Ring(center, 2.7f, Cyan);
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

    IEnumerator Barrage(Vector3 mark)
    {
        // Even counts leave a lane through the centre. The entire fan locks together.
        Vector3 center = transform.position + Vector3.up * .14f;
        Vector3 forward = Vector3.ProjectOnPlane(mark - center, Vector3.up).normalized;
        if (forward == Vector3.zero) forward = transform.forward;
        var lane = new Vector3[barrageCount];
        for (int i = 0; i < lane.Length; i++)
        {
            float angle = lane.Length == 1 ? 0 : Mathf.Lerp(-barrageAngle / 2, barrageAngle / 2, i / (lane.Length - 1f));
            lane[i] = Quaternion.AngleAxis(angle, Vector3.up) * forward;
            Line("Rocket lane", center + lane[i] * 1.5f, center + lane[i] * 17,
                new Color(Amber.r, Amber.g, Amber.b, .64f), .38f);
        }
        yield return new WaitForSeconds(.65f);
        if (!Alive) yield break;
        if (launch) speaker.PlayOneShot(launch, .72f);
        for (int i = 0; i < lane.Length; i++)
        {
            Vector3 origin = center + Vector3.up * .60f + lane[i] * 1.45f;
            var round = Instantiate(smallRocket, origin, Quaternion.LookRotation(lane[i]), effects.transform);
            CombatFx.Trail(round, warning, Amber);
            round.AddComponent<TitanOrdnance>().Launch(this, target, origin + lane[i] * 16, .98f, false, .7f, 22);
        }
        yield return new WaitForSeconds(1.02f);
    }

    LineRenderer Line(string label, Vector3 start, Vector3 end, Color tint, float width)
    {
        var line = new GameObject(label).AddComponent<LineRenderer>();
        line.transform.SetParent(effects.transform, false);
        line.sharedMaterial = warning;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = tint;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        return line;
    }

    IEnumerator Beam(Transform left, Transform right, Color tint, bool lightning)
    {
        if (!left) { volley++; yield break; }
        var body = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up).normalized;
        if (body == Vector3.zero) body = transform.forward;
        Braced = true;
        if (TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent) && agent.isOnNavMesh)
            agent.ResetPath();
        transform.rotation = Quaternion.LookRotation(body);
        var center = transform.position + Vector3.up * .14f;
        Vector3 a = right ? Quaternion.AngleAxis(-16, Vector3.up) * body : body;
        Vector3 b = Quaternion.AngleAxis(16, Vector3.up) * body;
        const float length = 15;
        var tell = new Color(tint.r, tint.g, tint.b, .47f);
        var first = Line("Beam lane", center, center + a * length, tell, 1.25f);
        var second = right ? Line("Beam lane", center, center + b * length, tell, 1.25f) : null;
        yield return new WaitForSeconds(lockTime + .2f);
        if (!CanAim) yield break;
        Fire();
        if (beamCue) speaker.PlayOneShot(beamCue, .72f);
        first.startColor = first.endColor = tint;
        first.startWidth = first.endWidth = .74f;
        first.SetPosition(0, left.position);
        if (second)
        {
            second.startColor = second.endColor = tint;
            second.startWidth = second.endWidth = .74f;
            second.SetPosition(0, right.position);
        }
        bool hit = false;
        for (float t = 0; t < (lightning ? .55f : .3f) && Alive; t += Time.deltaTime)
        {
            var delta = Vector3.ProjectOnPlane(target.transform.position - center, Vector3.up);
            if (!hit && (InLane(delta, a, length) || (right && InLane(delta, b, length))) &&
                !ArenaAim.Covered(center + Vector3.up * .7f, delta))
            {
                target.TakeDamage(lightning ? 48 : 55, gameObject);
                hit = true;
            }
            if (lightning)
            {
                Jagged(first, left.position, center + a * length, t);
                if (second) Jagged(second, right.position, center + b * length, t);
            }
            yield return null;
        }
    }

    static bool InLane(Vector3 delta, Vector3 along, float length)
    {
        float distance = Vector3.Dot(delta, along);
        return distance > 1.5f && distance < length &&
            (delta - along * distance).sqrMagnitude < .68f * .68f;
    }

    static void Jagged(LineRenderer line, Vector3 from, Vector3 to, float time)
    {
        line.positionCount = 13;
        line.startWidth = .29f;
        line.endWidth = .12f;
        for (int i = 0; i < line.positionCount; i++)
        {
            float t = i / 12f;
            line.SetPosition(i, Vector3.Lerp(from, to, t) + Vector3.up *
                (Mathf.Sin(i * 5.7f + time * 40) * Mathf.Sin(Mathf.PI * t) * .47f));
        }
    }

    void Update()
    {
        if (!speaker || !Alive || !Fortified || !shieldShader)
        {
            if (shield) Destroy(shield);
            return;
        }
        if (shield) return;
        if (shieldCue) speaker.PlayOneShot(shieldCue, .75f);
        shield = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shield.name = "Titan shield";
        shield.GetComponent<Collider>().enabled = false;
        shield.transform.SetParent(transform, false);
        shield.transform.localPosition = Vector3.up * .74f;
        shield.transform.localScale = new Vector3(1.45f, 1.72f, 1.25f);
        if (!shieldMaterial) shieldMaterial = new Material(shieldShader);
        shield.GetComponent<Renderer>().sharedMaterial = shieldMaterial;
    }

    internal void Impact(Vector3 position)
    {
        if (detonation)
        {
            var fx = Instantiate(detonation, position, Quaternion.identity);
            Destroy(fx, 2);
        }
        if (blast) AudioSource.PlayClipAtPoint(blast, position, .63f);
        ExplosionShake.Emit(.07f);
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
        Braced = false;
        if (effects) Destroy(effects);
        if (groundTarget && groundTarget != gameObject && groundTarget.transform.IsChildOf(transform))
            groundTarget.SetActive(false);
    }

    void OnDestroy() { if (shieldMaterial) Destroy(shieldMaterial); }

    void OnDisable()
    {
        StopAllCoroutines();
        if (shield) Destroy(shield);
        if (speaker) speaker.Stop();
        Clear();
    }
}

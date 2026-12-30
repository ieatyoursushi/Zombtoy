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
    [Header("Diving rockets and energy strikes")]
    [Min(.6f)] public float barrageFlight = .88f;
    [Min(2)] public float barrageLift = 4.8f;
    [Range(.65f, 1.6f)] public float blastRadius = 1.12f;
    [Min(.45f)] public float beamWarning = .68f;
    public Shader beamShader;
    public AudioClip incoming, charge, discharge;
    internal Material BeamMaterial { get; private set; }
    internal Material FlareMaterial { get; private set; }
    SkinnedMeshRenderer skin;
    Mesh coat;
    readonly System.Collections.Generic.List<Vector3> pose = new();
    Transform[] sockets;
    int[] anchors;
    int centeredRockets, fortifiedBarrages;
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
        if (beamShader)
        {
            BeamMaterial = new Material(beamShader);
            FlareMaterial = new Material(beamShader);
            FlareMaterial.SetFloat("_Flare", 1);
        }
        skin = GetComponentInChildren<SkinnedMeshRenderer>();
        groundTarget.SetActive(false);
        if (skin && !rocketBattery)
        {
            sockets = new[] { forehead, leftEye, rightEye, leftEar, rightEar };
            // Nearest surface points in the Zombunny model's rest pose.
            // Resolve once so mesh import vertex reordering won't move a mount.
            var bind = new[] { new Vector3(0,1.16f,.12f), new Vector3(-.27f,.98f,.27f),
                new Vector3(.27f,.98f,.27f), new Vector3(-.6f,1.48f,0), new Vector3(.6f,1.48f,0) };
            if (skin.sharedMesh.isReadable)
            {
                anchors = new int[bind.Length];
                var points = skin.sharedMesh.vertices;
                for (int i=0; i<bind.Length; i++)
                    for (int j=1; j<points.Length; j++)
                        if ((points[j]-bind[i]).sqrMagnitude < (points[anchors[i]]-bind[i]).sqrMagnitude)
                            anchors[i] = j;
            }
        }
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
            var primary = RocketAt(first.transform.position);
            if (second) RocketAt(second.transform.position);
            if (!rocketBattery && !pair && smallRocket && barrageCount > 0 && ++centeredRockets % barrageEvery == 0)
                yield return Barrage(first, primary);
            else yield return new WaitForSeconds(1.18f);
            yield break;
        }

        if (bomb)
        {
            CombatFx.Trail(bomb, warning, Cyan);
            var shot = bomb.AddComponent<TitanOrdnance>();
            shot.Launch(this, target, mark, flight, Radius, pulseDamage, point => mark = point);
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

    EnemyProjectile RocketAt(Vector3 point)
    {
        var direction = point - shootPoint.position;
        var projectile = Instantiate(rocket ? rocket : Projectile, shootPoint.position, Quaternion.LookRotation(direction));
        if (launch) speaker.PlayOneShot(launch, .6f);
        var legacy = projectile.GetComponent<EnemyProjectile>();
        if (blast && legacy) legacy.impactCue = blast;
        return legacy;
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

    void Brace()
    {
        Braced = true;
        if (TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent) && agent.isOnNavMesh)
            agent.ResetPath();
        var heading = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up);
        if (heading.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(heading);
    }

    IEnumerator Track(TitanStrike[] strikes, float duration)
    {
        for (float t=0; t<duration && CanAim; t+=Time.deltaTime)
        {
            foreach (var strike in strikes) strike.Track(t/duration);
            yield return null;
        }
        if (!CanAim) yield break;
        foreach (var strike in strikes) strike.Lock();
    }

    IEnumerator Barrage(LineRenderer main, EnemyProjectile primary)
    {
        Brace();
        // Alternate patterns once fortified. Each new pair gets a fresh aim.
        bool simultaneous = Fortified && fortifiedBarrages++ % 2 == 0;
        int count = barrageCount;
        int batch = simultaneous ? count : 2;
        for (int start=0; start<count; start+=batch)
        {
            int n = Mathf.Min(batch, count-start);
            if (!primary || primary.hit) main.enabled = false;
            var strikes = new TitanStrike[n];
            for (int i=0; i<n; i++)
            {
                // One direct mark. The rest form a horseshoe, open away from the boss.
                Vector3 offset = Vector3.zero;
                if (i > 0)
                {
                    float angle = n == 2 ? (start % 4 == 0 ? -1 : 1) * barrageAngle*.67f :
                        Mathf.Lerp(-barrageAngle, barrageAngle, (i-1f)/(n-2));
                    offset = Quaternion.AngleAxis(angle, Vector3.up) * -transform.forward * (2.7f * blastRadius);
                }
                strikes[i] = new TitanStrike(this, effects.transform, target, forehead, offset,
                    blastRadius, Amber, true);
            }
            float tracking = start == 0 ? .44f : .24f;
            yield return Track(strikes, tracking);
            if (!CanAim) yield break;
            if (!System.Array.Exists(strikes, s => s.Valid)) continue;
            if (launch) speaker.PlayOneShot(launch, .36f);
            if (incoming) speaker.PlayOneShot(incoming, .62f);
            foreach (var s in strikes) if (s.Valid) s.Launch();
            // Locks are final. A stun may cancel the next pair, never an airborne round.
            for (float t=0; t<barrageFlight; t+=Time.deltaTime)
            {
                if (!Alive) yield break;
                if (!primary || primary.hit) main.enabled = false;
                foreach (var s in strikes) if (s.Valid) s.Fly(t/barrageFlight);
                yield return null;
            }
            if (!Alive) yield break;
            bool hit = false;
            foreach (var s in strikes)
            {
                if (!s.Valid) continue;
                s.Fly(1);
                hit |= s.Hits();
                s.Explode();
            }
            if (hit) target.TakeDamage(22, gameObject);
            if (blast) speaker.PlayOneShot(blast, .46f);
            ExplosionShake.Emit(.045f);
            if (!CanAim) yield break;
        }
    }

    IEnumerator Beam(Transform left, Transform right, Color tint, bool lightning)
    {
        if (!left) { volley++; yield break; }
        Brace();
        int shots = right && !lightning ? 2 : 1;
        for (int shot=0; shot<shots; shot++)
        {
            var strikes = new TitanStrike[lightning && right ? 2 : 1];
            strikes[0] = new TitanStrike(this, effects.transform, target, shot == 0 ? left : right,
                Vector3.zero, right ? 1.14f : 1.48f, tint, false);
            if (strikes.Length == 2)
                strikes[1] = new TitanStrike(this, effects.transform, target, right,
                    transform.right * 2.9f, 1.14f, tint, false);
            yield return Track(strikes, shot == 0 ? lockTime*.55f : .24f);
            if (!CanAim) yield break;
            if (!System.Array.Exists(strikes, s => s.Valid))
            {
                if (shot == 0) volley++;
                yield break;
            }
            if (charge) speaker.PlayOneShot(charge, .58f);
            for (float t=0; t<beamWarning; t+=Time.deltaTime)
            {
                if (!CanAim) yield break;
                foreach (var s in strikes) if (s.Valid) s.Countdown(t/beamWarning);
                yield return null;
            }
            if (!CanAim) yield break;
            if (shot == 0) Fire();
            if (beamCue) speaker.PlayOneShot(beamCue, lightning ? .58f : .24f);
            if (discharge) speaker.PlayOneShot(discharge, .69f);
            if (System.Array.Exists(strikes, s => s.Valid && s.Hits()))
                target.TakeDamage(lightning ? 48 : right ? 32 : 55, gameObject);
            ExplosionShake.Emit(.05f);
            float duration = lightning ? .46f : .39f;
            for (float t=0; t<duration && Alive; t+=Time.deltaTime)
            {
                foreach (var s in strikes) if (s.Valid) s.Discharge(lightning, t/duration);
                yield return null;
            }
            foreach (var s in strikes) s.Dispose();
            if (!CanAim) yield break;
        }
    }

    // This prefab uses an optimized rig without exposed bones. Reuse one dynamic
    // mesh so every submesh of the coat follows the actual final animation pose.
    void LateUpdate()
    {
        if (speaker && Alive && skin && (Fortified || Braced))
        {
            if (!coat)
            {
                coat = new Mesh { name = "Titan coat" };
                coat.MarkDynamic();
            }
            // Account for inherited prefab scale once, in the renderer transform.
            skin.BakeMesh(coat, true);
            if (anchors != null)
            {
                coat.GetVertices(pose);
                for (int i=0; i<anchors.Length; i++)
                    if (sockets[i]) sockets[i].position = skin.transform.TransformPoint(pose[anchors[i]]) +
                        transform.forward * .09f;
            }
        }
        if (!speaker || !Alive || !Fortified || !shieldShader || !skin)
        {
            if (shield) Destroy(shield);
            return;
        }
        if (!shield)
        {
            if (shieldCue) speaker.PlayOneShot(shieldCue, .75f);
            shield = new GameObject("Titan shield");
            shield.transform.SetParent(skin.transform, false);
            if (!shieldMaterial) shieldMaterial = new Material(shieldShader);
            shield.AddComponent<MeshFilter>().sharedMesh = coat;
            var shell = shield.AddComponent<MeshRenderer>();
            shell.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shell.receiveShadows = false;
            var layers = new Material[skin.sharedMesh.subMeshCount];
            for (int i=0; i<layers.Length; i++) layers[i] = shieldMaterial;
            shell.sharedMaterials = layers;
        }
    }

    internal void Impact(Vector3 position, bool mini = false)
    {
        if (detonation)
        {
            var fx = Instantiate(detonation, position, Quaternion.identity);
            if (mini) fx.transform.localScale *= .4f;
            Destroy(fx, 2);
        }
        if (mini) return;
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

    void OnDestroy()
    {
        if (shieldMaterial) Destroy(shieldMaterial);
        if (coat) Destroy(coat);
        if (BeamMaterial) Destroy(BeamMaterial);
        if (FlareMaterial) Destroy(FlareMaterial);
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (shield) Destroy(shield);
        if (speaker) speaker.Stop();
        Clear();
    }
}

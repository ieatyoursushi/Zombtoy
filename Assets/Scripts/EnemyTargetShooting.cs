using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Each attack follows a visible warning. A committed projectile keeps its original aim.
public class EnemyTargetShooting : MonoBehaviour
{
    public GameObject Projectile;
    public Transform shootPoint;
    [Tooltip("Legacy rocket battery only. The unified Titan uses per-attack intervals.")]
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
    [Tooltip("Phase 3 health fraction. Healing never reverses a phase.")]
    [Range(0, .5f)] public float fullArsenalAt = .25f;
    [SerializeField, Range(0, .8f)] float shieldReduction = .25f;
    [SerializeField] bool shieldStatusImmunity = true;
    public Transform forehead, leftEar, rightEar, leftEye, rightEye;
    public Shader shieldShader;

    [Header("Independent attack intervals • seconds in phases 1, 2, 3")]
    public Vector3 rocketsEvery = new(5.4f, 4.25f, 3.25f);
    public Vector3 duckEvery = new(6.2f, 5.2f, 3.9f);
    public Vector3 ringEvery = new(11, 8.8f, 4.4f);
    public Vector3 foreheadEvery = new(14, 7, 4.6f);
    public Vector2 eyesEvery = new(9, 5.6f);
    public Vector2 earsEvery = new(10, 6.4f);
    [Header("Range • world metres")]
    public Vector2 rocketReach = new(14, 29);
    public bool arenaWideFinal = true;
    [Min(1)] public float finalRocketReach = 52;
    public Vector3 energyReach = new(13.5f, 19, 25);
    [Min(1)] public float duckReach = 14;
    [Min(4)] public float waveReach = 15;
    [Header("Overload")]
    [SerializeField, Range(0,.85f)] float finalReduction = .4f;
    [Min(0)] public int selfHeal = 22, mobHeal = 30;
    [Min(1)] public float finalFlameScale = 1.23f;
    public Vector3 foreheadWidth = new(2.45f,3.15f,3.9f);
    public GameObject cannonPrefab, rocketExplosion;
    public AudioClip servo, medic, overload, rocketBoom;
    public bool retractableCannons = true;

    enum Weapon { Rockets, Duck, Wave, Forehead, Eyes, Ears }
    readonly List<GameObject> active = new();
    int phase = 1;
    bool criticalRockets;
    bool flanks, recoveryWave = true;
    float braceUntil;
    TitanCannon port, starboard, centre;
    ParticleSystem fire;
    float baseFireSize, baseRate;
    public int Phase => rocketBattery ? 1 : Mathf.Max(phase,
        health.currentHealth <= health.startingHealth * Mathf.Min(fullArsenalAt,overdrive) ? 3 :
        health.currentHealth <= health.startingHealth * overdrive ? 2 : 1);
    public Vector4 RocketSpeedMultipliers
    {
        get => rocketSpeedMultipliers;
        set => rocketSpeedMultipliers = value;
    }
    bool CriticalHealth => health && health.startingHealth > 0 && health.currentHealth <=
        health.startingHealth * Mathf.Min(criticalRocketAt, Mathf.Min(fullArsenalAt, overdrive));
    // Speed is independent of the three weapon schedules and defense tiers.
    public int RocketSpeedTier => rocketBattery || !health ? 1 :
        criticalRockets || CriticalHealth ? 4 : Phase;
    public float RocketSpeedMultiplier => rocketBattery ? 1f :
        Mathf.Max(.01f, rocketSpeedMultipliers[RocketSpeedTier - 1]);
    public bool Fortified => Phase >= 2;
    public bool ResistsControl => Fortified && shieldStatusImmunity;
    public float DamageFactor => Phase == 3 ? 1 - Mathf.Max(finalReduction,shieldReduction) :
        Fortified ? 1 - shieldReduction : 1;
    public float RocketRange => Phase == 3 ? (arenaWideFinal ? float.PositiveInfinity : finalRocketReach) :
        Phase == 2 ? rocketReach.y : rocketReach.x;
    public float EnergyRange => energyReach[Phase-1];
    internal bool Braced => Time.time < braceUntil;

    void OnDrawGizmosSelected()
    {
        if (rocketBattery) return;
        void Circle(float radius, Color shade)
        {
            Gizmos.color = shade;
            var previous = transform.position + Vector3.forward * radius;
            for (int i = 1; i <= 96; i++)
            {
                var point = transform.position + Quaternion.Euler(0, i*3.75f, 0)*Vector3.forward*radius;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
        }
        Circle(rocketReach.x, Amber);
        Circle(rocketReach.y, Amber);
        if (!arenaWideFinal) Circle(finalRocketReach, Amber);
        for (int i=0; i<3; i++) Circle(energyReach[i], Cyan);
    }
    [Header("Diving rockets and energy strikes")]
    [Min(.6f)] public float barrageFlight = .88f;
    [SerializeField, Tooltip("Rocket flight speed multipliers at the three arsenal phases and at critical health.")]
    Vector4 rocketSpeedMultipliers = new(1f, 1.25f, 1.65f, 4.5f);
    [SerializeField, Range(0f, .25f)] float criticalRocketAt = .1f;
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
    public int zomDuckDamage = 110;

    EnemyHealth health;
    PlayerHealth target;
    internal Vector3 AimPoint => health.AimPoint;
    AudioSource speaker;
    Renderer reticle;
    bool Alive => target && !target.isDead && !health.isDead;
    bool CanAim => Alive && health.CanAttack;
    static readonly Color Amber = new(1, .51f, .1f);
    static readonly Color Mint = new(.2f, 1, .92f);
    const float Radius = 2.35f;

    void OnEnable()
    {
        if (speaker) Begin();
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
        if (!rocketBattery && retractableCannons && cannonPrefab)
        {
            port = new TitanCannon(this, "Port launcher", new Vector3(-1.02f,.59f,-.24f), .89f);
            starboard = new TitanCannon(this, "Starboard launcher", new Vector3(1.02f,.59f,-.24f), .89f);
            centre = new TitanCannon(this, "Pulse cannon", Vector3.zero, 1.08f);
        }
        foreach (var p in GetComponentsInChildren<ParticleSystem>())
            if (p.name == "Fire_Magic_BigFire")
            {
                fire = p;
                baseFireSize = p.main.startSizeMultiplier;
                baseRate = p.emission.rateOverTimeMultiplier;
                break;
            }
        reticle = groundTarget.GetComponent<Renderer>();
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.outputAudioMixerGroup = GetComponent<AudioSource>().outputAudioMixerGroup;
        Begin();
    }

    void Begin()
    {
        if (rocketBattery) { StartCoroutine(Schedule(Weapon.Rockets, 0)); return; }
        StartCoroutine(Schedule(Weapon.Rockets, 0));
        StartCoroutine(Schedule(Weapon.Duck, .68f));
        StartCoroutine(Schedule(Weapon.Wave, 3.1f));
        StartCoroutine(Schedule(Weapon.Forehead, 5.5f));
        StartCoroutine(Schedule(Weapon.Eyes, .76f));
        StartCoroutine(Schedule(Weapon.Ears, 1.22f));
    }

    float Interval(Weapon weapon, int stage) => weapon switch
    {
        Weapon.Rockets => rocketsEvery[stage-1],
        Weapon.Duck => duckEvery[stage-1],
        Weapon.Wave => ringEvery[stage-1],
        Weapon.Forehead => foreheadEvery[stage-1],
        Weapon.Eyes => eyesEvery[stage-2],
        _ => earsEvery[stage-2]
    };

    bool Ready(Weapon weapon)
    {
        if (!CanAim) return false;
        if (rocketBattery) return health.Turret || Range.inRange;
        if ((weapon is Weapon.Eyes or Weapon.Ears) && !Fortified) return false;
        float range = weapon switch
        {
            Weapon.Rockets => RocketRange,
            Weapon.Duck => duckReach,
            Weapon.Wave => waveReach,
            _ => EnergyRange
        };
        return Vector3.ProjectOnPlane(AimPoint - transform.position, Vector3.up).sqrMagnitude
            <= range * range;
    }

    // Each channel owns its warning objects, lock and start-to-start timer.
    // On a phase change, bring idle channels forward without cancelling shots in flight.
    IEnumerator Schedule(Weapon weapon, float delay)
    {
        int previous = 1;
        float due = Time.time + delay;
        while (Alive)
        {
            int stage = Phase;
            if (stage != previous)
            {
                previous = stage;
                float offset = stage == 3 ? .18f : .45f;
                due = Time.time + .12f + (int)weapon * offset;
            }
            if (Time.time < due || !Ready(weapon)) { yield return null; continue; }

            var fx = new GameObject("Titan " + weapon);
            active.Add(fx);
            due = Time.time + Mathf.Max(.5f,Interval(weapon, stage));
            if (windUp && (weapon is Weapon.Duck or Weapon.Rockets))
                speaker.PlayOneShot(windUp, .35f);
            switch (weapon)
            {
                case Weapon.Rockets:
                    yield return MarkedShot(fx, true, flanks);
                    groundTarget.SetActive(false);
                    port?.Close();
                    starboard?.Close();
                    break;
                case Weapon.Duck: yield return MarkedShot(fx, false, false); break;
                case Weapon.Wave: yield return Wave(fx, stage == 3 && recoveryWave); break;
                case Weapon.Forehead:
                    yield return Beam(fx, forehead, null, Cyan, false);
                    centre?.Close();
                    break;
                case Weapon.Eyes: yield return Beam(fx, leftEye, rightEye, Violet, false); break;
                case Weapon.Ears: yield return Beam(fx, leftEar, rightEar, Cyan, true); break;
            }
            active.Remove(fx);
            Destroy(fx);
            if (rocketBattery) due = Time.time + cooldown;
            yield return null;
        }
    }

    void Advance()
    {
        int next = Phase;
        // Latch the critical speed tier even if no rocket is ready to launch.
        if (!rocketBattery && CriticalHealth) criticalRockets = true;
        if (next <= phase) return;
        // Healing never removes an unlocked attack or replays a threshold sting.
        if (phase == 1 && shieldCue) speaker.PlayOneShot(shieldCue, .92f);
        if (next == 3)
        {
            if (overload) speaker.PlayOneShot(overload, phase == 1 ? .52f : .85f);
            if (fire)
            {
                var main = fire.main;
                main.startSizeMultiplier = baseFireSize * finalFlameScale;
                var emission = fire.emission;
                emission.rateOverTimeMultiplier = baseRate * finalFlameScale;
            }
        }
        phase = next;
        ExplosionShake.Emit(phase == 3 ? .12f : .095f);
    }

    LineRenderer Ring(GameObject effects, Vector3 position, float radius, Color color)
    {
        var ring = CombatFx.Ring("Titan ring", warning, position, radius, color, .11f);
        ring.transform.SetParent(effects.transform, true);
        return ring;
    }

    void Fire()
    {
        Zombtoy.Arena.ArenaRun.Attack();
        if (release) speaker.PlayOneShot(release, .43f);
    }

    IEnumerator MarkedShot(GameObject effects, bool rockets, bool pair)
    {
        if (!rocketBattery && rockets) Brace();
        // Flanking rockets leave a corridor between two separate crosshairs.
        float size = rockets ? 3 : Radius;
        var first = Ring(effects, Vector3.zero, size, rockets ? Amber : Cyan);
        var second = pair ? Ring(effects, Vector3.zero, size, Amber) : null;
        var bomb = !rockets && duck ? Instantiate(duck, effects.transform) : null;
        var sight = new MaterialPropertyBlock();
        var cursor = rockets ? reticle : Instantiate(reticle, effects.transform, true);
        cursor.gameObject.SetActive(true);
        if (rockets && port != null && servo) speaker.PlayOneShot(servo,.52f);
        Renderer partner = pair ? Instantiate(reticle, effects.transform, true) : null;
        sight.SetColor("_Color", rockets ? Amber : Cyan);
        Vector3 mark = default;
        for (float t = 0; t < lockTime; t += Time.deltaTime)
        {
            if (!CanAim) yield break;
            mark = AimPoint + Vector3.up * .12f;
            if (bomb)
            {
                float raise = Mathf.SmoothStep(0, 1, t / lockTime);
                Vector3 hand = Vector3.Lerp(new Vector3(.47f, .66f, .33f),
                    new Vector3(.43f, 1.17f, .56f), raise);
                bomb.transform.SetPositionAndRotation(transform.TransformPoint(hand), transform.rotation);
            }
            var offset = pair ? Vector3.Cross(mark - transform.position, Vector3.up).normalized * 4.3f : Vector3.zero;
            first.transform.position = mark + offset;
            if (second) second.transform.position = mark - offset;
            if (rockets)
            {
                port?.Aim(first.transform.position);
                if (second) starboard?.Aim(second.transform.position);
            }
            cursor.transform.position = first.transform.position;
            sight.SetFloat("_Lock", t / lockTime);
            cursor.SetPropertyBlock(sight);
            if (partner)
            {
                partner.transform.position = second.transform.position;
                partner.SetPropertyBlock(sight);
            }
            yield return null;
        }
        cursor.gameObject.SetActive(false);
        if (partner) partner.enabled = false;
        if (!CanAim) yield break;
        Fire();
        if (rockets)
        {
            flanks = !pair;
            RocketAt(first, port?.muzzle ?? shootPoint);
            port?.Recoil();
            if (second)
            {
                RocketAt(second, starboard?.muzzle ?? shootPoint);
                starboard?.Recoil();
            }
            if (!rocketBattery && !pair && smallRocket && barrageCount > 0 &&
                ++centeredRockets % Mathf.Max(1,barrageEvery) == 0)
                yield return Barrage(effects);
            else yield return new WaitForSeconds(.15f);
            yield break;
        }

        if (bomb)
        {
            CombatFx.Trail(bomb, warning, Cyan);
            var shot = bomb.AddComponent<TitanOrdnance>();
            shot.Launch(this, target, mark, flight, Radius, zomDuckDamage, point => mark = point);
            yield return new WaitWhile(() => shot && Alive);
            if (!Alive || !Fortified) yield break;
            mark.y = target.transform.position.y + .12f;
            yield return Echo(effects, mark, first);
            yield break;
        }

    }

    IEnumerator Echo(GameObject effects, Vector3 mark, LineRenderer first)
    {
        // The outer ring is dangerous. Cut back inside it or keep retreating.
        first.startColor = first.endColor = Mint;
        first.transform.position = mark;
        Ring(effects, mark, 5.6f, Violet);
        var sweep = Ring(effects, mark, Radius, Violet);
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

    void RocketAt(LineRenderer mark, Transform nozzle)
    {
        var direction = mark.transform.position - nozzle.position;
        var projectile = Instantiate(rocket ? rocket : Projectile, nozzle.position, Quaternion.LookRotation(direction));
        if (launch) speaker.PlayOneShot(launch, .47f);
        var shot = projectile.GetComponent<EnemyProjectile>();
        // Keep the warning until the shell detonates, even on arena-wide shots.
        mark.transform.SetParent(null,true);
        shot.ArmTitanRocket(this, target, mark.gameObject);
    }

    IEnumerator Wave(GameObject fx, bool healing)
    {
        Vector3 center = transform.position + Vector3.up * .14f;
        Vector3 axis = Vector3.ProjectOnPlane(AimPoint - center, Vector3.up).normalized;
        if (axis == Vector3.zero) axis = transform.forward;
        float gap = Phase == 3 ? 19 : Fortified ? 24 : 34;
        Color tint = healing ? new Color(.32f,1,.35f) : Cyan;
        var wave = Ring(fx, center, 2.7f, tint);
        wave.name = healing ? "Repair wave" : "Damage wave";
        wave.loop = false;
        for (int i=0; i<wave.positionCount; i++)
            wave.SetPosition(i, Quaternion.AngleAxis(Mathf.Lerp(gap,360-gap,
                i/(wave.positionCount-1f)), Vector3.up) * axis);

        // Crosses stay a constant size as the wave expands.
        var plus = healing ? new Transform[9] : null;
        if (healing)
        {
            for (int i=0; i<plus.Length; i++)
            {
                plus[i] = new GameObject("Medic cross").transform;
                plus[i].SetParent(fx.transform, false);
                plus[i].position = center + wave.GetPosition(4 + i*7)*2.7f;
                for (int j=0; j<2; j++)
                {
                    var arm = new GameObject("Stroke").AddComponent<LineRenderer>();
                    arm.transform.SetParent(plus[i],false);
                    arm.useWorldSpace = false;
                    arm.sharedMaterial = warning;
                    arm.startWidth = arm.endWidth = .12f;
                    arm.startColor = arm.endColor = tint;
                    var v = (j==0 ? Vector3.up : Vector3.right)*.29f;
                    arm.SetPosition(0,-v);
                    arm.SetPosition(1,v);
                }
            }
        }
        float tell = lockTime * (Phase == 3 ? .73f : 1);
        for (float t=0; t<tell; t+=Time.deltaTime)
        {
            if (!CanAim) yield break;
            wave.startWidth = wave.endWidth = .08f + .18f*t/tell;
            yield return null;
        }
        if (!CanAim) yield break;
        Fire();
        if (Phase == 3) recoveryWave = !healing;
        if (healing)
        {
            health.RestoreFromWave(selfHeal);
            if (medic) speaker.PlayOneShot(medic,.81f);
        }
        var recipients = healing ? FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None) : null;
        var struck = new HashSet<SpellTurret>();
        bool hit = false;
        float radius = 2.7f;
        while (Alive && radius < waveReach)
        {
            float previous = radius;
            radius = Mathf.Min(waveReach, radius + (Fortified ? 9 : 7)*Time.deltaTime);
            wave.transform.localScale = Vector3.one * radius;
            bool Swept(Vector3 point)
            {
                var delta = Vector3.ProjectOnPlane(point-center,Vector3.up);
                return delta.magnitude >= previous-.32f && delta.magnitude <= radius+.32f &&
                    Vector3.Angle(axis,delta)>gap && !ArenaAim.Covered(center+Vector3.up*.58f,delta);
            }
            foreach (var turret in SpellTurret.Targets)
                if (turret && turret.Alive && !struck.Contains(turret) && Swept(turret.transform.position))
                {
                    struck.Add(turret);
                    turret.Hit(pulseDamage);
                }
            if (!hit && Swept(target.transform.position))
            {
                target.TakeDamage(pulseDamage, gameObject);
                hit = true;
            }
            if (healing)
            {
                for (int i=0; i<plus.Length; i++)
                {
                    plus[i].position = center + wave.GetPosition(4+i*7)*radius + Vector3.up*.44f;
                    if (Camera.main) plus[i].rotation = Camera.main.transform.rotation;
                }
                for (int i=0; i<recipients.Length; i++)
                {
                    var mob = recipients[i];
                    if (!mob || mob == health || mob.isDead || !Swept(mob.transform.position)) continue;
                    mob.RestoreFromWave(mobHeal);
                    recipients[i] = null;
                }
            }
            yield return null;
        }
    }

    void Brace()
    {
        braceUntil = Time.time + .45f;
        if (TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent) && agent.isOnNavMesh)
            agent.ResetPath();
        var heading = Vector3.ProjectOnPlane(AimPoint - transform.position, Vector3.up);
        if (heading.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(heading);
    }

    IEnumerator Track(TitanStrike[] strikes, float duration, TitanCannon cannon = null)
    {
        for (float t=0; t<duration && CanAim; t+=Time.deltaTime)
        {
            foreach (var strike in strikes) strike.Track(t/duration);
            cannon?.Aim(strikes[0].Point);
            if (strikes[0].Missile)
            {
                // Aim up the tangent of each arcing launch before release.
                port?.Aim(strikes[0].AscentAim);
                starboard?.Aim(strikes[strikes.Length-1].AscentAim);
            }
            yield return null;
        }
        if (!CanAim) yield break;
        foreach (var strike in strikes) strike.Lock();
    }

    IEnumerator Barrage(GameObject effects)
    {
        Brace();
        // Alternate patterns once fortified. Each new pair gets a fresh aim.
        bool simultaneous = Fortified && fortifiedBarrages++ % 2 == 0;
        int count = barrageCount;
        int batch = simultaneous ? count : 2;
        for (int start=0; start<count; start+=batch)
        {
            int n = Mathf.Min(batch, count-start);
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
                strikes[i] = new TitanStrike(this, effects.transform, target,
                    (i % 2 == 0 ? port : starboard)?.muzzle ?? forehead, offset,
                    blastRadius, Amber, true);
            }
            float tracking = start == 0 ? .44f : .28f;
            yield return Track(strikes, tracking);
            if (!CanAim) yield break;
            if (!System.Array.Exists(strikes, s => s.Valid)) continue;
            if (launch) speaker.PlayOneShot(launch, .36f);
            if (incoming) speaker.PlayOneShot(incoming, .62f);
            foreach (var s in strikes) if (s.Valid) s.Launch();
            port?.Recoil();
            starboard?.Recoil();
            // Locks are final. A stun may cancel the next pair, never an airborne round.
            float flightTime = barrageFlight / RocketSpeedMultiplier;
            for (float t=0; t<flightTime; t+=Time.deltaTime)
            {
                if (!Alive) yield break;
                foreach (var s in strikes) if (s.Valid) s.Fly(t/flightTime);
                yield return null;
            }
            if (!Alive) yield break;
            foreach (var s in strikes) if (s.Valid) s.Fly(1);
            if (!System.Array.Exists(strikes, s => s.Valid)) continue;
            HitTurrets(strikes, 22);
            bool hit = false;
            foreach (var s in strikes)
            {
                if (!s.Valid) continue;
                hit |= s.Hits();
                s.Explode();
            }
            if (hit) target.TakeDamage(22, gameObject);
            if (rocketBoom) speaker.PlayOneShot(rocketBoom, .58f);
            ExplosionShake.Emit(.082f);
            if (!CanAim) yield break;
        }
    }

    static void HitTurrets(TitanStrike[] strikes, int damage)
    {
        foreach (var turret in SpellTurret.Targets)
        {
            if (!turret || !turret.Alive) continue;
            foreach (var strike in strikes)
                if (strike.Valid && strike.Hits(turret.transform.position))
                {
                    turret.Hit(damage);
                    break;
                }
        }
    }

    IEnumerator Beam(GameObject effects, Transform left, Transform right, Color tint, bool lightning)
    {
        if (!left) yield break;
        bool heavy = !right;
        if (heavy && centre != null)
        {
            centre.Aim(AimPoint);
            left = centre.muzzle;
            if (servo) speaker.PlayOneShot(servo,.54f);
        }
        int stage = Phase;
        float warningTime = beamWarning * (stage == 3 ? .76f : stage == 2 ? .88f : 1);
        Brace();
        int shots = right && !lightning ? 2 : 1;
        for (int shot=0; shot<shots; shot++)
        {
            var strikes = new TitanStrike[lightning && right ? 2 : 1];
            strikes[0] = new TitanStrike(this, effects.transform, target, shot == 0 ? left : right,
                Vector3.zero, right ? 1.14f : 1.48f + (stage-1)*.19f, tint, false, heavy ? foreheadWidth[stage-1] : 1.72f);
            if (strikes.Length == 2)
                strikes[1] = new TitanStrike(this, effects.transform, target, right,
                    transform.right * 2.9f, 1.14f, tint, false);
            yield return Track(strikes, shot == 0 ? lockTime*(.62f - stage*.07f) : .24f, heavy ? centre : null);
            if (!CanAim) yield break;
            if (!System.Array.Exists(strikes, s => s.Valid)) yield break;
            if (charge) speaker.PlayOneShot(charge, .58f);
            for (float t=0; t<warningTime; t+=Time.deltaTime)
            {
                if (!CanAim) yield break;
                foreach (var s in strikes) if (s.Valid) s.Countdown(t/warningTime);
                yield return null;
            }
            if (!CanAim) yield break;
            if (shot == 0) Fire();
            if (heavy) centre?.Recoil();
            if (beamCue) speaker.PlayOneShot(beamCue, lightning ? .58f : .24f);
            if (discharge) speaker.PlayOneShot(discharge, .69f);
            HitTurrets(strikes, lightning ? 48 : right ? 32 : 55);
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
        if (speaker && Alive) Advance();
        if (speaker && Alive && skin && !rocketBattery && (Fortified || active.Count > 0))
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
        port?.Tick(Alive);
        starboard?.Tick(Alive);
        centre?.Tick(Alive);
        if (!speaker || !Alive || !Fortified || !shieldShader || !skin)
        {
            if (shield) Destroy(shield);
            return;
        }
        if (!shield)
        {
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
        if (mini) { RocketBurst(position, true); return; }
        if (detonation) Destroy(Instantiate(detonation, position, Quaternion.identity), 2);
        if (blast) AudioSource.PlayClipAtPoint(blast, position, .63f);
        ExplosionShake.Emit(.07f);
    }

    internal void RocketBurst(Vector3 point, bool mini)
    {
        if (rocketExplosion)
        {
            var burst = Instantiate(rocketExplosion, point, Quaternion.identity);
            var systems = burst.GetComponentsInChildren<ParticleSystem>();
            foreach (var p in systems)
            {
                var main = p.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            burst.transform.localScale *= mini ? .34f : .78f;
            Destroy(burst, 3);
        }
        if (mini) return;
        if (rocketBoom) speaker.PlayOneShot(rocketBoom,.7f);
        ExplosionShake.Emit(.12f);
    }

    void Hurt(Vector3 center, float inner, float outer)
    {
        foreach (var turret in SpellTurret.Targets)
        {
            if (!turret || !turret.Alive) continue;
            var offset = Vector3.ProjectOnPlane(turret.transform.position - center, Vector3.up);
            if (offset.magnitude >= inner && offset.magnitude <= outer &&
                !ArenaAim.Covered(center + Vector3.up * .58f, offset)) turret.Hit(pulseDamage);
        }
        var delta = Vector3.ProjectOnPlane(target.transform.position - center, Vector3.up);
        if (delta.magnitude < inner || delta.magnitude > outer ||
            ArenaAim.Covered(center + Vector3.up * .58f, delta)) return;
        target.TakeDamage(pulseDamage, gameObject);
    }

    void Clear()
    {
        braceUntil = 0;
        foreach (var fx in active) if (fx) Destroy(fx);
        active.Clear();
        port?.Tick(false);
        starboard?.Tick(false);
        centre?.Tick(false);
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

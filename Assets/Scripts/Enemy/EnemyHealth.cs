using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using System;
/// <summary>
/// Enemy health system with event integration
/// Now properly integrated with the centralized systems
/// </summary>
public class EnemyHealth : MonoBehaviour
{
    // General primitive dictionary for string-bool pairs
    [System.Serializable]
    //limit modularity to enemy health / bassic interactions like immunities, player debuffs, boosts.
    public struct EnemyAttributeEntry
    {
        public string keyAttribute;
        public bool isActive; 
    }
    [SerializeField]
    private List<EnemyAttributeEntry> enemyAttributes = new List<EnemyAttributeEntry>() {
        new EnemyAttributeEntry { keyAttribute = "blast_immunity", isActive = false }

    };
    public enum Weight { Normal, Giant, Titan }
    public Weight sizeClass;
    static readonly HashSet<EnemyHealth> bosses = new();
    public static bool BossActive => bosses.Count != 0;
    void OnEnable()
    {
        if (sizeClass == Weight.Titan && !isDead) bosses.Add(this);
    }
    void OnDisable() => bosses.Remove(this);

    public SpellTurret Turret => player && !isDead ?
        SpellTurret.CloserTarget(transform.position, player.transform.position, this) : null;
    public Vector3 AimPoint
    {
        get
        {
            var turret = Turret;
            return turret ? turret.transform.position : player ? player.transform.position : transform.position;
        }
    }
    public int startingHealth = 100;
    public int currentHealth;
    public float sinkSpeed = 2.5f;
    public int scoreValue = 10;
    public AudioClip deathClip;
    public Slider EnemyBar;
    Animator anim;
    AudioSource enemyAudio;
    CapsuleCollider capsuleCollider;
    public bool isDead;
    Action arenaDeath, arenaDestroy;
    float attackAfter;
    bool rewardSent;
    [SerializeField] bool resistImpact;
    EnemyTargetShooting titan;
    public bool ImmuneToControl => titan && titan.ResistsControl;
    public bool ResistImpact => resistImpact || ImmuneToControl;
    internal float stunnedUntil;
    public bool Stunned => !ImmuneToControl && Time.time < stunnedUntil;
    internal bool CanAttack => !isDead && !Stunned && Time.time >= attackAfter;

    internal void BindArena(Action death, Action destroyed, float grace)
    {
        arenaDeath = death;
        arenaDestroy = destroyed;
        attackAfter = Time.time + grace;
    }
    float slowMultiplier = 1;
    bool isSinking;
    public GameObject Camera;
    public ParticleSystem hitParticles;
    [System.Serializable]
    public struct EnemyParticle
    {
        public string name;
        public string tag;
        public ParticleSystem particleEffect;
    }
    [SerializeField]
    private List<EnemyParticle> enemyParticles = new List<EnemyParticle>()
    {
        new EnemyParticle { name = "Ghost", tag = "onDeath", particleEffect = new ParticleSystem() },
        new EnemyParticle { name = "MainHitParticle", tag = "onHit", particleEffect = new ParticleSystem() }
    };
    public GameObject HealthImage;
    private NavMeshAgent navMeshAgent;
    public float NavAgent_Speed;
    PlayerHealth player;
    float slowUntil, chillUntil;
    float chillMultiplier = 1;
    FrostOrbit frost;
    float navSpeed;
    float size;
    public GameObject HPSlider;
    public zombieCount ZombieCount;
    public static event Action<EnemyHealth> Defeated;
    [Min(0)] public int manaReward = 30;
    public float coolDownReducer;

    void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.GetComponent<PlayerHealth>();
        anim = GetComponent<Animator>();
        enemyAudio = GetComponent<AudioSource>();
        //backwards compatibility, will fix. Different weapons should have different HitParticle effects
        if (GetParticleByName("MainHitParticle") == null)
        {
            hitParticles = GetComponentInChildren<ParticleSystem>();
        }
        else
        {
            hitParticles = GetParticleByName("MainHitParticle");
        }
        capsuleCollider = GetComponent<CapsuleCollider>();
        navMeshAgent = gameObject.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (navMeshAgent) navSpeed = NavAgent_Speed = navMeshAgent.speed;
        currentHealth = startingHealth;
        titan = GetComponent<EnemyTargetShooting>();

        // Use safer lookups with null checks
        var zombieCountGO = GameObject.Find("ZombieCount");
        if (zombieCountGO != null)
            ZombieCount = zombieCountGO.GetComponent<zombieCount>();


        // Register with EnemyManager
        GameEvents.EnemySpawned(gameObject);
    }
    private void Start()
    {
        Camera = GameObject.Find("MainCamera");
        foreach (EnemyParticle DeathParticle in enemyParticles)
        {
            if (DeathParticle.tag == "onDeath" && DeathParticle.particleEffect != null)
            {
                DeathParticle.particleEffect.Pause();
                DeathParticle.particleEffect.gameObject.SetActive(false);
            }
        }
        HealthBar.Configure(EnemyBar, startingHealth, currentHealth);
        HPSlider.SetActive(!isDead && currentHealth < startingHealth);
 
    }

    void Update()
    {
        if (isSinking)
        {
            transform.Translate(-Vector3.up * sinkSpeed * Time.deltaTime);
        }
        if (EnemyBar != null)
        {
            Vector3 FacingDirection = Camera.transform.eulerAngles;
            EnemyBar.transform.rotation = Quaternion.Euler(FacingDirection);
        }
        if (chillMultiplier < 1 && (ImmuneToControl || Time.time >= chillUntil))
        {
            chillMultiplier = 1;
            if (frost) frost.enabled = false;
            SetMoveSpeed(navSpeed);
        }
        if (slowMultiplier < 1 && (ImmuneToControl || Time.time >= slowUntil))
        {
            slowMultiplier = 1;
            SetMoveSpeed(navSpeed);
        }
        if (EnemyBar != null)
        {
            EnemyBar.value = currentHealth;
        }
    }

    internal void RestoreFromWave(int amount)
    {
        if (amount <= 0 || isDead || currentHealth <= 0 || currentHealth >= startingHealth) return;
        currentHealth = Mathf.Min(startingHealth, currentHealth + amount);
        if (EnemyBar) EnemyBar.value = currentHealth;
        if (HPSlider) HPSlider.SetActive(currentHealth < startingHealth);
    }

//new parameter, weapon type, weapon type third parameter should be in an overload method
    public void TakeDamage(int amount, Vector3 hitPoint, object damageSource = null)
    {
        if (isDead || damageSource == null || amount <= 0)
            return;
        if (player && damageSource is IPlayerDamage && player.DamageScale < 1)
        {
            amount = Mathf.RoundToInt(amount * player.DamageScale);
            if (amount <= 0) return;
        }
        System.Type type = damageSource.GetType();
        System.Type[] interfaces = type.GetInterfaces();
        if (interfaces.Length > 0)
        {
            Debug.Log($"Damage source implements interface(s) of {type.Name}: " + string.Join(", ", interfaces.Select(i => i.Name)));
        }
        else
        {
            Debug.Log("Damage source type: " + type.Name + " (no interfaces implemented)");
        }
        if (damageSource is IBlast && GetAttribute("blast_immunity") == true)
        {
            return;
        }


        if (titan && titan.Fortified) amount = Mathf.Max(1, Mathf.RoundToInt(amount * titan.DamageFactor));
        enemyAudio.Play();
        this.HPSlider.SetActive(true);
        currentHealth -= amount;
        hitParticles.transform.position = hitPoint;
        hitParticles.Play();


        if (currentHealth <= 0)
        {
            Death();
            this.HealthImage.GetComponentInChildren<Image>().color = new Color(1, 1, 1, 0.10f);
            gameObject.layer = LayerMask.GetMask("Default");
        }
    }
    // Ranged enemies change their base speed when they start or stop shooting.
    // Preserve the active slow across those changes, including after a vortex releases them.
    public void SetMoveSpeed(float speed)
    {
        navSpeed = speed;
        if (navMeshAgent) navMeshAgent.speed = speed * Mathf.Min(slowMultiplier, chillMultiplier);
    }

    // Vortex and ice have independent expiry times. Use the strongest current slow.
    public void Chill(float multiplier, float seconds, GameObject flake)
    {
        if (isDead || ImmuneToControl || seconds <= 0 || multiplier >= 1) return;
        chillMultiplier = Mathf.Clamp01(multiplier);
        chillUntil = Time.time + seconds;
        SetMoveSpeed(navSpeed);
        if (!flake) return;
        if (!frost) frost = gameObject.AddComponent<FrostOrbit>();
        var bounds = capsuleCollider.bounds;
        frost.Show(flake, 5, bounds.extents.x + .21f, bounds.center.y - transform.position.y,
            .95f / Mathf.Max(.1f, transform.lossyScale.x));
    }

    public void SlowEffect(float multiplier, float seconds)
    {
        if (isDead || ImmuneToControl || seconds <= 0) return;
        slowMultiplier = Mathf.Clamp01(multiplier);
        slowUntil = Time.time + seconds;
        SetMoveSpeed(navSpeed);
    }

    void Death()
    {
        isDead = true;
        bosses.Remove(this);
        if (frost) frost.enabled = false;
        arenaDeath?.Invoke();
        this.HPSlider.SetActive(false);
        capsuleCollider.isTrigger = true;
        Defeated?.Invoke(this);
        // Procedural toys have no animation event to finish their death.
        if (anim != null) anim.SetTrigger("Dead");
        else Invoke(nameof(StartSinking), .3f);

        enemyAudio.clip = deathClip;
        enemyAudio.Play();
        // Monster kill will be handled by GameEvents when StartSinking is called
        Invoke("deathParticles", 0.2f);
        
        // Counter updates are handled centrally via GameEvents and EnemyManager
    }
    void deathParticles()
    {
        foreach (EnemyParticle DeathParticle in enemyParticles)
        {
            if (DeathParticle.tag == "onDeath" && DeathParticle.particleEffect != null)
            {
                DeathParticle.particleEffect.gameObject.SetActive(true);
                DeathParticle.particleEffect.Play();
            }
        }
    }

    public void StartSinking()
    {
        // Fire death event for score and kill count
        if (rewardSent || (arenaDeath != null && !isDead)) return;
        rewardSent = true;
        GameEvents.EnemyKilled(scoreValue, transform.position);

        UnityEngine.AI.NavMeshAgent navAgent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (navAgent != null)
        {
            navAgent.enabled = false;
        }
        GetComponent<Rigidbody>().isKinematic = true;
        isSinking = true;

        Destroy(gameObject, 2f);
    }

    void OnDestroy()
    {
        // Ensure cleanup when destroyed
        arenaDestroy?.Invoke();
        GameEvents.EnemyDestroyed(gameObject);
    }
    //getters and setters
    public List<EnemyAttributeEntry> GetEnemyAttributesList()
    {
        return enemyAttributes;
    }
    public List<EnemyParticle> GetEnemyParticlesList()
    {
        return enemyParticles;
    }
    public ParticleSystem[] GetParticlesByTag(string tag)
    {
        return enemyParticles.Where(p => p.tag == tag).Select(p => p.particleEffect).ToArray();
    }
    public ParticleSystem GetParticleByName(string name)
    {
        return enemyParticles.FirstOrDefault(p => p.name == name).particleEffect;
    }
    //HasAttribute(blastImmunity)
    public bool GetAttribute(string key)
    {
        foreach (var entry in enemyAttributes)
        {
            if (entry.keyAttribute == key)
            {
                return entry.isActive;
            }
        }
        return false;
    }   
}

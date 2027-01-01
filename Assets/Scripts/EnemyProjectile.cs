using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
//selection for type like rocket or arrow or fireball or poision ball
[System.Serializable]
public struct ProjectileType
{
    public string projectileName;
    public bool isActive;
}
public class EnemyProjectile : MonoBehaviour
{
    [System.NonSerialized] public AudioClip impactCue;
    public int directHitDamage = 40;
    public int areaDamage = 20;
    private bool hasExploded = false;
    Vector3 bulletMovement;
    public float speed;
    public int DamagePerShot;
    RaycastHit shot;
    RaycastHit shootHit;
    public bool hit = false;
    bool collided = false;
    public GameObject particle;
    [SerializeField]
    private List<ProjectileType> projectileTypes = new List<ProjectileType>()
    {
        new ProjectileType { projectileName = "Rocket", isActive = false },
        new ProjectileType { projectileName = "Fireball", isActive = false }
    };
    EnemyTargetShooting titan;
    PlayerHealth victim;
    GameObject blastMark;
    bool titanRound;
    float remaining;

    public void ArmTitanRocket(EnemyTargetShooting owner, PlayerHealth target, GameObject marker)
    {
        titanRound = true;
        titan = owner;
        victim = target;
        blastMark = marker;
        remaining = Vector3.Distance(transform.position, marker.transform.position);
        // Keep long range rockets dodgeable without leaving stale rings for ten seconds.
        speed = Mathf.Sqrt(Mathf.Max(speed*speed, remaining/1.9f) * owner.RocketSpeedMultiplier);
    }

    void OnDestroy()
    {
        if (blastMark) Destroy(blastMark);
    }

    void FlyTitanRocket()
    {
        if (!titan || !titan.isActiveAndEnabled || !victim || victim.isDead || titan.GetComponent<EnemyHealth>().isDead)
        {
            Destroy(gameObject);
            return;
        }
        var axis = transform.forward;
        float travel = Mathf.Min(remaining, speed*speed*Time.fixedDeltaTime);
        bool direct = false;
        bool impact = remaining <= travel;
        foreach (var wall in Physics.SphereCastAll(transform.position, .17f, axis, travel,
            ArenaAim.Mask | LayerMask.GetMask("Floor"), QueryTriggerInteraction.Ignore))
        {
            if (wall.distance > travel || wall.collider.GetComponentInParent<EnemyHealth>()) continue;
            travel = wall.distance;
            direct = wall.collider.GetComponentInParent<PlayerHealth>() == victim;
            impact = true;
        }
        transform.position += axis * travel;
        remaining -= travel;
        if (!impact) return;

        hit = true;
        var point = transform.position;
        var delta = Vector3.ProjectOnPlane(victim.transform.position - point, Vector3.up);
        if (direct || (delta.sqrMagnitude <= 9 && Mathf.Abs(victim.transform.position.y-point.y) < 3 &&
            !ArenaAim.Covered(point + Vector3.up*.38f, delta)))
            victim.TakeDamage(direct ? directHitDamage : areaDamage, titan.gameObject);
        SpellTurret.Splash(point + Vector3.up * .38f, 3, areaDamage);
        titan.RocketBurst(point, false);
        Destroy(gameObject);
    }

    // Use this for initialization
    void Start()
    {
        GetComponentInChildren<ParticleSystem>().Play();
        Destroy(gameObject, 10f);
    }
    void attack()
    {
        if (projectileTypes[1].isActive)
        {
            foreach (var turret in SpellTurret.Targets)
            {
                if (!turret || !turret.Alive) continue;
                var offset = turret.transform.position - transform.position;
                if (Mathf.Abs(offset.y) > 2 || offset.x*offset.x + offset.z*offset.z > .8f) continue;
                turret.Hit(DamagePerShot);
                hit = true;
                Destroy(gameObject);
                return;
            }
            Collider[] collider = Physics.OverlapSphere(transform.position, 0.6f);
            foreach (Collider col in collider)
            {
                if (hit == false)
                {
                    collided = true;
                    PlayerHealth playerHealth = col.GetComponent<PlayerHealth>();
                    if (playerHealth != null && !playerHealth.isDead)
                    {
                        playerHealth.TakeDamage(DamagePerShot);
                        hit = true;
                        Destroy(gameObject);
                    }
                }
            }
        } else if (projectileTypes[0].isActive)
        {
            float directHitRadius = 0.3f;
            float explosionRadius = 3.0f;
            LayerMask mask = LayerMask.GetMask("Shootable");
            ParticleSystem explosion = null;
            Transform explosionParticleSystem = gameObject.transform.Find("CFX_Explosion_B_Smoke+Text");
            if (explosionParticleSystem != null)
                explosion = explosionParticleSystem.GetComponent<ParticleSystem>();

            if (hasExploded) return;

            // Check for any collision with Shootable layer (player or environment)
            Collider[] directHits = Physics.OverlapSphere(transform.position, directHitRadius, mask);
            bool didDirectHit = false;
            PlayerHealth directPlayer = null;
            foreach (Collider col in directHits)
            {
                PlayerHealth playerHealth = col.GetComponent<PlayerHealth>();
                if (playerHealth != null && !playerHealth.isDead)
                {
                    didDirectHit = true;
                    directPlayer = playerHealth;
                    break;
                }
            }
            // If any collision (player or environment), explode
            if (directHits.Length > 0)
            {
                hasExploded = true;
                if (impactCue) AudioSource.PlayClipAtPoint(impactCue, transform.position, .65f);
                if (explosion != null)
                {
                    explosion.transform.parent = null; // Detach from rocket
                    explosion.transform.position = transform.position;
                    explosion.Stop();
                    explosion.Clear();
                    explosion.Play();
                    Destroy(explosion.gameObject, explosion.main.duration);
                }
                var mesh = GetComponent<MeshRenderer>();
                if (mesh != null) mesh.enabled = false;
                speed = 0f;
                // Case 1: Direct hit to player
                if (didDirectHit && directPlayer != null)
                {
                    directPlayer.TakeDamage(directHitDamage);
                }
                // Area of effect damage (case 1 and 2)
                Collider[] areaHits = Physics.OverlapSphere(transform.position, explosionRadius, mask);
                var damaged = new HashSet<int>();
                if (didDirectHit && directPlayer != null)
                    damaged.Add(directPlayer.GetInstanceID());
                foreach (Collider areaCol in areaHits)
                {
                    PlayerHealth areaPH = areaCol.GetComponent<PlayerHealth>();
                    if (areaPH != null && !areaPH.isDead && !damaged.Contains(areaPH.GetInstanceID()))
                    {
                        areaPH.TakeDamage(areaDamage);
                        damaged.Add(areaPH.GetInstanceID());
                    }
                }
                Destroy(gameObject, 0.1f);
                hit = true;
                collided = true;
                return;
            }
            // Case 3: No hit at all, rocket keeps flying
        }

    }
    // Update is called once per frame
    void FixedUpdate()
    {
        if (hit) return;
        float distance = speed*speed*Time.fixedDeltaTime;
        var vortex = Tornado.Intercept(transform.position,
            transform.forward * (titanRound ? Mathf.Min(remaining,distance) : distance));
        if (vortex)
        {
            hit = true;
            if (blastMark) Destroy(blastMark);
            vortex.Consume(transform);
            return;
        }
        if (titanRound)
        {
            FlyTitanRocket();
            return;
        }
        bulletMovement.Set(0f, 0f, speed);
        transform.Translate(bulletMovement * speed * Time.deltaTime);
        attack();
    }
}

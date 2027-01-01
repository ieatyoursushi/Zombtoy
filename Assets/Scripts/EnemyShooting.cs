using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
public class EnemyShooting : MonoBehaviour {
    public GameObject Projectile;
    public Transform shootPoint;
    public float cooldown;
    PlayerHealth playerHealth;
    public range Range;
    public NavMeshAgent navMeshAgent;
    public GameObject Player;
    EnemyHealth enemyHealth;
    public AudioSource FireballSound;
    public AudioSource FireballSound2;
    public AudioSource[] spawnSounds;
    public AudioSource[] Dialogues;
    int spawnSoundProbability;
    int DialogueProbabillity;
    Light lights;
    public ParticleSystem explosionShield;
    // Use this for initialization
    private void Awake()
    {
        enemyHealth = GetComponent<EnemyHealth>();
        lights = GetComponent<Light>();
    }
    void Start () {
        InvokeRepeating("shoot", 1f, cooldown);
        playerHealth = GameObject.Find("Player").GetComponent<PlayerHealth>();
        Player = GameObject.Find("Player");
        spawnSoundProbability = Random.Range(0, 100);
        if(spawnSoundProbability > 50)
        {
            spawnSounds[0].Play();
        }
        else if(spawnSoundProbability <= 50)
        {
            spawnSounds[1].Play();
        }
        explosionShield.Stop();
        lights.range = 0;
        lights.intensity = 0;
	}
 
    // Update is called once per frame
    bool CanReach()
    {
        var turret = enemyHealth.Turret;
        if (!turret) return Range.inRange;
        var sphere = Range.GetComponent<SphereCollider>();
        float radius = sphere ? sphere.radius * Mathf.Abs(sphere.transform.lossyScale.x) : 7;
        return (turret.transform.position - transform.position).sqrMagnitude <= radius*radius;
    }

    void Aim()
    {
        var aim = enemyHealth.AimPoint - shootPoint.position;
        aim.y = 0;
        if (aim.sqrMagnitude > .001f) shootPoint.rotation = Quaternion.LookRotation(aim);
    }

    void Update () {
        if(!CanReach())
        {
            if (navMeshAgent != null && navMeshAgent.enabled)
            {
                enemyHealth.SetMoveSpeed(4f);
            }
        }
        else Aim();

        if(!explosionShield.isPlaying)
        {
            lights.range = Mathf.Lerp(0, 10, .2f * Time.deltaTime);
            lights.intensity = Mathf.Lerp(0, 2, 0.1f * Time.deltaTime);
            
        } else
        {
            lights.range = Mathf.Lerp(10, 0, .2f * Time.deltaTime);
            lights.intensity = Mathf.Lerp(2, 0, 0.2f * Time.deltaTime);
        }
	}
    void shoot()
    {
         
        if (!playerHealth.isDead && CanReach() && enemyHealth.CanAttack)
        {
            Zombtoy.Arena.ArenaRun.Attack();
            Aim();
            Instantiate(Projectile, shootPoint.position, shootPoint.rotation);
            if (navMeshAgent != null && navMeshAgent.enabled)
            {
                enemyHealth.SetMoveSpeed(2f);
            }
            FireballSound.Play();
            FireballSound2.Play();
            Dialogue();
            explosionShield.Play();
        } else
        {
            explosionShield.Stop();
        }
    }
    void Dialogue()
    {
        DialogueProbabillity = Random.Range(0, 100);
        if (DialogueProbabillity <= 6)
        {
            Dialogues[0].Play();
        }
        else if (DialogueProbabillity > 6 && DialogueProbabillity <= 12)
        {
            Dialogues[1].Play();
        }
        else if (DialogueProbabillity > 12 && DialogueProbabillity <= 18)
        {
            Dialogues[2].Play();
        }
        else if (DialogueProbabillity > 18 && DialogueProbabillity <= 24)
        {
            Dialogues[3].Play();
        }

    }
}

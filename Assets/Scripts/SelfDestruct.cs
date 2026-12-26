using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
public class SelfDestruct : MonoBehaviour, IBlast {
    public ParticleSystem explodeParticles;
    public GameObject explosionParticles;
    public EnemyHealth enemyHealth;
    bool exploded;
    public int BlaseDamage;
    private int MaxBlastDamage;
    public AudioSource BlastAudio;
    float timer;
    bool isIgniting;
    AudioSource block;
    public float ignite = 1.8f;
    // Use this for initialization
 
    void Start () {
        explodeParticles.Pause();
        explosionParticles.SetActive(false);
        enemyHealth = GetComponent<EnemyHealth>();
        timer = ignite;
        BlastAudio = GameObject.Find("BlastAudio").GetComponent<AudioSource>();
        block = GameObject.Find("block").GetComponent<AudioSource>();
	}
	
	// Update is called once per frame
	void FixedUpdate () {
		if(isIgniting)
        {
            timer -= Time.deltaTime;
        }
 
	}
    public void Explode()
    {
        if (enemyHealth == null || !enemyHealth.CanAttack || exploded) return;
        Zombtoy.Arena.ArenaRun.Attack();
        exploded = true;
        ExplosionShake.Emit(transform.position, .12f);
        
        PlayerHealth playerHealth = GameObject.Find("Player").GetComponent<PlayerHealth>();
        Collider[] ExplodeRadius = Physics.OverlapSphere(transform.position, 3f);
        Collider[] DeadlyExplosionRadius = Physics.OverlapSphere(transform.position, 1f);
      
        foreach (Collider col in ExplodeRadius)
        {
            EnemyHealth eenemyHealth = col.GetComponent<EnemyHealth>();
            if(playerHealth != null && !enemyHealth.isDead && !enemyHealth.GetAttribute("blast_immunity"))
            {
                explosionParticles.SetActive(true);
                playerHealth.TakeDamage(BlaseDamage, gameObject);
                 
                explodeParticles.Play();
                BlastAudio.Play();
                enemyHealth.TakeDamage(10000, transform.position, this);
            }else if (eenemyHealth != null)
            {
                if(eenemyHealth.GetAttribute("blast_immunity"))
                {
                    block.Play();
                }
            }
            if (eenemyHealth != null && !eenemyHealth.GetAttribute("blast_immunity"))
            {
                eenemyHealth.TakeDamage((int)(BlaseDamage/6), transform.position, this);
            }
        }
        /*
        foreach(Collider col in DeadlyExplosionRadius)
        {
            if (playerHealth != null && !enemyHealth.isDead )
            {
                playerHealth.TakeDamage(MaxBlastDamage);
 
                 
                explodeParticles.Play();
                BlastAudio.Play();
            }
        }
        */
    }

    // Contact can begin during grace. Retry while the player stays in range.
    private void OnTriggerStay(Collider col)
    {
        if (!exploded && col.gameObject.name == "Player") Explode();
    }

    private void OnTriggerEnter(Collider col)
    {
        if(col.gameObject.name == "Player")
        {
            Explode();
        }
    }
 
}

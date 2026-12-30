using UnityEngine;
using System.Collections;

public class EnemyAttack : MonoBehaviour
{
    public float timeBetweenAttacks = 0.5f;
    public int attackDamage = 10;
    [SerializeField] private EnemyHealth enemyHealth;

    Animator anim;
    EnemyMovement movement;
    float turretReach;
    [SerializeField] private GameObject player;
    [SerializeField] private PlayerHealth playerHealth;
    //EnemyHealth enemyHealth;
    bool playerInRange;
    float timer;

    void Awake ()
    {
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        }
        if (playerHealth == null && player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
        }
        if (anim == null)
        {
            anim = GetComponent<Animator>();
        }
        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>();
        }
    }

    private void Start()
    {
        movement = GetComponent<EnemyMovement>();
        var reach = GetComponent<SphereCollider>();
        turretReach = reach ? reach.radius * Mathf.Abs(transform.lossyScale.x) : .9f;
        if(enemyHealth == null)
        {
            enemyHealth = GetComponentInParent<EnemyHealth>();
        }
        if(anim == null)
        {
            anim = GetComponentInParent<Animator>();
        }
    }
    void OnTriggerEnter (Collider other)
    {
        if(other.gameObject == player)
        {
            // A fresh entry into the Titan's wide melee trigger gives time to break contact.
            if (enemyHealth && enemyHealth.sizeClass == EnemyHealth.Weight.Titan)
                timer = Mathf.Min(timer, timeBetweenAttacks - .4f);
            playerInRange = true;
        }
    }


    void OnTriggerExit (Collider other)
    {
        if(other.gameObject == player)
        {
            playerInRange = false;
        }
    }


    void Update ()
    {
        timer += Time.deltaTime;

        if (timer >= timeBetweenAttacks && enemyHealth && enemyHealth.CanAttack)
        {
            var turret = movement && movement.isActiveAndEnabled ? movement.Turret : null;
            if (turret)
            {
                var offset = Vector3.ProjectOnPlane(turret.transform.position - transform.position, Vector3.up);
                if (offset.sqrMagnitude <= turretReach * turretReach)
                {
                    timer = 0;
                    turret.Hit(attackDamage);
                    Zombtoy.Arena.ArenaRun.Attack();
                }
            }
            else if (playerInRange) Attack();
        }

    if(playerHealth != null && playerHealth.currentHealth <= 0)
        {
            anim.SetTrigger ("PlayerDead");
        }
    }


    void Attack ()
    {
        timer = 0f;

    if(playerHealth != null && playerHealth.currentHealth > 0)
        {
            Zombtoy.Arena.ArenaRun.Attack();
            playerHealth.TakeDamage (attackDamage);
        }
    }
}

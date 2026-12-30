using UnityEngine;
using System.Collections;
public class EnemyMovement : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private UnityEngine.AI.NavMeshAgent nav;

    void Awake()
    {
        if (player == null)
        {
            var pGo = GameObject.FindGameObjectWithTag("Player");
            if (pGo != null) player = pGo.transform;
        }
        if (playerHealth == null && player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
        }
        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>();
        }
        titan = GetComponent<EnemyTargetShooting>();
        if (nav == null)
        {
            nav = GetComponent<UnityEngine.AI.NavMeshAgent>();
        }
    }


    EnemyTargetShooting titan;

    public SpellTurret Turret { get; private set; }

    void Update ()
    {
        if (enemyHealth != null && playerHealth != null && nav != null && player != null)
        {
            if (enemyHealth.currentHealth > 0 && playerHealth.currentHealth > 0)
            {
                if (titan && titan.Braced) return;
                // Only set destination if NavMeshAgent is enabled and on NavMesh
                Turret = null;
                if (nav.enabled && nav.isOnNavMesh)
                {
                    Turret = enemyHealth.sizeClass == EnemyHealth.Weight.Titan ? null :
                        SpellTurret.CloserTarget(transform.position, player.position);
                    nav.SetDestination(Turret ? Turret.transform.position : player.position);
                }
            }
            else
            {
                nav.enabled = false;
            }
        }
        else if (nav != null)
        {
            nav.enabled = false;
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Tornado : MonoBehaviour {
    // Helper: returns true if the transform or any ancestor is named "Environment"
    private bool IsUnderEnvironment(Transform t)
    {
        while (t != null)
        {
            if (t.name == "Environment") return true;
            t = t.parent;
        }
        return false;
    }
    bool inTornado = false;
    // Toggle for new pull effect (set to false to disable)
    public bool pullEnemies = true;
    // Track enemies being pulled by this tornado
    private HashSet<GameObject> pulledEnemies = new HashSet<GameObject>();
    public GameObject coll;
    public float lifespan;
    public float speed = 4f;
    public bool inZone;
    public int damageDrain;
    public float pullStrength = 15f; // Adjustable pull force
    GameObject fireBall;
	// Use this for initialization
	void Start () {
        InvokeRepeating("Twist", 0.1f, 0.20f);
        Destroy(gameObject, lifespan);
        GetComponent<AudioSource>().Play();
	}
	
	// Update is called once per frame
	void Update () {
        transform.Translate(new Vector3(0, 0, speed * Time.deltaTime));
        if(inZone && fireBall != null)
        {
            Vector3 lookDirection = transform.position - fireBall.transform.position;
            lookDirection.y = 0f;
            fireBall.transform.localRotation = Quaternion.LookRotation(lookDirection);
        }else
        {

        }
	}
    private void OnTriggerEnter(Collider col)
    {
        // ignore any environmental colliders (designer parent object named "Environment")
        if (IsUnderEnvironment(col.transform)) return;

        EnemyProjectile enemyProjectile = col.GetComponent<EnemyProjectile>();
        fireBall = col.gameObject;
        if (enemyProjectile != null) {
            enemyProjectile.speed = 2.7f;
            inZone = true;
        }
        
        // Only the body counts. A separate proximity trigger can enter and leave first.
        if (pullEnemies && col is CapsuleCollider && col.TryGetComponent<EnemyHealth>(out var health)
            && !health.isDead && health.startingHealth <= 200 && pulledEnemies.Add(col.gameObject))
        {
            if (!col.TryGetComponent<TornadoPull>(out var pull)) pull = col.gameObject.AddComponent<TornadoPull>();
            pull.Enter();
        }
    }
    private void OnTriggerExit(Collider col)
    {
        // ignore environment colliders
        if (IsUnderEnvironment(col.transform)) return;

        EnemyProjectile enemyProjectile = col.GetComponent<EnemyProjectile>();
        if (enemyProjectile != null)
        {
            enemyProjectile.speed = 3.8f;
            inZone = false;
        }

        if (col is CapsuleCollider && pulledEnemies.Remove(col.gameObject) &&
            col.TryGetComponent<TornadoPull>(out var pull)) pull.Exit();
    }
    void Twist()
    {
        LayerMask mask = LayerMask.GetMask("Shootable");
        Collider[] enemies = Physics.OverlapSphere(transform.position, 4f, mask);
        foreach(Collider col in enemies)
        {
            // skip environment objects
            if (IsUnderEnvironment(col.transform)) continue;

            EnemyHealth enemyHealth = col.GetComponent<EnemyHealth>();
            if (enemyHealth != null)
            {
                // Always deal damage to all enemies
                enemyHealth.TakeDamage(damageDrain, col.transform.position, this);
                enemyHealth.SlowEffect_Duration(0.3f);
                enemyHealth.SlowEffect(0.2f);
            }
        }
        
        // Apply pull forces to tracked enemies
        if (pullEnemies)
        {
            foreach(GameObject enemy in new List<GameObject>(pulledEnemies))
            {
                if (enemy != null)
                {
                    // do not affect environment objects
                    if (IsUnderEnvironment(enemy.transform)) continue;
                    ApplyPullForce(enemy, pullStrength);
                }
            }
        }
        
        Collider[] ndSphere = Physics.OverlapSphere(transform.position, 10f, mask);
        foreach(Collider col in ndSphere)
        {
            if (IsUnderEnvironment(col.transform)) continue;

            EnemyHealth enemyHealth = col.GetComponent<EnemyHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(2, col.transform.position, this);
            }
        }
    }
    
    private void ApplyPullForce(GameObject enemy, float pullStrength)
    {
        Rigidbody rb = enemy.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Vector3 pullDir = (transform.position - enemy.transform.position).normalized;
            rb.AddForce(pullDir * pullStrength, ForceMode.Acceleration);
        }
    }
    
    void OnDestroy()
    {
        foreach (var enemy in pulledEnemies)
            if (enemy && enemy.TryGetComponent<TornadoPull>(out var pull)) pull.Exit();
        pulledEnemies.Clear();
    }
}
public class Vornado : MonoBehaviour 
{
     
}

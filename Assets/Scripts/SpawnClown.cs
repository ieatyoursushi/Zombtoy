using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

public class SpawnClown : MonoBehaviour {
    public EnemyHealth enemyHealth;
    public Transform ClownSpawnPoint;
    public GameObject MiniClown;
    public bool spawned;
    public AudioSource SpawnSound;
    [SerializeField]
    private int clownsSpawned = 1;
    private float spawnProbabillity;
    public AnimationCurve animationCurve;

    // A managed site contributes one immutable draw. Only legacy scenes
    // schedule their own callbacks. Both sites belong to one death event.
    internal int SplitCount { get; private set; }
    bool managed;
    internal void PrepareSplit(System.Random rng)
    {
        managed = true;
        SplitCount = clownsSpawned + (rng.Next(100) <= 15 ? 1 : 0);
    }
 
	// Use this for initialization
	void Start () {
        if (managed) return;
         if(GameObject.Find("PoofSound") != null)
        {
            SpawnSound = GameObject.Find("PoofSound").GetComponent<AudioSource>();
        }
        spawnProbabillity = Random.Range(0, 100);
        if(spawnProbabillity <= 15)
        {
            clownsSpawned++;
        }
	}
	
	// Update is called once per frame
    void Update () {
        if (managed) return;
        ClownSpawnPoint.position = new Vector3(ClownSpawnPoint.position.x, 0, ClownSpawnPoint.position.z);
        if (enemyHealth.isDead)
        {
            Invoke("Spawn", 1f);
        }
         
    }
    void Spawn()
    {
        if (enemyHealth.isDead && !spawned)
        {
            for (int i = 0; i < clownsSpawned; i++)
            {
                GameObject miniClown = Instantiate(MiniClown, ClownSpawnPoint) as GameObject;
                miniClown.transform.parent = null;
                // Ensure newly-created enemies are registered with the central system.
                // Normally the enemy prefab's EnemyHealth.Awake will call GameEvents.EnemySpawned(gameObject).
                // If the prefab lacks EnemyHealth for some reason, register it here as a fallback.
                var eh = miniClown.GetComponent<EnemyHealth>();
                if (eh == null)
                {
                    // Attach transient registration so the spawned object is tracked and cleaned up properly
                    miniClown.AddComponent<TransientEnemyRegistration>();
                }
            }
            spawned = true;
            SpawnSound.Play();
        }
    }
}

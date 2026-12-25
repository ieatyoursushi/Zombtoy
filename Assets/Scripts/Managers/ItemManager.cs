using UnityEngine;
using System.Collections.Generic;
public class ItemManager : MonoBehaviour
{
    public PlayerHealth playerHealth;
    public GameObject item;
    public float spawnTime;
    public Transform[] spawnPoints;
    public int SpawnPointMax;
    float RealSpawnTime;
    public float MaximumItemNumber;
    public float ItemAmount;
    public Collider[] colliders;
    public List<Transform> SpawnPointsList = new List<Transform>();
    void Start()
    {
        //checks the entire array and adds those possible spawnpoints to the spawnpoints list.
        for(int i = 0; i < spawnPoints.Length;  i++)
        {
            SpawnPointsList.Add(spawnPoints[i]);
        }
        RealSpawnTime = Random.Range(spawnTime, spawnTime * 3);
        InvokeRepeating("Spawn", 10, RealSpawnTime);
        if (item.scene.IsValid()) item.SetActive(true);
    }
    void Spawn()
    {
        if (playerHealth.currentHealth <= 0 || ItemAmount >= MaximumItemNumber || SpawnPointsList.Count == 0)
            return;

        int index = Random.Range(0, SpawnPointsList.Count);
        var point = SpawnPointsList[index];
        var spawned = Instantiate(item, point.position, point.rotation);
        if (spawned.TryGetComponent<AmmoItem>(out var pickup))
        {
            pickup.itemManager = this;
            pickup.gameObjectSpawnPoint = point;
        }
        else if (spawned.TryGetComponent<ManaItem>(out var mana))
        {
            mana.owner = this;
            mana.point = point;
        }
        else if (spawned.TryGetComponent<HealthPotion>(out var potion))
            potion.gameObjectSpawnPoint = point;

        ItemAmount++;
        SpawnPointsList.RemoveAt(index);
    }
}

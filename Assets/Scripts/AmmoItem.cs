using UnityEngine;

public class AmmoItem : MonoBehaviour
{
    public AudioSource ammoPickup;
    public ItemManager itemManager;
    public Transform gameObjectSpawnPoint;
    bool collected;

    void Start()
    {
        if (!ammoPickup) ammoPickup = GameObject.Find("AmmoSound")?.GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected || !other.CompareTag("Player")) return;
        var player = other.GetComponentInParent<PlayerHealth>();
        if (!player || player.isDead) return;
        collected = true;

        if (player.TryGetComponent<WeaponInventory>(out var inventory))
            inventory.Refill();
        else
        {
            // The legacy first-person player carries inactive magazines under the rig.
            foreach (var magazine in player.GetComponentsInChildren<Ammo>(true))
                magazine.Refill();
        }

        if (ammoPickup) ammoPickup.Play();
        ScoreManager.Instance.AddScore(1);
        if (itemManager)
        {
            itemManager.ItemAmount--;
            if (gameObjectSpawnPoint) itemManager.SpawnPointsList.Add(gameObjectSpawnPoint);
        }
        Destroy(gameObject);
    }

    void Update() => transform.Rotate(0f, 100f * Time.deltaTime, 0f, Space.Self);
}

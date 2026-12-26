using UnityEngine;

public sealed class ManaItem : MonoBehaviour
{
    public AudioClip pickup;
    [Min(1)] public int amount = 25;
    [System.NonSerialized] public ItemManager owner;
    [System.NonSerialized] public Transform point;
    bool consumed;

    void OnTriggerEnter(Collider other)
    {
        if (consumed || !other.CompareTag("Player")) return;
        var spells = other.GetComponentInParent<SpellBook>();
        if (!spells || !spells.enabled || spells.Mana >= 100) return;
        consumed = true;
        spells.Restore(amount);
        spells.PlayCue(pickup);
        if (owner)
        {
            owner.ItemAmount--;
            if (point) owner.SpawnPointsList.Add(point);
        }
        Destroy(gameObject);
    }

    void Update() => transform.Rotate(0, 72 * Time.deltaTime, 0);
}

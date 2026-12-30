using UnityEngine;

public sealed class ManaItem : MonoBehaviour
{
    public AudioClip pickup;
    [Min(1)] public int amount = 250;
    [System.NonSerialized] public ItemManager owner;
    [System.NonSerialized] public Transform point;
    bool consumed;

    void OnTriggerEnter(Collider other) => TryCollect(other);
    // The player may have arrived full, or before the spell book initialized.
    void OnTriggerStay(Collider other) => TryCollect(other);

    void TryCollect(Collider other)
    {
        if (consumed) return;
        var spells = other.GetComponentInParent<SpellBook>();
        if (!spells || !spells.isActiveAndEnabled || !spells.TryGetComponent<PlayerHealth>(out var player) ||
            player.isDead || spells.Mana >= SpellBook.MaxMana) return;
        consumed = true;
        spells.Restore(amount);
        ScoreManager.Instance.AddScore(2);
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

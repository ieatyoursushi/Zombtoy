using UnityEngine;

// Shared tuning only. A fresh scene owns the ammo, draw progress and firing clock.
[CreateAssetMenu(menuName = "Zombtoy/Weapon definition")]
public sealed class WeaponDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    public string archetype;
    public Sprite icon;
    public Ammo prefab;

    [Header("Magazine")]
    [Min(1)] public int magazine = 1;
    [Min(0)] public int startingReserve;
    [Min(0)] public int maxReserve;
    [Min(0.01f)] public float reloadSeconds = 2;
    [Min(0.01f)] public float shotInterval = 0.25f;

    [Header("Draw")]
    public AnimationClip drawClip;
    public bool overrideDrawTime;
    [Tooltip("Used for a missing clip or a manual override.")]
    [Min(0)] public float drawSeconds = 0.2f;
    public AudioClip drawSound;
    [Range(0, 1)] public float drawVolume = 1;

    public float DrawDuration => drawClip && !overrideDrawTime ? drawClip.length : drawSeconds;

    public bool IsValid => !string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(displayName)
        && prefab && HasFiringAction() && magazine > 0
        && startingReserve >= 0 && maxReserve >= startingReserve
        && reloadSeconds > 0 && shotInterval > 0 && drawSeconds >= 0;

    bool HasFiringAction()
    {
        var actions = prefab.GetComponents<IWeaponFire>();
        return actions.Length == 1 && actions[0].IsConfigured;
    }
}

// Each firing action has already paid for exactly one round, including multi-ray shots.
public interface IWeaponFire
{
    bool IsConfigured { get; }
    void Fire();
}

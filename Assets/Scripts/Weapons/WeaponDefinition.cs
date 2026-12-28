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
    [Tooltip("Visual-only model shared with the Armory, with its origin at the grip.")]
    public GameObject model;
    public Vector3 muzzleOffset;
    [Min(0)] public float recoil = .06f;
    public GameObject flashPrefab;
    [Min(0)] public int directDamage;
    public Color flashColor = Color.yellow;

    [Header("Handling")]
    [Tooltip("Weight affects walking and sprinting. 1 = base, 0.8 = 20% slower, 1.15 = 15% faster.")]
    [Range(.5f, 1.5f)] public float movementScale = 1;
    public enum Supply { Magazine, TotalRounds, Unlimited }
    public Supply supply;
    public bool continuous;
    [Min(0)] public float reach;
    [Range(0,180)] public float arc;
    [Min(0)] public int burnDamage;

    [Header("Pellet pattern")]
    [Min(1)] public int pelletCount = 9;
    [Min(1)] public int pelletDamage = 20;
    [Min(.1f)] public float pelletSpeed = 19;
    [Range(0, 90)] public float spreadDegrees = 34;
    [Min(.1f)] public float pelletRange = 8;
    [Range(1, 3)] public int penetration = 3;
    [Range(0, 1)] public float damageRetention = .5f;


    [Header("Magazine")]
    public bool singleRoundReload;
    [Min(1)] public int magazine = 1;
    [Tooltip("Reserve rounds per pickup. Zero uses the magazine size.")]
    [Min(0)] public int pickupRounds;
    public int PickupRounds => pickupRounds > 0 ? pickupRounds : magazine;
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

// Marker for damage dealt by the arena player, including delayed and detached hits.
public interface IPlayerDamage { }

// Each firing action has already paid for exactly one round, including multi-ray shots.
public interface IWeaponFire : IPlayerDamage
{
    bool IsConfigured { get; }
    void Fire(WeaponDefinition weapon);
}

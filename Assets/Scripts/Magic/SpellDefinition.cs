using UnityEngine;

public enum SpellEffect { Vortex, Chain, Shield, Dash, Grenade, Turret }

[CreateAssetMenu(menuName = "Zombtoy/Spell")]
public sealed class SpellDefinition : ScriptableObject
{
    public string id, displayName;
    [TextArea] public string description;
    public GameObject prefab;
    public Sprite icon;
    public AudioClip castSound, accent;
    [Range(0,SpellBook.MaxMana)] public int cost;
    [Min(0)] public float cooldown;
    public SpellEffect effect;
    public Material arcMaterial;
    [Min(.01f)] public float visualScale = 1;
    [Min(0)] public float range;
    [Min(0)] public int damage;
    [Header("Chain Lightning")]
    [Min(1)] public int targets = 5;
    [Min(.1f)] public float jumpRange = 4;
    [Range(0, 1)] public float retention = .75f;
    [Min(.1f)] public float stunSeconds = 2.25f;
    [Range(0, 1)] public float giantStun = .5f, titanStun = .2f;
    [Header("Tornado")]
    [Min(0)] public float manaPerHit = 6;
    [Min(0)] public int manaCap = 150;
    [Min(0)] public float giantDrag = 1.6f, titanDrag = .65f;
    [Header("Grenade")]
    [Min(.1f)] public float blastRadius = 3.6f;
    public GameObject explosion;
    public AudioClip detonation;
    [Header("Turret")]
    [Min(1)] public int turretHealth = 100;
    [Min(1)] public float turretReach = 8;
    [Min(.1f)] public float shotInterval = .45f;
    public AudioClip shotSound;
    [Header("Fire Shield")]
    public Shader dome;
    public GameObject emberPrefab;
    [Min(.1f)] public float trailSeconds = 2.5f;
    [Min(1)] public int burnTick = 9;
    [Min(0)] public float duration = 6;
    [Range(0,1)] public float reduction = .5f;
}

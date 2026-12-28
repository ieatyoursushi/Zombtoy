using UnityEngine;

[RequireComponent(typeof(AudioSource), typeof(LineRenderer))]
public sealed class PrecisionFire : MonoBehaviour, IWeaponFire
{
    public bool IsConfigured => enabled && GetComponent<LineRenderer>().sharedMaterial;
    public bool pierceWalls = true;
    LineRenderer laser;
    WeaponInventory owner;
    Ammo supply;
    float flashUntil;

    void Awake()
    {
        owner = GetComponentInParent<WeaponInventory>();
        supply = GetComponent<Ammo>();
        laser = GetComponent<LineRenderer>();
        laser.useWorldSpace = true;
        laser.positionCount = 2;
        laser.numCapVertices = 5;
    }

    EnemyHealth Aim(WeaponDefinition weapon, bool flash)
    {
        var origin = transform.position - transform.forward * weapon.muzzleOffset.z;
        var target = ArenaAim.Trace(origin, transform.forward, weapon.reach, out var end, pierceWalls);
        laser.enabled = true;
        laser.SetPosition(0, Vector3.Distance(end, origin) < weapon.muzzleOffset.z ? origin : transform.position);
        laser.SetPosition(1, end);
        laser.startWidth = flash ? .085f : .018f;
        laser.endWidth = flash ? .08f : target ? .073f : .02f;
        laser.startColor = flash ? Color.white : new Color(.16f, .95f, 1, .55f);
        laser.endColor = flash ? Color.white : target ? new Color(.38f,1,.21f) : new Color(.2f,.76f,1,.25f);
        return target;
    }

    void LateUpdate()
    {
        if (Time.time < flashUntil) return;
        if (!owner || owner.Drawing || !supply.CanShoot()) { laser.enabled = false; return; }
        Aim(owner.DefinitionAt(owner.ActiveIndex), false);
    }

    void OnDisable() { if (laser) laser.enabled = false; flashUntil = 0; }

    public void Fire(WeaponDefinition weapon)
    {
        var enemy = Aim(weapon, true);
        if (enemy) enemy.TakeDamage(weapon.directDamage, laser.GetPosition(1), this);
        flashUntil = Time.time + .09f;
        GetComponent<AudioSource>().Play();
    }
}

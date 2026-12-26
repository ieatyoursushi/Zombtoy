using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class ProjectileFire : MonoBehaviour, IWeaponFire
{
    public GameObject projectile;
    public bool IsConfigured => enabled && projectile;

    public void Fire(WeaponDefinition weapon)
    {
        var shot = Instantiate(projectile, transform.position, transform.rotation);
        if (shot.TryGetComponent<Rocket>(out var rocket))
            rocket.LaunchFromGrip(weapon.directDamage, weapon.muzzleOffset.z);
        if (shot.TryGetComponent<IceBullet>(out var ice))
        {
            ice.DamagePerShot = weapon.directDamage;
            ice.barrel = weapon.muzzleOffset.z;
        }
        GetComponent<AudioSource>().Play();
    }
}

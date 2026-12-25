using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class ProjectileFire : MonoBehaviour, IWeaponFire
{
    public GameObject projectile;
    public bool IsConfigured => enabled && projectile;

    public void Fire()
    {
        Instantiate(projectile, transform.position, transform.rotation);
        GetComponent<AudioSource>().Play();
    }
}

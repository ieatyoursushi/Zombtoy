using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class PelletFire : MonoBehaviour, IWeaponFire
{
    public Pellet pellet;
    public GameObject shell;
    public bool IsConfigured => enabled && pellet;

    public void Fire(WeaponDefinition weapon)
    {
        GetComponent<AudioSource>().Play();
        int count = weapon.pelletCount;
        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0 : weapon.spreadDegrees * (i / (count - 1f) - .5f);
            var rotation = transform.rotation * Quaternion.Euler(0, angle, 0);
            var shot = Instantiate(pellet, transform.position, rotation);
            shot.Launch(weapon, transform.forward);
        }
    }

    public void Eject()
    {
        if (!shell) return;
        var casing = Instantiate(shell, transform.position - transform.forward * .63f, transform.rotation);
        casing.transform.localScale *= 1.8f;
        var body = casing.AddComponent<Rigidbody>();
        body.linearVelocity = transform.right * 1.8f + Vector3.up * 1.6f - transform.forward * .45f;
        body.angularVelocity = transform.right * 7 + transform.up * 5;
        Destroy(casing, .56f);
    }
}

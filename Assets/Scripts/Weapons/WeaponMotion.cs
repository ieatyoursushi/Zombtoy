using UnityEngine;

// The gameplay muzzle stays steady. Only the visual hierarchy tilts, pumps or recoils.
public sealed class WeaponMotion : MonoBehaviour
{
    WeaponDefinition definition;
    Ammo ammo;
    Transform grip, view, pump, power;
    PelletFire ejector;
    Light flash;
    GameObject burst;
    bool eject;
    float drawnAt = -100, firedAt = -100;
    public Transform Model => view;

    public void Initialize(WeaponDefinition weapon, Ammo magazine)
    {
        definition = weapon;
        ammo = magazine;
        grip = new GameObject("Draw").transform;
        grip.SetParent(transform, false);
        grip.localPosition = -weapon.muzzleOffset;
        view = Instantiate(weapon.model, grip, false).transform;
        pump = view.Find("Pump");
        power = view.Find("Power");
        ejector = GetComponent<PelletFire>();
        flash = new GameObject("Muzzle light").AddComponent<Light>();
        flash.transform.SetParent(transform, false);
        if (weapon.flashPrefab)
        {
            burst = Instantiate(weapon.flashPrefab, transform, false);
            burst.transform.localScale = Vector3.one * .46f;
            burst.transform.localRotation = Quaternion.Euler(0, 180, 0);
            burst.transform.localPosition = new Vector3(0, -.74f, .015f);
            burst.SetActive(false);
        }
        flash.color = weapon.flashColor;
        flash.range = 2.6f;
        flash.intensity = 3;
        flash.enabled = false;
    }

    public void Draw()
    {
        drawnAt = Time.time;
        LateUpdate();
    }

    public void Kick()
    {
        firedAt = Time.time;
        flash.enabled = !ammo.Unlimited;
        if (burst) burst.SetActive(true);
        eject = ejector;
    }

    void OnDisable()
    {
        if (flash) flash.enabled = false;
        eject = false;
        firedAt = -100;
    }

    void LateUpdate()
    {
        float draw = definition.DrawDuration;
        float t = draw > 0 ? Mathf.Clamp01((Time.time - drawnAt) / draw) : 1;
        var clip = definition.drawClip;
        if (clip)
        {
            clip.SampleAnimation(grip.gameObject, clip.length * t);
            // Unity samples missing position channels as zero. Keep the grip at barrel height.
            var offset = -definition.muzzleOffset;
            offset.z = grip.localPosition.z;
            grip.localPosition = offset;
        }
        float age = Time.time - firedAt;
        flash.enabled = !ammo.Unlimited && age < .072f;
        if (burst && age > .055f && burst.activeSelf) burst.SetActive(false);
        float kick = Mathf.Clamp01(1 - age / .19f);
        float load = Mathf.Sin(ammo.ReloadProgress * Mathf.PI);
        view.localPosition = Vector3.back * (kick * definition.recoil + load * .07f);
        view.localRotation = Quaternion.Euler(-kick * definition.recoil * 105 + load * 22, 0, load * 37);
        if (ammo.Unlimited && age < .36f)
        {
            float swing = Mathf.SmoothStep(-65, 65, age / .16f);
            view.localRotation = Quaternion.Euler(-9, swing * (1 - Mathf.SmoothStep(0, 1, (age - .16f) / .2f)), 68 * kick);
        }
        if (pump) pump.localPosition = Vector3.back * (.14f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((age - .18f) / .39f)));
        if (eject && age >= .29f) { ejector.Eject(); eject = false; }
        if (power) power.localScale = Vector3.one * (1 + .19f * kick - .18f * load);
    }
}

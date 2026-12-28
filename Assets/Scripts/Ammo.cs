using UnityEngine;
using UnityEngine.UI;

public class Ammo : MonoBehaviour
{
    // Retain the existing serialized fields and shoot API for the legacy prefabs.
    public int ammo;
    public int Capacity;
    public int Max_Capacity;
    public float reload_Time;
    public int maxAmmo;
    public AudioSource reloadAudio;
    public Text ammoText;
    public float reloadTimer;
    public reloadCheck ReloadCheck;

    bool managed;
    int pickupRounds;
    public bool Unlimited { get; private set; }
    public bool SingleRound { get; private set; }
    float reloadEnds;
    public bool IsReloading => reloadEnds > 0;
    public float ReloadProgress => IsReloading ? Mathf.Clamp01(1 - (reloadEnds - Time.time) / reload_Time) : 0;

    public void Initialize(WeaponDefinition definition)
    {
        managed = true;
        pickupRounds = definition.PickupRounds;
        Unlimited = definition.supply == WeaponDefinition.Supply.Unlimited;
        SingleRound = definition.singleRoundReload;
        maxAmmo = ammo = definition.magazine;
        Capacity = definition.startingReserve;
        Max_Capacity = definition.maxReserve;
        reload_Time = definition.reloadSeconds;
        CancelReload();
    }

    void Awake()
    {
        if (!managed) maxAmmo = ammo;
    }

    public bool CanShoot() => Unlimited || ammo > 0 && (!IsReloading || SingleRound);
    public bool CanReload() => !Unlimited && !IsReloading && ammo < maxAmmo && Capacity > 0;

    public bool TryShoot(int ammoToUse = 1)
    {
        if (Unlimited) return ammoToUse > 0;
        if (ammoToUse < 1 || !CanShoot() || ammo < ammoToUse) return false;
        if (IsReloading) CancelReload();
        ammo -= ammoToUse;
        return true;
    }

    public void Refill()
    {
        if (Unlimited) return;
        // In Level3 a pickup can reach a legacy inactive object before its first Awake.
        int rounds = managed ? pickupRounds : maxAmmo > 0 ? maxAmmo : ammo;
        Capacity = Mathf.Min(Max_Capacity, Capacity + rounds);
    }

    public bool BeginReload()
    {
        if (!CanReload()) return false;
        reloadEnds = Time.time + reload_Time;
        if (ReloadCheck) ReloadCheck.reload = true;
        if (reloadAudio) reloadAudio.Play();
        return true;
    }

    public void CancelReload()
    {
        if (IsReloading && reloadAudio) reloadAudio.Stop();
        reloadEnds = 0;
        if (ReloadCheck) ReloadCheck.reload = false;
    }

    void OnDisable() => CancelReload();

    public void AdvanceReload()
    {
        if (!IsReloading || Time.time < reloadEnds) return;
        int rounds = SingleRound ? 1 : Mathf.Min(maxAmmo - ammo, Capacity);
        ammo += rounds;
        Capacity -= rounds;
        if (SingleRound && ammo < maxAmmo && Capacity > 0)
        {
            reloadEnds += reload_Time;
            if (reloadAudio) reloadAudio.Play();
            return;
        }
        reloadEnds = 0;
        if (ReloadCheck) ReloadCheck.reload = false;
    }

    // The old first-person scene owns its input and text here. Arena input belongs
    // to WeaponInventory so inactive magazines never poll keys or write the HUD.
    void Update()
    {
        if (managed || Time.timeScale == 0) return;
        AdvanceReload();
        if (ammo == 0 || Input.GetKeyDown(Keybinds.reloadBind)) BeginReload();
        if (ammoText) ammoText.text = ammo + "/" + Capacity;
    }
}

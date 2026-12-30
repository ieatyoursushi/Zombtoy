using System;
using UnityEngine;

[RequireComponent(typeof(PlayerHealth))]
public sealed class WeaponInventory : MonoBehaviour
{
    public int SlotCount => slots?.Length ?? loadout?.Length ?? 0;
    public float MovementScale => ActiveIndex < 0 ? 1 : DefinitionAt(ActiveIndex).movementScale;
    [Tooltip("Default positions. Leave unused slots empty. Each weapon ID can appear once.")]
    [SerializeField] WeaponDefinition[] loadout = new WeaponDefinition[4];
    [SerializeField] WeaponBar bar;

    sealed class Slot
    {
        public WeaponDefinition definition;
        public Ammo ammo;
        public IWeaponFire action;
        public AudioSource audio;
        public WeaponMotion motion;
        public float nextShot;
    }

    Slot[] slots;
    PlayerHealth health;
    float readyAt;
    bool aiming, waitForTriggerRelease;
    public void SetSpellAim(bool active)
    {
        aiming = active;
        if (ActiveIndex >= 0 && health && !health.isDead)
        {
            var ammo = AmmoAt(ActiveIndex);
            if (active) ammo.CancelReload();
            ammo.gameObject.SetActive(!active);
            if (bar) bar.SetVisible(!active);
        }
        if (!active) waitForTriggerRelease = true;
    }
    public int ActiveIndex { get; private set; } = -1;
    public bool IsConfigured => bar && bar.IsConfigured && ValidLoadout(loadout);
    public bool Drawing => Time.time < readyAt;
    public float DrawProgress => Drawing ? 1 - (readyAt - Time.time) / DefinitionAt(ActiveIndex).DrawDuration : 1;
    public WeaponDefinition DefinitionAt(int index) => slots[index]?.definition;
    public Ammo AmmoAt(int index) => slots[index]?.ammo;
    bool CanAct => isActiveAndEnabled && health && !health.isDead && Time.timeScale > 0 && !aiming;

    void Awake()
    {
        health = GetComponent<PlayerHealth>();
        // Only the arena player loads saved equipment. Inspector-only test rigs keep their slots.
        var catalog = EquipmentCatalog.Current;
        if (catalog && GetComponent<PlayerMovement>() &&
            (catalog.SlotCount != SlotCount || EquipmentCatalog.HasSave))
            loadout = catalog.Resolve(catalog.Read());
        if (!ValidLoadout(loadout))
        {
            Debug.LogError("Expected a nonempty loadout with unique, configured weapons.", this);
            enabled = false;
            return;
        }

        slots = new Slot[loadout.Length];
        for (int i = 0; i < SlotCount; i++)
        {
            var definition = loadout[i];
            if (!definition) continue;
            var ammo = Instantiate(definition.prefab, transform, false);
            ammo.name = definition.displayName;
            ammo.Initialize(definition);
            ammo.gameObject.SetActive(false);
            WeaponMotion motion = null;
            if (definition.model)
            {
                motion = ammo.gameObject.AddComponent<WeaponMotion>();
                motion.Initialize(definition, ammo);
            }
            slots[i] = new Slot
            {
                definition = definition, ammo = ammo, motion = motion,
                action = ammo.GetComponent<IWeaponFire>(), audio = ammo.GetComponent<AudioSource>()
            };
            if (ActiveIndex < 0) ActiveIndex = i;
        }
        slots[ActiveIndex].ammo.gameObject.SetActive(true);
        // Keep the scene-mounted flashlight and hide only the old fixed mesh.
        var original = transform.Find("Gun");
        if (original && original.TryGetComponent<Renderer>(out var mesh))
            mesh.enabled = false;
        if (bar && ArenaTouch.Mobile)
            gameObject.AddComponent<ArenaTouch>().Bind(this,bar);
        if (bar) bar.Bind(this);
    }

    public static bool ValidLoadout(WeaponDefinition[] entries)
    {
        if (entries == null || entries.Length < 4 || entries.Length > 6) return false;
        var ids = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            if (!entry) continue;
            if (!entry.IsValid || !ids.Add(entry.id)) return false;
        }
        return ids.Count > 0;
    }

    void OnEnable()
    {
        if (health) health.OnPlayerDeath += OnDeath;
    }

    void OnDisable()
    {
        if (health) health.OnPlayerDeath -= OnDeath;
        if (ActiveIndex >= 0 && AmmoAt(ActiveIndex)) AmmoAt(ActiveIndex).CancelReload();
    }

    void OnDeath()
    {
        if (ActiveIndex >= 0) AmmoAt(ActiveIndex).gameObject.SetActive(false);
        if (bar) bar.gameObject.SetActive(false);
        enabled = false;
    }

    public bool Equip(int index)
    {
        if (!CanAct || index < 0 || index >= SlotCount || index == ActiveIndex || slots[index] == null)
            return false;

        // Deactivation cancels reload and clears the outgoing shot effects.
        var previous = AmmoAt(ActiveIndex);
        previous.gameObject.SetActive(false);
        ActiveIndex = index;
        var slot = slots[index];
        slot.ammo.gameObject.SetActive(true);
        readyAt = Time.time + slot.definition.DrawDuration;
        if (slot.motion) slot.motion.Draw();
        if (slot.audio && slot.definition.drawSound)
            slot.audio.PlayOneShot(slot.definition.drawSound, slot.definition.drawVolume);
        return true;
    }

    public bool TryFire()
    {
        if (!CanAct || Drawing || waitForTriggerRelease) return false;
        var slot = slots[ActiveIndex];
        if (Time.time < slot.nextShot || !slot.ammo.TryShoot()) return false;
        // Carry sub-frame overshoot while holding a stream, without banking shots while idle.
        float delay = slot.definition.shotInterval;
        slot.nextShot = slot.definition.continuous
            ? (Time.time - slot.nextShot <= Time.deltaTime ? slot.nextShot : Time.time) + delay
            : Time.time + delay;
        slot.action.Fire(slot.definition);
        if (slot.motion) slot.motion.Kick();
        return true;
    }

    public bool TryReload()
    {
        if (!CanAct || Drawing) return false;
        var slot = slots[ActiveIndex];
        // A dry tube needs the pump cycle and the next insertion before firing again.
        if (slot.ammo.SingleRound && slot.ammo.ammo == 0 && Time.time < slot.nextShot) return false;
        return slot.ammo.BeginReload();
    }

    public void Refill()
    {
        foreach (var slot in slots) slot?.ammo.Refill();
    }

    public static string Binding(int index) => index switch
    {
        0 => Keybinds.slot1Bind,
        1 => Keybinds.slot2Bind,
        2 => Keybinds.slot3Bind,
        3 => Keybinds.slot4Bind,
        4 => Keybinds.extra5,
        5 => Keybinds.extra6,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    void Update()
    {
        if (!CanAct) return;
        AmmoAt(ActiveIndex).AdvanceReload();
        for (int i = 0; i < SlotCount; i++)
            if (Input.GetKeyDown(Binding(i))) Equip(i);
        if (Drawing) return;
        if (Input.GetKeyDown(Keybinds.reloadBind)) TryReload();
        bool firing = ArenaTouch.Current ? ArenaTouch.Current.Shooting : Input.GetButton("Fire1");
        if (!firing) waitForTriggerRelease = false;
        if (firing) TryFire();
        if (AmmoAt(ActiveIndex).ammo == 0) TryReload();
    }
}

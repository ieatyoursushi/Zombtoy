using UnityEngine;

// Slot clocks and the shared pool are owned by a single player for one run.
[DefaultExecutionOrder(-50), RequireComponent(typeof(PlayerHealth))]
public sealed class SpellBook : MonoBehaviour
{
    readonly float[] readyAt = new float[3];
    readonly SpellDefinition[] slots = new SpellDefinition[3];
    readonly KeyCode[] keys = { KeyCode.Mouse1, KeyCode.Q, KeyCode.E };
    PlayerHealth player;
    PlayerMovement movement;
    SpellActions actions;
    AudioSource sound;
    SpellTargeting targeting;
    int pending = -1, handledFrame = -1;
    public bool Aiming => pending >= 0;
    public bool BlocksWeapons => Aiming || handledFrame == Time.frameCount;
    public void PlayCue(AudioClip clip)
    {
        if (clip && sound) sound.PlayOneShot(clip, .58f);
    }
    EquipmentCatalog catalog;
    float lastTick = -1;
    public const int MaxMana = 1000;
    public float Mana { get; private set; }
    public SpellDefinition At(int i) => slots[i];
    public KeyCode Binding(int i) => keys[i];
    public float Remaining(int i) => Mathf.Max(0, readyAt[i] - Time.time);
    public bool Locked => player && player.Frozen;
    public void Drain(int amount) => Mana = Mathf.Max(0, Mana - Mathf.Max(0, amount));
    public bool Ready(int i) => !Locked && slots[i] && Mana >= slots[i].cost && Remaining(i) == 0;

    public void Initialize(EquipmentCatalog source, GameObject tank)
    {
        catalog = source;
        player = GetComponent<PlayerHealth>();
        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.outputAudioMixerGroup = GetComponent<AudioSource>()?.outputAudioMixerGroup;
        movement = GetComponent<PlayerMovement>();
        actions = gameObject.AddComponent<SpellActions>();
        targeting = gameObject.AddComponent<SpellTargeting>();
        var saved = source.Read();
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = source.FindSpell(saved.spells[i]);
            keys[i] = (KeyCode)saved.bindings[i];
        }
        tank.transform.parent.gameObject.AddComponent<SpellBar>().Bind(this, tank);
        player.OnPlayerDeath += EndRun;
    }

    void OnEnable() => EnemyHealth.Defeated += Award;
    void OnDisable()
    {
        EnemyHealth.Defeated -= Award;
        CancelAim();
    }
    void OnDestroy()
    {
        if (player) player.OnPlayerDeath -= EndRun;
    }
    void EndRun()
    {
        actions.enabled = false;
        enabled = false;
    }
    void Award(EnemyHealth target) => Restore(target.manaReward);

    public event System.Action<float> Collected;
    public void Restore(float amount, bool collected = true)
    {
        if (!player || player.isDead || amount <= 0) return;
        float before = Mana;
        Mana = Mathf.Min(MaxMana, Mana + amount);
        if (collected && Mana > before) Collected?.Invoke(Mana-before);
    }

    void Update()
    {
        if (!player || player.isDead) return;
        if (Aiming && (Locked || Time.timeScale <= 0)) CancelAim();
        if (Time.timeScale <= 0) return;
        // A first frame can include time spent loading the previous scene.
        float now = Time.timeSinceLevelLoad;
        if (lastTick >= 0) Restore(catalog.manaPerSecond * (now - lastTick), false);
        lastTick = now;
        if (Aiming)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(keys[pending]))
                CancelAim();
            else if (!ArenaTouch.Current && Input.GetMouseButtonDown(0) && targeting.TryCursor(out var offset))
                ConfirmAim(offset);
            return;
        }
        for (int i = 0; i < slots.Length; i++)
            if (Input.GetKeyDown(keys[i])) TryCast(i, movement ? movement.CursorOffset() : transform.forward);
    }

    public bool TryCast(int i, Vector3 aim)
    {
        if ((uint)i >= slots.Length || !isActiveAndEnabled || !player || player.isDead ||
            Time.timeScale <= 0 || !Ready(i)) return false;
        if (BlocksWeapons) return false;
        var spell = slots[i];
        if (spell.effect == SpellEffect.Grenade || spell.effect == SpellEffect.Turret)
        {
            pending = i;
            targeting.Begin(spell);
            return true;
        }
        return Commit(i, aim);
    }

    public bool ConfirmAim(Vector3 offset)
    {
        if (!Aiming || Locked || Time.timeScale <= 0 || !Ready(pending) ||
            !targeting.TryDestination(offset, out var location)) return false;
        int slot = pending;
        if (!Commit(slot, location - transform.position)) return false;
        CancelAim();
        return true;
    }

    public bool ConfirmTouch(Vector2 screen) =>
        Aiming && targeting.TryScreen(screen, out var offset) && ConfirmAim(offset);

    public void CancelAim()
    {
        if (!Aiming) return;
        pending = -1;
        handledFrame = Time.frameCount;
        targeting.End();
    }

    bool Commit(int i, Vector3 aim)
    {
        var spell = slots[i];
        Vector3 offset = aim;
        aim.y = 0;
        if (aim.sqrMagnitude < .001f) aim = transform.forward;
        Mana -= spell.cost;
        readyAt[i] = Time.time + spell.cooldown;
        if (!actions.Cast(spell, aim.normalized, aim.magnitude, offset + transform.position))
        {
            Restore(spell.cost, false);
            readyAt[i] = 0;
            return false;
        }
        PlayCue(spell.castSound);
        PlayCue(spell.accent);
        return true;
    }
}

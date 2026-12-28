// Run as Unity Pipeline script eval in a validation smoke session from Menu.
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using System.Linq;
using System.Threading.Tasks;

void Check(bool ok, string name)
{
    if (!ok) throw new System.Exception("M7.95 failed " + name);
    Debug.Log("[M7.95] " + name);
}
async Task Seconds(float duration)
{
    float end = Time.time + duration;
    while (Time.time < end) await Task.Yield();
}
async Task Open(string button, string scene)
{
    GameObject.Find(button).GetComponent<Button>().onClick.Invoke();
    for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != scene; i++) await Task.Yield();
    await Task.Yield();
    await Task.Yield();
    Check(SceneManager.GetActiveScene().name == scene, scene);
}
EnemyHealth Target(Vector3 position, bool mobile = false)
{
    var holder = new GameObject("Fixture");
    holder.SetActive(false);
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Zombunny.prefab");
    var actor = Object.Instantiate(prefab, position, Quaternion.identity, holder.transform);
    foreach (var behaviour in actor.GetComponents<Behaviour>())
        if (behaviour is AudioSource sound) sound.mute = true;
        else if (!(behaviour is EnemyHealth) && !(mobile && behaviour is NavMeshAgent)) behaviour.enabled = false;
    actor.GetComponent<Rigidbody>().isKinematic = true;
    actor.transform.SetParent(null, true);
    Object.Destroy(holder);
    Physics.SyncTransforms();
    var target = actor.GetComponent<EnemyHealth>();
    target.currentHealth = 600;
    return target;
}
Check(Application.isPlaying && SceneManager.GetActiveScene().name == "Menu" &&
    SessionState.GetBool("ZombtoyValidation.SmokeSession", false), "smoke session");
var catalog = EquipmentCatalog.Current;
var previous = catalog.Read();
var setup = catalog.Read();
setup.guns = new[] {"rocket-launcher", "sniper", "cryo-pistol", "shotgun", "machine-gun", "katana"};
setup.spells = new[] {"tornado", "chain", "dash"};
Check(catalog.Save(setup), "loadout");
try
{
    await Open("Button", "Menu 4");
    await Open("Isometric", "Level1");
    EnemyManager.Instance.enabled = false;
    var inv = Object.FindFirstObjectByType<WeaponInventory>();
    var player = inv.GetComponent<PlayerHealth>();
    var book = inv.GetComponent<SpellBook>();
    var bar = Object.FindFirstObjectByType<WeaponBar>();
    var track = bar.transform.Find("Window/Track");
    var counter = track.Find("Slot 1/Panel/Ammo").GetComponent<Text>();
    var ammo = inv.AmmoAt(0);
    var round = ammo.GetComponent<WeaponMotion>().Model.Find("Round");
    var socket = round.localPosition;
    Check(counter.text == "1 / 6" && round.gameObject.activeInHierarchy, "loaded HUD and mesh");
    book.Restore(1000);
    player.Freeze(.55f, 150, null);
    Check(book.Mana == 850 && !book.TryCast(0, Vector3.forward), "drain and cast lock");
    Check(inv.GetComponent<PlayerMovement>().EffectiveSpeed == 0, "frozen movement");
    Time.timeScale = 0;
    await Task.Yield();
    await Task.Yield();
    Check(player.Frozen && book.Mana == 850, "status paused");
    Time.timeScale = 1;
    await Seconds(.05f);
    Check(Object.FindFirstObjectByType<SpellBar>().GetComponentsInChildren<RectTransform>()
        .Count(x => x.name == "Frozen") == 3, "three red crosses");
    inv.GetComponent<PlayerMovement>().enabled = false;
    var body = inv.GetComponent<Rigidbody>();
    body.rotation = Quaternion.identity;
    await Seconds(.08f);
    var grip = ammo.transform.position - ammo.transform.forward * .95f;
    grip.y = inv.transform.position.y;
    var direct = Target(grip + Vector3.forward * 4, true);
    var center = direct.transform.position;
    var inner = Target(center + Vector3.right * 1.6f);
    var outer = Target(center + Vector3.right * 4);
    Check(player.Frozen && inv.TryFire() && ammo.ammo == 0, "fire during freeze");
    await Seconds(.08f);
    Check(!round.gameObject.activeSelf && counter.text == "0 / 6" && ammo.IsReloading, "automatic reload");
    await Seconds(.56f);
    Check(!player.Frozen && book.Ready(0) && round.gameObject.activeSelf && round.localPosition != socket, "thaw and insertion");
    Check(direct.currentHealth == 430 && inner.currentHealth == 480 && outer.currentHealth == 535,
        $"rocket tiers {direct.currentHealth}/{inner.currentHealth}/{outer.currentHealth}");
    Check(Vector3.Distance(center, direct.transform.position) > .5f && !inner.GetComponent<ImpactMotion>(), "direct-only knockback");
    foreach (var victim in new[]{direct, inner, outer}) Object.Destroy(victim.gameObject);
    Check(inv.Equip(1) && !ammo.IsReloading && ammo.Capacity == 6 && ammo.ammo == 0, "cancel preserves reserve");
    inv.Refill();
    Check(ammo.Capacity == 9 && inv.AmmoAt(1).Capacity == 6, "inactive +3 and sniper +1");
    await Seconds(.65f);
    var sniper = inv.AmmoAt(1);
    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
    wall.transform.position = sniper.transform.position + Vector3.forward;
    var first = Target(grip + Vector3.forward * 4);
    var second = Target(grip + Vector3.forward * 6);
    Check(inv.TryFire() && first.currentHealth == 300 && second.currentHealth == 600, "wall then one enemy");
    await Seconds(.07f);
    Check(track.Find("Slot 2/Panel/Ammo").GetComponent<Text>().text == "6", "sniper total");
    Object.Destroy(wall);
    Object.Destroy(first.gameObject);
    Object.Destroy(second.gameObject);
    inv.Equip(0);
    await Seconds(2.1f);
    Check(ammo.ammo == 1 && ammo.Capacity == 8 && round.localPosition == socket, "single reseat");
    ammo.Capacity = ammo.Max_Capacity - 1;
    inv.Refill();
    Check(ammo.Capacity == ammo.Max_Capacity, "reserve clamp");

    var at = Vector3.up * 90;
    var icePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IceBullet.prefab");
    var target = Target(at + new Vector3(1,0,4));
    var ice = Object.Instantiate(icePrefab, at + Vector3.up * .75f, Quaternion.identity).GetComponent<IceBullet>();
    Check(ice.comet && ice.flake && ice.GetComponent<FrostOrbit>(), "comet and flakes");
    await Seconds(.42f);
    target.SetMoveSpeed(4);
    var orbit = target.GetComponent<FrostOrbit>();
    var agent = target.GetComponent<NavMeshAgent>();
    Check(orbit && orbit.enabled && Mathf.Abs(agent.speed - 2.4f) < .01f, "off-axis homing and slow");
    target.SlowEffect(.2f, .15f);
    await Seconds(.25f);
    Check(orbit.enabled && Mathf.Abs(agent.speed - 2.4f) < .01f, "ice outlasts vortex");
    await Seconds(1.2f);
    Check(!orbit.enabled && agent.speed == 4, "flakes expire with slow");
    Object.Destroy(target.gameObject);
    await Task.Yield();
    var line = Enumerable.Range(1, 4).Select(i => Target(at + Vector3.forward * (2 * i))).ToArray();
    var piercing = Object.Instantiate(icePrefab, at + Vector3.up * .75f, Quaternion.identity).GetComponent<IceBullet>();
    piercing.DamagePerShot = 25;
    await Seconds(.45f);
    Check(!piercing && line.Select(e => e.currentHealth).SequenceEqual(new[] {575, 579, 582, 600}), "three distinct Cryo hits");
    target = line[0];
    wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
    wall.transform.position = at + Vector3.up * .75f + Vector3.forward;
    Physics.SyncTransforms();
    var blocked = Object.Instantiate(icePrefab, at + Vector3.up * .75f, Quaternion.identity);
    await Seconds(.2f);
    Check(!blocked && target.currentHealth == 575, "Cryo respects cover");
    player.Weaken(.5f, .5f);
    int hp = target.currentHealth;
    target.TakeDamage(20, at, sniper.GetComponent<PrecisionFire>());
    target.TakeDamage(20, at, book.GetComponent<SpellActions>());
    target.TakeDamage(20, at, target.gameObject.AddComponent<EmberBurn>());
    target.TakeDamage(20, at, icePrefab.GetComponent<IceBullet>());
    target.TakeDamage(20, at, target);
    Check(target.currentHealth == hp - 60, "weapon, spell, burn, projectile reduced and non-player unchanged");
    await Seconds(.6f);
    Check(player.DamageScale == 1, "weakness expiry");
    return "PASS M7.95 Menu gameplay";
}
finally
{
    SceneManager.LoadScene("Menu");
    while (SceneManager.GetActiveScene().name != "Menu") await Task.Yield();
    catalog.Save(previous);
    Time.timeScale = 0;
}

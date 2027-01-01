// Run from Menu in a Unity Editor validation smoke session with default equipment.
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Linq;
using System.Threading.Tasks;

void Check(bool ok, string what)
{
    if (!ok) throw new System.Exception("Failed " + what);
}
async Task Click(string name)
{
    GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    await Task.Yield();
    await Task.Yield();
    await Task.Yield();
}
async Task Enter(string layout)
{
    Check(Application.isPlaying && SceneManager.GetActiveScene().name == "Menu" &&
        SessionState.GetBool("ZombtoyValidation.SmokeSession", false), "start from Menu with smoke backup");
    await Click("Button");
    await Click("Game Testing");
    await Click("Hybrid");
    await Click(layout);
    GameObject.Find("Seed").GetComponent<InputField>().text = "623";
    await Click("Start Test");
    await Wait.Until(() => Object.FindFirstObjectByType<WeaponInventory>() != null);
    await Task.Yield();
}

EnemyHealth Target(Vector3 position)
{
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Zombunny.prefab");
    var inactive = new GameObject("Setup");
    inactive.SetActive(false);
    var root = Object.Instantiate(prefab, position, Quaternion.identity, inactive.transform);
    foreach (var behaviour in root.GetComponents<Behaviour>())
        if (!(behaviour is EnemyHealth) && !(behaviour is AudioSource)) behaviour.enabled = false;
    root.GetComponent<Rigidbody>().isKinematic = true;
    root.transform.SetParent(null, true);
    Object.Destroy(inactive);
    Physics.SyncTransforms();
    return root.GetComponent<EnemyHealth>();
}
async Task Seconds(float duration)
{
    float end = Time.time + duration;
    await Wait.Until(() => Time.time >= end);
}
var catalog = EquipmentCatalog.Current;
var settings = catalog.Read();
settings.spells = new[] {"grenade", "turret", "chain"};
Check(catalog.Save(settings), "test loadout");
await Enter("Mostly Open");
EnemyManager.StopAllSpawning();
var book = Object.FindFirstObjectByType<SpellBook>();
var inventory = book.GetComponent<WeaponInventory>();
var player = book.GetComponent<PlayerHealth>();
var home = book.transform.position;
try
{
    book.Restore(1000);
    Check(book.TryCast(0,Vector3.forward) && book.Aiming && book.Mana == 1000 &&
        book.Remaining(0) == 0, "ready grenade without spending");
    await Task.Yield();
    Check(!GameObject.Find("Spell target") && GameObject.Find("Targeting prompt"), "grenade prompt without circle");
    Check(!inventory.AmmoAt(inventory.ActiveIndex).gameObject.activeSelf && !inventory.TryFire(), "weapon hidden");
    book.CancelAim();
    Check(!book.Aiming && book.Mana == 1000 && inventory.AmmoAt(inventory.ActiveIndex).gameObject.activeSelf, "cancel");
    await Task.Yield();
    Check(book.TryCast(1,Vector3.forward) && !book.ConfirmAim(Vector3.forward * 8) && book.Aiming, "reject out-of-range placement");
    Check(GameObject.Find("Spell target"), "turret retains placement ring");
    Check(book.Mana == 1000 && !Object.FindFirstObjectByType<SpellTurret>(), "no failed-placement charge");
    Check(book.ConfirmAim(Vector3.forward * 2.6f) && book.Mana == 580, "place turret");
    var turret = Object.FindFirstObjectByType<SpellTurret>();
    Check(turret && turret.Health == 500, "fixed health");
    await Task.Yield();
    turret.TauntChance = 1;
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Zombunny.prefab");
    var attracted = Object.Instantiate(prefab, home + Vector3.forward * 4.5f,Quaternion.identity);
    await Seconds(.18f);
    Check(attracted.GetComponent<EnemyMovement>().Turret == turret, "closer local aggro");
    Check(!SpellTurret.CloserTarget(home - Vector3.forward * 2, home) &&
          !SpellTurret.CloserTarget(home + Vector3.forward * 14, home), "player-nearer and out-of-range rules");
    await Seconds(1.55f);
    Check(attracted.GetComponent<EnemyHealth>().currentHealth < 99 && turret.Health < 500, "turret shoots and takes melee damage");
    turret.Hit(999);
    await Seconds(.12f);
    Check(!turret && !attracted.GetComponent<EnemyMovement>().Turret, "death restores pursuit");
    Object.Destroy(attracted);
    await Task.Yield();
    book.Restore(1000);
    Check(book.TryCast(0,Vector3.forward) && book.ConfirmAim(Vector3.forward * 5) &&
        book.Mana == 1000 - book.At(0).cost && Mathf.Approximately(book.Remaining(0),6), "confirm grenade once");
    Check(!inventory.TryFire(), "confirm click cannot fire weapon");
    var shell = Object.FindFirstObjectByType<Grenade>();
    Check(shell && !GameObject.Find("Grenade radius"), "live grenade without fixed blast prediction");
    var last = shell.transform.position;
    int rebounds = 0;
    bool descending = false;
    await Wait.Until(() => {
        if (!shell) return true;
        var next = shell.transform.position;
        if (next.y < last.y) descending = true;
        if (descending && next.y > last.y) { rebounds++; descending = false; }
        last = next;
        return false;
    }, timeoutMs:3500, because:"grenade detonation");
    Check(rebounds == 2 && Vector3.Distance(last, home + Vector3.forward * 5) < .8f,
        "floor rebounds " + rebounds + " at " + (last-home));
    Check(!book.TryCast(0,Vector3.forward), "cooldown after explosion");

    // Throw at a wall using the same launch path without waiting for a second charge.
    await Task.Yield();
    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
    wall.transform.position = home + new Vector3(0, 2, 3);
    wall.transform.localScale = new Vector3(5, 6, .2f);
    Physics.SyncTransforms();
    book.GetComponent<SpellActions>().Cast(book.At(0), Vector3.forward, 8);
    shell = Object.FindFirstObjectByType<Grenade>();
    Check(shell, "banked grenade spawned");
    float furthest = 0;
    await Wait.Until(() => {
        if (!shell) return true;
        last = shell.transform.position;
        furthest = Mathf.Max(furthest, last.z - home.z);
        return false;
    }, timeoutMs:3500, because:"banked grenade detonation");
    Check(furthest > 2 && furthest < 3 && last.z - home.z < furthest - .15f, "reflected off wall, peak " + furthest + " final " + (last-home));
    Object.Destroy(wall);
    return "PASS two-stage mana and cooldown, cancel and range, turret model/fire/aggro/damage/expiry on death, grenade rebounds and wall reflection";
}
finally { Time.timeScale = 0; }

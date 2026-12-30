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
    Check(!inventory.AmmoAt(inventory.ActiveIndex).gameObject.activeSelf && !inventory.TryFire(), "weapon hidden");
    book.CancelAim();
    Check(!book.Aiming && book.Mana == 1000 && inventory.AmmoAt(inventory.ActiveIndex).gameObject.activeSelf, "cancel");
    await Task.Yield();
    Check(book.TryCast(1,Vector3.forward) && !book.ConfirmAim(Vector3.forward * 8) && book.Aiming, "reject out-of-range placement");
    Check(book.Mana == 1000 && !Object.FindFirstObjectByType<SpellTurret>(), "no failed-placement charge");
    Check(book.ConfirmAim(Vector3.forward * 2.6f) && book.Mana == 580, "place turret");
    var turret = Object.FindFirstObjectByType<SpellTurret>();
    Check(turret && turret.Health == 100, "fixed health");
    await Task.Yield();
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Zombunny.prefab");
    var attracted = Object.Instantiate(prefab, home + Vector3.forward * 4.5f,Quaternion.identity);
    await Seconds(.18f);
    Check(attracted.GetComponent<EnemyMovement>().Turret == turret, "closer local aggro");
    Check(!SpellTurret.CloserTarget(home - Vector3.forward * 2, home) &&
          !SpellTurret.CloserTarget(home + Vector3.forward * 14, home), "player-nearer and out-of-range rules");
    await Seconds(1.55f);
    Check(attracted.GetComponent<EnemyHealth>().currentHealth < 99 && turret.Health < 100, "turret shoots and takes melee damage");
    turret.Hit(999);
    await Seconds(.12f);
    Check(!turret && !attracted.GetComponent<EnemyMovement>().Turret, "death restores pursuit");
    Object.Destroy(attracted);
    await Task.Yield();
    book.Restore(1000);
    Check(book.TryCast(0,Vector3.forward) && book.ConfirmAim(Vector3.forward * 5) &&
        book.Mana == 740 && book.Remaining(0) > 4, "confirm grenade once");
    Check(!inventory.TryFire(), "confirm click cannot fire weapon");
    await Seconds(1);
    return "PASS two-stage mana and cooldown, cancel and range, turret model/fire/aggro/damage/expiry on death, grenade";
}
finally { Time.timeScale = 0; }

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

async Task Seconds(float duration)
{
    float end = Time.time + duration;
    await Wait.Until(() => Time.time >= end);
}
await Enter("Mostly Open");
EnemyManager.StopAllSpawning();
var hero = Object.FindFirstObjectByType<PlayerHealth>();
var rb = hero.GetComponent<Rigidbody>();
var home = rb.position;
var origin = home + Vector3.forward * 8;
GameObject Spawn(string name, Vector3 position) => Object.Instantiate(
    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/" + name + ".prefab"), position, Quaternion.Euler(0,180,0));
EnemyTargetShooting Boss(string name)
{
    var root = Spawn(name,origin);
    root.GetComponent<EnemyMovement>().enabled = false;
    root.GetComponent<UnityEngine.AI.NavMeshAgent>().isStopped = true;
    var boss = root.GetComponent<EnemyTargetShooting>();
    boss.cooldown = .6f;
    return boss;
}
try
{
    var jack = Spawn("Jack/JackInTheBane",origin).GetComponent<Zombtoy.Jack.JackTackle>();
    jack.lockWeight = jack.trackWeight = jack.leadWeight = 0;
    jack.supplyWeight = 1;
    var pickup = Object.Instantiate(EquipmentCatalog.Current.manaBottle, home + Vector3.right * 2.3f + Vector3.up * .42f, Quaternion.identity);
    await Seconds(.34f);
    var landing = (Vector3)jack.GetType().GetProperty("Landing",System.Reflection.BindingFlags.Instance |
        System.Reflection.BindingFlags.NonPublic).GetValue(jack);
    Check(Vector3.Distance(landing, pickup.transform.position) < .8f, "Jack supply " + landing);
    await Seconds(1.65f);
    Check(pickup && Vector3.Distance(jack.transform.position, landing) < .4f, "Jack touchdown");
    Object.Destroy(jack.gameObject);
    Object.Destroy(pickup.gameObject);
    await Seconds(.22f);
    var energy = Boss("Titan Zombunny");
    var health = energy.GetComponent<EnemyHealth>();
    int before = hero.currentHealth;
    await Seconds(.42f);
    Check(energy.groundTarget.activeSelf, "crosshair");
    ArcStun.Apply(health, EquipmentCatalog.Current.FindSpell("chain"), false);
    await Seconds(.18f);
    Check(!energy.groundTarget.activeSelf && !GameObject.Find("Titan warnings"), "interrupted");
    await Wait.Until(() => energy.groundTarget.activeSelf,timeoutMs:3000);
    await Seconds(1.24f);
    Check(!energy.groundTarget.activeSelf && GameObject.Find("Pulse bunny(Clone)"), "release");
    await Seconds(.85f);
    Check(hero.currentHealth == before-45, "orb hit " + (before-hero.currentHealth));
    await Wait.Until(() => GameObject.Find("Titan ring"),timeoutMs:3000);
    await Seconds(2.65f);
    Check(hero.currentHealth == before-45, "gap safe");
    health.currentHealth = 950;
    await Wait.Until(() => energy.groundTarget.activeSelf,timeoutMs:3500);
    await Seconds(1.18f);
    rb.position = home + Vector3.right * 4;
    await Seconds(.86f);
    Check(hero.currentHealth == before-45, "dodge");
    await Seconds(1);
    Check(hero.currentHealth == before-90, "echo hit " + (before-hero.currentHealth));
    Object.Destroy(energy.gameObject);
    rb.position = home;
    await Seconds(.15f);
    Check(!GameObject.Find("Titan warnings"), "cleanup");
    var battery = Boss("Titan Zombunny Battery");
    before = hero.currentHealth;
    await Seconds(1.19f);
    Check(Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Any(p => p.name.Contains("Rocket")), "rocket");
    await Seconds(1.2f);
    Check(hero.currentHealth == before-40, "rocket hit " + (before-hero.currentHealth));
    await Seconds(1.65f);
    Check(Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Count(p => p.name.Contains("Rocket")) == 2, "flank salvo");
    await Seconds(1.25f);
    Check(hero.currentHealth == before-40, "safe lane");
    return "PASS Jack supply commitment, Titan interrupt, 45 orb, safe wave gap, dodge, 45 echo, cleanup, 40 rocket, paired safe lane";
}
finally { Time.timeScale = 0; }

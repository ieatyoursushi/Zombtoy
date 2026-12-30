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
    var boss = Boss("Titan Zombunny");
    var health = boss.GetComponent<EnemyHealth>();
    var chain = EquipmentCatalog.Current.FindSpell("chain");
    var field = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    var volley = boss.GetType().GetField("volley",field);
    var single = boss.GetType().GetField("centeredRockets",field);
    single.SetValue(boss, boss.barrageEvery - 1);
    int before = hero.currentHealth;
    await Wait.Until(() => boss.groundTarget.activeSelf, timeoutMs: 2500);
    ArcStun.Apply(health, chain, false);
    await Seconds(.17f);
    Check(!boss.groundTarget.activeSelf && !GameObject.Find("Titan warnings"), "phase-one stun interrupt");
    await Wait.Until(() => Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None)
        .Count(r => r.name == "Rocket lane") == boss.barrageCount, timeoutMs: 4500);
    Check(Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Any(r=>r.name.Contains("Rocket")), "large rocket");
    await Wait.Until(() => Object.FindObjectsByType<TitanOrdnance>(FindObjectsSortMode.None).Length == boss.barrageCount,
        timeoutMs: 2500);
    await Wait.Until(() => GameObject.Find("Fused Zomduck(Clone)")?.GetComponent<TitanOrdnance>(), timeoutMs: 4500);
    before = hero.currentHealth;
    await Seconds(1);
    Check(!GameObject.Find("Fused Zomduck(Clone)") && hero.currentHealth == before - boss.pulseDamage, "contact duck blast");
    await Wait.Until(() => GameObject.Find("Titan ring"), timeoutMs: 3000);
    before = hero.currentHealth;
    await Seconds(2.45f);
    Check(hero.currentHealth == before, "safe wave or flanking gap");

    // Starting each phase at a known volley lets us exercise every socket quickly.
    boss.enabled = false;
    health.currentHealth = 980;
    health.TakeDamage(100, boss.transform.position, boss);
    Check(health.currentHealth == 905, "fortified 25% damage reduction");
    ArcStun.Apply(health,chain,false);
    var nav = health.GetComponent<UnityEngine.AI.NavMeshAgent>();
    float pace = nav.speed;
    health.SlowEffect(.25f,2);
    health.Chill(.25f,2,null);
    Check(!health.Stunned && health.ImmuneToControl && nav.speed == pace, "fortification blocks control");
    volley.SetValue(boss,4);
    boss.enabled = true;
    await Wait.Until(() => GameObject.Find("Beam lane"), timeoutMs: 2200);
    await Wait.Until(() => GameObject.Find("Titan shield"), timeoutMs: 1500);
    before = hero.currentHealth;
    await Seconds(1.53f);
    Check(hero.currentHealth == before-55, "forehead beam");
    boss.enabled = false;
    await Task.Yield();
    health.currentHealth = 490;
    volley.SetValue(boss,5);
    boss.enabled = true;
    await Wait.Until(() => Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None)
        .Count(r=>r.name=="Beam lane") == 2, timeoutMs: 2200);
    Check(health.ImmuneToControl, "full arsenal retains defense");
    await Wait.Until(() => Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None)
        .Any(r=>r.name=="Beam lane" && Mathf.Abs(r.startWidth - .74f) < .01f), timeoutMs: 2200);
    var lanes = Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(r=>r.name=="Beam lane").ToArray();
    Check(lanes.Any(r=>Vector3.Distance(r.GetPosition(0),boss.leftEye.position)<.05f), "eye discharge origin");
    await Wait.Until(() => Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None)
        .Any(r=>r.name=="Beam lane" && r.positionCount==13), timeoutMs: 4000);
    Object.Destroy(boss.gameObject);
    await Seconds(.12f);
    Check(!GameObject.Find("Titan shield") && !GameObject.Find("Titan warnings"), "death cleanup");
    return "PASS Jack supply, center rocket and fan, contact duck, safe lanes, shield and control immunity, all energy mounts";
}
finally { Time.timeScale = 0; }

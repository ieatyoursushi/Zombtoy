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
    hero.currentHealth = 1000;
    GameObject[] Named(string name) => Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
        .Where(t=>t.name == name).Select(t=>t.gameObject).ToArray();
    async Task ResetVolley(int index)
    {
        boss.enabled = false;
        await Task.Yield();
        await Task.Yield();
        rb.position = home;
        Physics.SyncTransforms();
        volley.SetValue(boss,index);
        boss.enabled = true;
    }
    const string mini = "Small Titan Rocket(Clone)";
    await Wait.Until(() => GameObject.Find("Rocket mark"), timeoutMs: 5500, because:"rocket follow-up");
    Check(Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Any(r=>r.name.Contains("Rocket")), "large rocket");
    for (int wave=0; wave<3; wave++)
    {
        await Wait.Until(() => GameObject.Find(mini), timeoutMs: 2000, because:"pair "+wave);
        var pair = Named(mini);
        Check(pair.Length == 2 && pair.All(r=>r.transform.position.y > home.y + 4.5f), "high pair");
        var mark = pair[0].transform.parent;
        var point = mark.position;
        await Seconds(.23f);
        Check(pair[0].transform.position.y > boss.shootPoint.position.y, "ascending");
        await Seconds(.46f);
        Check(pair[0].transform.forward.y < 0 && mark.position == point, "fixed dive");
        before = hero.currentHealth;
        await Wait.Until(()=>!mark,timeoutMs:1600);
        Check(hero.currentHealth == before-22, "one splash per pair "+wave+" "+before+" -> "+hero.currentHealth);
    }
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
    single.SetValue(boss, boss.barrageEvery - 1);
    await ResetVolley(0);
    await Wait.Until(()=>Named(mini).Length==6,timeoutMs:3500,because:"simultaneous six");
    var gap = home + Vector3.back * 2.5f;
    Check(Named(mini).All(r=>Vector3.Distance(r.transform.parent.position,gap)>boss.blastRadius),"escape gap");
    rb.position=gap;
    await Seconds(.55f);
    before=hero.currentHealth;
    await Seconds(.5f);
    Check(hero.currentHealth==before, "simultaneous dodge");
    await ResetVolley(4);
    await Wait.Until(()=>GameObject.Find("Beam mark"),timeoutMs:2200);
    await Wait.Until(()=>GameObject.Find("Titan shield"),timeoutMs:1500);
    var shell=GameObject.Find("Titan shield");
    var skin=boss.GetComponentInChildren<SkinnedMeshRenderer>();
    Check(shell.GetComponent<MeshFilter>().sharedMesh.vertexCount == skin.sharedMesh.vertexCount &&
        shell.GetComponent<Renderer>().bounds.size.magnitude < skin.bounds.size.magnitude * 1.25f &&
        shell.GetComponent<Renderer>().bounds.size.magnitude > skin.bounds.size.magnitude * .75f &&
        shell.transform.parent == skin.transform && !shell.GetComponent<Collider>(), "pose coat");
    before=hero.currentHealth;
    await Wait.Until(()=>GameObject.Find("Titan discharge"),timeoutMs:2200);
    var ray=GameObject.Find("Titan discharge").GetComponent<LineRenderer>();
    Check(Vector3.Distance(ray.GetPosition(1),ray.transform.parent.position)<.01f &&
        Vector3.Distance(ray.GetPosition(0),boss.forehead.position)<.25f, "endpoint and mount");
    await Seconds(.48f);
    Check(hero.currentHealth==before-55, "forehead hits once");
    await ResetVolley(4);
    await Seconds(.86f);
    var locked = GameObject.Find("Beam mark").transform.position;
    rb.position = home + Vector3.forward*3;
    before=hero.currentHealth;
    await Wait.Until(()=>GameObject.Find("Titan discharge"),timeoutMs:1800);
    Check(hero.currentHealth==before && GameObject.Find("Beam mark").transform.position == locked, "cross under beam");
    health.currentHealth=490;
    await ResetVolley(5);
    foreach (var mount in new[]{boss.leftEye,boss.rightEye})
    {
        await Wait.Until(()=>GameObject.Find("Titan discharge"),timeoutMs:2400,because:"eye");
        var eye=GameObject.Find("Titan discharge").GetComponent<LineRenderer>();
        Check(Vector3.Distance(eye.GetPosition(0),mount.position)<.25f, "alternating eye");
        await Wait.Until(()=>!eye,timeoutMs:1500);
    }
    Check(health.ImmuneToControl && hero.currentHealth==before-64,"eye damage and immunity");
    await ResetVolley(6);
    await Wait.Until(()=>Named("Titan discharge").Length==2, timeoutMs:2400,because:"ear lightning");
    Check(Named("Titan discharge").All(r=>r.GetComponent<LineRenderer>().positionCount==17),"jagged arcs");
    var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
    wall.transform.position=home+new Vector3(0,3,4);
    wall.transform.localScale=new Vector3(8,8,.3f);
    before=hero.currentHealth;
    await ResetVolley(4);
    await Seconds(1.5f);
    Check(hero.currentHealth==before && !GameObject.Find("Titan discharge"),"cover");
    Object.Destroy(wall);
    Object.Destroy(boss.gameObject);
    await Seconds(.12f);
    Check(!GameObject.Find("Titan shield") && !GameObject.Find("Titan warnings"), "death cleanup");
    return "PASS Jack, center rocket, 3 pairs, duck, wave, simultaneous escape, coat, forehead, eyes, ears, cover and cleanup";
}
finally { Time.timeScale = 0; }

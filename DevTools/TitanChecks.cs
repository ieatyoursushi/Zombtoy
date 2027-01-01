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
    var kind=boss.GetType().GetNestedType("Weapon",System.Reflection.BindingFlags.NonPublic);
    var schedule=boss.GetType().GetMethod("Schedule",field);
    var single=boss.GetType().GetField("centeredRockets",field);
    const string mini="Small Titan Rocket(Clone)";
    GameObject[] Named(string name) => Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
        .Where(t=>t.name==name).Select(t=>t.gameObject).ToArray();
    hero.currentHealth=5000;
    await Wait.Until(()=>boss.groundTarget.activeSelf,timeoutMs:2500);
    ArcStun.Apply(health,chain,false);
    await Seconds(.17f);
    Check(!boss.groundTarget.activeSelf && !GameObject.Find("Titan Rockets"),"phase-one stun interrupt");
    await Wait.Until(()=>!health.Stunned,timeoutMs:4000);

    // Exercise channels on their own before checking live overlapping timers.
    async Task Isolate(string channel)
    {
        boss.enabled=false;
        await Seconds(.12f);
        rb.position=home;
        Physics.SyncTransforms();
        float reach=boss.rocketReach.x;
        boss.rocketReach=Vector2.zero;
        boss.arenaWideFinal=false;
        boss.finalRocketReach=0;
        boss.enabled=true;
        boss.StopAllCoroutines();
        boss.rocketReach=new Vector2(reach,29);
        boss.arenaWideFinal=true;
        boss.finalRocketReach=52;
        if (channel != null)
            boss.StartCoroutine((System.Collections.IEnumerator)schedule.Invoke(boss,
                new object[]{System.Enum.Parse(kind,channel),0f}));
    }

    Check(boss.RocketSpeedTier==1 && boss.RocketSpeedMultiplier==1,"opening speed");
    boss.rocketsEvery=Vector3.one*30;
    single.SetValue(boss,boss.barrageEvery-1);
    await Isolate("Rockets");
    int before=hero.currentHealth;
    await Wait.Until(()=>GameObject.Find("Rocket mark"),timeoutMs:2500);
    Check(GameObject.Find("Port launcher") && Object.FindFirstObjectByType<EnemyProjectile>(),"launcher and main round");
    await Wait.Until(()=>hero.currentHealth<before,timeoutMs:1600);
    Check(hero.currentHealth==before-40 && GameObject.Find(boss.rocketExplosion.name+"(Clone)"),"rocket hit + launcher burst");
    for (int i=0;i<boss.barrageCount/2;i++)
    {
        await Wait.Until(()=>GameObject.Find(mini),timeoutMs:2200,because:"pair "+i);
        var pair=Named(mini);
        Check(pair.Length==2 && pair.All(p=>p.transform.position.y > home.y+4.3f),"high launch");
        var mark=pair[0].transform.parent;
        var point=mark.position;
        before=hero.currentHealth;
        await Seconds(.39f);
        Check(pair[0].transform.forward.y<0 && mark.position==point,"fixed dive");
        await Wait.Until(()=>!mark,timeoutMs:1500);
        Check(hero.currentHealth==before-22,"pair damage "+i);
    }
    await Seconds(.5f);
    Check(!GameObject.Find("Port launcher") && !GameObject.Find("Starboard launcher"),"retraction");
    boss.GetType().GetField("flanks",field).SetValue(boss,false);
    await Isolate("Rockets");
    await Wait.Until(()=>Object.FindFirstObjectByType<EnemyProjectile>(),timeoutMs:2000);
    var shellRound=Object.FindFirstObjectByType<EnemyProjectile>();
    int splash=shellRound.areaDamage;
    before=hero.currentHealth;
    rb.position=home+Vector3.right*2;
    await Wait.Until(()=>!shellRound,timeoutMs:1800);
    Check(splash>0 && hero.currentHealth==before-splash && Camera.main.GetComponent<ExplosionShake>().Amplitude>0,
        "off-center splash and shake "+(before-hero.currentHealth)+" expected "+splash);
    await Isolate("Duck");
    before=hero.currentHealth;
    await Wait.Until(()=>GameObject.Find("Fused Zomduck(Clone)")?.GetComponent<TitanOrdnance>(),timeoutMs:2300);
    await Seconds(1);
    Check(!GameObject.Find("Fused Zomduck(Clone)") && hero.currentHealth==before-boss.zomDuckDamage,"duck");
    await Isolate("Forehead");
    before=hero.currentHealth;
    await Wait.Until(()=>GameObject.Find("Titan discharge"),timeoutMs:2300);
    var ray=GameObject.Find("Titan discharge").GetComponent<LineRenderer>();
    Check(Vector3.Distance(ray.GetPosition(1),ray.transform.parent.position)<.01f &&
        Vector3.Distance(ray.GetPosition(0),GameObject.Find("Pulse cannon").transform.Find("Muzzle tip").position)<.45f,"muzzle and endpoint");
    await Seconds(.5f);
    Check(hero.currentHealth==before-55 && boss.Phase==1,"base pulse hits once");
    await Isolate("Forehead");
    await Seconds(.83f);
    var locked=GameObject.Find("Beam mark").transform.position;
    rb.position=home+Vector3.forward*3;
    before=hero.currentHealth;
    await Wait.Until(()=>GameObject.Find("Titan discharge"),timeoutMs:1600);
    Check(hero.currentHealth==before && GameObject.Find("Beam mark").transform.position==locked,"safe below beam");
    var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
    wall.transform.position=home+new Vector3(0,3,4);
    wall.transform.localScale=new Vector3(8,8,.3f);
    await Isolate("Forehead");
    await Seconds(1.48f);
    Check(hero.currentHealth==before && !GameObject.Find("Titan discharge"),"beam cover");
    Object.Destroy(wall);

    health.currentHealth=1000;
    health.TakeDamage(100, boss.transform.position, boss);
    Check(health.currentHealth==925 && boss.Phase==2 && boss.RocketRange==29 && boss.EnergyRange==19,"phase two");
    Check(boss.RocketSpeedTier==2 && boss.RocketSpeedMultiplier>1,"shield speed");
    ArcStun.Apply(health,chain,false);
    var nav=health.GetComponent<UnityEngine.AI.NavMeshAgent>();
    float pace=nav.speed;
    health.SlowEffect(.25f,2);
    health.Chill(.25f,2,null);
    Check(!health.Stunned && health.ImmuneToControl && nav.speed==pace,"control immunity");
    boss.GetType().GetField("flanks",field).SetValue(boss,false);
    single.SetValue(boss,boss.barrageEvery-1);
    await Isolate("Rockets");
    await Wait.Until(()=>Named(mini).Length==boss.barrageCount,timeoutMs:3500,because:"six rockets");
    var gap=home+Vector3.back*3f;
    Check(Named(mini).All(r=>Vector3.Distance(r.transform.parent.position,gap)>boss.blastRadius),"escape gap");
    rb.position=gap;
    await Seconds(.55f);
    before=hero.currentHealth;
    await Seconds(.5f);
    Check(hero.currentHealth==before,"simultaneous dodge");
    var shell=GameObject.Find("Titan shield");
    var skin=boss.GetComponentInChildren<SkinnedMeshRenderer>();
    Check(shell.GetComponent<MeshFilter>().sharedMesh.vertexCount==skin.sharedMesh.vertexCount &&
        shell.GetComponent<Renderer>().bounds.size.magnitude<skin.bounds.size.magnitude*1.25f &&
        shell.GetComponent<Renderer>().bounds.size.magnitude>skin.bounds.size.magnitude*.75f &&
        shell.transform.parent==skin.transform && !shell.GetComponent<Collider>(),"pose coat");
    await Isolate("Eyes");
    foreach (var mount in new[]{boss.leftEye,boss.rightEye})
    {
        await Wait.Until(()=>GameObject.Find("Titan discharge"),timeoutMs:5700,because:"eye");
        var eye=GameObject.Find("Titan discharge").GetComponent<LineRenderer>();
        Check(Vector3.Distance(eye.GetPosition(0),mount.position)<.35f,"alternating eye");
        await Wait.Until(()=>!eye,timeoutMs:1500);
    }
    Check(hero.currentHealth==before-64,"two eyes");
    await Isolate("Ears");
    await Wait.Until(()=>Named("Titan discharge").Length==2,timeoutMs:6500,because:"ear lightning");
    Check(Named("Titan discharge").All(r=>r.GetComponent<LineRenderer>().positionCount==17),"arcs");
    await Isolate(null);
    health.currentHealth=500;
    health.TakeDamage(100,boss.transform.position,boss);
    Check(health.currentHealth==470 && boss.Phase==3 && float.IsPositiveInfinity(boss.RocketRange) && boss.EnergyRange==25,"final protection and range");
    Check(boss.RocketSpeedTier==3 && boss.RocketSpeedMultiplier>boss.RocketSpeedMultipliers.y,"overload speed");
    health.currentHealth=499;
    var mob=Spawn("Zombunny",origin+Vector3.right*5);
    mob.GetComponent<EnemyMovement>().enabled=false;
    mob.GetComponent<UnityEngine.AI.NavMeshAgent>().isStopped=true;
    var ally=mob.GetComponent<EnemyHealth>();
    ally.currentHealth=ally.startingHealth-37;
    before=hero.currentHealth;
    await Isolate("Wave");
    await Wait.Until(()=>GameObject.Find("Repair wave"),timeoutMs:1900);
    await Seconds(1.63f);
    Check(health.currentHealth==521 && boss.Phase==3 && ally.currentHealth==ally.startingHealth-7,"heal once and latch "+health.currentHealth+" / "+ally.currentHealth);
    Check(hero.currentHealth==before,"repair wave safe gap");
    Object.Destroy(mob);
    await Wait.Until(()=>GameObject.Find("Damage wave"),timeoutMs:4200,because:"alternating waves");
    rb.position=home+Vector3.right*4;
    await Seconds(1.75f);
    Check(hero.currentHealth==before-boss.pulseDamage,"moving into ring hurts");
    await Wait.Until(()=>GameObject.Find("Repair wave"),timeoutMs:4200);
    before=hero.currentHealth;
    rb.position=home+Vector3.left*4;
    await Seconds(1.85f);
    Check(hero.currentHealth==before-boss.pulseDamage,"repair wave damages once");
    await Isolate(null);
    boss.enabled=false;
    rb.position=home;
    Physics.SyncTransforms();
    boss.enabled=true;
    await Seconds(1.06f);
    Check(new[]{"Rockets","Duck","Forehead","Eyes","Wave"}.All(n=>GameObject.Find("Titan "+n)),"concurrent channels");
    await Seconds(.22f);
    Check(GameObject.Find("Titan Ears") && GameObject.Find("Titan Eyes") && GameObject.Find("Titan Forehead"),"concurrent energy");
    await Isolate(null);
    health.currentHealth=201;
    await Seconds(.08f);
    Check(boss.RocketSpeedTier==3, "no early speed boost");
    health.currentHealth=200;
    await Seconds(.08f);
    health.currentHealth+=boss.selfHeal;
    Check(boss.RocketSpeedTier==4 && boss.RocketSpeedMultiplier>boss.RocketSpeedMultipliers.z &&
          boss.Phase==3 && Mathf.Approximately(boss.DamageFactor,.3f) && boss.EnergyRange==25,
          "critical speed survives healing without changing combat phase");
    boss.GetType().GetField("flanks",field).SetValue(boss,false);
    single.SetValue(boss,boss.barrageEvery-1);
    await Isolate("Rockets");
    before=hero.currentHealth;
    await Wait.Until(()=>Object.FindFirstObjectByType<EnemyProjectile>(),timeoutMs:2200);
    var fastRound=Object.FindFirstObjectByType<EnemyProjectile>();
    float release=Time.time;
    await Wait.Until(()=>!fastRound,timeoutMs:1100);
    Check(hero.currentHealth==before-40 && Time.time-release<.35f,"critical rocket speed + damage");
    await Wait.Until(()=>GameObject.Find(mini),timeoutMs:2200);
    var fastMini=GameObject.Find(mini);
    release=Time.time;
    await Wait.Until(()=>!fastMini,timeoutMs:1100);
    Check(hero.currentHealth==before-62 && Time.time-release<.32f,"critical barrage speed + damage");
    boss.enabled=false;
    await Seconds(.18f);
    rb.isKinematic=true;
    rb.position=home+Vector3.back*27;
    Physics.SyncTransforms();
    boss.arenaWideFinal=false;
    boss.finalRocketReach=29;
    boss.enabled=true;
    await Seconds(1.38f);
    Check(!GameObject.Find("Titan Rockets") && !GameObject.Find("Titan Forehead"),"range limit");
    boss.arenaWideFinal=true;
    await Wait.Until(()=>boss.groundTarget.activeSelf,timeoutMs:1000);
    await Wait.Until(()=>Object.FindFirstObjectByType<EnemyProjectile>(),timeoutMs:2000);
    Check(!GameObject.Find("Titan Forehead") && !GameObject.Find("Titan Eyes") && !GameObject.Find("Titan Ears"),"arena wide rockets only");
    Object.Destroy(boss.gameObject);
    await Seconds(.19f);
    Check(!GameObject.Find("Titan shield") && !GameObject.Find("Beam mark") && !GameObject.Find("Repair wave") &&
          !GameObject.Find("Titan ring") && !Object.FindFirstObjectByType<EnemyProjectile>(),"cleanup");
    return "PASS Jack, high pairs, main blast, splash, shake, range, duck, cannons, dodge, cover, shield, phase locks, four speed tiers, eyes, ears, repair, wave gap, overlap and cleanup";
}
finally { Time.timeScale=0; }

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
var catalog = EquipmentCatalog.Current;
var book = hero.GetComponent<SpellBook>();
hero.currentHealth=5000;
GameObject Spawn(string name, float distance)
{
    return Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/"+name+".prefab"),
        home + Vector3.forward * distance, Quaternion.Euler(0,180,0));
}
try
{
    var duck = Spawn("ZomDuckk",1.55f).GetComponent<SelfDestruct>();
    var nav = duck.GetComponent<UnityEngine.AI.NavMeshAgent>();
    await Seconds(.42f);
    Check(duck.IsArming && nav.isStopped, "arming");
    var key = duck.GetComponentsInChildren<Transform>().Single(t=>t.name=="KEY_bone");
    var twist = key.localRotation;
    await Seconds(.14f);
    Check(Quaternion.Angle(key.localRotation,twist)>10,"key winds");
    rb.position=home-Vector3.forward*4;
    await Seconds(.25f);
    Check(!duck.IsArming && !nav.isStopped && hero.currentHealth==5000,"cancel on escape");
    rb.position=home;
    await Wait.Until(()=>duck.IsArming,timeoutMs:2200);
    await Seconds(.28f);
    ArcStun.Apply(duck.enemyHealth,catalog.FindSpell("chain"),false);
    await Seconds(.18f);
    Check(!duck.IsArming && !duck.enemyHealth.isDead,"stun cancels");
    await Wait.Until(()=>duck.IsArming,timeoutMs:4500);
    await Seconds(.51f);
    Check(hero.currentHealth==5000 && !duck.enemyHealth.isDead,"fresh fuse");
    await Seconds(.36f);
    Check(duck.enemyHealth.isDead && hero.currentHealth==4800,"single 200 blast " + hero.currentHealth);
    Object.Destroy(duck.gameObject);
    await Seconds(.15f);
    var item=catalog.FindSpell("turret");
    book.GetComponent<SpellActions>().Cast(item,Vector3.forward,4,home+Vector3.forward*4);
    var turret=Object.FindFirstObjectByType<SpellTurret>();
    Check(turret.Health==500 && turret.TauntChance==.35f,"turret settings");
    var clown=Spawn("Clown",9).GetComponent<EnemyShooting>();
    clown.GetComponent<EnemyMovement>().enabled=false;
    turret.TauntChance=0;
    Check(!clown.GetComponent<EnemyHealth>().Turret,"zero roll");
    turret.TauntChance=1;
    await Seconds(.14f);
    Check(clown.GetComponent<EnemyHealth>().Turret==turret,"clown taunt");
    await Seconds(1.45f);
    Check(turret.Health==478,"ranged fireball "+turret.Health);
    Object.Destroy(clown.gameObject);
    // Keep admissions in the future and compare exactly one second of director time.
    var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    var roster = typeof(EnemyManager).GetField("arena",flags).GetValue(EnemyManager.Instance);
    var director = roster.GetType().GetProperty("Director",flags).GetValue(roster);
    var timer = director.GetType().GetField("nextGroup",flags);
    timer.SetValue(director,100.0);
    var step = director.GetType().GetMethod("Step",flags);
    void Clock(double expected)
    {
        step.Invoke(director,new object[]{1.0});
        Check((double)timer.GetValue(director)==expected,"boss spawn timing");
    }
    Clock(100);
    var titan=Spawn("Titan Zombunny",10).GetComponent<EnemyTargetShooting>();
    titan.GetComponent<EnemyMovement>().enabled=false;
    await Seconds(.55f);
    Check(EnemyHealth.BossActive && Vector3.Distance(titan.groundTarget.transform.position,turret.transform.position)<.5f,"boss targeting");
    await Seconds(1.3f);
    Check(turret.Health<=438 && hero.currentHealth==4800,"rocket targets turret "+turret.Health+" player "+hero.currentHealth);
    turret.Hit(500);
    await Seconds(.14f);
    Check(!titan.GetComponent<EnemyHealth>().Turret, "target returns");
    Clock(100.5);
    var second=Spawn("Titan Zombunny",11);
    Clock(101);
    Object.Destroy(second);
    await Seconds(.08f);
    Check(EnemyHealth.BossActive,"other boss still alive");
    titan.GetComponent<EnemyHealth>().TakeDamage(100000,titan.transform.position,book);
    Check(!EnemyHealth.BossActive,"spawn throttle ends at death");
    Clock(101);
    Object.Destroy(titan.gameObject);
    await Seconds(.3f);

    var vortex=Spawn("Tornado",5).GetComponent<Tornado>();
    vortex.speed=0;
    var shot=Spawn("EnemyProjectile",9).GetComponent<EnemyProjectile>();
    shot.transform.position+=Vector3.up;
    var hp=hero.currentHealth;
    await Seconds(.16f);
    Check(shot && shot.transform.position.y>home.y+1,"swirl in");
    await Seconds(.6f);
    Check(!shot && hero.currentHealth==hp,"absorb");
    var next=Spawn("EnemyProjectile",6);
    await Seconds(.08f);
    Object.Destroy(vortex.gameObject);
    await Seconds(.45f);
    Check(!next && hero.currentHealth==hp,"no release on expiry");
    return "PASS fuse, escape, stun, key, explosion, turret, clown, Titan, boss lifetime, projectile absorption";
}
finally { Time.timeScale=0; }

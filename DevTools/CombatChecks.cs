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
        if (!(behaviour is EnemyHealth)) behaviour.enabled = false;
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
var loadout = catalog.Read();
loadout.spells = new[] {"tornado","chain","shield"};
Check(catalog.Save(loadout), "test loadout");
await Enter("Mostly Open");
var book=Object.FindFirstObjectByType<SpellBook>();
var rb=book.GetComponent<Rigidbody>();
var original=rb.position;
var forward=Vector3.forward;
try
{
    Vector3 at = Vector3.up*90;
    var row = Enumerable.Range(1,4).Select(i=>Target(at+forward*(2*i))).ToArray();
    await Task.Yield();
    var ice = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IceBullet.prefab"),
        at+Vector3.up*.75f,Quaternion.identity).GetComponent<IceBullet>();
    ice.DamagePerShot = 25;
    await Seconds(.55f);
    Check(row.Select(x=>x.currentHealth).SequenceEqual(new[]{74,78,81,99}),
        "cryo line " +string.Join(",",row.Select(x=>x.currentHealth)));
    Check(!ice,"third hit expiry");
    foreach(var victim in row.Take(3))
    {
        victim.SetMoveSpeed(4);
        var speed=victim.GetComponent<UnityEngine.AI.NavMeshAgent>().speed;
        Check(Mathf.Abs(speed-2.4f)<.001f,"slow retained after pace change "+speed);
    }
    await Seconds(1.35f);
    Check(Mathf.Abs(row[0].GetComponent<UnityEngine.AI.NavMeshAgent>().speed-4)<.001f,"recover new speed");
    foreach(var victim in row) Object.Destroy(victim.gameObject);
    var nav=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Zombunny.prefab"),
        original+forward*2,Quaternion.identity).GetComponent<EnemyHealth>();
    await Task.Yield();
    var agent=nav.GetComponent<UnityEngine.AI.NavMeshAgent>();
    Check(agent.isOnNavMesh,"target on surface");
    nav.GetComponent<EnemyMovement>().enabled=false;
    agent.ResetPath();
    Vector3 pos=nav.transform.position;
    ImpactMotion.Push(nav,forward,3);
    await Seconds(.38f);
    float push=Vector3.Distance(pos,nav.transform.position);
    Check(push>2.5f && push<3.2f,"push "+push);
    foreach (string name in new[]{"Giant Hellephant","Titan Zombunny"})
        Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/"+name+".prefab").GetComponent<EnemyHealth>().ResistImpact,name);
    book.Restore(1000);
    Check(book.TryCast(1,forward) && nav.Stunned && agent.isStopped,"stunned");
    await Seconds(2.4f);
    Check(!nav.Stunned && !agent.isStopped,"resumed");
    Object.Destroy(nav.gameObject);
    Check(book.TryCast(2,forward) && GameObject.Find("Ember dome"),"shield");
    await Seconds(.14f);
    rb.position=original+forward*3;
    var trailTarget=Target(original);
    await Seconds(.35f);
    Check(trailTarget.currentHealth==99 && trailTarget.GetComponent<EmberBurn>(),"trail only ignites");
    await Seconds(.48f);
    Check(trailTarget.currentHealth==90,"single burn "+trailTarget.currentHealth);
    Check(trailTarget.GetComponents<EmberBurn>().Length==1,"no stacking");
    return "PASS cryo 25/21/18/0, push "+push+", immunity, stun/resume, dome and trail";
}
finally { Time.timeScale=0; }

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
var data = catalog.Read();
data.spells = new[]{"tornado","chain","shield"};
data.bindings = new[]{(int)KeyCode.Mouse1,(int)KeyCode.Q,(int)KeyCode.E};
Check(catalog.Save(data), "save test");
Time.timeScale = 1;
try
{
    await Enter("Mostly Open");
    var book = Object.FindFirstObjectByType<SpellBook>();
    var inv = book.GetComponent<WeaponInventory>();
    book.GetComponent<PlayerMovement>().enabled=false;
    var body=book.GetComponent<Rigidbody>();
    body.rotation=Quaternion.Euler(0,60,0);
    inv.Equip(1);
    await Seconds(.6f);
    var direction = body.rotation * Vector3.forward;
    var side = body.rotation * Vector3.right;
    var a = Target(body.position + direction * 2.4f);
    var b = Target(body.position + direction * 4.8f + side * 1.1f);
    var c = Target(body.position + direction * 6.3f - side * .8f);
    c.currentHealth=35;
    book.Restore(1000);
    Check(book.TryCast(2, direction), "flames");
    await Seconds(.55f);
    Check(book.TryCast(1, direction), "lightning");
    Check(c.isDead && book.Mana >= 280 && book.Mana < 290, "spell kill award " + book.Mana);
    Check(inv.TryFire(), "shot");
    await Seconds(.095f);
    return "PASS actual lethal chain spell and shotgun, mana="+book.Mana;
}
finally { Time.timeScale=0; }

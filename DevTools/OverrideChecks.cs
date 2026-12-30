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
// Exercise per-definition overrides using transient copies. Never write an asset.
var catalog = EquipmentCatalog.Current;
var data = catalog.Read();
data.spells = new[]{"tornado","chain","shield"};
data.guns = catalog.weapons.Take(catalog.SlotCount).Select(d=>d.id).ToArray();
Check(catalog.Save(data), "defaults");
var originals = catalog.spells;
var guns = catalog.weapons;
var vortex = Object.Instantiate(originals[0]);
vortex.cooldown = 0;
vortex.cost = 250;
var heavy = Object.Instantiate(guns[2]);
heavy.overrideDrawTime = true;
heavy.drawSeconds = .94f;
try
{
    catalog.weapons = new[]{guns[0], guns[1], heavy, guns[3]};
    catalog.spells = new[]{vortex, originals[1], originals[2], originals[3]};
    await Enter("Mostly Open");
    var b = Object.FindFirstObjectByType<SpellBook>();
    var inv = b.GetComponent<WeaponInventory>();
    Check(inv.DefinitionAt(2) == heavy && b.At(0) == vortex, "temporary variants");
    inv.Equip(2);
    await Seconds(.65f);
    Check(inv.Drawing && !inv.TryFire(), "override extends draw");
    await Seconds(.34f);
    var view = inv.AmmoAt(2).GetComponent<WeaponMotion>().Model;
    Check(!inv.Drawing && Vector3.Distance(view.TransformPoint(heavy.muzzleOffset), inv.AmmoAt(2).transform.position) < .01f,
        "ready pose at override duration");
    b.Restore(1000);
    var enemy = Target(new Vector3(0, 100, 0));
    var rigid = enemy.GetComponent<Rigidbody>();
    rigid.constraints = RigidbodyConstraints.FreezeAll;
    Check(b.TryCast(0, Vector3.forward) && b.TryCast(0, Vector3.forward) && b.Mana == 500, "two zero-cooldown casts");
    await Seconds(.4f);
    var swirls = Object.FindObjectsByType<Tornado>(FindObjectsSortMode.None);
    Check(swirls.Length == 2, "two instances");
    foreach (var swirl in swirls)
    {
        swirl.speed = 0;
        swirl.transform.position = enemy.transform.position;
    }
    Physics.SyncTransforms();
    await Seconds(.08f);
    Check(rigid.constraints != RigidbodyConstraints.FreezeAll, "captured");
    Object.Destroy(swirls[0].gameObject);
    await Seconds(.04f);
    Check(rigid.constraints != RigidbodyConstraints.FreezeAll, "second vortex holds");
    Object.Destroy(swirls[1].gameObject);
    await Seconds(.04f);
    Check(rigid.constraints == RigidbodyConstraints.FreezeAll, "final release");
    return "PASS override draw, repeated zero-cooldown spells, overlapping Tornado release";
}
finally
{
    Time.timeScale = 0;
    catalog.weapons = guns;
    catalog.spells = originals;
}

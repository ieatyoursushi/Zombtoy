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
async Task Shotgun(WeaponInventory inv)
{
    var def = inv.DefinitionAt(1);
    var ammo = inv.AmmoAt(1);
    var pellet = ammo.GetComponent<PelletFire>().pellet;
    var origin = new Vector3(0, 100, 0);
    EnemyHealth At(float z) => Target(origin + Vector3.forward * z - Vector3.up * .7f);
    var row = new[] { At(1.4f), At(3), At(4.7f), At(6.3f) };
    var shot = Object.Instantiate(pellet, origin, Quaternion.identity);
    shot.Launch(def, Vector3.forward);
    Check(row[0].currentHealth == 99, "travel time");
    await Seconds(.49f);
    var result = row.Select(e => 99 - e.currentHealth).ToArray();
    Check(result.SequenceEqual(new[] {20,10,5,0}), "penetration " + string.Join("/",result));
    foreach (var enemy in row) Object.Destroy(enemy.gameObject);
    await Task.Yield();
    foreach (float distance in new[] {7.5f, 9f, 3f})
    {
        var victim = At(distance);
        GameObject cover = null;
        if (distance == 3)
        {
            cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.transform.position = origin + Vector3.forward * 1.5f;
            cover.layer = LayerMask.NameToLayer("Shootable");
            Physics.SyncTransforms();
        }
        Object.Instantiate(pellet, origin, Quaternion.identity).Launch(def, Vector3.forward);
        await Seconds(.5f);
        Check(victim.currentHealth == (distance == 7.5f ? 79 : 99), "range or cover " + distance);
        Object.Destroy(victim.gameObject);
        if (cover) Object.Destroy(cover);
        await Task.Yield();
    }
    Check(inv.Equip(1), "equip shotgun");
    await Wait.Until(() => !inv.Drawing);
    var move = inv.GetComponent<PlayerMovement>();
    move.enabled = false;
    var near = Target(ammo.transform.position + ammo.transform.forward * 1.25f - .35f * Vector3.up);
    Check(inv.TryFire() && inv.Equip(0), "shoot then holster");
    await Seconds(.3f);
    Check(near.isDead, "point-blank kill after switch");
    inv.Equip(1);
    await Seconds(1.1f);
    ammo.ammo = 0;
    int reserve = ammo.Capacity;
    await Wait.Until(() => ammo.ammo == 2);
    Check(ammo.IsReloading && inv.Equip(3), "switch during third shell");
    await Seconds(.7f);
    Check(ammo.ammo == 2 && ammo.Capacity == reserve - 2 && !ammo.IsReloading, "two retained");
    inv.Equip(1);
    await Wait.Until(() => !inv.Drawing);
    Check(inv.TryReload() && inv.TryFire() && !ammo.IsReloading && ammo.ammo == 1, "interrupt by firing");
    await Seconds(1.25f);
    Check(inv.TryFire(), "last shell");
    var start = Time.time;
    await Wait.Until(() => ammo.ammo > 0);
    Check(Time.time - start >= 1.69f, "dry cycle slower than opening interval");
    move.enabled = true;
}
try
{
    await Enter("Mostly Open");
    var inv = Object.FindFirstObjectByType<WeaponInventory>();
    await Shotgun(inv);
    return "PASS pellets 20/10/5/0, range, cover, close kill, two completed insertions, fire interrupt, dry rate";
}
finally { Time.timeScale = 0; }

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
var initial = catalog.Read();
var keys = new[]{ KeyCode.Mouse1, KeyCode.Q, KeyCode.E };
try
{
    for (int omitted = 3; omitted >= 0; --omitted)
    {
        var data = catalog.Read();
        data.spells = catalog.spells.Take(3).Select(s => s.id).ToArray();
        data.bindings = keys.Select(k => (int)k).ToArray();
        Check(catalog.Save(data), "base");
        await Click("Armory");
        await Click("Spells");
        if (omitted < 3)
        {
            await Click("Arcane Dash");
            await Click("Spell slot " + (omitted + 1));
        }
        if (omitted == 1)
        {
            var ui = Object.FindFirstObjectByType<Armory>();
            for (int i = 0; i < 3; i++)
            {
                await Click("Bind " + (i + 1));
                Check(!ui.CaptureBinding(KeyCode.Alpha1) && !ui.CaptureBinding(KeyCode.W), "reject conflicts");
                Check(ui.CaptureBinding(new[]{KeyCode.T,KeyCode.Y,KeyCode.U}[i]), "rebind " + i);
            }
        }
        await Click("Save loadout");
        await Enter(omitted % 2 == 0 ? "Distributed Cover" : "Mostly Open");
        var b = Object.FindFirstObjectByType<SpellBook>();
        var inv = b.GetComponent<WeaponInventory>();
        var player = b.GetComponent<PlayerHealth>();
        Check(b.Mana < 10 && b.At(0) && b.At(1) && b.At(2), "fresh spell slots");
        for (int i = 0; i < 3; ++i)
        {
            Check(b.At(i) == catalog.spells[i == omitted ? 3 : i], "loadout " + omitted);
            Check(b.Binding(i) == (omitted == 1 ? new[]{KeyCode.T,KeyCode.Y,KeyCode.U}[i] : keys[i]), "binding");
        }
        Check(b.GetComponent<PlayerMovement>().enabled, "movement active");
        var body = b.GetComponent<Rigidbody>();
        body.rotation = Quaternion.identity;
        Physics.SyncTransforms();
        Vector3 start = body.position;
        b.Restore(1000);
        if (omitted == 3)
        {
            Check(b.TryCast(2, Vector3.forward), "shield");
            int actual = 0;
            player.OnDamageTaken += amount => actual += amount;
            int hp = player.currentHealth;
            player.TakeDamage(20);
            Check(hp - player.currentHealth == 4 && actual == 4, "actual shield damage");
            var contact = Target(start + Vector3.right * 1.3f);
            await Seconds(.18f);
            Check(contact.currentHealth == 83, "one contact burn " + contact.currentHealth);
            Object.Destroy(contact.gameObject);
            await Task.Yield();
            var line = new[] { Target(start + Vector3.forward * 2), Target(start + Vector3.forward * 4),
                               Target(start + Vector3.forward * 6) };
            Check(b.TryCast(1, Vector3.forward), "chain");
            Check(line.All(e=>e.Stunned), "all links stunned");
            var hpLine = line.Select(e => e.currentHealth).ToArray();
            Check(hpLine.SequenceEqual(new[]{19,39,54}), "chain falloff " + string.Join(",",hpLine));
            Check(!b.TryCast(0, Vector3.forward), "not enough mana");
            b.Restore(1000);
            Check(!b.TryCast(1, Vector3.forward) && b.TryCast(0, Vector3.forward), "independent cooldowns");
            Check(b.Remaining(0) > b.At(0).cooldown - .25f && b.Remaining(1) > b.At(1).cooldown - .25f && b.Remaining(2) > 10, "simultaneous clocks");
            await Seconds(b.At(2).duration + .15f);
            Check(!b.GetComponent<SpellActions>().Protected && b.Remaining(1) == 0 && b.Remaining(2) > 0, "expiry");
        }
        else
        {
            var enemy = Target(start + Vector3.forward * 1.6f);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = start + new Vector3(0, 1, 4);
            wall.transform.localScale = new Vector3(6, 2, .2f);
            wall.layer = LayerMask.NameToLayer("Shootable");
            Physics.SyncTransforms();
            Check(b.TryCast(omitted, Vector3.forward), "dash");
            float distance = (body.position - start).z;
            Check(distance > 2.5f && distance < 3.5f && b.Mana == 850, "dash through enemy up to wall " + distance);
            Check(!b.TryCast(omitted, Vector3.forward), "dash timer");
            await Seconds(.18f);
            float landed = (b.transform.position - start).z;
            Check(landed > 2.5f && landed < 3.6f, "stay past enemy after movement ticks " + landed);
        }
        Check(inv.ActiveIndex == 0 && inv.AmmoAt(0).ammo == inv.DefinitionAt(0).magazine, "weapon unchanged");
        Object.FindFirstObjectByType<Pause>().exit();
        await Wait.Until(() => GameObject.Find("Replay"));
        await Click("Replay");
        var fresh = Object.FindFirstObjectByType<SpellBook>();
        Check(fresh && fresh != b && fresh.Mana < 10 && fresh.At(0) == b.At(0) &&
              fresh.Binding(1) == b.Binding(1) && fresh.Remaining(0) == 0, "replay");
        Object.FindFirstObjectByType<Pause>().exit();
        await Wait.Until(() => GameObject.Find("Main Menu"));
        await Click("Main Menu");
    }
    Check(catalog.Save(initial), "restore smoke settings");
    return "PASS four sets, three rebound keys, chain 80/60/45, shield, dash, costs, independent clocks and Replay";
}
finally { Time.timeScale = 0; }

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
        if (!(behaviour is EnemyHealth) && !(behaviour is AudioSource)) behaviour.enabled = false;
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
data.spells = new[] {"tornado", "", ""};
Check(catalog.Save(data), "set default spell");
string result = "";
try
{
    foreach (string room in new[] {"Mostly Open", "Distributed Cover"})
    {
        bool tornado = room == "Mostly Open";
        await Enter(room);
        var book = Object.FindFirstObjectByType<SpellBook>();
        var managers = Object.FindObjectsByType<ItemManager>(FindObjectsSortMode.None);
        var supplies = managers.Single(m => m.item.GetComponent<ManaItem>());
        Check(managers.Single(m => m.item.GetComponent<HealthPotion>()).spawnPoints.Length == 10 &&
            managers.Single(m => m.item.GetComponent<AmmoItem>()).spawnPoints.Length == 14, "supply budgets");
        var path = new UnityEngine.AI.NavMeshPath();
        Check(supplies.spawnPoints.Length >= 5, "minimum mana points " + supplies.spawnPoints.Length);
        foreach (var point in supplies.spawnPoints)
            Check(UnityEngine.AI.NavMesh.CalculatePath(book.transform.position, point.position,
                  UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete,
                  "accessible " + point.position);
        result += room + " " + supplies.spawnPoints.Length + " points. ";
        Check(book.Mana < 5f && !book.TryCast(0, Vector3.forward) && book.Remaining(0) == 0, "start");
        Check((bool)book.At(0) == tornado, "spell equipped " + room);
        await Seconds(.55f);
        Check(book.Mana > 5f, "passive mana");
        var victim = Target(new Vector3(0,100,0));
        float before = book.Mana;
        victim.TakeDamage(120, victim.transform.position, book);
        victim.TakeDamage(120, victim.transform.position, book);
        Check(Mathf.Abs(book.Mana - before - victim.manaReward) < .01f, "one reward " + book.Mana);
        supplies.SendMessage("Spawn");
        var bottle = Object.FindFirstObjectByType<ManaItem>();
        before = book.Mana;
        int scoreBeforeBottle = ScoreManager.Instance.CurrentScore;
        bottle.transform.position = book.transform.position + Vector3.up * .4f;
        await Wait.Until(() => !bottle, timeoutMs: 2000);
        Check(ScoreManager.Instance.CurrentScore == scoreBeforeBottle+2, "one bottle awards two points");
        Check(book.Mana >= before + 250 && book.Mana < before + 260 && supplies.ItemAmount == 0 &&
              supplies.SpawnPointsList.Count == supplies.spawnPoints.Length, "pickup");
        if (tornado)
        {
            book.Restore(1000);
            Check(book.Mana == 1000 && book.TryCast(0, Vector3.forward) && book.Mana == 300, "cost");
            await Seconds(.42f);
            Check(Object.FindFirstObjectByType<Tornado>(), "vortex");
            book.Restore(1000);
            Check(!book.TryCast(0, Vector3.forward) && book.Remaining(0) > book.At(0).cooldown - 1f, "full mana still locked");
            var pause = Object.FindFirstObjectByType<Pause>();
            pause.pause();
            await Task.Yield();
            float lockTime = book.Remaining(0);
            await Task.Delay(150);
            Check(book.Remaining(0) == lockTime && book.Mana == 1000, "frozen clock");
            pause.resume();
            pause.exit();
            await Wait.Until(() => GameObject.Find("Replay"));
            await Click("Replay");
            var fresh = Object.FindFirstObjectByType<SpellBook>();
            Check(fresh && fresh != book && fresh.Mana < 5f && fresh.Remaining(0) == 0, "replay mana");
        }
        Object.FindFirstObjectByType<Pause>().exit();
        await Wait.Until(() => GameObject.Find("Main Menu"));
        await Click("Main Menu");
        data.spells = tornado ? new[] {"","",""} : new[] {"tornado","",""};
        Check(catalog.Save(data), "toggle tornado");
    }
    return "PASS " + result + "mana, kills, bottle, cooldown, pause, no spells, replay";
}
finally { Time.timeScale = 0; }

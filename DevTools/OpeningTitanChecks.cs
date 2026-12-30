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
Check(Application.isPlaying && SceneManager.GetActiveScene().name == "Menu" &&
    SessionState.GetBool("ZombtoyValidation.SmokeSession", false), "smoke session");
try
{
    foreach (var type in new[]{"Rocket Titan", "Pulse Titan"})
    {
        await Click("Armory");
        await Click("Spells");
        await Click("Grenade");
        await Click("Spell slot 1");
        await Click("Save loadout");
        await Click("Button");
        await Click("Game Testing");
        await Click(type);
        await Click(type == "Rocket Titan" ? "Distributed Cover" : "Mostly Open");
        await Click("Start Test");
        await Wait.Until(() => Object.FindFirstObjectByType<SpellBook>());
        await Task.Yield();
        Check(Object.FindFirstObjectByType<SpellBook>().At(0).id == "grenade", "Armory assignment");
        var boss = Object.FindFirstObjectByType<EnemyTargetShooting>();
        Check(boss && boss.rocketBattery == (type == "Rocket Titan"), "selected " + type);
        Check(boss.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh, "spawn position");
        Object.FindFirstObjectByType<Pause>().exit();
        await Wait.Until(() => GameObject.Find("Main Menu"));
        await Click("Main Menu");
    }
    return "PASS Grenade equipped through Armory, Rocket Titan on Distributed Cover, Pulse Titan on Mostly Open";
}
finally { Time.timeScale = 0; }

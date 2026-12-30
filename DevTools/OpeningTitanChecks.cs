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
    foreach (var type in new[]{"Distributed Cover", "Mostly Open"})
    {
        await Click("Armory");
        await Click("Spells");
        await Click("Grenade");
        await Click("Spell slot 1");
        await Click("Turret");
        await Click("Spell slot 2");
        await Click("Save loadout");
        await Click("Button");
        await Click("Game Testing");
        await Click("Titan Zombunny");
        await Click(type);
        await Click("Start Test");
        await Wait.Until(() => Object.FindFirstObjectByType<SpellBook>());
        await Task.Yield();
        Check(Object.FindFirstObjectByType<SpellBook>().At(0).id == "grenade" && Object.FindFirstObjectByType<SpellBook>().At(1).id == "turret", "Armory assignment");
        var boss = Object.FindFirstObjectByType<EnemyTargetShooting>();
        Check(boss && !boss.rocketBattery && boss.rocket && boss.duck && boss.smallRocket, "selected " + type);
        Check(boss.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh, "spawn position");
        Object.FindFirstObjectByType<Pause>().exit();
        await Wait.Until(() => GameObject.Find("Main Menu"));
        await Click("Main Menu");
    }
    return "PASS Grenade equipped through Armory, unified Titan on both layouts";
}
finally { Time.timeScale = 0; }

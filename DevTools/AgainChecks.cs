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
    SessionState.GetBool("ZombtoyValidation.SmokeSession", false), "start in Menu with prefs backed up");
var catalog = EquipmentCatalog.Current;
try
{
    Check(catalog.Read().guns.Take(4).SequenceEqual(new[]{"","shotgun","","cryo-pistol"}), "persisted gaps");
    await Click("Button");
    await Click("Isometric");
    var player = Object.FindFirstObjectByType<WeaponInventory>();
    Check(player.ActiveIndex == 1 && !player.Equip(0) && !player.Equip(2) && player.TryFire(), "first run");
    Check(!catalog.Save(catalog.Read()), "locked while playing");
    Check(!ScoreManager.HasFinalizedRun() && ScoreManager.GetScore() == 0, "zero-score exit");
    Object.FindFirstObjectByType<Pause>().exit();
    await Wait.Until(()=>SceneManager.GetActiveScene().name == "Menu 1");
    await Task.Yield();
    var again = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b =>
        b.GetComponentsInChildren<Text>().Any(t => t.text.Trim() == "Again"));
    await Click(again.name);
    var fresh = Object.FindFirstObjectByType<WeaponInventory>();
    Check(fresh && fresh != player && fresh.ActiveIndex == 1 && fresh.AmmoAt(1).ammo == 6 &&
          !fresh.AmmoAt(0) && !fresh.AmmoAt(2) && fresh.DefinitionAt(3).id == "cryo-pistol", "Again");
    SceneManager.LoadScene("Menu");
    await Wait.Until(() => SceneManager.GetActiveScene().name == "Menu");
    var data = catalog.Read();
    data.guns = catalog.weapons.Take(catalog.SlotCount).Select(d=>d.id).ToArray();
    Check(catalog.Save(data), "restore smoke slots");
    return "PASS Play restart, saved gaps, no Armory edits during play, Again with fresh ammo";
}
finally { Time.timeScale = 0; }

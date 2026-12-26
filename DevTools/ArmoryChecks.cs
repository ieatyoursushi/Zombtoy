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
var path = EquipmentCatalog.SavePath;
var data = catalog.Read();
data.guns = catalog.weapons.Take(4).Select(w => w.id).ToArray();
System.Array.Resize(ref data.guns,catalog.SlotCount);
Check(catalog.Save(data), "reset smoke loadout");
await Click("Armory");
for (int j = 0; j < 4; j++)
{
    await Click("Choose weapon " + (j + 1));
    var preview = Object.FindFirstObjectByType<WeaponPreview>();
    var camera = GameObject.Find("Armory stage").GetComponent<Camera>();
    var model = GameObject.Find("Turntable");
    Check(!model.GetComponentInChildren<Ammo>() && !model.GetComponentInChildren<WeaponMotion>(), "visual only");
    var drag = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
        { delta = new Vector2(50,0) };
    for (int step = 0; step < 12; step++)
    {
        preview.OnDrag(drag);
        foreach (var part in model.GetComponentsInChildren<MeshFilter>())
        {
            var bounds = part.sharedMesh.bounds;
            for(int n=0;n<8;n++)
            {
                var v = bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((n&1)==0?-1:1, (n&2)==0?-1:1, (n&4)==0?-1:1));
                var p = camera.WorldToViewportPoint(part.transform.TransformPoint(v));
                Check(p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1, "preview fit " + j + " " + p);
            }
        }
    }
}
await Click("Choose weapon 1");
await Click("Weapon slot 2");
await Click("Weapon slot 1");
await Click("Unequip");
await Click("Choose weapon 3");
await Click("Unequip");
await Click("Choose weapon 4");
await Click("Unequip");
await Click("Choose weapon 2");
await Click("Unequip");
Check(GameObject.Find("Weapon slot 2").GetComponentInChildren<Text>().text.Contains("Shotgun"),"last weapon");
await Click("Choose weapon 4");
await Click("Weapon slot 4");
await Click("Save loadout");
Check(!GameObject.Find("Armory stage"), "preview cleanup");
Check(catalog.Read().guns.Take(4).SequenceEqual(new[] {"","shotgun","","cryo-pistol"}), "saved gaps");
data.guns = new[]{"shotgun","shotgun","",""};
System.Array.Resize(ref data.guns,catalog.SlotCount);
Check(!catalog.Save(data), "reject duplicate");
data.guns = new[]{"","","",""};
System.Array.Resize(ref data.guns,catalog.SlotCount);
Check(!catalog.Save(data), "reject empty");
data.guns = new[]{"old","shotgun","","old"};
Check(catalog.Resolve(data).Count(w => w) == 1, "salvage known weapon");
return "PASS rotation, clean preview, guard, assignment and sparse save " + path;

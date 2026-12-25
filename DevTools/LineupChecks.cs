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

async Task Seconds(float duration)
{
    float end = Time.time + duration;
    await Wait.Until(() => Time.time >= end);
}
try
{
    await Enter("Distributed Cover");
    var inv = Object.FindFirstObjectByType<WeaponInventory>();
    var lamp = inv.GetComponentInChildren<flashlight>(true).GetComponent<Light>();
    lamp.enabled = true;
    var gun = inv.transform.Find("Gun").GetComponent<SkinnedMeshRenderer>();
    var original = inv.AmmoAt(0).GetComponentInChildren<MeshFilter>();
    Check(!gun.enabled && original.sharedMesh.vertexCount == gun.sharedMesh.vertexCount && original.GetComponent<Renderer>().sharedMaterial == gun.sharedMaterial,
          "original machine gun");
    var launcher = inv.AmmoAt(2);
    inv.Equip(2);
    await Seconds(.23f);
    Check(inv.Drawing && !inv.TryFire(), "launcher lock");
    Check(inv.Equip(3) && !inv.TryFire() && !launcher.gameObject.activeSelf, "interrupt draw");
    await Seconds(.22f);
    Check(inv.TryFire() && launcher.ammo == 3, "only pistol fires");
    for (int j = 0; j < 4; ++j)
    {
        var ammo = inv.AmmoAt(j);
        var d = inv.DefinitionAt(j);
        var view = ammo.GetComponent<WeaponMotion>().Model;
        Check(inv.Equip(j) && d.drawClip && inv.Drawing && !inv.TryFire(), "draw " + j);
        Check(view.parent.localPosition.z < -d.muzzleOffset.z - .1f, "draw pose " + j);
        await Wait.Until(() => !inv.Drawing);
        await Task.Yield();
        Check(Vector3.Distance(view.TransformPoint(d.muzzleOffset), ammo.transform.position) < .01f,
            "muzzle " + d.name);
        Check(lamp.enabled && inv.GetComponentsInChildren<Ammo>().Length == 1, "lamp and visible gun");
        Check(inv.TryFire(), "shot " + d.name);
        await Task.Yield();
        Check(view.localPosition.z < 0 && inv.TryReload(), "kick and reload " + d.name);
        await Seconds(.13f);
        Check(Quaternion.Angle(view.localRotation, Quaternion.identity) > 1, "reload pose");
    }
    var test = Object.Instantiate(inv.DefinitionAt(2));
    test.overrideDrawTime = true;
    test.drawSeconds = .91f;
    Check(test.DrawDuration == .91f && inv.DefinitionAt(2).DrawDuration < .6f, "independent override");
    Object.Destroy(test);
    return "PASS all four draws, original mesh and texture, interrupted launcher, muzzle, lamp, recoil and reload";
}
finally { Time.timeScale = 0; }

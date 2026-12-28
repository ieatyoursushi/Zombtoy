// Unity Pipeline script eval. Start in Play Mode from Menu, inside a validation smoke session.
// Exercises real scene buttons and weapon actions, without synthesizing hardware input.
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Linq;
using System.Threading.Tasks;

void Check(bool condition, string label)
{
    if (!condition) throw new System.Exception("M7.1 failed at " + label);
}

async Task Open(string button, string expected)
{
    GameObject.Find(button).GetComponent<Button>().onClick.Invoke();
    await Wait.Until(() => SceneManager.GetActiveScene().name == expected);
    await Task.Yield();
    await Task.Yield();
}

async Task Pickup(WeaponInventory target)
{
    var manager = Object.FindObjectsByType<ItemManager>(FindObjectsSortMode.None)
        .Single(m => m.item.GetComponent<AmmoItem>());
    int available = manager.SpawnPointsList.Count;
    int score = ScoreManager.Instance.CurrentScore;
    manager.SendMessage("Spawn");
    var item = Object.FindObjectsByType<AmmoItem>(FindObjectsSortMode.None)
        .Single(p => p.gameObjectSpawnPoint && p.itemManager == manager);
    Check(manager.SpawnPointsList.Count == available - 1, "spawn point claimed");
    item.transform.position = target.transform.position + Vector3.up * .35f;
    await Wait.Until(() => !item, timeoutMs: 2000);
    Check(ScoreManager.Instance.CurrentScore == score + 1 && manager.ItemAmount == 0 &&
          manager.SpawnPointsList.Count == available, "one pickup, one score and one released point");
}

// Suppress unrelated player scripts. Set the four slots on a temporary inactive rig
// before its first Awake, exactly as the serialized scene does.
WeaponInventory Fixture(WeaponDefinition[] entries, WeaponBar live)
{
    var rig = new GameObject("M7.1 fixture");
    rig.SetActive(false);
    rig.tag = "Player";
    rig.transform.position = Vector3.up * 100;
    rig.AddComponent<Rigidbody>().isKinematic = true;
    rig.AddComponent<CapsuleCollider>();
    rig.AddComponent<PlayerHealth>().enabled = false;
    var inventory = rig.AddComponent<WeaponInventory>();
    var bar = new GameObject("Test bar", typeof(RectTransform)).AddComponent<WeaponBar>();
    bar.transform.SetParent(rig.transform, false);
    EditorUtility.CopySerialized(live, bar);
    var serialized = new SerializedObject(inventory);
    serialized.FindProperty("bar").objectReferenceValue = bar;
    for (int i = 0; i < entries.Length; i++)
        serialized.FindProperty("loadout").GetArrayElementAtIndex(i).objectReferenceValue = entries[i];
    serialized.ApplyModifiedPropertiesWithoutUndo();
    rig.SetActive(true);
    return inventory;
}

Check(Application.isPlaying && SceneManager.GetActiveScene().name == "Menu", "start in Menu");
Check(SessionState.GetBool("ZombtoyValidation.SmokeSession", false), "begin a smoke session before Play");
try
{
    var catalog=EquipmentCatalog.Current;
    var setup=catalog.Read();
    setup.guns=catalog.weapons.Take(catalog.SlotCount).Select(w=>w.id).ToArray();
    Check(catalog.Save(setup),"full smoke layout");
    await Open("Button", "Menu 4");
    await Open("Isometric", "Level1");
    var player = Object.FindFirstObjectByType<WeaponInventory>();
    var bar = Object.FindFirstObjectByType<WeaponBar>();
    var defs = Enumerable.Range(0, 4).Select(player.DefinitionAt).ToArray();
    Check(player.ActiveIndex == 0 && defs.All(d => d && d.icon) &&
          player.GetComponentsInChildren<Ammo>(true).Length == catalog.SlotCount, "full catalog width");
    await Pickup(player);
    for (int i = 0; i < defs.Length; i++)
    {
        var d = defs[i];
        Check(player.AmmoAt(i).Capacity == Mathf.Min(d.startingReserve + d.PickupRounds, d.maxReserve)
              && player.AmmoAt(i).ammo == d.magazine, "initial refill " + d.id);
    }
    await Task.Yield();
    Check(!GameObject.Find("AmmoText"), "standalone ammo hidden");
    for (int i = 0; i < defs.Length; i++)
    {
        var counter = (bar.transform.Find("Window/Track") ?? bar.transform).Find($"Slot {i + 1}/Panel/Ammo").GetComponent<Text>();
        Check(counter.text == $"{player.AmmoAt(i).ammo} / {player.AmmoAt(i).Capacity}", "slot ammo");
    }
    Check(player.TryFire() && !player.TryFire(), "machine gun interval");
    Check(player.Equip(2) && !player.TryFire() && player.Equip(1) && player.Drawing, "interrupt draw");
    await Wait.Until(() => !player.Drawing);
    var shell = player.AmmoAt(1);
    Check(player.TryFire() && shell.ammo == defs[1].magazine - 1 &&
          Object.FindObjectsByType<Pellet>(FindObjectsSortMode.None).Length == defs[1].pelletCount, "one shell, one fan");
    Check(player.TryReload() && !player.TryFire(), "reload locks fire");
    var pause = Object.FindFirstObjectByType<Pause>();
    pause.pause();
    await Task.Yield();
    float progress = shell.ReloadProgress;
    await Task.Delay(120);
    Check(shell.ReloadProgress == progress && !player.Equip(0) && !player.TryFire(), "pause");
    pause.resume();
    Check(player.Equip(3) && !shell.IsReloading && shell.Capacity == defs[1].maxReserve &&
          shell.ammo == defs[1].magazine - 1, "cancel reload");
    await Wait.Until(() => !player.Drawing);
    Check(player.TryFire() && Object.FindFirstObjectByType<IceBullet>(), "cryo projectile");
    Check(player.Equip(2), "equip rocket");
    await Wait.Until(() => !player.Drawing);
    Check(player.TryFire() && Object.FindFirstObjectByType<Rocket>(), "rocket projectile");

    Check(!WeaponInventory.ValidLoadout(new WeaponDefinition[4]) &&
          !WeaponInventory.ValidLoadout(new[] { defs[1], null, null, defs[1] }), "empty and duplicate IDs");
    var sparse = Fixture(new[] { null, defs[1], null, defs[3] }, bar);
    Check(sparse.ActiveIndex == 1 && !sparse.Equip(0) && !sparse.Equip(2), "skip gaps");
    await Pickup(sparse);
    Check(sparse.AmmoAt(3).Capacity == defs[3].startingReserve + defs[3].magazine &&
          sparse.AmmoAt(1).Capacity == defs[1].maxReserve, "stowed refill and cap");
    Check(sparse.TryFire() && sparse.Equip(3) && sparse.Equip(1), "switch back");
    await Wait.Until(() => !sparse.Drawing);
    Check(!sparse.TryFire(), "switching cannot bypass shot interval");
    Check(sparse.TryReload(), "reload after switch");
    await Wait.Until(() => !sparse.AmmoAt(1).IsReloading);
    Check(sparse.AmmoAt(1).ammo == defs[1].magazine && sparse.AmmoAt(1).Capacity == Mathf.Min(defs[1].startingReserve+defs[1].magazine,defs[1].maxReserve) - 1,
          "reload exactly one missing round");
    Object.Destroy(sparse.gameObject);

    var variant = Object.Instantiate(defs[0]);
    variant.displayName = "Test variant";
    variant.magazine = 2;
    variant.startingReserve = 1;
    variant.maxReserve = 4;
    variant.shotInterval = .02f;
    variant.reloadSeconds = .1f;
    variant.id = defs[0].id;
    Check(!WeaponInventory.ValidLoadout(new[] { defs[0], null, null, variant }), "duplicate ID across definitions");
    variant.id = "probe";
    var single = Fixture(new[] { null, null, variant, null }, bar);
    Check(single.ActiveIndex == 2 && single.TryFire() && single.AmmoAt(2).ammo == 1 &&
          single.GetComponentInChildren<WeaponBar>().transform.Find("Slot 3/Panel/Name").GetComponent<Text>().text
          == variant.displayName, "variant label and shots");
    await Task.Delay(80);
    Check(single.TryFire(), "empty variant");
    await Wait.Until(() => single.AmmoAt(2).ammo == 1);
    Check(single.AmmoAt(2).Capacity == 0 && !single.TryReload(), "auto reload with partial reserve");
    await Pickup(single);
    Check(single.AmmoAt(2).Capacity == 2, "variant pickup");
    Object.Destroy(single.gameObject);
    Object.Destroy(variant);

    Check(player.TryReload(), "start reload before death");
    player.GetComponent<PlayerHealth>().TakeDamage(10000);
    Check(!player.enabled && !player.TryFire() && !player.Equip(0) && !player.AmmoAt(2).IsReloading &&
          !bar.gameObject.activeSelf, "death locks inventory");
    SceneManager.LoadScene("Level1");
    await Wait.Until(() => !player);
    await Task.Yield();
    var fresh = Object.FindFirstObjectByType<WeaponInventory>();
    Check(fresh.ActiveIndex == 0 && !fresh.Drawing && Enumerable.Range(0, 4).All(i =>
          fresh.AmmoAt(i).ammo == defs[i].magazine && fresh.AmmoAt(i).Capacity == defs[i].startingReserve &&
          !fresh.AmmoAt(i).IsReloading), "fresh retry");
    return "PASS M7.1 inventory, bar, weapons, pickups, sparse loadout, variant, death and scene reload";
}
finally
{
    Time.timeScale = 0; // Keep the final frame available for inspection until Play Mode stops.
}

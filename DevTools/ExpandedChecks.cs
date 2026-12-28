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

EnemyHealth Target(Vector3 position, string prefabName="Zombunny")
{
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/"+prefabName+".prefab");
    var inactive = new GameObject("Setup");
    inactive.SetActive(false);
    var root = Object.Instantiate(prefab, position, Quaternion.identity, inactive.transform);
    foreach (var behaviour in root.GetComponents<Behaviour>())
        if (behaviour is AudioSource audio) audio.mute=true;
        else if (!(behaviour is EnemyHealth)) behaviour.enabled = false;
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
Check(Application.isPlaying && SceneManager.GetActiveScene().name == "Menu" &&
    SessionState.GetBool("ZombtoyValidation.SmokeSession", false), "isolated Menu");
var initial = catalog.Read();
var defaults = catalog.Read();
defaults.spells = catalog.spells.Take(3).Select(s=>s.id).ToArray();
defaults.bindings = SpellSlots.Default.Select(k=>(int)k).ToArray();
Check(catalog.Save(defaults),"test defaults");
int previous = catalog.weaponSlots;
try
{
    Check(catalog.weapons.Length >= 7 && catalog.weapons.All(w => w.IsValid && w.icon && w.model), "catalog");
    foreach (int count in new[]{4, 5, 6})
    {
        catalog.weaponSlots = count;
        var data = catalog.Read();
        Check(data.guns.Length == count, "normalize old length");
        if (count > 4) Check(data.guns[3]=="katana" && data.guns[count-1]=="", "preserve order and gaps on resize");
        data.guns = catalog.weapons.Take(count).Select(w => w.id).ToArray();
        Check(catalog.Save(data), "save");
        await Click("Armory");
        await Click("Next page");
        for (int i=0; i<3; ++i)
        {
            await Click("Choose weapon " + (i+1));
            Check(GameObject.Find("Turntable").GetComponentInChildren<MeshRenderer>(), "preview");
        }
        await Click("Weapon slot 4");
        await Click("Save loadout");
        Check(catalog.Read().guns[3] == "katana", "assign katana");
        await Enter("Mostly Open");
        var inv=Object.FindFirstObjectByType<WeaponInventory>();
        var bar=Object.FindFirstObjectByType<WeaponBar>();
        Check(inv.SlotCount == count && bar.FirstVisible == 0, "runtime width");
        var move=inv.GetComponent<PlayerMovement>();
        float speed=move.EffectiveSpeed;
        var book=inv.GetComponent<SpellBook>();
        var health=inv.GetComponent<PlayerHealth>();
        var balance=health.healthSlider.transform.Find("Mana/Fill");
        book.Restore(520);
        await Task.Yield();
        Check(balance && Mathf.Abs(balance.localScale.x - book.Mana/SpellBook.MaxMana) < .01f, "mana fill");
        var labels=Object.FindFirstObjectByType<SpellBar>().GetComponentsInChildren<Text>();
        Check(labels.Count(t=>t.text=="Q" || t.text=="E" || t.text=="RMB")==3,"bindings only");
        Check(labels.All(t=>!t.text.Contains("Mana") && !t.text.Contains("Tornado")),"compact spells");
        Check(inv.Equip(1), "switch second");
        await Seconds(.08f);
        var track=bar.transform.Find("Window/Track") as RectTransform;
        if (count>4) Check(track && track.anchoredPosition.x < 0 && track.anchoredPosition.x > -228, "animated shift");
        inv.Equip(2);
        Check(Mathf.Abs(move.EffectiveSpeed/speed - .8f)<.001f, "heavy");
        inv.Equip(3);
        Check(move.EffectiveSpeed > speed, "blade mobility");
        await Seconds(.56f);
        if(track) Check(Mathf.Abs(track.anchoredPosition.x + (count-4)*228)<1,"clamped end");
        if (count < 6)
        {
            Object.FindFirstObjectByType<Pause>().exit();
            await Wait.Until(()=>GameObject.Find("Main Menu"));
            await Click("Main Menu");
            continue;
        }
        Check(!SpellSlots.Available(KeyCode.Alpha5) && !SpellSlots.Available(KeyCode.Alpha6), "reserved inputs");
        move.enabled=false;
        var body=inv.GetComponent<Rigidbody>();
        body.position = Vector3.zero;
        body.rotation = Quaternion.identity;
        await Seconds(.12f);
        var grip=inv.transform.position + new Vector3(.39f,0,.02f);
        EnemyHealth At(float z,float x=0)
        {
            var e=Target(grip+new Vector3(x,0,z));
            e.currentHealth=600;
            return e;
        }
        var a=At(1.5f,.6f);
        var b=At(1.5f,-.6f);
        var outside=At(-1.2f);
        var ammo=inv.AmmoAt(3);
        Check(inv.TryFire() && !inv.TryReload() && ammo.Unlimited && a.currentHealth==600-inv.DefinitionAt(3).directDamage &&
              b.currentHealth==600-inv.DefinitionAt(3).directDamage && outside.currentHealth==600, "sword arc");
        Object.Destroy(a.gameObject);
        Object.Destroy(b.gameObject);
        Check(inv.Equip(4),"flame");
        await Seconds(.4f);
        a=At(2.9f);
        b=At(3.5f,.62f);
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=grip+new Vector3(0,.6f,1.8f);
        wall.transform.localScale=new Vector3(4,2,.1f);
        wall.layer=LayerMask.NameToLayer("Shootable");
        Physics.SyncTransforms();
        Check(inv.TryFire() && a.currentHealth==600 && b.currentHealth==600, "flame cover");
        wall.SetActive(false);
        await Seconds(.24f);
        ammo=inv.AmmoAt(4);
        Check(ammo.ammo==59 && ammo.Capacity==180,"fuel");
        float start=Time.time;
        while(Time.time-start<.96f){inv.TryFire();await Task.Yield();}
        Check(ammo.ammo==59-Mathf.CeilToInt(.96f/inv.DefinitionAt(4).shotInterval) && a.currentHealth<522 && b.currentHealth==a.currentHealth &&
            a.GetComponents<EmberBurn>().Length==1,"uniform burn and damage "+ammo.ammo+" "+a.currentHealth);
        int before=a.currentHealth;
        Check(inv.Equip(5), "sniper");
        await Seconds(.65f);
        Check(a.currentHealth<before && !ammo.GetComponent<AudioSource>().isPlaying, "lingering burn");
        Object.Destroy(a.gameObject);
        Object.Destroy(b.gameObject);
        a=At(12);
        ammo=inv.AmmoAt(5);
        await Seconds(.08f);
        var line=ammo.GetComponent<LineRenderer>();
        Check(line.enabled && line.endWidth>.05f, "lock");
        wall.SetActive(true); Physics.SyncTransforms();
        Check(inv.TryFire() && a.currentHealth==300, "precision through cover");
        await Seconds(.14f);
        Check(ammo.IsReloading && !line.enabled && ammo.reloadAudio.clip,"bolt");
        var counter=track.Find("Slot 6/Panel/Ammo").GetComponent<Text>();
        Check(counter.text=="5","single counter "+counter.text);
        inv.Refill();
        Check(ammo.Capacity==6, "one spare");
        wall.SetActive(false);
        await Seconds(2.96f);
        Check(inv.TryFire() && a.currentHealth==0, "300 precision hit "+a.currentHealth);
        Object.Destroy(a.gameObject);
        inv.Equip(2);
        await Seconds(.65f);
        a=At(5);
        b=At(5,1.4f);
        var outer=At(5,3.4f);
        var immune=Target(grip+new Vector3(-1.6f,0,5),"Clown");
        immune.currentHealth=600;
        Check(immune.GetAttribute("blast_immunity"),"Clown prefab immunity");
        Check(inv.TryFire(),"rocket");
        await Seconds(.55f);
        Check(a.currentHealth==430 && b.currentHealth==480 && outer.currentHealth==535 && immune.currentHealth==600,
            $"rocket tiers {a.currentHealth} {b.currentHealth} {outer.currentHealth} {immune.currentHealth}");
        Check(inv.AmmoAt(2).IsReloading && inv.AmmoAt(2).reloadAudio.clip, "rocket reload");
        inv.Equip(0);
        await Seconds(.56f);
        Check(!inv.AmmoAt(2).IsReloading && Mathf.Abs(track.anchoredPosition.x)<.5f,"reverse shift");
        Object.Destroy(a.gameObject);
        immune.transform.position=grip+Vector3.forward*4;
        await Seconds(.36f);
        inv.Equip(2);
        await Seconds(2.1f);
        Check(inv.TryFire(), "fire at clown");
        var rocket=Object.FindObjectsByType<Rocket>(FindObjectsSortMode.None)
            .First(r=>!r.collided);
        await Seconds(.32f);
        Check(rocket && rocket.collided && rocket.explosion.isPlaying, "absorbed VFX");
        Check(immune.currentHealth==600 && b.currentHealth==480, "absorbed direct shot");
        Check(catalog.spells.Skip(1).All(s=>s.castSound) && catalog.manaBottle.pickup,"spell and bottle sound references");
    }
    Object.FindFirstObjectByType<Pause>().exit();
    await Wait.Until(()=>GameObject.Find("Main Menu"));
    await Click("Main Menu");
    catalog.weaponSlots=previous;
    Check(catalog.Save(initial), "restore smoke save");
    return "PASS 4/5/6 slots, menu, movement, mana, slide, sword, flame, sniper, rocket 170/120/65/0 and SFX";
}
finally
{
    catalog.weaponSlots=previous;
    Time.timeScale=0;
}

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
var loadout = catalog.Read();
loadout.spells = new[] {"grenade","chain","tornado"};
Check(catalog.Save(loadout), "test loadout");
await Enter("Mostly Open");
EnemyManager.StopAllSpawning();
var book = Object.FindFirstObjectByType<SpellBook>();
var rb = book.GetComponent<Rigidbody>();
var hero = book.GetComponent<PlayerHealth>();
var home = rb.position;
var log = "";
void Bar(Slider bar)
{
    foreach (float hp in new[] {0f, 1f, bar.maxValue / 2, bar.maxValue})
    {
        bar.value = hp;
        Canvas.ForceUpdateCanvases();
        float ratio = bar.fillRect.rect.width / ((RectTransform)bar.fillRect.parent).rect.width;
        Check(Mathf.Abs(ratio - bar.normalizedValue) < .0001f, "HP ratio " + ratio + " at " + hp);
    }
}
GameObject Spawn(string name, Vector3 pos) => Object.Instantiate(
    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/" + name + ".prefab"), pos, Quaternion.identity);
try
{
    Bar(hero.healthSlider);
    var manager = Object.FindObjectsByType<ItemManager>(FindObjectsSortMode.None).Single(x => x.item.GetComponent<ManaItem>());
    manager.CancelInvoke();
    book.Restore(1000);
    int score = ScoreManager.Instance.CurrentScore;
    manager.SendMessage("Spawn");
    var bottle = Object.FindFirstObjectByType<ManaItem>();
    bottle.transform.position = home + Vector3.up * .42f;
    await Seconds(.2f);
    Check(bottle && book.Mana == 1000, "full bottle held");
    book.Drain(300);
    await Seconds(.17f);
    Check(!bottle && book.Mana >= 950 && manager.ItemAmount == 0 && ScoreManager.Instance.CurrentScore == score + 2, "standing pickup");
    foreach (var point in manager.spawnPoints)
    {
        book.Drain(300);
        var sample = Object.Instantiate(catalog.manaBottle, point.position, Quaternion.identity);
        rb.position = point.position - Vector3.up * .42f;
        await Seconds(.11f);
        Check(!sample, "missed pickup at " + point.position);
    }
    log += manager.spawnPoints.Length + " supply points, ";
    rb.position = home;
    await Seconds(.15f);
    var near = Target(home + Vector3.forward * 5);
    var far = Target(home + Vector3.forward * 10);
    var covered = Target(home + Vector3.forward * 7.5f);
    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
    wall.transform.position = home + new Vector3(0, 1.4f, 6.3f);
    wall.transform.localScale = new Vector3(5, 3, .24f);
    await Task.Yield();
    near.HPSlider.SetActive(true);
    Bar(near.EnemyBar);
    book.Restore(1000);
    Check(book.TryCast(0, Vector3.forward * 5) && book.Mana == 1000 &&
        book.ConfirmAim(Vector3.forward * 5) && book.Mana == 1000 - book.At(0).cost && !book.TryCast(0, Vector3.forward), "grenade payment");
    await Wait.Until(() => !Object.FindFirstObjectByType<Grenade>(),timeoutMs:3500,because:"grenade bounce and blast");
    Check(near.isDead && far.currentHealth == 99, "grenade " + near.currentHealth + "/" + far.currentHealth);
    Check(covered.currentHealth == 99, "blast cover");
    Object.Destroy(wall);
    Object.Destroy(covered.gameObject);
    Object.Destroy(far.gameObject);
    log += "HP geometry, grenade, ";
    var chain = book.At(1);
    var actors = new[] {"Zombunny","Giant Zombunny","Titan Zombunny"}.Select((name,i) => {
        var enemy = Target(Vector3.up * 99 + Vector3.forward * i * 2);
        enemy.sizeClass = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/" + name + ".prefab").GetComponent<EnemyHealth>().sizeClass;
        ArcStun.Apply(enemy, chain, false);
        return enemy;
    }).ToArray();
    await Seconds(.64f);
    Check(actors[0].Stunned && actors[1].Stunned && !actors[2].Stunned, "Titan recovery");
    await Seconds(.72f);
    Check(actors[0].Stunned && !actors[1].Stunned, "giant recovery");
    await Seconds(1);
    Check(!actors[0].Stunned, "normal recovery");
    foreach (var actor in actors) Object.Destroy(actor.gameObject);
    log += "three stun lengths, ";
    var giant = Spawn("Giant Zombunny",home + Vector3.forward * 3).GetComponent<EnemyHealth>();
    giant.GetComponent<EnemyMovement>().enabled = false;
    giant.GetComponent<EnemyAttack>().enabled = false;
    var agent = giant.GetComponent<UnityEngine.AI.NavMeshAgent>();
    await Seconds(.1f);
    agent.ResetPath();
    Vector3 before = giant.transform.position;
    book.Restore(1000);
    float refund = 0;
    book.Collected += value => refund += value;
    Check(book.TryCast(2, Vector3.forward) && book.Mana == 300 && book.Remaining(2) > 29, "vortex cost");
    await Seconds(.16f);
    var animation = hero.GetComponent<Animator>();
    Check(animation.GetLayerWeight(animation.GetLayerIndex("Gale")) > .8f && !Object.FindFirstObjectByType<Tornado>(), "inhale");
    await Seconds(.24f);
    var tornado = Object.FindFirstObjectByType<Tornado>();
    Check(tornado, "breath release");
    tornado.speed = 0;
    tornado.transform.position = before + Vector3.right * 1.65f;
    await Seconds(.92f);
    Check(animation.GetLayerWeight(animation.GetLayerIndex("Gale")) == 0, "animation recovery");
    float moved = Vector3.Distance(before,giant.transform.position);
    Check(moved < .15f && agent.enabled && Mathf.Abs(agent.speed - giant.NavAgent_Speed*.7f)<.01f, "grounded slow " + moved);
    log += "giant displacement " + moved.ToString("F2") + "m, refund " + refund;
    Check(refund > 0 && refund <= 36, "solo refund " + refund);
    for (int i = 0; i < 5; i++) Target(tornado.transform.position + Quaternion.Euler(0,72*i,0)*Vector3.forward*2);
    await Seconds(1.35f);
    Check(refund == 150, "pack cap " + refund);
    Object.Destroy(tornado.gameObject);
    await Seconds(.5f);
    Check(agent.speed < giant.NavAgent_Speed, "lingering slow");
    await Seconds(8);
    Check(Mathf.Abs(agent.speed - giant.NavAgent_Speed) < .01f, "pace restored");
    return "PASS " + log + ", pack cap " + refund;
}
finally { Time.timeScale = 0; }

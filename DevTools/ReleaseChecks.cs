using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Threading.Tasks;
void Check(bool ok,string why){if(!ok) throw new System.Exception(why);}
async Task Click(string name){
    GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    await Task.Yield();await Task.Yield();await Task.Yield();
}
Check(Application.isPlaying && SessionState.GetBool("ZombtoyValidation.SmokeSession",false),"smoke");
Time.timeScale=1;
if(SceneManager.GetActiveScene().name=="Menu"){SceneManager.LoadScene("Menu 2");await Wait.Until(()=>GameObject.Find("Bind Weapon 6")!=null);}
var ui=GameObject.Find("Canvas").GetComponent<Keybinds>();
var saved=PlayerPrefs.GetString("ArenaControls","");
var had=PlayerPrefs.HasKey("ArenaControls");
try{
    await Click("Bind Weapon 5");
    Check(!ui.Capture(KeyCode.W) && ui.Capture(KeyCode.Alpha6),"reject movement and swap");
    GameObject.Find("Music volume").GetComponent<Slider>().value=.22f;
    GameObject.Find("Sound effects volume").GetComponent<Slider>().value=.46f;
    await Click("Save");
    Check(Keybinds.extra5=="6" && Keybinds.extra6=="5","slot swap");
    SceneManager.LoadScene("Menu 2");
    await Wait.Until(()=>GameObject.Find("Bind Weapon 6")!=null);
    Check(Mathf.Abs(GameObject.Find("Music volume").GetComponent<Slider>().value-.22f)<.01f,"music");
    await Click("Reset defaults");
    await Click("Cancel");
    Check(Keybinds.extra5=="6","cancel");
    await Click("Button");
    await Wait.Until(()=>GameObject.Find("Isometric")!=null);
    await Click("Isometric");
    await Wait.Until(()=>Object.FindFirstObjectByType<SpellBook>()!=null);
    await Task.Delay(500);
    var b=Object.FindFirstObjectByType<SpellBook>();
    var mgr=Object.FindFirstObjectByType<MusicManager>();
    Check(mgr && Mathf.Abs(mgr.MusicVolume-.22f)<.01f && Mathf.Abs(mgr.SFXVolume-.46f)<.01f,"separate volume");
    Check(b.Mana>1 && b.Mana<40 && b.GetComponent<WeaponInventory>().SlotCount==6,"run");
    for(int i=0;i<10;i++){
        await Task.Yield();
        Check(Mathf.Abs(AudioListener.volume - mgr.MasterVolume*.46f)<.001f, "gameplay listener volume");
    }
    mgr.SetSFXVolume(0);
    await Task.Yield();
    Check(AudioListener.volume == 0 && !mgr.IsMuted && mgr.MusicVolume > 0, "silent effects only");
    mgr.SetSFXVolume(.46f);
    var camera=Camera.main;
    ExplosionShake.Emit(.18f);
    var shake=camera.GetComponent<ExplosionShake>();
    Check(shake && shake.Amplitude>.1f,"shake start");
    await Task.Delay(510);
    Check(shake.Amplitude==0,"settle");
    return "PASS slots 5-6, saved audio, cancel, arena, camera impulse, vsync "+QualitySettings.vSyncCount+" target "+Application.targetFrameRate;
}finally{
    if(had) PlayerPrefs.SetString("ArenaControls",saved);else PlayerPrefs.DeleteKey("ArenaControls");
    PlayerPrefs.Save();
    Time.timeScale=0;
}

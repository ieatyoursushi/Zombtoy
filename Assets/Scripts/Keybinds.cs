using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public sealed class Keybinds : MenuSheet
{
    static readonly string[] Defaults = { "1", "2", "3", "4", "5", "6", "r", "f" };
    static string[] keys = (string[])Defaults.Clone();
    public static string slot1Bind => keys[0];
    public static string slot2Bind => keys[1];
    public static string slot3Bind => keys[2];
    public static string slot4Bind => keys[3];
    public static string extra5 => keys[4];
    public static string extra6 => keys[5];
    public static string reloadBind => keys[6];
    public static string slot5Bind => keys[7]; // legacy flashlight alias
    static readonly string[] Channels = { "MasterVolume", "MusicVolume", "SFXVolume" };
    static readonly float[] Levels = { 1, .354f, 1 };
    readonly Text[] captions = new Text[8];
    readonly Slider[] sliders = new Slider[3];
    string[] draft;
    int listening = -1;
    Text hint, mute;
    bool muted;
    int[] spells;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        keys = PlayerPrefs.GetString("ArenaControls", "").Split(',');
        if (keys.Length != 8 || keys.Distinct().Count()!=8 || keys.Any(k=>k.Length!=1 || !"abcdefghijklmnopqrstuvwxyz0123456789".Contains(k)))
            keys = (string[])Defaults.Clone();
        AudioListener.volume = PlayerPrefs.GetInt("AudioMuted",0)==1 ? 0 :
            PlayerPrefs.GetFloat(Channels[0],1) * PlayerPrefs.GetFloat(Channels[2],1);
        QualitySettings.vSyncCount = 1;
#if UNITY_WEBGL && !UNITY_EDITOR
        Application.targetFrameRate = -1; // requestAnimationFrame
#else
        int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
        Application.targetFrameRate = hz > 0 ? hz : 120;
#endif
    }

    public static void Mount(Canvas canvas)
    {
        var ui = canvas.gameObject.AddComponent<Keybinds>();
        ui.display = canvas.GetComponentsInChildren<Text>(true).Select(t=>t.font)
            .FirstOrDefault(f=>f && f.name.ToLowerInvariant().Contains("luck")) ?? canvas.GetComponentInChildren<Text>().font;
        ui.body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach (Transform child in canvas.transform) child.gameObject.SetActive(false);
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        ui.Draw();
    }

    void Draw()
    {
        var p = transform;
        draft = (string[])keys.Clone();
        spells = EquipmentCatalog.Current.Read().bindings;
        muted = PlayerPrefs.GetInt("AudioMuted",0)==1;
        Backdrop(p,.63f);
        Label(p,"Settings",-540,423,610,82,Color.white,true);
        ButtonAt(p,"Reset defaults",188,425,357,78,ResetDraft);
        ButtonAt(p,"Cancel",490,425,205,78,Cancel);
        ButtonAt(p,"Save",738,425,214,78,Save,true);
        var panel = new Color32(12,20,29,226);
        Box(p,"Audio panel",-475,-37,737,722,panel);
        Box(p,"Controls panel",398,-37,895,722,panel);
        Label(p,"Audio",-462,244,646,48,Mint,true);
        Label(p,"Controls",403,244,797,48,Mint,true);
        string[] titles={"Master","Music","Sound effects"};
        for(int i=0;i<3;i++)
        {
            int index=i;
            float y=140-i*142;
            Label(p,titles[i],-556,y,481,36,Color.white);
            var value=Label(p,"",-206,y,128,32,Gold,true,true);
            var rail=Box(p,titles[i]+" volume",-475,y-55,639,26,Tile);
            var fill=Box(rail.transform,"Level",0,0,0,0,Gold);
            var knob=Box(rail.transform,"Handle",0,0,27,18,Color.white);
            var slider=sliders[i]=rail.gameObject.AddComponent<Slider>();
            slider.targetGraphic=knob;
            slider.fillRect=fill.rectTransform;
            slider.handleRect=knob.rectTransform;
            slider.value=PlayerPrefs.GetFloat(Channels[i],Levels[i]);
            void Changed(float v)
            {
                value.text=Mathf.RoundToInt(v*100)+"%";
                if(index!=1) Preview();
            }
            value.text=Mathf.RoundToInt(slider.value*100)+"%";
            slider.onValueChanged.AddListener(Changed);
        }
        mute=ButtonAt(p,"Mute",-476,-310,637,71,()=>{muted=!muted;Preview();}).GetComponentInChildren<Text>();
        Preview();
        for(int i=0;i<8;i++)
        {
            if(i>=EquipmentCatalog.Current.SlotCount && i<6) continue;
            int k=i;
            float x=10+(i%2)*412, y=126-(i/2)*115;
            string title=i<6?"Weapon "+(i+1):i==6?"Reload":"Flashlight";
            Label(p,title,x+99,y,207,33,Color.white);
            captions[i]=ButtonAt(p,"Bind "+title,x+267,y,133,79,()=>Listen(k)).GetComponentInChildren<Text>();
        }
        Label(p,"Spell bindings are in Armory  /  Spells",404,-322,795,30,Dim,false,true);
        hint=Label(p,"",0,-468,1690,32,Gold,false,true);
        Listen(-1);
    }

    void Preview()
    {
        AudioListener.volume=muted?0:sliders[0].value*sliders[2].value;
        mute.text=muted?"Unmute":"Mute all";
    }

    void Listen(int index)
    {
        listening=index;
        for(int i=0;i<8;i++) if(captions[i])
        {
            captions[i].text=i==index?"...":draft[i].ToUpperInvariant();
            Style(captions[i].GetComponentInParent<Button>(),i==index);
        }
        hint.text=index<0?"Select a binding to change it. Shared keys swap places.":"Press a letter or number. Escape cancels.";
    }

    public bool Capture(KeyCode key)
    {
        if(listening<0) return false;
        string k=key.ToString().ToLowerInvariant().Replace("alpha","");
        if(k.Length!=1 || "wasdv".Contains(k) || spells.Contains((int)key))
        {
            hint.text="Reserved key. Choose a different letter or number.";
            return false;
        }
        int other=System.Array.IndexOf(draft,k);
        if(other>=0) draft[other]=draft[listening];
        draft[listening]=k;
        Listen(-1);
        Cue(true);
        return true;
    }

    void Update()
    {
        if(draft==null)return;
        if(Input.GetKeyDown(KeyCode.Escape)){ if(listening>=0) Listen(-1); else Cancel(); return; }
        if(listening<0)return;
        foreach(var key in SpellSlots.Options) if(Input.GetKeyDown(key)){Capture(key);break;}
    }

    void ResetDraft()
    {
        draft=(string[])Defaults.Clone();
        muted=false;
        for(int i=0;i<3;i++) sliders[i].value=Levels[i];
        Preview();
        Listen(-1);
    }

    void Save()
    {
        if(listening>=0) return;
        if(spells.Any(k=>draft.Contains(((KeyCode)k).ToString().ToLowerInvariant().Replace("alpha",""))))
        {
            hint.text="A default key is bound to a spell. Change it before saving.";
            return;
        }
        keys=draft;
        PlayerPrefs.SetString("ArenaControls",string.Join(",",keys));
        for(int i=0;i<3;i++) PlayerPrefs.SetFloat(Channels[i],sliders[i].value);
        PlayerPrefs.SetInt("AudioMuted",muted?1:0);
        PlayerPrefs.Save();
        var manager=FindFirstObjectByType<MusicManager>();
        if(manager) manager.LoadAudioSettings();
        SceneManager.LoadScene("Menu");
    }

    void Cancel()
    {
        Initialize();
        SceneManager.LoadScene("Menu");
    }
}

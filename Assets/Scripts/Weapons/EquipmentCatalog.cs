using System;
using System.IO;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(menuName = "Zombtoy/Equipment catalog")]
public sealed class EquipmentCatalog : ScriptableObject
{
    [Range(4,6), Tooltip("Number of positions in a run. The HUD always shows four at a time.")]
    public int weaponSlots = 4;
    public int SlotCount => Mathf.Clamp(weaponSlots, 4, 6);
    public Texture2D menuArt;
    public AudioClip selectSound, latchSound;
    public WeaponDefinition[] weapons;
    public SpellDefinition[] spells;
    public ManaItem manaBottle;
    public GameObject[] guideModels;
    public GameObject rocketTitan;
    [Min(0)] public float manaPerSecond = 10;
    public SpellDefinition FindSpell(string id) =>
        Array.Find(spells, s => s && s.id == id && s.prefab);

    public static EquipmentCatalog Current => Resources.Load<EquipmentCatalog>("ArenaEquipment");

    [Serializable]
    public sealed class Loadout
    {
        public string[] guns = new string[4];
        public string[] spells;
        public int version;
        public int[] bindings;
    }

    const string WebSave = "Zombtoy.loadout";
    public static bool HasSave
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return PlayerPrefs.HasKey(WebSave);
#else
            return File.Exists(SavePath);
#endif
        }
    }

    public static string SavePath
    {
        get
        {
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool("ZombtoyValidation.SmokeSession", false))
                return Path.Combine(Application.temporaryCachePath, "ZombtoySmoke", "equipment.json");
#endif
            return Path.Combine(Application.persistentDataPath, "equipment.json");
        }
    }

    public WeaponDefinition FindGun(string id) =>
        Array.Find(weapons, w => w && w.id == id && w.IsValid);

    public WeaponDefinition[] Resolve(Loadout data)
    {
        var result = new WeaponDefinition[SlotCount];
        var ids = new System.Collections.Generic.HashSet<string>();
        if (data?.guns != null)
            for (int i = 0; i < Mathf.Min(result.Length, data.guns.Length); i++)
                if (ids.Add(data.guns[i])) result[i] = FindGun(data.guns[i]);
        return result;
    }

    public Loadout Read()
    {
        Loadout stored = null;
        try
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (HasSave) stored = JsonUtility.FromJson<Loadout>(PlayerPrefs.GetString(WebSave));
#else
            if (HasSave) stored = JsonUtility.FromJson<Loadout>(File.ReadAllText(SavePath));
#endif
        }
        catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning("Cannot read equipment. Using defaults. " + e.Message);
        }
        var resolved = Resolve(stored);
        if (!WeaponInventory.ValidLoadout(resolved))
        {
            resolved = new WeaponDefinition[SlotCount];
            var valid = weapons.Where(w => w && w.IsValid).GroupBy(w => w.id).Select(g => g.First());
            int i = 0;
            foreach (var w in valid.Take(resolved.Length)) resolved[i++] = w;
        }
        var result = stored ?? new Loadout();
        result.guns = Array.ConvertAll(resolved, w => w ? w.id : "");
        if (result.spells == null || result.spells.Length != 3 || result.version == 0)
        {
            result.spells = new string[3];
            int i = 0;
            foreach (var id in new[] { "tornado", "chain", "dash" })
                if (FindSpell(id)) result.spells[i++] = id;
        }
        var seen = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < result.spells.Length; i++)
            if (!FindSpell(result.spells[i]) || !seen.Add(result.spells[i])) result.spells[i] = "";
        result.version = 1;
        result.bindings = SpellSlots.Resolve(result.bindings);
        return result;
    }

    public bool Save(Loadout data)
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Menu" ||
            data?.guns?.Length != SlotCount || !WeaponInventory.ValidLoadout(Resolve(data)) ||
            data.spells == null || data.spells.Length != 3 ||
            data.spells.Where(x => !string.IsNullOrEmpty(x)).GroupBy(x => x).Any(g => g.Count() > 1 || !FindSpell(g.Key)) ||
            data.guns.Where(x => !string.IsNullOrEmpty(x)).GroupBy(x => x).Any(g => g.Count() > 1 || !FindGun(g.Key)))
            return false;
        try
        {
            data.version = 1;
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.SetString(WebSave, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
#else
            string path = SavePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(data));
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
#endif
            return true;
        }
        catch (Exception e) when (e is IOException || e is PlayerPrefsException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning("Unable to save equipment. " + e.Message);
            return false;
        }
    }
}

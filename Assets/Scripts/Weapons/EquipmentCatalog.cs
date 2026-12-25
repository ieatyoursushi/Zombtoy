using System;
using System.IO;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(menuName = "Zombtoy/Equipment catalog")]
public sealed class EquipmentCatalog : ScriptableObject
{
    public WeaponDefinition[] weapons;
    public SpellDefinition[] spells;
    public ManaItem manaBottle;
    [Min(0)] public float manaPerSecond = 1;
    public SpellDefinition FindSpell(string id) =>
        Array.Find(spells, s => s && s.id == id && s.prefab);

    public static EquipmentCatalog Current => Resources.Load<EquipmentCatalog>("ArenaEquipment");

    [Serializable]
    public sealed class Loadout
    {
        public string[] guns = new string[4];
        public string[] spells = new string[3];
        public int[] bindings;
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
        var result = new WeaponDefinition[WeaponInventory.SlotCount];
        var ids = new System.Collections.Generic.HashSet<string>();
        if (data?.guns?.Length == result.Length)
            for (int i = 0; i < result.Length; i++)
                if (ids.Add(data.guns[i])) result[i] = FindGun(data.guns[i]);
        return result;
    }

    public Loadout Read()
    {
        Loadout stored = null;
        try
        {
            if (File.Exists(SavePath)) stored = JsonUtility.FromJson<Loadout>(File.ReadAllText(SavePath));
        }
        catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning("Cannot read equipment. Using defaults. " + e.Message);
        }
        var resolved = Resolve(stored);
        if (!WeaponInventory.ValidLoadout(resolved)) resolved = weapons.Take(4).ToArray();
        var result = stored ?? new Loadout();
        result.guns = Array.ConvertAll(resolved, w => w ? w.id : "");
        if (result.spells == null || result.spells.Length != 3 || result.spells.All(s => s == null))
            result.spells = new[] { "tornado", "", "" };
        return result;
    }

    public bool Save(Loadout data)
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Menu" ||
            !WeaponInventory.ValidLoadout(Resolve(data)) ||
            data.guns.Where(x => !string.IsNullOrEmpty(x)).GroupBy(x => x).Any(g => g.Count() > 1))
            return false;
        try
        {
            string path = SavePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(data));
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning("Unable to save equipment. " + e.Message);
            return false;
        }
    }
}

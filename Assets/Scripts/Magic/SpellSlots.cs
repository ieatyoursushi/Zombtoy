using System;
using System.Linq;
using UnityEngine;

// Persist KeyCode values, never locale-dependent display labels.
public static class SpellSlots
{
    public static readonly KeyCode[] Default = { KeyCode.Mouse1, KeyCode.Q, KeyCode.E };
    public static readonly KeyCode[] Options = ((KeyCode[])Enum.GetValues(typeof(KeyCode))).Where(key =>
        (key >= KeyCode.A && key <= KeyCode.Z) || (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) ||
        (key >= KeyCode.Mouse1 && key <= KeyCode.Mouse5) || key == KeyCode.LeftAlt ||
        key == KeyCode.Space || key == KeyCode.LeftControl).ToArray();

    public static bool Available(KeyCode key)
    {
        string value = key.ToString().ToLowerInvariant().Replace("alpha", "");
        if (key >= KeyCode.Mouse1 && key <= KeyCode.Mouse5) value = "mouse " + ((int)key - (int)KeyCode.Mouse0);
        if (value == Keybinds.extra5 || value == Keybinds.extra6)
        {
            var catalog = EquipmentCatalog.Current;
            if (catalog && (value == Keybinds.extra5 ? 5 : 6) <= catalog.SlotCount) return false;
        }
        if (key == KeyCode.LeftAlt) value = "left alt";
        if (key == KeyCode.LeftControl) value = "left ctrl";
        return Options.Contains(key) && !new[] { "w", "a", "s", "d", "v", Keybinds.slot1Bind,
            Keybinds.slot2Bind, Keybinds.slot3Bind, Keybinds.slot4Bind, Keybinds.reloadBind, Keybinds.slot5Bind }
            .Contains(value);
    }

    public static int[] Resolve(int[] saved)
    {
        var result = new int[3];
        for (int i = 0; i < 3; i++)
        {
            var candidate = saved?.Length == 3 ? (KeyCode)saved[i] : Default[i];
            if (!Available(candidate) || result.Contains((int)candidate))
                candidate = Default.Concat(Options).First(k => Available(k) && !result.Contains((int)k));
            result[i] = (int)candidate;
        }
        return result;
    }
}

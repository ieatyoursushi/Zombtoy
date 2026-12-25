using UnityEngine;
using UnityEngine.UI;

// One read-only view for the arena. Only the inventory can switch or fire a weapon.
public sealed class WeaponBar : MonoBehaviour
{
    [SerializeField] Text ammoText;
    [SerializeField] Text weaponText;

    public bool IsConfigured => ammoText && weaponText;

    static readonly Color Mint = new Color32(92, 252, 211, 255);
    static readonly Color Ink = new Color32(14, 14, 32, 224);
    static readonly Color Muted = new Color32(177, 187, 213, 255);
    static readonly Color Warm = new Color32(255, 202, 101, 255);

    sealed class Cell
    {
        public Image frame, key, icon, progress;
        public Text binding, label;
    }

    readonly Cell[] cells = new Cell[WeaponInventory.SlotCount];
    WeaponInventory inventory;
    int shown = -1, rounds = -1, reserve = -1;
    Text action;

    static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    Text Label(Transform parent, string name, float x, float y, float w, float h, int size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        var label = rect.gameObject.AddComponent<Text>();
        label.font = weaponText.font;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 14;
        label.resizeTextMaxSize = size;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.supportRichText = false;
        label.raycastTarget = false;
        return label;
    }

    public void Bind(WeaponInventory source)
    {
        inventory = source;
        for (int i = 0; i < cells.Length; i++)
        {
            var def = source.DefinitionAt(i);
            var cell = cells[i] = new Cell();
            float x = (i - (cells.Length - 1) * .5f) * 228;
            cell.frame = Box(transform, "Slot " + (i + 1), x, 0, 216, 116, Ink);
            var panel = Box(cell.frame.transform, "Panel", 0, 0, 208, 108, Ink).transform;
            cell.key = Box(panel, "Key", -79, 30, 38, 36, Muted);
            cell.binding = Label(cell.key.transform, "Binding", 0, -2, 36, 36, 27);
            cell.binding.color = Ink;
            cell.icon = Box(panel, "Icon", 7, 15, 122, 58, Color.white);
            cell.icon.sprite = def ? def.icon : null;
            cell.icon.preserveAspect = true;
            cell.icon.enabled = cell.icon.sprite;
            cell.label = Label(panel, "Name", 0, cell.icon.enabled ? -30 : -9, 198, 35, 25);
            cell.label.text = def ? def.displayName : "Empty";
            cell.progress = Box(panel, "Progress", 0, -50, 208, 8, Warm);
            cell.progress.rectTransform.pivot = new Vector2(0, .5f);
            cell.progress.rectTransform.anchoredPosition = new Vector2(-104, -50);
        }
        action = Label(transform, "Action", 0, 86, 400, 40, 29);
        action.color = Warm;
        Refresh();
    }

    void LateUpdate()
    {
        if (inventory) Refresh();
    }

    void Refresh()
    {
        int index = inventory.ActiveIndex;
        var ammo = inventory.AmmoAt(index);
        if (rounds != ammo.ammo || reserve != ammo.Capacity)
        {
            rounds = ammo.ammo;
            reserve = ammo.Capacity;
            ammoText.text = rounds + " / " + reserve;
        }
        if (shown != index)
        {
            shown = index;
            weaponText.text = inventory.DefinitionAt(index).displayName;
            for (int i = 0; i < cells.Length; i++)
            {
                bool active = i == index;
                var cell = cells[i];
                cell.frame.color = active ? Mint : new Color32(82, 103, 139, 155);
                cell.key.color = active ? Mint : Muted;
                cell.label.color = active ? Mint : inventory.DefinitionAt(i) ? Color.white : Muted;
                cell.icon.color = active ? Color.white : Muted;
                cell.progress.enabled = false;
            }
        }
        for (int i = 0; i < cells.Length; i++)
            cells[i].binding.text = WeaponInventory.Binding(i);

        bool drawing = inventory.Drawing;
        action.text = drawing ? "Drawing" : ammo.IsReloading ? "Reloading" : rounds == 0 ? "Out of ammo" : "";
        var progress = cells[index].progress;
        progress.enabled = drawing || ammo.IsReloading;
        if (progress.enabled)
            progress.rectTransform.localScale = new Vector3(drawing ? inventory.DrawProgress : ammo.ReloadProgress, 1, 1);
    }
}

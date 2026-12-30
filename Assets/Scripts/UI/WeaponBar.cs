using UnityEngine;
using UnityEngine.UI;

// One read-only view for the arena. Only the inventory can switch or fire a weapon.
public sealed class WeaponBar : MonoBehaviour
{
    [SerializeField] Text ammoText;
    [SerializeField] Text weaponText;

    public void SetVisible(bool visible)
    {
        if (weaponText) weaponText.enabled = visible;
        gameObject.SetActive(visible);
    }

    public bool IsConfigured => ammoText && weaponText;

    static readonly Color Mint = new Color32(92, 252, 211, 255);
    static readonly Color Ink = new Color32(14, 14, 32, 224);
    static readonly Color Muted = new Color32(177, 187, 213, 255);
    static readonly Color Warm = new Color32(255, 202, 101, 255);

    sealed class Cell
    {
        public Image frame, key, icon, progress;
        public Text binding, label, ammo;
        public int rounds = -1, reserve = -1;
    }

    Cell[] cells;
    RectTransform strip;
    float velocity;
    public int FirstVisible => Mathf.Clamp(inventory.ActiveIndex, 0, cells.Length - 4);
    WeaponInventory inventory;
    int shown = -1;
    Text action, status;
    PlayerHealth player;
    int lastPenalty = -1;
    bool wasFrozen;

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
        cells = new Cell[source.SlotCount];
        Transform parent = transform;
        bool touch = ArenaTouch.Current;
        if (touch && cells.Length>4)
        {
            // Keep all slots tappable without the keyboard-driven sliding window.
            var row=Box(transform,"Touch row",0,0,228*cells.Length,120,Color.clear).rectTransform;
            row.localScale=Vector3.one*(4.5f/cells.Length);
            parent=row;
        }
        else if (cells.Length > 4)
        {
            var clip = Box(transform, "Window", 0, 0, 912, 120, Color.clear);
            clip.gameObject.AddComponent<RectMask2D>();
            strip = Box(clip.transform, "Track", -228 * FirstVisible, 0, 912, 120, Color.clear).rectTransform;
            parent = strip;
        }
        ammoText.gameObject.SetActive(false);
        for (int i = 0; i < cells.Length; i++)
        {
            var def = source.DefinitionAt(i);
            var cell = cells[i] = new Cell();
            float x = (i - (touch ? (cells.Length-1)*.5f : 1.5f)) * 228;
            cell.frame = Box(parent, "Slot " + (i + 1), x, 0, 216, 116, Ink);
            var panel = Box(cell.frame.transform, "Panel", 0, 0, 208, 108, Ink).transform;
            cell.key = Box(panel, "Key", -79, 30, 38, 36, Muted);
            cell.binding = Label(cell.key.transform, "Binding", 0, -2, 36, 36, 27);
            cell.binding.color = Ink;
            cell.icon = Box(panel, "Icon", 7, 15, 122, 58, Color.white);
            cell.icon.sprite = def ? def.icon : null;
            cell.icon.preserveAspect = true;
            cell.icon.enabled = cell.icon.sprite;
            cell.label = Label(panel, "Name", 0, def ? 13 : -9, 198, 35, 25);
            cell.label.text = def ? def.displayName : "Empty";
            cell.label.enabled = !cell.icon.enabled;
            if (def) cell.ammo = Label(panel, "Ammo", 0, -29, 198, 36, 32);
            cell.progress = Box(panel, "Progress", 0, -50, 208, 8, Warm);
            cell.progress.rectTransform.pivot = new Vector2(0, .5f);
            cell.progress.rectTransform.anchoredPosition = new Vector2(-104, -50);
        }
        action = Label(transform, "Action", 0, 86, 400, 40, 29);
        action.color = Warm;
        player = inventory.GetComponent<PlayerHealth>();
        status = Label(transform, "Jack status", 0, 126, 540, 38, 26);
        status.color = new Color32(255, 116, 105, 255);
        status.gameObject.AddComponent<Outline>();
        Refresh();
    }

    public bool Tap(Vector2 screen)
    {
        for(int i=0;i<cells.Length;i++)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(cells[i].frame.rectTransform,screen)) continue;
            if (inventory.ActiveIndex==i) inventory.TryReload();
            else inventory.Equip(i);
            return true;
        }
        return false;
    }

    void LateUpdate()
    {
        if (!inventory) return;
        if (strip && Time.deltaTime > 0)
        {
            float end = -228 * FirstVisible;
            float x = Mathf.SmoothDamp(strip.anchoredPosition.x, end, ref velocity, .084f);
            if (Mathf.Abs(x - end) < .1f) { x = end; velocity = 0; }
            strip.anchoredPosition = new Vector2(x, 0);
        }
        Refresh();
    }

    void Refresh()
    {
        int index = inventory.ActiveIndex;
        var ammo = inventory.AmmoAt(index);
        if (shown != index)
        {
            shown = index;
            weaponText.text = inventory.DefinitionAt(index).displayName;
            weaponText.fontSize = 69;
            if (weaponText.preferredWidth > 436)
                weaponText.fontSize = Mathf.Max(33, Mathf.FloorToInt(69 * 436 / weaponText.preferredWidth));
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
        {
            var cell = cells[i];
            cell.binding.text = WeaponInventory.Binding(i);
            var magazine = inventory.AmmoAt(i);
            if (!magazine) continue;
            if (cell.rounds != magazine.ammo || cell.reserve != magazine.Capacity)
            {
                cell.rounds = magazine.ammo;
                cell.reserve = magazine.Capacity;
                cell.ammo.text = inventory.DefinitionAt(i).supply switch
                {
                    WeaponDefinition.Supply.TotalRounds => (cell.rounds + cell.reserve).ToString(),
                    WeaponDefinition.Supply.Unlimited => "",
                    _ => cell.rounds + " / " + cell.reserve
                };
            }
            cell.ammo.color = cell.rounds == 0 ? Warm : i == index ? Mint : Color.white;
        }

        int penalty = Mathf.RoundToInt(100 * (1 - player.DamageScale));
        if (penalty != lastPenalty || wasFrozen != player.Frozen)
        {
            lastPenalty = penalty;
            wasFrozen = player.Frozen;
            string warning = wasFrozen ? "Frozen" : "";
            if (penalty > 0) warning += (wasFrozen ? "   /   " : "") + $"Damage -{penalty}%";
            status.text = warning;
        }
        bool drawing = inventory.Drawing;
        action.text = drawing ? "Drawing" : ammo.IsReloading ? "Reloading" : ammo.ammo > 0 ? "" : ammo.Capacity > 0 ? "Cycling" : "Out of ammo";
        var progress = cells[index].progress;
        progress.enabled = drawing || ammo.IsReloading;
        if (progress.enabled)
            progress.rectTransform.localScale = new Vector3(drawing ? inventory.DrawProgress : ammo.ReloadProgress, 1, 1);
    }
}

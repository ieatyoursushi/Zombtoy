using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

// Lives only on the main menu. All edits belong to the draft until Save.
public sealed class Armory : MonoBehaviour
{
    static readonly Color Ink = new Color32(14, 16, 32, 255);
    static readonly Color Tile = new Color32(41, 49, 79, 255);
    static readonly Color Mint = new Color32(92, 252, 211, 255);
    static readonly Color Dim = new Color32(179, 197, 229, 255);
    static readonly Color Gold = new Color32(255, 201, 93, 255);

    EquipmentCatalog catalog;
    EquipmentCatalog.Loadout draft;
    Font display, body;
    GameObject panel;
    Transform page;
    WeaponPreview preview;
    Text heading, details, info, status;
    Button remove;
    WeaponDefinition selected;
    Button[] slots, choices;
    int start;
    CanvasGroup menu;

    public static void Mount(Canvas canvas)
    {
        var armory = canvas.gameObject.AddComponent<Armory>();
        armory.catalog = EquipmentCatalog.Current;
        if (!armory.catalog) return;
        armory.display = canvas.GetComponentInChildren<Text>().font;
        armory.body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        armory.menu = canvas.GetComponent<CanvasGroup>();
        if (!armory.menu) armory.menu = canvas.gameObject.AddComponent<CanvasGroup>();
        armory.ButtonAt(canvas.transform, "Armory", 0, -287, 508, 94, armory.Open, true);
    }

    static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, y);
        return r;
    }

    static Image Box(Transform parent, string name, float x, float y, float w, float h, Color c)
    {
        var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = c;
        return image;
    }

    Text Label(Transform parent, string text, float x, float y, float width, int size,
        Color color, bool title = false, bool center = false, float height = 0)
    {
        var label = Rect(parent, "Label", x, y, width, height > 0 ? height : size * 1.7f).gameObject.AddComponent<Text>();
        label.raycastTarget = false;
        label.font = title ? display : body;
        label.fontSize = size;
        label.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        label.color = color;
        label.text = text;
        return label;
    }

    Button ButtonAt(Transform parent, string name, float x, float y, float w, float h,
        UnityAction action, bool active = false)
    {
        var image = Box(parent, name, x, y, w, h, Tile);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var label = Label(image.transform, name, 0, -3, w - 20, 32, Color.white, true, true, h - 6);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 17;
        label.resizeTextMaxSize = h > 90 ? 43 : 31;
        button.onClick.AddListener(action);
        Style(button, active);
        return button;
    }

    static void Style(Button button, bool on)
    {
        button.image.color = on ? Mint : Tile;
        button.GetComponentInChildren<Text>().color = on ? Ink : Color.white;
    }

    void Open()
    {
        if (panel) return;
        EventSystem.current.SetSelectedGameObject(null);
        menu.interactable = menu.blocksRaycasts = false;
        draft = catalog.Read();
        panel = new GameObject("Armory Panel", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = panel.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;
        var scaler = panel.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var bg = Box(panel.transform, "Backdrop", 0, 0, 0, 0, Ink).rectTransform;
        bg.anchorMin = Vector2.zero;
        bg.anchorMax = Vector2.one;
        Label(bg, "Armory", -596, 432, 510, 84, Color.white, true);
        ButtonAt(bg, "Weapons", -237, 438, 247, 75, Guns, true);
        ButtonAt(bg, "Cancel", 419, 438, 217, 75, Close);
        ButtonAt(bg, "Save loadout", 706, 438, 287, 75, Save, true);
        status = Label(bg, "", 0, -474, 1620, 28, Gold, false, true);
        Guns();
    }

    void NewPage()
    {
        if (page) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
        page = Rect(panel.transform, "Equipment", 0, 0, 1920, 1080);
        status.text = "";
    }

    void Guns()
    {
        NewPage();
        var surface = Rect(page, "Rotate model", 0, 83, 816, 480);
        surface.gameObject.AddComponent<RawImage>();
        preview = surface.gameObject.AddComponent<WeaponPreview>();
        Label(page, "DRAG TO ROTATE", 0, -200, 700, 24, Dim, false, true);
        Label(page, "COLLECTION", -653, 322, 393, 25, Mint);
        heading = Label(page, "", 655, 274, 390, 45, Color.white, true, false, 110);
        info = Label(page, "", 655, 192, 390, 28, Mint);
        details = Label(page, "", 655, 26, 390, 30, Dim, false, false, 256);
        details.lineSpacing = 1.28f;
        remove = ButtonAt(page, "Unequip", 648, -179, 382, 69, Remove);
        Label(page, "CHOOSE A SLOT", -660, -272, 380, 25, Mint);
        slots = new Button[4];
        for (int i = 0; i < slots.Length; i++)
        {
            int slot = i;
            slots[i] = ButtonAt(page, "Weapon slot " + (i + 1), -645 + i * 430, -365, 408, 89,
                () => { Assign(draft.guns, selected.id, slot); Refresh(); });
        }
        start = 0;
        choices = new Button[4];
        for (int i = 0; i < choices.Length; i++)
        {
            int row = i;
            choices[i] = ButtonAt(page, "Choose weapon " + (i + 1), -660, 231 - 112 * i, 382, 94,
                () => Inspect(catalog.weapons[start + row]));
            var label = choices[i].GetComponentInChildren<Text>().rectTransform;
            label.sizeDelta = new Vector2(232, 84);
            label.anchoredPosition = new Vector2(62, -2);
            var icon = Box(choices[i].transform, "Icon", -124, 0, 112, 63, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }
        if (catalog.weapons.Length > choices.Length)
            ButtonAt(page, "Next page", -660, -201, 382, 60, () =>
            {
                start = start + 4 >= catalog.weapons.Length ? 0 : start + 4;
                Inspect(catalog.weapons[start]);
            });
        Inspect(catalog.weapons[0]);
    }

    void Inspect(WeaponDefinition weapon)
    {
        selected = weapon;
        preview.Show(weapon.model);
        heading.text = weapon.displayName;
        info.text = weapon.archetype;
        bool pellets = weapon.prefab.GetComponent<PelletFire>();
        string damage = pellets ? $"{weapon.pelletCount} x {weapon.pelletDamage}" : weapon.directDamage.ToString();
        string reload = weapon.singleRoundReload ? " / shell" : " / mag";
        details.text = $"Damage     {damage}\nInterval      {weapon.shotInterval:0.##} s\nMagazine   {weapon.magazine}\nReload       {weapon.reloadSeconds:0.##} s{reload}\nDraw          {weapon.DrawDuration:0.##} s";
        if (pellets) details.text += $"\nPierce        {weapon.penetration} targets";
        Refresh();
    }

    static void Assign(string[] ids, string id, int destination)
    {
        int previous = Array.IndexOf(ids, id);
        if (previous >= 0) ids[previous] = ids[destination];
        ids[destination] = id;
    }

    void Refresh()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            var w = catalog.FindGun(draft.guns[i]);
            slots[i].GetComponentInChildren<Text>().text = (i + 1) + "   " + (w ? w.displayName : "Empty");
            Style(slots[i], selected == w);
        }
        for (int i = 0; i < choices.Length; i++)
        {
            bool show = i + start < catalog.weapons.Length;
            choices[i].gameObject.SetActive(show);
            if (!show) continue;
            var item = catalog.weapons[start + i];
            choices[i].GetComponentInChildren<Text>().text = item.displayName;
            choices[i].transform.Find("Icon").GetComponent<Image>().sprite = item.icon;
            Style(choices[i], selected == item);
        }
        remove.interactable = Array.IndexOf(draft.guns, selected.id) >= 0;
        status.text = "Select a weapon, then choose a slot. Equipped weapons swap places.";
    }

    void Remove()
    {
        if (draft.guns.Count(x => !string.IsNullOrEmpty(x)) < 2)
        {
            status.text = "Keep at least one weapon equipped.";
            return;
        }
        int index = Array.IndexOf(draft.guns, selected.id);
        if (index >= 0) draft.guns[index] = "";
        Refresh();
    }

    void Save()
    {
        if (catalog.Save(draft)) Close();
        else status.text = "Could not save. Check your loadout and try again.";
    }

    void Close()
    {
        menu.blocksRaycasts = menu.interactable = true;
        panel.SetActive(false);
        Destroy(panel);
        panel = null;
    }

    void Update()
    {
        if (panel && Input.GetKeyDown(KeyCode.Escape)) Close();
    }
}

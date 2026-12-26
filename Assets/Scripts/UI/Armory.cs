using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

// Lives only on the main menu. All edits belong to the draft until Save.
public sealed partial class Armory : MenuSheet
{
    EquipmentCatalog catalog;
    EquipmentCatalog.Loadout draft;
    GameObject panel;
    Transform page;
    WeaponPreview preview;
    Text heading, details, info, status;
    Button remove;
    WeaponDefinition selected;
    WeaponDefinition[] guns;
    SpellDefinition[] spells;
    Button[] slots, choices;
    int start;
    CanvasGroup menu;
    Text keyLegend;
    void ShowKeys(EquipmentCatalog.Loadout layout)
    {
        if (!keyLegend) return;
        if (ArenaTouch.Mobile)
        {
            keyLegend.text = "ISOMETRIC\n\nMove   Stick\nAim   Drag\nFire   Hold\n\nTap gear\nto switch\nor cast";
            return;
        }
        var numbers = string.Join("  ", Enumerable.Range(0,catalog.SlotCount).Select(WeaponInventory.Binding));
        var spells = string.Join("  ", layout.bindings.Select(k=>SpellBar.Key((KeyCode)k)));
        keyLegend.text = $"Weapons\n{numbers}\n\nSpells\n{spells}\n\nReload   {Keybinds.reloadBind}\nLight   {Keybinds.slot5Bind}\nMove   WASD\nSprint   Shift\nPause   Esc";
    }

    public static void Mount(Canvas canvas)
    {
        var armory = canvas.gameObject.AddComponent<Armory>();
        armory.catalog = EquipmentCatalog.Current;
        if (!armory.catalog) return;
        armory.guns = armory.catalog.weapons.Where(w => w && w.model && w.IsValid).ToArray();
        armory.spells = armory.catalog.spells.Where(s => s && s.prefab).ToArray();
        if (armory.guns.Length == 0) return;
        armory.display = canvas.GetComponentInChildren<Text>().font;
        armory.body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        armory.menu = canvas.GetComponent<CanvasGroup>();
        if (!armory.menu) armory.menu = canvas.gameObject.AddComponent<CanvasGroup>();
        armory.keyLegend = canvas.GetComponentsInChildren<Text>().FirstOrDefault(t => t.text.Contains("Tornado: Right Click"));
        if (armory.keyLegend)
        {
            var legend = armory.keyLegend;
            legend.resizeTextForBestFit = true;
            legend.resizeTextMaxSize = 37;
            legend.resizeTextMinSize = 23;
            legend.rectTransform.sizeDelta = new Vector2(425, 576);
            legend.rectTransform.anchoredPosition = new Vector2(622,-202);
            legend.rectTransform.pivot = new Vector2(.5f,.5f);
            legend.rectTransform.anchorMin = legend.rectTransform.anchorMax = Vector2.one*.5f;
            foreach (var old in canvas.GetComponentsInChildren<KeybindText>())
                foreach(var t in new[]{old.slot1Text,old.slot2Text,old.slot3Text,old.slot4Text,old.reloadText,old.flashlightText})
                    if(t && t!=legend)t.enabled=false;
            armory.ShowKeys(armory.catalog.Read());
        }
        // Match the original menu frame and pressed state, without inheriting Play's scene change.
        var play = canvas.transform.Find("Button").GetComponent<Button>();
        var shop = Instantiate(play, play.transform.parent, false);
        shop.name = "Armory";
        var rect = (RectTransform)shop.transform;
        rect.sizeDelta = new Vector2(248, 120);
        rect.anchoredPosition3D = new Vector3(154.71f, -84, 0);
        var caption = shop.GetComponentInChildren<Text>();
        caption.text = "Shop";
        caption.rectTransform.anchorMin = caption.rectTransform.anchorMax = Vector2.one * .5f;
        caption.rectTransform.anchoredPosition = new Vector2(0, -4);
        caption.rectTransform.sizeDelta = new Vector2(216, 94);
        caption.resizeTextForBestFit = false;
        caption.fontSize = 57;
        caption.alignment = TextAnchor.MiddleCenter;
        shop.onClick = new Button.ButtonClickedEvent();
        shop.onClick.AddListener(() => { armory.Cue(); armory.Open(); });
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
        var bg = Box(panel.transform, "Backdrop", 0, 0, 0, 0, new Color32(7,12,18,158)).rectTransform;
        Backdrop(panel.transform,.25f);
        bg.anchorMin = Vector2.zero;
        bg.anchorMax = Vector2.one;
        Label(bg, "Armory", -596, 432, 510, 84, Color.white, true);
        weaponTab = ButtonAt(bg, "Weapons", -237, 438, 247, 75, Guns, true);
        spellTab = ButtonAt(bg, "Spells", 28, 438, 247, 75, Spells);
        statsTab = ButtonAt(bg, "Info", 260, 438, 184, 75, Stats);
        spellTab.interactable = spells.Length > 0;
        ButtonAt(bg, "Cancel", 460, 438, 185, 75, Close);
        ButtonAt(bg, "Save loadout", 713, 438, 278, 75, Save, true);
        status = Label(bg, "", 0, -474, 1620, 28, Gold, false, true);
        Guns();
    }

    void NewPage()
    {
        if (page) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
        page = Rect(panel.transform, "Equipment", 0, 0, 1920, 1080);
        status.text = "";
        Style(statsTab, false);
    }

    void Stats()
    {
        NewPage();
        listening = -1;
        Style(statsTab,true);
        Style(weaponTab,false);
        Style(spellTab,false);
        GuideTabs(0);
        string[] titles = { "HEALTH", "MANA CAPACITY", "MANA REGEN", "WEAPON SLOTS", "SPELL SLOTS", "MANA BOTTLE" };
        string[] values = { "500 HP", SpellBook.MaxMana.ToString(), $"+{catalog.manaPerSecond} / s",
            draft.guns.Length.ToString(), draft.spells.Length.ToString(), $"+{catalog.manaBottle.amount}" };
        for(int i=0;i<titles.Length;i++)
        {
            float x=(i%3-1)*575, y=85-(i/3)*270;
            Box(page,"Stat",x,y,543,241,new Color32(13,22,30,236));
            Label(page,titles[i],x,y+54,487,33,Gold,true,true);
            Label(page,values[i],x,y-30,487,71,Color.white,true,true);
        }
        Label(page,"Movement speed depends on the weapon in your hand.",0,-375,1500,34,Dim,false,true);
    }

    void Guns()
    {
        NewPage();
        listening = -1;
        Style(weaponTab, true);
        Style(spellTab, false);
        var surface = Rect(page, "Rotate model", 0, 83, 816, 480);
        surface.gameObject.AddComponent<RawImage>();
        preview = surface.gameObject.AddComponent<WeaponPreview>();
        Box(page,"Weapon stats",655,60,427,559,new Color32(12,20,29,231));
        Label(page, "DRAG TO ROTATE", 0, -200, 700, 24, Dim, false, true);
        Label(page, "COLLECTION", -653, 322, 393, 25, Mint);
        heading = Label(page, "", 655, 274, 390, 45, Color.white, true, false, 110);
        info = Label(page, "", 655, 192, 390, 28, Mint);
        details = Label(page, "", 655, 26, 390, 30, Dim, false, false, 256);
        details.lineSpacing = 1.28f;
        remove = ButtonAt(page, "Unequip", 648, -179, 382, 69, Remove);
        Label(page, "CHOOSE A SLOT", -660, -272, 380, 25, Mint);
        slots = new Button[draft.guns.Length];
        float step = 1720f / slots.Length;
        for (int i = 0; i < slots.Length; i++)
        {
            int slot = i;
            slots[i] = ButtonAt(page, "Weapon slot " + (i + 1), (i - (slots.Length - 1) * .5f) * step, -365, step - 22, 89,
                () => { Assign(draft.guns, selected.id, slot); Refresh(); });
        }
        start = 0;
        choices = new Button[4];
        for (int i = 0; i < choices.Length; i++)
        {
            int row = i;
            choices[i] = ButtonAt(page, "Choose weapon " + (i + 1), -660, 235 - 102 * i, 382, 88,
                () => Inspect(guns[start + row]));
            var label = choices[i].GetComponentInChildren<Text>().rectTransform;
            label.sizeDelta = new Vector2(232, 84);
            label.anchoredPosition = new Vector2(62, -2);
            var icon = Box(choices[i].transform, "Icon", -124, 0, 112, 63, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }
        if (guns.Length > choices.Length)
            ButtonAt(page, "Next page", -660, -201, 382, 60, () =>
            {
                start = start + 4 >= guns.Length ? 0 : start + 4;
                Inspect(guns[start]);
            });
        Inspect(guns[0]);
    }

    void Inspect(WeaponDefinition weapon)
    {
        selected = weapon;
        preview.Show(weapon.model);
        heading.text = weapon.displayName;
        info.text = weapon.archetype;
        details.text = Stats(weapon);
        Refresh();
    }

    static string Stats(WeaponDefinition w)
    {
        string damage = $"Damage     {w.directDamage}";
        if (w.prefab.GetComponent<PelletFire>())
            damage = $"{w.pelletCount} x {w.pelletDamage}   /   Pierce {w.penetration}";
        else if (w.burnDamage > 0)
            damage = $"Hit {w.directDamage}   +   Burn {w.burnDamage} / tick";
        else if (w.prefab.TryGetComponent<ProjectileFire>(out var fire) &&
                 fire.projectile.TryGetComponent<Rocket>(out var rocket))
            damage = $"Direct {w.directDamage}   +   Blast {rocket.radiusDMG}";

        string cycle = w.supply switch
        {
            WeaponDefinition.Supply.Unlimited =>
                $"Sweep        {w.arc}°\nReach         {w.reach} m\nInterval      {w.shotInterval:0.##} s",
            WeaponDefinition.Supply.TotalRounds =>
                $"Reach        {w.reach} m\nRounds      {w.magazine + w.startingReserve}\nReload       {w.reloadSeconds:0.##} s / shot",
            _ => $"Interval      {w.shotInterval:0.##} s\nMagazine   {w.magazine}\nReload       {w.reloadSeconds:0.##} s / " +
                 (w.singleRoundReload ? "shell" : "mag")
        };
        return $"{damage}\n{cycle}\nDraw          {w.DrawDuration:0.##} s\nMove          {w.movementScale * 100:0}%";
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
            bool show = i + start < guns.Length;
            choices[i].gameObject.SetActive(show);
            if (!show) continue;
            var item = guns[start + i];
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

    Button[] spellChoices, spellSlots, bindingButtons;
    Button weaponTab, spellTab, statsTab;
    SpellDefinition chosen;
    Image portrait;
    int listening = -1, captureFrame;

    void Spells()
    {
        NewPage();
        Style(weaponTab, false);
        Style(spellTab, true);
        Label(page, "SPELLBOOK", -653, 322, 393, 25, Mint);
        Label(page, "CHOOSE A SLOT", -645, -224, 410, 25, Mint);
        spellChoices = new Button[spells.Length];
        for (int i = 0; i < spellChoices.Length; ++i)
        {
            var spell = spells[i];
            var button = spellChoices[i] = ButtonAt(page, spell.displayName, -634, 230 - i * 112, 432, 92,
                () => SelectSpell(spell));
            var icon = Box(button.transform, "Symbol", -165, 0, 65, 65, Color.white);
            icon.sprite = spell.icon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var text = button.GetComponentInChildren<Text>().rectTransform;
            text.sizeDelta = new Vector2(316, 81);
            text.anchoredPosition = new Vector2(43, -2);
        }
        Box(page, "Spell panel", 239, 93, 1220, 470, new Color32(13,22,30,240));
        portrait = Box(page, "Symbol", -122, 98, 279, 279, Color.white);
        portrait.preserveAspect = true;
        heading = Label(page, "", 453, 225, 690, 62, Color.white, true);
        info = Label(page, "", 453, 145, 690, 33, Mint);
        details = Label(page, "", 453, 40, 690, 34, Dim, false, false, 140);
        remove = ButtonAt(page, "Remove spell", 293, -82, 371, 68, RemoveSpell);
        spellSlots = new Button[3];
        bindingButtons = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            int slot = i;
            float x = -580 + i * 580;
            spellSlots[i] = ButtonAt(page, "Spell slot " + (i + 1), x, -306, 540, 83, () =>
            {
                Assign(draft.spells, chosen.id, slot);
                SelectSpell(chosen);
            });
            bindingButtons[i] = ButtonAt(page, "Bind " + (i + 1), x, -392, 540, 63, () =>
            {
                listening = slot;
                captureFrame = Time.frameCount;
                status.text = $"Press a key or mouse button for spell {slot + 1}. Escape cancels.";
            });
        }
        SelectSpell(spells[0]);
    }

    void SelectSpell(SpellDefinition spell)
    {
        chosen = spell;
        listening = -1;
        portrait.sprite = spell.icon;
        heading.text = spell.displayName;
        info.text = $"{spell.cost} MANA   /   {spell.cooldown:0.##} S COOLDOWN";
        details.text = spell.description;
        remove.interactable = Array.IndexOf(draft.spells, spell.id) >= 0;
        for (int i = 0; i < spellChoices.Length; i++) Style(spellChoices[i], spells[i] == spell);
        for (int i = 0; i < spellSlots.Length; ++i)
        {
            var equipped = catalog.FindSpell(draft.spells[i]);
            spellSlots[i].GetComponentInChildren<Text>().text = equipped ? equipped.displayName : "Empty";
            bindingButtons[i].GetComponentInChildren<Text>().text = "Bind    /    " + SpellBar.Key((KeyCode)draft.bindings[i]);
            Style(spellSlots[i], equipped == spell);
        }
        status.text = "Select a spell and choose its slot. Each slot keeps its binding.";
    }

    void RemoveSpell()
    {
        int index = Array.IndexOf(draft.spells, chosen.id);
        if (index >= 0) draft.spells[index] = "";
        SelectSpell(chosen);
    }

    public bool CaptureBinding(KeyCode key)
    {
        if (!panel || listening < 0) return false;
        if (!SpellSlots.Available(key))
        {
            status.text = "That key is already in use or unavailable. Choose another.";
            return false;
        }
        int other = Array.IndexOf(draft.bindings, (int)key);
        if (other >= 0) draft.bindings[other] = draft.bindings[listening];
        draft.bindings[listening] = (int)key;
        SelectSpell(chosen);
        return true;
    }

    void Save()
    {
        if (catalog.Save(draft)) { ShowKeys(draft); Close(); }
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
        if (!panel) return;
        if (listening < 0)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape)) { SelectSpell(chosen); return; }
        if (Time.frameCount == captureFrame) return;
        foreach (var key in SpellSlots.Options)
            if (Input.GetKeyDown(key)) { CaptureBinding(key); break; }
    }
}

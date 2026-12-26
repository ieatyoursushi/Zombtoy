using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public abstract class MenuSheet : MonoBehaviour
{
    protected static readonly Color Ink = new Color32(14, 22, 29, 255);
    protected static readonly Color Tile = new Color32(41, 52, 62, 248);
    protected static readonly Color Mint = new Color32(255, 208, 65, 255);
    protected static readonly Color Dim = new Color32(219, 230, 239, 255);
    protected static readonly Color Gold = new Color32(129, 242, 213, 255);
    protected Font display, body;
    AudioSource click;

    public static void Backdrop(Transform parent, float opacity)
    {
        var art = Rect(parent, "Arena backdrop", 0, 0, 0, 0);
        art.anchorMin = Vector2.zero;
        art.anchorMax = Vector2.one;
        art.SetAsFirstSibling();
        var image = art.gameObject.AddComponent<RawImage>();
        image.texture = EquipmentCatalog.Current.menuArt;
        image.raycastTarget = false;
        image.color = Color.Lerp(Color.white, Color.black, opacity);
    }

    protected void Cue(bool latch = false)
    {
        if (!click) { click = gameObject.AddComponent<AudioSource>(); click.playOnAwake = false; }
        var catalog = EquipmentCatalog.Current;
        var clip = latch ? catalog.latchSound : catalog.selectSound;
        if (clip) click.PlayOneShot(clip, latch ? .54f : .34f);
    }
    protected static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, y);
        return r;
    }

    protected static Image Box(Transform parent, string name, float x, float y, float w, float h, Color c)
    {
        var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = c;
        return image;
    }

    protected Text Label(Transform parent, string text, float x, float y, float width, int size,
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

    protected Button ButtonAt(Transform parent, string name, float x, float y, float w, float h,
        UnityAction action, bool active = false)
    {
        var image = Box(parent, name, x, y, w, h, Tile);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var label = Label(image.transform, name, 0, -3, w - 20, 32, Color.white, true, true, h - 6);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 17;
        label.resizeTextMaxSize = h > 90 ? 43 : 31;
        button.onClick.AddListener(() =>
        {
            Cue(name.StartsWith("Weapon slot") || name.StartsWith("Spell slot") || name.StartsWith("Save") || name == "Unequip");
            action();
        });
        Style(button, active);
        return button;
    }

    protected static void Style(Button button, bool on)
    {
        button.image.color = on ? Mint : Tile;
        button.GetComponentInChildren<Text>().color = on ? Ink : Color.white;
    }

}

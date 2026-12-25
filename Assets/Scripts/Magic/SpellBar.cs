using UnityEngine;
using UnityEngine.UI;

// Reuse the arena's rotated water tank, including its fill sprite and opacity.
public sealed class SpellBar : MonoBehaviour
{
    readonly Slider[] tanks = new Slider[3];
    readonly Image[] icons = new Image[3];
    readonly Text[] labels = new Text[3];
    SpellBook book;
    Text balance;
    int mana = -1;

    public void Bind(SpellBook owner, GameObject tank)
    {
        book = owner;
        var hud = transform;
        var icon = hud.Find("Image").GetComponent<Image>();
        var caption = hud.Find("Rmb").GetComponent<Text>();
        var original = tank.GetComponent<Slider>();
        balance = Instantiate(caption, hud);
        balance.name = "Mana";
        Place(balance.rectTransform, 241, 310, 42);
        balance.color = new Color32(103, 224, 255, 255);
        balance.fontSize = 32;
        for (int i = 0; i < 3; i++)
        {
            float y = 145 - i * 168;
            var slider = tanks[i] = i == 0 ? original : Instantiate(original, hud);
            var image = icons[i] = i == 0 ? icon : Instantiate(icon, hud);
            var label = labels[i] = i == 0 ? caption : Instantiate(caption, hud);
            slider.name = "Spell tank " + (i + 1);
            slider.interactable = false;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.wholeNumbers = false;
            var rect = (RectTransform)slider.transform;
            rect.anchoredPosition = new Vector2(-806, y);
            Place(image.rectTransform, y, 78, 78);
            image.preserveAspect = true;
            Place(label.rectTransform, y - 65, 285, 37);
            label.fontSize = 25;
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = 25;
            var spell = book.At(i);
            image.enabled = spell;
            if (spell) image.sprite = spell.icon;
            slider.fillRect.GetComponent<Image>().raycastTarget = false;
            image.raycastTarget = label.raycastTarget = false;
            label.text = spell ? $"{Key(book.Binding(i))}   {spell.displayName}  {spell.cost}" : "";
        }
    }

    static void Place(RectTransform target, float y, float width, float height)
    {
        target.localScale = Vector3.one;
        target.sizeDelta = new Vector2(width, height);
        target.anchoredPosition = new Vector2(-809, y);
    }

    public static string Key(KeyCode key) => key == KeyCode.Mouse1 ? "RMB" : key.ToString().Replace("Alpha", "");

    void LateUpdate()
    {
        if (!book || !book.enabled) return;
        int value = Mathf.FloorToInt(book.Mana);
        if (mana != value)
        {
            mana = value;
            balance.text = "Mana   " + mana + " / 100";
        }
        for (int i = 0; i < 3; ++i)
        {
            var spell = book.At(i);
            if (!spell) { tanks[i].value = 0; continue; }
            tanks[i].value = spell.cooldown > 0 ? 1 - book.Remaining(i) / spell.cooldown : 1;
            icons[i].color = book.Ready(i) ? Color.white : new Color(.7f,.76f,.89f,.56f);
            labels[i].color = book.Ready(i) ? Color.white : new Color32(152, 171, 200, 255);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

// Reuse the arena's rotated water tank, including its fill sprite and opacity.
public sealed class SpellBar : MonoBehaviour
{
    readonly Slider[] tanks = new Slider[3];
    readonly GameObject[] locks = new GameObject[3];
    readonly Image[] icons = new Image[3];
    readonly Text[] labels = new Text[3];
    SpellBook book;
    RectTransform balance;
    Image fill, halo;
    float flash;

    void Pulse(float amount)
    {
        flash = Mathf.Max(flash, Mathf.Sqrt(Mathf.Clamp01(amount/250)));
    }

    void OnDestroy() { if (book) book.Collected -= Pulse; }

    public void Bind(SpellBook owner, GameObject tank)
    {
        book = owner;
        var hud = transform;
        var icon = hud.Find("Image").GetComponent<Image>();
        var caption = hud.Find("Rmb").GetComponent<Text>();
        var original = tank.GetComponent<Slider>();
        var hp = owner.GetComponent<PlayerHealth>().healthSlider;
        var track = Band(hp.transform, "Mana", new Color32(15, 32, 51, 234));
        track.anchorMin = new Vector2(0, 1);
        track.anchorMax = Vector2.one;
        var area = (RectTransform)hp.fillRect.parent;
        track.offsetMin = new Vector2(area.offsetMin.x + hp.fillRect.offsetMin.x, 1);
        track.offsetMax = new Vector2(area.offsetMax.x + hp.fillRect.offsetMax.x, 10);
        book.Collected += Pulse;
        halo = Band(track, "Glow", Color.clear).GetComponent<Image>();
        halo.rectTransform.anchorMin = Vector2.zero;
        halo.rectTransform.anchorMax = Vector2.one;
        halo.rectTransform.offsetMin = new Vector2(-5,-6);
        halo.rectTransform.offsetMax = new Vector2(5,6);
        halo.rectTransform.pivot = new Vector2(0,.5f);
        balance = Band(track, "Fill", new Color32(57, 212, 255, 255));
        fill = balance.GetComponent<Image>();
        balance.anchorMin = Vector2.zero;
        balance.anchorMax = Vector2.one;
        balance.offsetMin = Vector2.one;
        balance.offsetMax = -Vector2.one;
        balance.pivot = new Vector2(0, .5f);
        balance.localScale = new Vector3(0, 1, 1);
        for (int i = 0; i < 3; i++)
        {
            float y = 119 - i * 138;
            var slider = tanks[i] = i == 0 ? original : Instantiate(original, hud);
            var image = icons[i] = i == 0 ? icon : Instantiate(icon, hud);
            var label = labels[i] = i == 0 ? caption : Instantiate(caption, hud);
            slider.name = "Spell tank " + (i + 1);
            slider.interactable = false;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.wholeNumbers = false;
            slider.gameObject.SetActive(book.At(i));
            var rect = (RectTransform)slider.transform;
            if (i == 0) rect.localScale *= .87f;
            rect.anchoredPosition = new Vector2(-806, y);
            Place(image.rectTransform, y, 72, 72);
            image.preserveAspect = true;
            Place(label.rectTransform, y - 57, 145, 34);
            label.fontSize = 25;
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = 25;
            var spell = book.At(i);
            image.enabled = spell;
            if (spell) image.sprite = spell.icon;
            slider.fillRect.GetComponent<Image>().raycastTarget = false;
            image.raycastTarget = label.raycastTarget = false;
            label.enabled = !ArenaTouch.Mobile;
            label.text = spell ? $"{Key(book.Binding(i))}" : "";
        }
        // Build after cloning all icons so the copies don't inherit extra crosses.
        for (int i = 0; i < icons.Length; i++)
        {
            var cross = Band(icons[i].transform, "Frozen", Color.clear);
            locks[i] = cross.gameObject;
            foreach (int angle in new[] { -45, 45 })
            {
                var stroke = Band(cross, "Stroke", new Color32(254, 54, 71, 255));
                stroke.sizeDelta = new Vector2(74, 8);
                stroke.localRotation = Quaternion.Euler(0, 0, angle);
                stroke.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2, -2);
            }
            locks[i].SetActive(false);
        }
    }

    static RectTransform Band(Transform parent, string name, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        image.color = color;
        return image.rectTransform;
    }

    static void Place(RectTransform target, float y, float width, float height)
    {
        target.localScale = Vector3.one;
        target.sizeDelta = new Vector2(width, height);
        target.anchoredPosition = new Vector2(-809, y);
    }

    public static string Key(KeyCode key) => key == KeyCode.Mouse1 ? "RMB" : key.ToString().Replace("Alpha", "");

    public bool Tap(Vector2 screen)
    {
        for (int i=0;i<icons.Length;i++)
        {
            if (!book.At(i)) continue;
            var center=(Vector2)icons[i].rectTransform.position;
            if (Vector2.Distance(center,screen)>Screen.height*.058f) continue;
            book.TryCast(i,book.GetComponent<PlayerMovement>().CursorDirection());
            return true;
        }
        return false;
    }

    void LateUpdate()
    {
        if (!book || !book.enabled) return;
        balance.localScale = new Vector3(book.Mana / SpellBook.MaxMana, 1, 1);
        halo.rectTransform.localScale = new Vector3(balance.localScale.x, .6f + flash,1);
        halo.color = new Color(.17f,.84f,1,flash*.55f);
        fill.color = Color.Lerp(new Color32(57,212,255,255), Color.white, flash*1.6f);
        flash = Mathf.MoveTowards(flash, 0, Time.deltaTime*1.35f);
        for (int i = 0; i < 3; ++i)
        {
            var spell = book.At(i);
            if (!spell) { tanks[i].value = 0; continue; }
            if (locks[i].activeSelf != book.Locked) locks[i].SetActive(book.Locked);
            tanks[i].value = spell.cooldown > 0 ? 1 - book.Remaining(i) / spell.cooldown : 1;
            icons[i].color = book.Ready(i) ? Color.white : new Color(.7f,.76f,.89f,.56f);
            labels[i].color = book.Ready(i) ? Color.white : new Color32(152, 171, 200, 255);
        }
    }
}

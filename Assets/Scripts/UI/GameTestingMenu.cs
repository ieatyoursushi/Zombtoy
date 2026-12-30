using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Zombtoy.Arena
{
    // Use the existing uGUI EventSystem and menu typeface. A separate canvas
    // keeps the testing controls independent of the legacy scene's width scaling.
    internal sealed class GameTestingMenu : MonoBehaviour
    {
        static readonly Color Ink = new Color32(14, 14, 32, 255);
        static readonly Color Panel = new Color32(26, 26, 51, 255);
        static readonly Color Tile = new Color32(49, 51, 82, 255);
        static readonly Color Mint = new Color32(92, 252, 211, 255);
        static readonly Color Pink = new Color32(255, 111, 161, 255);
        static readonly Color Muted = new Color32(189, 195, 222, 255);
        static RunConfiguration previous;
        static bool reopen;
        Font title, body;
        Transform sheet;
        CanvasGroup underlying;
        GameObject entry;
        ProgressionMode mode;
        OpeningTitan opener;
        ArenaLayout.Room room;
        Entrance effect;
        InputField seed;
        Text hint;
        Action refresh;

        public static void Mount(Canvas canvas)
        {
            if (!canvas || canvas.GetComponent<GameTestingMenu>()) return;
            var menu = canvas.gameObject.AddComponent<GameTestingMenu>();
            menu.Prepare(canvas);
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler) scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var button = menu.Button(canvas.transform, "Game Testing", 0, -422, 510, 100, menu.Configure);
            menu.Style(button, true);
            menu.entry = button.gameObject;
            if (reopen)
            {
                reopen = false;
                menu.Configure();
            }
        }

        void Prepare(Canvas canvas)
        {
            title = canvas.GetComponentInChildren<Text>().font;
            body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            underlying = canvas.GetComponent<CanvasGroup>();
            if (!underlying) underlying = canvas.gameObject.AddComponent<CanvasGroup>();
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var t = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(parent, false);
            t.sizeDelta = new Vector2(width, height);
            t.anchoredPosition = new Vector2(x, y);
            return t;
        }

        static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        Text Label(Transform parent, string value, float x, float y, int size, Color color,
            float width = 1300, bool display = false, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var text = Rect(parent, "Label", x, y, width, size * 1.55f).gameObject.AddComponent<Text>();
            text.font = display ? title : body;
            text.fontSize = size;
            text.alignment = align;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        Button Button(Transform parent, string name, float x, float y, float w, float h, UnityAction click)
        {
            var image = Box(parent, name, x, y, w, h, Tile);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = colors.selectedColor = new Color(1.3f, 1.3f, 1.3f);
            colors.pressedColor = new Color(.75f, .75f, .8f);
            button.colors = colors;
            button.onClick.AddListener(click);
            Label(image.transform, name, 0, 0, 34, Color.white, w - 16, true);
            return button;
        }

        void Style(Button button, bool active)
        {
            button.image.color = active ? Mint : Tile;
            button.GetComponentInChildren<Text>().color = active ? Ink : Color.white;
        }

        void Open(string heading, string subtitle)
        {
            underlying.interactable = underlying.blocksRaycasts = false;
            var canvas = new GameObject("Game Testing Panel", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var backdrop = Box(canvas.transform, "Shade", 0, 0, 0, 0, new Color(.02f, .015f, .06f, .985f));
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            sheet = Box(canvas.transform, "Testing", 0, 0, 1570, 920, Panel).transform;
            Box(sheet, "Stripe", -261, 456, 1048, 8, Mint);
            Box(sheet, "Stripe", 524, 456, 522, 8, Pink);
            Label(sheet, heading, 0, 347, 78, Color.white, 1410, true);
            Label(sheet, subtitle, 0, 260, 32, Muted, 1450);
        }

        void Row(string label, float y, string[] labels, Func<int> index, Action<int> choose)
        {
            Label(sheet, label, -558, y, 28, Pink, 300, true, TextAnchor.MiddleLeft);
            float step = 1160f / labels.Length;
            for (int i = 0; i < labels.Length; ++i)
            {
                int value = i;
                var button = Button(sheet, labels[i], -430 + (i + .5f) * step, y, step - 14, 80,
                    () => { choose(value); refresh(); });
                refresh += () => Style(button, index() == value);
            }
        }

        void Configure()
        {
            if (sheet) return;
            Open("Game Testing", "Local experiments only. Your high score and leaderboard stay unchanged.");
            mode = previous?.Mode ?? ProgressionMode.Hybrid;
            room = previous?.Room == ArenaLayout.Room.DistributedCover ? ArenaLayout.Room.DistributedCover : ArenaLayout.Room.MostlyOpen;
            effect = previous?.Effect ?? Entrance.Instant;
            opener = previous?.Opener ?? OpeningTitan.None;
            refresh = null;
            Row("Progression", 165, new[] { "Hybrid", "Continuous", "Waves", "Adaptive" },
                () => (int)mode - 1, i => mode = (ProgressionMode)(i + 1));
            Row("Layout", 67, new[] { "Mostly Open", "Distributed Cover" },
                () => (int)room, i => room = (ArenaLayout.Room)i);
            Row("Entrance", -31, new[] { "Instant", "Glow" },
                () => (int)effect, i => effect = (Entrance)i);
            Row("Start with", -129, new[] { "Normal start", "Pulse Titan", "Rocket Titan" },
                () => (int)opener, i => opener = (OpeningTitan)i);
            Label(sheet, "Seed", -558, -226, 28, Pink, 300, true, TextAnchor.MiddleLeft);
            var field = Box(sheet, "Seed", -145, -226, 555, 86, Ink);
            seed = field.gameObject.AddComponent<InputField>();
            seed.targetGraphic = field;
            seed.textComponent = Label(field.transform, "", 0, 0, 40, Mint, 520);
            seed.contentType = InputField.ContentType.IntegerNumber;
            seed.characterLimit = 11;
            seed.text = (previous?.Seed ?? 623).ToString();
            hint = Label(sheet, "Keep the seed to compare runs.", 431, -226, 31, Muted, 580);
            Button(sheet, "Back", -484, -365, 448, 100, Close);
            Style(Button(sheet, "Start Test", 240, -365, 962, 100, StartTest), true);
            refresh();
            EventSystem.current.SetSelectedGameObject(sheet.Find(mode == ProgressionMode.NumberedWaves ? "Waves" : mode.ToString()).gameObject);
        }

        void StartTest()
        {
            if (!int.TryParse(seed.text, out int number))
            {
                hint.text = "Enter a valid 32-bit integer.";
                hint.color = Pink;
                return;
            }
            previous = new RunConfiguration(mode, room, effect, number, opener);
            ArenaRun.Play(previous);
        }

        void Close()
        {
            Destroy(sheet.root.gameObject);
            underlying.interactable = underlying.blocksRaycasts = true;
            EventSystem.current.SetSelectedGameObject(entry);
        }

        void Update()
        {
            if (entry && sheet && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        internal static void Results()
        {
            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            var menu = canvas.gameObject.AddComponent<GameTestingMenu>();
            menu.Prepare(canvas);
            menu.Summary();
        }

        void Summary()
        {
            var s = ArenaRun.Settings;
            var r = ArenaRun.Record;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Open("Test Results", $"{s.ModeName}    /    {s.LayoutName}    /    {s.Effect}    /    Seed {s.Seed}" +
                (s.Opener == OpeningTitan.None ? "" : $"    /    {s.Opener} Titan"));
            string[] labels = { "Score", "Kills", "Time", "Peak threat" };
            string[] values = { r.score.ToString("N0"), r.kills.ToString(), $"{r.activeSeconds:F1}s", r.peakLiveThreat.ToString() };
            for (int i = 0; i < 4; ++i)
            {
                float x = (i - 1.5f) * 360;
                Box(sheet, "Metric", x, 70, 340, 215, Ink);
                Label(sheet, labels[i], x, 120, 30, Pink, 320, true);
                Label(sheet, values[i], x, 40, 58, Color.white, 326, true);
            }
            Label(sheet, $"Ended by {r.reason}     /     {r.arrivals} reinforcements     /     {r.effects} glows", 0, -111, 34, Muted);
            Label(sheet, ArenaRun.Saved ? "Saved locally. Standard scores unchanged." : "Save failed. Standard scores unchanged.",
                ArenaRun.Saved ? -170 : 0, -198, 34, ArenaRun.Saved ? Mint : Pink, 900);
            if (ArenaRun.Saved)
                Button(sheet, "Open Records", 456, -198, 375, 75, () =>
                    Application.OpenURL(new Uri(System.IO.Path.GetDirectoryName(ArenaRun.FilePath)).AbsoluteUri));
            Button(sheet, "Main Menu", -482, -342, 462, 112, () => SceneManager.LoadScene("Menu"));
            Button(sheet, "Change Test", 0, -342, 462, 112, () =>
            {
                previous = s;
                reopen = true;
                SceneManager.LoadScene("Menu 4");
            });
            var replay = Button(sheet, "Replay", 482, -342, 462, 112, () => ArenaRun.Play(s));
            Style(replay, true);
            EventSystem.current.SetSelectedGameObject(replay.gameObject);
        }
    }
}

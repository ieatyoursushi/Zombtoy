#if TESTING_PROBE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zombtoy.Arena;

// Standalone seven-scene test player with its own bundle ID and preference store.
internal sealed class TestingProbe : MonoBehaviour
{
    static string Output => Environment.GetEnvironmentVariable("TESTING_OUTPUT");
    static readonly string[] Keys = { "HighScore", "LastRunScore", "LastRunHighScore", "LastRunKills", "HasFinalizedRun" };
    static readonly int[] Standard = { 400, 300, 400, 3, 1 };
    static readonly string[] Modes = { "Hybrid", "Continuous", "Waves", "Adaptive" };
    static readonly string[] Rooms = { "Mostly Open", "Distributed Cover" };
    readonly List<string> arrivals = new();
    readonly HashSet<string> ids = new();
    static void Check(bool value, string label)
    {
        if (!value) throw new Exception("Game Testing failed " + label);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        Application.runInBackground = true;
        Time.captureDeltaTime = 1f / 60;
        Application.logMessageReceived += (line, stack, level) =>
        {
            if (level == LogType.Error || level == LogType.Exception || level == LogType.Assert)
                Application.Quit(2);
        };
        Check(Application.identifier == "local.zombtoy.testingprobe", "probe identity");
        DontDestroyOnLoad(new GameObject("Testing probe").AddComponent<TestingProbe>());
    }

    static void Intact()
    {
        for (int i = 0; i < Keys.Length; ++i)
            Check(PlayerPrefs.GetInt(Keys[i], -1) == Standard[i], Keys[i]);
    }

    static void Click(string name)
    {
        var target = GameObject.Find(name);
        Check(target && target.TryGetComponent<Button>(out _), "button " + name);
        var button = target.GetComponent<Button>();
        Check(button.IsInteractable(), "disabled " + name);
        button.onClick.Invoke();
    }

    static IEnumerator SceneReady(string expected)
    {
        yield return null;
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == expected, "load " + expected);
    }

    static IEnumerator Capture(string name)
    {
        if (Application.isBatchMode) yield break;
        yield return new WaitForEndOfFrame();
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Output, name + ".png"), texture.EncodeToPNG());
        Destroy(texture);
    }

    void Arrival(GameObject actor)
    {
        var p = actor.transform.position;
        arrivals.Add($"{actor.name} {p.x:F2} {p.z:F2} {EnemyManager.Instance.Roster.Population.Now:F2}");
        Check(!actor.GetComponent<EnemyHealth>().CanAttack, "grace");
    }

    // Test the presentation boundary separately from pacing. Build a live
    // population through the normal placement service, then reveal one group.
    IEnumerator FullRoom(bool glow)
    {
        var manager = EnemyManager.Instance;
        var roster = manager.Roster;
        roster.Director.Finish();
        roster.Director = null;
        var bunny = SpatialTrial.Rows(manager).First(x => x.enemyPrefab.name == "Zombunny").enemyPrefab;
        var lens = Camera.main;
        FindFirstObjectByType<CamerPOV>().enabled = false;
        FindFirstObjectByType<CamerFollow>().enabled = false;
        lens.orthographic = true;
        lens.orthographicSize = 60;
        lens.nearClipPlane = -100;
        var origin = lens.transform.position;
        lens.transform.position = origin + Vector3.right * 500;
        // Lift the policy budget in this fixture only to reach the hard cap.
        roster.Population.Target = manager.MaxEnemies;
        int attempts = 0;
        while (roster.Population.Live < manager.MaxEnemies - 3)
        {
            Check(++attempts < 100, "filling room");
            for (int j = 0; j < 3 && roster.Population.Live < manager.MaxEnemies - 3; ++j)
                roster.AdmitSpatial(bunny, null, out _);
            yield return null;
        }
        Check(ArenaRun.Record.effects == 0, "offscreen pulse");
        lens.transform.position = origin;
        for (int j = 0; j < 3; ++j) Check(roster.AdmitSpatial(bunny, null, out _), "final group");
        Check(roster.Population.Live == manager.MaxEnemies && !roster.AdmitSpatial(bunny, null, out _), "hard cap");
        Check(ArenaRun.Record.peakEffects == (glow ? 3 : 0), "concurrent glows");
        double before = Time.realtimeSinceStartupAsDouble;
        for (int frame = 0; frame < 36; ++frame) yield return null;
        double mean = (Time.realtimeSinceStartupAsDouble - before) * 1000 / 36;
        Check(!FindFirstObjectByType<EntranceGlow>(), "full room pulse cleanup");
        Debug.Log($"[Full room] live={roster.Population.Live} peak={ArenaRun.Record.peakEffects} meanMs={mean:F3}");
    }

    IEnumerator Start()
    {
        yield return SceneReady("Menu");
        if (Environment.GetEnvironmentVariable("TESTING_RESTART") == "1")
        {
            Intact();
            Check(!ArenaRun.Testing, "stale configuration");
            Click("Button");
            yield return SceneReady("Menu 4");
            Click("Isometric");
            yield return SceneReady("Level1");
            Check(!ArenaRun.Testing && EnemyManager.Instance.Roster.Director.Mode == ProgressionMode.Continuous &&
                FindFirstObjectByType<ArenaLayout>().Active == ArenaLayout.Room.MostlyOpen, "standard route");
            ScoreManager.Instance.AddScore(550);
            GameEvents.GameOver();
            Check(PlayerPrefs.GetInt("HighScore") == 550 && PlayerPrefs.GetInt("LastRunScore") == 550,
                "standard scoring restored");
            File.WriteAllText(Path.Combine(Output, "restart.txt"), "PASS");
            Application.Quit(0);
            yield break;
        }
        for (int i = 0; i < Keys.Length; ++i) PlayerPrefs.SetInt(Keys[i], Standard[i]);
        PlayerPrefs.Save();
        int start = File.Exists(ArenaRun.FilePath) ? File.ReadAllLines(ArenaRun.FilePath).Length : 0;
        Click("Button");
        yield return SceneReady("Menu 4");
        yield return Capture("entry");
        Click("Game Testing");
        yield return null;
        yield return Capture("controls");
        Click("Back");
        yield return null;
        Click("Game Testing");
        yield return null;
        var input = GameObject.Find("Seed").GetComponent<InputField>();
        input.text = "-";
        Click("Start Test");
        Check(!ArenaRun.Testing, "invalid seed");
        input.text = "623";
        var summaries = new List<string>();
        // A single fresh opening isolates the entrance from prior scene reloads.
        string pair = Environment.GetEnvironmentVariable("TESTING_PAIR");
        int first = pair == null ? 0 : int.Parse(pair);
        int trials = pair != null ? 1 : Application.isBatchMode ? 8 : 2;
        bool glowSeries = Environment.GetEnvironmentVariable("TESTING_GLOW") == "1";
        for (int trial = 0; trial < trials; ++trial)
        {
            int i = Application.isBatchMode ? 2 * (first + trial) + (glowSeries ? 1 : 0) : trial;
            int mode = i / 4, room = i / 2 % 2;
            bool glow = i % 2 == 1;
            if (i != 0)
            {
                Click(Modes[mode]);
                Click(Rooms[room]);
                Click(glow ? "Glow" : "Instant");
            }
            UnityEngine.Random.InitState(623);
            Click("Start Test");
            yield return SceneReady("Level1");
            var s = ArenaRun.Settings;
            var r = ArenaRun.Record;
            var roster = EnemyManager.Instance.Roster;
            Check(s != null && roster.Director.Mode == (ProgressionMode)(mode + 1) &&
                FindFirstObjectByType<ArenaLayout>().Active == (ArenaLayout.Room)room &&
                s.Effect == (Entrance)(i % 2) && s.Seed == 623 && roster.Population.Clear, "configuration");
            ScoreManager.Instance.ResetScore();
            Intact();
            var health = FindFirstObjectByType<PlayerHealth>();
            health.startingHealth = health.currentHealth = 100000;
            FindFirstObjectByType<CamerPOV>().enabled = false;
            var lens = Camera.main;
            lens.orthographic = true;
            lens.nearClipPlane = -100;
            lens.orthographicSize = 60;
            arrivals.Clear();
            GameEvents.OnEnemySpawned += Arrival;
            yield return new WaitForSeconds(3.1f);
            Check(arrivals.Count > 0 && (FindFirstObjectByType<EntranceGlow>() != null) == glow, $"visible only {i} effects={r.effects} ortho={lens.orthographic} size={lens.orthographicSize}");
            if (!Application.isBatchMode)
            {
                var enemy = FindFirstObjectByType<EnemyHealth>();
                var offset = lens.transform.forward * 18;
                lens.transform.position = enemy.transform.position + Vector3.up - offset;
                lens.orthographicSize = 5;
                yield return Capture(glow ? "glow" : "instant");
                lens.orthographicSize = 60;
            }
            yield return new WaitForSeconds(.7f);
            Check(!FindFirstObjectByType<EntranceGlow>(), "pulse cleanup");
            yield return new WaitForSeconds(9);
            GameEvents.OnEnemySpawned -= Arrival;
            Debug.Log($"[Pair] {i} {string.Join("|", arrivals)}");
            Check(r.firstAttackSeconds >= 3 && r.firstDamageSeconds >= r.firstAttackSeconds &&
                r.peakLiveThreat > 0 && (r.effects > 0) == glow, "metrics");
            if (pair != null)
            {
                FindFirstObjectByType<Pause>().exit();
                yield return SceneReady("Menu 1");
                Check(ArenaRun.Saved && r.reason == "pause exit", "pair finish");
                Intact();
                File.WriteAllText(Path.Combine(Output, "report.jsonl"), JsonUtility.ToJson(r));
                Application.Quit(0);
                yield break;
            }
            GameEvents.EnemyKilled(900, Vector3.zero);
            Check(ScoreManager.GetHighScore() == 400 && r.score == 900 && r.kills == 1, "test reward");
            if (trial == 0)
            {
                health.TakeDamage(200000);
                health.RestartLevel();
            }
            else FindFirstObjectByType<Pause>().exit();
            yield return SceneReady("Menu 1");
            GameEvents.GameOver();
            ArenaRun.Finish("duplicate");
            Check(ArenaRun.Saved && ids.Add(r.id) && r.reason == (trial == 0 ? "death" : "pause exit"), "finish");
            if (trial == 0) yield return Capture("results");
            Intact();
            summaries.Add(JsonUtility.ToJson(r));
            if (trial == 0)
            {
                Click("Replay");
                yield return SceneReady("Level1");
                Check(ArenaRun.Record.id != r.id && ArenaRun.Settings == s && ScoreManager.GetScore() == 0, "replay");
                yield return FullRoom(glow);
                FindFirstObjectByType<Pause>().exit();
                yield return SceneReady("Menu 1");
                Check(ids.Add(ArenaRun.Record.id), "replay ID");
                Intact();
            }
            if (trial + 1 < trials)
            {
                Click("Change Test");
                yield return SceneReady("Menu 4");
            }
        }
        Click("Main Menu");
        yield return SceneReady("Menu");
        Intact();
        Check(!ArenaRun.Testing && ScoreManager.GetScore() == 0 &&
            ScoreManager.GetLastRunStats().score == Standard[1], "menu reset");
        var lines = File.ReadAllLines(ArenaRun.FilePath).Skip(start).ToArray();
        Check(lines.Length == trials + 1 && lines.All(line => ids.Remove(JsonUtility.FromJson<RunRecord>(line).id)),
            "exactly once");
        File.WriteAllLines(Path.Combine(Output, "report.jsonl"), summaries);
        Debug.Log("[Game Testing] PASS " + trials + " trials plus replay");
        Application.Quit(0);
    }
}
#endif

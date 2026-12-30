using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zombtoy.Arena
{
    internal enum OpeningTitan { None, Pulse, Rocket }
    public enum Entrance { Instant, Glow }

    // A null configuration is the standard route. Even the default choices
    // made in Game Testing create an experiment before Level1 activation.
    internal sealed class RunConfiguration
    {
        public readonly ProgressionMode Mode;
        public readonly ArenaLayout.Room Room;
        public readonly Entrance Effect;
        public readonly int Seed;
        public readonly OpeningTitan Opener;

        public RunConfiguration(ProgressionMode mode, ArenaLayout.Room room, Entrance effect, int seed, OpeningTitan opener = OpeningTitan.None)
        {
            Mode = mode;
            Room = room;
            Effect = effect;
            Seed = seed;
            Opener = opener;
        }

        public string LayoutName => Room switch
        {
            ArenaLayout.Room.DistributedCover => "Distributed Cover",
            ArenaLayout.Room.Original => "Original",
            _ => "Mostly Open"
        };
        public string ModeName => Mode == ProgressionMode.NumberedWaves ? "Numbered Waves" : Mode.ToString();
    }

    [Serializable]
    internal sealed class RunRecord
    {
        public string id, build, utc, mode, layout, entrance, reason;
        public string buildGuid;
        public string kind = "Experiment", mapRevision = "M6.5", parameters = "M7.99", opener;
        public int seed, score, kills, peakLive, peakLiveThreat, peakCommittedThreat, arrivals, children,
            cancelledChildren, expiredChildren, deferred, wave, effects, peakEffects, frames;
        public double activeSeconds, firstAttackSeconds = -1, firstDamageSeconds = -1, meanFrameMs, maxFrameMs;
    }

    internal static class ArenaRun
    {
        internal static RunConfiguration Settings { get; private set; }
        internal static RunRecord Record { get; private set; }
        internal static bool Testing => Settings != null;
        internal static bool Finished => Record?.reason != null;
        internal static bool Saved { get; private set; }
        internal static string FilePath
        {
            get
            {
#if UNITY_EDITOR
                if (UnityEditor.SessionState.GetBool("ZombtoyValidation.SmokeSession", false))
                    return Path.Combine(Application.temporaryCachePath, "ZombtoySmoke", "runs.jsonl");
#endif
                return Path.Combine(Application.persistentDataPath, "GameTesting", "runs.jsonl");
            }
        }
        static int activeEffects;
        static double totalMs;
        static PlayerHealth player;
        static ArenaRoster roster;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Settings = null;
            Record = null;
            roster = null;
            player = null;
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
            Application.quitting -= Quit;
            Application.quitting += Quit;
        }

        static void Quit() => Finish("quit");

        static void Loaded(UnityEngine.SceneManagement.Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || scene.name == "Level1") return;
            Finish("scene change");
            if (scene.name == "Menu 1" && Testing)
            {
                GameTestingMenu.Results();
                return;
            }
            Settings = null;
            Record = null;
        }

        internal static void Play(RunConfiguration config)
        {
            Finish("restart");
            Settings = config;
            Record = null;
            Time.timeScale = 1;
            SceneManager.LoadScene("Level1");
        }

        internal static RunConfiguration LaunchOverride()
        {
#if !ARENA_PROBE
            var mode = EncounterDirector.Selection();
            var room = ArenaLayout.Selection();
            var args = Environment.GetCommandLineArgs();
            bool glow = Array.IndexOf(args, "-glow") >= 0;
            if (mode != ProgressionMode.Continuous || room != ArenaLayout.Room.MostlyOpen ||
                glow || Array.IndexOf(args, "-experiment") >= 0)
                return new RunConfiguration(mode, room, glow ? Entrance.Glow : Entrance.Instant,
                    int.TryParse(Environment.GetEnvironmentVariable("ARENA_SEED"), out int seed) ? seed : 623);
#endif
            return null;
        }

        // ArenaLayout runs before the scene's managers. Replays get a new ID.
        internal static void Begin()
        {
            Finish("reload");
            Settings ??= LaunchOverride();
            if (!Testing) return;
            var s = Settings;
            Saved = false;
            activeEffects = 0;
            totalMs = 0;
            Record = new RunRecord
            {
                id = Guid.NewGuid().ToString("N"), build = Application.version, buildGuid = Application.buildGUID,
                utc = DateTime.UtcNow.ToString("O"), seed = s.Seed, mode = s.Mode.ToString(),
                layout = s.Room.ToString(), entrance = s.Effect.ToString(), opener = s.Opener.ToString()
            };
            UnityEngine.Random.InitState(s.Seed);
        }

        internal static void Attach(ArenaRoster current, PlayerHealth health)
        {
            if (!Testing || Finished) return;
            if (player) player.OnDamageTaken -= Hit;
            roster = current;
            player = health;
            player.OnDamageTaken += Hit;
        }

        internal static void Attack()
        {
            if (roster != null && Record.firstAttackSeconds < 0)
                Record.firstAttackSeconds = roster.Population.Now;
        }

        static void Hit(int damage)
        {
            if (damage > 0 && Record.firstDamageSeconds < 0)
                Record.firstDamageSeconds = roster.Population.Now;
        }

        internal static void Sample(bool countFrame = true)
        {
            if (roster == null || Finished) return;
            var r = Record;
            var pop = roster.Population;
            r.activeSeconds = pop.Now;
            r.peakLive = Math.Max(r.peakLive, pop.Live);
            r.peakLiveThreat = Math.Max(r.peakLiveThreat, pop.LiveThreat);
            r.peakCommittedThreat = Math.Max(r.peakCommittedThreat, pop.Threat);
            r.arrivals = roster.Director?.AdmittedCount ?? 0;
            r.children = pop.ActivatedChildren;
            r.expiredChildren = pop.Expired;
            r.cancelledChildren = pop.Cancelled;
            r.deferred = roster.Spatial.Deferred;
            r.wave = (roster.Director?.Policy as NumberedWaves)?.Wave ?? 0;
            if (!countFrame) return;
            double ms = 1000 * Time.unscaledDeltaTime;
            totalMs += ms;
            r.meanFrameMs = totalMs / ++r.frames;
            r.maxFrameMs = Math.Max(r.maxFrameMs, ms);
        }

        internal static void Score(int points, int kills)
        {
            if (Record == null || Finished) return;
            Record.score = points;
            Record.kills = kills;
        }

        internal static void Effect(RunRecord owner, bool started)
        {
            if (Record != owner || Finished) return;
            if (started)
            {
                owner.effects++;
                owner.peakEffects = Math.Max(owner.peakEffects, ++activeEffects);
            }
            else activeEffects--;
        }

        internal static void Finish(string reason)
        {
            if (Record == null || Finished) return;
            if (player) player.OnDamageTaken -= Hit;
            Sample(false);
            roster?.Finish(reason, false);
            Sample(false);
            roster = null;
            player = null;
            Record.reason = reason;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.AppendAllText(FilePath, JsonUtility.ToJson(Record) + "\n");
                Saved = true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError("Could not save experiment " + Record.id + " " + e.Message);
            }
        }
    }
}

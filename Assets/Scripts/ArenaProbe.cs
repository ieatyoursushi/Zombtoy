#if ARENA_PROBE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Phase = Zombtoy.Jack.JackTackle.Phase;

// Compiled only in the isolated probe player. No hooks in ordinary builds.
public sealed class ArenaProbe : MonoBehaviour
{
    [Serializable] class Route
    {
        public string anchor;
        public Vector3 position;
        public float length;
        public int corners;
    }

    [Serializable] class Arrival
    {
        public string type;
        public float time, distance;
        public Vector3 position;
    }

    [Serializable] class Report
    {
        public string layout, mode;
        public int seed, triangles, connectedTriangles, frames, peak, damageEvents;
        public float area, totalArea, firstDamage = -1, seconds, medianMs, p95Ms;
        public List<Route> routes = new List<Route>();
        public List<Arrival> arrivals = new List<Arrival>();
    }

    readonly Report data = new Report();
    readonly HashSet<int> seen = new HashSet<int>();
    PlayerHealth player;
    float start;
    static string Output => Environment.GetEnvironmentVariable("ARENA_OUTPUT");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        int seed = int.Parse(Environment.GetEnvironmentVariable("ARENA_SEED") ?? "623");
        UnityEngine.Random.InitState(seed);
        Application.runInBackground = true;
        Time.captureDeltaTime = 1f / 60f;
        var probe = new GameObject("ArenaProbe").AddComponent<ArenaProbe>();
        DontDestroyOnLoad(probe.gameObject);
        probe.data.seed = seed;
        Application.logMessageReceived += (message, stack, type) =>
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                Application.Quit(2);
        };
    }

    void MeasureRoutes()
    {
        var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = 1 };
        if (!NavMesh.SamplePosition(player.transform.position, out var origin, 2f, filter))
            throw new Exception("Player off walkable mesh");
        var mesh = NavMesh.CalculateTriangulation();
        var path = new NavMeshPath();
        bool Reachable(Vector3 point) =>
            NavMesh.CalculatePath(origin.position, point, filter, path) &&
            path.status == NavMeshPathStatus.PathComplete &&
            Vector3.Distance(path.corners.Last(), point) < 0.05f;
        for (int i = 0; i < mesh.indices.Length; i += 3)
        {
            if (mesh.areas[i / 3] != 0) continue;
            var a = mesh.vertices[mesh.indices[i]];
            var b = mesh.vertices[mesh.indices[i+1]];
            var c = mesh.vertices[mesh.indices[i+2]];
            float area = Mathf.Abs(Vector3.Cross(b-a, c-a).y) / 2;
            data.totalArea += area;
            data.triangles++;
            if (!Reachable((a+b+c)/3)) continue;
            data.area += area;
            data.connectedTriangles++;
        }
        foreach (var point in GameObject.FindGameObjectsWithTag("SpawnPoint").OrderBy(x => x.name))
        {
            var route = new Route { anchor = point.name, position = point.transform.position, length = -1 };
            if (NavMesh.SamplePosition(route.position, out var hit, 2, filter) && Reachable(hit.position))
            {
                var corners = path.corners;
                route.corners = corners.Length;
                route.length = 0;
                for (int j = 1; j < corners.Length; j++)
                    route.length += Vector3.Distance(corners[j-1], corners[j]);
            }
            data.routes.Add(route);
        }
        if (data.area <= 0) throw new Exception("Invalid Level1 baseline");
    }

    void Record(GameObject actor)
    {
        if (!seen.Add(actor.GetInstanceID())) return;
        data.arrivals.Add(new Arrival {
            time = Time.time - start, type = actor.name.Replace("(Clone)", ""),
            position = actor.transform.position,
            distance = Vector3.Distance(player.transform.position, actor.transform.position)
        });
    }

    static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception("Arena regression: " + message);
    }

    IEnumerator SplitTrial()
    {
        var manager = EnemyManager.Instance;
        manager.Roster.Director.Finish();
        manager.Roster.Director = null;
        var roster = manager.Roster;
        var pop = roster.Population;
        Require(pop.Live == 2, "initial actors");
        var clown = FindFirstObjectByType<EnemyShooting>().GetComponent<EnemyHealth>();
        var titan = FindFirstObjectByType<EnemyTargetShooting>().GetComponent<EnemyHealth>();
        var sites = clown.GetComponentsInChildren<SpawnClown>();
        int requested = sites.Sum(x => x.SplitCount);
        Require(sites.Length == 2 && requested >= 2 && requested <= 4, "two sites");
        int kills = 0;
        void Count(int score, Vector3 point) => kills++;
        GameEvents.OnEnemyKilled += Count;
        titan.TakeDamage(10000, titan.transform.position, this);
        clown.TakeDamage(10000, clown.transform.position, this);
        clown.TakeDamage(10000, clown.transform.position, this);
        yield return new WaitForSeconds(.3f);
        Require(!pop.Clear && pop.Live == 0 && pop.Reserved == requested, "delayed last split");
        Time.timeScale = 0;
        double frozen = pop.Now;
        for (int i=0; i<90; i++) yield return null;
        Require(pop.Now == frozen && pop.Reserved == requested, "pause");
        Time.timeScale = 1;
        yield return new WaitForSeconds(1.1f);
        Require(pop.Live == requested && pop.Reserved == 0 && pop.ActivatedChildren == requested,
            $"all children placed, clock={pop.Now} live={pop.Live} reserved={pop.Reserved}");
        var children = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None).Where(x => !x.isDead).ToArray();
        Require(children.Length == requested && children.All(c => !c.CanAttack &&
            c.GetComponent<NavMeshAgent>().isOnNavMesh), "grace and navigation");
        foreach (var c in children) c.TakeDamage(1000, c.transform.position, this);
        yield return new WaitForSeconds(.3f);
        Require(pop.Clear && pop.Threat == 0, "clear after final child");
        yield return new WaitForSeconds(4);
        Require(kills == 2 + requested && pop.Clear, "once-only animation rewards");
        GameEvents.OnEnemyKilled -= Count;
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        yield return null;
        yield return null;
        var next = EnemyManager.Instance.Roster.Population;
        Require(pop.Finished && next != pop && next.Live == 2, "fresh roster on replay");
        var second = FindFirstObjectByType<EnemyShooting>().GetComponent<EnemyHealth>();
        second.TakeDamage(10000, second.transform.position, this);
        yield return new WaitForSeconds(.3f);
        int outstanding = next.Reserved;
        Require(outstanding >= 2, "replay split");
        GameEvents.PlayerDeath();
        yield return new WaitForSeconds(1.4f);
        Require(next.Finished && next.Cancelled == outstanding && next.ActivatedChildren == 0,
            "death cancels delayed split");
        File.WriteAllText(Output, $"PASS children={requested} kills={kills} replayCancelled={outstanding}");
        Application.Quit(0);
    }

    IEnumerator JackTrial()
    {
        var manager = EnemyManager.Instance;
        var roster = manager.Roster;
        var rows = SpatialTrial.Rows(manager);
        var row = rows.Single(x => x.enemyPrefab.GetComponent<Zombtoy.Jack.JackTackle>());
        bool night = Environment.GetCommandLineArgs().Contains("-coverArena");
        var tuning = row.enemyPrefab.GetComponent<Zombtoy.Jack.JackTackle>();
        tuning.nightChance = night ? 1 : 0;
        Require(row.spawnWeight > 0 && row.maxConcurrent > 0, "Jack eligible");
        foreach (var other in rows) if (other != row) other.spawnWeight = 0;
        player.currentHealth = player.startingHealth = 10000;
        yield return new WaitForSeconds(row.startBufferTime + .25f);
        var jack = FindFirstObjectByType<Zombtoy.Jack.JackTackle>();
        Require(jack && roster.Population.Live == 1, "director admitted Jack");
        roster.Director.Finish();
        roster.Director = null;
        var health = jack.GetComponent<EnemyHealth>();
        Require(health.currentHealth == health.startingHealth, "Jack HP");
        var agent = jack.GetComponent<NavMeshAgent>();
        var toy = jack.GetComponentInChildren<Zombtoy.Jack.JackMechanism>();
        Require(agent.isOnNavMesh && toy && !jack.GetComponent<EnemyAttack>().enabled, "Jack components");
        Require(jack.Night == night && jack.winding && jack.spring && jack.drain && jack.mineModel, "Jack finish and cues");
        jack.trackWeight = jack.leadWeight = 0;
        jack.mineCap = 1;
        var book = player.GetComponent<SpellBook>();
        book.Restore(1000);
        var filter = Zombtoy.Arena.ArenaSurface.Walkable;
        Require(NavMesh.SamplePosition(player.transform.position, out var origin, 2, filter), "player projection");
        Vector3 lane = Vector3.zero;
        for (int i = 0; i < 16; i++)
        {
            var axis = Quaternion.Euler(0, 22.5f * i, 0) * Vector3.forward;
            var elbow = origin.position + axis * 3.5f;
            var side = Vector3.Cross(Vector3.up, axis) * 2;
            if (NavMesh.Raycast(origin.position, origin.position + axis * 8.5f, out _, filter) ||
                NavMesh.Raycast(elbow, elbow + side, out _, filter) ||
                NavMesh.Raycast(elbow, elbow - side, out _, filter)) continue;
            lane = axis;
            break;
        }
        Require(lane != Vector3.zero && agent.Warp(origin.position + lane * 8.5f), "clear leap lane");
        EnemyHealth Stand(string type, float separation)
        {
            var prefab = rows.Single(x => x.enemyPrefab.name == type).enemyPrefab;
            var actor = Instantiate(prefab, origin.position + lane * separation, Quaternion.identity);
            actor.GetComponent<EnemyMovement>().enabled = false;
            actor.GetComponent<EnemyAttack>().enabled = false;
            return actor.GetComponent<EnemyHealth>();
        }
        var light = Stand("Zombunny", 6.6f);
        var heavy = Stand("Giant Zombunny", 4.4f);
        var initial = light.transform.position;
        int before = player.currentHealth;
        jack.cooldown = 0;
        var capsule = jack.GetComponent<CapsuleCollider>();
        IEnumerator Await(Phase target, float seconds = 3)
        {
            float deadline = Time.time + seconds;
            while (jack.State != target && Time.time < deadline) yield return null;
            Require(jack.State == target, $"wanted {target}, got {jack.State} at {jack.transform.position}");
        }

        // Capture the actual player framebuffer when explicitly requested.
        IEnumerator Shot(string label)
        {
            if (Application.isBatchMode) yield break;
            yield return new WaitForEndOfFrame();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Output + "-" + label + ".png", frame.EncodeToPNG());
            Destroy(frame);
        }
        if (!Application.isBatchMode)
        {
            FindFirstObjectByType<CamerPOV>().enabled = false;
            FindFirstObjectByType<CamerFollow>().enabled = false;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (canvas.renderMode != RenderMode.WorldSpace) canvas.enabled = false;
            var lens = Camera.main;
            lens.orthographic = true;
            lens.orthographicSize = 5.4f;
            var focus = origin.position + lane * 4 + Vector3.up * 3.2f;
            lens.transform.position = focus + (Vector3.Cross(lane, Vector3.up) - lane * .65f + Vector3.up * .65f) * 17;
            lens.transform.LookAt(focus);
        }
        yield return null;
        Require(toy.mask.gameObject.activeInHierarchy && !health.CanAttack, "open during grace");
        yield return Shot("idle");
        yield return Await(Phase.Winding);
        var marked = jack.Landing;
        yield return new WaitForSeconds(jack.windUp * .85f);
        Require(!toy.mask.gameObject.activeSelf, "boxed windup");
        yield return Shot("windup");
        yield return Await(Phase.Leap);
        yield return new WaitForSeconds(jack.flight * .48f);
        float height = jack.transform.position.y - origin.position.y;
        Require(height > jack.arcHeight * .94f && toy.mask.gameObject.activeSelf &&
            capsule.bounds.center.y > height && !agent.updatePosition, "airborne body and spring " + height);
        yield return Shot("leap");
        Time.timeScale = 0;
        Vector3 frozen = jack.transform.position;
        for (int i = 0; i < 10; ++i) yield return null;
        Require(frozen == jack.transform.position && player.currentHealth == before, "pause and no swept damage");
        Time.timeScale = 1;
        yield return Await(Phase.Recover);
        Require(agent.isOnNavMesh && agent.updatePosition && !capsule.isTrigger &&
            Vector3.Distance(marked, jack.transform.position) < .25f, "grounded");
        Require(player.currentHealth == before - jack.damage, "single landing hit " + player.currentHealth);
        var mine = FindFirstObjectByType<Zombtoy.Jack.JackMine>();
        if (night)
        {
            Require(!mine && player.Frozen && !book.TryCast(0, lane) &&
                Mathf.Abs(book.Mana - (SpellBook.MaxMana - jack.manaDrain)) < 2, "freeze, drain, cast lock");
        }
        else
        {
            Require(!player.Frozen && player.DamageScale == .5f && mine, "classic mine and weaken");
            Require(Vector3.Distance(mine.transform.position, origin.position + lane * 8.5f) < .2f, "takeoff mine");
        }
        Require(light.currentHealth == light.startingHealth && heavy.currentHealth == heavy.startingHealth &&
            Vector3.Distance(initial, light.transform.position) < .3f, "bypass crowd");
        yield return new WaitForSeconds(.16f);
        yield return Shot("impact");
        Destroy(light.gameObject);
        Destroy(heavy.gameObject);
        yield return Await(Phase.Strike);
        yield return Await(Phase.Waiting);
        Require(player.currentHealth == before - jack.damage - jack.strikeDamage, "close strike");
        before = player.currentHealth;
        Vector3 launch = origin.position + lane * 8.5f;
        Require(agent.Warp(launch), "reset lane");
        yield return Await(Phase.Winding);
        marked = jack.Landing;
        player.GetComponent<PlayerMovement>().enabled = false;
        var home = player.transform.position;
        player.transform.position = home + lane * 5;
        Physics.SyncTransforms();
        yield return Await(Phase.Recover);
        Require(!player.Frozen, "freeze expiry");
        Require(marked == jack.Landing && player.currentHealth == before &&
            Vector3.Distance(marked, jack.transform.position) < .25f, $"dodge locked target {marked} actual {jack.Landing} toy {jack.transform.position} hero {player.transform.position} hp {player.currentHealth}/{before}");
        player.transform.position = home;
        Physics.SyncTransforms();
        if (!night)
        {
            yield return null;
            var replacement = FindFirstObjectByType<Zombtoy.Jack.JackMine>();
            var shake = Camera.main.GetComponent<ExplosionShake>();
            Require(!mine && replacement && (!shake || shake.Amplitude == 0), "oldest mine retired without shake");
            yield return new WaitForSeconds(jack.armDelay + .03f);
            player.transform.position = replacement.transform.position;
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Require(!replacement && player.currentHealth == before - jack.mineDamage &&
                Camera.main.GetComponent<ExplosionShake>().Amplitude > 0, "stepped mine damage and shake");
            player.transform.position = home;
            Physics.SyncTransforms();
            before = player.currentHealth;
        }

        // Move during the wind-up, then escape as soon as the box leaves the ground.
        jack.lockWeight = 0;
        jack.trackWeight = night ? 0 : 1;
        jack.leadWeight = night ? 1 : 0;
        Require(agent.Warp(launch), "reset for retarget");
        yield return Await(Phase.Winding);
        marked = jack.Landing;
        while (jack.State == Phase.Winding)
        {
            player.transform.position += lane * (3 * Time.deltaTime);
            Physics.SyncTransforms();
            yield return null;
        }
        Require(jack.State == Phase.Leap && Vector3.Dot(jack.Landing - marked, lane) > (night ? 2.6f : 1.4f),
            $"retarget moved {marked} to {jack.Landing}");
        marked = jack.Landing;
        player.transform.position = home;
        Physics.SyncTransforms();
        yield return Await(Phase.Recover);
        Require(marked == jack.Landing && player.currentHealth == before, "aim locked once airborne");
        jack.lockWeight = 1;
        jack.trackWeight = jack.leadWeight = 0;
        Require(agent.Warp(launch), "reset for cover");
        var wall = new GameObject("Jack test barrier").AddComponent<BoxCollider>();
        wall.transform.rotation = Quaternion.LookRotation(lane);
        wall.transform.position = origin.position + lane * 4 + Vector3.up * 5;
        wall.size = new Vector3(10, 10, .25f);
        Physics.SyncTransforms();
        yield return Await(Phase.Hop);
        Require(player.currentHealth == before, "high barrier prevents launch");
        wall.enabled = false;
        yield return Await(Phase.Leap, 5);
        wall.transform.position = (jack.Landing + home) * .5f + Vector3.up * .45f;
        wall.size = new Vector3(4, .9f, .08f);
        wall.enabled = true;
        Physics.SyncTransforms();
        yield return Await(Phase.Recover);
        Require(player.currentHealth == before && Vector3.Distance(jack.transform.position, jack.Landing) < .25f,
            "cover blocks shockwave");
        Destroy(wall.gameObject);
        Require(agent.Warp(launch), "reset for interruption");
        yield return Await(Phase.Leap);
        yield return new WaitForSeconds(.3f);
        agent.enabled = false;
        yield return null;
        yield return null;
        Require(jack.State == Phase.Recover && !capsule.isTrigger && agent.updatePosition, "interrupt");
        agent.enabled = true;
        // The interrupted leap still consumes its cooldown and recovery.
        yield return Await(Phase.Leap, 6);
        yield return new WaitForSeconds(.35f);
        int rewards = 0;
        void Reward(int points, Vector3 position) { if (points == health.scoreValue) rewards++; }
        GameEvents.OnEnemyKilled += Reward;
        health.TakeDamage(1, jack.transform.position, this);
        Require(health.HPSlider.activeSelf && health.currentHealth == health.startingHealth-1,"damage UI");
        health.TakeDamage(10000, jack.transform.position, this);
        health.TakeDamage(10000, jack.transform.position, this);
        yield return new WaitForSeconds(3);
        GameEvents.OnEnemyKilled -= Reward;
        Require(rewards == 1 && !jack && roster.Population.Clear && player.currentHealth == before, "one Jack death and release");
        File.WriteAllText(Output, $"PASS Jack night={night} rise={height:F2} crowd bypass, strike, dodge, cover, pause, interruption, death, reward");
        Application.Quit(0);
    }

    IEnumerator Start()
    {
        yield return null;
        player = FindFirstObjectByType<PlayerHealth>();
        if (Environment.GetEnvironmentVariable("ARENA_JACK") == "1")
        {
            yield return JackTrial();
            yield break;
        }
        data.layout = FindFirstObjectByType<Zombtoy.Arena.ArenaLayout>().Active.ToString();
        if (Environment.GetEnvironmentVariable("ARENA_TRAVERSAL") == "1")
        {
            yield return LayoutTrial.Run(player, Output);
            yield break;
        }
        if (Environment.GetEnvironmentVariable("ARENA_SPLIT") == "1")
        {
            yield return SplitTrial();
            yield break;
        }
        if (!Application.isBatchMode && Environment.GetEnvironmentVariable("ARENA_SCREEN") == "1")
        {
            // Capture just this player's framebuffer with the diagnostic map visible.
            yield return new WaitForSeconds(3.6f);
            yield return new WaitForEndOfFrame();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Output, frame.EncodeToPNG());
            Destroy(frame);
            Application.Quit(0);
            yield break;
        }
        var roster = EnemyManager.Instance.Roster;
        Require(roster == null || (roster.Population.Clear && roster.Population.Threat == 0), "empty start");
        Require(FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None).Length == 0, "no scene enemies");
        data.mode = roster?.Director?.Mode.ToString() ?? "comparison";
        if (Environment.GetEnvironmentVariable("ARENA_POLICY") == "1")
        {
            yield return ProgressionTrial.Run(player, data.seed, data.layout, Output);
            yield break;
        }
        MeasureRoutes();
        SpatialTrial trial = Environment.GetEnvironmentVariable("ARENA_TRACE") == "1"
            ? new SpatialTrial(EnemyManager.Instance, player.transform) : null;
        player.currentHealth = player.startingHealth = 100000;
        start = Time.time;
        player.OnDamageTaken += amount =>
        {
            if (data.damageEvents++ == 0) data.firstDamage = Time.time - start;
        };
        GameEvents.OnEnemySpawned += Record;
        var times = new List<double>();
        double previous = Time.realtimeSinceStartupAsDouble;
        while (Time.time - start < 65)
        {
            yield return null;
            trial?.Tick();
            double now = Time.realtimeSinceStartupAsDouble;
            times.Add((now - previous) * 1000);
            previous = now;
            data.peak = Math.Max(data.peak, EnemyManager.GetActiveCount());
        }
        GameEvents.OnEnemySpawned -= Record;
        data.seconds = Time.time - start;
        times.Sort();
        data.frames = times.Count;
        data.medianMs = (float)times[times.Count / 2];
        data.p95Ms = (float)times[times.Count * 95 / 100];
        trial?.Finish(Output, data.arrivals.Count);
        File.WriteAllText(Output, JsonUtility.ToJson(data, true));
        Application.Quit(data.arrivals.Count > 0 && data.damageEvents > 0 ? 0 : 3);
    }
}
#endif

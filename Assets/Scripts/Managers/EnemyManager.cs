using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using Zombtoy.Arena;

/// <summary>
/// Centralized enemy spawning and management system
/// Scalable for multiple enemy types and multiplayer
/// </summary>
public class EnemyManager : Singleton<EnemyManager>
{
    // Singleton overrides
    protected override bool AllowAutoCreate => false; // Only present in gameplay scenes
    protected override bool Persistent => true;       // Persist through result load if needed (optional)
    protected override bool LogCreation => false;
    [System.Serializable]
    public class EnemySpawnData
    {
        public GameObject enemyPrefab;
        public int spawnWeight = 1;
        [Min(1)] public int threatCost = 1;
        public float minSpawnTime = 1f;
        public float maxSpawnTime = 5f;
        public int maxConcurrent = 10;
        public bool canSpawnInGroups = false;
        public int groupSizeMin = 1;
        public int groupSizeMax = 1;
    // Delay (seconds) after GameStarted before this enemy type can begin spawning
        public float startBufferTime = 0f;

    }
    
    [Header("Spawn Configuration")]
    [SerializeField] private EnemySpawnData[] enemyTypes;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float baseSpawnTime = 3f;
    [SerializeField] private float spawnTimeReduction = 0.99f;
    [SerializeField] private float minimumSpawnTime = 0.6f;
    [SerializeField] private int maxTotalEnemies = 50;
    
    [Header("Dependencies")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private zombieCount zombieCounter;
    
    // Runtime data
    private List<GameObject> activeEnemies = new List<GameObject>();
    private Dictionary<GameObject, EnemySpawnData> enemyTypeMap = new Dictionary<GameObject, EnemySpawnData>();
    // per-prefab next available time (cooldown) to enforce min/max per-type spawn spacing
    private Dictionary<GameObject, float> nextAvailableTime = new Dictionary<GameObject, float>();
    private float currentSpawnTime;
    private bool spawningEnabled = true; 
    private float gameStartTimestamp = -1f; // set when GameStarted event fires

    // Properties
    ArenaRoster arena;
    internal ArenaRoster Roster => arena;
    bool opportunity;
    System.Random schedule;
    SpawnOverlay overlay;
    bool SpatialMode => arena != null && !fixedArena;
    static readonly bool fixedArena = System.Environment.GetCommandLineArgs().Contains("-fixedArena");
    int lastPublished = -1;
    public int ActiveEnemyCount => arena?.Population.Live ?? activeEnemies.Count;
    public int CommittedCount => arena?.Population.Committed ?? activeEnemies.Count;
    public bool PopulationClear => arena?.Population.Clear ?? (activeEnemies.Count == 0);
    public int MaxEnemies => maxTotalEnemies;
    public bool CanSpawn => spawningEnabled && 
                           CommittedCount < maxTotalEnemies &&
                           playerHealth != null && 
                           playerHealth.currentHealth > 0 &&
                           (SpatialMode || (spawnPoints != null && spawnPoints.Length > 0));
    
    protected override void Awake()
    {
        Debug.Log($"[EnemyManager] Awake called on {gameObject.name} in scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        base.Awake();
        currentSpawnTime = baseSpawnTime;
        InitializeEnemyTypes();
    }
    
    private void Start()
    {
        if (Instance != this) return;
        InitializeDependencies();
        SubscribeToEvents();
        StartSpawning();
    }
    
    void OnEnable()
    {
        // Re-initialize dependencies when entering a new scene
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }
    
    void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    
    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (Instance != this) return;
        overlay?.Dispose();
        overlay = null;
        schedule = null;
        arena?.Finish("scene change", true);
        arena = null;
        opportunity = false;
        Debug.Log($"[EnemyManager] Scene loaded: {scene.name}, refreshing dependencies");
        Debug.Log($"[EnemyManager] Previous spawn points: {(spawnPoints?.Length ?? 0)}");
        
        // Clear active enemies list since they're destroyed with the old scene
        activeEnemies.Clear();
        GameEvents.EnemyCountChanged(0);
        
        // Reset references so they get re-found in the new scene
        playerHealth = null;
        zombieCounter = null;
        spawnPoints = null;
        
        // Re-initialize everything for the new scene
        InitializeDependencies();
        
        // Ensure zombie counter is reset after dependencies are found
        if (zombieCounter != null)
        {
            zombieCounter.entityCount = 0;
        }
        
        Debug.Log($"[EnemyManager] New spawn points: {(spawnPoints?.Length ?? 0)}");
        
        if (scene.name == "Level1" && !System.Environment.GetCommandLineArgs().Contains("-legacyArena"))
        {
            currentSpawnTime = baseSpawnTime;
            gameStartTimestamp = -1;
            InitializeEnemyTypes();
            BeginArena(true);
            spawningEnabled = true;
        }

        // Restart spawning if we were spawning before
        if (spawningEnabled)
        {
            StartSpawning();
        }
    }
    
    protected override void OnDestroy()
    {
        overlay?.Dispose();
        arena?.Finish("manager destroyed", true);
        base.OnDestroy();
        UnsubscribeFromEvents();
    }
    
    private void InitializeDependencies()
    {
        Debug.Log("[EnemyManager] Initializing dependencies...");
        
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }
            
        if (zombieCounter == null)
        {
            zombieCounter = GameObject.Find("ZombieCount")?.GetComponent<zombieCount>();
            if (zombieCounter == null)
            {
                Debug.LogWarning("[EnemyManager] ZombieCount not found in scene!");
            }
        }
        
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Level1" &&
            !fixedArena && !System.Environment.GetCommandLineArgs().Contains("-legacyArena"))
        {
            spawnPoints = System.Array.Empty<Transform>();
            return;
        }
        if (spawnPoints == null || spawnPoints.Length == 0 || !AreSpawnPointsValid())
        {
            Debug.Log("[EnemyManager] Finding spawn points...");
            var holder = GameObject.Find("EnemySpawnPoints");
            if (holder != null)
            {
                var list = new System.Collections.Generic.List<Transform>();
                foreach (Transform t in holder.transform)
                {
                    if (t != holder.transform) // Don't include the parent itself
                        list.Add(t);
                }
                spawnPoints = list.ToArray();
                Debug.Log($"[EnemyManager] Found {spawnPoints.Length} spawn points from holder");
            }
            else
            {
                Debug.LogWarning("[EnemyManager] EnemySpawnPoints holder not found in scene!");
                
                // Fallback: find any objects with "SpawnPoint" in the name
                var fallbackPoints = GameObject.FindGameObjectsWithTag("SpawnPoint");
                if (fallbackPoints.Length == 0)
                {
                    fallbackPoints = GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.InstanceID)
                        .Where(go => go.name.ToLower().Contains("spawn"))
                        .ToArray();
                }
                
                if (fallbackPoints.Length > 0)
                {
                    spawnPoints = fallbackPoints.Select(go => go.transform).ToArray();
                    Debug.Log($"[EnemyManager] Found {spawnPoints.Length} fallback spawn points");
                }
                else
                {
                    spawnPoints = new Transform[0]; // Ensure it's not null
                    Debug.LogError("[EnemyManager] No spawn points found in scene!");
                }
            }
        }
        
        Debug.Log($"[EnemyManager] Dependencies initialized - PlayerHealth: {playerHealth != null}, ZombieCounter: {zombieCounter != null}, SpawnPoints: {(spawnPoints?.Length ?? 0)}");
    }
    
    private bool AreSpawnPointsValid()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
            return false;
            
        // Check if any of the spawn points have been destroyed
        foreach (var spawnPoint in spawnPoints)
        {
            if (spawnPoint == null)
            {
                Debug.LogWarning("[EnemyManager] Found destroyed spawn point reference, refreshing spawn points");
                return false;
            }
        }
        
        return true;
    }
    
    private void InitializeEnemyTypes()
    {
        enemyTypeMap.Clear();
    nextAvailableTime.Clear();
        foreach (var enemyData in enemyTypes)
        {
            if (enemyData.enemyPrefab != null)
            {
                enemyTypeMap[enemyData.enemyPrefab] = enemyData;
                // initialize availability: immediately if no per-type buffer; otherwise mark as not-yet-available
                if (enemyData.startBufferTime <= 0f)
                    nextAvailableTime[enemyData.enemyPrefab] = 0f;
                else
                    nextAvailableTime[enemyData.enemyPrefab] = float.MaxValue;
            }
        }
    }
    
    private void SubscribeToEvents()
    {
        GameEvents.OnEnemySpawned += RegisterEnemy;
        GameEvents.OnEnemyDestroyed += UnregisterEnemy;
        GameEvents.OnGameStarted += HandleGameStarted; 
        GameEvents.OnPlayerDeath += EndRun;
        GameEvents.OnPlayerRevive += HandlePlayerRevive;
        GameEvents.OnGamePaused += StopSpawning;
        GameEvents.OnGameResumed += StartSpawning;
    }
    
    private void UnsubscribeFromEvents()
    {
        GameEvents.OnEnemySpawned -= RegisterEnemy;
        GameEvents.OnEnemyDestroyed -= UnregisterEnemy;
        GameEvents.OnGameStarted -= HandleGameStarted;
        GameEvents.OnPlayerDeath -= EndRun;
        GameEvents.OnPlayerRevive -= HandlePlayerRevive;
        GameEvents.OnGamePaused -= StopSpawning;
        GameEvents.OnGameResumed -= StartSpawning;
    }
    
    void BeginArena(bool adopt)
    {
        int seed = int.TryParse(System.Environment.GetEnvironmentVariable("ARENA_SEED"), out int value)
            ? value : System.Environment.TickCount;
        seed = ArenaRun.Settings?.Seed ?? seed;
        arena = new ArenaRoster(playerHealth.transform, enemyTypes, maxTotalEnemies, seed);
        schedule = fixedArena ? new System.Random(seed ^ 0x6624) : null;
        overlay?.Dispose();
        overlay = SpatialMode ? new SpawnOverlay(arena.Spatial) : null;
        if (adopt) arena.AdoptSceneActors(enemyTypes);
        // Admit the selected opening fixture before the director computes its initial threat budget.
        var opener = ArenaRun.Settings?.Opener ?? OpeningTitan.None;
        if (adopt && opener != OpeningTitan.None)
        {
            var row = enemyTypes.FirstOrDefault(r => r?.enemyPrefab && r.enemyPrefab.GetComponent<EnemyTargetShooting>());
            if (row == null || !arena.AdmitSpatial(row.enemyPrefab, null, out _))
                Debug.LogWarning("No valid opening Titan spawn on this layout.");
        }
        if (SpatialMode)
            arena.Director = new EncounterDirector(arena, playerHealth, enemyTypes, seed,
                baseSpawnTime, minimumSpawnTime, spawnTimeReduction);
        ArenaRun.Attach(arena, playerHealth);
        opportunity = false;
        lastPublished = -1;
        PublishCount();
    }

    void EndRun()
    {
        StopSpawning();
        ArenaRun.Finish("death");
        arena?.Finish("player death", false);
        PublishCount();
    }

    void PublishCount()
    {
        if (arena == null || lastPublished == ActiveEnemyCount) return;
        lastPublished = ActiveEnemyCount;
        if (zombieCounter != null) zombieCounter.entityCount = lastPublished;
        GameEvents.EnemyCountChanged(lastPublished);
    }

    // Call once after installing a replacement bake in the same scene.
    // Reservations, threat, random streams and timers remain owned by this run.
    public bool RefreshArenaSurface()
    {
        if (!SpatialMode || playerHealth == null) return false;
        arena.Spatial.RebuildSurface();
        overlay?.Dispose();
        overlay = new SpawnOverlay(arena.Spatial);
        return arena.Spatial.Surface.Area > 0;
    }

    void OnGUI()
    {
        overlay?.Draw(arena);
        if (arena != null && ArenaRun.Testing && !ArenaRun.Finished)
            GUI.Box(new Rect(Screen.width / 2f - 130, Screen.height - 36, 260, 24),
                $"TEST   /   {ArenaRun.Settings.ModeName}   /   {ArenaRun.Settings.Effect}");
        if (arena?.Director?.Policy is not NumberedWaves waves || arena.Population.Finished) return;
        var phase = arena.Director.Current.Phase;
        string state = phase switch
        {
            Phase.Intermission => "complete",
            Phase.Clearing => "clear the remaining toys",
            Phase.Blocked => "waiting for space",
            _ => $"{waves.Remaining} reinforcement points"
        };
        var rect = new Rect(Screen.width / 2f - 116, Screen.height * .17f, 232, 25);
        GUI.Box(rect, $"Wave {waves.Wave}   /   {state}");
    }

    // Coalesce timer callbacks, process deaths and reserve offspring first.
    void LateUpdate()
    {
        if (overlay != null && Input.GetKeyDown(KeyCode.F6)) overlay.Toggle();
        if (arena == null || !spawningEnabled || Time.timeScale <= 0 || playerHealth == null ||
            playerHealth.isDead || arena.Population.Finished) return;
        arena.Tick(Time.deltaTime);
        ArenaRun.Sample();
        if (!SpatialMode && opportunity)
        {
            opportunity = false;
            SpawnGroup();
        }
        PublishCount();
    }

    private void HandleGameStarted()
    {
        // A duplicate ScoreManager can publish from Awake between scene unload
        // and sceneLoaded. Only sceneLoaded can bind the next Level1 player.
        if (arena != null && playerHealth == null) return;
        Debug.Log("[EnemyManager] Game started, refreshing dependencies and resetting state");
        
        // Clear any existing enemies
        if (arena != null || activeEnemies.Count > 0)
        {
            ClearAllEnemies();
        }
        
        // Reset spawn timing
        currentSpawnTime = baseSpawnTime;
        
        // Refresh dependencies
        InitializeDependencies();
        
        // Reset zombie counter
        if (zombieCounter != null)
        {
            zombieCounter.entityCount = 0;
        }
        
        // Start spawning
        gameStartTimestamp = Time.time;
        // set per-type availability based on their configured startBufferTime
        foreach (var enemyData in enemyTypes)
        {
            if (enemyData?.enemyPrefab == null) continue;
            float buf = Mathf.Max(0f, enemyData.startBufferTime);
            nextAvailableTime[enemyData.enemyPrefab] = Time.time + buf;
        }

        StartSpawning();
    }
    
    private void HandlePlayerRevive()
    {
        Debug.Log("[EnemyManager] Player revived, refreshing dependencies and clearing enemies");
        Debug.Log($"[EnemyManager] Current spawn points before refresh: {(spawnPoints?.Length ?? 0)}");
        
        // Clear any remaining enemies from the previous game
        if (arena != null || activeEnemies.Count > 0)
        {
            Debug.Log($"[EnemyManager] Clearing {activeEnemies.Count} remaining enemies");
            ClearAllEnemies();
        }
        
        // Refresh dependencies in case spawn points were destroyed/recreated
        InitializeDependencies();
        
        Debug.Log($"[EnemyManager] Spawn points after refresh: {(spawnPoints?.Length ?? 0)}");
        
        // Reset zombie counter
        if (zombieCounter != null)
        {
            zombieCounter.entityCount = 0;
        }
        
        // Start spawning
        gameStartTimestamp = Time.time;
        foreach (var enemyData in enemyTypes)
        {
            if (enemyData?.enemyPrefab == null) continue;
            float buf = Mathf.Max(0f, enemyData.startBufferTime);
            nextAvailableTime[enemyData.enemyPrefab] = Time.time + buf;
        }
        StartSpawning();
    }
    
    private void StartSpawning()
    {
        spawningEnabled = true;
        if (IsInvoking(nameof(SpawnEnemy)))
            CancelInvoke(nameof(SpawnEnemy));
        if (SpatialMode) return; // Active-time director owns all ordinary Level1 admissions.
        // If game start timestamp not set (no GameStarted event), treat this as start
        if (gameStartTimestamp < 0f)
        {
            gameStartTimestamp = Time.time;
            // initialize per-type availability based on startBufferTime if they were left as MaxValue
            foreach (var enemyData in enemyTypes)
            {
                if (enemyData?.enemyPrefab == null) continue;
                if (!nextAvailableTime.ContainsKey(enemyData.enemyPrefab) || nextAvailableTime[enemyData.enemyPrefab] == float.MaxValue)
                {
                    float buf = Mathf.Max(0f, enemyData.startBufferTime);
                    nextAvailableTime[enemyData.enemyPrefab] = Time.time + buf;
                }
            }
        }

        InvokeRepeating(nameof(SpawnEnemy), currentSpawnTime, currentSpawnTime);
    }
    
    private void StopSpawning()
    {
        opportunity = false;
        spawningEnabled = false;
        CancelInvoke(nameof(SpawnEnemy));
    }
    
    private void SpawnEnemy()
    {
        if (arena == null) SpawnGroup();
        else if (Time.timeScale > 0) opportunity = true;
    }

    bool skipBossGroup;
    private void SpawnGroup()
    {
        if (!CanSpawn || enemyTypes.Length == 0)
        {
            if (!spawningEnabled) return;
            
            // Log specific issues for debugging
            if (!SpatialMode && (spawnPoints == null || spawnPoints.Length == 0))
                Debug.LogWarning("[EnemyManager] Cannot spawn: No spawn points available");
            else if (playerHealth == null)
                Debug.LogWarning("[EnemyManager] Cannot spawn: PlayerHealth is null");
            else if (ActiveEnemyCount >= maxTotalEnemies)
                Debug.LogWarning("[EnemyManager] Cannot spawn: Max enemy limit reached");
                
            return;
        }
            
        // Non-spatial modes receive discrete timer callbacks instead of director steps.
        skipBossGroup = EnemyHealth.BossActive && !skipBossGroup;
        if (skipBossGroup) return;

        // Select an available enemy type based on weighted probability among currently-ready types
        var enemyData = SelectRandomAvailableEnemyType();
        if (enemyData == null || enemyData.enemyPrefab == null)
        {
            // No available types this tick
            return;
        }
            
        // Check concurrent limit for this enemy type
        int currentCount = arena?.Population.Count(enemyData.enemyPrefab.GetInstanceID())
            ?? GetActiveEnemyCount(enemyData.enemyPrefab);
        if (currentCount >= enemyData.maxConcurrent)
            return;

        // Check per-type cooldown availability
        if (nextAvailableTime.TryGetValue(enemyData.enemyPrefab, out float availableAt))
        {
            if (Time.time < availableAt)
            {
                // not ready yet for this type, skip this tick
                return;
            }
        }
            
        int spawned = SpawnAtAnchors(enemyData);
        if (spawned == 0) return;
        // Schedule next available time for this enemy type using its min/max spawn time
        float minT = Mathf.Max(0f, enemyData.minSpawnTime);
        float maxT = Mathf.Max(minT, enemyData.maxSpawnTime);
        float wait = schedule == null ? Random.Range(minT, maxT) :
            Mathf.Lerp(minT, maxT, (float)schedule.NextDouble());
        nextAvailableTime[enemyData.enemyPrefab] = Time.time + wait;
        
        // Update spawn timing
        UpdateSpawnTiming();
        
        // No direct zombieCounter update here; handled in RegisterEnemy per spawned enemy.
    }
    
    int GroupSize(EnemySpawnData row)
    {
        if (!row.canSpawnInGroups) return 1;
        return schedule == null ? Random.Range(row.groupSizeMin, row.groupSizeMax + 1)
            : schedule.Next(row.groupSizeMin, row.groupSizeMax + 1);
    }

    int SpawnAtAnchors(EnemySpawnData row)
    {
        if (!AreSpawnPointsValid()) InitializeDependencies();
        if (!CanSpawn) return 0;
        Transform anchor = null;
        for (int i = 0; i < spawnPoints.Length && anchor == null; ++i)
            anchor = spawnPoints[Random.Range(0, spawnPoints.Length)];
        if (anchor == null) return 0;
        int count = GroupSize(row);
        for (int i = 0; i < count; i++)
        {
            if (arena == null && ActiveEnemyCount + i >= maxTotalEnemies) return i;
            Vector3 pos = anchor.position;
            if (i > 0)
            {
                pos += Random.insideUnitSphere * 3f;
                pos.y = anchor.position.y;
            }
            if (arena != null)
            {
                if (!arena.Admit(row.enemyPrefab, pos, anchor.rotation)) return i;
            }
            else
            {
                var actor = Instantiate(row.enemyPrefab, pos, anchor.rotation);
                GameEvents.EnemySpawned(actor);
            }
        }
        return count;
    }

    /// <summary>
    /// Selects a random enemy type weighted by spawnWeight but only from those types whose nextAvailableTime <= Time.time
    /// Returns null if no types are currently available.
    /// </summary>
    private EnemySpawnData SelectRandomAvailableEnemyType()
    {
        var available = new List<EnemySpawnData>();
        foreach (var e in enemyTypes)
        {
            if (e?.enemyPrefab == null) continue;
            if (nextAvailableTime.TryGetValue(e.enemyPrefab, out float t))
            {
                if (Time.time >= t)
                    available.Add(e);
            }
            else
            {
                // If no entry, consider available
                available.Add(e);
            }
        }

        if (available.Count == 0) return null;

        int totalWeight = 0;
        foreach (var e in available) totalWeight += Mathf.Max(0, e.spawnWeight);
        if (totalWeight <= 0) return available[0];

        int rv = schedule == null ? Random.Range(0, totalWeight) : schedule.Next(totalWeight);
        int cw = 0;
        foreach (var e in available)
        {
            cw += e.spawnWeight;
            if (rv < cw) return e;
        }

        return available[0];
    }
    
    private int GetActiveEnemyCount(GameObject prefab)
    {
        int count = 0;
        foreach (var enemy in activeEnemies)
        {
            if (enemy != null && enemy.name.StartsWith(prefab.name))
                count++;
        }
        return count;
    }
    
    private void UpdateSpawnTiming()
    {
        if (currentSpawnTime > minimumSpawnTime)
        {
            currentSpawnTime *= spawnTimeReduction;
            currentSpawnTime = Mathf.Max(currentSpawnTime, minimumSpawnTime);
            
            // Update invoke timing
            CancelInvoke(nameof(SpawnEnemy));
            InvokeRepeating(nameof(SpawnEnemy), currentSpawnTime, currentSpawnTime);
        }
    }
    
    private void RegisterEnemy(GameObject enemy)
    {
        if (arena != null) return;
        if (enemy != null && !activeEnemies.Contains(enemy))
        {
            activeEnemies.Add(enemy);
            GameEvents.EnemyCountChanged(activeEnemies.Count);
            if (zombieCounter != null)
            {
                zombieCounter.entityCount++;
            }
            Debug.Log($"[EnemyManager] Registered enemy: {enemy.name} (total={activeEnemies.Count})");
        }
    }
    
    private void UnregisterEnemy(GameObject enemy)
    {
        if (arena != null) return;
        if (enemy != null)
        {
            bool removed = activeEnemies.Remove(enemy);
            if (removed)
            {
                GameEvents.EnemyCountChanged(activeEnemies.Count);
                // Update zombie counter (backwards compatibility)
                if (zombieCounter != null && zombieCounter.entityCount > 0)
                {
                    zombieCounter.entityCount--;
                }
                Debug.Log($"[EnemyManager] Unregistered enemy: {enemy.name} (remaining={activeEnemies.Count})");
            }
            else
            {
                // If we didn't have it in our list, log for investigation
                Debug.LogWarning($"[EnemyManager] Unregister called for unknown enemy: {enemy.name}");
            }
        }
    }
    
    public void ClearAllEnemies()
    {
        if (arena != null)
        {
            arena.Finish("population reset", true);
            if (playerHealth != null) BeginArena(false);
            return;
        }
        foreach (var enemy in activeEnemies)
        {
            if (enemy != null)
                Destroy(enemy);
        }
        activeEnemies.Clear();
    GameEvents.EnemyCountChanged(0);
        
        if (zombieCounter != null)
            zombieCounter.entityCount = 0;
    }
    
    public void SetSpawnRate(float multiplier)
    {
        currentSpawnTime = baseSpawnTime / multiplier;
        currentSpawnTime = Mathf.Max(currentSpawnTime, minimumSpawnTime);
    }
    
    public void ForceRefreshDependencies()
    {
        Debug.Log("[EnemyManager] Force refreshing dependencies");
        InitializeDependencies();
    }
    
    // Static methods for backwards compatibility
    public static void StopAllSpawning() => Instance?.StopSpawning();
    public static void StartAllSpawning() => Instance?.StartSpawning();
    public static int GetActiveCount() => Instance?.ActiveEnemyCount ?? 0;
    public static void RefreshDependencies() => Instance?.ForceRefreshDependencies();
}

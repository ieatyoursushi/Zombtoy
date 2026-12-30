using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Zombtoy.Arena
{
    // Level1 adapter. The director plans ordinary entries after child work.
    internal sealed class ArenaRoster
    {
        internal sealed class Spawn
        {
            public GameObject Prefab;
            public Vector3 Position;
            public Quaternion Rotation;
            public bool PlaySound;
            public float Grace;
        }

        const int MiniClownLimit = 20;
        const float DecisionPeriod = .1f;
        readonly System.Random offspring;
        readonly Transform player;
        readonly Dictionary<int, GameObject> instances = new Dictionary<int, GameObject>();
        readonly List<PopulationLedger<Spawn>.Entry> ready = new List<PopulationLedger<Spawn>.Entry>();
        internal readonly SpatialSpawner Spatial;
        readonly GameObject staging;
        readonly HashSet<int> childTypes = new HashSet<int>();
        internal readonly PopulationLedger<Spawn> Population;
        double elapsed;
        internal int Kills { get; private set; }
        internal EncounterDirector Director { get; set; }

        public ArenaRoster(Transform player, EnemyManager.EnemySpawnData[] rows, int limit, int seed)
        {
            this.player = player;
            offspring = new System.Random(seed);
            Spatial = new SpatialSpawner(player, seed);
            Population = new PopulationLedger<Spawn>(limit);
            Population.Rejected += (request, reason) =>
                Debug.Log($"[Arena] request {request.Id} parent {request.Parent} child {request.Ordinal} ended: {reason}");
            foreach (var row in rows)
            {
                if (row?.enemyPrefab == null) continue;
                var prefab = row.enemyPrefab;
                var sites = prefab.GetComponentsInChildren<SpawnClown>(true);
                Population.Define(prefab.GetInstanceID(), row.maxConcurrent, row.threatCost);
                foreach (var site in sites)
                {
                    int type = site.MiniClown.GetInstanceID();
                    if (childTypes.Add(type)) Population.Define(type, MiniClownLimit, 2);
                }
            }
            staging = new GameObject("Arena activation");
            staging.SetActive(false);
        }

        // Optional fixtures are adopted by exact prefab name before the first decision.
        public void AdoptSceneActors(EnemyManager.EnemySpawnData[] rows)
        {
            foreach (var health in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.InstanceID))
            {
                if (health.gameObject.scene != player.gameObject.scene || health.isDead) continue;
                var row = Array.Find(rows, r => r?.enemyPrefab != null && r.enemyPrefab.name == health.name);
                if (row == null)
                    throw new InvalidOperationException("Missing Level1 definition for " + health.name);
                var request = Population.TryReserve(row.enemyPrefab.GetInstanceID(),
                    new Spawn { Prefab = row.enemyPrefab });
                if (request == null || !Population.Activate(request))
                    throw new InvalidOperationException("Invalid initial population for " + health.name);
                Bind(health.gameObject, request);
            }
        }

        public bool AdmitSpatial(GameObject prefab, Vector3? center, out Vector3 point, GameObject variant = null)
        {
            point = default;
            if (!Population.CanReserve(prefab.GetInstanceID()) ||
                !Spatial.Choose(prefab, center, false, out point)) return false;
            Vector3 forward = player.position - point;
            forward.y = 0;
            return Admit(prefab, point, Quaternion.LookRotation(forward), SpatialSpawner.Grace, variant);
        }

        public bool Admit(GameObject prefab, Vector3 position, Quaternion rotation, float grace = 0, GameObject variant = null)
        {
            var request = Population.TryReserve(prefab.GetInstanceID(),
                new Spawn { Prefab = variant ? variant : prefab, Position = position, Rotation = rotation, Grace = grace });
            if (request == null || !Population.Activate(request)) return false;
            Publish(request);
            return true;
        }

        void Publish(PopulationLedger<Spawn>.Entry request)
        {
            var spawn = request.Payload;
            // Bind while inactive. Awake publishes one EnemySpawned after the commit.
            var instance = Object.Instantiate(spawn.Prefab, spawn.Position, spawn.Rotation, staging.transform);
            Bind(instance, request);
            instance.transform.SetParent(null, true);
            if (request.Parent == 0 && ArenaRun.Settings?.Effect == Entrance.Glow)
                EntranceGlow.ShowIfVisible(instance, ArenaRun.Record);
            if (spawn.PlaySound) GameObject.Find("PoofSound")?.GetComponent<AudioSource>()?.Play();
        }

        void Bind(GameObject instance, PopulationLedger<Spawn>.Entry request)
        {
            instances.Add(request.Id, instance);
            var health = instance.GetComponent<EnemyHealth>();
            var sites = instance.GetComponentsInChildren<SpawnClown>(true);
            foreach (var site in sites) site.PrepareSplit(offspring);
            health.BindArena(() => OnDeath(request.Id, sites), () =>
            {
                instances.Remove(request.Id);
                Population.QueueDeath(request.Id);
            }, request.Parent == 0 ? request.Payload.Grace : SpatialSpawner.ChildGrace);
        }

        void OnDeath(int id, SpawnClown[] sites)
        {
            if (sites.Length == 0)
            {
                if (Population.QueueDeath(id)) Kills++;
                return;
            }
            var children = new List<(int, Spawn)>();
            foreach (var site in sites)
            {
                if (!site.isActiveAndEnabled) continue;
                for (int i = 0; i < site.SplitCount; i++)
                {
                    var point = site.ClownSpawnPoint;
                    children.Add((site.MiniClown.GetInstanceID(), new Spawn {
                        Prefab = site.MiniClown, Position = point.position,
                        Rotation = point.rotation, PlaySound = i == 0
                    }));
                }
            }
            if (Population.QueueDeath(id, children)) Kills++;
        }

        public void Tick(float delta)
        {
            if (delta <= 0 || Population.Finished) return;
            elapsed += delta;
            if (elapsed < DecisionPeriod) return;
            Population.Step(elapsed, TryPlaceChild, ready);
            double step = elapsed;
            elapsed = 0;
            foreach (var request in ready)
                if (!Population.Finished) Publish(request);
            if (!Population.Finished) Director?.Step(step);
        }

        bool TryPlaceChild(PopulationLedger<Spawn>.Entry request)
        {
            var spawn = request.Payload;
            // Keep the original death site for subsequent retries.
            if (!Spatial.Choose(spawn.Prefab, spawn.Position, true, out var point)) return false;
            spawn.Position = point;
            return true;
        }

        public void Finish(string reason, bool destroyInstances)
        {
            Director?.Finish();
            Population.Finish(reason);
            if (!destroyInstances) return;
            foreach (var actor in instances.Values)
                if (actor != null) Object.Destroy(actor);
            instances.Clear();
            if (staging != null) Object.Destroy(staging);
        }
    }
}

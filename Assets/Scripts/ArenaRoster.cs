using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Zombtoy.Arena
{
    // Level1 adapter. Legacy spawn points/cooldowns remain owned by EnemyManager.
    internal sealed class ArenaRoster
    {
        internal sealed class Spawn
        {
            public GameObject Prefab;
            public Vector3 Position;
            public Quaternion Rotation;
            public bool PlaySound;
        }

        const int MiniClownLimit = 20;
        const float DecisionPeriod = .1f;
        readonly System.Random offspring;
        readonly Transform player;
        readonly Dictionary<int, GameObject> instances = new Dictionary<int, GameObject>();
        readonly List<PopulationLedger<Spawn>.Entry> ready = new List<PopulationLedger<Spawn>.Entry>();
        readonly List<Vector3> placements = new List<Vector3>();
        readonly NavMeshPath path = new NavMeshPath();
        readonly GameObject staging;
        readonly HashSet<int> childTypes = new HashSet<int>();
        internal readonly PopulationLedger<Spawn> Population;
        double elapsed;

        public ArenaRoster(Transform player, EnemyManager.EnemySpawnData[] rows, int limit, int seed)
        {
            this.player = player;
            offspring = new System.Random(seed);
            Population = new PopulationLedger<Spawn>(limit);
            Population.Rejected += (request, reason) =>
                Debug.Log($"[Arena] request {request.Id} parent {request.Parent} child {request.Ordinal} ended: {reason}");
            foreach (var row in rows)
            {
                if (row?.enemyPrefab == null) continue;
                var prefab = row.enemyPrefab;
                var sites = prefab.GetComponentsInChildren<SpawnClown>(true);
                // Provisional weights. The comparison run has no pressure target.
                Population.Define(prefab.GetInstanceID(), row.maxConcurrent, sites.Length > 0 ? 4 : 1);
                foreach (var site in sites)
                {
                    int type = site.MiniClown.GetInstanceID();
                    if (childTypes.Add(type)) Population.Define(type, MiniClownLimit, 2);
                }
            }
            staging = new GameObject("Arena activation");
            staging.SetActive(false);
        }

        // Scene Awake runs before the manager subscribes. Level1 has two
        // authored enemies, resolved by exact authored name only on load.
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

        public bool Admit(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            var request = Population.TryReserve(prefab.GetInstanceID(),
                new Spawn { Prefab = prefab, Position = position, Rotation = rotation });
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
            }, request.Parent == 0 ? 0 : .75f);
        }

        void OnDeath(int id, SpawnClown[] sites)
        {
            if (sites.Length == 0)
            {
                Population.QueueDeath(id);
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
            Population.QueueDeath(id, children);
        }

        public void Tick(float delta)
        {
            if (delta <= 0 || Population.Finished) return;
            elapsed += delta;
            if (elapsed < DecisionPeriod) return;
            placements.Clear();
            Population.Step(elapsed, TryPlaceChild, ready);
            elapsed = 0;
            foreach (var request in ready)
                if (!Population.Finished) Publish(request);
        }

        // Local MiniClown fallback only. M6.4 owns general arena placement.
        bool TryPlaceChild(PopulationLedger<Spawn>.Entry request)
        {
            var spawn = request.Payload;
            var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = 1 };
            if (!NavMesh.SamplePosition(player.position, out var target, 2, filter)) return false;
            var center = spawn.Position;
            center.y = target.position.y;
            for (int i = 0; i < 17; i++)
            {
                float angle = (request.Id + i + (int)(Population.Now * 10)) * 2.399963f;
                float radius = i == 0 ? 0 : 1.5f + (i-1)/4 * 1.5f;
                var candidate = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                if (!NavMesh.SamplePosition(candidate, out var hit, .65f, filter)) continue;
                Vector3 p = hit.position;
                if ((p - target.position).sqrMagnitude < 16) continue;
                // The Planks collider lies slightly above the baked NavMesh.
                // Require static support nearby, then test the whole body above it.
                if (!Physics.Raycast(p + Vector3.up * .2f, Vector3.down, out var floor,
                    .4f, ~0, QueryTriggerInteraction.Ignore) || floor.normal.y < .95f ||
                    floor.rigidbody != null) continue;
                Vector3 feet = floor.point;
                if (Physics.CheckCapsule(feet + Vector3.up * .55f, feet + Vector3.up * .65f,
                    .52f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (placements.Exists(other => (p - other).sqrMagnitude < 1.44f)) continue;
                if (!NavMesh.CalculatePath(p, target.position, filter, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                spawn.Position = p;
                placements.Add(p);
                return true;
            }
            return false;
        }

        public void Finish(string reason, bool destroyInstances)
        {
            Population.Finish(reason);
            if (!destroyInstances) return;
            foreach (var actor in instances.Values)
                if (actor != null) Object.Destroy(actor);
            instances.Clear();
            if (staging != null) Object.Destroy(staging);
        }
    }
}

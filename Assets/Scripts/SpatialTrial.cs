#if ARENA_PROBE || TESTING_PROBE
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Zombtoy.Arena;

// Probe-only snapshot. No live display settings or gameplay RNG are consumed.
internal sealed class SpatialTrial
{
    [Serializable] internal sealed class Trace
    {
        public Vector3[] triangles;
        public List<SpatialSpawner.Decision> decisions = new List<SpatialSpawner.Decision>();
        public int cameraPairs, coverage, blocked, edgeQueries;
    }
    readonly Trace data = new Trace();
    readonly SpatialSpawner spatial;
    readonly List<EnemyHealth> born = new List<EnemyHealth>();

    static void Check(bool value, string label)
    {
        if (!value) throw new Exception("Spatial probe failed: " + label);
    }

    internal static EnemyManager.EnemySpawnData[] Rows(EnemyManager manager) =>
        (EnemyManager.EnemySpawnData[])typeof(EnemyManager)
            .GetField("enemyTypes", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).GetValue(manager);

    public SpatialTrial(EnemyManager manager, Transform player)
    {
        spatial = manager.Roster.Spatial;
        data.triangles = spatial.Surface.Triangles.SelectMany(t => new[] { t.A,t.B,t.C }).ToArray();
        Check(data.triangles.Length > 0,"empty surface");
        var rows = Rows(manager);
        var first = new SpatialSpawner(player, 64);
        var second = new SpatialSpawner(player, 64);
        var lens = Camera.main;
        var original = lens.transform.position;
        bool projection = lens.orthographic;
        float size = lens.orthographicSize;
        foreach (var row in rows)
        {
            bool feasible = false;
            for (int n = 0; n < 4; ++n)
            {
                bool a = first.Choose(row.enemyPrefab,null,false,out var pa);
                lens.orthographic = true;
                lens.orthographicSize = n%2 == 0 ? 5 : 15;
                lens.transform.position = original + 15*Vector3.left;
                bool b = second.Choose(row.enemyPrefab,null,false,out var pb);
                lens.transform.position = original;
                lens.orthographic = projection;
                lens.orthographicSize = size;
                Check(a == b && pa == pb && first.Last.winner == second.Last.winner, "camera independence");
                data.cameraPairs++;
                feasible |= a;
            }
            Check(feasible, "no legal point for " + row.enemyPrefab.name);
            data.coverage++;
        }
        // Sample from four different player locations near the extremal walkable
        // triangles. A detached observer keeps the real player and camera untouched.
        var observer = new GameObject("Spatial observer");
        observer.transform.position = player.position;
        var edge = new SpatialSpawner(observer.transform, 77);
        foreach (var axis in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back,
            Vector3.left + Vector3.forward, Vector3.left + Vector3.back,
            Vector3.right + Vector3.forward, Vector3.right + Vector3.back })
        {
            var t = edge.Surface.Triangles.OrderByDescending(tri =>
                Vector3.Dot((tri.A+tri.B+tri.C)/3, axis)).First();
            observer.transform.position = (t.A+t.B+t.C)/3;
            Check(edge.Choose(rows[0].enemyPrefab,null,false,out var p) &&
                  Vector3.Distance(p,observer.transform.position) >= edge.Last.minimum, "edge");
            data.edgeQueries++;
        }
        UnityEngine.Object.Destroy(observer);
        var current = manager.Roster.Population;
        double area = spatial.Surface.Area;
        Check(manager.RefreshArenaSurface() && manager.Roster.Population == current &&
              current.Live == 0 && Math.Abs(area-spatial.Surface.Area) < .01, "refresh");

        // Fill the map for one synchronous query in the diagnostic player only.
        var blocker = new GameObject("Temporary occupancy");
        var box = blocker.AddComponent<BoxCollider>();
        box.size = spatial.Surface.Bounds.size + new Vector3(10,30,10);
        blocker.transform.position = spatial.Surface.Bounds.center;
        Physics.SyncTransforms();
        Check(!first.Choose(rows[0].enemyPrefab,null,false,out _), "blocked map accepted");
        data.blocked++;
        box.enabled = false;
        UnityEngine.Object.Destroy(blocker);
        Physics.SyncTransforms();
        spatial.Evaluated += Record;
        GameEvents.OnEnemySpawned += Observe;
    }

    void Observe(GameObject actor)
    {
        var health = actor.GetComponent<EnemyHealth>();
        Check(health != null && !health.CanAttack, "attack grace");
        born.Add(health);
    }

    public void Tick()
    {
        foreach (var actor in born)
        {
            var agent = actor.GetComponent<NavMeshAgent>();
            Check(agent.isOnNavMesh, "off mesh " + actor.name);
        }
        born.Clear();
    }

    void Record(SpatialSpawner.Decision d)
    {
        Check(d.queries <= SpatialSpawner.PathLimit && d.Samples.Count <= SpatialSpawner.Draws,"budget");
        if (d.winner >= 0)
        {
            Check(d.distance >= d.minimum && d.pathLength > 0, "distance/path");
            Check(d.Samples[d.winner].probability > 0, "zero chance");
            Check(Mathf.Abs(d.Samples.Sum(c => c.probability)-1) < .0001f,"normalization");
        }
        // Copy before the next member reuses the scratch buffers.
        data.decisions.Add(JsonUtility.FromJson<SpatialSpawner.Decision>(JsonUtility.ToJson(d)));
    }

    public void Finish(string file, int count)
    {
        spatial.Evaluated -= Record;
        GameEvents.OnEnemySpawned -= Observe;
        Check(count == spatial.Accepted && count > 0, "chosen vs actual");
        File.WriteAllText(file + ".trace",JsonUtility.ToJson(data));
        Debug.Log($"[Spatial trial] {data.coverage} types, {data.cameraPairs} camera pairs, " +
            $"{spatial.Accepted} accepted, {spatial.Deferred} deferred");
    }
}
#endif

#if ARENA_PROBE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Zombtoy.Arena;
using static UnityEngine.Object;

// A scripted observation trace in the disposable player, never in a standard build.
static class ProgressionTrial
{
    [Serializable] sealed class Sample
    {
        public double time, signal, smoothed, adjustment;
        public string phase;
        public int target, live, reserved, waiting, threat, liveThreat, wave, remaining, kills, spent;
    }

    [Serializable] sealed class Report
    {
        public string mode, layout;
        public int seed, peakThreat, peakLive, accepted, children, deferred, waves, expired;
        public double firstDamage = -1, firstAdmission = -1, maxAttackGap, overflowSeconds;
        public int crowdedCost, crowdedCount;
        public double crowdedOverflowSeconds;
        public List<Sample> samples = new();
    }

    static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception("Policy trial: " + label);
    }

    public static IEnumerator Run(PlayerHealth player, int seed, string layout, string output)
    {
        var manager = EnemyManager.Instance;
        var roster = manager.Roster;
        var pop = roster.Population;
        var director = roster.Director;
        var adaptive = director.Policy as Adaptive;
        var waves = director.Policy as NumberedWaves;
        var report = new Report { mode = director.Mode.ToString(), layout = layout, seed = seed };
        var rows = SpatialTrial.Rows(manager);
        Check(!manager.IsInvoking("SpawnEnemy") && pop.Clear, "second clock or nonempty opening");
        player.currentHealth = player.startingHealth = 100000;
        var spatial = new SpatialTrial(manager, player.transform);
        double previousDamage = -1;
        bool scripted = false;
        void Hit(int amount)
        {
            if (scripted) return;
            if (previousDamage < 0) report.firstDamage = pop.Now;
            else report.maxAttackGap = Math.Max(report.maxAttackGap, pop.Now - previousDamage);
            previousDamage = pop.Now;
        }
        player.OnDamageTaken += Hit;
        int arrivals = 0, debited = 0;
        void Arrive(GameObject actor)
        {
            arrivals++;
            Check(pop.Now >= 3, "opening delay");
            if (report.firstAdmission < 0) report.firstAdmission = pop.Now;
            if (actor.name.StartsWith("MiniClown")) return;
            var row = rows.Single(r => actor.name == r.enemyPrefab.name + "(Clone)");
            Check(pop.Now >= row.startBufferTime && pop.Overflow == 0, "early or over-budget ordinary entry");
            debited += row.threatCost;
        }
        GameEvents.OnEnemySpawned += Arrive;

        double nextSample = 0, nextClear = 18, previous = 0;
        bool paused = false, stressed = false, fell = false;
        int priorTarget = pop.Target, costAtWaveStart = 0, priorWave = 1;
        while (pop.Now < 105)
        {
            yield return null;
            spatial.Tick();
            Check(!pop.Finished && Time.time < 120, "stalled clock");
            if (pop.Now == previous) continue;
            if (pop.Overflow > 0) report.overflowSeconds += pop.Now - previous;
            previous = pop.Now;
            Check(pop.Committed <= manager.MaxEnemies && pop.LiveThreat <= pop.Threat, "global cap");
            foreach (var row in rows)
                Check(pop.Count(row.enemyPrefab.GetInstanceID()) <= row.maxConcurrent, "type cap");
            Check(debited == director.AdmittedCost, "actual admission cost");
            report.peakThreat = Math.Max(report.peakThreat,pop.Threat);
            report.peakLive = Math.Max(report.peakLive,pop.Live);
            fell |= pop.Target < priorTarget;
            priorTarget = pop.Target;
            if (waves != null)
            {
                if (waves.Wave != priorWave)
                {
                    costAtWaveStart = debited - (waves.Allocation - waves.Remaining);
                    priorWave = waves.Wave;
                }
                Check(!waves.Blocked && debited - costAtWaveStart + waves.Remaining == waves.Allocation, "wave spend");
                if (director.Current.Phase == Phase.Intermission) Check(pop.Clear, "premature rest");
            }
            if (pop.Now >= nextSample)
            {
                report.samples.Add(new Sample {
                    time = pop.Now, phase = director.Current.Phase.ToString(), target = pop.Target,
                    live = pop.Live, reserved = pop.Reserved, waiting = pop.Waiting, threat = pop.Threat,
                    liveThreat = pop.LiveThreat, wave = waves?.Wave ?? 0, remaining = waves?.Remaining ?? 0,
                    kills = roster.Kills, spent = director.AdmittedCost, signal = adaptive?.Signal ?? 0,
                    smoothed = adaptive?.Smoothed ?? 0, adjustment = adaptive?.Adjustment ?? 0
                });
                nextSample++;
            }
            if (!paused && pop.Now >= 2)
            {
                Time.timeScale = 0;
                for (int i=0; i<60; i++) yield return null;
                Check(pop.Now == previous && arrivals == 0, "pause");
                Time.timeScale = 1;
                paused = true;
            }
            if (pop.Now >= nextClear && pop.Now < 97)
            {
                foreach (var enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.InstanceID))
                    if (!enemy.isDead) enemy.TakeDamage(10000,enemy.transform.position,player);
                nextClear += 4;
            }
            if (!stressed && pop.Now >= 60)
            {
                scripted = true;
                player.TakeDamage(75000);
                scripted = false;
                stressed = true;
            }
        }
        GameEvents.OnEnemySpawned -= Arrive;
        player.OnDamageTaken -= Hit;
        spatial.Finish(output,arrivals);
        report.accepted = arrivals;
        report.children = pop.ActivatedChildren;
        report.expired = pop.Expired;
        report.deferred = roster.Spatial.Deferred;
        report.waves = waves?.Wave ?? 0;
        Check(report.firstAdmission < 3.2 && arrivals > 0 && report.firstDamage > 0, "opening encounter");
        Check(pop.Waiting == 0 && pop.Reserved == 0, "unresolved requests");
        if (waves != null) Check(waves.Wave >= 2, "wave advance");
        if (director.Mode == ProgressionMode.Hybrid) Check(fell, "no recovery");
        if (director.Mode == ProgressionMode.Continuous) Check(!fell, "continuous fell");
        if (adaptive != null) Check(report.samples.Any(s=>s.adjustment > 0) &&
            report.samples.Any(s=>s.adjustment < 0), "adaptive response");

        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        yield return null;
        yield return null;
        var replay = EnemyManager.Instance.Roster;
        Check(pop.Finished && replay != roster && replay.Population.Clear &&
            replay.Director.Mode == director.Mode && replay.Director.AdmittedCost == 0, "replay reset");
        if (waves != null) yield return BlockedWave(replay);
        else yield return Crowded(replay, report);
        File.WriteAllText(output,JsonUtility.ToJson(report,true));
        Application.Quit(0);
    }

    // Cooldowns can hide changes to the budget during rapid clears. Leave all
    // actors alive on replay and apply the same injury to each time-based mode.
    static IEnumerator Crowded(ArenaRoster roster, Report report)
    {
        var player = FindFirstObjectByType<PlayerHealth>();
        player.currentHealth = player.startingHealth = 100000;
        // Exclude contact detonations only here to isolate target-driven changes.
        foreach (var row in SpatialTrial.Rows(EnemyManager.Instance))
            if (row.enemyPrefab.GetComponent<SelfDestruct>()) row.spawnWeight = 0;
        var pop = roster.Population;
        var director = roster.Director;
        bool injured = false;
        double last = 0;
        int previous = 0;
        while (pop.Now < 50)
        {
            yield return null;
            Check(!pop.Finished && Time.timeSinceLevelLoad < 60, "crowded clock");
            if (last == pop.Now) continue;
            if (!injured && pop.Now >= 18)
            {
                player.TakeDamage(75000);
                injured = true;
            }
            Check(pop.Live >= previous && pop.Live == director.AdmittedCount, "no forced despawn");
            if (pop.Overflow > 0)
            {
                Check(pop.Live == previous, "new entry while over target");
                report.crowdedOverflowSeconds += pop.Now - last;
            }
            previous = pop.Live;
            last = pop.Now;
        }
        report.crowdedCost = director.AdmittedCost;
        report.crowdedCount = director.AdmittedCount;
        if (director.Mode == ProgressionMode.Hybrid)
            Check(report.crowdedOverflowSeconds > 0 && pop.Overflow == 0, "decline and recovery");
        if (director.Mode == ProgressionMode.Continuous)
            Check(report.crowdedOverflowSeconds == 0, "unexpected overflow");
    }

    static IEnumerator BlockedWave(ArenaRoster roster)
    {
        var waves = (NumberedWaves)roster.Director.Policy;
        var rows = SpatialTrial.Rows(EnemyManager.Instance);
        var weights = rows.Select(r=>r.spawnWeight).ToArray();
        foreach (var row in rows) row.spawnWeight = 0;
        yield return new WaitForSeconds(4);
        Check(waves.Remaining == 8 && waves.Failures == 0 && roster.Population.Clear, "no eligible types");
        for (int i=0; i<rows.Length; i++) rows[i].spawnWeight = weights[i];
        var obstacle = new GameObject("Probe occupancy").AddComponent<BoxCollider>();
        obstacle.size = new Vector3(120,20,120);
        Physics.IgnoreCollision(obstacle,FindFirstObjectByType<PlayerHealth>().GetComponent<Collider>());
        Physics.SyncTransforms();
        yield return new WaitForSeconds(9);
        Check(waves.Blocked && waves.Remaining == 8 && roster.Population.Clear, "blocked wave");
        Destroy(obstacle.gameObject);
        yield return new WaitForSeconds(5);
        Check(!waves.Blocked && waves.Remaining < 8, "space recovered");
    }
}
#endif

using System;
using UnityEngine;
using Row = EnemyManager.EnemySpawnData;

namespace Zombtoy.Arena
{
    // One director per spatial Level1 run. Only the roster can commit or publish actors.
    internal sealed class EncounterDirector
    {
        internal readonly ProgressionMode Mode;
        internal readonly IProgressionPolicy Policy;
        internal Pressure Current { get; private set; }
        internal int AdmittedCost { get; private set; }
        internal int AdmittedCount { get; private set; }
        readonly Row[] rows;
        readonly double[] available;
        readonly System.Random schedule;
        readonly ArenaRoster roster;
        readonly PlayerHealth player;
        readonly double minimum, reduction;
        double interval, nextGroup;
        int damage, lastKills;

        internal static ProgressionMode Selection()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-progression");
            if (index >= 0)
            {
                string value = index + 1 < args.Length ? args[index + 1] : "";
                if (value.Equals("waves", StringComparison.OrdinalIgnoreCase)) return ProgressionMode.NumberedWaves;
                if (Enum.TryParse(value, true, out ProgressionMode mode) && Enum.IsDefined(typeof(ProgressionMode), mode))
                    return mode;
                Debug.LogWarning("[Arena] Unknown progression, using Continuous");
                return ProgressionMode.Continuous;
            }
#if UNITY_EDITOR
            return (ProgressionMode)UnityEditor.SessionState.GetInt("Zombtoy.Progression", (int)ProgressionMode.Continuous);
#else
            return ProgressionMode.Continuous;
#endif
        }

        internal EncounterDirector(ArenaRoster roster, PlayerHealth player, Row[] rows, int seed,
            float initial, float minimum, float reduction)
        {
            this.roster = roster;
            this.player = player;
            this.rows = rows;
            this.minimum = minimum;
            this.reduction = reduction;
            nextGroup = interval = initial;
            schedule = new System.Random(seed ^ 0x6624);
            available = new double[rows.Length];
            int cheapest = int.MaxValue;
            for (int i = 0; i < rows.Length; ++i)
            {
                var row = rows[i];
                if (row?.enemyPrefab == null || row.spawnWeight <= 0) continue;
                available[i] = row.startBufferTime;
                cheapest = Math.Min(cheapest, row.threatCost);
            }
            Mode = ArenaRun.Settings?.Mode ?? Selection();
            Policy = Mode switch
            {
                ProgressionMode.Continuous => new Continuous(),
                ProgressionMode.NumberedWaves => new NumberedWaves(cheapest),
                ProgressionMode.Adaptive => new Adaptive(),
                _ => new Hybrid()
            };
            player.OnDamageTaken += TakeDamage;
            Current = Policy.Step(new Observation(0, roster.Population.Clear), 0);
            roster.Population.Target = Current.Target;
            Debug.Log($"[Arena] Progression={Mode} seed={seed} initial threat={roster.Population.Threat}");
        }

        internal void Finish()
        {
            if (player) player.OnDamageTaken -= TakeDamage;
        }

        void TakeDamage(int amount) => damage += amount;

        bool Eligible(int i)
        {
            var row = rows[i];
            return row?.enemyPrefab != null && row.spawnWeight > 0 && available[i] <= roster.Population.Now &&
                row.threatCost <= Policy.Remaining && roster.Population.CanReserve(row.enemyPrefab.GetInstanceID());
        }

        int Select()
        {
            int total = 0;
            for (int i = 0; i < rows.Length; i++)
                if (Eligible(i)) total += rows[i].spawnWeight;
            if (total == 0) return -1;
            int draw = schedule.Next(total);
            for (int i = 0; i < rows.Length; i++)
                if (Eligible(i) && (draw -= rows[i].spawnWeight) < 0) return i;
            throw new InvalidOperationException("Eligibility changed during selection");
        }

        // Called only after the ledger resolves deaths, releases and offspring.
        internal void Step(double delta)
        {
            var pop = roster.Population;
            int hp = Math.Max(1, player.startingHealth);
            var o = new Observation(pop.Now, pop.Clear, (double)player.currentHealth / hp,
                (double)damage / hp, roster.Kills - lastKills);
            damage = 0;
            lastKills = roster.Kills;
            Current = Policy.Step(o, delta);
            pop.Target = Current.Target;
            // Advance only the ordinary reinforcement clock at half speed.
            // Wave accounting, child reservations and player time keep real game time.
            if (EnemyHealth.BossActive && nextGroup > pop.Now - delta) nextGroup += delta * .5;
            if (Current.Limit == 0 || pop.Now < nextGroup) return;

            int index = Select();
            if (index < 0) return;
            var row = rows[index];
            int requested = row.canSpawnInGroups ? schedule.Next(row.groupSizeMin, row.groupSizeMax + 1) : 1;
            int count = Math.Min(requested, Math.Min(Current.Limit, Policy.Remaining / row.threatCost));
            Vector3? center = null;
            int admitted = 0;
            while (admitted < count && pop.CanReserve(row.enemyPrefab.GetInstanceID()))
            {
                if (!roster.AdmitSpatial(row.enemyPrefab, center, out var point)) break;
                center ??= point;
                admitted++;
            }
            int cost = admitted * row.threatCost;
            Policy.Record(cost, admitted == 0);
            if (admitted == 0)
            {
                nextGroup = pop.Now + 1;
                if (Policy is NumberedWaves waves && waves.Blocked)
                    Debug.LogWarning($"[Arena] Wave {waves.Wave} blocked after {waves.Failures} placement failures");
                return;
            }
            AdmittedCost += cost;
            AdmittedCount += admitted;
            available[index] = pop.Now + Mathf.Lerp(row.minSpawnTime, row.maxSpawnTime, (float)schedule.NextDouble());
            interval = Math.Max(minimum, interval * reduction);
            nextGroup = pop.Now + interval;
        }
    }
}

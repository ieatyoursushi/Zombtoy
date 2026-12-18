using System;
using System.Collections.Generic;

namespace Zombtoy.Arena
{
    // One instance per run. IDs are never reused within a run. The owner captures
    // this instance in callbacks so a late event cannot refer to the next run.
    public sealed class PopulationLedger<T>
    {
        public sealed class Entry
        {
            public readonly int Id, Type, Parent, Ordinal;
            public readonly T Payload;
            public readonly double Due, Deadline;
            public bool Reserved { get; internal set; }
            internal Entry(int id, int type, T payload, int parent, int ordinal, double now)
            {
                Id = id;
                Type = type;
                Payload = payload;
                Parent = parent;
                Ordinal = ordinal;
                Due = now + (parent == 0 ? 0 : 1);
                Deadline = Due + 5;
            }
        }

        readonly int limit;
        readonly Dictionary<int, (int cap, int cost)> rules = new Dictionary<int, (int, int)>();
        readonly Dictionary<int, int> counts = new Dictionary<int, int>();
        readonly Dictionary<int, Entry> live = new Dictionary<int, Entry>();
        readonly List<Entry> pending = new List<Entry>();
        readonly SortedDictionary<int, List<(int type, T payload)>> deaths =
            new SortedDictionary<int, List<(int, T)>>();
        int nextId;
        public int Live => live.Count;
        public int Reserved { get; private set; }
        public int Waiting => pending.Count - Reserved;
        public int Committed => Live + Reserved;
        public int Threat { get; private set; }
        public int LiveThreat { get; private set; }
        public int Target { get; set; } = int.MaxValue;
        public int Overflow => Math.Max(0, Threat - Target);
        public int Expired { get; private set; }
        public int Cancelled { get; private set; }
        public int ActivatedChildren { get; private set; }
        public double Now { get; private set; }
        public bool Finished { get; private set; }
        public bool Clear => !Finished && Live == 0 && pending.Count == 0 && deaths.Count == 0;
        public event Action<Entry, string> Rejected;

        public PopulationLedger(int limit)
        {
            if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(limit));
            this.limit = limit;
        }

        public void Define(int type, int cap, int cost)
        {
            if (cap <= 0 || cost <= 0 || cost > int.MaxValue / limit)
                throw new ArgumentOutOfRangeException(nameof(cost));
            rules.Add(type, (cap, cost));
            counts.Add(type, 0);
        }

        public int Count(int type) => counts[type];

        bool Reserve(Entry entry)
        {
            var rule = rules[entry.Type];
            if (Committed >= limit || Count(entry.Type) >= rule.cap) return false;
            Reserved++;
            counts[entry.Type]++;
            Threat += rule.cost;
            entry.Reserved = true;
            return true;
        }

        public bool CanReserve(int type) =>
            !Finished && deaths.Count == 0 && Waiting == 0 &&
            Committed < limit && Count(type) < rules[type].cap &&
            Target >= Threat && rules[type].cost <= Target - Threat;

        public Entry TryReserve(int type, T payload)
        {
            if (!CanReserve(type)) return null;
            var entry = new Entry(++nextId, type, payload, 0, 0, Now);
            if (!Reserve(entry)) return null;
            pending.Add(entry);
            return entry;
        }

        // Commit before publishing the Unity object. Transfers do not debit twice.
        public bool Activate(Entry entry)
        {
            if (Finished || !entry.Reserved || Now < entry.Due || Now >= entry.Deadline ||
                !pending.Remove(entry)) return false;
            entry.Reserved = false;
            Reserved--;
            live.Add(entry.Id, entry);
            LiveThreat += rules[entry.Type].cost;
            if (entry.Parent != 0) ActivatedChildren++;
            return true;
        }

        public bool QueueDeath(int id, List<(int type, T payload)> children = null)
        {
            if (Finished || !live.ContainsKey(id) || deaths.ContainsKey(id)) return false;
            deaths.Add(id, children);
            return true;
        }

        void Release(int type)
        {
            counts[type]--;
            Threat -= rules[type].cost;
        }

        void Reject(Entry entry, string reason)
        {
            pending.Remove(entry);
            if (entry.Reserved)
            {
                entry.Reserved = false;
                Reserved--;
                Release(entry.Type);
            }
            Rejected?.Invoke(entry, reason);
        }

        // Placement is a read-only predicate. Publish the returned entries only
        // after the batch is committed. Deaths raised during publication wait.
        public void Step(double delta, Func<Entry, bool> place, List<Entry> ready)
        {
            ready.Clear();
            if (Finished || delta <= 0) return;
            Now += delta;
            foreach (var pair in deaths)
            {
                Entry parent = live[pair.Key];
                live.Remove(parent.Id);
                LiveThreat -= rules[parent.Type].cost;
                Release(parent.Type);
                if (pair.Value == null) continue;
                int ordinal = 0;
                foreach (var child in pair.Value)
                    pending.Add(new Entry(++nextId, child.type, child.payload, parent.Id, ordinal++, Now));
            }
            deaths.Clear();
            for (int i = pending.Count - 1; i >= 0; --i)
            {
                var entry = pending[i];
                if (Now < entry.Deadline) continue;
                Expired++;
                Reject(entry, entry.Reserved ? "no safe position" : "capacity");
            }
            int attempts = 0;
            for (int i = 0; i < pending.Count; )
            {
                var entry = pending[i];
                if (!entry.Reserved) Reserve(entry);
                if (entry.Reserved && entry.Parent != 0 && Now >= entry.Due &&
                    attempts++ < 8 && place(entry) && Activate(entry))
                    ready.Add(entry);
                else i++;
            }
        }

        public void Finish(string reason)
        {
            if (Finished) return;
            Finished = true;
            foreach (var pair in deaths)
            {
                if (pair.Value == null) continue;
                int ordinal = 0;
                foreach (var child in pair.Value)
                    pending.Add(new Entry(++nextId, child.type, child.payload, pair.Key, ordinal++, Now));
            }
            deaths.Clear();
            while (pending.Count > 0)
            {
                Cancelled++;
                Reject(pending[pending.Count - 1], reason);
            }
            foreach (var e in live.Values) Release(e.Type);
            live.Clear();
            LiveThreat = 0;
        }
    }
}

using System;
using System.Collections.Generic;
using Zombtoy.Arena;
using UnityEditor;
using UnityEngine;
using Ledger = Zombtoy.Arena.PopulationLedger<int>;

public static class PopulationChecks
{
    static int checks;
    static void Check(bool result, string message)
    {
        if (!result) throw new Exception("Arena invariant failed: " + message);
        checks++;
    }

    static Ledger Create(int limit = 100, int childCap = 20)
    {
        var ledger = new Ledger(limit);
        ledger.Define(1, limit, 1);
        ledger.Define(2, limit, 4);
        ledger.Define(3, childCap, 2);
        return ledger;
    }

    static int Add(Ledger ledger, int type)
    {
        var request = ledger.TryReserve(type, 0);
        if (request == null || !ledger.Activate(request)) throw new Exception("Setup admission failed");
        return request.Id;
    }

    [MenuItem("Tools/Zombtoy/Check Arena population")]
    public static void Run()
    {
        checks = 0;
        var ready = new List<Ledger.Entry>();
        var twins = new List<(int, int)> { (3, 0), (3, 1) };
        var batch = new List<(int, int)> { (3, 0), (3, 1), (3, 2), (3, 3) };
        var l = Create();
        for (int i = 0; i < 98; i++) Add(l, 1);
        int first = Add(l, 1);
        int parent = Add(l, 2);
        Check(l.Live == 100 && l.TryReserve(1, 0) == null, "98 + pair, no third");
        Check(l.QueueDeath(parent, twins) && !l.QueueDeath(parent, twins), "duplicate death");
        l.Step(.1, e => true, ready);
        Check(l.Live == 99 && l.Reserved == 1 && l.Waiting == 1 && l.Committed == 100, "full split");
        int threat = l.Threat;
        l.Step(1.01, e => true, ready);
        Check(ready.Count == 1 && l.Threat == threat && l.Live == 100, "reservation transfers once");
        Check(!l.Activate(ready[0]) && !l.QueueDeath(parent), "stale callbacks");
        l.QueueDeath(first);
        l.Step(.1, e => true, ready);
        Check(ready.Count == 1 && l.Live == 100 && l.Waiting == 0, "sibling takes freed slot");

        l = Create();
        parent = Add(l, 2);
        l.Target = 4;
        l.QueueDeath(parent, batch);
        Check(!l.Clear && l.TryReserve(1, 0) == null, "pending death blocks admission");
        l.Step(.1, e => true, ready);
        Check(l.Live == 0 && l.Threat == 8 && l.LiveThreat == 0 && !l.Clear, "last Clown");
        l.Step(0, e => true, ready);
        Check(l.Now == .1 && l.Reserved == 4 && ready.Count == 0, "pause");
        l.Step(.9, e => true, ready);
        Check(ready.Count == 0, "delay");
        l.Step(.2, e => true, ready);
        Check(ready.Count == 4 && l.LiveThreat == 8 && l.Overflow == 4, "four children");
        Check(l.TryReserve(1, 0) == null, "overflow blocks ordinary");
        foreach (var entry in ready) l.QueueDeath(entry.Id);
        l.Step(.1, e => true, ready);
        Check(l.Clear && l.Threat == 0 && l.Committed == 0, "wave clear");
        Add(l, 1);
        l.Target = 0;
        Check(l.Overflow == 1 && l.TryReserve(1, 0) == null, "falling target");

        l = Create(4, 2);
        first = Add(l, 2);
        parent = Add(l, 2);
        l.QueueDeath(parent, twins);
        l.QueueDeath(first, twins);
        l.Step(.1, e => true, ready);
        Check(l.Count(3) == 2 && l.Reserved == 2 && l.Waiting == 2, "type cap");
        l.Step(1.1, e => e.Parent == first, ready);
        Check(ready.Count == 2 && ready[0].Ordinal == 0 && ready[1].Ordinal == 1, "stable death order");
        l.Step(5, e => true, ready);
        Check(l.Expired == 2 && l.Waiting == 0 && l.Live == 2, "capacity timeout");

        l = Create();
        l.QueueDeath(Add(l, 2), twins);
        l.Step(.1, e => false, ready);
        l.Step(2, e => false, ready);
        Check(l.Reserved == 2 && !l.Clear && ready.Count == 0, "unsafe positions retry");
        l.Step(4.1, e => true, ready);
        Check(l.Expired == 2 && l.Clear && l.Threat == 0, "unsafe positions expire");

        l = Create(2);
        l.QueueDeath(Add(l, 2), batch);
        l.Step(.1, e => true, ready);
        l.Finish("exit");
        l.Finish("duplicate");
        l.Step(10, e => true, ready);
        Check(l.Cancelled == 4 && l.Committed == 0 && l.Waiting == 0 && l.Threat == 0 &&
              ready.Count == 0 && l.TryReserve(1, 0) == null, "terminal cancellation");
        l = Create();
        l.QueueDeath(Add(l, 2), twins);
        l.Finish("exit before decision");
        Check(l.Cancelled == 2, "unprocessed death cancelled");
        // Exercise enough transitions to encounter pressure drops, blocked
        // positions, repeated deaths, full queues and partial admissions.
        var rng = new System.Random(623);
        l = Create(24, 9);
        var live = new Dictionary<int, int>();
        int childRequests = 0;
        for (int frame = 0; frame < 10000; frame++)
        {
            l.Target = rng.Next(65);
            for (int i=0; i<rng.Next(5); i++)
            {
                int type = rng.Next(1, 3);
                var entry = l.TryReserve(type, 0);
                if (entry == null) break;
                if (l.Overflow != 0 || !l.Activate(entry)) throw new Exception("ordinary overflow");
                live.Add(entry.Id, type);
            }
            var ids = new List<int>(live.Keys);
            foreach (int id in ids)
            {
                if (rng.Next(10) != 0) continue;
                var split = live[id] == 2 ? twins : null;
                if (split != null) childRequests += split.Count;
                if (!l.QueueDeath(id, split) || l.QueueDeath(id)) throw new Exception("duplicate");
                live.Remove(id);
            }
            l.Step(.1, e => rng.Next(4) != 0, ready);
            foreach (var child in ready) live.Add(child.Id, child.Type);
            int weight = 0;
            foreach (int type in live.Values) weight += type == 1 ? 1 : type == 2 ? 4 : 2;
            if (l.Live != live.Count || l.Committed > 24 || l.Count(3) > 9 ||
                l.Count(1) + l.Count(2) + l.Count(3) != l.Committed ||
                l.Threat != weight + 2*l.Reserved || l.LiveThreat != weight ||
                l.ActivatedChildren + l.Expired + l.Waiting + l.Reserved != childRequests)
                throw new Exception("Accounting mismatch at frame " + frame);
        }
        l.Finish("stress complete");
        Check(l.ActivatedChildren + l.Expired + l.Cancelled == childRequests, "10,000 decisions");
        Debug.Log($"[Arena checks] PASS {checks} assertions");
    }
}

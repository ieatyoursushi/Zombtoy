using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Zombtoy.Arena;
using Ledger = Zombtoy.Arena.PopulationLedger<int>;

public static class ProgressionChecks
{
    [MenuItem("Tools/Zombtoy/Check progression")]
    public static void Run()
    {
        int checks = 0;
        void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Progression: " + message);
            checks++;
        }

        var steady = new Continuous();
        var hybrid = new Hybrid();
        var flat = new Hybrid(0);
        int last = 0;
        bool recovery = false;
        for (int i = 0; i <= 6000; i++)
        {
            var o = new Observation(i * .1, true);
            int b = steady.Step(o, .1).Target;
            var pulse = hybrid.Step(o, .1);
            Check(b >= last && b <= 60 && b == flat.Step(o, .1).Target, "baseline");
            Check(pulse.Target >= 3 && pulse.Target <= 60 && pulse.Limit == 3, "pulse bounds");
            recovery |= pulse.Phase == Phase.Recovery && pulse.Target < b;
            last = b;
        }
        Check(last == 60 && recovery, "saturation and recovery");

        var adaptive = new Adaptive();
        adaptive.Step(new Observation(0, true), 0);
        Check(adaptive.Adjustment == 0, "neutral");
        for (int i = 1; i <= 600; i++)
        {
            double before = adaptive.Adjustment;
            bool strong = i <= 300;
            var o = new Observation(i * .1, false, strong ? 1 : .1, strong ? 0 : .015, strong && i % 10 == 0 ? 1 : 0);
            adaptive.Step(o, .1);
            Check(Math.Abs(adaptive.Adjustment - before) <= .100001 && Math.Abs(adaptive.Adjustment) <= 6,
                "adaptive slew and bound");
            if (i == 300) Check(adaptive.Adjustment > 3, "positive feedback");
        }
        Check(adaptive.Adjustment < -3, "distress");
        double held = adaptive.Adjustment;
        adaptive.Step(new Observation(60, true), 0);
        Check(held == adaptive.Adjustment, "pause");

        var waves = new NumberedWaves(3);
        waves.Record(3, false);
        waves.Record(0, false);
        Check(waves.Step(new Observation(10, true), .1).Phase == Phase.Wave && waves.Remaining == 5,
            "temporary ineligibility");
        waves.Record(3, false);
        Check(waves.Step(new Observation(11, false), .1).Phase == Phase.Clearing && waves.Unspent == 2,
            "unspendable remainder");
        Check(waves.Step(new Observation(12, true), .1).Limit == 0, "intermission");
        Check(waves.Step(new Observation(16.99, true), .1).Target == 0, "full rest");
        Check(waves.Step(new Observation(17, true), .1).Target == 7 && waves.Wave == 2 && waves.Remaining == 12,
            "next allocation");
        for (int i = 0; i < 8; i++) waves.Record(0, true);
        Check(waves.Step(new Observation(30, true), .1).Phase == Phase.Blocked && waves.Remaining == 12,
            "bounded placement failure");

        // A real ledger with one parent and delayed siblings. No refund, no early clear.
        var pop = new Ledger(4);
        pop.Define(1, 1, 4);
        pop.Define(2, 4, 2);
        pop.Define(3, 4, 1);
        waves = new NumberedWaves(1);
        var ready = new List<Ledger.Entry>();
        for (int i = 0; i < 2; i++)
        {
            pop.Target = waves.Step(new Observation(pop.Now, pop.Clear), .1).Target;
            var parent = pop.TryReserve(1, 0);
            Check(pop.Activate(parent), "parent admitted");
            waves.Record(4, false);
            Check(pop.QueueDeath(parent.Id, new List<(int, int)> { (2, 0), (2, 1), (2, 2) }), "death");
            pop.Step(.1, e => true, ready);
            Check(pop.Overflow == 1 && !pop.CanReserve(3) && pop.Reserved == 3, "overflow");
            Check(waves.Step(new Observation(pop.Now, pop.Clear), .1).Phase != Phase.Intermission, "pending children");
            pop.Step(1.01, e => true, ready);
            Check(ready.Count == 3 && pop.LiveThreat == 6 && waves.Remaining == 4 * (1 - i), "children do not spend");
            foreach (var child in ready) pop.QueueDeath(child.Id);
            pop.Step(.1, e => true, ready);
            Check(pop.CanReserve(3) && pop.Clear, "recover capacity");
        }
        Check(waves.Step(new Observation(pop.Now, pop.Clear), .1).Phase == Phase.Intermission, "final clear");
        Debug.Log($"[Progression] PASS {checks} checks");
    }
}

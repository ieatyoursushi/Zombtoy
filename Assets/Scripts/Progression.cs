using System;

namespace Zombtoy.Arena
{
    public enum ProgressionMode { Hybrid = 1, Continuous, NumberedWaves, Adaptive }
    public enum Phase { Pressure, Recovery, Continuous, Wave, Clearing, Intermission, Blocked, Adaptive }

    // Damage is a fraction of max HP lost during the step. Kills are confirmed deaths,
    // independent of the later animation/score event.
    public readonly struct Observation
    {
        public readonly double Time, Health, Damage;
        public readonly int Kills;
        public readonly bool Clear;

        public Observation(double time, bool clear, double health = 1, double damage = 0, int kills = 0)
        {
            Time = time;
            Clear = clear;
            Health = health;
            Damage = damage;
            Kills = kills;
        }
    }

    public readonly struct Pressure
    {
        public readonly int Target, Limit;
        public readonly Phase Phase;

        public Pressure(double target, Phase phase, int limit = 3)
        {
            Target = Math.Clamp((int)Math.Floor(target), 0, 60);
            Phase = phase;
            Limit = limit;
        }
    }

    public interface IProgressionPolicy
    {
        Pressure Step(Observation observation, double delta);
        int Remaining { get; }
        void Record(int cost, bool placementFailed);
    }

    public class Continuous : IProgressionPolicy
    {
        protected static double Baseline(double time) => Math.Min(60, 6 + 9 * time / 60);
        public virtual Pressure Step(Observation o, double delta) => new Pressure(Baseline(o.Time), Phase.Continuous);
        public int Remaining => int.MaxValue;
        public void Record(int cost, bool placementFailed) { }
    }

    public sealed class Hybrid : Continuous
    {
        readonly double amplitude;
        public Hybrid(double amplitude = .30)
        {
            if (!(amplitude >= 0 && amplitude < 1)) throw new ArgumentOutOfRangeException(nameof(amplitude));
            this.amplitude = amplitude;
        }

        public override Pressure Step(Observation o, double delta)
        {
            double modulation = amplitude * Math.Sin(2 * Math.PI * o.Time / 50);
            return new Pressure(Math.Max(3, Baseline(o.Time) * (1 + modulation)),
                modulation < 0 ? Phase.Recovery : Phase.Pressure);
        }
    }

    public sealed class Adaptive : Continuous
    {
        double damageRate, killRate;
        public double Signal { get; private set; } = .5;
        public double Smoothed { get; private set; } = .5;
        public double Adjustment { get; private set; }

        public override Pressure Step(Observation o, double delta)
        {
            if (delta > 0)
            {
                // Integrate rates over active time so feedback survives varying frame lengths.
                double blend = 1 - Math.Exp(-delta / 5);
                damageRate += blend * (o.Damage / delta - damageRate);
                killRate += blend * (o.Kills / delta - killRate);
                if (o.Time >= 3)
                {
                    Signal = Math.Clamp(.5 * o.Health + .5 * Math.Min(1, killRate) -
                        .5 * Math.Min(1, damageRate / .1), 0, 1);
                    Smoothed += blend * (Signal - Smoothed);
                    double error = Smoothed - .5;
                    double desired = 6 * Math.Sign(error) * Math.Max(0, Math.Abs(error) - .05) / .45;
                    Adjustment += Math.Clamp(desired - Adjustment, -delta, delta);
                }
            }
            return new Pressure(Math.Max(3, Baseline(o.Time) + Adjustment), Phase.Adaptive);
        }
    }

    public sealed class NumberedWaves : IProgressionPolicy
    {
        readonly int cheapest;
        double nextWave, retryAt;
        public int Wave { get; private set; } = 1;
        public int Allocation => 8 + 4 * Math.Min(28, Wave - 1);
        public int Target => 5 + Math.Min(55, 2 * (Wave - 1));
        public int Remaining { get; private set; }
        public int Unspent { get; private set; }
        public int Failures { get; private set; }
        public bool Blocked => Failures >= 8;

        public NumberedWaves(int cheapest)
        {
            if (cheapest <= 0) throw new ArgumentOutOfRangeException(nameof(cheapest));
            this.cheapest = cheapest;
            Remaining = Allocation;
        }

        public Pressure Step(Observation o, double delta)
        {
            if (nextWave > 0)
            {
                if (o.Time < nextWave) return new Pressure(0, Phase.Intermission, 0);
                Wave++;
                Remaining = Allocation;
                Unspent = Failures = 0;
                nextWave = 0;
            }
            if (Blocked)
            {
                if (retryAt == 0) retryAt = o.Time + 5;
                if (o.Time < retryAt) return new Pressure(Target, Phase.Blocked, 0);
                Failures = 0;
                retryAt = 0;
            }
            // A temporary cooldown or full roster cannot close the allocation.
            if (Remaining > 0 && cheapest <= Math.Min(Target, Remaining))
                return new Pressure(Target, Phase.Wave);
            if (Remaining > 0)
            {
                Unspent = Remaining;
                Remaining = 0;
            }
            if (!o.Clear) return new Pressure(Target, Phase.Clearing, 0);
            nextWave = o.Time + 5;
            return new Pressure(0, Phase.Intermission, 0);
        }

        // Only costs that actually activated are debited. Children and kills never touch W.
        public void Record(int cost, bool placementFailed)
        {
            if (cost < 0 || cost > Remaining) throw new ArgumentOutOfRangeException(nameof(cost));
            Remaining -= cost;
            if (cost > 0) Failures = 0;
            else if (placementFailed) Failures++;
        }
    }
}

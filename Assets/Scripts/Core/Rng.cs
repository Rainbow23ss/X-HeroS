using System.Collections.Generic;

namespace XHeroS.Core
{
    /// <summary>Small seeded generator (SplitMix64). Its whole state is one number, so it can be saved.</summary>
    public sealed class Rng
    {
        public ulong State;
        public Rng(ulong seed) { State = seed; }

        public ulong NextULong()
        {
            unchecked
            {
                State += 0x9E3779B97F4A7C15UL;
                ulong z = State;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>0 (inclusive) to 1 (exclusive).</summary>
        public double NextDouble() { return (NextULong() >> 11) * (1.0 / 9007199254740992.0); }
        /// <summary>0 (inclusive) to max (exclusive).</summary>
        public int Next(int max) { return max <= 1 ? 0 : (int)(NextULong() % (ulong)max); }
        public double Range(double min, double max) { return min + (max - min) * NextDouble(); }
        public bool Chance(double p) { return p >= 1 || (p > 0 && NextDouble() < p); }
        public T Pick<T>(IReadOnlyList<T> list) { return list[Next(list.Count)]; }

        public int Weighted(IReadOnlyList<double> weights)
        {
            double sum = 0;
            for (int i = 0; i < weights.Count; i++) sum += weights[i];
            double r = NextDouble() * sum;
            for (int i = 0; i < weights.Count; i++) { r -= weights[i]; if (r < 0) return i; }
            return weights.Count - 1;
        }
    }
}

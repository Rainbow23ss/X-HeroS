using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace XHeroS.Tests
{
    /// <summary>Collects the checks of one suite.</summary>
    public sealed class T
    {
        readonly List<string> failures = new List<string>();
        readonly StringBuilder notes = new StringBuilder();
        int checks;
        public void Ok(bool condition, string what) { Interlocked.Increment(ref checks); if (!condition) lock (failures) failures.Add(what); }
        public void Eq<V>(V actual, V expected, string what) { Ok(EqualityComparer<V>.Default.Equals(actual, expected), $"{what}: expected {expected}, got {actual}"); }
        public void Note(string line) { lock (notes) notes.AppendLine(line); }
        public int Checks { get { return checks; } }
        public IReadOnlyList<string> Failures { get { return failures; } }
        public string Notes { get { return notes.ToString(); } }
    }

    static class Program
    {
        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            var suites = new List<(string Name, bool OnDemand, Action<T> Run)>();
            CoreTests.Register((n, a) => suites.Add((n, false, a)));
            AutoTests.Register((n, demand, a) => suites.Add((n, demand, a)));
            BalanceTests.Register((n, demand, a) => suites.Add((n, demand, a)));
            SkinTests.Register((n, demand, a) => suites.Add((n, demand, a)));
            if (args.Contains("list")) { foreach (var s in suites) Console.WriteLine(s.Name + (s.OnDemand ? " (only by name)" : "")); return 0; }
            var picked = suites.Where(s => args.Length == 0 ? !s.OnDemand : args.Any(a => s.Name.StartsWith(a))).ToList();
            var clock = Stopwatch.StartNew();
            var results = new (T T, double Seconds)[picked.Count];
            // Every suite gets its own thread; the heavy ones split their work further with Parallel.
            var tasks = picked.Select((s, i) => Task.Factory.StartNew(() =>
            {
                var t = new T(); var w = Stopwatch.StartNew();
                try { s.Run(t); } catch (Exception e) { t.Ok(false, "exception: " + e); }
                results[i] = (t, w.Elapsed.TotalSeconds);
            }, TaskCreationOptions.LongRunning)).ToArray();
            Task.WaitAll(tasks);
            int bad = 0, checks = 0;
            for (int i = 0; i < picked.Count; i++)
            {
                var (t, sec) = results[i]; checks += t.Checks;
                Console.WriteLine($"{(t.Failures.Count == 0 ? "ok  " : "FAIL")} {picked[i].Name,-14} {t.Checks,7} checks {sec,6:0.0} s");
                foreach (var f in t.Failures.Take(12)) Console.WriteLine("       - " + f);
                if (t.Failures.Count > 12) Console.WriteLine($"       ... and {t.Failures.Count - 12} more");
                if (t.Failures.Count > 0) bad++;
            }
            for (int i = 0; i < picked.Count; i++) if (results[i].T.Notes.Length > 0) Console.WriteLine("\n== " + picked[i].Name + "\n" + results[i].T.Notes);
            Console.WriteLine($"\n{picked.Count - bad}/{picked.Count} suites passed, {checks} checks, {clock.Elapsed.TotalSeconds:0.0} s");
            return bad == 0 ? 0 : 1;
        }
    }
}

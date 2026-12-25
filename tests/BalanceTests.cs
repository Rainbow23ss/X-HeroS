using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using XHeroS.Core;

namespace XHeroS.Tests
{
    static class BalanceTests
    {
        public static void Register(Action<string, bool, Action<T>> add)
        {
            add("balance", false, t => Run(t, 12, Difficulty.Normal, true));
            add("long", true, t => Run(t, 6, Difficulty.Mythic, false));
            add("roster", false, Roster); add("lairs", false, Side);
        }

        sealed class Row { public int Tries, First, Runs, Level, Turns, Fights; public double Left; }

        // Plays the campaign from a new game and checks that no stage is a wall and none is a walk.
        static void Run(T t, int players, Difficulty last, bool strict)
        {
            int count = ((int)last + 1) * 50; var rows = Enumerable.Range(0, count).Select(_ => new Row()).ToArray(); var gate = new object(); var notes = new string[players];
            Parallel.For(0, players, p =>
            {
                var s = GameSession.NewGame((ulong)(100 + p)); var me = new Player((ulong)(p * 7 + 1));
                for (int n = 0; n < count; n++)
                {
                    var id = new StageId(n % 50 / 5, n % 5, (Difficulty)(n / 50)); int tries = 0;
                    while (true)
                    {
                        me.Prepare(s, id); var st = s.StartStage(id); if (!st.Ok) { t.Ok(false, id.Label + ": " + st.Reason); return; }
                        tries++; me.Play(st.Battle); var left = st.Battle.Alive / 4.0; var r = s.FinishBattle();
                        if (r.Victory)
                        {
                            lock (gate) { var x = rows[n]; x.Runs++; x.Tries += tries; if (tries == 1) x.First++; x.Level += (int)s.State.TeamOf(Mode.Campaign).Average(c => c.Level); x.Turns += r.Stats.AllyTurns; x.Left += left; x.Fights += me.Fights; }
                            break;
                        }
                        if (tries > 25) { t.Ok(false, $"player {p}: {id.Difficulty} {id.Label} not won in 25 tries"); return; }
                        if (tries % 2 == 0) me.Grind(s, id);
                    }
                }
                notes[p] = $"player {p}: {me.Fights} battles, {me.Summons} summons, account lv {s.State.Level}, team {string.Join(" ", s.State.TeamOf(Mode.Campaign).Select(c => c.Def.Name + c.Rank + "*" + c.Level))}, gold {s.State.Gold}, essence {s.State.Shards}, books {s.State.Books}, medals {s.State.Medals}, items {s.State.Items.Count}";
            });
            t.Note("stage  advised lv | team lv | tries | first try % | turns | standing | battles so far");
            for (int n = 0; n < count; n++)
            {
                var x = rows[n]; if (x.Runs == 0) continue; var id = new StageId(n % 50 / 5, n % 5, (Difficulty)(n / 50)); double tries = (double)x.Tries / x.Runs;
                if (n % 5 >= 3 || n < 5) t.Note($"{(int)id.Difficulty} {id.Label,-5} {Dungeons.RecommendedLevel(id),4} | {x.Level / x.Runs,4} | {tries,5:0.0} | {100 * x.First / x.Runs,4} | {x.Turns / x.Runs,4} | {x.Left / x.Runs,5:0.00} | {x.Fights / x.Runs,5}");
                if (strict) { t.Ok(tries <= (id.IsBoss ? 5 : 3.5), $"{id.Label} too hard: {tries:0.0} tries"); t.Ok(x.Turns / x.Runs <= 90, $"{id.Label} too long: {x.Turns / x.Runs} turns"); }
            }
            foreach (var n in notes) if (n != null) t.Note(n);
            if (strict) { double bosses = Enumerable.Range(2, 8).Average(d => (double)rows[d * 5 + 4].First / Math.Max(1, rows[d * 5 + 4].Runs)); t.Ok(bosses < 0.93, $"bosses too easy: {bosses * 100:0}% on the first try"); t.Ok(bosses > 0.3, $"bosses too hard: {bosses * 100:0}% on the first try"); }
        }

        // Lairs, tower and arena after the normal campaign: open for a while, but not all at once.
        static void Side(T t)
        {
            Parallel.For(0, 6, p =>
            {
                var s = GameSession.NewGame((ulong)(400 + p)); var me = new Player((ulong)(p * 13 + 3));
                for (int n = 0, tries = 0; n < 50 && tries < 400; tries++) { var id = new StageId(n / 5, n % 5); me.Prepare(s, id); s.StartStage(id); me.Play(s.Battle); if (s.FinishBattle().Victory) n++; else if (tries % 2 == 0) me.Grind(s, id); }
                t.Ok(s.State.IsCleared(new StageId(9, 4)), "campaign not finished"); double lv = s.State.TeamOf(Mode.Campaign).Average(c => c.Level); string side = "";
                for (int l = 0; l < 6; l++)
                {
                    int at = 0; for (int lost = 0, n = 0; lost < 2 && n < 30; n++) { var id = l < 5 ? StageId.Lair(l, s.State.LairBest[l]) : StageId.Tower(s.State.TowerBest + 1); if (!id.Valid) break; me.Prepare(s, id); s.StartStage(id); me.Play(s.Battle); if (!s.FinishBattle().Victory) lost++; at = l < 5 ? s.State.LairBest[l] : s.State.TowerBest; }
                    side += " " + at; if (l < 5) t.Ok(at >= 2 && at <= 8, $"lair {l}: {at} levels"); else t.Ok(at >= 8, $"tower {at}");
                }
                int won = 0; for (int f = 0; f < 40; f++) { int slot = f % 3; if (s.State.ArenaBeaten[slot]) slot = Array.IndexOf(s.State.ArenaBeaten, false); me.Prepare(s, new StageId(0, 0)); s.UseTeam(Mode.Arena, s.State.Use[0]); s.StartStage(StageId.Arena(slot)); me.Play(s.Battle); if (s.FinishBattle().Victory) won++; if (f % 6 == 5) s.RefreshArena(); }
                t.Note($"lv {lv:0}: lairs and tower{side} | arena {won}/40, {s.State.ArenaPoints} points, lv at the end {s.State.TeamOf(Mode.Arena).Average(c => c.Level):0}"); t.Ok(won >= 16, $"arena {won}/40");
            });
        }

        // Every champion at the same level and stars in random teams: nobody may be useless or decide every fight alone.
        static void Roster(T t)
        {
            var all = Fighters.Champions; var win = new int[all.Count]; var n = new int[all.Count]; var gate = new object();
            Parallel.For(0, 9000, f =>
            {
                var r = new Rng((ulong)f * 31 + 5); r.NextULong(); var ids = Enumerable.Range(0, all.Count).OrderBy(_ => r.NextULong()).Take(8).ToList();
                List<Combatant> Team(IEnumerable<int> x) { var l = x.Select(i => new Combatant { Def = all[i], Element = all[i].Element, Level = 50, Rank = 5, Stats = Gear(Stats.Base(all[i], 50, 5)) }).ToList(); Encounters.Lead(l); return l; }
                var b = new BattleSim(new BattleSetup { Seed = r.NextULong(), Team = Team(ids.Take(4)), Waves = new List<List<Combatant>> { Team(ids.Skip(4)) } }); bool won = b.RunAuto() == BattlePhase.Victory;
                lock (gate) for (int i = 0; i < 8; i++) { n[ids[i]]++; if (won == (i < 4)) win[ids[i]]++; }
            });
            var order = Enumerable.Range(0, all.Count).OrderByDescending(i => (double)win[i] / n[i]).ToList();
            foreach (var i in order)
            {
                double w = 100.0 * win[i] / n[i]; var d = all[i]; t.Note($"{w,5:0.0}%  {d.Rarity,-10} {d.Role,-8} {d.Element,-9} {d.Name}  power {Stats.Base(d, 60, 6).Power}");
                t.Ok(w > 24 + 3 * (int)d.Rarity && w < 62 + 3.5 * (int)d.Rarity, $"{d.Name} unbalanced: {w:0}%");
            }
            double Mean(Rarity r) { return order.Where(i => all[i].Rarity == r).Average(i => (double)win[i] / n[i]); }
            t.Ok(Mean(Rarity.Legendary) > Mean(Rarity.Rare) && Mean(Rarity.Rare) > Mean(Rarity.Common), "wrong order of rarities");
        }
        static Stats Gear(Stats s) { s.Hp *= 1.7; s.Atk *= 1.7; s.Def *= 1.5; s.Crit += 0.2; s.CritDmg += 0.2; s.Acc += 50; s.Res += 30; return s; }
    }
}

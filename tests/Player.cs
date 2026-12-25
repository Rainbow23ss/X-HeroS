using System;
using System.Collections.Generic;
using System.Linq;
using XHeroS.Core;

namespace XHeroS.Tests
{
    /// <summary>An ordinary player: mostly plays on automatic, sometimes picks something else, spends what he earns without counting too hard.</summary>
    public sealed class Player
    {
        public readonly Rng Rng; public double Slip = 0.12; public int Fights, Summons, Repeats;
        public Player(ulong seed) { Rng = new Rng(seed); }

        /// <summary>Plays to the end. The watcher sees every event list.</summary>
        public void Play(BattleSim b, Action<IReadOnlyList<BattleEvent>> watch = null)
        {
            Fights++; var first = b.Start(); watch?.Invoke(first); int guard = 0;
            while (!b.Over)
            {
                if (++guard > 5000) throw new Exception("the battle never ends");
                b.Suggest(out int s, out int t);
                if (Rng.Chance(Slip)) { var me = b.Snapshot().Get(b.Acting); var can = Enumerable.Range(0, me.Skills.Count).Where(i => me.Skills[i].Usable).ToList(); s = Rng.Pick(can); var to = b.Targets(s); t = to.Count > 0 ? Rng.Pick(to) : -1; }
                var r = b.Use(s, t); if (!r.Ok) throw new Exception(r.Reason); watch?.Invoke(r.Events);
            }
        }

        public void Prepare(GameSession s, StageId stage)
        {
            var g = s.State;
            while (s.MainQuest != null && s.ClaimMain().Ok) { }
            for (int i = 0; i < g.Bounties.Count; i++) s.ClaimBounty(i);
            foreach (var a in s.Achievements) if (a.State == QuestState.Ready) s.ClaimAchievement(a.Id);
            for (int d = 0; d < 3; d++) for (int i = 0; i < 10; i++) for (int t = 0; t < 3; t++) s.ClaimStarChest(i, (Difficulty)d, t);
            while (s.BuyWare(Ware.Ancient).Ok) { }
            for (int k = 0; k < Balance.StoneKinds; k++) while (g.Stones[k] > 0) { var r = s.Summon((StoneId)k); if (!r.Ok) break; Summons++; }

            // His favourites: the strongest potential, one supporter among them; the element counts a little.
            var foes = Encounters.Build(stage).SelectMany(w => w).Select(e => e.Element).ToList();
            double Hope(Champion c) { return GameState.StatsWith(new Champion { Id = c.Id, Rank = 6, Level = 60, Ascend = c.Ascend, Ups = c.Ups }, new List<Item>()).Power * (0.7 + 0.05 * c.Rank) * (1 + 0.012 * c.Level); }
            var one = g.Champions.GroupBy(c => c.Id).Select(x => x.OrderByDescending(c => c.Rank).ThenByDescending(c => c.Level).First()).OrderByDescending(Hope).ToList();
            var team = one.Take(4).ToList(); if (!team.Any(c => c.Def.Role == Role.Support)) { var h = one.FirstOrDefault(c => c.Def.Role == Role.Support); if (h != null && team.Count == 4) team[3] = h; }
            Set(s, stage.Mode, team);
            foreach (var c in team)
            {
                if (c.AtCap && c.Rank < 6) { var f = s.Spare(c, Balance.FoodRank(c.Rank)); int n = Balance.RankUpFood(c.Rank); if (f.Count >= n) s.RankUp(c.Uid, f.Take(n).Select(x => x.Uid).ToList()); }
                while (c.Ascend < c.Rank && s.Ascend(c.Uid).Ok) { } while (s.UseBook(c.Uid).Ok) { }
            }
            // Common leftovers feed whoever is behind, but a few stay for the next rank.
            var low = team.Where(c => !c.AtCap).OrderBy(c => c.Level).FirstOrDefault();
            if (low != null) { var f = s.Spare(low).Where(x => x.Rank == 1 || x.Id == low.Id).ToList(); if (f.Count > 6) s.Feed(low.Uid, f.Take(f.Count - 6).Select(x => x.Uid).ToList()); }
            foreach (var c in team) s.EquipBest(c.Uid);
            if (g.Items.Count > 150) s.SellAll(Rarity.Rare); if (g.Items.Count > 200) s.SellAll(Rarity.Legendary);
        }
        static void Set(GameSession s, Mode m, List<Champion> team) { var t = s.State.Teams[s.State.Use[(int)m]]; Array.Clear(t, 0, 4); for (int i = 0; i < team.Count; i++) t[i] = team[i].Uid; }

        /// <summary>After a loss he goes back to the last mastered stage for a while.</summary>
        public void Grind(GameSession s, StageId stuck)
        {
            for (int d = (int)stuck.Difficulty; d >= 0; d--) for (int i = 49; i >= 0; i--) if (s.State.Stars[d][i] == 3) { s.Repeat(new StageId(i / 5, i % 5, (Difficulty)d), 5); Fights += 5; Repeats++; return; }
        }
    }
}

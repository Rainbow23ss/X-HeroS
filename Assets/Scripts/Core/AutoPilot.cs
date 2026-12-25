using System;
using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    public sealed class RaiseStep { /// <summary>True: these pay for the next star. False: they give experience.</summary>
        public bool Rank; public List<Champion> Food; }
    public sealed class RaisePlan
    {
        public Champion Champion; public int LevelAfter, RankAfter, UpsAfter, Gold; public List<RaiseStep> Steps = new List<RaiseStep>();
        public List<Champion> Food { get { var l = new List<Champion>(); foreach (var s in Steps) l.AddRange(s.Food); return l; } }
    }

    public sealed class AutoAllResult : Result { /// <summary>Open modes, and how many of them got another team.</summary>
        public int Modes, Changed; }

    /// <summary>The "do it for me" buttons: best team for a stage, best gear for a champion, best food.</summary>
    public sealed partial class GameSession
    {
        /// <summary>What gear is worth to a champion of this role.</summary>
        public static double Fit(Stats s, Role role)
        {
            double hit = s.Atk * (1 + Math.Min(1, s.Crit) * s.CritDmg) * (1 + s.Pierce * 0.5 + s.Stun * 0.6 + s.Leech * 0.5), wall = s.Hp / 12 * (1 + s.Def / 1600) * (1 + s.Regen * 1.5 + s.OpenShield * 0.4 + s.Counter * 0.3), pace = 0.35 + s.Spd / 155;
            switch (role)
            {
                case Role.Attack: return (hit * 1.5 + wall * 0.45 + s.Acc * 1.5) * pace;
                case Role.Defense: return (hit * 0.25 + s.Def * 1.1 + wall * 1.2 + (s.Acc + s.Res) * 1.5) * pace;
                case Role.Health: return (hit * 0.9 + wall * 1.0 + s.Acc) * pace;
                default: return (hit * 0.35 + wall * 1.15 + (s.Acc + s.Res) * 1.5) * Math.Pow(pace, 1.7);
            }
        }

        /// <summary>Dresses a champion with the best free pieces, complete sets included. Nobody else is undressed.</summary>
        public Result EquipBest(int uid)
        {
            if (Busy(out var no)) return no;
            var c = State.FindChampion(uid); if (c == null) return Result.No(T("There is no such champion.|Böyle bir şampiyon yok."));
            var free = new List<Item>(); foreach (var it in State.Items) { var o = State.OwnerOf(it); if (o == null || o == c) free.Add(it); }
            int n = Dress(c, free); if (n == 0) return Result.No(T("There is nothing better in the bag.|Çantada daha iyisi yok."));
            Wore(n); return Result.Yes();
        }
        /// <summary>How many of the strongest champions get dressed at once: three teams.</summary>
        public const int DressCount = 12;
        /// <summary>The strongest champion chooses first from everything there is, then the next one from what is left. Weaker ones hand their gear over.</summary>
        public DressResult DressStrongest()
        {
            var r = new DressResult(); if (Busy(out var no)) { r.Reason = no.Reason; return r; }
            var line = Strongest(); var free = new List<Item>(State.Items);
            for (int i = 0; i < line.Count && i < DressCount && free.Count > 0; i++) { int n = Dress(line[i], free); if (n > 0) { r.Champions++; r.Pieces += n; } free.RemoveAll(x => line[i].Gear[(int)x.Slot] == x.Uid); }
            r.Ok = r.Pieces > 0; if (r.Ok) Wore(r.Pieces); else r.Reason = T("The strongest champions already wear the best gear.|En güçlü şampiyonlar zaten en iyi ekipmanı taşıyor."); return r;
        }
        /// <summary>All champions, strongest first, judged without their gear; of equal ones the better trained.</summary>
        public List<Champion> Strongest()
        {
            var bare = new Dictionary<Champion, int>(); foreach (var c in State.Champions) bare[c] = GameState.StatsWith(c, new List<Item>()).Power;
            var l = new List<Champion>(State.Champions); l.Sort((a, b) => bare[a] != bare[b] ? bare[b].CompareTo(bare[a]) : a.Uid.CompareTo(b.Uid)); return l;
        }

        /// <summary>Puts the best set of these items on a champion and takes them off whoever wore them. Returns the number of new pieces, 0 when nothing got better.</summary>
        int Dress(Champion c, List<Item> free)
        {
            var role = c.Def.Role; var pools = new List<Item>[6]; var now = new Item[6];
            for (int i = 0; i < 6; i++) { pools[i] = new List<Item>(); now[i] = State.Find(c.Gear[i]); }
            foreach (var it in free) pools[(int)it.Slot].Add(it);
            double Value(Item[] set) { var l = new List<Item>(); foreach (var x in set) if (x != null) l.Add(x); return Fit(GameState.StatsWith(c, l), role); }
            // Only the few best of every slot (and of every set in it) are worth trying together.
            for (int i = 0; i < 6; i++)
            {
                var alone = new Dictionary<Item, double>(); foreach (var it in pools[i]) alone[it] = Fit(GameState.StatsWith(c, new List<Item> { it }), role);
                pools[i].Sort((a, b) => alone[b].CompareTo(alone[a])); var keep = new List<Item>(); var sets = new HashSet<SetId>();
                foreach (var it in pools[i]) if (keep.Count < 4 || sets.Add(it.Set)) { keep.Add(it); sets.Add(it.Set); }
                pools[i] = keep;
            }
            Item[] best = null; double top = 0;
            // One start per set, then improve slot by slot until nothing helps any more.
            for (int s = -1; s < Sets.List.Count; s++)
            {
                var set = new Item[6]; for (int i = 0; i < 6; i++) set[i] = (s >= 0 ? pools[i].Find(x => (int)x.Set == s) : null) ?? (pools[i].Count > 0 ? pools[i][0] : null);
                double v = Value(set);
                for (bool better = true; better;)
                {
                    better = false;
                    for (int i = 0; i < 6; i++) foreach (var it in pools[i]) { if (it == set[i]) continue; var old = set[i]; set[i] = it; double w = Value(set); if (w > v + 1e-6) { v = w; better = true; } else set[i] = old; }
                }
                if (best == null || v > top) { best = set; top = v; }
            }
            if (top <= Value(now) + 1e-6) return 0;
            int moved = 0;
            for (int i = 0; i < 6; i++)
            {
                if (best[i] == null || best[i] == now[i]) { if (best[i] == null) c.Gear[i] = 0; continue; }
                var owner = State.OwnerOf(best[i]); if (owner != null) owner.Gear[i] = 0; c.Gear[i] = best[i].Uid; moved++;
            }
            return moved;
        }

        /// <summary>What a mode wants next: the newest open campaign stage, the next floor, the next stage of every open lair, every rival still standing. Empty while the mode is closed.</summary>
        public List<StageId> Ahead(Mode mode)
        {
            var l = new List<StageId>(); void Open(StageId id) { if (Unlocks.StageOpen(State, id)) l.Add(id); }
            if (mode == Mode.Campaign) { for (int d = 2; d >= 0 && l.Count == 0; d--) for (int i = Dungeons.StageCount - 1; i >= 0 && l.Count == 0; i--) Open(new StageId(i / 5, i % 5, (Difficulty)d)); }
            else if (mode == Mode.Tower) Open(StageId.Tower(State.TowerBest + 1));
            else if (mode == Mode.Lair) for (int i = 0; i < Lairs.Count; i++) Open(StageId.Lair(i, Math.Min(State.LairBest[i], Lairs.Levels - 1)));
            else for (int i = 0; i < Arena.Opponents; i++) if (!State.ArenaBeaten[i]) Open(StageId.Arena(i));
            return l;
        }

        /// <summary>Builds the automatic team for exactly this stage (in the arena: for all rivals) and lets its mode fight with it. Saved teams stay as they are.</summary>
        public Result AutoTeam(StageId id) { return !id.Valid ? Result.No(T("There is no such stage.|Böyle bir aşama yok.")) : Settle(id.Mode, Against(id)); }
        /// <summary>The same for whatever comes next in this mode.</summary>
        public Result AutoTeam(Mode mode) { var at = Ahead(mode); return at.Count == 0 ? Result.No(T("This mode is still closed.|Bu mod henüz kapalı.")) : Settle(mode, at); }
        /// <summary>One click for everything: the best team for every open mode.</summary>
        public AutoAllResult AutoAll()
        {
            var r = new AutoAllResult(); if (Busy(out var no)) { r.Reason = no.Reason; return r; }
            for (int m = 0; m < 4; m++) { if (Ahead((Mode)m).Count == 0) continue; r.Modes++; if (AutoTeam((Mode)m).Ok) r.Changed++; }
            r.Ok = r.Changed > 0; if (!r.Ok) r.Reason = T("Every mode already has its best team.|Bütün modların en iyi takımı zaten hazır."); return r;
        }
        /// <summary>Fills one of the teams with the best four for a mode; with a stage, for that stage.</summary>
        public Result FillTeam(int team, Mode mode, StageId? stage = null)
        {
            if (Busy(out var no)) return no;
            if (team < 0 || team >= State.Teams.Length) return Result.No(T("There is no such team.|Böyle bir takım yok."));
            var at = stage.HasValue && stage.Value.Valid && stage.Value.Mode == mode ? Against(stage.Value) : Ahead(mode); if (at.Count == 0) return Result.No(T("This mode is still closed.|Bu mod henüz kapalı."));
            return Write(team, BestTeam(at)) ? Result.Yes() : Result.No(T("This team is already the best one for this mode.|Bu takım zaten bu mod için en iyisi."));
        }
        List<StageId> Against(StageId id) { var l = id.Mode == Mode.Arena ? Ahead(Mode.Arena) : new List<StageId>(); if (l.Count == 0) l.Add(id); return l; }
        Result Settle(Mode mode, List<StageId> at)
        {
            if (Busy(out var no)) return no;
            int auto = GameState.AutoTeamOf(mode); bool news = Write(auto, BestTeam(at)) | State.Use[(int)mode] != auto; State.Use[(int)mode] = auto;
            return news ? Result.Yes() : Result.No(T("The best team is already set here.|Burada en iyi takım zaten hazır."));
        }
        bool Write(int team, List<Champion> four)
        {
            var t = State.Teams[team]; bool news = false; for (int i = 0; i < 4; i++) { int u = i < four.Count ? four[i].Uid : 0; news |= t[i] != u; t[i] = u; }
            return news;
        }

        /// <summary>Level and power are only the start: the four must also suit the enemies, each other and what the mode asks for. The most promising teams by that measure then really fight, and the best one wins.</summary>
        internal List<Champion> BestTeam(IReadOnlyList<StageId> at)
        {
            var mode = at[0].Mode; var worth = new Dictionary<Champion, double>(); double heavy = 0;
            // In a lair everything hangs on the boss, so its element counts most.
            var foes = new List<KeyValuePair<Element, double>>(); foreach (var id in at) foreach (var w in Foes(id)) foreach (var f in w) { double k = mode == Mode.Lair && f.Def.Boss ? 4 : 1; foes.Add(new KeyValuePair<Element, double>(f.Element, k)); heavy += k; }
            foreach (var c in State.Champions)
            {
                double m = 0; foreach (var f in foes) m += f.Value * (Elements.Multiplier(c.Def.Element, f.Key) - (Elements.Multiplier(f.Key, c.Def.Element) - 1) * 0.6);
                worth[c] = State.PowerOf(c) * (0.5 + 0.5 * m / heavy) * Leaning(mode, c.Def.Role);
            }
            // One of a kind: the strongest eight, then whoever comes close and brings a role or an element that could complete a team.
            var all = new List<Champion>(State.Champions); all.Sort((a, b) => worth[b] != worth[a] ? worth[b].CompareTo(worth[a]) : a.Uid.CompareTo(b.Uid));
            var pick = new List<Champion>(); foreach (var c in all) if (pick.Count < 8 && !pick.Exists(x => x.Id == c.Id)) pick.Add(c);
            foreach (var c in all) if (pick.Count < 14 && worth[c] > worth[all[0]] * 0.5 && !pick.Exists(x => x.Id == c.Id) && (pick.FindAll(x => x.Def.Role == c.Def.Role).Count < 2 || pick.FindAll(x => x.Def.Element == c.Def.Element).Count < 2)) pick.Add(c);
            if (!pick.Exists(x => x.Def.Role == Role.Support)) { var s = all.Find(x => x.Def.Role == Role.Support); if (s != null) pick.Add(s); }
            if (pick.Count <= 4) return Led(pick);
            var teams = new List<KeyValuePair<double, List<Champion>>>(); int n = pick.Count;
            for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) for (int c = b + 1; c < n; c++) for (int d = c + 1; d < n; d++)
                        {
                            var team = new List<Champion> { pick[a], pick[b], pick[c], pick[d] }; double v = 0; foreach (var x in team) v += worth[x];
                            teams.Add(new KeyValuePair<double, List<Champion>>(v * Synergy.Of(team).Total, team));
                        }
            var first = teams[0].Value; teams.Sort((x, y) => y.Key.CompareTo(x.Key)); if (teams.Count > 24) teams.RemoveRange(24, teams.Count - 24); if (!teams.Exists(x => x.Value == first)) teams.Add(new KeyValuePair<double, List<Champion>>(0, first));
            List<Champion> best = null; double top = double.MinValue; int tries = at.Count == 1 ? 3 : at.Count == 2 ? 2 : 1;
            foreach (var x in teams)
            {
                var team = Led(x.Value); double v = 0; foreach (var id in at) for (int k = 0; k < tries; k++) v += Try(id, team, (ulong)(11 + k)) / (tries * at.Count);
                v += (Synergy.Of(team).Total - 1) * 0.25; // of teams that fight equally well, the one that fits together
                if (v > top) { top = v; best = team; }
            }
            return best;
        }
        // Which roles get a head start into the trial fights: hitters where speed counts, healers and walls where the fight is long.
        static double Leaning(Mode mode, Role role)
        {
            if (mode == Mode.Arena) return role == Role.Attack ? 1.1 : 1;
            if (mode == Mode.Tower) return role == Role.Support || role == Role.Health ? 1.08 : 1;
            if (mode == Mode.Lair) return role == Role.Attack ? 1 : 1.08;
            return 1;
        }
        double Try(StageId id, List<Champion> team, ulong seed)
        {
            var sim = new BattleSim(Setup(id, team, seed)); bool won = sim.RunAuto() == BattlePhase.Victory; if (!won) return sim.Progress;
            double left = 0; foreach (var u in sim.Snapshot().Units) if (u.Ally) left += (double)u.Hp / u.MaxHp / team.Count;
            return 2 + Prize(id, left, sim.Stats.Fallen, sim.Stats.AllyTurns);
        }
        /// <summary>What a win is worth beyond the win, at most 1: stars in the campaign, health in the tower, everybody standing in a lair, a quick end in the arena.</summary>
        internal static double Prize(StageId id, double left, int fallen, int turns)
        {
            switch (id.Mode)
            {
                case Mode.Campaign: return (fallen == 0 ? 0.4 : 0) + (turns <= Dungeons.ParTurns(id) ? 0.4 : 0) + left * 0.2;
                case Mode.Tower: return left;
                case Mode.Lair: return Math.Max(0, 1 - fallen / 4.0) * 0.6 + left * 0.4;
                default: return Math.Max(0, 1 - turns / 60.0) * 0.8 + left * 0.2;
            }
        }
        // The one whose aura helps this team most goes first.
        List<Champion> Led(List<Champion> team)
        {
            int lead = 0; double top = -1;
            for (int i = 0; i < team.Count; i++)
            {
                var l = new List<Champion>(team); var x = l[i]; l.RemoveAt(i); l.Insert(0, x); double v = 0; foreach (var c in Line(l, 0)) v += c.Stats.Power;
                if (v > top + 1e-6) { top = v; lead = i; }
            }
            var r = new List<Champion>(team); var first = r[lead]; r.RemoveAt(lead); r.Insert(0, first); return r;
        }

        // ------------------------------------------------------------------ raising

        /// <summary>What the raise button would do: own copies first, then weak champions of the same element until the level cap; at the cap the rank goes up when gold and sacrifices suffice, and it starts again.</summary>
        public RaisePlan PlanRaise(int uid)
        {
            var c = State.FindChampion(uid); if (c == null) return null;
            var plan = new RaisePlan { Champion = c, LevelAfter = c.Level, RankAfter = c.Rank, UpsAfter = c.Ups }; long xp = c.Xp;
            // Copies are welcome unless they are better than the champion itself; strangers only when they are weak, common enough and untrained.
            var pool = Spare(c).FindAll(x => x.Id == c.Id ? x.Rank <= c.Rank && x.Level <= c.Level && x.Ascend == 0 : x.Def.Rarity <= Rarity.Rare && x.Level <= 10 && x.Ups == 0 && x.Ascend == 0);
            while (true)
            {
                var eat = new List<Champion>();
                while (plan.LevelAfter < Balance.LevelCap(plan.RankAfter) || (plan.RankAfter == Balance.MaxRank && plan.UpsAfter < Balance.MaxSkillUps))
                {
                    bool capped = plan.LevelAfter >= Balance.LevelCap(plan.RankAfter); var f = pool.Find(x => x.Id == c.Id) ?? (capped ? null : pool.Find(x => x.Def.Element == c.Def.Element)); if (f == null) break;
                    pool.Remove(f); eat.Add(f); if (f.Id == c.Id && plan.UpsAfter < Balance.MaxSkillUps) plan.UpsAfter++;
                    if (!capped) { xp += FeedXp(c, f); while (plan.LevelAfter < Balance.LevelCap(plan.RankAfter) && xp >= Balance.XpToNext(plan.LevelAfter)) xp -= Balance.XpToNext(plan.LevelAfter++); }
                }
                if (eat.Count > 0) plan.Steps.Add(new RaiseStep { Food = eat });
                if (plan.LevelAfter < Balance.LevelCap(plan.RankAfter) || plan.RankAfter >= Balance.MaxRank || State.Gold < plan.Gold + Balance.RankUpGold(plan.RankAfter)) return plan;
                // For the next star any element will do, so strangers go before kin.
                var fit = pool.FindAll(x => x.Rank >= Balance.FoodRank(plan.RankAfter) && x.Id != c.Id); fit.Sort((a, b) => a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank) : (a.Def.Element == c.Def.Element) != (b.Def.Element == c.Def.Element) ? (a.Def.Element == c.Def.Element ? 1 : -1) : a.FoodXp != b.FoodXp ? a.FoodXp.CompareTo(b.FoodXp) : a.Uid.CompareTo(b.Uid));
                int need = Balance.RankUpFood(plan.RankAfter); if (fit.Count < need) return plan;
                fit = fit.GetRange(0, need); pool.RemoveAll(fit.Contains); plan.Steps.Add(new RaiseStep { Rank = true, Food = fit }); plan.Gold += Balance.RankUpGold(plan.RankAfter); plan.RankAfter++; xp = 0;
            }
        }
        /// <summary>Carries the plan out.</summary>
        public Result AutoRaise(int uid)
        {
            if (Busy(out var no)) return no;
            var plan = PlanRaise(uid); if (plan == null) return Result.No(T("There is no such champion.|Böyle bir şampiyon yok."));
            if (plan.Steps.Count == 0) return Result.No(plan.Champion.AtCap && plan.Champion.Rank == Balance.MaxRank ? T("This champion is at the highest level.|Bu şampiyon en yüksek seviyede.") : plan.Champion.AtCap ? T("At the level cap. The next star needs more gold or spare champions.|Seviye sınırında. Sonraki yıldız için daha çok altın ya da yedek şampiyon gerekli.") : T("There are no spare copies or weak champions of this element.|Yedek kopya ya da bu elementten zayıf şampiyon yok."));
            foreach (var s in plan.Steps) { var ids = s.Food.ConvertAll(x => x.Uid); var r = s.Rank ? RankUp(uid, ids) : Feed(uid, ids); if (!r.Ok) return r; }
            return Result.Yes();
        }

        /// <summary>Champions nobody will miss: unlocked, in no team, not the only one of a rarer kind. Cheapest first.</summary>
        public List<Champion> Spare(Champion target, int minRank = 1)
        {
            var l = new List<Champion>(); var one = new HashSet<string>();
            var byWorth = new List<Champion>(State.Champions); byWorth.Sort((a, b) => a.Rank != b.Rank ? b.Rank.CompareTo(a.Rank) : a.Level != b.Level ? b.Level.CompareTo(a.Level) : a.Uid.CompareTo(b.Uid));
            // The best of every kind stays, unless it is a common creature that never got any training.
            foreach (var c in byWorth) { bool only = one.Add(c.Id); if (c != target && !c.Locked && c.Rank >= minRank && !State.InAnyTeam(c) && !(only && (c.Def.Rarity > Rarity.Fine || c.Level > 5 || c.Ups > 0)) && Array.TrueForAll(c.Gear, x => x == 0)) l.Add(c); }
            l.Sort((a, b) => a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank) : a.Def.Rarity != b.Def.Rarity ? a.Def.Rarity.CompareTo(b.Def.Rarity) : a.FoodXp != b.FoodXp ? a.FoodXp.CompareTo(b.FoodXp) : a.Uid.CompareTo(b.Uid));
            // Twins first: they also raise the skills.
            if (target.Ups < Balance.MaxSkillUps) { var twins = l.FindAll(x => x.Id == target.Id); l.RemoveAll(x => x.Id == target.Id); l.InsertRange(0, twins); }
            return l;
        }
    }
}

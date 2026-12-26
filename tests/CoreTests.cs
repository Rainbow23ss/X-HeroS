using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using XHeroS.Core;

namespace XHeroS.Tests
{
    static class CoreTests
    {
        public static void Register(Action<string, Action<T>> add)
        {
            add("data", Data); add("element", Chart); add("battle", Rules); add("effects", Effects); add("reactions", React); add("fuzz", Fuzz); add("gear", Gear); add("growth", Growth);
            add("summon", Summon); add("odds", ShownOdds); add("repeat", Repeats); add("autoraise", Raise); add("team", Team); add("stages", Stages); add("rewards", Rewards); add("save", Save); add("oldsaves", OldSaves); add("windows", Windows); add("badsave", Broken); add("quests", QuestSuite); add("shop", Shop); add("auto", Auto); add("squads", Squads); add("modeauto", ModeAuto); add("language", Language); add("camp", CampChest);
        }

        // ---------------------------------------------------------------- helpers
        static Combatant Man(string id, int level = 40, double hp = 1, double atk = 1, Element? e = null) { var d = Fighters.Get(id); var s = Stats.Base(d, level, 4); s.Hp *= hp; s.Atk *= atk; return new Combatant { Def = d, Element = e ?? d.Element, Level = level, Rank = 4, Stats = s }; }
        static BattleSim Sim(ulong seed, Combatant[] team, params Combatant[][] waves) { return new BattleSim(new BattleSetup { Seed = seed, Team = team.ToList(), Waves = waves.Select(w => w.ToList()).ToList(), Helpers = Encounters.Helpers(new StageId(9, 4)) }); }
        static UnitSnapshot U(BattleSim b, int id) { return b.Snapshot().Get(id); }
        static GameSession Rich(ulong seed = 5)
        {
            var s = GameSession.NewGame(seed); var g = s.State; g.Gold = 50000000; g.Shards = 5000; g.Books = 50; g.Medals = 5000; for (int i = 0; i < Balance.StoneKinds; i++) g.Stones[i] = 60;
            return s;
        }

        // The chest fills by the clock alone, never past half a day, and loses nothing between visits.
        static void CampChest(T t)
        {
            const long day = 24 * Camp.Hour, start = 20000 * day; var s = GameSession.NewGame(8); var g = s.State;
            t.Ok(!s.CampAt(start).Open && !s.ClaimCamp(start + day).Ok && !s.QuickMarch(start).Ok, "closed before the first win"); Fight(s, new StageId(0, 0), true);
            long now = start + 5 * day; t.Ok(s.CampAt(now).Open && !s.CampAt(now).Any && !s.ClaimCamp(now).Ok, "a new chest is empty"); int last = -1;
            for (int h = 1; h <= 30; h++) { var v = s.CampAt(now + h * Camp.Hour); t.Ok(v.Gold >= last && v.Seconds <= Camp.Longest, "fills up and stops"); if (h > 12) t.Eq(v.Gold, last, "no more after 12 hours"); last = v.Gold; }
            int gold = g.Gold, items = g.Items.Count, green = g.Stones[0]; var full = s.CampAt(now += 40 * Camp.Hour); var r = s.ClaimCamp(now); t.Ok(r.Ok && r.Gold == full.Gold && g.Gold == gold + r.Gold && g.Items.Count == items + 4 && r.Items.Count == 4 && g.Stones[0] == green + 3, "full chest"); t.Ok(r.Team.Count == 3 && r.Team.All(x => x.Xp > 0), "team experience"); t.Ok(!s.ClaimCamp(now).Ok, "cannot be claimed twice");
            t.Ok(s.QuickMarch(now).Ok && !s.QuickMarch(now + 60).Ok && s.QuickMarch(now + day).Ok, "quick march once a day"); t.Ok(!s.ClaimCamp(now - 9 * day).Ok && s.CampAt(now - 9 * day + Camp.Hour).Seconds == Camp.Hour, "clock set back");
            // Many short visits bring as many pieces as a few long ones.
            int Pieces(int minutes) { var x = GameSession.NewGame(4); x.State.Stars[0][0] = 1; long c = start; x.CampAt(c); int n = 0; for (int m = 0; m < 72 * 60; m += minutes) { c += minutes * 60; var got = x.ClaimCamp(c); n += got.Items.Count * 100 + got.Shards; } return n; }
            t.Eq(Pieces(10), Pieces(720), "looking often loses nothing"); t.Eq(Pieces(60), 24 * 100 + 48, "24 pieces of gear and 48 essence in 72 hours");
            var copy = GameSession.FromJson(s.ToJson()); t.Ok(copy.State.CampSince == g.CampSince && copy.State.CampQuickDay == g.CampQuickDay && copy.State.CampMarched == g.CampMarched, "stays in the save");
            Element F = Element.Fire, I = Element.Ice, W = Element.Wind, E = Element.Earth; double B(params Element[] e) { return Bonds.Of(e); }
            t.Ok(B(F, I, W, E) == 0 && B(F, F, W, E) == 0.04 && B(F, F, I, I) == 0.08 && B(F, F, F, I) == 0.10 && B(F, F, F, F) == 0.15 && B() == 0 && B(F, F) == 0.04, "element bond");
        }

        // Every text exists in both languages, and neither half leaks into the other.
        static void Language(T t)
        {
            Lang.Turkish = false; t.Eq(Lang.One("1 stars, 11 turns, 2.1 turns (1 turns), +1 points"), "1 star, 11 turns, 2.1 turns (1 turn), +1 points", "singular is written");
            List<string> All()
            {
                var l = new List<string>();
                foreach (var d in Fighters.Champions.Concat(Fighters.Bosses)) { l.AddRange(new[] { d.Name, d.FullName, d.Story }); if (d.Aura != null) l.Add(d.Aura.Text); if (d.Passive != null) { l.Add(d.Passive.Name); l.Add(d.Passive.Text); } foreach (var s in d.Skills) { l.Add(s.Name); l.Add(s.Text(d.Element)); } foreach (var p in d.Phases) { l.Add(p.Name); l.Add(p.Line); } }
                foreach (var w in Fighters.Wild) for (int e = 0; e < 8; e++) l.Add(Fighters.EnemyName(Fighters.Get(w), (Element)e, e % 2 == 0));
                foreach (var d in Dungeons.List) { l.Add(d.Name); l.Add(d.Story); foreach (var s in d.Stages) { l.Add(s.Name); l.Add(s.Story); } } foreach (var d in Lairs.List) { l.Add(d.Name); l.Add(d.Story); }
                l.Add(Lang.T(Bonds.Rule)); l.Add(Dungeons.TowerName); l.Add(Dungeons.TowerStory); foreach (var id in new[] { StageId.Tower(3), StageId.Lair(1, 2), StageId.Arena(1), new StageId(2, 1) }) { l.Add(id.Label); l.Add(Dungeons.StoryOf(id)); }
                foreach (var s in Statuses.List) { l.Add(s.Name); l.Add(s.Description); } foreach (var r in Reactions.List) { l.Add(r.Name); l.Add(r.Description); } foreach (var s in Sets.List) { l.Add(s.Name); l.Add(s.Text); }
                foreach (var q in Quests.Main.Concat(Quests.Achievements)) { l.Add(q.Name); l.Add(q.Goal); l.Add(q.Reward.Text); if (q.Story != "") l.Add(q.Story); }
                for (int i = 0; i < 8; i++) { l.Add(Names.Of((Element)i)); l.Add(Names.Of((StatId)i)); } for (int i = 0; i < 6; i++) l.Add(Names.Of((GearSlot)i)); for (int i = 0; i < 5; i++) l.Add(Names.Of((Rarity)i)); for (int i = 0; i < Balance.StoneKinds; i++) { l.Add(Names.Of((StoneId)i)); l.Add(Portal.About((StoneId)i)); l.Add(Portal.Promise((StoneId)i)); } for (int i = 0; i < 3; i++) { l.Add(Names.Of((Difficulty)i)); l.Add(Portal.Promise((StoneId)i)); }
                for (int i = 0; i < 4; i++) l.Add(Names.Of((Role)i)); foreach (Ware w in Enum.GetValues(typeof(Ware))) l.Add(Shops.NameOf(w)); for (int p = 0; p <= 2000; p += 250) l.Add(Arena.LeagueName(p)); for (ulong i = 0; i < 40; i++) l.Add(Arena.TeamName(i));
                var g = Rich().State; for (int i = 0; i < 30; i++) { Quests.ReplaceBounty(g, i % 3); var b = Quests.View(g, i % 3); l.Add(b.Name); l.Add(b.Goal); } var rng = new Rng(4); for (int i = 0; i < 60; i++) { var it = Item.Roll(rng, 5, Rarity.Epic, (SetId)(i % 14)); l.Add(it.Name); l.Add(it.MainText); l.Add(it.SubText(0)); }
                return l;
            }
            var names = Fighters.Champions.Concat(Fighters.Bosses).Select(d => d.Name).ToList(); var same = new[] { "Arena" };
            var en = All(); Lang.Turkish = true; var tr = All(); Lang.Turkish = false;
            t.Eq(en.Count, tr.Count, "number of texts");
            for (int i = 0; i < en.Count; i++)
            {
                t.Ok(!string.IsNullOrWhiteSpace(en[i]) && !string.IsNullOrWhiteSpace(tr[i]) && !en[i].Contains("|") && !tr[i].Contains("|") && !en[i].Contains("{") && !tr[i].Contains("{") && !en[i].Contains("  ") && !tr[i].Contains("  "), "broken text: " + en[i] + " / " + tr[i]);
                t.Ok(!en[i].Any(c => "çğışöüÇĞİŞÖÜâîû".IndexOf(c) >= 0), "Turkish letter in English: " + en[i]); t.Ok(!System.Text.RegularExpressions.Regex.IsMatch(en[i], @"%\d"), "percent sign in front in English: " + en[i]); t.Ok(!System.Text.RegularExpressions.Regex.IsMatch(tr[i], @"\d%"), "percent sign behind in Turkish: " + tr[i]);
                t.Ok(en[i] != tr[i] || en[i].Length < 14 && (!en[i].Contains(" ") || same.Contains(en[i])) || names.Any(x => en[i] == x), "not translated: " + en[i]);
            }
        }

        // ---------------------------------------------------------------- content
        static void Data(T t)
        {
            t.Eq(Fighters.Champions.Count, 35, "number of champions"); t.Eq(Fighters.Bosses.Count, 10, "number of bosses");
            t.Eq(Fighters.Champions.Select(c => c.Id).Distinct().Count(), 35, "unique ids"); t.Eq(Fighters.Champions.Select(c => c.Name).Distinct().Count(), 35, "unique names");
            foreach (var d in Fighters.Champions.Concat(Fighters.Bosses))
            {
                t.Ok(d.Skills[0].Cooldown == 0 && d.Skills[0].Strikes && d.Skills[0].Aim == Aim.Enemy, d.Id + ": the first skill must be a hit that is ready every turn");
                t.Ok(d.Boss || d.Skills.Length == 3, d.Id + " three skills"); t.Ok(d.Boss == d.Phases.Length > 0, d.Id + " phases"); t.Ok(d.Story.Length > 10, d.Id + " story");
                t.Ok(d.Boss || (d.Aura != null) == (d.Rarity >= Rarity.Rare), d.Id + " leader aura"); t.Ok(d.Boss || (d.Passive != null) == (d.Rarity >= Rarity.Epic), d.Id + " passive");
                foreach (var s in d.Skills)
                {
                    string x = s.Text(d.Element); t.Ok(x.Length > 12 && !x.Contains("{") && !x.Contains("  ") && x.EndsWith("."), d.Id + " text: " + x);
                    t.Ok(s.Strikes || s.Effects.Length > 0, d.Id + " " + s.Name + " empty"); t.Ok(s.Index == 0 || s.Cooldown >= 2, d.Id + " " + s.Name + " cooldown"); t.Ok(s.Strikes == !s.Friendly, d.Id + " " + s.Name + " target");
                    foreach (var e in s.Effects) t.Ok(e.Chance > 0 && e.Chance <= 1, "chance");
                }
                if (d.Passive != null) t.Ok(d.Passive.Text.Length > 10 && !d.Passive.Text.Contains("%0 "), d.Id + " passive text: " + d.Passive.Text);
                if (d.Aura != null) t.Ok(d.Aura.Text.Length > 10, d.Id + " aura text");
            }
            for (int e = 0; e < 8; e++) t.Ok(Fighters.Champions.Count(c => (int)c.Element == e) >= 2, "at least two champions of every element: " + Names.Of((Element)e));
            for (int r = 0; r < 5; r++) t.Ok(Fighters.Champions.Count(c => (int)c.Rarity == r) >= 4, "at least four of every rarity");
            for (int r = 0; r < 4; r++) t.Ok(Fighters.Champions.Any(c => (int)c.Role == r), "every role");
            t.Eq(Statuses.List.Count, Enum.GetValues(typeof(StatusId)).Length, "number of effects"); for (int i = 0; i < Statuses.List.Count; i++) t.Eq((int)Statuses.List[i].Id, i, "order of effects");
            t.Eq(Reactions.List.Count, 18, "reactions"); t.Eq(Sets.List.Count, 14, "set"); for (int i = 0; i < 14; i++) t.Eq((int)Sets.List[i].Id, i, "order of sets");
            foreach (var d in Dungeons.List) { t.Ok(d.Pool.Length == 4 && d.Pool.All(Fighters.IsWild), "creature pool"); t.Ok(Fighters.Get(d.BossId).Boss, "boss " + d.BossId); }
            foreach (var r in Reactions.List) t.Ok(!r.Description.Contains("{"), "reaction text");
        }

        static void Chart(T t)
        {
            for (int d = 0; d < 8; d++)
            {
                t.Eq(Elements.WeakTo((Element)d).Count, 2, "weakness"); t.Eq(Elements.Resists((Element)d).Count, 2, "resistance");
                t.Eq(Enumerable.Range(0, 8).Count(x => Elements.Multiplier((Element)d, (Element)x) > 1), 2, Names.Of((Element)d) + " beats two elements");
                t.Ok(!Statuses.Get(Elements.StatusOf((Element)d)).Buff, "element effect is harmful"); t.Ok(Elements.Multiplier((Element)d, (Element)d) < 1, "resists itself");
            }
        }

        // ---------------------------------------------------------------- fights
        static void Rules(T t)
        {
            string Log(ulong seed) { var b = Sim(seed, new[] { Man("alper"), Man("priest"), Man("warden"), Man("archer") }, new[] { Man("wolf"), Man("shaman") }, new[] { Man("golem"), Man("imp") }); var sb = new StringBuilder(); foreach (var e in b.Start()) sb.Append(e.GetType().Name); while (!b.Over) { b.Suggest(out int s, out int x); foreach (var e in b.Use(s, x).Events) { sb.Append(e.GetType().Name); if (e is DamageDealt d) sb.Append(d.Amount).Append('/').Append(d.HpAfter); } } return sb.ToString(); }
            t.Eq(Log(9), Log(9), "same seed, same battle"); t.Ok(Log(9) != Log(10), "other seed, other battle");

            var q = Sim(3, new[] { Man("alper", hp: 9) }, new[] { Man("golem", hp: 60, atk: 0.01) }); t.Ok(!q.Use(0, 10).Ok, "no orders before the start"); q.Start();
            t.Eq(q.Acting, 0, "the player's turn"); t.Ok(!q.Use(0, 99).Ok && !q.Use(0, 0).Ok && !q.Use(7, 10).Ok && !q.Use(-1, 10).Ok, "wrong orders are refused");
            t.Ok(q.Use(2, 10).Ok, "skill"); t.Ok(!q.Use(2, 10).Ok, "cooldown"); int wait = U(q, 0).Skills[2].Cooldown; t.Eq(wait, 3, "cooldown went down by one turn"); q.Use(0, 10); t.Eq(U(q, 0).Skills[2].Cooldown, 2, "goes down every turn");

            // Speed decides who acts how often.
            var fast = Sim(4, new[] { Man("alper", hp: 99) }, new[] { Man("golem", hp: 900, atk: 0.01) }); fast.Start(); for (int i = 0; i < 60; i++) fast.Use(0, 10);
            double ratio = (double)fast.Stats.AllyTurns / fast.Stats.EnemyTurns; t.Ok(Math.Abs(ratio - 102.0 / 86) < 0.12, $"speed ratio {ratio:0.00}");

            // Taunt.
            var ta = Sim(5, new[] { Man("rogue", hp: 50), Man("archer", hp: 50) }, new[] { Man("golem", hp: 90, atk: 0.01), Man("wolf", hp: 90, atk: 0.01) }); ta.Start(); bool seen = false;
            for (int i = 0; i < 80 && !seen; i++) { if (U(ta, 10).Statuses.Any(s => s.Id == StatusId.Taunt)) { seen = true; t.Eq(ta.Targets(0).Count, 1, "taunt leaves one target"); t.Eq(ta.Targets(0)[0], 10, "the taunter is the target"); t.Ok(!ta.Use(0, 11).Ok, "nobody else can be hit"); } else ta.Use(0, ta.Targets(0)[0]); }
            t.Ok(seen, "the golem taunted");

            // Revive needs somebody to revive.
            var re = Sim(6, new[] { Man("priest", hp: 60), Man("imp", hp: 0.001) }, new[] { Man("archer", hp: 200, atk: 0.4) }); re.Start(); bool raised = false; if (U(re, 1).Alive && re.Acting == 0) t.Ok(!re.Use(2, 1).Ok, "no revival without a fallen one");
            for (int i = 0; i < 60 && !raised && !re.Over; i++) { if (re.Acting == 0 && !U(re, 1).Alive && U(re, 0).Skills[2].Usable) { t.Ok(re.Use(2, 1).Events.OfType<UnitRevived>().Any(), "revival"); raised = true; } else re.Use(0, 10); }
            t.Ok(raised && re.Stats.Revived == 1, "the revived one is counted");

            // Bosses: phases come in order, freezing only costs them time.
            var bo = Sim(7, new[] { Man("elf", 60, 30, 3), Man("abra", 60, 30, 3) }, new[] { Man("boss_void", 50, 6, 0.2) }); var phases = new List<int>(); bool stopped = false; void Watch(IReadOnlyList<BattleEvent> l) { foreach (var e in l) { if (e is PhaseChanged p) phases.Add(p.Phase); if (e is TurnSkipped k && k.UnitId >= 10 && U(bo, k.UnitId)?.Boss == true) stopped = true; } }
            Watch(bo.Start()); while (!bo.Over) { bo.Suggest(out int s, out int x); Watch(bo.Use(s, x).Events); }
            t.Ok(phases.SequenceEqual(new[] { 1, 2, 3 }), "order of phases " + string.Join(",", phases)); t.Ok(!stopped, "a boss loses no turn"); t.Eq(bo.Phase, BattlePhase.Victory, "boss defeated");

            // Hunter and LastStand.
            var hu = Sim(8, new[] { Man("dancer", 60, 9, 9) }, new[] { Man("imp", 5), Man("imp", 5), Man("imp", 5) }); hu.Start(); var ev = hu.Use(0, 10).Events; t.Ok(ev.OfType<TurnStarted>().Any(x => x.UnitId == 0 && x.Extra), "the hunter gains a new turn");
            var la = Sim(9, new[] { Man("alper", 10, 0.2) }, new[] { Man("wolf", 60, 50, 9) }); var all = new List<BattleEvent>(la.Start()); while (!la.Over) all.AddRange(la.Use(0, 10).Events); t.Eq(all.OfType<PassiveShown>().Count(x => x.UnitId == 0), 1, "last ember only once"); t.Eq(la.Phase, BattlePhase.Defeat, "falls in the end"); t.Ok(la.Progress < 0.5, "progress");

            // Counter sets, stun sets, leech, opening shield.
            var c = Man("warden", 50, 20); c.Stats.OpenShield = 0.25; c.Stats.Counter = 1; c.Stats.Leech = 0.2; c.Stats.Stun = 1; var se = Sim(10, new[] { c }, new[] { Man("wolf", 40, 30), Man("imp", 40, 30) }); var sev = new List<BattleEvent>(se.Start()); t.Ok(sev.OfType<ShieldChanged>().Any(x => x.UnitId == 0), "bulwark set");
            for (int i = 0; i < 25 && !se.Over; i++) sev.AddRange(se.Use(0, 10).Events); t.Ok(sev.OfType<SkillUsed>().Any(x => x.Counter && x.UnitId == 0), "revenge set"); t.Ok(sev.OfType<TurnSkipped>().Any(), "hammer set"); t.Ok(sev.OfType<Healed>().Any(x => x.Source == HealSource.Leech), "bat set");

            // Elements matter.
            double Dmg(Element e) { double sum = 0; for (ulong s = 1; s < 60; s++) { var b = Sim(s, new[] { Man("alper", 50, 50, 1, Element.Fire) }, new[] { Man("wolf", 50, 90, 0.01, e) }); b.Start(); sum += b.Use(0, 10).Events.OfType<DamageDealt>().Where(x => x.Kind == DamageKind.Hit).Sum(x => x.Amount); } return sum; }
            t.Ok(Dmg(Element.Ice) > Dmg(Element.Water) * 1.2 && Dmg(Element.Water) > Dmg(Element.Fire) * 1.15, "strong > neutral > resisted");
            for (int r = 0; r <= 300; r += 20) t.Ok(Balance.ResistChance(r, 60) <= Balance.ResistChance(0, 60) && Balance.ResistChance(r, 60) >= 0.05, "accuracy lowers resistance");
        }

        static void Effects(T t)
        {
            var seen = new HashSet<StatusId>(); var passives = new HashSet<string>(); var rnd = new Rng(77);
            for (int f = 0; f < 700; f++)
            {
                Combatant[] Four() { return Enumerable.Range(0, 4).Select(_ => Man(rnd.Pick(Fighters.Champions).Id, 40, 1.5)).ToArray(); }
                var b = Sim(rnd.NextULong(), Four(), Four()); void Look(IReadOnlyList<BattleEvent> l) { foreach (var e in l) if (e is PassiveShown p) passives.Add(p.Name); }
                Look(b.Start()); while (!b.Over) { b.Suggest(out int s, out int x); Look(b.Use(s, x).Events); } foreach (var s in b.Stats.StatusesSeen) seen.Add(s);
            }
            foreach (var s in Statuses.List) t.Ok(seen.Contains(s.Id), "effect never seen: " + s.Name);
            foreach (var n in new[] { "Endless Dance", "Last Ember", "Endless Prayer", "Ebb and Flow" }) t.Ok(passives.Contains(n), "passive never seen: " + n);
        }

        static void React(T t)
        {
            foreach (var r in Reactions.List)
            {
                bool hit = false; var first = Fighters.Champions.Where(c => c.Skills.Any(s => s.Effects.Any(e => e.Kind == Do.Status && r.On.Contains(e.StatusFor(c.Element))))).Select(c => c.Id).DefaultIfEmpty("archer").First();
                var second = Fighters.Champions.First(c => c.Element == r.Incoming).Id; if (second == first) second = Fighters.Champions.Last(c => c.Element == r.Incoming).Id;
                for (ulong seed = 1; seed < 40 && !hit; seed++)
                {
                    var a = Man(first, 50, 60, 0.5); a.Stats.Acc = 400; var c = Man(second, 50, 60, 0.5); var b = Sim(seed, new[] { a, c }, new[] { Man("golem", 50, 300, 0.01), Man("beetle", 50, 300, 0.01) }); b.Start();
                    for (int i = 0; i < 30 && !hit; i++) { b.Suggest(out int s, out int x); foreach (var e in b.Use(s, x).Events) if (e is ReactionTriggered q && q.Reaction == r) hit = true; }
                    if (hit) t.Ok(b.Stats.Reactions[r.Id] > 0, "counter");
                }
                t.Ok(hit, "reaction no team can trigger: " + r.Name);
            }
        }

        // Random fights with random orders: numbers in the events must always add up.
        static void Fuzz(T t)
        {
            Parallel.For(0, 1500, f =>
            {
                var r = new Rng((ulong)f * 977 + 3); r.NextULong(); Combatant Any(bool foe) { var pool = foe && r.Chance(0.15) ? Fighters.Bosses : Fighters.Champions; var c = Man(r.Pick(pool).Id, 1 + r.Next(60), r.Range(0.5, 3), r.Range(0.5, 2), (Element)r.Next(8)); c.Ups = r.Next(5); if (r.Chance(0.3)) { c.Stats.Counter = 0.35; c.Stats.Leech = 0.25; c.Stats.Stun = 0.18; c.Stats.Pierce = 0.25; c.Stats.Regen = 0.12; c.Stats.OpenShield = 0.25; } return c; }
                var b = Sim(r.NextULong(), Enumerable.Range(0, 1 + r.Next(4)).Select(_ => Any(false)).ToArray(), Enumerable.Range(0, 1 + r.Next(3)).Select(_ => Enumerable.Range(0, 1 + r.Next(4)).Select(__ => Any(true)).ToArray()).ToArray());
                var hp = new Dictionary<int, int>(); var max = new Dictionary<int, int>(); int bad = 0; string what = "";
                void Bad(string w) { if (bad++ == 0) what = w; }
                void Check(IReadOnlyList<BattleEvent> l)
                {
                    foreach (var u in b.Snapshot().Units) if (!max.ContainsKey(u.Id)) { max[u.Id] = u.MaxHp; if (!hp.ContainsKey(u.Id)) hp[u.Id] = u.MaxHp; }
                    foreach (var e in l)
                    {
                        if (e is WaveStarted w) foreach (var i in w.UnitIds) if (!hp.ContainsKey(i)) hp[i] = -1;
                        if (e is DamageDealt d) { if (hp.TryGetValue(d.TargetId, out int h) && h >= 0 && h - d.Amount != d.HpAfter) Bad($"health does not add up {h}-{d.Amount}≠{d.HpAfter}"); hp[d.TargetId] = d.HpAfter; if (d.Amount < 0 || d.HpAfter < 0) Bad("negative number"); }
                        if (e is Healed q) { if (hp.TryGetValue(q.UnitId, out int h) && h >= 0 && h + q.Amount != q.HpAfter) Bad("healing does not add up"); hp[q.UnitId] = q.HpAfter; }
                        if (e is UnitRevived v) hp[v.UnitId] = v.HpAfter;
                        if (e is TurnStarted s && hp.TryGetValue(s.UnitId, out int k) && k == 0) Bad("a fallen one acted"); if (e is UnitDied x && hp[x.UnitId] != 0 && x.UnitId < 100 && !(hp[x.UnitId] == -1)) { hp[x.UnitId] = 0; }
                    }
                    foreach (var u in b.Snapshot().Units) if (hp.TryGetValue(u.Id, out int h) && h >= 0 && h != u.Hp) Bad($"snapshot differs {u.Id}: {h} {u.Hp}");
                }
                Check(b.Start()); int turns = 0;
                while (!b.Over && turns++ < 3000)
                {
                    var me = b.Snapshot().Get(b.Acting); if (!me.Alive || !me.Ally) Bad("wrong unit's turn"); if (b.Snapshot().TurnOrder.Count != 8 || b.Snapshot().TurnOrder[0] != b.Acting) Bad("turn forecast");
                    var can = Enumerable.Range(0, me.Skills.Count).Where(i => me.Skills[i].Usable).ToList(); int s = r.Pick(can); var to = b.Targets(s); if (me.Skills[s].Skill.NeedsTarget && to.Count == 0) Bad("skill without a target"); var res = b.Use(s, to.Count > 0 ? r.Pick(to) : -1); if (!res.Ok) Bad(res.Reason); Check(res.Events);
                }
                t.Ok(b.Over, "battle is over"); t.Ok(bad == 0, $"battle {f}: {what}"); if (b.Phase == BattlePhase.Victory) t.Ok(Math.Abs(b.Progress - 1) < 0.001, "progress is full on victory");
            });
        }

        // ---------------------------------------------------------------- meta
        static void Gear(T t)
        {
            var r = new Rng(4); var c = new Champion { Id = "alper", Rank = 6, Level = 60 }; var bare = GameState.StatsWith(c, new List<Item>());
            for (int i = 0; i < 4000; i++)
            {
                var it = Item.Roll(r, 1 + r.Next(6), (Rarity)r.Next(5), (SetId)r.Next(14)); t.Ok(it.Subs.Count == Math.Min(4, 1 + (int)it.Rarity) && Item.MainsOf(it.Slot).Contains(it.Main), "gear"); if (i > 600) continue;
                t.Eq(it.Subs.Sum(x => x.Rolls), it.Subs.Count + (int)it.Rarity, "number of upgrades");
                t.Ok(it.Subs.Select(x => x.Stat).Distinct().Count() == it.Subs.Count && (it.FlatMain || it.Subs.All(x => x.Stat != it.Main)), "no repeats"); t.Ok(it.Subs.All(x => x.Value <= Item.SubMax(x.Stat, it.Stars) * x.Rolls + 1e-9), "upper limit"); t.Ok(it.MainText.Contains("+") && !it.Name.Contains("+"), "text");
                var with = GameState.StatsWith(c, new List<Item> { it }); t.Ok(with.Power > bare.Power || it.Main >= StatId.Acc, "power goes up " + it.Main);
            }
            foreach (var d in Sets.List)
            {
                Item P(int slot) { var x = new Item { Slot = (GearSlot)slot, Set = d.Id, Stars = 1 }; x.Main = Item.MainsOf(x.Slot)[0]; return x; }
                var few = GameState.StatsWith(c, Enumerable.Range(0, d.Pieces - 1).Select(P).ToList()); var full = GameState.StatsWith(c, Enumerable.Range(0, d.Pieces).Select(P).ToList()); var loose = Enumerable.Range(0, d.Pieces).Select(P).ToList(); loose[0].Set = d.Id == SetId.Life ? SetId.Ward : SetId.Life; var no = GameState.StatsWith(c, loose);
                t.Ok(full.Power > no.Power, d.Name + " set is useful"); t.Ok(few.Power < full.Power, d.Name + " incomplete set");
            }
            var s = Rich(); var a = s.State.Champions[0]; var b = s.State.Champions[1]; var sword = s.State.InSlot(a, GearSlot.Weapon);
            t.Ok(!s.Sell(sword.Uid).Ok, "worn gear is not sold"); t.Ok(s.Equip(b.Uid, sword.Uid).Ok && s.State.OwnerOf(sword) == b && a.Gear[0] == 0, "moves to somebody else"); t.Ok(!s.Equip(b.Uid, sword.Uid).Ok, "already worn"); t.Ok(s.Unequip(b.Uid, GearSlot.Weapon).Ok && !s.Unequip(b.Uid, GearSlot.Weapon).Ok, "take off");
            s.SetLocked(sword.Uid, true); t.Ok(!s.Sell(sword.Uid).Ok, "locked"); s.SetLocked(sword.Uid, false); int gold = s.State.Gold; t.Ok(s.Sell(sword.Uid).Ok && s.State.Gold > gold, "sale");
            // A save from the time of upgrades keeps the gear and pays the gold back, once.
            s = Rich(); int coins = s.State.Gold; string old = s.ToJson().Replace("\"stones\":[60,60,60,60,60,60,60]", "\"stones\":[7,8,9]"); int first = old.IndexOf("\"m\":", old.IndexOf("\"items\"")); old = old.Insert(first, "\"g\":16,"); var back = GameSession.FromJson(old);
            t.Ok(back.State.Gold == coins + 4320 - 0 || back.State.Gold > coins + 500, "upgrade gold comes back " + (back.State.Gold - coins)); t.Ok(back.State.Stones.SequenceEqual(new[] { 7, 8, 9, 0, 0, 0, 0 }) && back.State.Items.Count == s.State.Items.Count, "old save with three stones"); t.Eq(GameSession.FromJson(back.ToJson()).State.Gold, back.State.Gold, "paid only once");
        }

        static void Growth(T t)
        {
            double last = 0; for (int l = 1; l <= 60; l++) { double g = Balance.Grow(l, Balance.RankFor(l)); t.Ok(g > last, "growth"); last = g; } t.Ok(Math.Abs(last - 1) < 0.001, "peak 1");
            var s = Rich(); var g2 = s.State; var c = g2.Champions[0]; Champion New(string id, int rank) { var x = new Champion { Uid = g2.NextUid++, Id = id, Rank = rank }; g2.Champions.Add(x); return x; }
            t.Ok(s.WhyNoRank(c) != null, "no rank up below the level cap"); var food = Enumerable.Range(0, 60).Select(_ => New("wolf", 1)).ToList();
            t.Ok(!s.Feed(c.Uid, new int[0]).Ok && !s.Feed(c.Uid, new[] { c.Uid }).Ok && !s.Feed(c.Uid, new[] { food[0].Uid, food[0].Uid }).Ok, "invalid sacrifice"); food[0].Locked = true; t.Ok(!s.Feed(c.Uid, new[] { food[0].Uid }).Ok, "locked sacrifice"); food[0].Locked = false;
            int n = 1; for (; n < 6; n++) t.Ok(s.Feed(c.Uid, new[] { food[n].Uid }).Ok && c.Level > 1, "training"); c.Level = 29; while (!c.AtCap && n < 60) t.Ok(s.Feed(c.Uid, new[] { food[n++].Uid }).Ok, "training"); t.Eq(c.Level, 30, "3 star cap is 30"); t.Ok(!s.Feed(c.Uid, new[] { New("wolf", 1).Uid }).Ok, "no training at the cap");
            var twin = New("alper", 4); t.Ok(s.Feed(c.Uid, new[] { twin.Uid }).SkillUps == 1 && c.Ups == 1, "a copy raises a skill");
            t.Ok(!s.RankUp(c.Uid, new[] { New("imp", 1).Uid }).Ok, "too few sacrifices"); var three = new[] { New("imp", 1).Uid, New("imp", 1).Uid, New("imp", 1).Uid }; t.Ok(s.RankUp(c.Uid, three).Ok && c.Rank == 4 && c.Level == 30, "rank"); t.Ok(three.All(u => g2.FindChampion(u) == null), "sacrifices are gone");
            c.Level = 40; t.Ok(!s.RankUp(c.Uid, Enumerable.Range(0, 4).Select(_ => New("imp", 1).Uid).ToList()).Ok, "stars of the sacrifices"); t.Ok(s.RankUp(c.Uid, Enumerable.Range(0, 4).Select(_ => New("imp", 2).Uid).ToList()).Ok, "with 2 star sacrifices");
            int p = g2.PowerOf(c); for (int i = 0; i < 5; i++) t.Ok(s.Ascend(c.Uid).Ok, "ascension"); t.Ok(!s.Ascend(c.Uid).Ok, "ascension never passes the rank"); t.Ok(g2.PowerOf(c) > p * 1.1, "ascension makes stronger");
            for (int i = 0; i < 3; i++) t.Ok(s.UseBook(c.Uid).Ok, "book"); t.Ok(!s.UseBook(c.Uid).Ok && c.Ups == 4, "skill cap"); t.Ok(c.Def.Skills[2].CooldownAt(4) < c.Def.Skills[2].CooldownAt(0), "cooldown gets shorter");
            var kin = New("orc", 1); var far = New("rogue", 1); var same = New("alper", 1); far.Rank = kin.Rank; t.Ok(Math.Abs(GameSession.FeedXp(c, same) - same.FoodXp * 2) <= 1 && GameSession.FeedXp(c, kin) > GameSession.FeedXp(c, far) && GameSession.FeedBonus(c, same) > GameSession.FeedBonus(c, kin), "copies and the same element teach more");
            var spare = s.Spare(c); t.Ok(spare.All(x => x != c && !x.Locked && !g2.InAnyTeam(x)), "suggested sacrifices"); g2.Champions.Clear(); var lone = New("alper", 1); foreach (var tm in g2.Teams) { Array.Clear(tm, 0, 4); tm[0] = lone.Uid; } var o = New("imp", 1); g2.Teams[1][0] = o.Uid; g2.Use[1] = 1; s.Feed(lone.Uid, new[] { o.Uid }); t.Eq(g2.TeamOf(Mode.Tower).Count, 1, "the team is never empty");
        }

        // The raise button does what its plan says and takes nobody the player would miss.
        static void Raise(T t)
        {
            Parallel.For(0, 40, p =>
            {
                var r = new Rng((ulong)p + 7); var s = Rich((ulong)p); var g = s.State; for (int i = 0; i < 6; i++) s.Summon((StoneId)r.Next(3), 10); foreach (var x in g.Champions) { x.Level = 1 + r.Next(x.Cap); if (r.Chance(0.1)) x.Locked = true; } if (p % 4 == 0) g.Gold = 500;
                var c = r.Pick(g.Champions); var kept = g.Champions.Where(x => x != c && (x.Locked || g.InAnyTeam(x) || (x.Id != c.Id && (x.Def.Rarity > Rarity.Rare || x.Level > 10)))).ToList(); int gold = g.Gold, had = g.Champions.Count;
                var plan = s.PlanRaise(c.Uid); var done = s.AutoRaise(c.Uid); t.Eq(done.Ok, plan.Steps.Count > 0, "works when there is a plan " + done.Reason); t.Eq((c.Level, c.Rank, c.Ups), (plan.LevelAfter, plan.RankAfter, plan.UpsAfter), "the plan holds"); t.Eq(g.Gold, gold - plan.Gold, "price"); t.Eq(g.Champions.Count, had - plan.Food.Count, "number of sacrifices");
                t.Ok(kept.All(g.Champions.Contains), "protected ones stay"); t.Ok(plan.Steps.Where(x => !x.Rank).SelectMany(x => x.Food).All(x => x.Id == c.Id || x.Def.Element == c.Def.Element), "training uses only copies and the same element");
            });
            var a = Rich(1); var me = a.State.Champions[0]; Champion Add(string id) { var x = new Champion { Uid = a.State.NextUid++, Id = id, Rank = 1 }; a.State.Champions.Add(x); return x; } Add("shaman"); Add("shaman"); Add("alper"); Add("wolf"); t.Eq(a.PlanRaise(me.Uid).Steps[0].Food[0].Id, "alper", "copies first"); t.Ok(a.PlanRaise(me.Uid).Food.All(x => x.Id != "wolf"), "other elements are not spent");
        }

        static void Summon(T t)
        {
            foreach (Element e in Enum.GetValues(typeof(Element))) t.Ok(Fighters.Champions.Count(c => c.Element == e && c.Rarity == Rarity.Legendary) >= 2, e + " at least two legendary"); t.Ok(Balance.StoneKinds > 3 && Enum.GetValues(typeof(StoneId)).Length == Balance.StoneKinds, "kinds of stones");
            var known = Rich(4); for (int i = 0; i < 40; i++) { var met = known.State.Counters.Keys.ToList(); var x = known.Summon(StoneId.Twin); t.Ok(!x.Fresh[0] && met.Contains("met." + x.Champions[0].Id), "twin stone calls only known ones"); } for (int i = 0; i < Fighters.Champions.Count - 3; i++) t.Ok(known.Summon(StoneId.Star).Fresh[0], "star stone always calls a new one"); t.Ok(known.Summon(StoneId.Star).Ok && known.State.Counter("collect") == Fighters.Champions.Count, "everybody collected");
            foreach (var sky in new[] { StoneId.Sun, StoneId.Moon }) { var x = Rich(9); for (int i = 0; i < 6; i++) foreach (var c in x.Summon(sky, 10).Champions) t.Ok(Portal.Calls(sky).Contains(c.Def.Element) && Portal.SkyOf(c.Def.Element) == sky, "sky stones call their own elements"); }
            foreach (StoneId st in Enum.GetValues(typeof(StoneId)))
            {
                var got = new int[5]; int n = 0, dry = 0, worst = 0;
                for (ulong seed = 0; seed < 40; seed++) { var s = Rich(seed); s.State.Champions.RemoveAll(c => false); for (int i = 0; i < 60; i++) { if (s.State.Champions.Count > 140) s.State.Champions.RemoveRange(4, 100); var r = s.Summon(st); t.Ok(r.Ok, r.Reason); var c = r.Champions[0]; got[(int)c.Def.Rarity]++; n++; t.Eq(c.Rank, (int)c.Def.Rarity + 1, "first stars"); dry = c.Def.Rarity == Rarity.Legendary ? 0 : dry + 1; worst = Math.Max(worst, st == StoneId.Green ? 0 : dry); if (st == StoneId.Sacred) t.Ok(c.Def.Rarity >= Rarity.Epic, "sacred stone gives at least epic"); } dry = 0; t.Ok(!s.Summon(st).Ok, "out of stones"); }
                t.Note($"{Names.Of(st)}: {string.Join("  ", got.Select((x, i) => $"{Names.Of((Rarity)i)} {100.0 * x / n:0.0}%"))}  longest streak without a legendary {worst}");
                t.Ok(st != StoneId.Sacred || worst < 10, "sacred promise"); t.Ok(st != StoneId.Ancient || worst < 60, "ancient promise"); t.Ok(Math.Abs(Portal.Odds(st).Sum() - 100) < 1e-9, "odds add up to 100"); for (int i = 0; i < 5; i++) t.Ok(st >= StoneId.Twin || 100.0 * got[i] / n >= Portal.Odds(st)[i] * 0.75, $"{Names.Of(st)} {Names.Of((Rarity)i)} came too rarely");
            }
            var f = Rich(1); while (f.State.Champions.Count < Balance.RosterCap) f.State.Champions.Add(new Champion { Uid = f.State.NextUid++, Id = "imp" }); t.Ok(!f.Summon(StoneId.Green).Ok && f.State.Stones[0] == 60, "barracks full");
            var ten = Rich(2).Summon(StoneId.Ancient, 10); t.Ok(ten.Champions.Count == 10 && ten.Champions.Any(c => c.Def.Rarity >= Rarity.Epic), "ten summons give an epic");
        }

        /// <summary>The chances on screen are the ones the player really has, also when a stone knows nobody of a rarity.</summary>
        static void ShownOdds(T t)
        {
            foreach (var state in new[] { "new", "half", "all" }) foreach (StoneId st in Enum.GetValues(typeof(StoneId)))
            {
                var g = Rich(6).State; if (state != "new") foreach (var d in Fighters.Champions) if (state == "all" || d.Rarity <= Rarity.Rare) g.Counters["met." + d.Id] = 1;
                var shown = Portal.Odds(g, st); var got = new int[5]; const int n = 20000; int s = (int)st;
                for (int i = 0; i < n; i++) { g.DryEpic[s] = g.DryLegend[s] = 0; got[(int)Portal.Roll(g, st).Rarity]++; }
                t.Ok(Math.Abs(shown.Sum() - 100) < 1e-9, $"{state} {st}: odds add up to 100");
                for (int r = 0; r < 5; r++) t.Ok(Math.Abs(100.0 * got[r] / n - shown[r]) < 1.5, $"{state} {st} {(Rarity)r}: shown {shown[r]:0.0}%, really {100.0 * got[r] / n:0.0}%");
            }
        }

        /// <summary>Ten summons bring many faces: whoever came lately comes seldom, but nobody is shut out.</summary>
        static void Repeats(T t)
        {
            foreach (StoneId st in Enum.GetValues(typeof(StoneId)))
            {
                double most = 0, again = 0; const int n = 3000;
                for (int i = 0; i < n; i++)
                {
                    var s = Rich((ulong)i * 7919 + 3); var ten = s.Summon(st, 10).Champions.Select(c => c.Id).ToList();
                    most += ten.GroupBy(x => x).Max(x => x.Count()); for (int k = 1; k < 10; k++) if (ten[k] == ten[k - 1]) again++;
                }
                most /= n; again *= 100.0 / n / 9; t.Note($"{st}: in ten summons the most frequent one comes {most:0.0} times, {again:0.0}% come twice in a row");
                // Sun has only two Rare champions, and a new player knows only three whom Twin could copy.
                t.Ok(most < (st == StoneId.Sun ? 4 : st == StoneId.Twin ? 4.6 : 3), $"{st}: one champion comes {most:0.0} times in ten"); t.Ok(again < (st == StoneId.Twin ? 25 : 8), $"{st}: {again:0.0}% twice in a row");
            }
            var few = Rich(8).State; foreach (var d in Fighters.Champions) few.Counters["met." + d.Id] = 0; few.Counters["met.knight"] = 1; for (int i = 0; i < 50; i++) t.Eq(Portal.Roll(few, StoneId.Twin).Id, "knight", "the only one who can answer still comes");
            int copies = 0; for (ulong i = 0; i < 2000; i++) { var s = GameSession.NewGame(i * 7919 + 13); s.Summon(StoneId.Ancient); s.Summon(StoneId.Green); if (s.State.Champions.Select(c => c.Id).Distinct().Count() < 5) copies++; } t.Ok(copies < 100, $"the first summons copy the first team: {copies / 20.0:0.0}%");
            var g = Rich(8); g.Summon(StoneId.Sun, 10); g.Summon(StoneId.Moon, 10); t.Eq(g.State.Recent.Count, Portal.Memory, "remembers"); t.Eq(g.State.Recent[0], g.State.Champions.Last().Id, "the newest first"); t.Ok(GameSession.FromJson(g.ToJson()).State.Recent.SequenceEqual(g.State.Recent), "saved");
        }

        static void Team(T t)
        {
            var s = Rich(); var g = s.State; var c = g.Champions; t.Eq(g.TeamOf(Mode.Campaign).Count, 3, "first team"); t.Ok(s.SetTeam(Mode.Campaign, 0, c[1].Uid).Ok, "swap places"); t.Eq(g.Teams[0][0], c[1].Uid, "leader"); t.Eq(g.Teams[0][1], c[0].Uid, "the old leader moved aside");
            var twin = new Champion { Uid = g.NextUid++, Id = "alper", Rank = 1 }; c.Add(twin); t.Ok(!s.SetTeam(Mode.Campaign, 3, twin.Uid).Ok, "no champion twice"); t.Ok(s.SetTeam(Mode.Campaign, 1, twin.Uid).Ok, "swaps with the copy");
            t.Ok(!s.SetTeam(Mode.Campaign, 9, c[0].Uid).Ok && !s.SetTeam(Mode.Campaign, 0, 999).Ok, "invalid"); t.Ok(s.SetTeam(Mode.Campaign, 0, 0).Ok && s.SetTeam(Mode.Campaign, 1, 0).Ok && !s.SetTeam(Mode.Campaign, 2, 0).Ok, "the last champion stays");
            var p = Rich(); var info = p.Info(new StageId(0, 0)); int before = info.TeamPower; t.Ok(before > 0 && info.EnemyPower > 0, "power"); p.SetTeam(Mode.Campaign, 2, 0); t.Ok(p.Info(new StageId(0, 0)).TeamPower < before, "team power goes down");
        }

        static void Stages(T t)
        {
            var ids = new List<StageId>(); for (int d = 0; d < 3; d++) for (int i = 0; i < 50; i++) ids.Add(new StageId(i / 5, i % 5, (Difficulty)d)); for (int f = 1; f <= 120; f++) ids.Add(StageId.Tower(f)); for (int l = 0; l < 5; l++) for (int i = 0; i < 10; i++) ids.Add(StageId.Lair(l, i));
            var keys = new HashSet<int>();
            foreach (var id in ids)
            {
                var w = Encounters.Build(id); t.Ok(id.Valid && w.Count >= 1 && w.All(x => x.Count >= 1 && x.Count <= 4), id.Label + " waves"); t.Eq(w.Count, Encounters.WaveCount(id), "number of waves"); t.Eq(id.IsBoss, w.Last().Any(c => c.Def.Boss), id.Label + " boss"); t.Ok(Dungeons.NameOf(id).Length > 2 && Dungeons.StoryOf(id).Length > 5, "text"); t.Ok(keys.Add(GameState.ResolveKey(id)), "unique resolve key: " + id.Label);
                var again = Encounters.Build(id); t.Ok(w.SelectMany(x => x).Select(c => c.Name + c.Stats.Power).SequenceEqual(again.SelectMany(x => x).Select(c => c.Name + c.Stats.Power)), "same stage, same enemies");
            }
            for (int d = 0; d < 3; d++) for (int i = 1; i < 50; i++) t.Ok(Dungeons.RecommendedLevel(new StageId(i / 5, i % 5, (Difficulty)d)) >= Dungeons.RecommendedLevel(new StageId((i - 1) / 5, (i - 1) % 5, (Difficulty)d)), "level goes up");
            for (int p = 0; p <= 2000; p += 50) for (int slot = 0; slot < 3; slot++) { var team = Arena.Team((ulong)p * 7 + (ulong)slot, p, slot); t.Ok(team.Count == 4 && team.Select(c => c.Def.Id).Distinct().Count() == 4 && team.Any(c => c.Def.Role == Role.Support), "arena team"); }
            var s = Rich(); t.Ok(!s.StartStage(new StageId(0, 1)).Ok && !s.StartStage(StageId.Tower(1)).Ok && !s.StartStage(StageId.Arena(0)).Ok && !s.StartStage(StageId.Lair(0, 0)).Ok && !s.StartStage(new StageId(50, 0)).Ok, "closed stages");
            for (int i = 0; i < 50; i++) s.State.Stars[0][i] = 1; t.Ok(s.Info(StageId.Tower(1)).Open && !s.Info(StageId.Tower(2)).Open && s.Info(StageId.Arena(2)).Open && s.Info(StageId.Lair(4, 0)).Open && !s.Info(StageId.Lair(4, 1)).Open && s.Info(new StageId(0, 0, Difficulty.Heroic)).Open && !s.Info(new StageId(0, 0, Difficulty.Mythic)).Open, "opened stages");
        }

        static BattleResult Fight(GameSession s, StageId id, bool win) { var r = s.Start(id, win ? 0.01 : 60, win ? 0.01 : 60); if (!r.Ok) throw new Exception(r.Reason); r.Battle.RunAuto(); return s.FinishBattle(); }
        static void Rewards(T t)
        {
            var s = GameSession.NewGame(3); var g = s.State; t.Ok(!s.FinishBattle().Ok, "no battle"); var id = new StageId(0, 0); s.StartStage(id); t.Ok(!s.StartStage(id).Ok && !s.FinishBattle().Ok && !s.Ascend(1).Ok && !s.Summon(StoneId.Green).Ok, "no changes during a battle"); t.Ok(s.AbandonBattle().Ok, "leave");
            var r = Fight(s, id, false); t.Ok(!r.Victory && r.Stars == 0 && r.Xp > 0 && r.Resolve == 1 && r.Items.Count == 0, "defeat"); Fight(s, id, false); t.Eq(g.ResolveFor(id), 2, "resolve builds up"); int power = s.Info(id).TeamPower; r = Fight(s, id, true); t.Ok(r.Victory && r.FirstClear && r.Stars == 3 && g.Resolve == 0 && r.Items.Count > 0, "victory"); t.Ok(s.Info(id).TeamPower < power, "resolve is gone"); t.Eq(r.Team.Count, 3, "team gains"); t.Ok(r.Team.All(x => x.Xp > 0 && x.LevelAfter >= x.LevelBefore), "experience");
            t.Ok(!Fight(s, id, true).FirstClear, "the second time is not the first"); t.Ok(s.Info(id).CanRepeat, "multi-battle open"); var m = s.Repeat(id, 10); t.Ok(m.Ok && m.Fights == 10 && m.Wins >= 8, $"multi {m.Wins}/{m.Fights}"); t.Ok(!s.Repeat(new StageId(0, 1), 5).Ok, "no multi-battle on a stage not yet won");
            for (int i = 0; i < 50; i++) g.Stars[0][i] = 1; g.Champions[0].Level = 30; int stones = g.Stones[1]; for (int f = 1; f <= 5; f++) t.Ok(Fight(s, StageId.Tower(f), true).NewRecord, "tower"); t.Ok(g.TowerBest == 5 && g.Stones[1] > stones, "tower reward");
            for (int l = 0; l < 5; l++) { r = Fight(s, StageId.Lair(l, 0), true); t.Ok(r.Victory && g.LairBest[l] == 1, "lair"); if (l < 4) t.Ok(r.Items.Count == 1 && Lairs.Get(l).Sets.Contains(r.Items[0].Set), "the lair's set"); else t.Ok(r.Items.Count == 0 && r.Shards > 8, "essence cauldron"); }
            var seeds = g.ArenaSeeds.ToArray(); int pts = g.ArenaPoints; r = Fight(s, StageId.Arena(1), true); t.Ok(r.Points == Arena.WinPoints(1) && r.Medals > 0 && g.ArenaBeaten[1], "arena win"); t.Ok(!s.StartStage(StageId.Arena(1)).Ok, "a beaten rival closes"); Fight(s, StageId.Arena(0), true); Fight(s, StageId.Arena(2), true); t.Ok(!g.ArenaSeeds.SequenceEqual(seeds) && g.ArenaBeaten.All(x => !x), "new rivals"); int had = g.ArenaPoints; s.StartStage(StageId.Arena(0)); s.AbandonBattle(); t.Ok(g.ArenaPoints < had, "fleeing costs points");
            while (g.Items.Count < Balance.InventoryCap) g.Items.Add(Item.Roll(g.Rng, 1, Rarity.Common, SetId.Life)); foreach (var x in g.Items) if (x.Uid == 0) x.Uid = g.NextUid++; r = Fight(s, StageId.Lair(0, 0), true); t.Ok(r.AutoSold == 1 && g.Items.Count == Balance.InventoryCap, "a full bag sells"); t.Ok(s.SellAll(Rarity.Common).Count > 100, "bulk sale");
        }

        static void Save(T t)
        {
            for (ulong p = 0; p < 12; p++)
            {
                var s = Rich(p); var me = new Player(p); for (int n = 0; n < 14; n++) { var id = new StageId(n / 5, n % 5); me.Prepare(s, id); Fight(s, id, true); }
                string a = s.ToJson(); var b = GameSession.FromJson(a); t.Ok(b != null, "readable"); { string z = b.ToJson(); int at = 0; while (at < Math.Min(z.Length, a.Length) && z[at] == a[at]) at++; t.Ok(z == a, "the save comes back the same: " + a.Substring(Math.Max(0, at - 60), Math.Min(120, a.Length - Math.Max(0, at - 60))) + "  ≠  " + z.Substring(Math.Max(0, at - 20), Math.Min(60, z.Length - Math.Max(0, at - 20)))); } foreach (var c in s.State.Champions) t.Eq(b.State.PowerOf(b.State.FindChampion(c.Uid)), s.State.PowerOf(c), "same power");
                Fight(s, new StageId(0, 0), true); Fight(b, new StageId(0, 0), true); t.Eq(b.ToJson(), s.ToJson(), "continues the same");
            }
            t.Ok(GameSession.FromJson("{\"v\":1,\"level\":8}") == null, "a save of the old game is refused"); t.Ok(GameSession.FromJson("{\"v\":2}").State.Champions.Count == 1, "an empty save is playable");
        }

        /// <summary>Whoever installs a new version plays on: saves of every published version (tests/saves) lose nothing, and the game still looks in the same folder.</summary>
        static void OldSaves(T t)
        {
            string tests = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../..")); var files = System.IO.Directory.GetFiles(System.IO.Path.Combine(tests, "saves"), "*.json"); t.Ok(files.Length > 0, "no old saves to test");
            foreach (var f in files)
            {
                string name = System.IO.Path.GetFileName(f), text = System.IO.File.ReadAllText(f); var s = GameSession.FromJson(text); t.Ok(s != null, name + " is refused"); if (s == null) continue;
                using (var was = System.Text.Json.JsonDocument.Parse(text)) using (var now = System.Text.Json.JsonDocument.Parse(s.ToJson()))
                    foreach (var x in was.RootElement.EnumerateObject()) t.Ok(now.RootElement.TryGetProperty(x.Name, out var y) && y.GetRawText() == x.Value.GetRawText(), name + " loses " + x.Name);
                Fight(s, new StageId(0, 0), true); s.State.Stones[0]++; t.Ok(s.Summon(StoneId.Green).Ok, name + " plays on"); t.Ok(GameSession.FromJson(s.ToJson()) != null, name + " saves again");
            }
            // Unity builds the folder of the save from these two names; a new name would hide every save.
            string settings = System.IO.File.ReadAllText(System.IO.Path.Combine(tests, "../ProjectSettings/ProjectSettings.asset")); t.Ok(settings.Contains("companyName: Rainbow23ss") && settings.Contains("productName: X-HeroS"), "the save folder moved");
        }

        /// <summary>Nobody should have to know the Escape key: every window that opens has a button that closes it.</summary>
        static void Windows(T t)
        {
            string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../Assets/Scripts")); int seen = 0;
            foreach (var f in System.IO.Directory.GetFiles(scripts, "*.cs", System.IO.SearchOption.AllDirectories))
            {
                var parts = System.IO.File.ReadAllText(f).Split(new[] { "= UI.Modal(" }, StringSplitOptions.None);
                foreach (var p in parts.Skip(1)) { string title = p.Substring(0, p.IndexOf('\n')).Trim(); if (title.Contains("Finding the best teams")) continue; seen++; t.Ok(p.Contains(", UI.CloseModal,"), System.IO.Path.GetFileName(f) + ": no close button in " + title.Substring(0, Math.Min(60, title.Length))); } // that one closes itself
            }
            t.Ok(seen > 10, "windows found: " + seen);
        }

        static void Broken(T t)
        {
            var s = Rich(3); var me = new Player(3); for (int n = 0; n < 8; n++) { me.Prepare(s, new StageId(n / 5, n % 5)); Fight(s, new StageId(n / 5, n % 5), true); } string good = s.ToJson(); int opened = 0; var gate = new object();
            Parallel.For(0, 2500, i =>
            {
                var r = new Rng((ulong)i + 99); r.NextULong(); var x = new StringBuilder(good);
                if (i % 5 == 0) x.Length = r.Next(x.Length); else for (int k = 1 + r.Next(12); k > 0; k--) { int at = r.Next(x.Length); if (i % 5 < 3) { while (at < x.Length && !char.IsDigit(x[at])) at++; if (at < x.Length) x[at] = "0123456789-"[r.Next(11)]; } else x[at] = "{}[],:\"x9"[r.Next(9)]; }
                GameSession b; try { b = GameSession.FromJson(x.ToString()); } catch (Exception e) { t.Ok(false, "error while reading the save: " + e.Message); return; }
                if (b == null) return; lock (gate) opened++;
                try
                {
                    var g = b.State; t.Ok(g.Champions.All(c => c.Def != null && c.Level >= 1 && c.Level <= c.Cap && c.Rank <= 6 && c.Gear.All(u => u == 0 || g.Find(u) != null)) && g.Gold >= 0 && Enumerable.Range(0, 4).All(m => g.TeamOf((Mode)m).Count > 0), "consistent state");
                    b.StartStage(new StageId(0, 0)); b.Battle.RunAuto(); b.FinishBattle(); b.Summon(StoneId.Green); b.EquipBest(g.Champions[0].Uid); t.Eq(GameSession.FromJson(b.ToJson()).ToJson(), b.ToJson(), "saves again");
                }
                catch (Exception e) { t.Ok(false, "error while playing a damaged save: " + e.Message + e.StackTrace.Split('\n')[0]); }
            });
            t.Ok(opened > 300, "damaged saves opened " + opened);
        }

        static void QuestSuite(T t)
        {
            var s = Rich(8); var g = s.State; var me = new Player(8); int main = 0, bounties = 0;
            var known = new HashSet<string>(); 
            for (int n = 0; n < 50; n++) { var id = new StageId(n / 5, n % 5); foreach (var c in g.Champions) { c.Rank = Math.Max(c.Rank, 3); } me.Prepare(s, id); Fight(s, id, true); for (int i = 0; i < 3; i++) if (s.ClaimBounty(i).Ok) bounties++; }
            Fight(s, StageId.Arena(0), true); for (int i = 0; i < 3; i++) Fight(s, StageId.Lair(0, 0), true); for (int f = 1; f <= 5; f++) Fight(s, StageId.Tower(f), true); for (int i = 0; i < 40; i++) if (s.State.Stones[1] > 0) s.Summon(StoneId.Ancient); var lead = g.Champions[0]; s.Ascend(lead.Uid); s.Ascend(lead.Uid); Quests.Report(g, "rankup"); Quests.Report(g, "react", 50); g.Gold = 9000000; Quests.Report(g, "bounty", 3);
            for (int guard = 0; guard < 60 && s.MainQuest != null; guard++) { var q = s.MainQuest; if (q.State != QuestState.Ready) { if (q.Goal.Contains("Put on")) { var it = s.State.InSlot(g.Champions[0], GearSlot.Weapon); for (int k = 0; k < 2; k++) { s.Unequip(g.Champions[0].Uid, GearSlot.Weapon); s.Equip(g.Champions[0].Uid, it.Uid); } } else if (q.Goal.Contains("reaction")) Quests.Report(g, "react", 9); else break; } if (s.ClaimMain().Ok) main++; }
            t.Ok(g.MainQuest >= 24, $"main quests end within the normal campaign: {g.MainQuest} ({s.MainQuest?.Goal})"); t.Ok(bounties >= 3, "bounties " + bounties);
            foreach (var q in Quests.Main.Concat(Quests.Achievements)) t.Ok(q.Reward.Text.Length > 3 && q.Goal.Length > 5, q.Id + " text"); t.Eq(Quests.Achievements.Select(q => q.Id).Distinct().Count(), Quests.Achievements.Count, "unique ids");
            // Every counter a quest looks at must be one the game reports somewhere.
            string src = string.Join("\n", Directory.GetFiles(Core(), "*.cs").Select(File.ReadAllText)); foreach (var q in Quests.Main.Concat(Quests.Achievements)) { string k = q.Key.StartsWith("clear.") ? "clear." : System.Text.RegularExpressions.Regex.Replace(q.Key, @"\.\d$", "."); t.Ok(src.Contains("Report(\"" + k) || src.Contains("Report(g, \"" + k) || src.Contains("ReportMax(g, \"" + k) || src.Contains("ReportMax(State, \"" + k) || k == "clear.", "quest without a counter: " + q.Id + " " + q.Key); }
            t.Ok(s.RerollBounty(0).Ok && !s.RerollBounty(9).Ok && !s.ClaimAchievement("nobody").Ok, "replace a bounty"); { var all = GameSession.FromJson(s.ToJson()); var one = GameSession.FromJson(s.ToJson()); int ready = all.ClaimableCount, coins = all.State.Gold; var got = all.ClaimAll(); t.Ok(got.Ok && got.Count >= ready && all.ClaimableCount == 0 && all.State.Gold >= coins + got.Total.Gold, $"claim all {got.Count}/{ready}"); t.Ok(!all.ClaimAll().Ok, "nothing the second time"); int by = 0; foreach (var a in one.Achievements) if (a.State == QuestState.Ready && one.ClaimAchievement(a.Id).Ok) by++; t.Ok(got.Count >= by, "as much as one by one"); }
            int claims = s.Achievements.Count(a => a.State == QuestState.Ready); t.Ok(claims > 3 && s.Achievements.Where(a => a.State == QuestState.Ready).ToList().All(a => s.ClaimAchievement(a.Id).Ok), "achievements"); t.Ok(s.ClaimStarChest(0, Difficulty.Normal, 0).Ok || g.StarChests[0] != 0, "chest");
        }
        static string Core() { var d = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(d, "Assets"))) d = Path.GetDirectoryName(d); return Path.Combine(d, "Assets/Scripts/Core"); }

        static void Shop(T t)
        {
            var s = Rich(6); var g = s.State; t.Eq(g.Shop.Count, Shops.Slots, "stall"); int n = g.Items.Count; t.Ok(s.BuyItem(0).Ok && g.Items.Count == n + 1 && g.Shop.Count == Shops.Slots - 1, "purchase"); t.Ok(!s.BuyItem(99).Ok, "goods that do not exist"); t.Ok(s.RefreshShop().Ok && g.Shop.Count == Shops.Slots, "restock");
            foreach (Ware w in Enum.GetValues(typeof(Ware))) t.Ok(s.BuyWare(w).Ok, Shops.NameOf(w)); g.Medals = 0; t.Ok(!s.BuyWare(Ware.Sacred).Ok, "no medals"); g.Gold = 0; t.Ok(!s.BuyWare(Ware.Green).Ok && !s.BuyItem(0).Ok && !s.RefreshShop().Ok && g.Gold == 0, "no gold");
        }

        // The "do it for me" buttons must never make things worse.
        static void Auto(T t)
        {
            { FighterDef D(string id) => Fighters.Get(id); double bond = Synergy.Of(new[] { D("alper"), D("narvok"), D("orc"), D("shaman") }).Total, mixed = Synergy.Of(new[] { D("seer"), D("imp"), D("alper"), D("warden") }).Total, plain = Synergy.Of(new[] { D("alper"), D("witch") }).Total; t.Ok(bond > plain && mixed > plain, "synergy"); t.Ok(Synergy.Between(new[] { D("seer"), D("imp") }).Any(x => x.Id == ReactionId.Conduct), "wet and lightning"); t.Eq(Synergy.Between(new[] { D("imp") }).Count, 0, "no reaction alone"); }
            Parallel.For(0, 10, p =>
            {
                var s = Rich((ulong)p + 50); var g = s.State; for (int i = 0; i < 3; i++) s.Summon((StoneId)i, 10); foreach (var c in g.Champions) { c.Level = c.Cap; } for (int i = 0; i < 120; i++) { var it = Item.Roll(g.Rng, 1 + g.Rng.Next(4), (Rarity)g.Rng.Next(5), (SetId)g.Rng.Next(14)); it.Uid = g.NextUid++; g.Items.Add(it); }
                foreach (var c in g.Champions.Take(6).ToList()) { double was = GameSession.Fit(g.StatsOf(c), c.Def.Role); var others = g.Champions.Where(x => x != c).Select(x => string.Join(",", x.Gear)).ToList(); t.Ok(s.EquipBest(c.Uid).Ok, "best gear"); t.Ok(GameSession.Fit(g.StatsOf(c), c.Def.Role) > was, "better"); t.Ok(others.SequenceEqual(g.Champions.Where(x => x != c).Select(x => string.Join(",", x.Gear))), "nobody else is stripped"); t.Ok(!s.EquipBest(c.Uid).Ok, "no change the second time"); }
                var dress = s.DressStrongest(); var line = s.Strongest(); t.Ok(dress.Ok && dress.Pieces >= dress.Champions, "the strongest get dressed"); t.Ok(line.Take(6).All(c => c.Gear.All(u => u != 0)) && g.Champions.SelectMany(c => c.Gear).Where(u => u != 0).GroupBy(u => u).All(x => x.Count() == 1), "six pieces, no shared owner"); t.Ok(!s.DressStrongest().Ok, "no change the second time"); { var free = GameSession.Fit(g.StatsOf(line[0]), line[0].Def.Role); s.EquipBest(line[0].Uid); t.Ok(GameSession.Fit(g.StatsOf(line[0]), line[0].Def.Role) <= free + 1e-6, "the strongest wears the best"); }
                for (int i = 0; i < 50; i++) g.Stars[0][i] = 1; for (int i = 0; i < 5; i++) g.LairBest[i] = 3;
                foreach (var id in new[] { new StageId(4, 4), StageId.Lair(p % 4, 2), StageId.Arena(1) })
                {
                    double Rate() { int w = 0; for (ulong k = 1; k <= 24; k++) { g.Rng.State = k * 1000; s.StartStage(id); if (s.Battle.RunAuto() == BattlePhase.Victory) w++; s.AbandonBattle(); } return w / 24.0; }
                    double before = Rate(); s.AutoTeam(id); var team = g.TeamOf(id.Mode); t.Ok(team.Count == 4 && team.Select(c => c.Id).Distinct().Count() == 4, "four different champions"); double after = Rate(); t.Ok(after >= before - 0.13, $"{id.Label}: auto team {before:0.00} → {after:0.00}"); t.Ok(!s.AutoTeam(id).Ok, "same team");
                }
            });
        }

        // Teams the player keeps, and which mode fights with which of them.
        static void Squads(T t)
        {
            var s = Rich(3); var g = s.State; var c = g.Champions; int all = GameState.SavedTeams + 4;
            t.Eq(g.Teams.Length, all, "number of teams"); t.Ok(g.Use.All(u => u == 0), "in a new game every mode uses the first team"); t.Ok(Enumerable.Range(1, all - 1).All(n => g.TeamAt(n).Count == 0), "the others are empty");
            t.Ok(!s.UseTeam(Mode.Tower, 2).Ok && g.Use[1] == 0, "an empty team cannot be chosen"); t.Ok(!s.UseTeam(Mode.Tower, 99).Ok && !s.UseTeam(Mode.Tower, -1).Ok && !s.SetPlace(99, 0, c[0].Uid).Ok, "a team that does not exist");
            t.Ok(s.SetPlace(2, 0, c[2].Uid).Ok && s.UseTeam(Mode.Tower, 2).Ok, "a team is chosen"); t.Eq(g.TeamOf(Mode.Tower).Single(), c[2], "the tower fights with this team"); t.Eq(g.TeamOf(Mode.Campaign).Count, 3, "the campaign does not change");
            t.Ok(!s.SetPlace(2, 0, 0).Ok, "a team in use cannot be emptied"); t.Ok(s.UseTeam(Mode.Tower, 0).Ok && s.SetPlace(2, 0, 0).Ok && g.TeamAt(2).Count == 0, "an unused one can");
            s.SetPlace(0, 3, 0); s.SetPlace(0, 0, c[1].Uid); t.Ok(g.TeamOf(Mode.Campaign)[0] == c[1] && g.TeamOf(Mode.Arena)[0] == c[1], "a change shows in every mode that uses the team");
            t.Ok(s.PowerOfTeam(0) > 0 && s.PowerOfTeam(3) == 0 && s.PowerOfTeam(0, new StageId(0, 0)) == s.Info(new StageId(0, 0)).TeamPower, "team power");

            // Nobody in a saved team is spent; an automatic team counts only while a mode uses it.
            var extra = g.Add("imp", 1); Quests.Met(g, extra.Def); t.Ok(s.Spare(c[0]).Contains(extra) && !g.InAnyTeam(extra), "free champion"); s.SetPlace(5, 0, extra.Uid); t.Ok(!s.Spare(c[0]).Contains(extra), "a saved team protects"); s.SetPlace(5, 0, 0);
            int auto = GameState.AutoTeamOf(Mode.Lair); s.SetPlace(auto, 0, extra.Uid); t.Ok(!g.InAnyTeam(extra), "an unused auto team does not protect"); s.UseTeam(Mode.Lair, auto); t.Ok(g.InAnyTeam(extra), "an auto team in use protects");

            // Saving and loading
            s.SetPlace(4, 1, c[0].Uid); var back = GameSession.FromJson(s.ToJson()); t.Eq(back.ToJson(), s.ToJson(), "teams are the same in the save"); t.Ok(back.State.Use.SequenceEqual(g.Use) && back.State.Teams[4][1] == c[0].Uid, "choices are in the save");

            // A save from before: four teams, one per mode, nothing about their use.
            string Old(params int[][] four) { var o = GameSession.NewGame(9); string json = o.ToJson(), teams = "\"teams\":["; int a = json.IndexOf(teams) + teams.Length, b = json.IndexOf("]]", a) + 1; json = json.Substring(0, a) + string.Join(",", four.Select(x => "[" + string.Join(",", x) + "]")) + json.Substring(b); int u = json.IndexOf(",\"use\":["); return json.Remove(u, json.IndexOf("]", u) + 1 - u); }
            var ids = GameSession.NewGame(9).State.Champions.Select(x => x.Uid).ToArray(); int[] p = { ids[0], ids[1], ids[2], 0 }, q = { ids[2], ids[0], 0, 0 };
            var same = GameState.FromJson(Old(p, p, p, p)); t.Ok(same.Use.All(x => x == 0) && same.Teams[0].SequenceEqual(p) && same.TeamAt(1).Count == 0, "equal old teams become one team");
            var mix = GameState.FromJson(Old(p, p, q, p)); t.Ok(mix.Use.SequenceEqual(new[] { 0, 0, 1, 0 }) && mix.Teams[1].SequenceEqual(q) && mix.TeamAt(2).Count == 0, "different old teams are kept");
            var none = GameState.FromJson(Old(new int[4], q, p, new int[4])); t.Ok(Enumerable.Range(0, 4).All(m => none.TeamOf((Mode)m).Count > 0) && none.TeamOf(Mode.Tower).Count == 2 && none.TeamOf(Mode.Lair).Count == 3, "no mode is left without a team");
        }

        // The automatic choice looks at the mode: every mode its own team, saved ones untouched.
        static void ModeAuto(T t)
        {
            var id = new StageId(0, 0); t.Ok(GameSession.Prize(id, 0.2, 0, 10) > GameSession.Prize(id, 0.9, 1, 10) && GameSession.Prize(id, 0.5, 0, 10) > GameSession.Prize(id, 0.5, 0, 99), "the campaign wants stars");
            t.Ok(GameSession.Prize(StageId.Tower(3), 0.9, 1, 50) > GameSession.Prize(StageId.Tower(3), 0.6, 0, 5), "the tower wants health"); t.Ok(GameSession.Prize(StageId.Lair(0, 0), 0.4, 0, 50) > GameSession.Prize(StageId.Lair(0, 0), 0.6, 1, 5), "lairs want everybody standing"); t.Ok(GameSession.Prize(StageId.Arena(0), 0.4, 1, 8) > GameSession.Prize(StageId.Arena(0), 0.9, 0, 40), "the arena wants speed");
            foreach (Mode m in Enum.GetValues(typeof(Mode))) foreach (double left in new[] { 0.0, 1 }) foreach (int f in new[] { 0, 4 }) foreach (int n in new[] { 1, 500 }) { double v = GameSession.Prize(m == Mode.Campaign ? id : m == Mode.Tower ? StageId.Tower(1) : m == Mode.Lair ? StageId.Lair(0, 0) : StageId.Arena(0), left, f, n); t.Ok(v >= 0 && v <= 1.0000001, "limits of the prize"); }

            var fresh = Rich(4); t.Eq(fresh.Ahead(Mode.Campaign).Single(), new StageId(0, 0), "first stage in a new game"); t.Ok(fresh.Ahead(Mode.Tower).Count + fresh.Ahead(Mode.Lair).Count + fresh.Ahead(Mode.Arena).Count == 0, "closed modes"); t.Ok(!fresh.FillTeam(1, Mode.Tower).Ok, "no team for a closed mode");
            var first = fresh.AutoAll(); t.Ok(first.Modes == 1 && fresh.State.Use.Skip(1).All(u => u == 0), "only the open mode is set");

            int differ = 0; double slow = 0;
            for (int p = 0; p < 6; p++)
            {
                var s = Rich((ulong)p + 80); var g = s.State; for (int i = 0; i < 3; i++) s.Summon((StoneId)i, 10); foreach (var c in g.Champions) c.Level = c.Cap;
                for (int i = 0; i < 30; i++) g.Stars[0][i] = 3; g.TowerBest = 9; for (int i = 0; i < 3; i++) g.LairBest[i] = 2; g.ArenaBeaten[0] = true;
                t.Eq(s.Ahead(Mode.Campaign).Single(), new StageId(6, 0), "next stage"); t.Eq(s.Ahead(Mode.Tower).Single(), StageId.Tower(10), "next floor"); t.Eq(s.Ahead(Mode.Arena).Count, 2, "rivals left"); t.Ok(s.Ahead(Mode.Lair).Count >= 2 && s.Ahead(Mode.Lair).All(x => Unlocks.StageOpen(g, x)), "open lairs");
                string mine = string.Join("|", g.Teams.Take(GameState.SavedTeams).Select(x => string.Join(",", x))); var w = System.Diagnostics.Stopwatch.StartNew(); var r = s.AutoAll(); slow = Math.Max(slow, w.Elapsed.TotalMilliseconds);
                t.Ok(r.Ok && r.Modes == 4 && r.Changed == 4, "four modes at once"); t.Ok(Enumerable.Range(0, 4).All(m => g.Use[m] == GameState.AutoTeamOf((Mode)m) && g.TeamOf((Mode)m).Count == 4 && g.TeamOf((Mode)m).Select(c => c.Id).Distinct().Count() == 4), "four different champions for every mode");
                t.Eq(string.Join("|", g.Teams.Take(GameState.SavedTeams).Select(x => string.Join(",", x))), mine, "saved teams stay the same"); t.Ok(!s.AutoAll().Ok, "no change the second time");
                if (Enumerable.Range(0, 4).Select(m => string.Join(",", g.TeamOf((Mode)m).Select(c => c.Uid).OrderBy(u => u))).Distinct().Count() > 1) differ++;
                t.Ok(s.FillTeam(3, Mode.Arena).Ok && g.Teams[3].SequenceEqual(g.Teams[GameState.AutoTeamOf(Mode.Arena)]) && g.Use[3] != 3, "writes to the chosen place and leaves the mode alone"); t.Ok(s.UseTeam(Mode.Campaign, 0).Ok && g.TeamOf(Mode.Campaign).Count == 3, "can be changed later in the mode");
            }
            t.Ok(differ >= 4, $"modes choose different teams: {differ}/6"); t.Note($"four modes at once took at most {slow:0} ms, different choices {differ}/6");
        }
    }
    static class AutoTests { public static void Register(Action<string, bool, Action<T>> add) { } }
}

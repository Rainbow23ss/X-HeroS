using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using XHeroS.Core;

namespace XHeroS.Tests
{
    /// <summary>Skins: what opens them, what is kept, and how long an ordinary player needs.</summary>
    static class SkinTests
    {
        public static void Register(Action<string, bool, Action<T>> add) { add("skins", false, Rules); add("skinpace", false, Pace); }

        static bool Win(GameSession s, StageId id) { var b = s.StartStage(id); if (!b.Ok) throw new Exception(b.Reason); b.Battle.RunAuto(); return s.FinishBattle().Victory; }
        static GameSession Strong(ulong seed)
        {
            var s = GameSession.NewGame(seed); foreach (var c in s.State.Champions) { c.Rank = 6; c.Level = 60; } return s;
        }

        static void Rules(T t)
        {
            var seen = new HashSet<string>();
            foreach (var d in Fighters.Champions)
                for (int i = 1; i <= Skins.Count; i++)
                {
                    t.Ok(Skins.Exists(d.Id, i), d.Id + " has no such skin"); Lang.Turkish = false; string en = Skins.Name(d.Id, i); Lang.Turkish = true; string tr = Skins.Name(d.Id, i); Lang.Turkish = false;
                    t.Ok(seen.Add(en) && en != "Classic" && tr != en && tr.Length > 2, $"{d.Id} {i}: name '{en}' / '{tr}'");
                }
            t.Ok(!Skins.Exists("boss_ember", 1) && !Skins.Exists("alper", 0) && !Skins.Exists("alper", 3) && !Skins.Exists(null, 1), "a skin that does not exist is accepted");
            // Rarer means a little harder, the second skin harder than the first.
            for (int q = 1; q < 5; q++) { FighterDef a = Fighters.Champions.First(x => (int)x.Rarity == q - 1), b = Fighters.Champions.First(x => (int)x.Rarity == q); for (int i = 1; i <= 2; i++) { t.Ok(Skins.Need(b, i) > Skins.Need(a, i) && Skins.Need(b, i) < Skins.Need(a, i) * 1.35, "mastery must grow a little with rarity"); t.Ok(Skins.Price(b, i) > Skins.Price(a, i), "order of prices"); } }
            foreach (var d in Fighters.Champions) t.Ok(Skins.Price(d, 2) > Skins.Price(d, 1) && Skins.Need(d, 2) > Skins.Need(d, 1), d.Id + ": the second skin must be harder");

            var s = Strong(3); var g = s.State; var alper = g.Champions.First(c => c.Id == "alper").Def; t.Eq(g.Silk, 0, "silk at the start"); t.Eq(g.SkinOf("alper"), 0, "classic at first");
            t.Ok(!s.WearSkin("alper", 1).Ok && !s.BuySkin("alper", 1).Ok && !s.BuySkin("alper", 3).Ok && !s.BuySkin("nobody", 1).Ok && !s.WearSkin("nobody", 0).Ok, "an unearned skin was given");
            g.Silk = 1000; t.Ok(!s.BuySkin("malvoth", 1).Ok && g.Silk == 1000, "a skin was sold for a champion nobody owns");
            t.Ok(s.BuySkin("alper", 1).Ok, "could not be bought"); t.Eq(g.Silk, 1000 - Skins.Price(alper, 1), "price"); t.Eq(g.SkinOf("alper"), 1, "a bought skin must be worn"); t.Ok(!s.BuySkin("alper", 1).Ok && g.Silk == 1000 - Skins.Price(alper, 1), "sold twice");
            t.Eq(g.Counter("skin"), 1L, "counter"); t.Ok(s.WearSkin("alper", 0).Ok && g.SkinOf("alper") == 0 && s.WearSkin("alper", 1).Ok, "putting on and taking off"); t.Ok(!g.OwnsSkin("alper", 2) && !s.WearSkin("alper", 2).Ok, "the second skin opened by itself");

            // A watched win: one point for everyone who fought, silk, and more on a first clear.
            t.Ok(Win(s, new StageId(0, 0)), "the strong team lost"); t.Eq(g.Mastery("alper"), 1, "mastery"); t.Eq(g.Mastery("slime"), 1, "the whole team"); t.Eq(g.Silk, 1000 - Skins.Price(alper, 1) + 2, "2 silk on a first clear");
            Win(s, new StageId(0, 0)); t.Eq(g.Silk, 1000 - Skins.Price(alper, 1) + 3, "1 silk on a repeat");
            // Multi-battles give neither.
            g.Stars[0][0] = 3; int silk = g.Silk, had = g.Mastery("alper"); var many = s.Repeat(new StageId(0, 0), 10); t.Ok(many.Wins == 10, "multi-battle"); t.Ok(g.Silk == silk && g.Mastery("alper") == had, "a multi-battle gave silk or mastery");
            Win(s, new StageId(0, 0)); t.Eq(g.Mastery("alper"), had + 1, "mastery stopped after a multi-battle");
            // The boss counts double.
            for (int i = 1; i < 4; i++) Win(s, new StageId(0, i)); had = g.Mastery("alper"); silk = g.Silk; Win(s, new StageId(0, 4)); t.Eq(g.Mastery("alper"), had + 2, "a boss counts double"); t.Eq(g.Silk, silk + 10, "10 silk for a first boss win");
            // Mastery opens a skin and the result says so.
            var knight = Fighters.Get("knight"); g.Counters[GameState.MasteryKey("knight")] = Skins.Need(knight, 1) - 1; t.Ok(!g.OwnsSkin("knight", 1), "opened too early");
            s.StartStage(new StageId(0, 0)); s.Battle.RunAuto(); var r = s.FinishBattle(); t.Ok(r.NewSkins.Count == 1 && r.NewSkins[0].Who.Id == "knight" && r.NewSkins[0].Skin == 1 && g.OwnsSkin("knight", 1), "mastery opened no skin"); t.Ok(r.Team.All(x => x.Mastery == 1) && r.Silk == 1, "the result does not show mastery");
            t.Ok(s.WearSkin("knight", 1).Ok && !s.BuySkin("knight", 1).Ok, "a skin opened by mastery could not be worn");
            // Two copies of one champion count once; a champion that left keeps its mastery.
            var twin = g.Add("knight", 6); s.SetPlace(0, 3, twin.Uid); had = g.Mastery("knight"); Win(s, new StageId(0, 0)); t.Eq(g.Mastery("knight"), had + 1, "twins were counted twice");
            // In the fight.
            var st = s.StartStage(new StageId(0, 0)); var mine = st.Battle.Snapshot().Units; t.Ok(mine.Where(u => u.Ally && u.Def.Id == "alper").All(u => u.Skin == 1) && mine.Where(u => !u.Ally).All(u => u.Skin == 0), "skins in battle"); s.AbandonBattle();
            // Saving.
            var back = GameSession.FromJson(s.ToJson()).State; t.Ok(back.Silk == g.Silk && back.SkinOf("alper") == 1 && back.SkinOf("knight") == 1 && back.SkinOf("slime") == 0 && back.Mastery("knight") == g.Mastery("knight"), "skins were lost in the save");
            string bad = s.ToJson().Replace("\"alper\":[1,1]", "\"alper\":[9,7]").Replace("\"knight\":[0,1]", "\"knight\":[0,2]"); t.Ok(bad != s.ToJson(), "the damaged example could not be built"); var b2 = GameSession.FromJson(bad).State; t.Ok(b2.SkinOf("alper") == 0 && b2.SkinOf("knight") == 0, "an unearned skin came from the save");
            // A save from before the skins.
            var o = Strong(9); for (int i = 0; i < 12; i++) o.State.Stars[0][i] = 3; string text = o.ToJson(); int cut = text.IndexOf(",\"skins\""); t.Ok(cut > 0, "no skins field"); text = text.Substring(0, cut) + "}"; text = text.Replace(",\"silk\":0", "");
            var old = GameSession.FromJson(text).State; t.Eq(old.Silk, 10 * 2 + 2 * 10, "silk of an old save"); t.Eq(old.Mastery("slime"), 30, "mastery of an old save"); t.Ok(old.OwnsSkin("slime", 1) && !old.OwnsSkin("alper", 1) && old.Counter("skin") == old.SkinsOwned, "skins of an old save");
            var again = GameSession.FromJson(GameSession.FromJson(text).ToJson()).State; t.Eq(again.Silk, old.Silk, "an old save was paid twice");
        }

        // An ordinary player walks through the campaign. Counted are only the fights that are really watched.
        static void Pace(T t)
        {
            var gate = new object(); var first = new List<int>(); var full = new List<double>(); var rate = new List<double>(); var share = new List<int>();
            Parallel.For(0, 10, p =>
            {
                var s = GameSession.NewGame((ulong)(700 + p)); var me = new Player((ulong)(p * 11 + 5)); int watched = 0, buy = 0, master = 0; var g = s.State; var marks = new int[Skins.Count * 2]; var log = "";
                for (int n = 0, tries = 0; n < 50 && tries < 400; tries++)
                {
                    var id = new StageId(n / 5, n % 5); me.Prepare(s, id); s.StartStage(id); me.Play(s.Battle); watched++; var r = s.FinishBattle(); if (r.Victory) { n++; if (n % 10 == 0) log += $" | region {n / 5}: {watched} battles, {g.Silk} silk, {g.SkinsOwned} skins"; } else if (tries % 2 == 0) me.Grind(s, id);
                    var team = g.TeamOf(Mode.Campaign); if (buy == 0 && team.Any(c => g.Silk >= Skins.Price(c.Def, 1))) buy = watched; if (master == 0 && r.NewSkins.Count > 0) master = watched;
                    lock (gate) if (watched == 60) share.Add(g.SkinsOwned + g.Silk / 85);
                }
                lock (gate) { first.Add(Math.Min(buy == 0 ? 999 : buy, master == 0 ? 999 : master)); rate.Add((double)g.Silk / watched); full.Add(g.Silk); }
                t.Note($"first affordable {buy}, first by mastery {master}{log}");
            });
            t.Note($"first skin: {first.Min()}-{first.Max()} watched battles, {first.Average():0} on average; {rate.Average():0.0} silk per battle; {full.Average():0} silk after the normal campaign");
            // About a dozen fights is one short sitting: the first skin belongs to the first few of them.
            t.Ok(first.Max() <= 40, $"first skin too late: {first.Max()} battles"); t.Ok(first.Min() >= 10, $"first skin for free: {first.Min()} battles"); t.Ok(rate.Average() > 2 && rate.Average() < 6, $"silk rate {rate.Average():0.0}");
        }
    }
}

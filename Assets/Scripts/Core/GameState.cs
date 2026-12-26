using System;
using System.Collections.Generic;

namespace XHeroS.Core
{
    public sealed class Bounty
    {
        public int Template, Param, Target, Level;
        /// <summary>Counter value when the bounty was posted.</summary>
        public long Start;
    }

    /// <summary>Everything that is saved. Change it only through GameSession.</summary>
    public sealed class GameState
    {
        /// <summary>2 = the team game. Saves of the old single hero game (1) cannot be carried over.</summary>
        public const int CurrentVersion = 2;
        public Rng Rng;
        public int Level = 1; public long Xp;
        /// <summary>Shards = essence for ascending, Medals from the arena, Books raise a champion's skills.</summary>
        public int Gold, Shards, Medals, Books;
        /// <summary>Moon silk pays for skins. Bought: bit 0 and 1 per champion id; Worn: 0 classic, 1 or 2.</summary>
        public int Silk; public readonly Dictionary<string, int> Bought = new Dictionary<string, int>(), Worn = new Dictionary<string, int>();
        public static string MasteryKey(string id) { return "mastery." + id; }
        public int Mastery(string id) { return (int)Math.Min(int.MaxValue, Counter(MasteryKey(id))); }
        public bool Mastered(string id, int skin) { return Skins.Exists(id, skin) && Mastery(id) >= Skins.Need(Fighters.Get(id), skin); }
        public bool OwnsSkin(string id, int skin) { return skin == 0 || Skins.Exists(id, skin) && (Mastered(id, skin) || Bought.TryGetValue(id, out int b) && (b & 1 << (skin - 1)) != 0); }
        /// <summary>What a champion of the player wears now.</summary>
        public int SkinOf(string id) { return Worn.TryGetValue(id, out int s) && OwnsSkin(id, s) ? s : 0; }
        public int SkinsOwned { get { int n = 0; foreach (var d in Fighters.Champions) for (int i = 1; i <= Skins.Count; i++) if (OwnsSkin(d.Id, i)) n++; return n; } }
        public readonly int[] Stones = new int[Balance.StoneKinds];
        /// <summary>Summons since the last epic or better, and since the last legendary, per stone.</summary>
        public readonly int[] DryEpic = new int[Balance.StoneKinds], DryLegend = new int[Balance.StoneKinds];
        /// <summary>Ids of the champions summoned lately, the newest first; they seldom come again at once.</summary>
        public readonly List<string> Recent = new List<string>();
        public readonly List<Champion> Champions = new List<Champion>();
        public readonly List<Item> Items = new List<Item>();
        public int NextUid = 1;
        /// <summary>How many teams the player keeps. Behind them stands one automatic team per mode.</summary>
        public const int SavedTeams = 6;
        /// <summary>Champion uid per place, 0 = empty, place 0 leads. First the saved teams, then the automatic one of every mode. Only teams in use must have somebody in them.</summary>
        public readonly int[][] Teams = NewTeams();
        /// <summary>Which of the teams fights in which mode.</summary>
        public readonly int[] Use = new int[4];
        static int[][] NewTeams() { var t = new int[SavedTeams + 4][]; for (int i = 0; i < t.Length; i++) t[i] = new int[4]; return t; }
        public static int AutoTeamOf(Mode m) { return SavedTeams + (int)m; }
        public bool InUse(int team) { return Array.IndexOf(Use, team) >= 0; }
        /// <summary>Best stars per difficulty and stage index; 0 = never cleared.</summary>
        public readonly int[][] Stars = { new int[Dungeons.StageCount], new int[Dungeons.StageCount], new int[Dungeons.StageCount] };
        /// <summary>Bit 0..2 per tier, index = difficulty * 10 + dungeon.</summary>
        public readonly int[] StarChests = new int[30];
        public int TowerBest;
        /// <summary>Levels cleared per lair.</summary>
        public readonly int[] LairBest = new int[Lairs.Count];
        public int ArenaPoints; public readonly ulong[] ArenaSeeds = new ulong[Arena.Opponents]; public readonly bool[] ArenaBeaten = new bool[Arena.Opponents];
        /// <summary>Losses in a row on ResolveStage; each one strengthens the team there until it is won.</summary>
        public int Resolve, ResolveStage;
        public static int ResolveKey(StageId s) { return s.IsTower ? 1000 + s.Floor : s.Mode == Mode.Lair ? 500 + s.Dungeon * 10 + s.Stage : s.Mode == Mode.Arena ? 0 : 1 + (int)s.Difficulty * 100 + s.Index; }
        public int ResolveFor(StageId s) { return s.Mode != Mode.Arena && ResolveStage == ResolveKey(s) ? Resolve : 0; }
        public readonly Dictionary<string, long> Counters = new Dictionary<string, long>();
        public int MainQuest; public long MainStart;
        public readonly List<Bounty> Bounties = new List<Bounty>();
        public readonly HashSet<string> Claimed = new HashSet<string>();
        public readonly List<Item> Shop = new List<Item>(); public int ShopBattles;

        /// <summary>Camp chest: when the march began (seconds), the last day of a quick march, seconds marched and claimed so far.</summary>
        public long CampSince, CampQuickDay, CampMarched;

        public bool IsCleared(StageId s)
        {
            if (!s.Valid) return false;
            return s.IsTower ? s.Floor <= TowerBest : s.Mode == Mode.Lair ? s.Stage < LairBest[s.Dungeon] : s.Mode == Mode.Arena ? ArenaBeaten[s.Stage] : Stars[(int)s.Difficulty][s.Index] > 0;
        }
        public long Counter(string key) { return Counters.TryGetValue(key, out var v) ? v : 0; }
        public Item Find(int uid) { if (uid > 0) foreach (var i in Items) if (i.Uid == uid) return i; return null; }
        public Champion FindChampion(int uid) { if (uid > 0) foreach (var c in Champions) if (c.Uid == uid) return c; return null; }
        public Champion OwnerOf(Item i) { if (i != null) foreach (var c in Champions) if (c.Gear[(int)i.Slot] == i.Uid) return c; return null; }
        public Item InSlot(Champion c, GearSlot s) { return Find(c.Gear[(int)s]); }
        /// <summary>In a saved team, or in an automatic one that some mode fights with.</summary>
        public bool InAnyTeam(Champion c) { for (int i = 0; i < Teams.Length; i++) if ((i < SavedTeams || InUse(i)) && Array.IndexOf(Teams[i], c.Uid) >= 0) return true; return false; }
        public List<Champion> TeamOf(Mode m) { return TeamAt(Use[(int)m]); }
        public List<Champion> TeamAt(int team) { var l = new List<Champion>(); foreach (var u in Teams[team]) { var c = FindChampion(u); if (c != null) l.Add(c); } return l; }

        /// <summary>Real numbers of a champion with everything it wears.</summary>
        public Stats StatsOf(Champion c) { var l = new List<Item>(); for (int i = 0; i < 6; i++) { var it = Find(c.Gear[i]); if (it != null) l.Add(it); } return StatsWith(c, l); }
        public static Stats StatsWith(Champion c, List<Item> gear)
        {
            var bare = Core.Stats.Base(c.Def, c.Level, c.Rank, c.Ascend); var s = bare.Clone();
            foreach (var i in gear) i.AddTo(bare, s);
            foreach (var d in Sets.List) for (int n = gear.FindAll(x => x.Set == d.Id).Count / d.Pieces; n > 0; n--) d.Apply(bare, s);
            return s;
        }
        public int PowerOf(Champion c) { return StatsOf(c).Power; }

        public static GameState New(ulong seed)
        {
            var g = new GameState { Rng = new Rng(seed), Gold = 1500, Shards = 10 };
            g.Stones[0] = 3; g.Stones[1] = 1;
            g.Add("alper", 3); g.Add("knight", 2); g.Add("slime", 1); foreach (var c in g.Champions) g.Recent.Add(c.Id); // the first summons should bring other faces
            for (int i = 0; i < 3; i++) g.Teams[0][i] = g.Champions[i].Uid;
            var alper = g.Champions[0];
            foreach (var slot in new[] { GearSlot.Weapon, GearSlot.Helm }) { var it = Item.Roll(g.Rng, 1, Rarity.Common, SetId.Offense, slot); it.Uid = g.NextUid++; g.Items.Add(it); alper.Gear[(int)slot] = it.Uid; }
            foreach (var c in g.Champions) if (g.Counter("met." + c.Id) == 0) Quests.Met(g, c.Def);
            g.NewOpponents(); Quests.FillBounties(g); Shops.Restock(g);
            return g;
        }
        internal Champion Add(string id, int rank) { var c = new Champion { Uid = NextUid++, Id = id, Rank = rank }; Champions.Add(c); return c; }
        internal void NewOpponents() { for (int i = 0; i < Arena.Opponents; i++) { ArenaSeeds[i] = Rng.NextULong(); ArenaBeaten[i] = false; } }

        // ------------------------------------------------------------------ save format

        public string ToJson()
        {
            var o = Json.Obj().Set("v", CurrentVersion).Set("rng", Rng.State.ToString()).Set("level", Level).Set("xp", Xp).Set("gold", Gold).Set("shards", Shards).Set("medals", Medals).Set("books", Books).Set("silk", Silk)
                .Set("stones", Json.Of(Stones)).Set("dryEpic", Json.Of(DryEpic)).Set("dryLegend", Json.Of(DryLegend)).Set("recent", Json.Of(Recent)).Set("uid", NextUid).Set("tower", TowerBest).Set("lairs", Json.Of(LairBest))
                .Set("arena", ArenaPoints).Set("resolve", Resolve).Set("resolveStage", ResolveStage).Set("main", MainQuest).Set("mainStart", MainStart).Set("shopBattles", ShopBattles).Set("camp", CampSince).Set("campDay", CampQuickDay).Set("campSum", CampMarched);
            var champs = Json.Arr(); foreach (var c in Champions) champs.Add(Json.Obj().Set("u", c.Uid).Set("id", c.Id).Set("l", c.Level).Set("x", c.Xp).Set("r", c.Rank).Set("a", c.Ascend).Set("s", c.Ups).Set("k", c.Locked).Set("g", Json.Of(c.Gear))); o.Set("champions", champs);
            var items = Json.Arr(); foreach (var i in Items) items.Add(Write(i)); o.Set("items", items);
            var shop = Json.Arr(); foreach (var i in Shop) shop.Add(Write(i)); o.Set("shop", shop);
            var stars = Json.Arr(); foreach (var s in Stars) stars.Add(Json.Of(s)); o.Set("stars", stars);
            var teams = Json.Arr(); foreach (var t in Teams) teams.Add(Json.Of(t)); o.Set("teams", teams).Set("use", Json.Of(Use));
            var foes = Json.Arr(); for (int i = 0; i < Arena.Opponents; i++) foes.Add(Json.Obj().Set("s", ArenaSeeds[i].ToString()).Set("b", ArenaBeaten[i])); o.Set("foes", foes);
            o.Set("chests", Json.Of(StarChests));
            var k = Json.Obj(); foreach (var x in Counters) k.Set(x.Key, x.Value); o.Set("counters", k);
            var b = Json.Arr(); foreach (var x in Bounties) b.Add(Json.Obj().Set("t", x.Template).Set("p", x.Param).Set("n", x.Target).Set("l", x.Level).Set("s", x.Start)); o.Set("bounties", b);
            o.Set("claimed", Json.Of(Claimed));
            var skins = Json.Obj(); foreach (var d in Fighters.Champions) { Bought.TryGetValue(d.Id, out int has); Worn.TryGetValue(d.Id, out int on); if (has + on > 0) skins.Set(d.Id, Json.Of(new[] { has, on })); } o.Set("skins", skins);
            return o.ToString();
        }

        static Json Write(Item i)
        {
            var a = Json.Arr(); foreach (var x in i.Subs) a.Add(Json.Arr().Add(Json.Of((int)x.Stat)).Add(Json.Of(x.Value)).Add(Json.Of(x.Rolls)));
            return Json.Obj().Set("u", i.Uid).Set("s", (int)i.Slot).Set("e", (int)i.Set).Set("r", (int)i.Rarity).Set("t", i.Stars).Set("m", (int)i.Main).Set("x", i.Locked).Set("a", a);
        }

        static Item ReadItem(Json j)
        {
            if (!j.IsObject) return null;
            int slot = j["s"].Int(-1), rarity = j["r"].Int(-1), set = j["e"].Int(-1);
            if (slot < 0 || slot > 5 || rarity < 0 || rarity > 4 || set < 0 || set >= Sets.List.Count) return null;
            var i = new Item { Uid = Math.Max(0, j["u"].Int()), Slot = (GearSlot)slot, Rarity = (Rarity)rarity, Set = (SetId)set, Stars = Clamp(j["t"].Int(1), 1, 6), Locked = j["x"].Bool() };
            var mains = Item.MainsOf(i.Slot); i.Main = mains[0]; foreach (var m in mains) if ((int)m == j["m"].Int(-1)) i.Main = m;
            foreach (var a in j["a"].Items)
            {
                if (a.Items.Count < 3 || i.Subs.Count >= 4) continue;
                int id = a.Items[0].Int(-1), rolls = Clamp(a.Items[2].Int(1), 1, 5); double v = a.Items[1].Num();
                if (id < 0 || id > 7 || double.IsNaN(v) || i.Subs.Exists(x => (int)x.Stat == id)) continue;
                i.Subs.Add(new Sub { Stat = (StatId)id, Rolls = rolls, Value = Math.Max(0, Math.Min(Item.SubMax((StatId)id, i.Stars) * rolls, v)) });
            }
            return i;
        }

        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        static void ReadInts(Json j, int[] into, int lo, int hi) { for (int i = 0; i < into.Length && i < j.Items.Count; i++) into[i] = Clamp(j.Items[i].Int(), lo, hi); }

        /// <summary>
        /// Null when the text is not a save of this game (the caller then tries its backup file). Missing or impossible
        /// parts are replaced by sane values, so whatever is returned can be played.
        /// </summary>
        public static GameState FromJson(string text, ulong seedIfMissing = 1)
        {
            if (!Json.TryParse(text, out var j) || !j.IsObject || j["v"].Int() != CurrentVersion) return null;
            var g = new GameState { Rng = new Rng(ulong.TryParse(j["rng"].Str("") ?? "", out var r) ? r : seedIfMissing) };
            g.Level = Clamp(j["level"].Int(1), 1, Balance.MaxLevel); g.Xp = Math.Max(0, Math.Min(j["xp"].Long(), Balance.AccountXp(g.Level) - 1));
            g.Gold = Math.Max(0, j["gold"].Int()); g.Shards = Math.Max(0, j["shards"].Int()); g.Medals = Math.Max(0, j["medals"].Int()); g.Books = Math.Max(0, j["books"].Int());
            ReadInts(j["stones"], g.Stones, 0, 99999); ReadInts(j["dryEpic"], g.DryEpic, 0, 999); ReadInts(j["dryLegend"], g.DryLegend, 0, 999); foreach (var x in j["recent"].Items) { var id = x.Str(""); if (g.Recent.Count < Portal.Memory && Fighters.Get(id) != null && !g.Recent.Contains(id)) g.Recent.Add(id); }
            g.NextUid = Math.Max(1, j["uid"].Int(1)); var seen = new HashSet<int>();
            foreach (var x in j["items"].Items)
            {
                var it = ReadItem(x); if (it == null || g.Items.Count >= Balance.InventoryCap || it.Uid <= 0 || it.Uid == int.MaxValue || !seen.Add(it.Uid)) continue;
                g.Items.Add(it); g.NextUid = Math.Max(g.NextUid, it.Uid + 1);
                g.Gold = (int)Math.Min(2000000000L, (long)g.Gold + Item.OldUpgradeGold(it.Stars, Clamp(x["g"].Int(), 0, 16)));
            }
            var worn = new HashSet<int>();
            foreach (var x in j["champions"].Items)
            {
                var d = Fighters.Get(x["id"].Str("")); int uid = x["u"].Int();
                if (d == null || d.Boss || uid <= 0 || uid == int.MaxValue || g.Champions.Count >= Balance.RosterCap || !seen.Add(uid)) continue;
                var c = new Champion { Uid = uid, Id = d.Id, Rank = Clamp(x["r"].Int(1), 1, Balance.MaxRank), Ups = Clamp(x["s"].Int(), 0, Balance.MaxSkillUps), Locked = x["k"].Bool() };
                c.Level = Clamp(x["l"].Int(1), 1, c.Cap); c.Ascend = Clamp(x["a"].Int(), 0, c.Rank); c.Xp = c.AtCap ? 0 : Math.Max(0, Math.Min(x["x"].Long(), Balance.XpToNext(c.Level) - 1));
                ReadInts(x["g"], c.Gear, 0, int.MaxValue);
                for (int i = 0; i < 6; i++) { var it = g.Find(c.Gear[i]); if (it == null || (int)it.Slot != i || !worn.Add(it.Uid)) c.Gear[i] = 0; }
                g.Champions.Add(c); g.NextUid = Math.Max(g.NextUid, uid + 1);
            }
            if (g.Champions.Count == 0) g.Add("alper", 3);
            var teams = j["teams"].Items;
            for (int n = 0; n < g.Teams.Length; n++)
            {
                if (n < teams.Count) ReadInts(teams[n], g.Teams[n], 0, int.MaxValue);
                var used = new HashSet<int>(); for (int i = 0; i < 4; i++) if (g.FindChampion(g.Teams[n][i]) == null || !used.Add(g.Teams[n][i])) g.Teams[n][i] = 0;
            }
            if (j["use"].Items.Count > 0) ReadInts(j["use"], g.Use, 0, g.Teams.Length - 1);
            else for (int m = 0, kept = 0; m < 4; m++)
                {
                    // Older games had one fixed team per mode: these become the first saved teams, equal ones only once.
                    int same = 0; while (same < kept && string.Join(",", g.Teams[same]) != string.Join(",", g.Teams[m])) same++;
                    if (same == kept) { if (kept != m) { g.Teams[m].CopyTo(g.Teams[kept], 0); } kept++; }
                    if (same != m) Array.Clear(g.Teams[m], 0, 4); g.Use[m] = same;
                }
            foreach (int n in g.Use) if (g.TeamAt(n).Count == 0) g.Teams[n][0] = g.Champions[0].Uid;
            var stars = j["stars"].Items;
            for (int d = 0; d < 3 && d < stars.Count; d++) ReadInts(stars[d], g.Stars[d], 0, 3);
            // Stages open one after another; a gap would lock the player out.
            for (int d = 0; d < 3; d++) for (int i = 0; i < Dungeons.StageCount; i++) if (g.Stars[d][i] == 0) { for (int k = i; k < Dungeons.StageCount; k++) g.Stars[d][k] = 0; break; }
            for (int d = 1; d < 3; d++) if (g.Stars[d - 1][Dungeons.StageCount - 1] == 0) Array.Clear(g.Stars[d], 0, Dungeons.StageCount);
            ReadInts(j["chests"], g.StarChests, 0, 7); g.TowerBest = Math.Max(0, j["tower"].Int()); ReadInts(j["lairs"], g.LairBest, 0, Lairs.Levels);
            g.ArenaPoints = Clamp(j["arena"].Int(), 0, Arena.MaxPoints); g.NewOpponents(); var foes = j["foes"].Items;
            for (int i = 0; i < Arena.Opponents && i < foes.Count; i++) if (ulong.TryParse(foes[i]["s"].Str("") ?? "", out var seed)) { g.ArenaSeeds[i] = seed; g.ArenaBeaten[i] = foes[i]["b"].Bool(); }
            g.Rng.State = ulong.TryParse(j["rng"].Str("") ?? "", out r) ? r : seedIfMissing;
            g.Resolve = Clamp(j["resolve"].Int(), 0, Balance.MaxResolve); g.ResolveStage = Math.Max(0, j["resolveStage"].Int());
            foreach (var c in j["counters"].Fields) if (!string.IsNullOrEmpty(c.Key)) g.Counters[c.Key] = Math.Max(0, c.Value.Long());
            foreach (var c in g.Champions) if (g.Counter("met." + c.Id) == 0) Quests.Met(g, c.Def);
            g.MainQuest = Clamp(j["main"].Int(), 0, Quests.Main.Count); g.MainStart = Math.Max(0, j["mainStart"].Long());
            if (g.MainQuest < Quests.Main.Count) g.MainStart = Math.Min(g.MainStart, g.Counter(Quests.Main[g.MainQuest].Key)); // the quest may look at another counter now
            foreach (var b in j["bounties"].Items)
            {
                var x = new Bounty { Template = b["t"].Int(-1), Param = b["p"].Int(), Target = b["n"].Int(), Level = Clamp(b["l"].Int(1), 1, Balance.MaxLevel), Start = Math.Max(0, b["s"].Long()) };
                if (g.Bounties.Count < Quests.BountySlots && Quests.ValidBounty(x)) { x.Start = Math.Min(x.Start, Quests.CounterOf(g, x)); g.Bounties.Add(x); }
            }
            foreach (var c in j["claimed"].Items) if (c.Str() != null) g.Claimed.Add(c.Str());
            foreach (var x in j["shop"].Items) { var it = ReadItem(x); if (it != null && g.Shop.Count < Shops.Slots) g.Shop.Add(it); }
            g.ShopBattles = Clamp(j["shopBattles"].Int(), 0, 99);
            const long far = 1000000000000L; long Time(string k) { return Math.Max(0, Math.Min(far, j[k].Long())); } g.CampSince = Time("camp"); g.CampQuickDay = Time("campDay"); g.CampMarched = Time("campSum");
            if (j["skins"].IsObject)
            {
                g.Silk = Math.Max(0, j["silk"].Int());
                foreach (var x in j["skins"].Fields) { if (!Skins.Exists(x.Key, 1)) continue; var v = new int[2]; ReadInts(x.Value, v, 0, 3); g.Bought[x.Key] = v[0]; if (v[1] <= Skins.Count) g.Worn[x.Key] = v[1]; }
            }
            else g.Backpay();
            Quests.FillBounties(g);
            return g;
        }

        /// <summary>A save from before the skins: what was fought so far counts a little.</summary>
        void Backpay()
        {
            int silk = 0; for (int d = 0; d < 3; d++) for (int i = 0; i < Dungeons.StageCount; i++) if (Stars[d][i] > 0) silk += Skins.Silk(new StageId(i / Dungeons.StagesPerDungeon, i % Dungeons.StagesPerDungeon, (Difficulty)d), true);
            Silk = Math.Min(Skins.OldSaveSilk, silk); foreach (var c in Champions) Quests.ReportMax(this, MasteryKey(c.Id), c.Level / 2); Quests.Report(this, "skin", SkinsOwned);
        }
    }
}

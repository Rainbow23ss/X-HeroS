using System;
using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    /// <summary>Answer of every action. Reason is a line for the player and set only when Ok is false.</summary>
    public class Result
    {
        public bool Ok; public string Reason;
        public static Result Yes() { return new Result { Ok = true }; }
        public static Result No(string why) { return new Result { Reason = why }; }
    }
    public sealed class StartResult : Result { public BattleSim Battle; }
    public sealed class ClaimResult : Result { public Reward Reward; public Item Item; public int LevelsGained; }
    /// <summary>Many rewards taken at once.</summary>
    public sealed class ClaimAllResult : Result { public int Count, LevelsGained; public Reward Total = new Reward(); public List<Item> Items = new List<Item>(); }
    public sealed class DressResult : Result { /// <summary>Champions with something new on, and pieces that moved.</summary>
        public int Champions, Pieces; }
    public sealed class SellResult : Result { public int Count, Gold; }
    public sealed class FeedResult : Result { public int LevelsGained, SkillUps, Xp; }
    public sealed class SummonResult : Result { public List<Champion> Champions = new List<Champion>(); /// <summary>One entry per champion: seen for the first time.</summary>
        public List<bool> Fresh = new List<bool>(); }

    /// <summary>What a champion of the team gained from a fight.</summary>
    public sealed class Gain { public Champion Champion; public int LevelBefore, LevelAfter, Xp, Mastery; public long XpBefore; public bool AtCap, Alive; public Contribution Did; }

    /// <summary>Everything the victory or defeat screen shows. Already applied to the state.</summary>
    public sealed class BattleResult : Result
    {
        public bool Victory, FirstClear, NewRecord; public StageId Stage;
        public int Xp, Gold, Shards, Medals, Books, Points, Silk; public int[] Stones = new int[Balance.StoneKinds];
        public List<Item> Items = new List<Item>(); public List<Champion> Found = new List<Champion>(); public List<Gain> Team = new List<Gain>();
        /// <summary>Drops sold at once because the bag was full.</summary>
        public int AutoSold;
        public int LevelBefore, LevelAfter; public long XpBefore, XpAfter;
        /// <summary>Stars of this battle and the best so far. The three conditions: win, nobody fallen, fast.</summary>
        public int Stars, BestStars; public bool[] StarConditions = new bool[3]; public string[] StarTexts = new string[3];
        public List<string> Unlocks = new List<string>();
        /// <summary>Skins that mastery opened with this fight.</summary>
        public List<(Champion Who, int Skin)> NewSkins = new List<(Champion, int)>();
        /// <summary>Names of quests, bounties and achievements that became claimable.</summary>
        public List<string> QuestsReady = new List<string>();
        /// <summary>Resolve stacks waiting for the next try of this stage; 0 after a win.</summary>
        public int Resolve; public BattleStats Stats;
    }
    /// <summary>Several fights in a row without watching.</summary>
    public sealed class MultiResult : Result
    {
        public int Fights, Wins, Gold, Shards, Books, Sold; public int[] Stones = new int[Balance.StoneKinds]; public List<Item> Items = new List<Item>(); public List<Champion> Found = new List<Champion>(); public List<Gain> Team = new List<Gain>();
        /// <summary>Why it ended early, or null.</summary>
        public string Stopped;
    }

    public sealed class StageInfo
    {
        public StageId Id; public string Name, Story, Background, LockReason; public bool Open, Cleared, Boss, CanRepeat; public int Stars, RecommendedLevel, ParTurns;
        /// <summary>Power of the enemy side and of the chosen team.</summary>
        public int EnemyPower, TeamPower;
        /// <summary>Bonus of the chosen team for equal elements.</summary>
        public double Bond;
        /// <summary>Losses in a row here; each gives +5% health and attack.</summary>
        public int Resolve;
        public List<List<Combatant>> Waves; public int XpReward, GoldReward;
    }

    /// <summary>The only thing the user interface talks to. Nothing here throws on a wrong request; it answers with a reason.</summary>
    public sealed partial class GameSession
    {
        public GameState State { get; private set; }
        public BattleSim Battle { get; private set; }
        public StageId BattleStage { get; private set; }
        List<Champion> fighting = new List<Champion>();

        public GameSession(GameState state) { State = state; }
        public static GameSession NewGame(ulong seed) { return new GameSession(GameState.New(seed)); }
        public string ToJson() { return State.ToJson(); }
        /// <summary>Null when the text is unusable; try the backup or start a new game.</summary>
        public static GameSession FromJson(string json) { var s = GameState.FromJson(json); return s == null ? null : new GameSession(s); }

        // ------------------------------------------------------------------ battle

        List<List<Combatant>> Foes(StageId id, double hp = 1, double atk = 1)
        {
            if (id.Mode != Mode.Arena) return Encounters.Build(id, hp, atk);
            var team = Arena.Team(State.ArenaSeeds[id.Stage], State.ArenaPoints, id.Stage); foreach (var c in team) { c.Stats.Hp *= hp; c.Stats.Atk *= atk; }
            return new List<List<Combatant>> { team };
        }

        public Combatant Fighter(Champion c) { return new Combatant { Def = c.Def, Element = c.Def.Element, Level = c.Level, Rank = c.Rank, Ascend = c.Ascend, Ups = c.Ups, Skin = State.SkinOf(c.Id), Stats = State.StatsOf(c) }; }
        /// <summary>A team ready to fight, with the leader's aura and the bond of its elements.</summary>
        List<Combatant> Line(List<Champion> team, int resolve)
        {
            var l = new List<Combatant>(); foreach (var c in team) l.Add(Fighter(c));
            Encounters.Lead(l); Bonds.Apply(l); foreach (var c in l) { c.Stats.Hp *= 1 + Balance.ResolveBonus * resolve; c.Stats.Atk *= 1 + Balance.ResolveBonus * resolve; c.Stats.Def *= 1 + Balance.ResolveBonus * 0.5 * resolve; }
            return l;
        }
        BattleSetup Setup(StageId id, List<Champion> team, ulong seed, double hp = 1, double atk = 1)
        {
            var s = new BattleSetup { Seed = seed, Team = Line(team, State.ResolveFor(id)), Waves = Foes(id, hp, atk) };
            if (id.Mode != Mode.Arena) s.Helpers = Encounters.Helpers(id);
            return s;
        }

        public StageInfo Info(StageId id)
        {
            if (!id.Valid) return null;
            var i = new StageInfo
            {
                Id = id, Name = id.Mode == Mode.Arena ? Arena.TeamName(State.ArenaSeeds[id.Stage]) : Dungeons.NameOf(id), Story = Dungeons.StoryOf(id), Background = Dungeons.BackgroundOf(id), LockReason = Unlocks.WhyStage(State, id), Cleared = State.IsCleared(id), Boss = id.IsBoss,
                Stars = id.IsCampaign ? State.Stars[(int)id.Difficulty][id.Index] : 0, RecommendedLevel = LevelOf(id), ParTurns = Dungeons.ParTurns(id), Waves = Foes(id), Resolve = State.ResolveFor(id), XpReward = ChampionXp(id), GoldReward = GoldFor(id)
            };
            if (i.LockReason == null && id.Mode == Mode.Arena && State.ArenaBeaten[id.Stage]) i.LockReason = T("You have already beaten this rival.|Bu rakibi yendin.");
            i.Open = i.LockReason == null; i.CanRepeat = WhyNoRepeat(id) == null;
            foreach (var w in i.Waves) foreach (var c in w) i.EnemyPower = Math.Max(i.EnemyPower, 0) + c.Stats.Power / i.Waves.Count;
            var mine = new List<Element>(); foreach (var c in State.TeamOf(id.Mode)) mine.Add(c.Def.Element); i.Bond = Bonds.Of(mine);
            i.TeamPower = PowerOfTeam(State.Use[(int)id.Mode], id);
            return i;
        }
        /// <summary>Power of one of the teams with aura and bond, as it would stand on that stage.</summary>
        public int PowerOfTeam(int team, StageId? at = null) { int p = 0; foreach (var c in Line(State.TeamAt(team), at.HasValue ? State.ResolveFor(at.Value) : 0)) p += c.Stats.Power; return p; }
        int LevelOf(StageId id) { return id.Mode == Mode.Arena ? Arena.Level(State.ArenaPoints, id.Stage) : Dungeons.RecommendedLevel(id); }

        public StartResult StartStage(StageId id) { return Start(id, 1, 1); }
        internal StartResult Start(StageId id, double hp, double atk)
        {
            if (Battle != null) return new StartResult { Reason = T("Finish the current battle first.|Önce süren savaşı bitir.") };
            string why = !id.Valid ? T("There is no such stage.|Böyle bir aşama yok.") : Info(id).LockReason;
            if (why != null) return new StartResult { Reason = why };
            var team = State.TeamOf(id.Mode);
            if (team.Count == 0) return new StartResult { Reason = T("Put at least one champion in your team.|Takımına en az bir şampiyon koy.") };
            fighting = team; Battle = new BattleSim(Setup(id, team, State.Rng.NextULong(), hp, atk)); BattleStage = id;
            return new StartResult { Ok = true, Battle = Battle };
        }
        /// <summary>Leaves the battle. Nothing is won and nothing is lost, except in the arena, where it counts as a defeat.</summary>
        public Result AbandonBattle()
        {
            if (Battle == null) return Result.No(T("There is no battle running.|Süren bir savaş yok."));
            if (BattleStage.Mode == Mode.Arena) State.ArenaPoints = Math.Max(0, State.ArenaPoints - Arena.LossPoints(BattleStage.Stage));
            Battle = null; return Result.Yes();
        }

        int ChampionXp(StageId id) { int l = Math.Min(LevelOf(id), Balance.MaxLevel); return id.Mode == Mode.Arena ? (int)(Balance.XpToNext(l) * 0.15) : (int)Math.Round(Balance.XpToNext(l) * (id.IsBoss ? 0.46 : 0.36) * (id.Mode == Mode.Lair ? 0.4 : id.Difficulty == Difficulty.Normal ? 1 : 0.55)); }
        int AccountXp(StageId id) { int l = Math.Min(LevelOf(id), Balance.MaxLevel); double k = 1 - 0.12 * Math.Max(0, State.Level - l - 2); return Math.Max(1, (int)Math.Round(Balance.AccountXp(l) * (id.IsBoss ? 0.30 : 0.22) * Math.Max(0.15, k))); }
        int GoldFor(StageId id) { return (int)Math.Round(Balance.Worth(LevelOf(id)) * (id.IsBoss ? 1.6 : 1) * (id.Mode == Mode.Lair && Lairs.GivesEssence(id.Dungeon) ? 0.6 : 1) * (1 + 0.15 * (int)id.Difficulty)); }

        /// <summary>Applies the outcome of the finished battle and describes it.</summary>
        public BattleResult FinishBattle()
        {
            if (Battle == null) return new BattleResult { Reason = T("There is no battle running.|Süren bir savaş yok.") };
            if (!Battle.Over) return new BattleResult { Reason = T("The battle is not over yet.|Savaş henüz bitmedi.") };
            var g = State; var b = Battle; var id = BattleStage; var st = b.Stats; var before = ReadyNames(); int level = LevelOf(id);
            var r = new BattleResult { Ok = true, Victory = b.Phase == BattlePhase.Victory, Stage = id, Stats = st, LevelBefore = g.Level, XpBefore = g.Xp };
            r.FirstClear = r.Victory && !g.IsCleared(id);
            double share = r.Victory ? (r.FirstClear ? 1.5 : 1) : 0.35 * b.Progress;
            r.Xp = Math.Max(1, (int)Math.Round(AccountXp(id) * share)); r.Gold = (int)Math.Round(GoldFor(id) * (r.FirstClear ? 2 : share));
            ReportBattle(r, b);
            var snap = b.Snapshot();
            for (int i = 0; i < fighting.Count; i++)
            {
                var c = fighting[i]; if (g.FindChampion(c.Uid) == null) continue;
                var gain = new Gain { Champion = c, LevelBefore = c.Level, XpBefore = c.Xp, Did = st.Team[i], Alive = snap.Units[i].Alive };
                gain.Xp = (int)Math.Round(ChampionXp(id) * share * Math.Max(0.1, Math.Min(2.5, 1 + 0.12 * (level - c.Level)))); GiveXp(c, gain.Xp); gain.LevelAfter = c.Level; gain.AtCap = c.AtCap; r.Team.Add(gain);
            }
            if (r.Victory) Win(r, id, level, st);
            if (r.Victory && !many) Master(r);
            if (id.Mode == Mode.Arena) FinishArena(r, id.Stage);
            else if (!r.Victory) { g.Resolve = Math.Min(Balance.MaxResolve, g.ResolveFor(id) + 1); g.ResolveStage = GameState.ResolveKey(id); }
            else if (g.ResolveFor(id) > 0) { g.Resolve = 0; g.ResolveStage = 0; }
            r.Resolve = g.ResolveFor(id);
            r.StarTexts[0] = T("Win the battle|Savaşı kazan"); r.StarTexts[1] = T("No one falls|Kimse düşmesin"); r.StarTexts[2] = T($"Win within {Dungeons.ParTurns(id)} turns|En çok {Dungeons.ParTurns(id)} hamlede kazan");
            for (int i = 0; i < Balance.StoneKinds; i++) g.Stones[i] += r.Stones[i];
            g.Medals += r.Medals; g.Books += r.Books; AddGold(r.Gold); AddShards(r.Shards); AddXp(r.Xp); r.LevelAfter = g.Level; r.XpAfter = g.Xp;
            if (++g.ShopBattles >= Shops.RestockEvery) Shops.Restock(g);
            foreach (var n in ReadyNames()) if (!before.Contains(n)) r.QuestsReady.Add(n);
            Battle = null; return r;
        }

        void Win(BattleResult r, StageId id, int level, BattleStats st)
        {
            var g = State; var rng = g.Rng;
            r.StarConditions[0] = true; r.StarConditions[1] = st.Fallen == 0; r.StarConditions[2] = st.AllyTurns <= Dungeons.ParTurns(id); foreach (var c in r.StarConditions) if (c) r.Stars++;
            double luck = 0.25 * (int)id.Difficulty;
            switch (id.Mode)
            {
                case Mode.Campaign:
                    if (!Camp.Furthest(g).HasValue) g.CampSince = 0; // the march begins with the first win
                    var stars = g.Stars[(int)id.Difficulty]; if (r.FirstClear) r.Unlocks.AddRange(Unlocks.At(id));
                    if (r.Stars > stars[id.Index]) { Report("stars", r.Stars - stars[id.Index]); stars[id.Index] = r.Stars; }
                    r.BestStars = stars[id.Index]; r.Shards = id.IsBoss ? 2 + level / 10 : rng.Chance(0.4) ? 1 : 0;
                    if (id.IsBoss || r.FirstClear || rng.Chance(0.45)) Drop(r, Item.Roll(rng, Loot.RollStars(rng, level), Loot.RollRarity(rng, level, luck, id.IsBoss), Loot.CampaignSet(rng, id.Dungeon)));
                    if (rng.Chance(0.16)) r.Stones[0]++; if (rng.Chance(id.IsBoss ? 0.05 : 0.015)) r.Stones[1]++; if (rng.Chance(id.IsBoss ? 0.05 : 0.015)) r.Stones[(int)Portal.SkyOf(Dungeons.Get(id.Dungeon).Element)]++;
                    // A creature of the place sometimes joins: food for the others, or a new friend.
                    if (rng.Chance(0.22)) { var pool = Dungeons.Get(id.Dungeon).Pool; var c = Join(pool[rng.Next(pool.Length)], Math.Min(3, 1 + level / 20)); if (c != null) r.Found.Add(c); }
                    break;
                case Mode.Tower:
                    if (r.FirstClear)
                    {
                        g.TowerBest = id.Floor; r.NewRecord = true; Quests.ReportMax(g, "tower", id.Floor); r.Shards = 3 + id.Floor / 4;
                        if (id.Floor % 5 == 0) { r.Stones[1]++; if (id.Floor % 10 == 0) r.Stones[(int)StoneId.Twin]++; if (id.Floor % 25 == 0) { r.Stones[2]++; r.Stones[(int)StoneId.Star]++; } Drop(r, Item.Roll(rng, Loot.RollStars(rng, level), Loot.RollRarity(rng, level, 0.5, true), (SetId)rng.Next(Sets.List.Count))); } else r.Stones[0]++;
                    }
                    break;
                case Mode.Lair:
                    var lair = Lairs.Get(id.Dungeon); if (r.FirstClear) { g.LairBest[id.Dungeon] = id.Stage + 1; r.Shards = 4 + id.Stage; r.Stones[id.Stage % 3 == 2 ? 1 : 0]++; }
                    if (Lairs.GivesEssence(id.Dungeon)) { r.Shards += 5 + id.Stage * 2 + rng.Next(3); if (rng.Chance(0.05 + id.Stage * 0.025)) r.Books++; }
                    else Drop(r, Item.Roll(rng, Math.Min(6, Loot.RollStars(rng, level + 3)), Loot.RollRarity(rng, level, 0.1 + id.Stage * 0.05, true), rng.Pick(lair.Sets)));
                    if (rng.Chance(0.05)) r.Stones[1]++; if (rng.Chance(0.06)) r.Stones[(int)StoneId.Twin]++;
                    break;
            }
        }
        bool many;
        void Master(BattleResult r)
        {
            r.Silk = Skins.Silk(r.Stage, r.FirstClear); AddSilk(r.Silk); int points = Skins.Points(r.Stage); var done = new HashSet<string>();
            foreach (var t in r.Team)
            {
                string id = t.Champion.Id; if (!done.Add(id)) continue;
                var had = new bool[Skins.Count + 1]; for (int i = 1; i <= Skins.Count; i++) had[i] = State.OwnsSkin(id, i);
                Report(GameState.MasteryKey(id), points); t.Mastery = points;
                for (int i = 1; i <= Skins.Count; i++) if (!had[i] && State.OwnsSkin(id, i)) { r.NewSkins.Add((t.Champion, i)); Report("skin"); }
            }
        }
        void AddSilk(int v) { State.Silk = (int)Math.Min(2000000000L, (long)State.Silk + v); }

        /// <summary>Pays for a skin with moon silk and puts it on.</summary>
        public Result BuySkin(string id, int skin)
        {
            var no = WhyNoSkin(id, skin); if (no != null) return Result.No(no);
            if (State.OwnsSkin(id, skin)) return Result.No(T("You already have this skin.|Bu kostüm zaten sende."));
            int price = Skins.Price(Fighters.Get(id), skin); if (State.Silk < price) return Result.No(T($"Not enough moon silk ({price} needed).|Yeterli ay ipeği yok ({price} gerekli)."));
            State.Silk -= price; State.Bought.TryGetValue(id, out int had); State.Bought[id] = had | 1 << (skin - 1); State.Worn[id] = skin; Report("skin"); return Result.Yes();
        }
        /// <summary>Every copy of the champion wears it. 0 = classic.</summary>
        public Result WearSkin(string id, int skin)
        {
            var no = skin == 0 ? null : WhyNoSkin(id, skin); if (no != null) return Result.No(no);
            if (Fighters.Get(id) == null || !State.OwnsSkin(id, skin)) return Result.No(T("Open this skin first.|Önce bu kostümü aç."));
            State.Worn[id] = skin; return Result.Yes();
        }
        string WhyNoSkin(string id, int skin)
        {
            if (!Skins.Exists(id, skin)) return T("There is no such skin.|Böyle bir kostüm yok.");
            return State.Champions.Exists(c => c.Id == id) ? null : T("You do not have this champion.|Bu şampiyon sende yok.");
        }

        void FinishArena(BattleResult r, int slot)
        {
            var g = State; int was = g.ArenaPoints;
            if (r.Victory) { g.ArenaPoints = Math.Min(Arena.MaxPoints, was + Arena.WinPoints(slot)); r.Medals = Arena.Medals(was, slot); g.ArenaBeaten[slot] = true; }
            else g.ArenaPoints = Math.Max(0, was - Arena.LossPoints(slot));
            r.Points = g.ArenaPoints - was;
            if (Arena.League(g.ArenaPoints) > Arena.League(was) && !g.Claimed.Contains("league" + Arena.League(g.ArenaPoints))) { int l = Arena.League(g.ArenaPoints); g.Claimed.Add("league" + l); r.Stones[1] += l; if (l >= 3) r.Stones[2]++; r.Unlocks.Add(T("You reached the |") + Arena.LeagueName(g.ArenaPoints) + T("|'e yükseldin")); }
            if (Array.TrueForAll(g.ArenaBeaten, x => x)) g.NewOpponents();
        }
        public int ArenaRefreshCost { get { return (int)Math.Round(Balance.Worth(State.Level) * 0.5); } }
        public Result RefreshArena()
        {
            if (Busy(out var no)) return no;
            if (!Unlocks.HasArena(State)) return Result.No(Unlocks.WhyStage(State, StageId.Arena(0)));
            if (!Pay(ArenaRefreshCost, out no)) return no;
            State.NewOpponents(); return Result.Yes();
        }

        void ReportBattle(BattleResult r, BattleSim b)
        {
            var g = State; var st = b.Stats;
            if (r.Victory)
            {
                Report("win"); if (st.DamageTaken == 0) Report("flawless"); if (st.Fallen == 0) Report("whole");
                if (r.Stage.IsCampaign) Report(Quests.ClearKey(r.Stage)); if (r.Stage.Mode == Mode.Lair) Report("lair"); if (r.Stage.Mode == Mode.Arena) Report("arena");
            }
            foreach (var k in st.Kills) { Report("kill"); Report("kill." + k.Def.Id); Report("kill.el." + Elements.Id(k.Element)); if (k.Def.Boss) Report("kill.boss"); }
            foreach (var k in st.Reactions) { var key = "react." + Reactions.Get(k.Key).Key; if (g.Counter(key) == 0) Report("reactions"); Report(key, k.Value); Report("react", k.Value); }
            Report("crit", st.Crits); Report("skill", st.SkillsUsed); Report("damage", st.DamageDealt); Report("healing", st.Healing);
        }

        // ------------------------------------------------------------------ repeating

        public const int MaxRepeat = 10;
        string WhyNoRepeat(StageId id)
        {
            if (id.IsCampaign) return State.Stars[(int)id.Difficulty][id.Index] == 3 ? null : T("Clear the stage with 3 stars to run it many times.|Çoklu savaş için aşamayı 3 yıldızla tamamla.");
            if (id.Mode == Mode.Lair) return State.IsCleared(id) ? null : T("Clear the stage once to run it many times.|Çoklu savaş için kademeyi bir kez geç.");
            return T("Multi-battle is not available here.|Burada çoklu savaş yok.");
        }
        /// <summary>Fights a mastered stage several times on automatic. Every fight is really played out.</summary>
        public MultiResult Repeat(StageId id, int count)
        {
            var r = new MultiResult(); if (Busy(out var no)) { r.Reason = no.Reason; return r; }
            r.Reason = !id.Valid ? T("There is no such stage.|Böyle bir aşama yok.") : Unlocks.WhyStage(State, id) ?? WhyNoRepeat(id); if (r.Reason != null) return r;
            for (int i = 0; i < Math.Min(count, MaxRepeat) && r.Stopped == null; i++)
            {
                var s = StartStage(id); if (!s.Ok) { r.Stopped = s.Reason; break; }
                s.Battle.RunAuto(); many = true; BattleResult x; try { x = FinishBattle(); } finally { many = false; } r.Fights++; if (x.Victory) r.Wins++;
                r.Gold += x.Gold; r.Shards += x.Shards; r.Books += x.Books; r.Sold += x.AutoSold; for (int k = 0; k < Balance.StoneKinds; k++) r.Stones[k] += x.Stones[k]; r.Items.AddRange(x.Items); r.Found.AddRange(x.Found);
                foreach (var t in x.Team) { var had = r.Team.Find(y => y.Champion == t.Champion); if (had == null) r.Team.Add(t); else { had.Xp += t.Xp; had.LevelAfter = t.LevelAfter; had.AtCap = t.AtCap; } }
                if (!x.Victory) r.Stopped = T("The team was defeated.|Takım yenildi."); else if (State.Items.Count >= Balance.InventoryCap) r.Stopped = T("The bag is full.|Çanta doldu.");
            }
            r.Ok = r.Fights > 0; return r;
        }

        // ------------------------------------------------------------------ helpers

        void Drop(BattleResult r, Item it)
        {
            Report("find"); Report("find." + (int)it.Rarity);
            if (GiveItem(it)) r.Items.Add(it); else { r.AutoSold++; r.Gold += it.SellGold; }
        }
        bool GiveItem(Item it) { if (State.Items.Count >= Balance.InventoryCap) return false; it.Uid = State.NextUid++; State.Items.Add(it); return true; }
        Champion Join(string id, int rank)
        {
            if (State.Champions.Count >= Balance.RosterCap) return null;
            var c = State.Add(id, rank); Quests.Met(State, c.Def); return c;
        }
        void Report(string key, long amount = 1) { Quests.Report(State, key, amount); }
        void AddGold(int v) { State.Gold = (int)Math.Min(2000000000L, (long)State.Gold + v); Report("gold", v); }
        void AddShards(int v) { State.Shards = (int)Math.Min(2000000000L, (long)State.Shards + v); }
        bool Pay(long gold, out Result no)
        {
            no = State.Gold < gold ? Result.No(T($"Not enough gold ({Names.Big(gold)} needed).|Yeterli altın yok ({Names.Big(gold)} gerekli).")) : null; if (no != null) return false;
            State.Gold -= (int)gold; return true;
        }
        int AddXp(long xp)
        {
            var g = State; int ups = 0; if (g.Level >= Balance.MaxLevel) return 0;
            g.Xp += xp;
            while (g.Level < Balance.MaxLevel && g.Xp >= Balance.AccountXp(g.Level)) { g.Xp -= Balance.AccountXp(g.Level); g.Level++; ups++; AddGold((int)(Balance.Worth(g.Level) * 1.5)); g.Stones[0]++; if (g.Level % 5 == 0) g.Stones[1]++; if (g.Level % 10 == 5) g.Stones[g.Level % 20 == 5 ? (int)StoneId.Sun : (int)StoneId.Moon]++; if (g.Level % 20 == 0) g.Stones[2]++; }
            if (g.Level >= Balance.MaxLevel) g.Xp = 0;
            Quests.ReportMax(g, "level", g.Level); return ups;
        }
        static int GiveXp(Champion c, long xp)
        {
            int ups = 0; if (c.AtCap) { c.Xp = 0; return 0; }
            c.Xp += xp; while (!c.AtCap && c.Xp >= Balance.XpToNext(c.Level)) { c.Xp -= Balance.XpToNext(c.Level); c.Level++; ups++; }
            if (c.AtCap) c.Xp = 0; return ups;
        }
        bool Busy(out Result no) { no = Battle != null ? Result.No(T("Not possible during a battle.|Savaş sürerken yapılamaz.")) : null; return no != null; }

        // ------------------------------------------------------------------ team

        /// <summary>Changes the team this mode fights with.</summary>
        public Result SetTeam(Mode mode, int place, int uid) { return mode < 0 || (int)mode > 3 ? Result.No(T("There is no such place.|Böyle bir yer yok.")) : SetPlace(State.Use[(int)mode], place, uid); }
        /// <summary>Puts a champion on a place (0 leads) of a team. Uid 0 clears it. If it already stands elsewhere the two swap. A team that no mode uses may become empty.</summary>
        public Result SetPlace(int team, int place, int uid)
        {
            if (Busy(out var no)) return no;
            if (team < 0 || team >= State.Teams.Length || place < 0 || place > 3) return Result.No(T("There is no such place.|Böyle bir yer yok."));
            var t = State.Teams[team];
            if (uid == 0) { if (State.InUse(team) && State.TeamAt(team).Count <= 1 && t[place] != 0) return Result.No(T("At least one champion must stay in the team.|Takımda en az bir şampiyon kalmalı.")); t[place] = 0; return Result.Yes(); }
            if (State.FindChampion(uid) == null) return Result.No(T("There is no such champion.|Böyle bir şampiyon yok."));
            int at = Array.IndexOf(t, uid); if (at >= 0) t[at] = t[place]; else foreach (var u in t) if (u != 0 && u != t[place] && State.FindChampion(u)?.Id == State.FindChampion(uid).Id) return Result.No(T("A team can hold each champion only once.|Aynı şampiyondan takımda bir tane olabilir."));
            t[place] = uid; return Result.Yes();
        }
        /// <summary>From now on this mode fights with that team.</summary>
        public Result UseTeam(Mode mode, int team)
        {
            if (Busy(out var no)) return no;
            if (mode < 0 || (int)mode > 3 || team < 0 || team >= State.Teams.Length) return Result.No(T("There is no such team.|Böyle bir takım yok."));
            if (State.TeamAt(team).Count == 0) return Result.No(T("This team is empty. Put a champion in it first.|Bu takım boş. Önce bir şampiyon ekle."));
            State.Use[(int)mode] = team; return Result.Yes();
        }

        // ------------------------------------------------------------------ champions

        public Result SetChampionLocked(int uid, bool locked) { var c = State.FindChampion(uid); if (c == null) return Result.No(T("There is no such champion.|Böyle bir şampiyon yok.")); c.Locked = locked; return Result.Yes(); }

        List<Champion> Food(Champion target, IReadOnlyList<int> uids, int minRank, out string why)
        {
            var l = new List<Champion>(); why = null;
            foreach (var u in uids)
            {
                var c = State.FindChampion(u);
                if (c == null || c == target || l.Contains(c)) { why = T("Invalid sacrifice.|Geçersiz kurban."); return null; }
                if (c.Locked) { why = c.Def.Name + T(" is locked.| kilitli."); return null; }
                if (c.Rank < minRank) { why = T($"Sacrifices need at least {minRank} stars.|Kurbanlar en az {minRank} yıldızlı olmalı."); return null; }
                l.Add(c);
            }
            return l;
        }
        // Gear of a champion that leaves goes back to the bag; empty places in teams stay empty, but no team is left without anyone.
        void Leave(Champion c)
        {
            State.Champions.Remove(c); Report("fed");
            for (int n = 0; n < State.Teams.Length; n++) { var t = State.Teams[n]; for (int i = 0; i < 4; i++) if (t[i] == c.Uid) t[i] = 0; if (State.InUse(n) && State.TeamAt(n).Count == 0) t[0] = State.Champions[0].Uid; }
        }
        public int FeedXp(Champion target, IReadOnlyList<int> uids) { int x = 0; foreach (var u in uids) { var c = State.FindChampion(u); if (c != null) x += FeedXp(target, c); } return x; }
        public static int FeedXp(Champion target, Champion food) { return (int)(food.FoodXp * FeedBonus(target, food)); }
        /// <summary>Own copies teach the most, then champions of the same element.</summary>
        public static double FeedBonus(Champion target, Champion food) { return food.Id == target.Id ? Balance.FeedTwin : food.Def.Element == target.Def.Element ? Balance.FeedKin : 1; }
        /// <summary>Sends champions to the tavern: experience for the target, and a skill upgrade for every twin.</summary>
        public FeedResult Feed(int uid, IReadOnlyList<int> uids)
        {
            var r = new FeedResult(); if (Busy(out var no)) { r.Reason = no.Reason; return r; }
            var t = State.FindChampion(uid); if (t == null) { r.Reason = T("There is no such champion.|Böyle bir şampiyon yok."); return r; }
            if (uids == null || uids.Count == 0) { r.Reason = T("Choose who to sacrifice first.|Önce kurban seç."); return r; }
            var food = Food(t, uids, 1, out r.Reason); if (food == null) return r;
            bool twin = food.Exists(x => x.Id == t.Id) && t.Ups < Balance.MaxSkillUps;
            if (t.AtCap && !twin) { r.Reason = t.Rank < Balance.MaxRank ? T("At the level cap. Rank up first.|Seviye sınırında. Önce rütbesini yükselt.") : T("This champion is at the highest level.|Bu şampiyon en yüksek seviyede."); return r; }
            r.Xp = FeedXp(t, uids);
            foreach (var c in food) { if (c.Id == t.Id && t.Ups < Balance.MaxSkillUps) { t.Ups++; r.SkillUps++; Report("skillup"); } Leave(c); }
            r.LevelsGained = GiveXp(t, r.Xp); r.Ok = true; return r;
        }
        /// <summary>Null when the rank can be raised as soon as the food is there.</summary>
        public string WhyNoRank(Champion c)
        { return c.Rank >= Balance.MaxRank ? T("At the highest rank.|En yüksek rütbede.") : !c.AtCap ? T($"Must reach level {c.Cap} first.|Önce {c.Cap}. seviyeye ulaşmalı.") : State.Gold < Balance.RankUpGold(c.Rank) ? T($"Not enough gold ({Names.Big(Balance.RankUpGold(c.Rank))} needed).|Yeterli altın yok ({Names.Big(Balance.RankUpGold(c.Rank))} gerekli).") : null; }
        public Result RankUp(int uid, IReadOnlyList<int> uids)
        {
            if (Busy(out var no)) return no;
            var c = State.FindChampion(uid); if (c == null) return Result.No(T("There is no such champion.|Böyle bir şampiyon yok."));
            string why = WhyNoRank(c); if (why != null) return Result.No(why);
            int need = Balance.RankUpFood(c.Rank); if (uids == null || uids.Count != need) return Result.No(T($"{need} sacrifices needed.|{need} kurban gerekli."));
            var food = Food(c, uids, Balance.FoodRank(c.Rank), out why); if (food == null) return Result.No(why);
            Pay(Balance.RankUpGold(c.Rank), out _); foreach (var f in food) { if (f.Id == c.Id && c.Ups < Balance.MaxSkillUps) { c.Ups++; Report("skillup"); } Leave(f); }
            c.Rank++; c.Xp = 0; Report("rankup"); Quests.ReportMax(State, "rank", c.Rank); return Result.Yes();
        }
        public Result Ascend(int uid)
        {
            if (Busy(out var no)) return no;
            var c = State.FindChampion(uid); if (c == null) return Result.No(T("There is no such champion.|Böyle bir şampiyon yok."));
            if (c.Ascend >= Balance.MaxAscend) return Result.No(T("Fully ascended.|Uyanışı tamamlandı."));
            if (c.Ascend >= c.Rank) return Result.No(T("Ascension cannot pass the rank.|Uyanış, rütbeyi geçemez."));
            int cost = Balance.AscendCost(c.Ascend); if (State.Shards < cost) return Result.No(T($"Not enough essence ({cost} needed).|Yeterli öz yok ({cost} gerekli)."));
            State.Shards -= cost; c.Ascend++; Report("ascend"); Quests.ReportMax(State, "ascend.max", c.Ascend); return Result.Yes();
        }
        public Result UseBook(int uid)
        {
            if (Busy(out var no)) return no;
            var c = State.FindChampion(uid); if (c == null) return Result.No(T("There is no such champion.|Böyle bir şampiyon yok."));
            if (c.Ups >= Balance.MaxSkillUps) return Result.No(T("Skills are at the highest level.|Yetenekleri en yüksek kademede."));
            if (State.Books < 1) return Result.No(T("You have no skill book.|Yetenek kitabın yok."));
            State.Books--; c.Ups++; Report("skillup"); return Result.Yes();
        }

        /// <summary>Opens the portal.</summary>
        public SummonResult Summon(StoneId stone, int count = 1)
        {
            var r = new SummonResult(); if (Busy(out var no)) { r.Reason = no.Reason; return r; }
            if (stone < 0 || (int)stone >= Balance.StoneKinds || count < 1 || count > 10) { r.Reason = T("Invalid summon.|Geçersiz çağrı."); return r; }
            if (State.Stones[(int)stone] < count) { r.Reason = T($"You need more of this: {Names.Of(stone)}.|Yeterli {Names.Of(stone)} yok."); return r; }
            if (State.Champions.Count + count > Balance.RosterCap) { r.Reason = T("The barracks are full. Use some champions for training first.|Kışla dolu. Önce birkaç şampiyonu eğitimde kullan."); return r; }
            State.Stones[(int)stone] -= count;
            for (int i = 0; i < count; i++)
            {
                var d = Portal.Roll(State, stone); r.Fresh.Add(State.Counter("met." + d.Id) == 0);
                r.Champions.Add(Join(d.Id, Portal.FirstRank(d.Rarity))); Report("summon"); Report("summon." + (int)d.Rarity);
            }
            r.Ok = true; return r;
        }

        // ------------------------------------------------------------------ equipment

        /// <summary>Puts an item on a champion; if somebody else wears it, it moves over.</summary>
        public Result Equip(int champion, int item)
        {
            if (Busy(out var no)) return no;
            var c = State.FindChampion(champion); var it = State.Find(item);
            if (c == null) return Result.No(T("There is no such champion.|Böyle bir şampiyon yok.")); if (it == null) return Result.No(T("There is no such gear.|Böyle bir ekipman yok."));
            var owner = State.OwnerOf(it); if (owner == c) return Result.No(T("This gear is already equipped.|Bu ekipman zaten kuşanılı."));
            if (owner != null) owner.Gear[(int)it.Slot] = 0; c.Gear[(int)it.Slot] = item; Wore(1); return Result.Yes();
        }
        void Wore(int pieces) { Report("equip", pieces); int full = 0; foreach (var c in State.Champions) if (Array.TrueForAll(c.Gear, x => x != 0)) full++; Quests.ReportMax(State, "worn.full", full); }
        public Result Unequip(int champion, GearSlot slot)
        {
            if (Busy(out var no)) return no;
            var c = State.FindChampion(champion); if (c == null || slot < 0 || (int)slot > 5 || c.Gear[(int)slot] == 0) return Result.No(T("This slot is already empty.|Bu yuva zaten boş."));
            c.Gear[(int)slot] = 0; return Result.Yes();
        }
        public Result SetLocked(int uid, bool locked) { var it = State.Find(uid); if (it == null) return Result.No(T("There is no such gear.|Böyle bir ekipman yok.")); it.Locked = locked; return Result.Yes(); }
        public SellResult Sell(int uid)
        {
            var r = new SellResult(); if (Busy(out var no)) { r.Reason = no.Reason; return r; }
            var it = State.Find(uid); if (it == null) { r.Reason = T("There is no such gear.|Böyle bir ekipman yok."); return r; }
            if (State.OwnerOf(it) != null) { r.Reason = T("Equipped gear cannot be sold.|Kuşanılı ekipman satılamaz."); return r; } if (it.Locked) { r.Reason = T("Locked gear cannot be sold.|Kilitli ekipman satılamaz."); return r; }
            Sell(it, r); r.Ok = true; return r;
        }
        /// <summary>Sells every free, unlocked item up to a rarity.</summary>
        public SellResult SellAll(Rarity upTo)
        {
            var r = new SellResult(); if (Busy(out var no)) { r.Reason = no.Reason; return r; }
            foreach (var it in State.Items.ToArray()) if (it.Rarity <= upTo && !it.Locked && State.OwnerOf(it) == null) Sell(it, r);
            r.Ok = r.Count > 0; if (!r.Ok) r.Reason = T("There is no gear to sell.|Satılacak uygun ekipman yok."); return r;
        }
        void Sell(Item it, SellResult r) { State.Items.Remove(it); r.Count++; r.Gold += it.SellGold; AddGold(it.SellGold); Report("sell"); }

        /// <summary>Numbers of a champion as if it wore this item. Nothing changes.</summary>
        public Stats Preview(Champion c, Item it) { var l = new List<Item> { it }; for (int i = 0; i < 6; i++) if (i != (int)it.Slot) { var x = State.Find(c.Gear[i]); if (x != null) l.Add(x); } return GameState.StatsWith(c, l); }

        // ------------------------------------------------------------------ shop

        /// <summary>Index into State.Shop.</summary>
        public Result BuyItem(int index)
        {
            if (Busy(out var no)) return no;
            if (index < 0 || index >= State.Shop.Count) return Result.No(T("This item is sold.|Bu ürün satıldı."));
            var it = State.Shop[index]; if (State.Items.Count >= Balance.InventoryCap) return Result.No(T("The bag is full. Sell some gear first.|Çanta dolu. Önce birkaç ekipman sat.")); if (!Pay(it.Price, out no)) return no;
            GiveItem(it); State.Shop.RemoveAt(index); Report("find." + (int)it.Rarity); return Result.Yes();
        }
        public Result BuyWare(Ware w)
        {
            if (Busy(out var no)) return no;
            if (w < 0 || (int)w >= Shops.Wares) return Result.No(T("There is no such item.|Böyle bir ürün yok."));
            int medals = Shops.Medals(w); if (State.Medals < medals) return Result.No(T($"Not enough medals ({medals} needed).|Yeterli madalya yok ({medals} gerekli).")); if (!Pay(Shops.Gold(State, w), out no)) return no;
            State.Medals -= medals; if (Shops.StoneOf(w) is StoneId stone) State.Stones[(int)stone]++; else if (w == Ware.Book) State.Books++; else AddShards(20);
            return Result.Yes();
        }
        public Result RefreshShop() { if (Busy(out var no)) return no; if (!Pay(Shops.RefreshCost(State), out no)) return no; Shops.Restock(State); return Result.Yes(); }

        // ------------------------------------------------------------------ quests

        public QuestView MainQuest { get { return Quests.MainView(State); } }
        public IReadOnlyList<QuestView> MainQuests { get { var l = new List<QuestView>(); for (int i = 0; i < Quests.Main.Count; i++) l.Add(Quests.MainView(State, i)); return l; } }
        public IReadOnlyList<QuestView> Bounties { get { var l = new List<QuestView>(); for (int i = 0; i < State.Bounties.Count; i++) l.Add(Quests.View(State, i)); return l; } }
        public IReadOnlyList<QuestView> Achievements { get { var l = new List<QuestView>(); foreach (var q in Quests.Achievements) l.Add(Quests.AchievementView(State, q)); return l; } }

        public ClaimResult ClaimMain()
        {
            if (Busy(out var no)) return new ClaimResult { Reason = no.Reason };
            var q = MainQuest;
            if (q == null) return new ClaimResult { Reason = T("The main quests are complete.|Ana görevler tamamlandı.") };
            if (q.State != QuestState.Ready) return new ClaimResult { Reason = T("The quest is not complete yet.|Görev henüz tamamlanmadı.") };
            Quests.NextMain(State);
            return Pay(q.Reward);
        }
        public ClaimResult ClaimBounty(int slot)
        {
            if (Busy(out var no)) return new ClaimResult { Reason = no.Reason };
            if (slot < 0 || slot >= State.Bounties.Count) return new ClaimResult { Reason = T("There is no such bounty.|Böyle bir ilan yok.") };
            var q = Quests.View(State, slot);
            if (q.State != QuestState.Ready) return new ClaimResult { Reason = T("The bounty is not complete yet.|İlan henüz tamamlanmadı.") };
            Report("bounty");
            var r = Pay(q.Reward);
            Quests.ReplaceBounty(State, slot);
            return r;
        }
        public Result RerollBounty(int slot)
        {
            if (Busy(out var no)) return no;
            if (slot < 0 || slot >= State.Bounties.Count) return Result.No(T("There is no such bounty.|Böyle bir ilan yok."));
            int cost = Quests.RerollCost(State);
            if (State.Gold < cost) return Result.No(T($"Not enough gold ({cost} needed).|Yeterli altın yok ({cost} gerekli)."));
            State.Gold -= cost; Quests.ReplaceBounty(State, slot);
            return Result.Yes();
        }
        public ClaimResult ClaimAchievement(string id)
        {
            if (Busy(out var no)) return new ClaimResult { Reason = no.Reason };
            foreach (var q in Quests.Achievements)
            {
                if (q.Id != id) continue;
                var v = Quests.AchievementView(State, q);
                if (v.State == QuestState.Claimed) return new ClaimResult { Reason = T("This reward is already claimed.|Bu ödül zaten alındı.") };
                if (v.State != QuestState.Ready) return new ClaimResult { Reason = T("The achievement is not complete yet.|Başarım henüz tamamlanmadı.") };
                State.Claimed.Add(id);
                return Pay(q.Reward);
            }
            return new ClaimResult { Reason = T("There is no such achievement.|Böyle bir başarım yok.") };
        }

        public static readonly int[] StarTiers = { 5, 10, 15 };
        public int DungeonStars(int dungeon, Difficulty d) { int n = 0; for (int i = 0; i < 5; i++) n += State.Stars[(int)d][dungeon * 5 + i]; return n; }
        public Reward StarChestReward(int dungeon, Difficulty d, int tier)
        {
            int lvl = Dungeons.RecommendedLevel(new StageId(dungeon, 4, d));
            return new Reward { Gold = (int)Math.Round((2 + 1.5 * tier) * Balance.Worth(lvl)), Shards = 4 + 4 * tier + dungeon / 2 + 4 * (int)d, Stones = ChestStones(dungeon, d, tier), Books = tier == 2 ? 1 : 0, Gear = tier == 2 ? (Rarity?)(dungeon < 3 && d == Difficulty.Normal ? Rarity.Rare : Rarity.Epic) : null };
        }
        static int[] ChestStones(int dungeon, Difficulty d, int tier) { var s = new int[Balance.StoneKinds]; if (tier == 0) s[0] = 1; else if (tier == 1) { s[1] = 1 + (int)d; if (dungeon % 3 == 2) s[(int)Portal.SkyOf(Dungeons.Get(dungeon).Element)] = 1; } else if (dungeon == Dungeons.Count - 1) s[(int)StoneId.Star] = 1 + (int)d; return s; }
        public ClaimResult ClaimStarChest(int dungeon, Difficulty d, int tier)
        {
            if (Busy(out var no)) return new ClaimResult { Reason = no.Reason };
            if (dungeon < 0 || dungeon >= Dungeons.Count || d < 0 || (int)d > 2 || tier < 0 || tier > 2) return new ClaimResult { Reason = T("There is no such chest.|Böyle bir sandık yok.") };
            int at = (int)d * 10 + dungeon;
            if ((State.StarChests[at] & (1 << tier)) != 0) return new ClaimResult { Reason = T("This chest is already open.|Bu sandık zaten açıldı.") };
            if (DungeonStars(dungeon, d) < StarTiers[tier]) return new ClaimResult { Reason = T($"{StarTiers[tier]} stars needed.|{StarTiers[tier]} yıldız gerekli.") };
            State.StarChests[at] |= 1 << tier;
            return Pay(StarChestReward(dungeon, d, tier));
        }

        /// <summary>Takes every reward that is waiting: main quests, bounties, achievements and star chests.</summary>
        public ClaimAllResult ClaimAll()
        {
            var r = new ClaimAllResult(); if (Busy(out var no)) { r.Reason = no.Reason; return r; }
            bool Take(ClaimResult x) { if (!x.Ok) return false; r.Count++; r.LevelsGained += x.LevelsGained; r.Total.Add(x.Reward); if (x.Item != null) r.Items.Add(x.Item); return true; }
            // A reward can finish the next quest (a level, some gold), so look again until nothing is left.
            for (int had = -1; had != r.Count && r.Count < 500;)
            {
                had = r.Count;
                while (MainQuest != null && MainQuest.State == QuestState.Ready && Take(ClaimMain())) { }
                for (int i = 0; i < State.Bounties.Count; i++) if (Quests.View(State, i).State == QuestState.Ready) Take(ClaimBounty(i));
                foreach (var a in Achievements) if (a.State == QuestState.Ready) Take(ClaimAchievement(a.Id));
                for (int d = 0; d < 3; d++) for (int i = 0; i < Dungeons.Count; i++) for (int t = 0; t < 3; t++) if (ChestReady(i, (Difficulty)d, t)) Take(ClaimStarChest(i, (Difficulty)d, t));
            }
            r.Ok = r.Count > 0; if (!r.Ok) r.Reason = T("There is no reward to claim yet.|Henüz alınacak ödül yok."); return r;
        }
        bool ChestReady(int dungeon, Difficulty d, int tier) { return (State.StarChests[(int)d * 10 + dungeon] & (1 << tier)) == 0 && DungeonStars(dungeon, d) >= StarTiers[tier]; }

        ClaimResult Pay(Reward w)
        {
            var r = new ClaimResult { Ok = true, Reward = w };
            AddGold(w.Gold); AddShards(w.Shards);
            for (int i = 0; i < Balance.StoneKinds; i++) State.Stones[i] += w.Stones[i];
            State.Medals += w.Medals; State.Books += w.Books; AddSilk(w.Silk);
            if (w.Gear.HasValue)
            {
                var it = Item.Roll(State.Rng, Loot.RollStars(State.Rng, State.Level), w.Gear.Value, (SetId)State.Rng.Next(Sets.List.Count));
                Report("find." + (int)it.Rarity);
                if (GiveItem(it)) r.Item = it; else AddGold(it.SellGold);
            }
            r.LevelsGained = AddXp(w.Xp);
            return r;
        }

        /// <summary>Number of rewards waiting, for the badge on the quest button.</summary>
        public int ClaimableCount
        {
            get
            {
                int n = ReadyNames().Count;
                for (int d = 0; d < 3; d++) for (int i = 0; i < Dungeons.Count; i++) for (int t = 0; t < 3; t++) if (ChestReady(i, (Difficulty)d, t)) n++;
                return n;
            }
        }
        List<string> ReadyNames()
        {
            var l = new List<string>();
            var m = MainQuest; if (m != null && m.State == QuestState.Ready) l.Add(m.Name);
            foreach (var b in Bounties) if (b.State == QuestState.Ready) l.Add(b.Name);
            foreach (var a in Achievements) if (a.State == QuestState.Ready) l.Add(a.Name);
            return l;
        }
    }
}

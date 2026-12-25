using System;
using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    /// <summary>What waits in the camp chest at a moment.</summary>
    public sealed class CampView
    {
        /// <summary>False until the first stage is won: nobody marches yet.</summary>
        public bool Open;
        public long Seconds; public int Gold, Xp, Shards, Gear; public int[] Stones = new int[Balance.StoneKinds];
        /// <summary>How full the chest is, 0..1.</summary>
        public double Full { get { return (double)Seconds / Camp.Longest; } }
        public bool Any { get { return Open && Seconds >= 60; } }
        /// <summary>The quick march of today is still unused.</summary>
        public bool QuickReady;
    }
    public sealed class CampResult : Result
    {
        public int Gold, Xp, Shards, Sold; public int[] Stones = new int[Balance.StoneKinds]; public List<Item> Items = new List<Item>(); public List<Gain> Team = new List<Gain>();
    }

    /// <summary>The team keeps marching while the game is closed. The chest fills for half a day, with spoils of the furthest stage won.</summary>
    public static class Camp
    {
        public const long Hour = 3600, Longest = 12 * Hour, Quick = 2 * Hour;
        // One piece per so many hours; what is left over counts towards the next piece.
        const long GearEvery = 3 * Hour, GreenEvery = 4 * Hour, AncientEvery = 24 * Hour, EssenceEvery = Hour + Hour / 2;

        /// <summary>The furthest campaign stage won, or null.</summary>
        public static StageId? Furthest(GameState g)
        {
            for (int d = 2; d >= 0; d--) for (int i = Dungeons.StageCount - 1; i >= 0; i--) if (g.Stars[d][i] > 0) return new StageId(i / 5, i % 5, (Difficulty)d);
            return null;
        }
        /// <summary>Spoils of a march of so many seconds, after all the marches before it.</summary>
        internal static CampView Spoils(GameState g, long seconds)
        {
            var far = Furthest(g); var v = new CampView { Open = far.HasValue, Seconds = far.HasValue ? seconds : 0 }; if (!v.Open || seconds <= 0) return v;
            int level = Math.Min(Balance.MaxLevel, Dungeons.RecommendedLevel(far.Value)); double hours = (double)seconds / Hour; long was = g.CampMarched, now = was + seconds;
            int Count(long every) { return (int)(now / every - was / every); }
            v.Gold = (int)(Balance.Worth(level) * Balance.CampGold * hours); v.Xp = (int)(Balance.XpToNext(level) * Balance.CampXp * hours);
            v.Shards = Count(EssenceEvery); v.Gear = Count(GearEvery); v.Stones[0] = Count(GreenEvery); v.Stones[1] = Count(AncientEvery); return v;
        }
    }

    public sealed partial class GameSession
    {
        /// <summary>Looks into the chest. The time comes from outside in seconds, so the rules stay testable; a clock that was turned back only starts the march again.</summary>
        public CampView CampAt(long now)
        {
            var g = State; if (g.CampSince <= 0 || g.CampSince > now || !Camp.Furthest(g).HasValue) g.CampSince = now;
            var v = Camp.Spoils(g, Math.Min(Camp.Longest, now - g.CampSince)); v.QuickReady = v.Open && now / (24 * Camp.Hour) > g.CampQuickDay; return v;
        }
        public CampResult ClaimCamp(long now)
        {
            if (Busy(out var no)) return new CampResult { Reason = no.Reason };
            var v = CampAt(now); if (!v.Any) return new CampResult { Reason = v.Open ? T("The chest is still empty. Come back in a while.|Sandık henüz boş. Biraz sonra uğra.") : T("Win a campaign stage first.|Önce bir sefer aşaması kazan.") };
            State.CampSince = now; return Take(v);
        }
        /// <summary>Two hours of spoils at once, once a day.</summary>
        public CampResult QuickMarch(long now)
        {
            if (Busy(out var no)) return new CampResult { Reason = no.Reason };
            var v = CampAt(now); if (!v.QuickReady) return new CampResult { Reason = v.Open ? T("The quick march is ready again tomorrow.|Hızlı yürüyüş yarın yeniden hazır olur.") : T("Win a campaign stage first.|Önce bir sefer aşaması kazan.") };
            State.CampQuickDay = now / (24 * Camp.Hour); return Take(Camp.Spoils(State, Camp.Quick));
        }
        CampResult Take(CampView v)
        {
            var g = State; var r = new CampResult { Ok = true, Gold = v.Gold, Xp = v.Xp, Shards = v.Shards, Stones = v.Stones }; var far = Camp.Furthest(g).Value; int level = Dungeons.RecommendedLevel(far);
            g.CampMarched += v.Seconds; Report("camp");
            for (int i = 0; i < v.Gear; i++)
            {
                var it = Item.Roll(g.Rng, Loot.RollStars(g.Rng, level), Loot.RollRarity(g.Rng, level, 0, false), Loot.CampaignSet(g.Rng, far.Dungeon)); Report("find"); Report("find." + (int)it.Rarity);
                if (GiveItem(it)) r.Items.Add(it); else { r.Sold++; r.Gold += it.SellGold; }
            }
            AddGold(r.Gold); AddShards(r.Shards); for (int i = 0; i < Balance.StoneKinds; i++) g.Stones[i] += r.Stones[i];
            foreach (var c in g.TeamOf(Mode.Campaign)) { var t = new Gain { Champion = c, LevelBefore = c.Level, XpBefore = c.Xp, Xp = r.Xp, Alive = true }; GiveXp(c, r.Xp); t.LevelAfter = c.Level; t.AtCap = c.AtCap; r.Team.Add(t); }
            return r;
        }
    }

    /// <summary>Champions of one element fight better side by side. Mixing elements brings reactions instead: a choice, not a rule.</summary>
    public static class Bonds
    {
        /// <summary>Extra health and attack for the whole team.</summary>
        public static double Of(IEnumerable<Element> team)
        {
            var n = new int[Elements.Count]; foreach (var e in team) n[(int)e]++; Array.Sort(n); int a = n[n.Length - 1], b = n[n.Length - 2];
            return a >= 4 ? 0.15 : a == 3 ? 0.10 : a == 2 && b == 2 ? 0.08 : a == 2 ? 0.04 : 0;
        }
        public static double Of(List<Combatant> team) { var l = new List<Element>(); foreach (var c in team) l.Add(c.Def.Element); return Of(l); }
        public static void Apply(List<Combatant> team) { double k = 1 + Of(team); foreach (var c in team) { c.Stats.Hp *= k; c.Stats.Atk *= k; } }
        public const string Rule = "Champions of the same element form a bond that gives the whole team health and attack: a pair 4%, two pairs 8%, three 10%, four 15%.|Aynı elementten şampiyonlar bağ kurar; bütün takım can ve saldırı kazanır: bir çift %4, iki çift %8, üçlü %10, dörtlü %15.";
    }
}

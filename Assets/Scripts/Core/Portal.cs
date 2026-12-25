using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    /// <summary>Summoning. The chances are shown to the player, and bad luck has an end.</summary>
    public static class Portal
    {
        // Green, Ancient, Sacred, Sun, Moon, Twin, Star
        static readonly double[][] Chances =
        {
            new[] { 70.0, 26, 4, 0, 0 }, new[] { 0.0, 0, 82, 15.5, 2.5 }, new[] { 0.0, 0, 0, 88, 12 }, new[] { 0.0, 0, 79, 18, 3 }, new[] { 0.0, 0, 79, 18, 3 }, new[] { 20.0, 30, 34, 13, 3 }, new[] { 0.0, 0, 50, 40, 10 }
        };
        /// <summary>At the latest this many summons bring an epic or better / a legendary; 0 = no promise.</summary>
        static readonly int[] EpicBy = { 0, 10, 1, 10, 10, 0, 0 }, LegendBy = { 0, 60, 10, 50, 50, 0, 15 };
        static readonly Element[] Day = { Element.Fire, Element.Lightning, Element.Earth, Element.Light }, Night = { Element.Ice, Element.Wind, Element.Water, Element.Shadow };
        public static IReadOnlyList<double> Odds(StoneId s) { return Chances[(int)s]; }
        /// <summary>The elements a stone calls, or null for all of them.</summary>
        public static IReadOnlyList<Element> Calls(StoneId s) { return s == StoneId.Sun ? Day : s == StoneId.Moon ? Night : null; }
        /// <summary>The stone of the sky an element belongs to.</summary>
        public static StoneId SkyOf(Element e) { return System.Array.IndexOf(Day, e) >= 0 ? StoneId.Sun : StoneId.Moon; }
        public static string About(StoneId s)
        {
            switch (s)
            {
                case StoneId.Green: return T("A pebble that glows a little. It calls whoever happens to be near.|Hafifçe parlayan bir çakıl. Yakında kim varsa onu çağırır.");
                case StoneId.Ancient: return T("An old crystal with a rune inside. Rare champions and better answer it.|İçinde rün taşıyan eski bir kristal. Nadir ve daha iyileri cevap verir.");
                case StoneId.Sacred: return T("Only epic and legendary champions hear its bell.|Çanını yalnızca destansı ve efsanevi şampiyonlar duyar.");
                case StoneId.Sun: return T("Calls the day: only Fire, Lightning, Earth and Light champions.|Gündüzü çağırır: yalnızca Ateş, Yıldırım, Toprak ve Işık şampiyonları.");
                case StoneId.Moon: return T("Calls the night: only Ice, Wind, Water and Shadow champions.|Geceyi çağırır: yalnızca Buz, Rüzgâr, Su ve Gölge şampiyonları.");
                case StoneId.Twin: return T("Two crystals, one heart: only copies of champions you have already met. Best for training.|İki kristal, bir kalp: yalnızca tanıdığın şampiyonların kopyaları. Eğitim için birebir.");
                default: return T("Fell from the sky: always someone you have not met yet, as long as there is one.|Gökten düştü: tanışmadığın biri kaldığı sürece hep yeni bir yüz getirir.");
            }
        }
        public static string Promise(StoneId s)
        {
            int e = EpicBy[(int)s], l = LegendBy[(int)s];
            return s == StoneId.Green ? T("Best: Rare|En iyi: Nadir") : s == StoneId.Twin ? T("Every copy trains its twin for double XP|Her kopya, eşine iki kat deneyim verir") : e > 1 ? T($"Epic within {e} summons, Legendary within {l}|En geç {e} çağrıda Destansı, {l} çağrıda Efsanevi") : T($"Legendary within {l} summons|En geç {l} çağrıda Efsanevi");
        }
        public static int LeftToEpic(GameState g, StoneId s) { return EpicBy[(int)s] == 0 ? 0 : EpicBy[(int)s] - g.DryEpic[(int)s]; }
        public static int LeftToLegend(GameState g, StoneId s) { return LegendBy[(int)s] == 0 ? 0 : LegendBy[(int)s] - g.DryLegend[(int)s]; }
        /// <summary>Stars a freshly summoned champion comes with.</summary>
        public static int FirstRank(Rarity r) { return (int)r + 1; }

        static bool Hears(GameState g, StoneId s, FighterDef d)
        {
            var only = Calls(s); if (only != null) foreach (var e in only) if (e == d.Element) return true;
            return only == null && (s == StoneId.Twin ? g.Counter("met." + d.Id) > 0 : s != StoneId.Star || g.Counter("met." + d.Id) == 0);
        }
        internal static FighterDef Roll(GameState g, StoneId stone)
        {
            int s = (int)stone; var r = (Rarity)g.Rng.Weighted(Chances[s]);
            if (LegendBy[s] > 0 && g.DryLegend[s] + 1 >= LegendBy[s]) r = Rarity.Legendary;
            else if (EpicBy[s] > 0 && g.DryEpic[s] + 1 >= EpicBy[s] && r < Rarity.Epic) r = Rarity.Epic;
            // Twin and Star look at who is known: when nobody of this rarity fits, the nearest one below answers, then the nearest above.
            var pool = new List<FighterDef>(); for (int k = 0; k < 9 && pool.Count == 0; k++) { int at = k <= (int)r ? (int)r - k : k; if (at < 5) foreach (var d in Fighters.Champions) if ((int)d.Rarity == at && Hears(g, stone, d)) pool.Add(d); }
            if (pool.Count == 0) foreach (var d in Fighters.Champions) if (d.Rarity == r) pool.Add(d);
            // Someone new comes a little more often than a face already known.
            var weights = new List<double>(); foreach (var d in pool) weights.Add(g.Counter("met." + d.Id) > 0 ? 1 : 1.6);
            var got = pool[g.Rng.Weighted(weights)];
            g.DryLegend[s] = got.Rarity == Rarity.Legendary ? 0 : g.DryLegend[s] + 1; g.DryEpic[s] = got.Rarity >= Rarity.Epic ? 0 : g.DryEpic[s] + 1; return got;
        }
    }
}

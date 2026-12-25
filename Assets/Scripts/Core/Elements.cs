using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    /// <summary>Names of the shared enums, and the weak/resist chart.</summary>
    public static class Elements
    {
        public const int Count = 8;
        public static readonly string[] Names = { "Fire|Ateş", "Ice|Buz", "Lightning|Yıldırım", "Wind|Rüzgâr", "Earth|Toprak", "Water|Su", "Light|Işık", "Shadow|Gölge" };
        /// <summary>Adjective used in front of an enemy name.</summary>
        public static readonly string[] Prefixes = { "Ember|Kor", "Frost|Ayaz", "Spark|Şimşek", "Gale|Bora", "Stone|Taş", "Tide|Derya", "Radiant|Nur", "Gloom|Zifir" };
        static readonly string[] Ids = { "fire", "ice", "lightning", "wind", "earth", "water", "light", "shadow" };

        // Row = defender. Every element is strong against exactly two others and resisted by itself and one more.
        static readonly Element[][] Weak =
        {
            new[] { Element.Water, Element.Earth }, new[] { Element.Fire, Element.Light },
            new[] { Element.Earth, Element.Shadow }, new[] { Element.Ice, Element.Lightning },
            new[] { Element.Wind, Element.Water }, new[] { Element.Ice, Element.Lightning },
            new[] { Element.Wind, Element.Shadow }, new[] { Element.Fire, Element.Light },
        };
        static readonly Element[][] Resist =
        {
            new[] { Element.Fire, Element.Ice }, new[] { Element.Ice, Element.Water },
            new[] { Element.Lightning, Element.Light }, new[] { Element.Wind, Element.Shadow },
            new[] { Element.Earth, Element.Lightning }, new[] { Element.Water, Element.Earth },
            new[] { Element.Light, Element.Fire }, new[] { Element.Shadow, Element.Wind },
        };

        public static string Name(Element e) { return T(Names[(int)e]); }
        public static string Id(Element e) { return Ids[(int)e]; }
        public static IReadOnlyList<Element> WeakTo(Element defender) { return Weak[(int)defender]; }
        public static IReadOnlyList<Element> Resists(Element defender) { return Resist[(int)defender]; }

        /// <summary>The two elements this one hits hardest / the two that shrug it off.</summary>
        public static List<Element> StrongAgainst(Element attacker) { return Where(attacker, Balance.WeakMult); }
        public static List<Element> FeebleAgainst(Element attacker) { return Where(attacker, Balance.ResistMult); }
        static List<Element> Where(Element a, double m) { var l = new List<Element>(); for (int i = 0; i < Count; i++) if (Multiplier(a, (Element)i) == m) l.Add((Element)i); return l; }

        public static double Multiplier(Element attack, Element defender)
        {
            foreach (var e in Weak[(int)defender]) if (e == attack) return Balance.WeakMult;
            foreach (var e in Resist[(int)defender]) if (e == attack) return Balance.ResistMult;
            return 1;
        }
        static readonly StatusId[] Marks = { StatusId.Burn, StatusId.Chill, StatusId.Shock, StatusId.Airborne, StatusId.Crack, StatusId.Wet, StatusId.Dazzle, StatusId.Curse };
        /// <summary>The harmful effect that belongs to an element.</summary>
        public static StatusId StatusOf(Element e) { return Marks[(int)e]; }
    }

    public static class Names
    {
        static readonly string[] Difficulties = { "Normal", "Heroic|Kahraman", "Mythic|Efsane" };
        static readonly string[] Rarities = { "Common|Sıradan", "Fine|Kaliteli", "Rare|Nadir", "Epic|Destansı", "Legendary|Efsanevi" };
        static readonly string[] Roles = { "Attack|Saldırı", "Defense|Savunma", "Health|Can", "Support|Destek" };
        static readonly string[] Stats = { "Health|Can", "Attack|Saldırı", "Defense|Savunma", "Speed|Hız", "Crit chance|Kritik şansı", "Crit damage|Kritik hasarı", "Accuracy|İsabet", "Resistance|Direnç" };
        static readonly string[] Slots = { "Weapon|Silah", "Helmet|Miğfer", "Shield|Kalkan", "Gloves|Eldiven", "Armor|Zırh", "Boots|Çizme" };
        static readonly string[] Stones = { "Green Stone|Yeşil Taş", "Ancient Stone|Kadim Taş", "Sacred Stone|Kutsal Taş", "Sun Stone|Güneş Taşı", "Moon Stone|Ay Taşı", "Twin Stone|İkiz Taş", "Star Stone|Yıldız Taşı" };

        public static string Of(Element v) { return Elements.Name(v); }
        public static string Of(Difficulty v) { return T(Difficulties[(int)v]); }
        public static string Of(Rarity v) { return T(Rarities[(int)v]); }
        public static string Of(Role v) { return T(Roles[(int)v]); }
        public static string Of(StatId v) { return T(Stats[(int)v]); }
        public static string Of(GearSlot v) { return T(Slots[(int)v]); }
        public static string Of(StoneId v) { return T(Stones[(int)v]); }

        /// <summary>A stat with its number: fractions become percents.</summary>
        public static string Value(StatId s, double v) { return s == StatId.Crit || s == StatId.CritDmg ? Percent(v) : Big(v); }
        /// <summary>Whole number with a mark between thousands.</summary>
        public static string Big(double v)
        {
            string s = ((long)System.Math.Round(v)).ToString(System.Globalization.CultureInfo.InvariantCulture); int from = s.StartsWith("-") ? 1 : 0;
            for (int i = s.Length - 3; i > from; i -= 3) s = s.Insert(i, Turkish ? "." : ",");
            return s;
        }
        /// <summary>Whole percent of a fraction, for texts.</summary>
        public static string Pct(double fraction) { return System.Math.Round(fraction * 100, System.MidpointRounding.AwayFromZero).ToString(System.Globalization.CultureInfo.InvariantCulture); }
        /// <summary>A fraction as a percentage, the sign on the side the language wants it.</summary>
        public static string Percent(double fraction) { return Sign(Pct(fraction)); }
        public static string Sign(string number) { return Turkish ? "%" + number : number + "%"; }
        /// <summary>At most two decimals.</summary>
        public static string Fmt(double v) { return v.ToString("0.##", Culture); }
    }
}

using System;
using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    public struct Sub { public StatId Stat; public double Value; public int Rolls; }

    public sealed class SetDef
    {
        public SetId Id; public int Pieces; string name, text;
        public string Name { get { return T(name); } set { name = value; } } public string Text { get { return T(text); } set { text = value; } }
        public Action<Stats, Stats> Apply;
    }

    public static class Sets
    {
        static SetDef S(SetId id, string name, int pieces, string text, Action<Stats, Stats> apply) { return new SetDef { Id = id, Name = name, Pieces = pieces, Text = text, Apply = apply }; }
        // First argument: the numbers without gear, second: the numbers to change.
        static readonly SetDef[] All =
        {
            S(SetId.Life, "Vigor|Dirim", 2, "Health +15%|Can +%15", (b, s) => s.Hp += b.Hp * 0.15), S(SetId.Offense, "Fury|Hiddet", 2, "Attack +15%|Saldırı +%15", (b, s) => s.Atk += b.Atk * 0.15),
            S(SetId.Defense, "Bastion|Kale", 2, "Defense +15%|Savunma +%15", (b, s) => s.Def += b.Def * 0.15), S(SetId.Speed, "Courier|Ulak", 2, "Speed +12%|Hız +%12", (b, s) => s.Spd += b.Spd * 0.12),
            S(SetId.Keen, "Keen|Keskin", 2, "Crit chance +12%|Kritik şansı +%12", (b, s) => s.Crit += 0.12), S(SetId.Focus, "Marksman|Nişancı", 2, "Accuracy +40|İsabet +40", (b, s) => s.Acc += 40),
            S(SetId.Ward, "Ward|Muska", 2, "Resistance +40|Direnç +40", (b, s) => s.Res += 40), S(SetId.Cruel, "Cruel|Zalim", 2, "Crit damage +20%|Kritik hasarı +%20", (b, s) => s.CritDmg += 0.20),
            S(SetId.Savage, "Cleaver|Yarıcı", 4, "Hits ignore 25% of defense|Vuruşlar savunmanın %25 kadarını yok sayar", (b, s) => s.Pierce += 0.25), S(SetId.Leech, "Vampire|Yarasa", 4, "25% of damage dealt returns as health|Verilen hasarın %25 kadarı can olarak döner", (b, s) => s.Leech += 0.25),
            S(SetId.Riposte, "Vengeance|Öç", 4, "35% chance to strike back when hit|Vurulunca %35 ihtimalle karşılık verir", (b, s) => s.Counter += 0.35), S(SetId.Regen, "Wellspring|Pınar", 4, "Restores 12% of health every turn|Her tur başında canın %12 kadarını yeniler", (b, s) => s.Regen += 0.12),
            S(SetId.Stun, "Sledge|Balyoz", 4, "Hits have an 18% chance to stun for 1 turn|Vuruşlar %18 ihtimalle 1 tur sersemletir", (b, s) => s.Stun += 0.18), S(SetId.Aegis, "Bulwark|Siper", 4, "Starts every wave with a shield of 25% health|Her dalgaya canın %25 kadarı kalkanla başlar", (b, s) => s.OpenShield += 0.25),
        };
        public static IReadOnlyList<SetDef> List { get { return All; } }
        public static SetDef Get(SetId id) { return All[(int)id]; }
    }

    public sealed class Item
    {
        public int Uid, Stars = 1; public GearSlot Slot; public SetId Set; public Rarity Rarity; public StatId Main; public bool Locked;
        public readonly List<Sub> Subs = new List<Sub>();

        static readonly string[] Owned = { "Silahı", "Miğferi", "Kalkanı", "Eldiveni", "Zırhı", "Çizmesi" };
        public string Name { get { return Sets.Get(Set).Name + " " + (!Turkish || Set == SetId.Keen || Set == SetId.Cruel || Set == SetId.Savage ? Names.Of(Slot) : Owned[(int)Slot]); } }
        /// <summary>Weapon, helmet and shield carry a plain number; the other mains are shares of the champion's own value.</summary>
        public bool FlatMain { get { return Slot <= GearSlot.Shield; } }
        public double MainValue { get { return Full(Main, FlatMain) * Star[Math.Max(1, Math.Min(6, Stars))]; } }
        public string MainText { get { return Text(Main, MainValue, FlatMain); } }

        static readonly double[] Star = { 0, 0.34, 0.45, 0.57, 0.70, 0.84, 1 };
        static double Full(StatId s, bool flat)
        {
            switch (s)
            {
                case StatId.Hp: return flat ? 3900 : 0.55; case StatId.Atk: return flat ? 290 : 0.55; case StatId.Def: return flat ? 280 : 0.55;
                case StatId.Spd: return 42; case StatId.Crit: return 0.55; case StatId.CritDmg: return 0.75; default: return 90;
            }
        }
        /// <summary>The most one roll of a side stat can give at a number of stars.</summary>
        public static double SubMax(StatId s, int stars)
        {
            double k = Star[Math.Max(1, Math.Min(6, stars))];
            switch (s) { case StatId.Hp: case StatId.Atk: case StatId.Def: return 0.06 * k; case StatId.Spd: return 5 * k; case StatId.Crit: return 0.055 * k; case StatId.CritDmg: return 0.07 * k; default: return 11 * k; }
        }
        public static string Text(StatId s, double v, bool flat)
        {
            bool share = s == StatId.Crit || s == StatId.CritDmg || (!flat && (s == StatId.Hp || s == StatId.Atk || s == StatId.Def));
            return $"{Names.Of(s)} +{(share ? Names.Sign(Names.Fmt(Math.Round(v * 100, 1))) : Names.Fmt(Math.Round(v, 1)))}";
        }
        public string SubText(int i) { return Text(Subs[i].Stat, Subs[i].Value, false) + (Subs[i].Rolls > 1 ? $" ({Subs[i].Rolls})" : ""); }

        static readonly StatId[] Shares = { StatId.Hp, StatId.Atk, StatId.Def };
        public static IReadOnlyList<StatId> MainsOf(GearSlot slot)
        {
            switch (slot)
            {
                case GearSlot.Weapon: return new[] { StatId.Atk }; case GearSlot.Helm: return new[] { StatId.Hp }; case GearSlot.Shield: return new[] { StatId.Def };
                case GearSlot.Gloves: return new[] { StatId.Hp, StatId.Atk, StatId.Def, StatId.Crit, StatId.CritDmg };
                case GearSlot.Armor: return new[] { StatId.Hp, StatId.Atk, StatId.Def, StatId.Acc, StatId.Res };
                default: return new[] { StatId.Hp, StatId.Atk, StatId.Def, StatId.Spd };
            }
        }

        public void AddTo(Stats bare, Stats s)
        {
            Add(bare, s, Main, MainValue, FlatMain);
            foreach (var x in Subs) Add(bare, s, x.Stat, x.Value, false);
        }
        static void Add(Stats bare, Stats s, StatId id, double v, bool flat) { s[id] += !flat && Array.IndexOf(Shares, id) >= 0 ? bare[id] * v : v; }

        /// <summary>Gear could be upgraded once. A save from that time gets back every coin spent on it.</summary>
        internal static int OldUpgradeGold(int stars, int steps) { double v = 0; for (int i = 0; i < steps; i++) v += Math.Round((40 + 22 * stars * stars) * (1 + 0.45 * i)); return (int)v; }
        public int SellGold { get { return (int)Math.Round((25 + 30 * Stars) * (1 + 0.4 * (int)Rarity)); } }
        public int Price { get { return (int)Math.Round((130 + 150 * Stars) * (1 + 0.8 * (int)Rarity)); } }
        /// <summary>General worth, used to sort the bag.</summary>
        public double Score { get { double v = MainValue / Full(Main, FlatMain) * 10; foreach (var x in Subs) v += x.Value / SubMax(x.Stat, 6); return v; } }

        /// <summary>Gear is finished when it is found: one side stat more than its rarity counts, and as many of them grown.</summary>
        public static Item Roll(Rng rng, int stars, Rarity rarity, SetId set, GearSlot? slot = null)
        {
            var it = new Item { Slot = slot ?? (GearSlot)rng.Next(6), Rarity = rarity, Stars = Math.Max(1, Math.Min(6, stars)), Set = set };
            it.Main = rng.Pick(MainsOf(it.Slot));
            for (int i = 0; i < Math.Min(4, 1 + (int)rarity); i++) it.NewSub(rng);
            for (int i = 0; i < (int)rarity; i++) it.Grow(rng);
            return it;
        }
        void NewSub(Rng rng)
        {
            var free = new List<StatId>();
            for (int i = 0; i < 8; i++) { var s = (StatId)i; if ((s != Main || FlatMain) && !Subs.Exists(x => x.Stat == s)) free.Add(s); }
            var pick = rng.Pick(free); Subs.Add(new Sub { Stat = pick, Value = SubMax(pick, Stars) * rng.Range(0.7, 1), Rolls = 1 });
        }
        void Grow(Rng rng) { int i = rng.Next(Subs.Count); var s = Subs[i]; s.Value += SubMax(s.Stat, Stars) * rng.Range(0.7, 1); s.Rolls++; Subs[i] = s; }
    }

    /// <summary>A champion the player owns.</summary>
    public sealed class Champion
    {
        public int Uid, Level = 1, Rank = 1, Ascend, Ups; public long Xp; public string Id; public bool Locked;
        /// <summary>Item uid per slot, 0 = empty.</summary>
        public readonly int[] Gear = new int[6];
        public FighterDef Def { get { return Fighters.Get(Id); } }
        public int Cap { get { return Balance.LevelCap(Rank); } }
        public bool AtCap { get { return Level >= Cap; } }
        /// <summary>What it is worth as food.</summary>
        public int FoodXp { get { return (int)Math.Round((200 + 120 * (int)Def.Rarity) * Rank + 0.6 * Spent); } }
        double Spent { get { double x = Xp; for (int l = 1; l < Level; l++) x += Balance.XpToNext(l); return x; } }
    }
}

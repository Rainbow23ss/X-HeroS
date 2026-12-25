using System;
using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    /// <summary>Whom a skill is pointed at. Only Enemy, Ally and Fallen need a choice.</summary>
    public enum Aim { Enemy, AllEnemies, Random, Self, Ally, Allies, Fallen }
    /// <summary>Who gets an effect of a skill.</summary>
    public enum On { Target, Self, Allies, Weakest }
    public enum Do { Status, Heal, Shield, Cleanse, Strip, Gauge, Revive, Again, Refresh, Summon }

    /// <summary>One thing a skill does besides its damage.</summary>
    public sealed class Eff
    {
        public Do Kind; public On Who; public StatusId Status;
        /// <summary>The status that belongs to the caster's own element.</summary>
        public bool Own;
        public double Chance = 1, Amount; public int Turns = 2, Stacks = 1; public string Id;
        public bool Harmful { get { return Kind == Do.Strip || (Kind == Do.Status && (Own || !Statuses.Get(Status).Buff)) || (Kind == Do.Gauge && Amount < 0); } }
        public StatusId StatusFor(Element e) { return Own ? Elements.StatusOf(e) : Status; }

        public static Eff Put(StatusId s, double chance = 1, int turns = 2, int stacks = 1) { return new Eff { Kind = Do.Status, Status = s, Chance = chance, Turns = turns, Stacks = stacks }; }
        public static Eff Mine(double chance = 1, int turns = 2, int stacks = 1) { return new Eff { Kind = Do.Status, Own = true, Chance = chance, Turns = turns, Stacks = stacks }; }
        public static Eff Give(On who, StatusId s, int turns = 2) { return new Eff { Kind = Do.Status, Who = who, Status = s, Turns = turns }; }
        /// <summary>Share of the healed one's own full health.</summary>
        public static Eff Heal(On who, double share) { return new Eff { Kind = Do.Heal, Who = who, Amount = share }; }
        /// <summary>Share of the caster's full health.</summary>
        public static Eff Shield(On who, double share) { return new Eff { Kind = Do.Shield, Who = who, Amount = share }; }
        public static Eff Cleanse(On who, int count) { return new Eff { Kind = Do.Cleanse, Who = who, Stacks = count }; }
        public static Eff Strip(int count, double chance = 1) { return new Eff { Kind = Do.Strip, Stacks = count, Chance = chance }; }
        public static Eff Gauge(On who, double amount, double chance = 1) { return new Eff { Kind = Do.Gauge, Who = who, Amount = amount, Chance = chance }; }
        public static Eff Revive(double share) { return new Eff { Kind = Do.Revive, Amount = share }; }
        public static Eff Again(double chance = 1) { return new Eff { Kind = Do.Again, Who = On.Self, Chance = chance }; }
        public static Eff Refresh(On who, int turns = 1) { return new Eff { Kind = Do.Refresh, Who = who, Turns = turns }; }
        public static Eff Summon(string id) { return new Eff { Kind = Do.Summon, Who = On.Self, Id = id }; }

        static readonly string[] Whom = { "Hedefe", "Kendine", "Bütün dostlara", "En yaralı dosta" }, Whose = { "Hedefin", "Kendi", "Bütün dostların", "En yaralı dostun" };
        static readonly string[] Who1 = { "the target", "the caster", "all allies", "the most wounded ally" };
        public string Text(Element e, Aim aim)
        {
            if (!Turkish) return English(e, aim);
            string chance = Chance < 1 ? $"%{Names.Pct(Chance)} ihtimalle " : "", to = aim == Aim.AllEnemies && Who == On.Target ? "Hepsine" : aim == Aim.Allies && Who == On.Target ? Whom[2] : Whom[(int)Who];
            string of = aim == Aim.Allies && Who == On.Target ? Whose[2] : aim == Aim.AllEnemies && Who == On.Target ? "Hepsinin" : Whose[(int)Who];
            switch (Kind)
            {
                case Do.Status: return $"{to} {chance}{Turns} tur {(Stacks > 1 ? Stacks + " yük " : "")}{Statuses.Get(StatusFor(e)).Name}.";
                case Do.Heal: return $"{to} azami canının %{Names.Pct(Amount)} kadarı şifa.";
                case Do.Shield: return $"{to} kullananın azami canının %{Names.Pct(Amount)} kadarı kalkan.";
                case Do.Cleanse: return $"{of} {(Stacks >= 9 ? "bütün olumsuz etkilerini" : Stacks + " olumsuz etkisini")} siler.";
                case Do.Strip: return $"{of} {chance}{(Stacks >= 9 ? "bütün olumlu etkilerini" : Stacks + " olumlu etkisini")} söker.";
                case Do.Gauge: return $"{of} hamle çubuğunu {chance}{Math.Abs(Amount)} {(Amount > 0 ? "doldurur" : "boşaltır")}.";
                case Do.Revive: return $"Düşen bir dostu %{Names.Pct(Amount)} canla kaldırır.";
                case Do.Again: return $"{(Chance < 1 ? $"%{Names.Pct(Chance)} ihtimalle" : "Ardından")} fazladan bir tur oynar.";
                case Do.Refresh: return $"{of} bekleme sürelerini {Turns} tur kısaltır.";
                default: return "Yanına bir yardımcı çağırır.";
            }
        }
        string English(Element e, Aim aim)
        {
            string who = aim == Aim.AllEnemies && Who == On.Target ? "all targets" : aim == Aim.Allies && Who == On.Target ? Who1[2] : Who1[(int)Who], odds = Chance < 1 ? $"{Names.Pct(Chance)}% chance to " : "";
            string Say(string verb, string rest) => (odds.Length > 0 ? odds + verb : char.ToUpperInvariant(verb[0]) + verb.Substring(1)) + " " + rest + ".";
            string turns = Turns == 1 ? "1 turn" : Turns + " turns"; bool good = Kind == Do.Status && !Harmful;
            switch (Kind)
            {
                case Do.Status: { string n = Statuses.Get(StatusFor(e)).Name; return Say(good ? "give" : "put", good ? $"{who} {n} for {turns}" : $"{(Stacks > 1 ? Stacks + " stacks of " : "")}{n} on {who} for {turns}"); }
                case Do.Heal: return Say("heal", $"{who} for {Names.Pct(Amount)}% of full health");
                case Do.Shield: return Say("shield", $"{who} for {Names.Pct(Amount)}% of the caster's full health");
                case Do.Cleanse: return Say("remove", $"{(Stacks >= 9 ? "all harmful effects" : Stacks == 1 ? "1 harmful effect" : Stacks + " harmful effects")} from {who}");
                case Do.Strip: return Say("strip", $"{(Stacks >= 9 ? "all good effects" : Stacks == 1 ? "1 good effect" : Stacks + " good effects")} from {who}");
                case Do.Gauge: return Amount > 0 ? Say("fill", $"the turn meter of {who} by {Amount}") : Say("drain", $"the turn meter of {who} by {-Amount}");
                case Do.Revive: return Say("raise", $"a fallen ally with {Names.Pct(Amount)}% health");
                case Do.Again: return Say("take", "an extra turn");
                case Do.Refresh: return Say("shorten", $"the cooldowns of {who} by {turns}");
                default: return "Calls a helper.";
            }
        }
    }

    public sealed class SkillDef
    {
        string name; public string Name { get { return T(name); } set { name = value; } }
        public int Index, Cooldown, Hits = 1; public Aim Aim;
        /// <summary>Total damage of all hits, in units of the stat it scales with. Zero = no damage.</summary>
        public double Power; public StatId Scale = StatId.Atk;
        /// <summary>Share of the target's defence that is ignored; share of the damage that heals the caster; extra damage below half health; extra damage per harmful effect.</summary>
        public double Pierce, Leech, Execute, PerDebuff;
        /// <summary>A boss's big move: the view announces it by name.</summary>
        public bool Big; public int MinPhase;
        /// <summary>Thrown or cast from where the fighter stands instead of running in.</summary>
        public bool Far;
        public Eff[] Effects = new Eff[0];
        public bool Strikes { get { return Power > 0; } }
        public bool Friendly { get { return Aim >= Aim.Self; } }
        public bool NeedsTarget { get { return Aim == Aim.Enemy || Aim == Aim.Ally || Aim == Aim.Fallen; } }

        public SkillDef With(double pierce = 0, double leech = 0, double execute = 0, double perDebuff = 0, StatId scale = StatId.Atk, bool far = false, bool big = false, int phase = 0)
        { Pierce = pierce; Leech = leech; Execute = execute; PerDebuff = perDebuff; Scale = scale; Far |= far; Big = big; MinPhase = phase; return this; }

        /// <summary>Cooldown after skill upgrades: two of them make the long skills one turn quicker.</summary>
        public int CooldownAt(int ups) { return Cooldown == 0 ? 0 : Math.Max(1, Cooldown - (Index == 2 && ups >= 2 ? 1 : 0) - (Index == 1 && ups >= 4 ? 1 : 0)); }
        public static double PowerAt(int ups) { return 1 + 0.06 * ups; }

        static readonly string[] Aims = { "one enemy|Bir düşmana", "all enemies|Bütün düşmanlara", "random enemies|Rastgele düşmanlara" };
        public string Text(Element e)
        {
            var l = new List<string>();
            if (Strikes)
            {
                string stat = T(Scale == StatId.Def ? "defense|savunmasının" : Scale == StatId.Hp ? "full health|azami canının" : "attack|saldırısının"), aim = T(Aims[(int)Aim]);
                l.Add(Turkish ? $"{aim} {(Hits > 1 ? Hits + " vuruşta " : "")}{stat} %{Names.Pct(Power)} kadarı hasar." : $"Deals {Names.Pct(Power)}% of {stat} as damage to {aim}{(Hits > 1 ? " in " + Hits + " hits" : "")}.");
                if (Pierce > 0) l.Add(T($"Ignores {Names.Pct(Pierce)}% of defense.|Savunmanın %{Names.Pct(Pierce)} kadarını yok sayar."));
                if (Execute > 0) l.Add(T($"Hits {Names.Pct(Execute)}% harder below half health.|Canı yarının altındaki hedefe %{Names.Pct(Execute)} fazla vurur."));
                if (PerDebuff > 0) l.Add(T($"Hits {Names.Pct(PerDebuff)}% harder for each harmful effect on the target.|Hedefteki her olumsuz etki için %{Names.Pct(PerDebuff)} fazla vurur."));
                if (Leech > 0) l.Add(T($"{Names.Pct(Leech)}% of the damage returns as health.|Verdiği hasarın %{Names.Pct(Leech)} kadarı can olarak döner."));
            }
            foreach (var x in Effects) l.Add(x.Text(e, Aim));
            return string.Join(" ", l);
        }
    }

    public enum PassiveKind { None, LastStand, Hunter, Guardian, Catalyst, Vigil, Swift, Grudge, Momentum, Counter, Thorn }
    public sealed class PassiveDef
    {
        string name; public string Name { get { return T(name); } set { name = value; } }
        public PassiveKind Kind; public double Amount;
        public string Text
        {
            get
            {
                string p = Names.Percent(Amount);
                switch (Kind)
                {
                    case PassiveKind.LastStand: return T($"Once per battle, survives a deadly hit with 1 health and gains a shield of {p} of full health.|Savaşta bir kez, ölümcül vuruştan 1 canla kurtulur ve azami canının {p} kadarı kalkan kazanır.");
                    case PassiveKind.Hunter: return T("Takes an extra turn after defeating an enemy on its own turn.|Kendi turunda bir düşmanı yenince fazladan bir tur oynar.");
                    case PassiveKind.Guardian: return T($"While standing, the whole team takes {p} less damage.|O ayaktayken bütün takım {p} az hasar alır.");
                    case PassiveKind.Catalyst: return T($"Reactions it triggers deal {p} more damage.|Başlattığı tepkimeler {p} fazla hasar verir.");
                    case PassiveKind.Vigil: return T($"At the start of each turn heals the most wounded ally for {p} of full health.|Her tur başında en yaralı dosta azami canının {p} kadarı şifa verir.");
                    case PassiveKind.Swift: return T($"Starts every wave with the turn meter {p} full.|Her dalgaya hamle çubuğu {p} dolu başlar.");
                    case PassiveKind.Grudge: return T($"Hits harder as health falls: up to {p} more damage.|Canı azaldıkça sertleşir: en çok {p} fazla hasar.");
                    case PassiveKind.Momentum: return T($"A critical hit on its turn fills the turn meter by {p}.|Turunda kritik vurursa hamle çubuğu {p} dolar.");
                    case PassiveKind.Counter: return T($"Has a {p} chance to strike back with the first skill when hit.|Vurulunca {p} ihtimalle ilk yeteneğiyle karşılık verir.");
                    case PassiveKind.Thorn: return T($"Reflects {p} of each hit taken.|Aldığı vuruşun {p} kadarını geri yansıtır.");
                    default: return "";
                }
            }
        }
    }

    /// <summary>Bonus the whole team gets while this champion leads it.</summary>
    public sealed class AuraDef
    {
        static readonly string[] Of = { "health", "attack", "defense", "speed", "crit chance", "crit damage", "accuracy", "resistance" }, Owned = { "canı", "saldırısı", "savunması", "hızı", "kritik şansı", "kritik hasarı", "isabeti", "direnci" };
        public StatId Stat; public double Amount; public Element? Only;
        public string Text { get { return !Turkish ? $"{(Only.HasValue ? Names.Of(Only.Value) + " champions" : "The whole team")} gain{(Only.HasValue ? "" : "s")} {(Stat == StatId.Acc || Stat == StatId.Res ? Names.Big(Amount) : Names.Percent(Amount))} {Of[(int)Stat]}." : $"{(Only.HasValue ? Names.Of(Only.Value) + " şampiyonlarının" : "Bütün takımın")} {Owned[(int)Stat]} {(Stat == StatId.Acc || Stat == StatId.Res ? Names.Big(Amount) : "%" + Names.Pct(Amount))} artar."; } }
    }

    public sealed class BossPhase
    {
        /// <summary>Starts when health falls to this fraction.</summary>
        public double At; string name, line; public string Name { get { return T(name); } set { name = value; } } public string Line { get { return T(line); } set { line = value; } }
        public Element? NewElement; public double Attack, Speed; public StatusId? Buff;
        public BossPhase(double at, string name, string line, double attack = 1.08, double speed = 1.08, Element? element = null, StatusId? buff = null)
        { At = at; Name = name; Line = line; Attack = attack; Speed = speed; NewElement = element; Buff = buff; }
    }

    /// <summary>Anything that can stand on the field: a champion, the same creature as an enemy, or a boss.</summary>
    public sealed class FighterDef
    {
        /// <summary>Figure is the name of the drawn figure and, with the element, of the portrait.</summary>
        public string Id, Figure; string name, title, story;
        public string Name { get { return T(name); } set { name = value; } } public string Title { get { return T(title); } set { title = value; } } public string Story { get { return T(story); } set { story = value; } }
        public Element Element; public Rarity Rarity; public Role Role; public bool Boss, Far;
        /// <summary>Numbers of a level 60, six star champion without gear, before rarity.</summary>
        public double Hp, Atk, Def, Spd, Crit = Balance.BaseCrit, CritDmg = Balance.BaseCritDmg, Acc = Balance.BaseAcc, Res = Balance.BaseRes;
        public SkillDef[] Skills; public PassiveDef Passive; public AuraDef Aura; public BossPhase[] Phases = new BossPhase[0];
        public string FullName { get { return Boss ? Name : Name + ", " + Title; } }
    }

    /// <summary>Real numbers of one fighter.</summary>
    public sealed class Stats
    {
        public double Hp, Atk, Def, Spd, Crit, CritDmg, Acc, Res;
        /// <summary>From gear sets.</summary>
        public double Pierce, Leech, Counter, Regen, Stun, OpenShield;
        public double this[StatId s]
        {
            get { switch (s) { case StatId.Hp: return Hp; case StatId.Atk: return Atk; case StatId.Def: return Def; case StatId.Spd: return Spd; case StatId.Crit: return Crit; case StatId.CritDmg: return CritDmg; case StatId.Acc: return Acc; default: return Res; } }
            set { switch (s) { case StatId.Hp: Hp = value; break; case StatId.Atk: Atk = value; break; case StatId.Def: Def = value; break; case StatId.Spd: Spd = value; break; case StatId.Crit: Crit = value; break; case StatId.CritDmg: CritDmg = value; break; case StatId.Acc: Acc = value; break; default: Res = value; break; } }
        }
        public Stats Clone() { return (Stats)MemberwiseClone(); }
        /// <summary>One number to compare fighters with.</summary>
        public int Power
        {
            get
            {
                double c = Math.Min(1, Crit), hit = Atk * (1 + c * CritDmg) * (1 + Pierce * 0.5 + Stun * 0.6 + Leech * 0.4), wall = Hp / 12.0 * (1 + Def / 1600.0) * (1 + Regen * 1.5 + OpenShield * 0.4 + Counter * 0.3);
                return (int)Math.Round((hit * 1.1 + wall * 0.75 + (Acc + Res - Balance.BaseRes) * 1.2) * (0.35 + Spd / 155.0));
            }
        }
        public static Stats Base(FighterDef d, int level, int rank, int ascend = 0)
        {
            double k = Balance.Grow(level, rank) * (d.Boss ? 1 : Balance.RarityMult(d.Rarity)) * (1 + Balance.AscendStep * ascend);
            return new Stats { Hp = d.Hp * k, Atk = d.Atk * k, Def = d.Def * k, Spd = d.Spd, Crit = d.Crit, CritDmg = d.CritDmg, Acc = d.Acc, Res = d.Res };
        }
    }
}

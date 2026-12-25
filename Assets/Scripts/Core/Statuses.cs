using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    // Order is stable: icons are named by it.
    public enum StatusId
    {
        Burn, Wet, Chill, Frozen, Shock, Airborne, Crack, Dazzle, Curse, Bleed, Weaken, Mark, Bomb,
        Regen, Haste, Might, Fortify, Focus, Riposte, Evasion, Stun, Taunt, Ward
    }

    public sealed class StatusDef
    {
        public readonly StatusId Id;
        readonly string name, description;
        public string Name { get { return T(name); } }
        public string Description { get { return T(description); } }
        public readonly bool Buff;
        public readonly int MaxStacks;
        /// <summary>Element whose colour the status uses on screen.</summary>
        public readonly Element Tint;
        public StatusDef(StatusId id, string name, bool buff, int maxStacks, Element tint, string description)
        { Id = id; this.name = name; Buff = buff; MaxStacks = maxStacks; Tint = tint; this.description = description; }
    }

    public static class Statuses
    {
        public const double BurnPower = 0.75, BleedPower = 0.60, BombPower = 3.2, WetRes = 30, ChillSlow = 0.30, FrozenVuln = 0.20, ShockCrit = 0.20, AirborneSlow = 0.15, AirborneVuln = 0.10,
            CrackDef = 0.45, DazzleMiss = 0.35, CurseHeal = 0.4, CurseVuln = 0.10, WeakenAtk = 0.35, MarkVuln = 0.25, RegenHeal = 0.10, HasteSpeed = 0.30, MightAtk = 0.40,
            FortifyDef = 0.60, FocusCrit = 0.30, EvasionChance = 0.35;
        public const int MaxDuration = 5;

        static readonly StatusDef[] All =
        {
            new StatusDef(StatusId.Burn, "Burn|Yanık", false, 5, Element.Fire, $"Each turn, per stack, takes {Names.Pct(BurnPower)}% of the caster's attack as damage. Ignores defense.|Her tur başında yük başına, uygulayanın saldırısının %{Names.Pct(BurnPower)} kadarı hasar. Savunmayı yok sayar."),
            new StatusDef(StatusId.Wet, "Wet|Islak", false, 1, Element.Water, $"Resistance drops by {WetRes}. Reacts with Lightning, Ice and Light.|Direnci {WetRes} düşer. Yıldırım, Buz ve Işık ile tepkimeye girer."),
            new StatusDef(StatusId.Chill, "Chill|Üşüme", false, 1, Element.Ice, $"Speed is reduced by {Names.Pct(ChillSlow)}%.|Hızı %{Names.Pct(ChillSlow)} azalır."),
            new StatusDef(StatusId.Frozen, "Frozen|Donuk", false, 1, Element.Ice, $"Loses its next turn and takes {Names.Pct(FrozenVuln)}% more damage from hits. Bosses lose turn meter instead.|Sıradaki turunu kaybeder, vuruşlardan %{Names.Pct(FrozenVuln)} fazla hasar alır. Bosslar donmaz, hamle kaybeder."),
            new StatusDef(StatusId.Shock, "Shock|Çarpılma", false, 1, Element.Lightning, $"Crit chance against it rises by {Names.Pct(ShockCrit)} points.|Ona karşı kritik şansı {Names.Pct(ShockCrit)} puan artar."),
            new StatusDef(StatusId.Airborne, "Swept|Savruk", false, 1, Element.Wind, $"Speed is reduced by {Names.Pct(AirborneSlow)}% and it takes {Names.Pct(AirborneVuln)}% more damage.|Hızı %{Names.Pct(AirborneSlow)} azalır, %{Names.Pct(AirborneVuln)} fazla hasar alır."),
            new StatusDef(StatusId.Crack, "Cracked|Çatlak", false, 1, Element.Earth, $"Defense is reduced by {Names.Pct(CrackDef)}%.|Savunması %{Names.Pct(CrackDef)} azalır."),
            new StatusDef(StatusId.Dazzle, "Dazzle|Kamaşma", false, 1, Element.Light, $"Its hits miss with a {Names.Pct(DazzleMiss)}% chance.|Vuruşları %{Names.Pct(DazzleMiss)} ihtimalle ıskalar."),
            new StatusDef(StatusId.Curse, "Curse|Lanet", false, 1, Element.Shadow, $"Healing is reduced by {Names.Pct(1 - CurseHeal)}% and it takes {Names.Pct(CurseVuln)}% more damage.|İyileşmesi %{Names.Pct(1 - CurseHeal)} azalır, %{Names.Pct(CurseVuln)} fazla hasar alır."),
            new StatusDef(StatusId.Bleed, "Bleed|Kanama", false, 5, Element.Earth, $"At the end of each turn, per stack, takes {Names.Pct(BleedPower)}% of the caster's attack as damage. Ignores defense.|Her tur sonunda yük başına, uygulayanın saldırısının %{Names.Pct(BleedPower)} kadarı hasar. Savunmayı yok sayar."),
            new StatusDef(StatusId.Weaken, "Weaken|Bitkinlik", false, 1, Element.Shadow, $"Attack is reduced by {Names.Pct(WeakenAtk)}%.|Saldırısı %{Names.Pct(WeakenAtk)} azalır."),
            new StatusDef(StatusId.Mark, "Mark|Nişan", false, 1, Element.Light, $"Takes {Names.Pct(MarkVuln)}% more damage.|%{Names.Pct(MarkVuln)} fazla hasar alır."),
            new StatusDef(StatusId.Bomb, "Fuse|Fitil", false, 1, Element.Fire, "Explodes when its time runs out.|Süresi dolunca patlar."),
            new StatusDef(StatusId.Regen, "Regen|Yenilenme", true, 1, Element.Water, $"Restores {Names.Pct(RegenHeal)}% of full health each turn.|Her tur başında azami canın %{Names.Pct(RegenHeal)} kadarını yeniler."),
            new StatusDef(StatusId.Haste, "Haste|Hızlanma", true, 1, Element.Wind, $"Speed is raised by {Names.Pct(HasteSpeed)}%.|Hızı %{Names.Pct(HasteSpeed)} artar."),
            new StatusDef(StatusId.Might, "Might|Kudret", true, 1, Element.Fire, $"Attack is raised by {Names.Pct(MightAtk)}%.|Saldırısı %{Names.Pct(MightAtk)} artar."),
            new StatusDef(StatusId.Fortify, "Stone Skin|Taş Deri", true, 1, Element.Earth, $"Defense is raised by {Names.Pct(FortifyDef)}%.|Savunması %{Names.Pct(FortifyDef)} artar."),
            new StatusDef(StatusId.Focus, "Focus|Odak", true, 1, Element.Light, $"Crit chance rises by {Names.Pct(FocusCrit)} points.|Kritik şansı {Names.Pct(FocusCrit)} puan artar."),
            new StatusDef(StatusId.Riposte, "Riposte|Karşı Duruş", true, 1, Element.Earth, $"Strikes back at attackers with the first skill at {Names.Pct(Balance.CounterPower)}% power.|Kendisine vurana ilk yeteneğiyle, %{Names.Pct(Balance.CounterPower)} güçle karşılık verir."),
            new StatusDef(StatusId.Evasion, "Mirage Step|Serap Adımı", true, 1, Element.Wind, $"Dodges hits with a {Names.Pct(EvasionChance)}% chance.|Vuruşlardan %{Names.Pct(EvasionChance)} ihtimalle sıyrılır."),
            new StatusDef(StatusId.Stun, "Stun|Sersemlik", false, 1, Element.Lightning, "Loses its next turn. Bosses lose turn meter instead.|Sıradaki turunu kaybeder. Bosslar sersemlemez, hamle kaybeder."),
            new StatusDef(StatusId.Taunt, "Taunt|Kışkırtma", true, 1, Element.Fire, "Single-target enemy skills are drawn to it.|Düşmanların tek hedefli yetenekleri ona yönelir."),
            new StatusDef(StatusId.Ward, "Ward|Muska", true, 1, Element.Light, "Takes no new harmful effects.|Yeni olumsuz etki almaz."),
        };
        public static StatusDef Get(StatusId id) { return All[(int)id]; }
        public static IReadOnlyList<StatusDef> List { get { return All; } }
        /// <summary>Costs the carrier its turn.</summary>
        public static bool Stops(StatusId id) { return id == StatusId.Frozen || id == StatusId.Stun; }
    }

    public enum ReactionId
    {
        Conduct, FlashFreeze, Shatter, Melt, Scald, Wildfire, Overload, MudTrap, Slam, Purge, Eclipse, AshHarvest,
        StormEye, SoulEcho, MagmaVein, Prism, IceShards, Superconduct
    }

    public sealed class ReactionDef
    {
        public readonly ReactionId Id;
        /// <summary>Stable text id, also the counter key suffix used by quests.</summary>
        public readonly string Key;
        readonly string name, description;
        public string Name { get { return T(name); } }
        public string Description { get { return T(description).Replace("{p}", Names.Percent(Power)); } }
        public readonly StatusId[] On;
        public readonly Element Incoming;
        /// <summary>The status is used up by the reaction.</summary>
        public readonly bool Consumes;
        /// <summary>Damage in units of the attacker's attack.</summary>
        public readonly double Power;
        public ReactionDef(ReactionId id, string key, string name, StatusId[] on, Element incoming, bool consumes, double power, string description)
        { Id = id; Key = key; this.name = name; On = on; Incoming = incoming; Consumes = consumes; Power = power; this.description = description; }
    }

    /// <summary>What happens when a champion strikes a target that carries another element's effect: the reason to mix elements in a team.</summary>
    public static class Reactions
    {
        static StatusId[] S(params StatusId[] s) { return s; }
        // The first entry that matches wins, so Frozen rules stand before the wider ones.
        static readonly ReactionDef[] All =
        {
            new ReactionDef(ReactionId.Conduct, "conduct", "Conduct|İletim", S(StatusId.Wet), Element.Lightning, true, 1.4, "The current jumps to all enemies: {p} of attack as damage.|Akım bütün düşmanlara sıçrar: saldırının {p} kadarı hasar."),
            new ReactionDef(ReactionId.FlashFreeze, "flashfreeze", "Flash Freeze|Ani Donma", S(StatusId.Wet), Element.Ice, true, 0.6, "{p} of attack as damage and applies Frozen.|Saldırının {p} kadarı hasar ve Donuk uygular."),
            new ReactionDef(ReactionId.Shatter, "shatter", "Shatter|Parçalanma", S(StatusId.Frozen), Element.Earth, true, 3.4, "{p} of attack as damage.|Saldırının {p} kadarı hasar."),
            new ReactionDef(ReactionId.Superconduct, "superconduct", "Superconduct|Süper İletkenlik", S(StatusId.Frozen), Element.Lightning, true, 1.8, "{p} of attack as damage and Cracked for 2 turns.|Saldırının {p} kadarı hasar, 2 tur Çatlak."),
            new ReactionDef(ReactionId.Melt, "melt", "Melt|Erime", S(StatusId.Frozen, StatusId.Chill), Element.Fire, true, 1.9, "{p} of attack as damage and leaves the target Wet for 2 turns.|Saldırının {p} kadarı hasar, hedefi 2 tur Islak bırakır."),
            new ReactionDef(ReactionId.Scald, "scald", "Scald|Haşlama", S(StatusId.Burn), Element.Water, true, 1.1, "Steam burns all enemies: {p} of attack as damage; the target is Dazzled for 1 turn.|Buhar bütün düşmanları yakar: saldırının {p} kadarı hasar; hedefe 1 tur Kamaşma."),
            new ReactionDef(ReactionId.Wildfire, "wildfire", "Wildfire|Harlama", S(StatusId.Burn), Element.Wind, false, 0, "Burn spreads to all enemies as 1 stack.|Yanık bütün düşmanlara 1 yük olarak sıçrar."),
            new ReactionDef(ReactionId.Overload, "overload", "Overload|Aşırı Yük", S(StatusId.Shock), Element.Fire, true, 1.9, "{p} of attack as damage and the target loses 15 turn meter (half on bosses).|Saldırının {p} kadarı hasar ve hedef 15 hamle kaybeder (bossta yarısı)."),
            new ReactionDef(ReactionId.MudTrap, "mudtrap", "Mud Trap|Çamur Kapanı", S(StatusId.Crack), Element.Water, true, 0.6, "{p} of attack as damage and the target loses 35 turn meter (half on bosses).|Saldırının {p} kadarı hasar; hedef 35 hamle kaybeder (bossta yarısı)."),
            new ReactionDef(ReactionId.Slam, "slam", "Slam|Çakılma", S(StatusId.Airborne), Element.Earth, true, 2.0, "{p} of attack as damage.|Saldırının {p} kadarı hasar."),
            new ReactionDef(ReactionId.Purge, "purge", "Purge|Arınma", S(StatusId.Curse), Element.Light, true, 1.5, "{p} of attack as damage; the most wounded ally heals for 8% of full health.|Saldırının {p} kadarı hasar; en yaralı dost azami canının %8'i kadar iyileşir."),
            new ReactionDef(ReactionId.Eclipse, "eclipse", "Eclipse|Tutulma", S(StatusId.Dazzle), Element.Shadow, true, 0.9, "{p} of attack as damage, plus Weaken and Curse for 2 turns.|Saldırının {p} kadarı hasar, 2 tur Bitkinlik ve Lanet."),
            new ReactionDef(ReactionId.AshHarvest, "ashharvest", "Ash Harvest|Kül Hasadı", S(StatusId.Burn), Element.Shadow, true, 0, "All remaining Burn damage is reaped at once; half of it heals the attacker.|Kalan bütün Yanık hasarı bir anda biçilir; yarısı kadar iyileşir."),
            new ReactionDef(ReactionId.StormEye, "stormeye", "Eye of the Storm|Fırtına Gözü", S(StatusId.Shock), Element.Wind, true, 1.0, "{p} of attack as damage; the attacker gains 25 turn meter.|Saldırının {p} kadarı hasar; vuranın hamle çubuğu 25 dolar."),
            new ReactionDef(ReactionId.SoulEcho, "soulecho", "Soul Echo|Ruh Yankısı", S(StatusId.Curse), Element.Lightning, true, 1.2, "{p} of attack as damage; one cooldown of the attacker drops by 1.|Saldırının {p} kadarı hasar; vuranın bir bekleme süresi 1 azalır."),
            new ReactionDef(ReactionId.MagmaVein, "magmavein", "Magma Vein|Magma Damarı", S(StatusId.Crack), Element.Fire, true, 0, "Fuse and 1 stack of Burn on the target.|Hedefe Fitil ve 1 yük Yanık."),
            new ReactionDef(ReactionId.Prism, "prism", "Prism|Prizma", S(StatusId.Wet), Element.Light, true, 0.9, "{p} of attack as damage; the attacker gains Focus for 2 turns.|Saldırının {p} kadarı hasar; vuran 2 tur Odak kazanır."),
            new ReactionDef(ReactionId.IceShards, "iceshards", "Ice Shards|Buz Kıymıkları", S(StatusId.Chill), Element.Wind, true, 0.8, "{p} of attack as damage and 2 stacks of Bleed.|Saldırının {p} kadarı hasar ve 2 yük Kanama."),
        };
        public static IReadOnlyList<ReactionDef> List { get { return All; } }
        public static ReactionDef Get(ReactionId id) { foreach (var r in All) if (r.Id == id) return r; return null; }
        /// <summary>The reaction this element causes on a target with this status, or null.</summary>
        public static ReactionDef Find(StatusId status, Element incoming)
        {
            foreach (var r in All) if (r.Incoming == incoming) foreach (var s in r.On) if (s == status) return r;
            return null;
        }
    }
}

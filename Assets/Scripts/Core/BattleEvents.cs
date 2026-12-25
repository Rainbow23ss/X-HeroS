using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    public enum DamageKind { Hit, Dot, Reaction, Counter, Bomb, Thorn }
    public enum HealSource { Skill, Leech, Regen, Reaction, Passive }

    /// <summary>
    /// Something the view must show. Events come in the order they happened; every number is already final.
    /// Unit ids 0..3 are the player's team, enemies count up from 10 and are never reused within a battle.
    /// </summary>
    public abstract class BattleEvent { }

    public sealed class WaveStarted : BattleEvent { public int Wave, WaveCount; public IReadOnlyList<int> UnitIds; }
    /// <summary>A unit entered in the middle of a wave.</summary>
    public sealed class UnitSummoned : BattleEvent { public int UnitId, SummonerId; }
    public sealed class TurnStarted : BattleEvent { public int UnitId; public bool Extra; }
    public sealed class TurnSkipped : BattleEvent { public int UnitId; public StatusId Status; }
    /// <summary>Everything up to the next SkillUsed, TurnStarted or TurnEnded belongs to this act.</summary>
    public sealed class SkillUsed : BattleEvent { public int UnitId, TargetId; public SkillDef Skill; public Element Element; public bool Counter; public IReadOnlyList<int> TargetIds; }
    public sealed class TurnEnded : BattleEvent { public int UnitId; }
    public sealed class DamageDealt : BattleEvent
    {
        public int SourceId, TargetId;
        /// <summary>Health lost. Absorbed is what the shield took on top of it.</summary>
        public int Amount, Absorbed;
        public Element Element; public DamageKind Kind; public bool Crit, Weak, Resisted;
        public int HitIndex, HpAfter, ShieldAfter;
    }
    public sealed class AttackMissed : BattleEvent { public int SourceId, TargetId, HitIndex; /// <summary>True: the target slipped away. False: the attacker was dazzled.</summary>
        public bool Dodged; }
    public sealed class Healed : BattleEvent { public int UnitId, Amount, HpAfter; public HealSource Source; }
    public sealed class ShieldChanged : BattleEvent { public int UnitId, Delta, ShieldAfter; }
    public sealed class StatusAdded : BattleEvent { public int UnitId; public StatusId Status; public int Stacks, Duration; }
    /// <summary>The status did its work this turn (damage or healing follows as its own event).</summary>
    public sealed class StatusTicked : BattleEvent { public int UnitId; public StatusId Status; public int Stacks; }
    /// <summary>Gone: ran out, used up by a reaction, or removed.</summary>
    public sealed class StatusExpired : BattleEvent { public int UnitId; public StatusId Status; }
    public sealed class StatusResisted : BattleEvent { public int UnitId; public StatusId Status; }
    public sealed class ReactionTriggered : BattleEvent { public int UnitId, SourceId; public ReactionDef Reaction; }
    public sealed class PassiveShown : BattleEvent { public int UnitId; public string Name; }
    public sealed class UnitDied : BattleEvent { public int UnitId; }
    public sealed class UnitRevived : BattleEvent { public int UnitId, HpAfter; }
    public sealed class PhaseChanged : BattleEvent { public int UnitId, Phase; public string Name, Line; public Element Element; }
    /// <summary>A push, not the normal filling.</summary>
    public sealed class GaugeChanged : BattleEvent { public int UnitId; public double Delta, Value; }
    public sealed class BattleEnded : BattleEvent { public bool Victory; }

    public sealed class StatusSnapshot { public StatusId Id; public int Stacks, Duration; }
    public sealed class SkillSnapshot { public SkillDef Skill; public int Cooldown; public bool Usable; /// <summary>Turkish reason when not usable.</summary>
        public string Reason; }
    public sealed class UnitSnapshot
    {
        public int Id; public bool Ally, Alive, Boss, Elite; public FighterDef Def; public string Name; public Element Element; public int Level, Rank, Skin;
        public int Hp, MaxHp, Shield, Phase, PhaseCount; public double Gauge, Speed; public IReadOnlyList<StatusSnapshot> Statuses; public IReadOnlyList<SkillSnapshot> Skills;
    }
    public sealed class BattleSnapshot
    {
        public BattlePhase Phase; public int Wave, WaveCount, AllyTurns;
        /// <summary>Unit that waits for the player, or -1.</summary>
        public int Acting; public IReadOnlyList<UnitSnapshot> Units;
        /// <summary>Next eight turns by unit id, predicted from the gauges.</summary>
        public IReadOnlyList<int> TurnOrder;
        public UnitSnapshot Get(int id) { foreach (var u in Units) if (u.Id == id) return u; return null; }
    }

    /// <summary>What one champion did, for the result screen.</summary>
    public sealed class Contribution { public long Damage, Healing, Taken; public int Kills; }
    /// <summary>Totals of one battle; quests, stars and the result screen read them.</summary>
    public sealed class BattleStats
    {
        public int AllyTurns, EnemyTurns, Crits, SkillsUsed, Fallen, Revived, Biggest; public long DamageDealt, DamageTaken, Healing;
        public readonly Contribution[] Team = { new Contribution(), new Contribution(), new Contribution(), new Contribution() };
        public readonly Dictionary<ReactionId, int> Reactions = new Dictionary<ReactionId, int>();
        public readonly List<Combatant> Kills = new List<Combatant>();
        public readonly HashSet<StatusId> StatusesSeen = new HashSet<StatusId>();
    }
}

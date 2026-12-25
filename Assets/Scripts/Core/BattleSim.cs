using System;
using System.Collections.Generic;
using static XHeroS.Core.Lang;

namespace XHeroS.Core
{
    public enum BattlePhase { /// <summary>Start has not been called yet.</summary>
        Ready, /// <summary>One of the team waits for an order.</summary>
        Choice, Victory, Defeat }

    /// <summary>One fighter with its real numbers, ready to enter a battle.</summary>
    public sealed class Combatant
    {
        public FighterDef Def; public Stats Stats; public Element Element; public int Level = 1, Rank = 1, Ascend, Ups, Skin; public bool Elite;
        public double Grow { get { return Balance.Grow(Math.Min(Level, 90), Rank); } }
        public string Name { get { return Fighters.EnemyName(Def, Element, Elite); } }
    }

    public sealed class BattleSetup
    {
        /// <summary>One to four champions; the first one leads. Its aura is already in the numbers.</summary>
        public List<Combatant> Team = new List<Combatant>();
        public List<List<Combatant>> Waves = new List<List<Combatant>>();
        /// <summary>What bosses can call to their side, by id.</summary>
        public Dictionary<string, Combatant> Helpers = new Dictionary<string, Combatant>();
        public ulong Seed;
    }

    public sealed class ActionResult
    {
        public bool Ok; /// <summary>Turkish reason when refused; nothing changed then.</summary>
        public string Reason; public IReadOnlyList<BattleEvent> Events = Array.Empty<BattleEvent>();
    }

    /// <summary>
    /// One battle of two teams. Turn gauges fill by speed; whoever is fullest acts. The enemies think for themselves, so every call
    /// returns everything that happened until the next champion of the player has to choose. Same setup and same calls give the same events.
    /// </summary>
    public sealed partial class BattleSim
    {
        internal sealed class Status { public StatusId Id; public int Stacks, Turns; public double Power; public bool Fresh; }
        internal sealed class Unit
        {
            public int Id, Hp, MaxHp, Shield, Phase; public bool Ally, Summoned, Saved, Elite; public Combatant Src; public FighterDef Def; public Stats S; public Element Element;
            public double Gauge, Rage = 1, Rush = 1; public int[] Cool; public readonly List<Status> Statuses = new List<Status>();
            public bool Alive { get { return Hp > 0; } }
            public bool Boss { get { return Def.Boss; } }
            public Status Find(StatusId id) { for (int i = 0; i < Statuses.Count; i++) if (Statuses[i].Id == id) return Statuses[i]; return null; }
            public bool Has(StatusId id) { return Find(id) != null; }
            public PassiveKind Passive { get { return Def.Passive == null ? PassiveKind.None : Def.Passive.Kind; } }
            public double Atk { get { return S.Atk * Rage * (Has(StatusId.Might) ? 1 + Core.Statuses.MightAtk : 1) * (Has(StatusId.Weaken) ? 1 - Core.Statuses.WeakenAtk : 1); } }
            public double Defence { get { return S.Def * (Has(StatusId.Fortify) ? 1 + Core.Statuses.FortifyDef : 1) * (Has(StatusId.Crack) ? 1 - Core.Statuses.CrackDef : 1); } }
            public double Speed { get { return Math.Max(20, S.Spd * Rush * (1 + (Has(StatusId.Haste) ? Core.Statuses.HasteSpeed : 0) - (Has(StatusId.Chill) ? Core.Statuses.ChillSlow : 0) - (Has(StatusId.Airborne) ? Core.Statuses.AirborneSlow : 0))); } }
        }

        readonly BattleSetup setup; readonly Rng rng; readonly List<Unit> allies = new List<Unit>(), enemies = new List<Unit>();
        List<BattleEvent> ev = new List<BattleEvent>();
        int wave = -1, nextId = 10; Unit acting, again; bool extra;

        public BattlePhase Phase { get; private set; }
        public BattleStats Stats { get; } = new BattleStats();
        public bool Over { get { return Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat; } }
        public int Acting { get { return Phase == BattlePhase.Choice ? acting.Id : -1; } }
        public int Alive { get { int n = 0; foreach (var u in allies) if (u.Alive) n++; return n; } }
        /// <summary>Share of its health the enemy side has lost over all waves.</summary>
        public double Progress
        {
            get
            {
                double all = 0, left = 0;
                for (int w = 0; w < setup.Waves.Count; w++) foreach (var c in setup.Waves[w]) { all += c.Stats.Hp; if (w > wave) left += c.Stats.Hp; }
                foreach (var e in enemies) if (e.Alive && !e.Summoned) left += e.Hp;
                return all <= 0 ? 0 : Math.Max(0, 1 - left / all);
            }
        }

        public BattleSim(BattleSetup s)
        {
            setup = s; rng = new Rng(s.Seed);
            for (int i = 0; i < s.Team.Count && i < Balance.TeamSize; i++) allies.Add(Make(s.Team[i], i, true));
        }

        static Unit Make(Combatant c, int id, bool ally)
        {
            var u = new Unit { Id = id, Ally = ally, Src = c, Def = c.Def, S = c.Stats, Element = c.Element, MaxHp = Math.Max(1, (int)Math.Round(c.Stats.Hp)), Elite = c.Elite, Cool = new int[c.Def.Skills.Length] };
            u.Hp = u.MaxHp;
            // Bosses open with their plain attack; their big moves come later.
            if (c.Def.Boss) for (int i = 1; i < u.Cool.Length; i++) u.Cool[i] = Math.Min(3, i + 1);
            return u;
        }

        public IReadOnlyList<BattleEvent> Start() { if (Phase != BattlePhase.Ready || allies.Count == 0) return Array.Empty<BattleEvent>(); NextWave(); Advance(); return Take(); }
        IReadOnlyList<BattleEvent> Take() { var r = ev; ev = new List<BattleEvent>(); return r; }

        // ------------------------------------------------------------------ orders

        Unit ById(int id) { foreach (var u in allies) if (u.Id == id) return u; foreach (var u in enemies) if (u.Id == id) return u; return null; }
        List<Unit> Foes(Unit u) { return u.Ally ? enemies : allies; }
        List<Unit> Friends(Unit u) { return u.Ally ? allies : enemies; }
        static int Living(List<Unit> l) { int n = 0; foreach (var u in l) if (u.Alive) n++; return n; }

        string Why(Unit u, int i)
        {
            if (i < 0 || i >= u.Def.Skills.Length) return T("There is no such skill.|Böyle bir yetenek yok.");
            var s = u.Def.Skills[i];
            if (u.Phase < s.MinPhase) return T("Not awake yet.|Henüz uyanmadı.");
            if (u.Cool[i] > 0) return T($"Ready in {u.Cool[i]} turns.|{u.Cool[i]} tur sonra hazır.");
            if (s.Aim == Aim.Fallen && Living(Friends(u)) == Friends(u).Count) return T("No ally has fallen.|Düşen dost yok.");
            return null;
        }

        /// <summary>Units the skill may be pointed at. A taunting foe leaves no other choice.</summary>
        List<Unit> Pointable(Unit u, SkillDef s)
        {
            var l = new List<Unit>();
            if (s.Aim == Aim.Enemy)
            {
                foreach (var t in Foes(u)) if (t.Alive && t.Has(StatusId.Taunt)) l.Add(t);
                if (l.Count == 0) foreach (var t in Foes(u)) if (t.Alive) l.Add(t);
            }
            else if (s.Aim == Aim.Ally) { foreach (var t in Friends(u)) if (t.Alive) l.Add(t); }
            else if (s.Aim == Aim.Fallen) { foreach (var t in Friends(u)) if (!t.Alive && !t.Summoned) l.Add(t); }
            else l.Add(u);
            return l;
        }
        public IReadOnlyList<int> Targets(int skill)
        {
            var r = new List<int>();
            if (Phase == BattlePhase.Choice && Why(acting, skill) == null && acting.Def.Skills[skill].NeedsTarget) foreach (var t in Pointable(acting, acting.Def.Skills[skill])) r.Add(t.Id);
            return r;
        }

        /// <summary>Orders the waiting champion. Target is only looked at when the skill needs one.</summary>
        public ActionResult Use(int skill, int target = -1)
        {
            if (Phase != BattlePhase.Choice) return new ActionResult { Reason = Over ? T("The battle is over.|Savaş bitti.") : T("It is not your turn.|Sıra sende değil.") };
            string why = Why(acting, skill);
            if (why != null) return new ActionResult { Reason = why };
            var s = acting.Def.Skills[skill]; var t = acting;
            if (s.NeedsTarget)
            {
                var can = Pointable(acting, s); t = can.Find(x => x.Id == target);
                if (t == null) return new ActionResult { Reason = s.Aim == Aim.Enemy && ById(target) != null && !ById(target).Ally && ById(target).Alive ? T("You must attack the taunting enemy.|Kışkırtan düşmana saldırmalısın.") : T("Choose a target.|Bir hedef seç.") };
            }
            Act(acting, skill, t); Advance();
            return new ActionResult { Ok = true, Events = Take() };
        }

        // ------------------------------------------------------------------ flow

        void NextWave()
        {
            wave++; enemies.Clear(); var ids = new List<int>();
            foreach (var c in setup.Waves[wave]) { var u = Make(c, nextId++, false); enemies.Add(u); ids.Add(u.Id); }
            ev.Add(new WaveStarted { Wave = wave + 1, WaveCount = setup.Waves.Count, UnitIds = ids });
            foreach (var u in Everyone()) if (u.Alive)
            {
                if (u.Passive == PassiveKind.Swift) Push(u, u.Def.Passive.Amount * 100);
                if (u.S.OpenShield > 0) AddShield(u, u.S.OpenShield * u.MaxHp);
            }
        }
        List<Unit> Everyone() { var l = new List<Unit>(allies); l.AddRange(enemies); return l; }

        // Runs until one of the player's champions has to choose or the battle is decided.
        void Advance()
        {
            for (int guard = 0; guard < 20000; guard++)
            {
                if (Settle()) return;
                Unit u = again; extra = u != null; again = null;
                if (u == null || !u.Alive) { extra = false; u = Fill(); }
                acting = u; u.Gauge = extra ? u.Gauge : u.Gauge - Balance.GaugeMax;
                ev.Add(new TurnStarted { UnitId = u.Id, Extra = extra });
                if (u.Ally) Stats.AllyTurns++; else Stats.EnemyTurns++;
                if (!TurnStart(u)) { if (u.Alive) EndTurn(u); continue; }
                if (u.Ally) { Phase = BattlePhase.Choice; return; }
                Think(u, out int skill, out var target); Act(u, skill, target);
            }
            Finish(false);
        }

        void Act(Unit u, int skill, Unit target)
        {
            Phase = BattlePhase.Ready;
            u.Cool[skill] = u.Def.Skills[skill].CooldownAt(u.Src.Ups);
            if (u.Ally) Stats.SkillsUsed++;
            Perform(u, u.Def.Skills[skill], target, false);
            if (u.Alive) EndTurn(u);
        }

        // Moves time forward until somebody's gauge is full, and returns that unit.
        Unit Fill()
        {
            Unit best = null; double at = 0;
            foreach (var u in Everyone()) if (u.Alive) { double t = Math.Max(0, Balance.GaugeMax - u.Gauge) / u.Speed; if (best == null || t < at - 1e-9 || (Math.Abs(t - at) <= 1e-9 && u.Gauge > best.Gauge + 1e-9)) { best = u; at = t; } }
            foreach (var u in Everyone()) if (u.Alive) u.Gauge += u.Speed * at;
            return best;
        }

        bool Settle()
        {
            if (Over) return true;
            if (Living(allies) == 0) { Finish(false); return true; }
            if (Living(enemies) == 0) { if (wave + 1 >= setup.Waves.Count) { Finish(true); return true; } NextWave(); }
            return false;
        }
        void Finish(bool won) { Phase = won ? BattlePhase.Victory : BattlePhase.Defeat; ev.Add(new BattleEnded { Victory = won }); }

        /// <summary>False when the unit loses its turn or dies.</summary>
        bool TurnStart(Unit u)
        {
            if (!extra) for (int i = 0; i < u.Cool.Length; i++) if (u.Cool[i] > 0) u.Cool[i]--;
            if (u.Has(StatusId.Regen)) { ev.Add(new StatusTicked { UnitId = u.Id, Status = StatusId.Regen, Stacks = 1 }); Heal(u, u, u.MaxHp * Statuses.RegenHeal, HealSource.Regen); }
            if (u.S.Regen > 0) Heal(u, u, u.MaxHp * u.S.Regen, HealSource.Regen);
            var burn = u.Find(StatusId.Burn);
            if (burn != null) { ev.Add(new StatusTicked { UnitId = u.Id, Status = StatusId.Burn, Stacks = burn.Stacks }); Dot(u, burn.Power * burn.Stacks, Element.Fire, DamageKind.Dot); if (!u.Alive) return false; }
            if (u.Passive == PassiveKind.Vigil) { var w = Weakest(u); if (w != null && w.Hp < w.MaxHp) { ev.Add(new PassiveShown { UnitId = u.Id, Name = u.Def.Passive.Name }); Heal(u, w, w.MaxHp * u.Def.Passive.Amount, HealSource.Passive); } }
            foreach (var id in new[] { StatusId.Frozen, StatusId.Stun }) if (u.Has(id)) { ev.Add(new TurnSkipped { UnitId = u.Id, Status = id }); return false; }
            return true;
        }

        void EndTurn(Unit u)
        {
            var bleed = u.Find(StatusId.Bleed);
            if (bleed != null) { ev.Add(new StatusTicked { UnitId = u.Id, Status = StatusId.Bleed, Stacks = bleed.Stacks }); Dot(u, bleed.Power * bleed.Stacks, Element.Earth, DamageKind.Dot); }
            for (int i = u.Statuses.Count - 1; i >= 0 && u.Alive; i--)
            {
                if (i >= u.Statuses.Count) continue;
                var s = u.Statuses[i];
                if (s.Fresh) { s.Fresh = false; continue; }
                if (--s.Turns > 0) continue;
                u.Statuses.RemoveAt(i); ev.Add(new StatusExpired { UnitId = u.Id, Status = s.Id });
                if (s.Id == StatusId.Bomb) Dot(u, s.Power, Element.Fire, DamageKind.Bomb);
            }
            ev.Add(new TurnEnded { UnitId = u.Id });
        }

        // ------------------------------------------------------------------ skills

        Unit Weakest(Unit u) { Unit w = null; foreach (var x in Friends(u)) if (x.Alive && (w == null || (double)x.Hp / x.MaxHp < (double)w.Hp / w.MaxHp)) w = x; return w; }

        void Perform(Unit u, SkillDef s, Unit main, bool counter)
        {
            var targets = new List<Unit>();
            if (s.Aim == Aim.AllEnemies || s.Aim == Aim.Random) { foreach (var t in Foes(u)) if (t.Alive) targets.Add(t); }
            else if (s.Aim == Aim.Allies) { foreach (var t in Friends(u)) if (t.Alive) targets.Add(t); }
            else targets.Add(s.Aim == Aim.Self ? u : main);
            var ids = new List<int>(); foreach (var t in targets) ids.Add(t.Id);
            ev.Add(new SkillUsed { UnitId = u.Id, TargetId = main.Id, Skill = s, Element = u.Element, Counter = counter, TargetIds = ids });
            var hit = new HashSet<Unit>(); var reacted = new HashSet<Unit>(); int fallen = 0; bool crit = false;
            if (s.Strikes)
            {
                for (int h = 0; h < s.Hits && u.Alive; h++)
                {
                    if (s.Aim == Aim.Random) { var live = targets.FindAll(x => x.Alive); if (live.Count == 0) break; Strike(u, s, live[rng.Next(live.Count)], h, counter, hit, reacted, ref crit); }
                    else foreach (var t in targets) if (t.Alive && u.Alive) Strike(u, s, t, h, counter, hit, reacted, ref crit);
                }
                foreach (var t in targets) if (!t.Alive) fallen++;
            }
            else foreach (var t in targets) hit.Add(t);
            if (!u.Alive) return;
            foreach (var e in s.Effects) Apply(u, s, e, targets, hit);
            if (s.Strikes && u.S.Stun > 0) foreach (var t in targets) if (t.Alive && hit.Contains(t) && rng.Chance(u.S.Stun)) Afflict(u, t, StatusId.Stun, 1, 1, 0);
            if (counter) return;
            if (fallen > 0 && u.Passive == PassiveKind.Hunter && !extra && Living(Foes(u)) > 0) { ev.Add(new PassiveShown { UnitId = u.Id, Name = u.Def.Passive.Name }); again = u; }
            if (crit && u.Passive == PassiveKind.Momentum) Push(u, u.Def.Passive.Amount * 100);
            foreach (var t in targets)
            {
                if (t.Ally == u.Ally || !t.Alive || !u.Alive || !hit.Contains(t) || Stopped(t)) continue;
                double chance = t.Has(StatusId.Riposte) ? 1 : Math.Max(t.S.Counter, t.Passive == PassiveKind.Counter ? t.Def.Passive.Amount : 0);
                if (rng.Chance(chance)) Perform(t, t.Def.Skills[0], u, true);
            }
        }
        static bool Stopped(Unit u) { return u.Has(StatusId.Frozen) || u.Has(StatusId.Stun); }

        static double Vuln(Unit t, bool struck)
        { return 1 + (t.Has(StatusId.Mark) ? Statuses.MarkVuln : 0) + (t.Has(StatusId.Curse) ? Statuses.CurseVuln : 0) + (t.Has(StatusId.Airborne) ? Statuses.AirborneVuln : 0) + (struck && t.Has(StatusId.Frozen) ? Statuses.FrozenVuln : 0); }
        double Guard(Unit t) { double g = 1; foreach (var f in Friends(t)) if (f.Alive && f.Passive == PassiveKind.Guardian) g = Math.Min(g, 1 - f.Def.Passive.Amount); return g; }
        double Drag(Unit u) { return u.Ally || Stats.AllyTurns <= Balance.LongFight ? 1 : 1 + Balance.LongFightStep * (Stats.AllyTurns - Balance.LongFight); }
        static int Harms(Unit t) { int n = 0; foreach (var x in t.Statuses) if (!Statuses.Get(x.Id).Buff) n++; return n; }
        static double CritChance(Unit u, Unit t) { return u.S.Crit + (u.Has(StatusId.Focus) ? Statuses.FocusCrit : 0) + (t.Has(StatusId.Shock) ? Statuses.ShockCrit : 0); }

        // Damage of one whole skill on one target before luck; the AI uses the same number.
        double Raw(Unit u, SkillDef s, Unit t, bool counter)
        {
            double stat = s.Scale == StatId.Def ? u.Defence * u.Rage : s.Scale == StatId.Hp ? u.MaxHp : u.Atk;
            double d = s.Power * stat * SkillDef.PowerAt(u.Src.Ups) * (counter ? Balance.CounterPower : 1);
            d *= Balance.AfterDefense(t.Defence * (1 - Math.Min(0.8, s.Pierce + u.S.Pierce)), u.Src.Grow) * Elements.Multiplier(u.Element, t.Element) * Vuln(t, true) * Guard(t) * Drag(u);
            if (t.Hp < t.MaxHp / 2) d *= 1 + s.Execute;
            if (s.PerDebuff > 0) d *= 1 + s.PerDebuff * Harms(t);
            if (u.Passive == PassiveKind.Grudge) d *= 1 + u.Def.Passive.Amount * (1 - (double)u.Hp / u.MaxHp);
            return d;
        }

        void Strike(Unit u, SkillDef s, Unit t, int h, bool counter, HashSet<Unit> hit, HashSet<Unit> reacted, ref bool anyCrit)
        {
            if (u.Has(StatusId.Dazzle) && rng.Chance(Statuses.DazzleMiss)) { ev.Add(new AttackMissed { SourceId = u.Id, TargetId = t.Id, HitIndex = h }); return; }
            if (t.Has(StatusId.Evasion) && rng.Chance(Statuses.EvasionChance)) { ev.Add(new AttackMissed { SourceId = u.Id, TargetId = t.Id, HitIndex = h, Dodged = true }); return; }
            hit.Add(t);
            bool crit = rng.Chance(CritChance(u, t)); anyCrit |= crit;
            double d = Raw(u, s, t, counter) / s.Hits * rng.Range(1 - Balance.Variance, 1 + Balance.Variance) * (crit ? 1 + u.S.CritDmg : 1), mult = Elements.Multiplier(u.Element, t.Element);
            if (crit && u.Ally) Stats.Crits++;
            int lost = Hurt(t, u, d, counter ? DamageKind.Counter : DamageKind.Hit, u.Element, crit, mult, h);
            double leech = s.Leech + u.S.Leech; if (leech > 0 && lost > 0) Heal(u, u, lost * leech, HealSource.Leech);
            if (t.Passive == PassiveKind.Thorn && lost > 0 && u.Alive && !counter) Hurt(u, t, lost * t.Def.Passive.Amount, DamageKind.Thorn, t.Element, false, 1, 0);
            if (t.Alive && !counter && reacted.Add(t)) React(u, t);
        }

        void Apply(Unit u, SkillDef s, Eff e, List<Unit> targets, HashSet<Unit> hit)
        {
            var on = new List<Unit>();
            if (e.Who == On.Self) on.Add(u); else if (e.Who == On.Allies) { foreach (var x in Friends(u)) if (x.Alive) on.Add(x); } else if (e.Who == On.Weakest) { var w = Weakest(u); if (w != null) on.Add(w); } else on.AddRange(targets);
            foreach (var t in on)
            {
                if (e.Who == On.Target && !hit.Contains(t)) continue;
                if (e.Kind == Do.Revive) { if (!t.Alive) Revive(t, e.Amount); continue; }
                if (!t.Alive || !rng.Chance(e.Chance)) continue;
                double ups = SkillDef.PowerAt(u.Src.Ups);
                switch (e.Kind)
                {
                    case Do.Status:
                        var id = e.StatusFor(u.Element);
                        if (Statuses.Get(id).Buff) AddStatus(t, id, e.Turns, e.Stacks, 0); else Afflict(u, t, id, e.Turns, e.Stacks, DotPower(u, id));
                        break;
                    case Do.Heal: Heal(u, t, t.MaxHp * e.Amount * (t.Boss ? 1 : ups), HealSource.Skill); break;
                    case Do.Shield: AddShield(t, u.MaxHp * e.Amount * ups); break;
                    case Do.Cleanse: Clear(t, e.Stacks, false); break;
                    case Do.Strip: if (!Resists(u, t)) Clear(t, e.Stacks, true); break;
                    case Do.Gauge: if (e.Amount > 0 || !Resists(u, t)) Push(t, e.Amount); break;
                    case Do.Again: if (!extra) again = u; break;
                    case Do.Refresh: for (int i = 0; i < t.Cool.Length; i++) if (t != u || i != s.Index) t.Cool[i] = Math.Max(0, t.Cool[i] - e.Turns); break;
                    case Do.Summon: Summon(u, e.Id); break;
                }
            }
        }
        double DotPower(Unit u, StatusId id) { return u.Atk * Drag(u) * (id == StatusId.Burn ? Statuses.BurnPower : id == StatusId.Bleed ? Statuses.BleedPower : id == StatusId.Bomb ? Statuses.BombPower : 0); }
        static double ResistOf(Unit u, Unit t) { return Balance.ResistChance(u.S.Acc, t.S.Res - (t.Has(StatusId.Wet) ? Statuses.WetRes : 0)); }
        bool Resists(Unit u, Unit t) { return rng.Chance(ResistOf(u, t)); }

        void Afflict(Unit u, Unit t, StatusId id, int turns, int stacks, double power)
        {
            if (!t.Alive) return;
            if (t.Has(StatusId.Ward) || Resists(u, t)) { ev.Add(new StatusResisted { UnitId = t.Id, Status = id }); return; }
            AddStatus(t, id, turns, stacks, power);
        }

        void Summon(Unit u, string id)
        {
            if (!setup.Helpers.TryGetValue(id, out var c) || Living(Friends(u)) >= 4) return;
            var n = Make(c, nextId++, u.Ally); n.Summoned = true; Friends(u).Add(n);
            ev.Add(new UnitSummoned { UnitId = n.Id, SummonerId = u.Id });
        }

        // ------------------------------------------------------------------ reactions

        void React(Unit u, Unit t)
        {
            ReactionDef r = null;
            foreach (var x in t.Statuses) { r = Reactions.Find(x.Id, u.Element); if (r != null) break; }
            if (r == null) return;
            // The entry listed first wins when several could happen.
            foreach (var d in Reactions.List) if (d.Incoming == u.Element && Array.Exists(d.On, t.Has)) { r = d; break; }
            var burn = t.Find(StatusId.Burn); double burnLeft = burn == null ? 0 : burn.Power * burn.Stacks * burn.Turns; int burnTurns = burn == null ? 0 : burn.Turns;
            ev.Add(new ReactionTriggered { UnitId = t.Id, SourceId = u.Id, Reaction = r });
            if (u.Ally) { Stats.Reactions.TryGetValue(r.Id, out int n); Stats.Reactions[r.Id] = n + 1; }
            if (r.Consumes) foreach (var s in r.On) Remove(t, s);
            double boost = u.Passive == PassiveKind.Catalyst ? 1 + u.Def.Passive.Amount : 1, atk = Math.Max(u.Atk, u.Defence * 0.9 * u.Rage) * boost;
            var foes = new List<Unit>(Foes(u));
            void Hit(Unit x, double power) { if (x.Alive) Hurt(x, u, power * atk * Balance.AfterDefense(x.Defence * (1 - Balance.ReactionPierce), u.Src.Grow) * Vuln(x, false) * Guard(x) * Drag(u), DamageKind.Reaction, r.Incoming, false, 1, 0); }
            switch (r.Id)
            {
                case ReactionId.Conduct: case ReactionId.Scald: foreach (var x in foes) Hit(x, r.Power); if (r.Id == ReactionId.Scald) AddStatus(t, StatusId.Dazzle, 1, 1, 0); break;
                case ReactionId.FlashFreeze: Hit(t, r.Power); AddStatus(t, StatusId.Frozen, 1, 1, 0); break;
                case ReactionId.Superconduct: Hit(t, r.Power); AddStatus(t, StatusId.Crack, 2, 1, 0); break;
                case ReactionId.Melt: Hit(t, r.Power); AddStatus(t, StatusId.Wet, 2, 1, 0); break;
                case ReactionId.Wildfire: foreach (var x in foes) if (x != t) AddStatus(x, StatusId.Burn, Math.Max(1, burnTurns), 1, burn.Power * boost); break;
                case ReactionId.Overload: Hit(t, r.Power); Push(t, -15); break;
                case ReactionId.MudTrap: Hit(t, r.Power); Push(t, -35); break;
                case ReactionId.Purge: Hit(t, r.Power); var w = Weakest(u); if (w != null) Heal(u, w, w.MaxHp * 0.08, HealSource.Reaction); break;
                case ReactionId.Eclipse: Hit(t, r.Power); AddStatus(t, StatusId.Weaken, 2, 1, 0); AddStatus(t, StatusId.Curse, 2, 1, 0); break;
                case ReactionId.AshHarvest: int got = Hurt(t, u, burnLeft * boost * Guard(t), DamageKind.Reaction, r.Incoming, false, 1, 0); Heal(u, u, got * 0.5, HealSource.Reaction); break;
                case ReactionId.StormEye: Hit(t, r.Power); Push(u, 25); break;
                case ReactionId.SoulEcho: Hit(t, r.Power); for (int i = u.Cool.Length - 1; i > 0; i--) if (u.Cool[i] > 0) { u.Cool[i]--; break; } break;
                case ReactionId.MagmaVein: AddStatus(t, StatusId.Bomb, 2, 1, u.Atk * Statuses.BombPower * boost); AddStatus(t, StatusId.Burn, 2, 1, u.Atk * Statuses.BurnPower); break;
                case ReactionId.Prism: Hit(t, r.Power); AddStatus(u, StatusId.Focus, 2, 1, 0); break;
                case ReactionId.IceShards: Hit(t, r.Power); AddStatus(t, StatusId.Bleed, 2, 2, u.Atk * Statuses.BleedPower); break;
                default: Hit(t, r.Power); break;
            }
        }

        // ------------------------------------------------------------------ shared changes

        void Dot(Unit t, double d, Element e, DamageKind kind) { Hurt(t, null, d * Vuln(t, false) * Guard(t), kind, e, false, 1, 0); }

        int Hurt(Unit t, Unit from, double amount, DamageKind kind, Element e, bool crit, double mult, int h)
        {
            if (!t.Alive) return 0;
            int a = (int)Math.Max(1, Math.Min(1e9, Math.Round(amount))), absorbed = Math.Min(t.Shield, a), lost = Math.Min(t.Hp, a - absorbed);
            bool saved = lost >= t.Hp && t.Passive == PassiveKind.LastStand && !t.Saved; if (saved) { lost = t.Hp - 1; t.Saved = true; }
            t.Shield -= absorbed; t.Hp -= lost;
            ev.Add(new DamageDealt { SourceId = from == null ? -1 : from.Id, TargetId = t.Id, Amount = lost, Absorbed = absorbed, Element = e, Kind = kind, Crit = crit, Weak = mult > 1.01, Resisted = mult < 0.99, HitIndex = h, HpAfter = t.Hp, ShieldAfter = t.Shield });
            if (t.Ally) { Stats.DamageTaken += lost; Stats.Team[t.Id].Taken += lost + absorbed; }
            else { Stats.DamageDealt += lost; Stats.Biggest = Math.Max(Stats.Biggest, lost); if (from != null && from.Ally) Stats.Team[from.Id].Damage += lost + absorbed; }
            if (saved) { ev.Add(new PassiveShown { UnitId = t.Id, Name = t.Def.Passive.Name }); AddShield(t, t.MaxHp * t.Def.Passive.Amount); }
            if (!t.Alive) { if (from != null && from.Ally && !t.Ally) Stats.Team[from.Id].Kills++; Die(t); } else if (t.Boss) CheckPhase(t);
            return lost;
        }

        void Die(Unit t)
        {
            t.Statuses.Clear(); t.Shield = 0; t.Gauge = 0; ev.Add(new UnitDied { UnitId = t.Id });
            if (t.Ally) { Stats.Fallen++; return; }
            if (!t.Summoned) Stats.Kills.Add(t.Src);
            if (t.Boss) foreach (var x in enemies.ToArray()) if (x.Alive && x.Summoned) { x.Hp = 0; Die(x); }
        }
        void Revive(Unit t, double share)
        {
            t.Hp = Math.Max(1, (int)Math.Round(t.MaxHp * share)); t.Gauge = 0; if (t.Ally) Stats.Revived++;
            ev.Add(new UnitRevived { UnitId = t.Id, HpAfter = t.Hp });
        }

        void CheckPhase(Unit t)
        {
            while (t.Phase < t.Def.Phases.Length && t.Hp <= t.MaxHp * t.Def.Phases[t.Phase].At)
            {
                var p = t.Def.Phases[t.Phase++]; t.Rage *= p.Attack; t.Rush *= p.Speed; if (p.NewElement.HasValue) t.Element = p.NewElement.Value;
                ev.Add(new PhaseChanged { UnitId = t.Id, Phase = t.Phase, Name = p.Name, Line = p.Line, Element = t.Element });
                Clear(t, 99, false); if (p.Buff.HasValue) AddStatus(t, p.Buff.Value, 3, 1, 0);
            }
        }

        void Heal(Unit by, Unit t, double amount, HealSource source)
        {
            if (!t.Alive) return;
            if (t.Has(StatusId.Curse)) amount *= Statuses.CurseHeal;
            int a = Math.Min(t.MaxHp - t.Hp, (int)Math.Round(amount));
            if (a <= 0) return;
            t.Hp += a; if (by.Ally) { Stats.Healing += a; Stats.Team[by.Id].Healing += a; }
            ev.Add(new Healed { UnitId = t.Id, Amount = a, HpAfter = t.Hp, Source = source });
        }

        void AddShield(Unit t, double amount)
        {
            if (!t.Alive) return;
            int before = t.Shield; t.Shield = Math.Max(t.Shield, (int)Math.Round(Math.Min(t.MaxHp * 0.6, amount)));   // shields do not add up; the bigger one stays
            if (t.Shield != before) ev.Add(new ShieldChanged { UnitId = t.Id, Delta = t.Shield - before, ShieldAfter = t.Shield });
        }

        void AddStatus(Unit t, StatusId id, int turns, int stacks, double power)
        {
            if (!t.Alive) return;
            if (t.Boss && Statuses.Stops(id)) { Push(t, -50); return; }   // halved for bosses in Push
            if (!Statuses.Get(id).Buff && t.Has(StatusId.Ward)) { ev.Add(new StatusResisted { UnitId = t.Id, Status = id }); return; }
            var def = Statuses.Get(id); var s = t.Find(id); if (s == null) { s = new Status { Id = id }; t.Statuses.Add(s); }
            s.Stacks = Math.Min(def.MaxStacks, s.Stacks + stacks); s.Turns = Math.Min(Statuses.MaxDuration, Math.Max(s.Turns, turns)); s.Power = Math.Max(s.Power, power); s.Fresh = t == acting;
            Stats.StatusesSeen.Add(id); ev.Add(new StatusAdded { UnitId = t.Id, Status = id, Stacks = s.Stacks, Duration = s.Turns });
        }
        void Remove(Unit t, StatusId id) { var s = t.Find(id); if (s == null) return; t.Statuses.Remove(s); ev.Add(new StatusExpired { UnitId = t.Id, Status = id }); }
        void Clear(Unit t, int count, bool buffs)
        {
            for (int i = 0; i < t.Statuses.Count && count > 0;) { if (Statuses.Get(t.Statuses[i].Id).Buff != buffs) { i++; continue; } Remove(t, t.Statuses[i].Id); count--; }
            if (buffs && count > 0 && t.Shield > 0) { ev.Add(new ShieldChanged { UnitId = t.Id, Delta = -t.Shield, ShieldAfter = 0 }); t.Shield = 0; }
        }
        void Push(Unit t, double delta)
        {
            if (!t.Alive) return;
            if (t.Boss && delta < 0) delta *= Balance.BossGauge;
            double before = t.Gauge;
            // May go below zero: a push right after somebody's turn still delays the next one.
            t.Gauge = Math.Max(-60, Math.Min(Balance.GaugeMax - 0.1, t.Gauge + delta));
            if (Math.Abs(t.Gauge - before) > 0.01) ev.Add(new GaugeChanged { UnitId = t.Id, Delta = t.Gauge - before, Value = Math.Max(0, t.Gauge) });
        }

        // ------------------------------------------------------------------ for the screen

        public BattleSnapshot Snapshot()
        {
            var units = new List<UnitSnapshot>();
            foreach (var u in Everyone())
            {
                var st = new List<StatusSnapshot>(); foreach (var s in u.Statuses) st.Add(new StatusSnapshot { Id = s.Id, Stacks = s.Stacks, Duration = s.Turns });
                var sk = new List<SkillSnapshot>(); for (int i = 0; i < u.Def.Skills.Length; i++) { string why = Why(u, i); sk.Add(new SkillSnapshot { Skill = u.Def.Skills[i], Cooldown = u.Cool[i], Usable = why == null, Reason = why }); }
                units.Add(new UnitSnapshot
                {
                    Id = u.Id, Ally = u.Ally, Alive = u.Alive, Boss = u.Boss, Elite = u.Elite, Def = u.Def, Name = u.Ally ? u.Def.Name : u.Src.Name, Element = u.Element, Level = u.Src.Level, Rank = u.Src.Rank, Skin = u.Src.Skin, Hp = u.Hp, MaxHp = u.MaxHp, Shield = u.Shield,
                    Phase = u.Phase, PhaseCount = u.Def.Phases.Length, Gauge = Math.Max(0, Math.Min(100, u.Gauge)), Speed = u.Speed, Statuses = st, Skills = sk
                });
            }
            return new BattleSnapshot { Phase = Phase, Wave = wave + 1, WaveCount = setup.Waves.Count, AllyTurns = Stats.AllyTurns, Acting = Acting, Units = units, TurnOrder = Order(8) };
        }

        List<int> Order(int count)
        {
            var r = new List<int>(); var live = Everyone().FindAll(u => u.Alive); if (live.Count == 0) return r;
            var g = new double[live.Count]; for (int i = 0; i < g.Length; i++) g[i] = live[i].Gauge;
            if (Phase == BattlePhase.Choice) r.Add(acting.Id);
            while (r.Count < count)
            {
                int best = 0; double at = double.MaxValue;
                for (int i = 0; i < g.Length; i++) { double t = Math.Max(0, 100 - g[i]) / live[i].Speed; if (t < at - 1e-9) { at = t; best = i; } }
                for (int i = 0; i < g.Length; i++) g[i] += live[i].Speed * at;
                g[best] -= 100; r.Add(live[best].Id);
            }
            return r;
        }
    }
}

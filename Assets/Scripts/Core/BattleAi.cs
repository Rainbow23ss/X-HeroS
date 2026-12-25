using System;
using System.Collections.Generic;

namespace XHeroS.Core
{
    /// <summary>The same head thinks for the enemies and for the team on automatic: it weighs what every possible act is worth and takes the best.</summary>
    public sealed partial class BattleSim
    {
        /// <summary>The order automatic play would give now. False when nobody waits.</summary>
        public bool Suggest(out int skill, out int target)
        {
            skill = 0; target = -1;
            if (Phase != BattlePhase.Choice) return false;
            Think(acting, out skill, out var t); target = t.Id;
            return true;
        }
        /// <summary>Plays to the end on automatic.</summary>
        public BattlePhase RunAuto() { Start(); while (Phase == BattlePhase.Choice) { Suggest(out int s, out int t); Use(s, t); } return Phase; }

        void Think(Unit u, out int skill, out Unit target)
        {
            double best = double.MinValue; skill = 0; target = null;
            for (int i = 0; i < u.Def.Skills.Length; i++)
            {
                if (Why(u, i) != null) continue;
                var s = u.Def.Skills[i];
                foreach (var t in Pointable(u, s)) { double v = Worth(u, s, t) + (i > 0 ? 1.5 : 0); if (v > best + 1e-9) { best = v; skill = i; target = t; } }
            }
        }

        double Worth(Unit u, SkillDef s, Unit main)
        {
            double v = 0; var foes = Foes(u); var friends = Friends(u);
            var hit = new List<Unit>();
            if (s.Aim == Aim.Enemy) hit.Add(main); else if (s.Aim == Aim.AllEnemies || s.Aim == Aim.Random) { foreach (var x in foes) if (x.Alive) hit.Add(x); }
            if (s.Strikes)
            {
                double unit = Math.Max(1, u.Atk * 1.6), share = s.Aim == Aim.Random ? 1.0 / hit.Count : 1;
                foreach (var t in hit)
                {
                    double d = Raw(u, s, t, false) * share * (1 + Math.Min(1, CritChance(u, t)) * u.S.CritDmg), left = t.Hp + t.Shield;
                    v += 10 * Math.Min(d, left) / unit + (d >= left ? 14 : 5.0 * (1 - left / (t.MaxHp + (double)t.Shield)));
                    foreach (var r in Reactions.List) if (r.Incoming == u.Element && Array.Exists(r.On, t.Has)) { v += 3 + 3.5 * r.Power; break; }
                }
            }
            foreach (var e in s.Effects)
            {
                var on = new List<Unit>();
                if (e.Who == On.Self) on.Add(u); else if (e.Who == On.Allies) { foreach (var x in friends) if (x.Alive) on.Add(x); } else if (e.Who == On.Weakest) { var w = Weakest(u); if (w != null) on.Add(w); }
                else if (hit.Count > 0) on.AddRange(hit); else if (s.Aim == Aim.Allies) { foreach (var x in friends) if (x.Alive) on.Add(x); } else on.Add(s.Aim == Aim.Self ? u : main);
                foreach (var t in on) v += e.Chance * Gain(u, t, e) * (e.Harmful ? 1 - ResistOf(u, t) : 1);
            }
            return v;
        }

        static double Gain(Unit u, Unit t, Eff e)
        {
            double missing = 1 - (double)t.Hp / t.MaxHp;
            switch (e.Kind)
            {
                case Do.Status:
                    var id = e.StatusFor(u.Element); var had = t.Find(id); bool stacks = Statuses.Get(id).MaxStacks > 1;
                    if (!Statuses.Get(id).Buff && t.Has(StatusId.Ward)) return 0;
                    return Value(id, t, e.Stacks) * (had == null ? 1 : stacks ? 0.8 : had.Turns <= 1 ? 0.4 : 0.05);
                case Do.Heal: return t.Alive ? Math.Min(missing, e.Amount) * (missing > 0.6 ? 95 : missing > 0.3 ? 62 : 30) : 0;
                case Do.Shield: return t.Shield > 0 ? 1 : Math.Min(0.3, e.Amount * u.MaxHp / t.MaxHp) * 42;
                case Do.Cleanse: return Math.Min(Harms(t), e.Stacks) * 4;
                case Do.Strip: return Math.Min(t.Statuses.Count - Harms(t), e.Stacks) * 5 + (t.Shield > 0 && e.Stacks > 3 ? 5 : 0);
                case Do.Gauge: return Math.Abs(e.Amount) * 0.13 * (t.Boss && e.Amount < 0 ? 0.6 : 1);
                case Do.Revive: return t.Alive ? 0 : 48;
                case Do.Again: return 11;
                case Do.Refresh: return 4;
                default: return 14;
            }
        }

        static double Value(StatusId id, Unit t, int stacks)
        {
            switch (id)
            {
                case StatusId.Frozen: case StatusId.Stun: return t.Boss ? 4 : 12;
                case StatusId.Burn: return 4.0 * stacks; case StatusId.Bleed: return 3.2 * stacks; case StatusId.Bomb: return 7;
                case StatusId.Weaken: case StatusId.Crack: return t.Boss ? 9 : 6; case StatusId.Mark: return 7; case StatusId.Dazzle: return 6;
                case StatusId.Chill: return 4.5; case StatusId.Shock: case StatusId.Airborne: case StatusId.Curse: return 3; case StatusId.Wet: return 2.5;
                case StatusId.Might: return 7; case StatusId.Haste: return 6; case StatusId.Focus: return 5; case StatusId.Fortify: return 4; case StatusId.Evasion: return 5; case StatusId.Riposte: return 4;
                case StatusId.Taunt: return t.Hp > t.MaxHp / 2 ? 7 : 0; case StatusId.Ward: return 4; case StatusId.Regen: return 3 + 12 * (1 - (double)t.Hp / t.MaxHp);
                default: return 2;
            }
        }
    }
}

using System.Collections.Generic;

namespace XHeroS.Core
{
    /// <summary>How well champions fit together: the bond of equal elements, reactions they can start for each other, and roles that cover each other.</summary>
    public sealed class SynergyView
    {
        public double Bond; public List<ReactionDef> Reactions = new List<ReactionDef>(); public bool Support, Front, Attack;
        /// <summary>1 = nothing in common; every point above is a share of extra strength.</summary>
        public double Total;
    }
    public static class Synergy
    {
        /// <summary>Whether a skill of this champion can put the effect on an enemy.</summary>
        public static bool Causes(FighterDef d, StatusId s)
        {
            foreach (var k in d.Skills) foreach (var e in k.Effects) if (e.Kind == Do.Status && e.Harmful && e.StatusFor(d.Element) == s) return true;
            return false;
        }
        /// <summary>Reactions one of them prepares and another one sets off.</summary>
        public static List<ReactionDef> Between(IReadOnlyList<FighterDef> team)
        {
            var l = new List<ReactionDef>();
            foreach (var r in Reactions.List) { bool found = false; for (int a = 0; a < team.Count && !found; a++) for (int b = 0; b < team.Count && !found; b++) if (a != b && team[b].Element == r.Incoming) foreach (var s in r.On) if (Causes(team[a], s)) { found = true; l.Add(r); break; } }
            return l;
        }
        public static SynergyView Of(IReadOnlyList<Champion> team) { var l = new List<FighterDef>(); foreach (var c in team) l.Add(c.Def); return Of(l); }
        public static SynergyView Of(IReadOnlyList<FighterDef> team)
        {
            var v = new SynergyView { Reactions = Between(team) }; var e = new List<Element>();
            foreach (var d in team) { e.Add(d.Element); v.Support |= d.Role == Role.Support; v.Front |= d.Role == Role.Defense || d.Role == Role.Health; v.Attack |= d.Role == Role.Attack; }
            v.Bond = Bonds.Of(e); v.Total = 1 + v.Bond * 1.5 + 0.02 * System.Math.Min(6, v.Reactions.Count) + (v.Support ? 0.10 : 0) + (v.Front ? 0.05 : 0) + (v.Attack ? 0.08 : 0); return v;
        }
    }
}

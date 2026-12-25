using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    // The second half of the champions page and the only place where teams are built: six saved teams, and which mode fights with which.
    public class TeamPage : MetaPage
    {
        // How a stage sends the player here: the fight it is about and the team to open.
        public sealed class Way { public readonly StageId Stage; public readonly int Team; public Way(StageId stage, int team) { Stage = stage; Team = team; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<TeamPage>("team");
        protected override string Id => "champs";
        static Mode mode; int team; StageId? from; bool busy;

        public override void Open(object arg)
        {
            if (arg is StageId s) arg = new Way(s, G.Use[(int)s.Mode]);
            if (arg is Way w) { from = w.Stage; mode = w.Stage.Mode; team = w.Team; } else team = G.Use[(int)mode];
            base.Open(arg);
        }
        public override bool Back() { if (busy) return true; if (from == null) return base.Back(); Router.Go(Game.PageOf(from.Value), from.Value); return true; }

        // Champions | Teams, on both halves of the page.
        public static void Tabs(Transform p, bool teams, float x, float y, float w)
        {
            float half = (w - 10) / 2;
            Btn(p, T("Champions|Şampiyonlar"), () => { if (teams) Router.Go("champs"); }, x, y, half, 62, teams ? (Color?)null : Palette.Accent, 24);
            Btn(p, T("Teams|Takımlar"), () => { if (!teams) Router.Go("team"); }, x + half + 10, y, half, 62, teams ? Palette.Accent : (Color?)null, 24);
        }

        // The fight the numbers are about: the one the player came from, or what the mode wants next.
        StageId? Target() { if (from != null && from.Value.Mode == mode) return from; var l = S.Ahead(mode); return l.Count > 0 ? l[0] : (StageId?)null; }

        protected override void Draw()
        {
            var at = Target(); var i = at != null ? S.Info(at.Value) : null; var four = G.Teams[team]; var there = G.TeamAt(team);
            Modes(); Mine(four, there, i); Other(i, there); Everyone(four, i);
        }

        // Every mode with the team it uses; a click opens it.
        void Modes()
        {
            var head = Panel(Body, 0, 0, 420, 128); Tabs(head, true, 18, 32, 384);
            for (int k = 0; k < 4; k++)
            {
                var m = (Mode)k; int use = G.Use[k]; bool here = m == mode, open = S.Ahead(m).Count > 0 || m == Mode.Arena && Unlocks.HasArena(G);
                var b = UI.Button(null, Body, () => { mode = m; team = G.Use[(int)m]; Refresh(); }, 24, here ? Color.Lerp(Color.white, Palette.Accent, 0.45f) : Color.white, "panel"); b.GetComponent<RectTransform>().At(0, 1, 432 + k * 266, 0, 256, 128);
                Pic(b.transform, open ? ModeIcon(m) : "lock", 20, 32, 60, open ? (Color?)null : Palette.Steel); Text(b.transform, ModeName(m), 27, 92, 24, 156, 40, here ? Palette.Accent : Palette.Bone, TextAnchor.MiddleLeft, true);
                Text(b.transform, open ? TeamName(use) : T("Closed|Kapalı"), 23, 92, 64, 156, 34, open ? Palette.Good : Palette.Steel, TextAnchor.MiddleLeft, true);
            }
            Btn(Body, T("Auto set\nall modes|Bütün modları\noto ayarla"), () => { if (!busy) StartCoroutine(All()); }, 1500, 0, 364, 128, Palette.Accent, 29).Hint(T("Auto set all modes|Bütün modları oto ayarla"), T(AutoText));
        }

        // One mode per frame, so the game never seems to hang.
        IEnumerator All()
        {
            busy = true; int open = 0, news = 0; var body = UI.Modal(T("Finding the best teams|En iyi takımlar aranıyor"), 760, 300); var line = UI.Label("", body, 28); line.rectTransform.Fill();
            for (int m = 0; m < 4; m++) { if (S.Ahead((Mode)m).Count == 0) continue; open++; line.text = ModeName((Mode)m) + "…"; yield return null; yield return null; if (S.AutoTeam((Mode)m).Ok) news++; }
            while (Router.ModalOpen) { UI.CloseModal(); yield return null; }
            busy = false; team = G.Use[(int)mode];
            Do(news > 0 ? Result.Yes() : Result.No(T("Every mode already has its best team.|Bütün modların en iyi takımı zaten hazır.")), "ui_equip", open + T(open == 1 ? " mode is ready.| mod hazır." : " modes are ready, each with its own best team.| mod hazır, her birinin kendi en iyi takımı var."));
        }

        // The open team: who goes and who leads.
        void Mine(int[] four, List<Champion> there, StageInfo i)
        {
            var p = Panel(Body, 0, 140, 1204, 404); int auto = GameState.AutoTeamOf(mode);
            for (int k = 0; k <= GameState.SavedTeams; k++) { int n = k < GameState.SavedTeams ? k : auto; var b = Btn(p, TeamName(n), () => { team = n; Refresh(); }, 24 + k * 166, 16, 160, 56, n == team ? Palette.Accent : (Color?)null, 23); if (n == G.Use[(int)mode]) UI.Icon("Icons/check", b.transform, 32, Palette.Good).rectTransform.At(1, 1, 4, 4, 32, 32); }
            for (int k = 0; k < 4; k++)
            {
                int place = k; var c = G.FindChampion(four[k]); float x = 28 + k * 214;
                if (c == null) Put(Cards.Empty(p, 190, T("Empty\n\nPick a champion below|Boş\n\nAşağıdan şampiyon seç"), null), x, 84);
                else Put(Cards.Card(p, c, 190, () => Do(S.SetPlace(team, place, 0), "ui_back"), true), x, 84);
                if (k == 0) { var tag = UI.Skin("seal", p, Palette.Accent); tag.raycastTarget = false; tag.rectTransform.At(0, 1, x + 37, -72, 116, 42); UI.Label(T("Leader|Lider"), tag.transform, 21, Palette.Ink, TextAnchor.MiddleCenter, true).rectTransform.Fill(0, 5, 0, 0); }
                else if (c != null) Btn(p, T("Make leader|Lider yap"), () => Do(S.SetPlace(team, 0, c.Uid), "ui_equip"), x + 21, 338, 148, 48, null, 20);
            }
            const float r = 890, w = 290; var v = Synergy.Of(there); var lead = G.FindChampion(four[0]);
            Text(p, T("Power|Güç"), 22, r, 84, w, 32, Palette.Steel); Text(p, Short(S.PowerOfTeam(team, i?.Id)), 38, r, 110, w, 50, Strong(there, i), TextAnchor.MiddleLeft, true);
            Btn(p, v.Bond > 0 ? T("Bond +|Bağ +") + Names.Percent(v.Bond) : T("No bond|Bağ yok"), () => UI.Toast(T(Bonds.Rule), null, 1300), r, 168, w, 54, v.Bond > 0 ? Palette.Good : (Color?)null, 22).Hint(T("Synergy|Sinerji"), () => Fit(v));
            Text(p, lead == null ? "" : lead.Def.Aura != null ? T("Leader aura: |Lider aurası: ") + lead.Def.Aura.Text : T("This leader has no aura.|Bu liderin aurası yok."), 20, r, 230, w, 100, lead?.Def.Aura != null ? Palette.Accent : Palette.Steel, TextAnchor.UpperLeft);
            Btn(p, T("Clear|Boşalt"), Clear, r, 338, w, 48, null, 20, there.Count > 0 && !G.InUse(team));
        }
        Color Strong(List<Champion> there, StageInfo i) { if (i == null || there.Count == 0) return Palette.Bone; int p = S.PowerOfTeam(team, i.Id); return p >= i.EnemyPower ? Palette.Good : p >= i.EnemyPower * 0.8f ? Palette.Accent : Palette.Bad; }
        void Clear() { var r = Result.Yes(); for (int k = 0; k < 4 && r.Ok; k++) r = S.SetPlace(team, k, 0); Do(r, "ui_back"); }

        // The chosen mode: what waits there, and the two buttons that bring a team to it.
        void Other(StageInfo i, List<Champion> there)
        {
            var p = Panel(Body, 1216, 140, 648, 404); const float w = 592; bool used = G.Use[(int)mode] == team;
            Text(p, ModeName(mode), 32, 28, 16, 300, 46, Palette.Bone, TextAnchor.MiddleLeft, true);
            if (i == null) Text(p, Unlocks.WhyStage(G, mode == Mode.Tower ? StageId.Tower(1) : mode == Mode.Lair ? StageId.Lair(0, 0) : StageId.Arena(0)) ?? "", 24, 28, 90, w, 120, Palette.Steel, TextAnchor.MiddleCenter, true);
            else
            {
                Text(p, T("Enemy power |Düşman gücü ") + Short(i.EnemyPower), 23, 300, 16, 320, 46, Palette.Steel, TextAnchor.MiddleRight, true);
                Text(p, mode == Mode.Arena ? i.Name : i.Id.Label + "  " + i.Name, 23, 28, 60, w, 34, Palette.Accent, TextAnchor.MiddleLeft, true); var last = i.Waves[i.Waves.Count - 1];
                for (int k = 0; k < last.Count; k++) { var e = last[k]; Put(Cards.Tile(p, e.Def, e.Element, 108, e.Def.Boss ? Palette.Bad : Palette.Steel, () => Meet(e), T("Lv |Sv ") + e.Level), 28 + k * 118, 100); }
            }
            Btn(p, used ? T("In use here|Burada kullanılıyor") : T("Use in |Kullan: ") + ModeName(mode), () => Do(S.UseTeam(mode, team), "ui_equip", ModeName(mode) + ": " + TeamName(team)), 28, 224, w, 68, used ? (Color?)null : Palette.Good, 25, !used && there.Count > 0);
            float half = from != null ? (w - 12) / 2 : w;
            Btn(p, T("Auto best|Oto en iyi"), Best, 28, 304, half, 78, Palette.Accent, 27, i != null).Hint(T("Auto best|Oto en iyi"), T("Fills the open team with the best four for this mode.\n|Açık olan takımı bu mod için en iyi dört şampiyonla doldurur.\n") + T(AutoText));
            if (from != null) Btn(p, T("Back to the fight|Savaşa dön"), () => Back(), 40 + half, 304, half, 78, Palette.Hero, 26);
        }
        void Best()
        {
            StageId? exact = from != null && from.Value.Mode == mode ? from : null;
            var r = team != GameState.AutoTeamOf(mode) ? S.FillTeam(team, mode, exact) : exact != null ? S.AutoTeam(exact.Value) : S.AutoTeam(mode);
            Do(r, "ui_equip", ModeName(mode) + T(": the best four are in this team.|: en iyi dörtlü bu takımda."));
        }

        void Everyone(int[] four, StageInfo i)
        {
            var all = Panel(Body, 0, 556, 1864, High - 556, "panel_dark"); var weak = i == null ? new List<Element>() : i.Waves.SelectMany(w => w).SelectMany(e => Elements.WeakTo(e.Element)).ToList();
            Text(all, T("Your champions|Şampiyonların"), 26, 28, 10, 400, 40, Palette.Bone, TextAnchor.MiddleLeft, true); if (i != null) Text(all, T("An arrow marks champions that are strong against the enemy above|Yukarıdaki düşmana üstün olanlar ok işaretli"), 21, 900, 12, 936, 36, Palette.Steel, TextAnchor.MiddleRight);
            var list = Scroll(all, "team", 16, 52, 1832, High - 556 - 62, 12, true, new Vector2(144, 187));
            foreach (var c in G.Champions.OrderByDescending(c => Array.IndexOf(four, c.Uid) >= 0).ThenByDescending(c => G.PowerOf(c)))
            {
                bool on = Array.IndexOf(four, c.Uid) >= 0; var b = Cards.Card(list, c, 144, () => Toggle(c, four), false, on);
                if (on) UI.Icon("Icons/check", b.transform, 42, Palette.Good).rectTransform.At(1, 1, -8, -8, 42, 42);
                else if (weak.Contains(c.Def.Element)) UI.Icon("Icons/st_haste", b.transform, 34, Palette.Good).rectTransform.At(1, 1, -12, -12, 34, 34);
            }
        }

        // How well the chosen ones fit together.
        static string Fit(SynergyView v)
        {
            string Has(bool yes, string what) => (yes ? "+ " : "– ") + T(what);
            return T(Bonds.Rule) + T("\nReactions they can start together: |\nBirlikte kurabildikleri tepkimeler: ") + (v.Reactions.Count == 0 ? T("none|yok") : string.Join(", ", v.Reactions.Select(r => r.Name))) + ".\n" + Has(v.Front, "front line|ön saf") + "   " + Has(v.Support, "support|destek") + "   " + Has(v.Attack, "attack|saldırı");
        }

        void Toggle(Champion c, int[] four)
        {
            int at = Array.IndexOf(four, c.Uid), free = Array.IndexOf(four, 0);
            if (at >= 0) { Do(S.SetPlace(team, at, 0), "ui_back"); return; }
            if (free < 0) { Refuse(T("The team is full. Take someone out first.|Takım dolu. Önce birini çıkar.")); return; }
            Do(S.SetPlace(team, free, c.Uid));
        }
    }
}

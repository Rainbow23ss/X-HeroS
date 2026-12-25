using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    // Everything beside the campaign: the arena, the lairs with their sets of gear, and the tower.
    public class ModesPage : MetaPage
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<ModesPage>("modes");
        protected override string Id => "modes";
        static Mode mode = Mode.Arena; static int lair, level = -1;
        string shown;
        const float Wide = 1240;

        public override void Open(object arg)
        {
            if (arg is StageId id && !id.IsCampaign) { mode = id.Mode; if (mode == Mode.Lair) { lair = id.Dungeon; level = id.Stage; } }
            base.Open(arg);
        }

        StageId At => mode == Mode.Tower ? StageId.Tower(G.TowerBest + 1) : mode == Mode.Lair ? StageId.Lair(lair, Level) : StageId.Arena(0);
        int Level => level < 0 ? Math.Min(G.LairBest[lair], Lairs.Levels - 1) : level;
        protected override void Backdrop() { shown = Dungeons.BackgroundOf(At); Showcase.Show(shown, mode == Mode.Lair ? Lairs.Get(lair).Element : Element.Light); }
        void Show(Mode m, int l = 0, int lv = -1) { mode = m; lair = l; level = lv; if (Dungeons.BackgroundOf(At) != shown) Backdrop(); Refresh(); }

        protected override void Draw()
        {
            string[] names = { "Arena", T("Lairs|İnler"), T("Endless Tower|Sonsuz Kule") }, icons = { "arena", "lair", "tower" }; Mode[] of = { Mode.Arena, Mode.Lair, Mode.Tower };
            string[] notes = { Unlocks.HasArena(G) ? XHeroS.Core.Arena.LeagueName(G.ArenaPoints) : T("Opens after 2-3|2-3 sonrası açılır"), G.LairBest.Sum() + T(" stages cleared| kademe geçildi"), Unlocks.HasTower(G) ? T("Highest floor |En yüksek kat ") + G.TowerBest : T("Opens after 2-5|2-5 sonrası açılır") };
            for (int i = 0; i < 3; i++)
            {
                var m = of[i]; var b = UI.Button(null, Body, () => Show(m), 24, m == mode ? Color.Lerp(Color.white, Palette.Accent, 0.45f) : Color.white, "panel"); b.GetComponent<RectTransform>().At(0, 1, i * 417, 0, 406, 118);
                Pic(b.transform, icons[i], 24, 22, 74); Text(b.transform, names[i], 32, 116, 16, 280, 46, m == mode ? Palette.Accent : Palette.Bone, TextAnchor.MiddleLeft, true); Text(b.transform, notes[i], 21, 116, 62, 280, 34, Palette.Steel);
            }
            if (mode == Mode.Arena) Arena(); else if (mode == Mode.Lair) Den(); else Tower();
        }

        void Arena()
        {
            int p = G.ArenaPoints, next = XHeroS.Core.Arena.NextAt(p); var head = Panel(Body, 0, 130, 1864, 130);
            Pic(head, "achievement", 28, 28, 74); Text(head, XHeroS.Core.Arena.LeagueName(p), 36, 124, 18, 400, 50, Palette.Accent, TextAnchor.MiddleLeft, true); Text(head, p + T(" points| puan"), 24, 124, 70, 400, 36, Palette.Bone);
            var bar = UI.Bar(head, Palette.Accent); bar.GetComponent<RectTransform>().At(0, 1, 430, -46, 560, 40); bar.Set(next == 0 ? 1 : p, next == 0 ? 1 : next, next == 0 ? T("Highest league|En yüksek lig") : T("Next league: |Sonraki lig: ") + p + " / " + next, true);
            Btn(head, PickText(Mode.Arena), () => PickTeam(StageId.Arena(Math.Max(0, Array.IndexOf(G.ArenaBeaten, false)))), 1080, 32, 300, 66, null, 24);
            Btn(head, T("New rivals (|Rakipleri yenile (") + Short(S.ArenaRefreshCost) + T(" gold)| altın)"), () => Do(S.RefreshArena(), "ui_buy"), 1396, 32, 440, 66, null, 22, Unlocks.HasArena(G));
            for (int i = 0; i < XHeroS.Core.Arena.Opponents; i++)
            {
                var o = S.Info(StageId.Arena(i)); int slot = i; var c = Panel(Body, i * 626, 274, 612, High - 274); string[] hard = { T("Easy|Kolay"), T("Even|Dengeli"), T("Hard|Zor") };
                Text(c, o.Name, 32, 28, 18, 400, 46, Palette.Bone, TextAnchor.MiddleLeft, true); Text(c, hard[i], 23, 420, 22, 164, 40, new[] { Palette.Good, Palette.Accent, Palette.Bad }[i], TextAnchor.MiddleRight, true);
                for (int k = 0; k < o.Waves[0].Count; k++) { var e = o.Waves[0][k]; Put(Cards.Card(c, e.Def, e.Element, e.Level, Math.Min(6, e.Rank), 0, 134, () => Meet(e)), 24 + k * 142, 78); }
                var strong = o.TeamPower >= o.EnemyPower ? Palette.Good : o.TeamPower >= o.EnemyPower * 0.8f ? Palette.Accent : Palette.Bad;
                Text(c, T("Your power|Takım gücün"), 21, 28, 272, 200, 32, Palette.Steel); Text(c, Short(o.TeamPower), 30, 28, 300, 200, 44, strong, TextAnchor.MiddleLeft, true);
                Text(c, T("Rival power|Rakip gücü"), 21, 230, 272, 200, 32, Palette.Steel); Text(c, Short(o.EnemyPower), 30, 230, 300, 200, 44, Palette.Bone, TextAnchor.MiddleLeft, true);
                Text(c, T("If you win|Kazanırsan"), 21, 420, 272, 170, 32, Palette.Steel); Text(c, "+" + XHeroS.Core.Arena.WinPoints(i), 28, 420, 300, 70, 44, Palette.Accent, TextAnchor.MiddleLeft, true); Pic(c, "medal", 494, 302, 42); Text(c, XHeroS.Core.Arena.Medals(p, i).ToString(), 26, 540, 300, 50, 44, Palette.Bone, TextAnchor.MiddleLeft, true);
                Text(c, T("A loss costs |Yenilirsen ") + XHeroS.Core.Arena.LossPoints(i) + T(" points.| puan kaybedersin."), 21, 28, 352, 560, 34, Palette.Steel);
                if (o.Open) Btn(c, T("Challenge|Meydan oku"), () => Game.Fight(StageId.Arena(slot)), 28, 424, 556, 120, Palette.Hero, 38);
                else Text(c, o.LockReason, 26, 28, 424, 556, 120, G.ArenaBeaten[i] ? Palette.Good : Palette.Bad, TextAnchor.MiddleCenter, true);
            }
        }

        void Den()
        {
            for (int i = 0; i < Lairs.Count; i++)
            {
                int n = i; var d = Lairs.Get(i); bool open = Unlocks.HasLair(G, i), here = i == lair; var boss = Fighters.Get(d.BossId);
                var b = UI.Button(null, Body, () => Show(Mode.Lair, n), 22, here ? Color.Lerp(Color.white, Palette.Accent, 0.45f) : Color.white, "panel"); b.GetComponent<RectTransform>().At(0, 1, i % 2 * 624, -(130 + i / 2 * 170), 612, 160);
                Put(Cards.Tile(b.transform, boss, d.Element, 122, open ? Palette.Of(d.Element) : Palette.Steel, () => Show(Mode.Lair, n), null, open), 20, 18);
                Text(b.transform, d.Name, 27, 158, 14, 430, 40, open ? Palette.Bone : Palette.Steel, TextAnchor.MiddleLeft, true);
                Text(b.transform, Lairs.GivesEssence(i) ? T("Essence and skill books|Öz ve yetenek kitabı") : string.Join(", ", d.Sets.Select(x => Sets.Get(x).Name)) + T(" sets| setleri"), 21, 158, 54, 436, 54, Color.Lerp(Palette.Rarity(2), Color.white, 0.35f), TextAnchor.UpperLeft);
                Text(b.transform, open ? G.LairBest[i] + " / " + Lairs.Levels + T(" stages| kademe") : T("Opens after |Sefer ") + Unlocks.ForLair(i).Label + T("| sonrası açılır"), 21, 158, 110, 436, 32, open ? Palette.Accent : Palette.Steel, TextAnchor.MiddleLeft, true);
            }
            var row = Panel(Body, 0, 648, Wide, 212);
            Text(row, T("Stage|Kademe"), 26, 28, 14, 300, 40, Palette.Bone, TextAnchor.MiddleLeft, true); Text(row, T("Higher stages drop gear with more stars.|Yüksek kademe daha çok yıldızlı ekipman verir."), 21, 400, 16, 812, 36, Palette.Steel, TextAnchor.MiddleRight);
            for (int i = 0; i < Lairs.Levels; i++)
            {
                int n = i; bool open = Unlocks.StageOpen(G, StageId.Lair(lair, i)), here = i == Level;
                var b = Btn(row, open ? (i + 1).ToString() : null, () => Show(Mode.Lair, lair, n), 28 + i * 119, 72, 110, 110, here ? Palette.Accent : i < G.LairBest[lair] ? Color.Lerp(Palette.Good, Palette.PanelLight, 0.55f) : (Color?)null, 34); if (!open) UI.Icon("Icons/lock", b.transform, 40, Palette.Steel).rectTransform.At(0.5f, 0.5f, 0, 2, 40, 40);
            }
            StageCard(S.Info(At), Wide + 20);
        }

        void Tower()
        {
            var p = Panel(Body, 0, 130, Wide, High - 130); Pic(p, "tower", 40, 40, 260);
            Text(p, Dungeons.TowerStory, 27, 340, 44, 860, 44, Palette.Bone, TextAnchor.MiddleLeft, true);
            Text(p, T("Every floor is harder than the last. On every 5th floor a boss waits with better stones. After a defeat you go on from the same floor.|Her kat bir öncekinden zorludur. Her 5. katta bir boss bekler ve daha iyi taşlar verir. Yenilirsen kaldığın kattan devam edersin."), 23, 340, 96, 860, 90, Palette.Steel, TextAnchor.UpperLeft);
            Text(p, T("Highest floor: |En yüksek kat: ") + G.TowerBest, 38, 340, 210, 860, 60, Palette.Accent, TextAnchor.MiddleLeft, true);
            Text(p, T("Next floors|Sıradaki katlar"), 25, 40, 334, 500, 40, Palette.Bone, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 6; i++)
            {
                var id = StageId.Tower(G.TowerBest + 1 + i); var w = Encounters.Build(id); var last = w[w.Count - 1]; var e = last.FirstOrDefault(x => x.Def.Boss) ?? last[0];
                Put(Cards.Card(p, e.Def, e.Element, e.Level, Math.Min(6, e.Rank), 0, 176, () => Meet(e)), 40 + i * 196, 388); Text(p, id.Label, 24, 40 + i * 196, 622, 176, 40, i == 0 ? Palette.Accent : Palette.Steel, TextAnchor.MiddleCenter, true);
            }
            StageCard(S.Info(At), Wide + 20);
        }
    }
}

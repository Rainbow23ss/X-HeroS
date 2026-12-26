using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    // The campaign: ten chapters of five stages, in three difficulties.
    public class MapPage : MetaPage
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<MapPage>("map");

        static int dungeon = -1, stage;
        static Difficulty difficulty;
        string shownBackground;
        protected override string Id => "map";
        protected override float Veil => 0.12f;
        const float Wide = 1240;

        // Opens where the player left off; a StageId as argument selects that stage.
        public override void Open(object arg)
        {
            if (arg is StageId id && id.IsCampaign) { dungeon = id.Dungeon; stage = id.Stage; difficulty = id.Difficulty; }
            else if (dungeon < 0 || !Unlocks.StageOpen(G, Chosen)) Newest();
            base.Open(arg);
        }

        public static void Reset() => dungeon = -1;

        void Newest()
        {
            difficulty = Difficulty.Normal; dungeon = 0; stage = 0;
            for (int d = 0; d < 3; d++) for (int i = 0; i < Dungeons.StageCount; i++) { var s = new StageId(i / 5, i % 5, (Difficulty)d); if (Unlocks.StageOpen(G, s)) { dungeon = s.Dungeon; stage = s.Stage; difficulty = s.Difficulty; } }
        }

        StageId Chosen => new StageId(dungeon, stage, difficulty);

        protected override void Backdrop()
        {
            shownBackground = Dungeons.BackgroundOf(Chosen);
            Showcase.Show(shownBackground, Dungeons.Get(dungeon).Element);
        }

        void Pick(int d, int s) { dungeon = d; stage = s; if (Dungeons.BackgroundOf(Chosen) != shownBackground) Backdrop(); Refresh(); }
        int FirstUncleared(int d) { for (int i = 0; i < 5; i++) if (!G.IsCleared(new StageId(d, i, difficulty))) return i; return 0; }

        protected override void Draw()
        {
            var d = Dungeons.Get(dungeon);
            // Chapters
            var strip = Panel(Body, 0, 0, Wide, 104, "panel_dark");
            for (int i = 0; i < Dungeons.Count; i++)
            {
                int n = i; bool open = Unlocks.StageOpen(G, new StageId(i, 0, difficulty)), here = i == dungeon; float size = here ? 90 : 76;
                var b = UI.Button(null, strip, () => Pick(n, FirstUncleared(n)), 20, here ? Palette.Accent : Palette.Steel, "ring"); var im = b.GetComponent<Image>(); im.type = Image.Type.Simple;
                b.GetComponent<RectTransform>().At(0, 0.5f, 22 + i * 121 + (90 - size) / 2, 0, size, size);
                if (open) UI.Icon("Icons/el_" + Elements.Id(Dungeons.Get(i).Element), b.transform, size * 0.52f, Palette.Of(Dungeons.Get(i).Element)).rectTransform.At(0.5f, 0.5f, 0, 0, size * 0.52f, size * 0.52f);
                else UI.Icon("Icons/lock", b.transform, 34, Palette.Steel).rectTransform.At(0.5f, 0.5f, 0, 0, 34, 34);
                if (open && Enumerable.Range(0, 5).All(k => G.IsCleared(new StageId(n, k, difficulty)))) UI.Icon("Icons/check", b.transform, 28, Palette.Good).rectTransform.At(1, 0, 0, 2, 28, 28);
            }
            // Name and difficulty
            var head = Panel(Body, 0, 112, Wide, 126);
            Text(head, (dungeon + 1) + ". " + d.Name, 36, 28, 10, 700, 48, Palette.Bone, TextAnchor.MiddleLeft, true);
            Text(head, d.Story, 20, 28, 60, 700, 50, Palette.Steel, TextAnchor.UpperLeft);
            for (int i = 0; i < 3; i++)
            {
                var k = (Difficulty)i; bool open = Unlocks.StageOpen(G, new StageId(0, 0, k));
                Btn(head, Names.Of(k), () => { if (!open) { Refuse(Unlocks.WhyStage(G, new StageId(0, 0, k))); return; } difficulty = k; int to = Unlocks.StageOpen(G, new StageId(dungeon, 0, k)) ? dungeon : 0; Pick(to, FirstUncleared(to)); }, 738 + i * 162, 31, 156, 62, k == difficulty ? Palette.Accent : open ? (Color?)null : Palette.Panel, 22);
            }
            Path(d);
            Chests();
            Quest();
            Camp();
            StageCard(S.Info(Chosen), Wide + 20);
        }

        // Five places on a winding road.
        static readonly Vector2[] Road = { new Vector2(130, 520), new Vector2(362, 392), new Vector2(600, 520), new Vector2(838, 392), new Vector2(1086, 470) };
        void Path(DungeonDef d)
        {
            for (int i = 0; i < 4; i++)
                for (int k = 1; k < 9; k++)
                {
                    float t = k / 9f; var a = Vector2.Lerp(Road[i], Road[i + 1], t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * (i % 2 == 0 ? 16 : -16);
                    if (t * 236 < 76 || (1 - t) * 236 < 82) continue;
                    var dot = UI.Icon("Vfx/circle", Body, 15, G.IsCleared(new StageId(dungeon, i, difficulty)) ? Palette.Accent : Palette.Alpha(Palette.Bone, 0.45f)); dot.rectTransform.At(0, 1, a.x - 7, -a.y + 7, 15, 15);
                }
            for (int i = 0; i < 5; i++)
            {
                int n = i; var info = S.Info(new StageId(dungeon, i, difficulty)); bool here = i == stage; float size = info.Boss ? 180 : 142; if (here) size += 14;
                var last = info.Waves[info.Waves.Count - 1]; var face = last.FirstOrDefault(v => v.Def.Boss) ?? last.FirstOrDefault(v => v.Elite) ?? last[i % last.Count];
                var b = UI.Button(null, Body, () => Pick(dungeon, n), 20, here ? Palette.Accent : info.Boss ? Palette.Bad : info.Cleared ? Palette.Good : Palette.Steel, "ring"); b.GetComponent<Image>().type = Image.Type.Simple;
                b.GetComponent<RectTransform>().At(0, 1, Road[i].x - size / 2, -(Road[i].y - size / 2), size, size);
                var hole = UI.Icon("Vfx/circle", b.transform, size * 0.83f, Color.Lerp(Palette.Of(face.Element), Palette.Panel, 0.4f)); hole.rectTransform.At(0.5f, 0.5f, 0, 0, size * 0.83f, size * 0.83f); hole.gameObject.AddComponent<Mask>();
                var bust = Cards.Bust(hole.transform, face.Def, face.Element, size * 0.83f, size * 0.83f, info.Open ? Color.white : new Color(0.07f, 0.06f, 0.09f)); bust.At(0.5f, 0.5f, 0, 0, size * 0.83f, size * 0.83f);
                if (!info.Open) UI.Icon("Icons/lock", b.transform, 46, Palette.Steel).rectTransform.At(0.5f, 0.5f, 0, 0, 46, 46);
                var plate = UI.Skin("panel_dark", Body); plate.raycastTarget = false; plate.rectTransform.At(0, 1, Road[i].x - 108, -(Road[i].y + size / 2 - 8), 216, 72);
                Text(plate.transform, info.Id.Label + "  " + info.Name, 20, 4, 3, 208, 36, info.Open ? Palette.Bone : Palette.Steel, TextAnchor.MiddleCenter, true);
                Stars(plate.transform, info.Stars, 64, 38, 28);
            }
        }

        void Chests()
        {
            var chest = Panel(Body, 0, 672, Wide, 80, "panel_dark"); int have = S.DungeonStars(dungeon, difficulty);
            Pic(chest, "star", 22, 18, 44, Palette.Accent); Text(chest, have + " / 15", 26, 74, 18, 110, 44, Palette.Bone, TextAnchor.MiddleLeft, true); Text(chest, T("Star chests|Yıldız sandıkları"), 22, 190, 18, 210, 44, Palette.Steel);
            for (int t = 0; t < 3; t++)
            {
                int tier = t; bool taken = (G.StarChests[(int)difficulty * 10 + dungeon] & (1 << t)) != 0, ready = !taken && have >= GameSession.StarTiers[t];
                Btn(chest, taken ? T("Opened|Açıldı") : ready ? GameSession.StarTiers[t] + T(" stars: open!| yıldız: Aç!") : GameSession.StarTiers[t] + T(" stars| yıldız"), () =>
                {
                    if (ready) Claim(S.ClaimStarChest(dungeon, difficulty, tier));
                    else UI.Toast(taken ? T("You have already opened this chest.|Bu sandığı zaten açtın.") : S.StarChestReward(dungeon, difficulty, tier).Text);
                }, 410 + t * 274, 10, 262, 62, ready ? Palette.Accent : taken ? Palette.Panel : Palette.PanelLight, 22);
            }
        }

        void Quest()
        {
            var q = S.MainQuest; bool ready = q != null && q.State == QuestState.Ready;
            var b = UI.Button(null, Body, () => Router.Go("quests"), 24, Color.white, "panel"); b.GetComponent<RectTransform>().At(0, 1, 0, -760, 790, 100);
            Pic(b.transform, "quest", 24, 22, 54); Text(b.transform, q == null ? T("The main quests are complete|Ana görevler tamamlandı") : q.Name, 25, 96, 12, 470, 36, Palette.Accent, TextAnchor.MiddleLeft, true);
            if (q == null) return;
            Text(b.transform, q.Goal, 21, 96, 48, 470, 34, Palette.Bone);
            var bar = UI.Bar(b.transform, ready ? Palette.Good : Palette.Accent); bar.GetComponent<RectTransform>().At(0, 1, 578, -32, 184, 38);
            bar.Set(q.Progress, q.Target, ready ? T("Claim!|Ödülü al!") : Math.Min(q.Progress, q.Target) + " / " + q.Target, true);
        }

        // ---------------------------------------------------------------- camp chest

        static long Now => (long)(DateTime.Now - new DateTime(1970, 1, 1)).TotalSeconds;
        static string Clock(long s) => (s / 3600) + ":" + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00");

        void Camp()
        {
            long was = G.CampSince; var v = S.CampAt(Now); if (v.Open && G.CampSince != was) Game.Save(); // the march goes on even if the game closes now
            var b = UI.Button(null, Body, () => { if (S.CampAt(Now).Open) OpenCamp(); else Refuse(T("Win a campaign stage first.|Önce bir sefer aşaması kazan.")); }, 24, Color.white, "panel"); b.GetComponent<RectTransform>().At(0, 1, 806, -760, Wide - 806, 100);
            Pic(b.transform, "chest", 12, -12, 112, v.Open ? Color.white : new Color(0.55f, 0.5f, 0.5f)); Text(b.transform, T("Camp chest|Kamp sandığı"), 25, 134, 12, 270, 36, Palette.Accent, TextAnchor.MiddleLeft, true);
            if (!v.Open) { Text(b.transform, T("Opens after the first win|İlk zaferle açılır"), 20, 134, 48, 290, 34, Palette.Steel); return; }
            var bar = UI.Bar(b.transform, Palette.Accent); bar.GetComponent<RectTransform>().At(0, 1, 134, -52, 270, 34); bar.gameObject.AddComponent<Tick>().Do = () => Fill(bar, S.CampAt(Now));
            if (v.QuickReady || v.Full >= 1) Badge(b.transform, 1);
        }
        static void Fill(Bar bar, CampView v) => bar.Set(v.Seconds, XHeroS.Core.Camp.Longest, v.Full >= 1 ? T("Full!|Doldu!") : Clock(v.Seconds) + " / 12:00:00", true);

        class Tick : MonoBehaviour { public Action Do; float next; void Update() { if (Time.unscaledTime < next) return; next = Time.unscaledTime + 1; Do(); } }

        void OpenCamp()
        {
            var body = UI.Modal(T("Camp chest|Kamp sandığı"), 900, 640); RectTransform rows = null; long shown = -1;
            UI.Icon("Icons/chest", body, 210).rectTransform.At(0, 1, 6, 6, 210, 210);
            Text(body, T("Your team marches on while you rest. The spoils grow with the furthest stage you have won.|Sen dinlenirken takımın yürür. Ganimet, kazandığın en ileri aşamaya göre büyür."), 23, 236, 6, 560, 90, Palette.Steel, TextAnchor.UpperLeft);
            var bar = UI.Bar(body, Palette.Accent); bar.GetComponent<RectTransform>().At(0, 1, 236, -112, 560, 42); rows = UI.Node("Rows", body); rows.At(0, 1, 0, -226, 804, 170);
            void Draw()
            {
                var v = S.CampAt(Now); Fill(bar, v); if (v.Seconds / 20 == shown) return; shown = v.Seconds / 20; rows.Clear();
                if (!v.Any) { Text(rows, T("The chest is still empty. Come back in a while.|Sandık henüz boş. Biraz sonra uğra."), 24, 0, 40, 804, 60, Palette.Steel, TextAnchor.MiddleCenter); return; }
                Spoils(rows, v.Gold, v.Xp, v.Shards, v.Gear, v.Stones);
            }
            body.gameObject.AddComponent<Tick>().Do = Draw; Draw(); bool quick = S.CampAt(Now).QuickReady;
            Btn(body, T("Claim|Al"), () => Empty(() => S.ClaimCamp(Now)), 0, 416, 240, 78, Palette.Accent, 28);
            Btn(body, quick ? T("Quick march: 2 hours|Hızlı yürüyüş: 2 saat") : T("Quick march: tomorrow|Hızlı yürüyüş: yarın"), () => Empty(() => S.QuickMarch(Now)), 252, 416, 360, 78, null, 23, quick);
            Btn(body, T("Close|Kapat"), UI.CloseModal, 624, 416, 180, 78, null, 26);
        }

        static void Spoils(Transform p, int gold, int xp, int shards, int gear, int[] stones)
        {
            int n = 0; void Cell(string icon, string text, Color? c = null)
            {
                float x = n % 6 * 134; n++; var cell = Panel(p, x, 0, 126, 150, "inset"); Pic(cell, icon, 29, 16, 68, c); Text(cell, text, 23, 2, 94, 122, 40, Palette.Bone, TextAnchor.MiddleCenter, true);
            }
            if (gold > 0) Cell("gold", Short(gold)); if (xp > 0) Cell("hero", Short(xp) + T(" XP| TP")); if (shards > 0) Cell("shard", shards.ToString()); if (gear > 0) Cell("slot_armor", "×" + gear, Color.Lerp(Palette.Rarity(2), Color.white, 0.3f));
            for (int i = 0; i < stones.Length; i++) if (stones[i] > 0) Cell(Cards.Icon((StoneId)i), "×" + stones[i]);
        }

        void Empty(Func<CampResult> take)
        {
            UI.CloseModal(); var r = take(); if (!Do(r, "ui_claim")) return;
            var body = UI.Modal(T("Spoils of the march|Yürüyüşün ganimeti"), 900, 560); var row = UI.Node("Rows", body); row.At(0, 1, 0, -10, 804, 160); Spoils(row, r.Gold, r.Xp, r.Shards, 0, r.Stones);
            for (int i = 0; i < r.Items.Count; i++) Put(ItemCell(body, r.Items[i], false, null, 110), i * 122, 184);
            if (r.Items.Count == 0) Text(body, T("Each champion of your campaign team gains the experience.|Deneyimi sefer takımındaki her şampiyon kazanır."), 22, 0, 200, 804, 60, Palette.Steel, TextAnchor.MiddleCenter);
            UI.Button(T("OK|Tamam"), body, UI.CloseModal, 28, Palette.Accent).GetComponent<RectTransform>().At(0.5f, 0, 0, 0, 280, 74);
        }
    }
}

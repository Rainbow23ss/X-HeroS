using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    // What the fight brought: stars, the team with its experience and its share of the work, loot and news.
    public class ResultPage : MetaPage
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<ResultPage>("result");
        protected override string Id => "result";
        protected override void Draw() { }
        protected override void Refresh() { } // drawn once: a new team only matters for the next fight
        BattleResult r;

        public override void Open(object arg)
        {
            r = arg as BattleResult;
            if (r == null || !r.Ok) { Debug.LogWarning("XH_RESULT " + r?.Reason); StartCoroutine(Leave()); return; }
            Sound.Music("map");
            var best = r.Team.OrderByDescending(t => t.Did.Damage + t.Did.Healing).First();
            Showcase.Show(Dungeons.BackgroundOf(r.Stage), best.Champion.Def.Element, new Stand(best.Champion.Def, -6.7f, 1.05f, 0.9f, false, Cards.Skin(best.Champion)));
            UI.Box("Veil", Root, Palette.Alpha(Palette.Ink, 0.12f)).rectTransform.Fill(-600, -600, -600, -600);
            Body = UI.Node("Body", Root); Body.At(0.5f, 0.5f, 0, 0, 1864, 1040);
            var tag = Panel(Body, 20, 906, 500, 110, "panel_dark"); Text(tag, r.Victory ? T("Star of the battle|Savaşın yıldızı") : T("Longest standing|En çok direnen"), 22, 0, 12, 500, 34, Palette.Steel, TextAnchor.MiddleCenter); Text(tag, best.Champion.Def.FullName, 28, 0, 46, 500, 48, Palette.Accent, TextAnchor.MiddleCenter, true);

            var p = UI.Skin("dialog", Body).rectTransform;  p.At(0, 1, 560, 0, 1290, 1040);
            Text(p, r.Victory ? T("VICTORY|ZAFER") : T("DEFEAT|YENİLGİ"), 68, 0, 24, 1290, 86, r.Victory ? Palette.Accent : Palette.Bad, TextAnchor.MiddleCenter, true).Outlined(3);
            Text(p, (r.Stage.IsCampaign ? r.Stage.Label + "  " : "") + Dungeons.NameOf(r.Stage), 25, 0, 106, 1290, 36, Palette.Steel, TextAnchor.MiddleCenter, true);
            float y = 154;
            if (r.Victory && r.Stage.IsCampaign)
            {
                for (int i = 0; i < 3; i++)
                {
                    bool on = r.StarConditions[i]; float x = 190 + i * 330;
                    var s = Pic(p, "star", x, y, 76, Palette.Alpha(Palette.Steel, 0.3f)); Text(p, r.StarTexts[i], 21, x + 84, y + 10, 230, 58, on ? Palette.Bone : Palette.Steel);
                    if (on) StartCoroutine(Pop(s, 0.4f + i * 0.25f));
                }
                y += 92;
            }
            // The team
            long most = System.Math.Max(1, r.Team.Max(t => System.Math.Max(t.Did.Damage, System.Math.Max(t.Did.Healing, t.Did.Taken))));
            for (int i = 0; i < r.Team.Count; i++)
            {
                var t = r.Team[i]; var c = Panel(p, 40 + i * 304, y, 296, 312, "inset");
                var card = Put(Cards.Card(c, t.Champion, 122, null), 10, 10); if (!t.Alive) card.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
                Text(c, t.Champion.Def.Name, 23, 142, 12, 150, 34, Palette.Bone, TextAnchor.MiddleLeft, true); if (!t.Alive) Text(c, T("Fallen|Düştü"), 20, 142, 46, 150, 30, Palette.Bad);
                var level = Text(c, t.LevelAfter > t.LevelBefore ? "+" + (t.LevelAfter - t.LevelBefore) + T(" level| seviye") : t.AtCap ? T("At cap|Sınırda") : "", 21, 142, 76, 150, 32, t.LevelAfter > t.LevelBefore ? Palette.Good : Palette.Bad, TextAnchor.MiddleLeft, true);
                Text(c, "+" + Short(t.Xp) + T(" XP| den."), 20, 142, 106, 150, 30, Palette.Steel); var bar = UI.Bar(c, Palette.Mana, false); bar.GetComponent<RectTransform>().At(0, 1, 142, -140, 140, 24);
                StartCoroutine(Fill(bar, t));
                (string, long, Color)[] did = { (T("Damage|Hasar"), t.Did.Damage, Palette.Hero), (T("Healing|Şifa"), t.Did.Healing, Palette.Good), (T("Taken|Alınan"), t.Did.Taken, Palette.Steel) };
                for (int k = 0; k < 3; k++) { Text(c, did[k].Item1, 20, 12, 178 + k * 42, 74, 34, Palette.Steel); var b = UI.Bar(c, did[k].Item3); b.GetComponent<RectTransform>().At(0, 1, 88, -(180 + k * 42), 196, 30); b.Set(did[k].Item2, most, Short(did[k].Item2), true); }
            }
            y += 326;
            // Loot
            float lx = 48; void Got(string icon, string text) { Pic(p, icon, lx, y, 48); Text(p, text, 26, lx + 54, y + 2, 120, 46, Palette.Bone, TextAnchor.MiddleLeft, true); lx += 176; }
            Got("gold", "+" + Short(r.Gold)); if (r.Shards > 0) Got("shard", "+" + r.Shards); if (r.Books > 0) Got("book", "+" + r.Books); if (r.Medals > 0) Got("medal", "+" + r.Medals); if (r.Silk > 0) Got("silk", "+" + r.Silk); for (int i = 0; i < r.Stones.Length; i++) if (r.Stones[i] > 0) Got(Cards.Icon((StoneId)i), "+" + r.Stones[i]); if (r.Points != 0) Got("arena", (r.Points > 0 ? "+" : "") + r.Points);
            y += 62; lx = 44;
            foreach (var c in r.Found.Take(3)) { Put(Cards.Card(p, c, 92, null), lx, y); lx += 104; }
            foreach (var it in r.Items.Take(7)) { Put(ItemCell(p, it, false, null, 112), lx, y + 4); lx += 122; }
            if (r.Items.Count + r.Found.Count > 0) y += 128;
            // News
            var news = r.Unlocks.Select(u => (u, Palette.Accent)).Concat(r.QuestsReady.Select(q => (T("Quest ready: |Görev tamam: ") + q, Palette.Good))).ToList();
            if (r.LevelAfter > r.LevelBefore) news.Insert(0, (T("Your account reached level |Hesap seviyen ") + r.LevelAfter + T("| oldu"), Palette.Accent));
            if (r.AutoSold > 0) news.Add((r.AutoSold + T(" items were sold because the bag was full| ekipman çanta dolu olduğu için satıldı"), Palette.Steel));
            if (r.NewRecord) news.Insert(0, (T("New tower record: floor |Yeni kule rekoru: Kat ") + r.Stage.Floor, Palette.Accent));
            // Mastery: a new skin first, then how far everybody is from the next one.
            foreach (var x in r.NewSkins) news.Insert(0, (T("New skin by mastery: |Ustalıkla yeni kostüm: ") + x.Who.Def.Name + ", " + Skins.Name(x.Who.Id, x.Skin) + T(". Put it on under Champions, Skins.|. Şampiyonlar, Kostümler bölümünden giydir."), Palette.Accent));
            int cheap = r.Silk > 0 && G.SkinsOwned == 0 ? r.Team.Min(t => Skins.Price(t.Champion.Def, 1)) : 0; if (cheap > 0 && G.Silk >= cheap && G.Silk - r.Silk < cheap) news.Insert(0, (T("You have enough moon silk for your first skin: Champions, Skins.|İlk kostümün için ay ipeğin yetiyor: Şampiyonlar, Kostümler."), Palette.Accent));
            string way = string.Join(", ", r.Team.Where(t => t.Mastery > 0).Select(t => (t, next: Enumerable.Range(1, Skins.Count).FirstOrDefault(i => !G.OwnsSkin(t.Champion.Id, i)))).Where(v => v.next > 0).Select(v => v.t.Champion.Def.Name + " " + G.Mastery(v.t.Champion.Id) + "/" + Skins.Need(v.t.Champion.Def, v.next)));
            if (way != "") news.Add((T("Mastery: |Ustalık: ") + way, Palette.Steel));
            if (!r.Victory)
            {
                if (r.Resolve > 0) news.Insert(0, (T("Resolve |Azim ") + r.Resolve + ": " + T("your team is |bu aşamada takımın ") + Names.Percent(r.Resolve * Balance.ResolveBonus) + T(" stronger on this stage| daha güçlü"), Palette.Good));
                news.Add((T("“Change team”, then “Auto best” finds champions that suit this fight.|“Takımı değiştir” içindeki “Oto en iyi” bu savaşa uygun şampiyonları bulur."), Palette.Bone)); news.Add((T("Train your champions, rank them up and give them better gear.|Şampiyonlarını eğit, rütbe atlat ve daha iyi ekipman tak."), Palette.Bone));
            }
            if (860 - y > 40) { var list = Scroll(p, "news" + Random.value, 40, y, 1210, 872 - y, 2); foreach (var n in news) { var t = UI.Label(n.Item1, list, 23, n.Item2, TextAnchor.MiddleLeft, true); t.rectTransform.sizeDelta = new Vector2(0, 34); } }
            // Next step
            var next = Next(); bool on2 = r.Victory && next != null; var back = r.Victory && next != null && r.Stage.IsCampaign ? next.Value : r.Stage;
            Btn(p, r.Stage.Mode == Mode.Arena ? T("To the arena|Arenaya dön") : T("Back|Geri dön"), () => Router.Go(Game.PageOf(back), back), 44, 892, 384, 104, null, 28);
            Btn(p, r.Victory ? T("Change team|Takımı değiştir") : T("Change team|Takımı değiştir"), () => PickTeam(r.Victory && on2 ? next.Value : r.Stage), 453, 892, 384, 104, null, 28, r.Stage.Mode != Mode.Arena || !r.Victory || true);
            if (r.Victory && !on2) Btn(p, T("Again|Tekrar"), () => Game.Fight(r.Stage), 862, 892, 384, 104, Palette.Hero, 32, r.Stage.Mode != Mode.Arena && !r.Stage.IsTower);
            else Btn(p, r.Victory ? T("Next|Sonraki") : T("Try again|Yeniden dene"), () => Game.Fight(r.Victory ? next.Value : r.Stage), 862, 892, 384, 104, Palette.Hero, 32);
        }

        IEnumerator Leave() { while (Router.Busy) yield return null; Router.Go("map"); }
        public override bool Back() { if (r != null) Router.Go(Game.PageOf(r.Stage), r.Stage); return true; }

        StageId? Next()
        {
            var i = r.Stage; StageId? id = null;
            if (i.IsTower) id = StageId.Tower(G.TowerBest + 1);
            else if (i.Mode == Mode.Lair) id = i.Stage + 1 < Lairs.Levels ? StageId.Lair(i.Dungeon, i.Stage + 1) : (StageId?)null;
            else if (i.Mode == Mode.Arena) { for (int k = 0; k < XHeroS.Core.Arena.Opponents; k++) if (id == null && !G.ArenaBeaten[k]) id = StageId.Arena(k); }
            else id = i.Index < Dungeons.StageCount - 1 ? new StageId((i.Index + 1) / 5, (i.Index + 1) % 5, i.Difficulty) : i.Difficulty < Difficulty.Mythic ? new StageId(0, 0, i.Difficulty + 1) : (StageId?)null;
            return id != null && Unlocks.StageOpen(G, id.Value) ? id : null;
        }

        IEnumerator Pop(Image s, float wait)
        {
            yield return new WaitForSecondsRealtime(wait);
            Sound.Play("star"); s.color = Palette.Accent; s.rectTransform.pivot = new Vector2(0.5f, 0.5f); s.rectTransform.anchoredPosition += new Vector2(38, -38);
            yield return Tween.Routine(0.35f, t => s.transform.localScale = Vector3.one * Mathf.LerpUnclamped(2.2f, 1, t), Ease.OutBack);
        }

        IEnumerator Fill(Bar bar, Gain g)
        {
            var c = g.Champion; int now = g.LevelBefore; float from = g.XpBefore;
            void Show(float v, int l) { bool top = l >= c.Cap; bar.Set(top ? 1 : v, top ? 1 : Balance.XpToNext(l), null, true); }
            Show(from, now); yield return new WaitForSecondsRealtime(0.4f);
            while (true)
            {
                float to = now < g.LevelAfter ? Balance.XpToNext(now) : c.Xp, a = from; int l = now;
                yield return Tween.Routine(Mathf.Clamp(1.4f / (g.LevelAfter - g.LevelBefore + 1), 0.12f, 0.6f), t => Show(Mathf.Lerp(a, to, t), l), Ease.InOut);
                if (now >= g.LevelAfter) break;
                now++; from = 0; if (now == g.LevelAfter) Sound.Play("level_up");
            }
        }
    }
}

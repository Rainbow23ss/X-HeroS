using System;
using System.Linq;
using UnityEngine;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    public class QuestsPage : MetaPage
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<QuestsPage>("quests");
        protected override string Id => "quests";

        protected override void Draw()
        {
            // Story
            var p = Panel(Body, 0, 0, 640, High);
            Text(p, T("Main quest|Ana görev"), 30, 26, 12, 380, 44, Palette.Bone, TextAnchor.MiddleLeft, true);
            Text(p, Math.Min(G.MainQuest, Quests.Main.Count) + " / " + Quests.Main.Count, 24, 420, 14, 194, 42, Palette.Steel, TextAnchor.MiddleRight, true);
            var q = S.MainQuest;
            var c = Panel(p, 20, 62, 600, 356, "inset");
            if (q == null) Text(c, T("You have finished every main quest. The tower and the notice board await.|Bütün ana görevleri tamamladın. Kule ve ilanlar seni bekliyor."), 28, 40, 40, 520, 270, Palette.Bone, TextAnchor.MiddleCenter, true);
            else
            {
                Text(c, q.Name, 32, 36, 22, 528, 46, Palette.Bone, TextAnchor.MiddleCenter, true);
                Text(c, "“" + q.Story + "”", 22, 36, 72, 528, 66, Palette.Steel, TextAnchor.MiddleCenter);
                Text(c, q.Goal, 25, 36, 140, 528, 40, Palette.Accent, TextAnchor.MiddleCenter, true);
                Progress(c, q, 36, 188, 528);
                Text(c, T("Reward: |Ödül: ") + q.Reward.Text, 20, 36, 228, 528, 52, Palette.Bone, TextAnchor.MiddleCenter);
                Btn(c, q.State == QuestState.Ready ? T("Claim|Ödülü al") : T("In progress|Sürüyor"), () => Claim(S.ClaimMain()), 170, 280, 260, 60, q.State == QuestState.Ready ? Palette.Accent : (Color?)null, 25, q.State == QuestState.Ready);
            }
            int open = S.ClaimableCount; Btn(p, open > 0 ? T("Claim all (|Hepsini al (") + open + ")" : T("Nothing to claim yet|Alınacak ödül yok"), ClaimAll, 20, 430, 600, 82, open > 0 ? Palette.Accent : (Color?)null, 30, open > 0);
            var road = Scroll(p, "road", 18, 522, 604, High - 538, 6);
            var all = S.MainQuests;
            for (int i = G.MainQuest + 1; i < all.Count; i++) Road(road, all[i], false);
            for (int i = Math.Min(G.MainQuest, all.Count) - 1; i >= 0; i--) Road(road, all[i], true);

            // Bounties
            var b = Panel(Body, 656, 0, 596, High);
            Text(b, T("Notice board|İlan tahtası"), 30, 26, 12, 400, 44, Palette.Bone, TextAnchor.MiddleLeft, true);
            var list = S.Bounties;
            for (int i = 0; i < list.Count; i++)
            {
                var o = list[i]; int s = o.Slot;
                var x = Panel(b, 20, 62 + i * 262, 556, 254, "inset");
                Pic(x, "quest", 18, 16, 50); Text(x, o.Name, 26, 80, 12, 460, 38, Palette.Bone, TextAnchor.MiddleLeft, true);
                Text(x, o.Goal, 22, 80, 50, 460, 58, Palette.Accent, TextAnchor.UpperLeft);
                Progress(x, o, 20, 104, 516);
                Text(x, T("Reward: |Ödül: ") + o.Reward.Text, 20, 20, 138, 516, 48, Palette.Bone, TextAnchor.MiddleLeft);
                Btn(x, T("Claim|Ödülü al"), () => Claim(S.ClaimBounty(s)), 18, 186, 254, 58, o.State == QuestState.Ready ? Palette.Accent : (Color?)null, 24, o.State == QuestState.Ready);
                Btn(x, T("Replace (|Değiştir (") + Short(Quests.RerollCost(G)) + T(" gold)| altın)"), () => Do(S.RerollBounty(s), "ui_buy"), 284, 186, 254, 58, null, 21);
            }

            // Achievements
            var a = Panel(Body, 1268, 0, 596, High);
            var ach = S.Achievements;
            Text(a, T("Achievements|Başarımlar"), 30, 26, 12, 340, 44, Palette.Bone, TextAnchor.MiddleLeft, true); Text(a, ach.Count(v => v.State == QuestState.Claimed) + " / " + ach.Count, 24, 380, 14, 190, 42, Palette.Steel, TextAnchor.MiddleRight, true);
            var rows = Scroll(a, "ach", 16, 62, 564, High - 78, 8);
            foreach (var v in ach.OrderBy(v => v.State == QuestState.Ready ? 0 : v.State == QuestState.Claimed ? 2 : 1))
            {
                var o = v; bool done = v.State == QuestState.Claimed, ready = v.State == QuestState.Ready;
                var r = UI.Skin("inset", rows).rectTransform; r.sizeDelta = new Vector2(0, ready ? 162 : 122);
                Pic(r, "achievement", 14, 14, 52, done || ready ? Color.white : Palette.Alpha(Palette.Steel, 0.6f));
                Text(r, v.Name, 24, 78, 8, 460, 34, done ? Palette.Good : Palette.Bone, TextAnchor.MiddleLeft, true); Text(r, v.Goal, 20, 78, 42, 460, 30, Palette.Steel);
                if (done) { Text(r, T("Complete|Tamamlandı"), 20, 78, 76, 300, 30, Palette.Good); continue; }
                if (ready) { Btn(r, T("Claim: |Al: ") + v.Reward.Text, () => Claim(S.ClaimAchievement(o.Id)), 78, 84, 460, 62, Palette.Accent, 22); continue; }
                Progress(r, v, 78, 78, 460);
            }
        }

        // Everything that is ready, in one go, with one list of what it brought.
        void ClaimAll()
        {
            var r = S.ClaimAll(); if (!Do(r, r.LevelsGained > 0 ? "level_up" : "ui_claim")) return; var t = r.Total;
            var body = UI.Modal(r.Count + T(r.Count == 1 ? " reward|" : " rewards|") + T("| ödül alındı"), 980, 640); int n = 0;
            void Cell(string icon, long v, string name) { if (v <= 0) return; var c = Panel(body, n % 6 * 148, n / 6 * 160, 140, 152, "inset"); n++; Pic(c, icon, 34, 12, 72); Text(c, "+" + Short(v), 23, 2, 98, 136, 40, Palette.Bone, TextAnchor.MiddleCenter, true); c.Hint(name, T("Added to what you own.|Sahip olduklarına eklendi.")); }
            Cell("gold", t.Gold, T("Gold|Altın")); Cell("hero", t.Xp, T("Account XP|Hesap deneyimi")); Cell("shard", t.Shards, T("Essence|Öz")); Cell("medal", t.Medals, T("Medals|Madalya")); Cell("book", t.Books, T("Skill books|Yetenek kitabı")); Cell("silk", t.Silk, T("Moon silk|Ay ipeği")); for (int i = 0; i < t.Stones.Length; i++) Cell(Cards.Icon((StoneId)i), t.Stones[i], Names.Of((StoneId)i));
            float y = (n + 5) / 6 * 160 + 6; for (int i = 0; i < r.Items.Count && i < 7; i++) Put(ItemCell(body, r.Items[i], false, null, 116), i * 126, y);
            if (r.LevelsGained > 0) UI.Label(T("Your account reached level |Hesap seviyen yükseldi: ") + G.Level, body, 26, Palette.Accent, TextAnchor.MiddleCenter, true).rectTransform.At(0.5f, 0, 0, 84, 800, 40);
            UI.Button(T("OK|Tamam"), body, UI.CloseModal, 28, Palette.Accent).GetComponent<RectTransform>().At(0.5f, 0, 0, 0, 280, 74);
        }

        static void Progress(Transform p, QuestView q, float x, float y, float w)
        {
            var bar = UI.Bar(p, q.State == QuestState.Ready ? Palette.Good : Palette.Of(Element.Water)); bar.GetComponent<RectTransform>().At(0, 1, x, -y, w, 32);
            bar.Set(q.Progress, q.Target, Math.Min(q.Progress, q.Target) + " / " + q.Target, true);
        }

        static void Road(Transform list, QuestView q, bool done)
        {
            var r = UI.Skin("inset", list).rectTransform; r.sizeDelta = new Vector2(0, 74);
            Pic(r, done ? "check" : "lock", 14, 16, 42, done ? Palette.Good : Palette.Alpha(Palette.Steel, 0.6f));
            Text(r, q.Name, 22, 70, 6, 510, 32, done ? Palette.Bone : Palette.Steel, TextAnchor.MiddleLeft, true); Text(r, q.Goal, 20, 70, 37, 510, 30, Palette.Steel);
        }
    }
}

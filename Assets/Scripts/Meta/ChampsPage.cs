using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    // All champions, and one of them close up: values, skills, gear, training.
    public class ChampsPage : MetaPage
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<ChampsPage>("champs");
        protected override string Id => "champs";
        protected override float Veil => 0.1f;
        static int chosen, tab, order; string shown; int look = -1; // look: a skin that is only tried on, -1 = what is worn
        static readonly string[] Orders = { "By power|Güce göre", "By rarity|Nadirliğe göre", "By level|Seviyeye göre", "By element|Elemente göre" };
        Champion C => G.FindChampion(chosen) ?? G.TeamOf(Mode.Campaign)[0];

        // Argument: a champion's number, or a tab as text ("0" to "3").
        public override void Open(object arg) { if (arg is int uid) chosen = uid; else if (arg is string t) tab = int.Parse(t); base.Open(arg); }
        protected override void Backdrop() { var c = C; int skin = Seen(c); shown = c.Id + skin; Showcase.Show("bg_menu", c.Def.Element, new Stand(c.Def, -0.55f, 0.92f, 0.35f, false, skin)); }
        int Seen(Champion c) => look >= 0 && tab == 3 ? look : G.SkinOf(c.Id);

        protected override void Draw()
        {
            var c = C; if (chosen != c.Uid) look = -1; chosen = c.Uid; if (shown != c.Id + Seen(c)) Backdrop();
            var left = Panel(Body, 0, 0, 560, High);
            TeamPage.Tabs(left, false, 22, 16, 516); Text(left, G.Champions.Count + " / " + Balance.RosterCap + T(" champions| şampiyon"), 22, 30, 88, 290, 40, Palette.Steel);
            Btn(left, T(Orders[order]), () => { order = (order + 1) % Orders.Length; Refresh(); }, 336, 84, 200, 50, null, 20);
            Btn(left, T("Dress strongest|En güçlüleri giydir"), Dress, 22, High - 82, 300, 64, Palette.Accent, 22).Hint(T("Dress the strongest|En güçlüleri giydir"), T("Your strongest champions get the best gear, complete sets included. The strongest one chooses first; weaker ones hand theirs over.|En güçlü şampiyonların en iyi ekipmanı ve tam setleri kuşanır. İlk seçim en güçlünündür; zayıflar taşıdığını devreder."));
            Btn(left, T("Index |Dizin ") + IndexPage.Met(G) + "/" + Fighters.Champions.Count, () => Router.Go("index"), 332, High - 82, 206, 64, null, 22);
            var list = Scroll(left, "champs", 12, 140, 540, High - 230, 10, true, new Vector2(166, 216));
            foreach (var x in Sorted()) { int uid = x.Uid; var b = Cards.Card(list, x, 166, () => { chosen = uid; look = -1; Refresh(); }, false, x == c); if (G.InAnyTeam(x)) UI.Icon("Icons/team", b.transform, 34).rectTransform.At(1, 1, -12, -12, 34, 34); if (x.Locked) UI.Icon("Icons/lock", b.transform, 26, Palette.Bone).rectTransform.At(1, 1, -14, -50, 26, 26); }
            Middle(c);
            var right = Panel(Body, 1250, 0, 614, High);
            string[] names = { T("Stats|Değerler"), T("Skills|Yetenekler"), T("Gear|Ekipman"), T("Skins|Kostümler") };
            for (int i = 0; i < 4; i++) { int n = i; Btn(right, names[i], () => { tab = n; look = -1; Refresh(); }, 18 + i * 145, 18, 142, 62, i == tab ? Palette.Accent : (Color?)null, 21); }
            if (tab == 0) Values(right, c); else if (tab == 1) Kit(Scroll(right, "kit" + c.Id, 18, 92, 580, High - 110, 10), c.Def, c.Def.Element, c.Ups, 562); else if (tab == 2) Gear(right, c); else Wardrobe(right, c);
        }

        IEnumerable<Champion> Sorted()
        {
            var l = G.Champions.OrderBy(c => 0); if (order == 1) l = G.Champions.OrderByDescending(c => c.Def.Rarity); else if (order == 2) l = G.Champions.OrderByDescending(c => c.Level); else if (order == 3) l = G.Champions.OrderBy(c => c.Def.Element);
            return l.ThenByDescending(c => G.PowerOf(c)).ThenBy(c => c.Uid);
        }

        void Middle(Champion c)
        {
            var d = c.Def; const float x = 584, w = 642;
            var plate = Panel(Body, x, 0, w, 128, "panel_dark");
            Text(plate, d.Name, 40, 0, 8, w, 54, Color.Lerp(Palette.Rarity((int)d.Rarity), Color.white, 0.25f), TextAnchor.MiddleCenter, true); Text(plate, d.Title, 23, 0, 58, w, 32, Palette.Bone, TextAnchor.MiddleCenter);
            Text(plate, Names.Of(d.Rarity) + "  ·  " + Names.Of(d.Element) + "  ·  " + Names.Of(d.Role), 21, 0, 90, w, 32, Palette.Steel, TextAnchor.MiddleCenter);
            ElBtn(plate, d.Element, 20, 26, 76); Pic(plate, Cards.Icon(d.Role), w - 84, 34, 56, Palette.Steel);
            var foot = Panel(Body, x, High - 246, w, 246);
            Ranks(foot, c, 26, 20, 38); Text(foot, T("Power |Güç ") + Short(G.PowerOf(c)), 32, 340, 14, w - 366, 48, Palette.Accent, TextAnchor.MiddleRight, true);
            Text(foot, T("Level |Seviye ") + c.Level + " / " + c.Cap, 24, 26, 68, 230, 40, Palette.Bone, TextAnchor.MiddleLeft, true);
            var bar = UI.Bar(foot, Palette.Mana); bar.GetComponent<RectTransform>().At(0, 1, 250, -72, w - 276, 34); int need = c.AtCap ? 1 : Balance.XpToNext(c.Level); bar.Set(c.AtCap ? 1 : c.Xp, need, c.AtCap ? c.Rank < Balance.MaxRank ? T("At cap: rank up|Sınırda: rütbe atlat") : T("Highest level|En yüksek seviye") : c.Xp + " / " + need, true);
            float bw = (w - 52 - 30) / 4; bool canAsc = c.Ascend < Balance.MaxAscend && c.Ascend < c.Rank; var plan = S.PlanRaise(c.Uid);
            Btn(foot, T("Train|Eğit"), () => Train(c), 26, 120, bw, 100, c.AtCap ? (Color?)null : Palette.Good, 25).Hint(T("Train|Eğit"), T("Spare champions give their experience to this one. A copy gives double and raises a skill level; the same element gives half as much again.|Fazla şampiyonlar deneyimini buna verir. Kopyası iki kat verir ve yetenek kademesi kazandırır; aynı elementten olan bir buçuk kat verir."));
            Btn(foot, T("Auto\nraise|Oto\nyükselt"), () => Raise(c), 36 + bw, 120, bw, 100, plan.Steps.Count > 0 ? Palette.Mana : (Color?)null, 25).Hint(T("Auto raise|Oto yükselt"), T("Picks the sacrifices for you: copies first, then weak champions of the same element. At the level cap it also ranks up. You see the list before anything happens.|Kimlerin harcanacağını senin yerine seçer: önce kopyalar, sonra aynı elementten zayıflar. Seviye sınırında rütbe de atlatır. Önce listeyi görüp onaylarsın."));
            Btn(foot, c.Rank >= Balance.MaxRank ? T("Rank\nfull|Rütbe\ntam") : T("Rank\nup|Rütbe\natlat"), () => Rank(c), 46 + bw * 2, 120, bw, 100, c.AtCap && c.Rank < Balance.MaxRank ? Palette.Accent : (Color?)null, 25, c.Rank < Balance.MaxRank).Hint(T("Rank up|Rütbe atlat"), T("One more star: a higher level cap and stronger stats. Needs the level cap, gold and champions with as many stars.|Bir yıldız daha: daha yüksek seviye sınırı, daha güçlü değerler. Seviye sınırına gelmek, altın ve aynı yıldızda şampiyonlar gerekir."));
            Btn(foot, c.Ascend >= Balance.MaxAscend ? T("Ascended|Uyanış\ntam") : T("Ascend|Uyandır"), () => Do(S.Ascend(c.Uid), "level_up", c.Def.Name + T(" ascended. All stats went up.| uyandı. Bütün değerleri arttı.")), 56 + bw * 3, 120, bw, 100, canAsc && G.Shards >= Balance.AscendCost(c.Ascend) ? Palette.Rarity(3) : (Color?)null, 25, canAsc).Hint(T("Ascend|Uyandır"), () => AscendText(c));
        }

        // What waking up is good for, with this champion's own numbers.
        string AscendText(Champion c)
        {
            string what = T("Awakens a star with essence. Health, attack and defense grow for good; level, gear and skills stay.|Özle bir yıldızını uyandırır. Can, saldırı ve savunma kalıcı olarak artar; seviye, ekipman ve yetenekler aynen kalır.");
            if (c.Ascend >= Balance.MaxAscend) return what + T("\nThis champion is fully ascended.|\nBu şampiyonun uyanışı tamam.");
            var more = new Champion { Id = c.Id, Rank = c.Rank, Level = c.Level, Ups = c.Ups, Ascend = c.Ascend + 1 }; var none = new List<Item>(); var a = GameState.StatsWith(c, none); var b = GameState.StatsWith(more, none);
            return what + T("\nNext: |\nSıradaki: ") + string.Join(", ", new[] { StatId.Hp, StatId.Atk, StatId.Def }.Select(s => Names.Of(s) + " +" + Names.Value(s, b[s] - a[s]))) + T("\nCost: |\nBedel: ") + Balance.AscendCost(c.Ascend) + T(" essence (you have | öz (sende ") + Short(G.Shards) + ")." + (c.Ascend >= c.Rank ? T("\nNeeds another star first: rank up.|\nÖnce bir yıldız daha gerekir: rütbe atlat.") : "");
        }

        void Dress()
        {
            var r = S.DressStrongest(); Do(r, "ui_equip", r.Ok ? r.Pieces + T(" pieces moved, | parça yer değiştirdi, ") + r.Champions + T(" champions are better dressed.| şampiyon daha iyi giyindi.") : null);
        }

        // Shows whom the raise button would spend, then does it.
        void Raise(Champion c)
        {
            var plan = S.PlanRaise(c.Uid); if (plan == null || plan.Steps.Count == 0) { Refuse(S.AutoRaise(c.Uid).Reason); return; }
            var body = UI.Modal(T("Auto raise: |Oto yükselt: ") + c.Def.Name, 1160, 800); Put(Cards.Card(body, c, 170, null), 0, 0); float x = 200;
            void Line(string name, string from, string to, float y) { Text(body, name, 24, x, y, 220, 44, Palette.Steel); Text(body, from == to ? from : from + "  →  " + to, 30, x + 220, y, 420, 44, from == to ? Palette.Bone : Palette.Good, TextAnchor.MiddleLeft, true); }
            Line(T("Level|Seviye"), c.Level.ToString(), plan.LevelAfter.ToString(), 0); Line(T("Stars|Yıldız"), c.Rank.ToString(), plan.RankAfter.ToString(), 48); Line(T("Skill level|Yetenek kademesi"), c.Ups.ToString(), plan.UpsAfter.ToString(), 96); Line(T("Gold|Altın"), Short(G.Gold), Short(G.Gold - plan.Gold), 144);
            var food = plan.Food; Text(body, food.Count + T(" champions leave for good. Teams, locked, dressed and rare ones are never touched.| şampiyon kalıcı olarak ayrılır. Takımdakilere, kilitlilere, ekipmanlılara ve nadirlere dokunulmaz."), 22, 0, 232, 1064, 38, Palette.Accent);
            var grid = Scroll(body, "raise", 0, 274, 1064, 292, 10, true, new Vector2(112, 146)); foreach (var f in food) Bonus(Cards.Card(grid, f, 112, null), c, f);
            UI.Button(T("Cancel|Vazgeç"), body, UI.CloseModal, 26).GetComponent<RectTransform>().At(0, 0, 0, 0, 320, 78);
            UI.Button(T("Raise|Yükselt"), body, () => { UI.CloseModal(); int from = c.Level, stars = c.Rank; Do(S.AutoRaise(c.Uid), "level_up", c.Def.Name + ": " + T("level |seviye ") + from + " → " + c.Level + (c.Rank > stars ? T(", stars |, yıldız ") + stars + " → " + c.Rank : "")); }, 28, Palette.Accent).GetComponent<RectTransform>().At(1, 0, 0, 0, 420, 78);
        }

        // The classic look and the two skins. A click tries one on; silk or mastery opens it for good.
        void Wardrobe(Transform p, Champion c)
        {
            var d = c.Def; int points = G.Mastery(c.Id), worn = G.SkinOf(c.Id), seen = Seen(c);
            var head = Panel(p, 18, 92, 578, 86, "inset"); Pic(head, "mastery", 14, 11, 62); Text(head, T("Mastery of |Ustalık: ") + d.Name, 23, 90, 8, 340, 34, Palette.Bone, TextAnchor.MiddleLeft, true); Text(head, points.ToString("#,0", Culture), 30, 420, 6, 118, 40, Palette.Accent, TextAnchor.MiddleRight, true);
            Text(head, T("+1 per win you watch, +2 for hard fights|İzlediğin her zafer +1, zorlu savaşlar +2"), 20, 90, 42, 474, 32, Palette.Steel);
            head.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; head.GetComponent<Button>().Hint(T("Mastery|Ustalık"), T("Grows when this champion wins with you: 1 point, or 2 in lairs, the arena and against bosses. All copies share it and it is never lost. Multi-battles give none. Rarer champions need a little more.|Bu şampiyonla kazandıkça artar: savaş başına 1 puan; inlerde, arenada ve bosslarda 2. Bütün kopyaları için ortaktır, hiç kaybolmaz. Çoklu savaş vermez. Nadir şampiyonlar biraz daha fazlasını ister."));
            for (int i = 0; i <= Skins.Count; i++)
            {
                int n = i; bool own = G.OwnsSkin(c.Id, n); int price = n == 0 ? 0 : Skins.Price(d, n), need = n == 0 ? 0 : Skins.Need(d, n);
                var row = UI.Button(null, p, () => { look = n; Refresh(); }, 20, n == seen ? Color.Lerp(Palette.PanelLight, Palette.Accent, 0.2f) : (Color?)null, "button"); row.GetComponent<RectTransform>().At(0, 1, 18, -(188 + i * 196), 578, 188); var r = row.transform;
                var card = Cards.Card(r, d, d.Element, 0, 0, 0, 126, null, false, false, n); foreach (var g in card.GetComponentsInChildren<Graphic>()) g.raycastTarget = false; foreach (var t in card.GetComponentsInChildren<Text>()) t.gameObject.SetActive(false); Put(card, 16, 10);
                Text(r, Skins.Name(c.Id, n), 27, 160, 12, 400, 42, Color.Lerp(Palette.Accent, Color.white, own ? 0.45f : 0.1f), TextAnchor.MiddleLeft, true);
                if (own)
                {
                    Text(r, n == 0 ? T("The first look|İlk görünümü") : G.Mastered(c.Id, n) ? T("Opened by mastery|Ustalıkla açıldı") : T("Bought with moon silk|Ay ipeğiyle alındı"), 21, 160, 54, 400, 34, Color.Lerp(Palette.Steel, Palette.Bone, 0.5f));
                    if (n == worn) { Pic(r, "check", 160, 108, 44, Palette.Good); Text(r, T("Worn now|Üzerinde"), 24, 212, 106, 340, 48, Palette.Good, TextAnchor.MiddleLeft, true); }
                    else Btn(r, T("Wear|Giydir"), () => { look = -1; Do(S.WearSkin(c.Id, n), "ui_equip", d.Name + ": " + Skins.Name(c.Id, n)); }, 160, 102, 398, 64, Palette.Good, 25);
                    continue;
                }
                var bar = UI.Bar(r, Palette.Good); bar.GetComponent<RectTransform>().At(0, 1, 160, -58, 398, 34); bar.Set(points, need, T("Mastery |Ustalık ") + points + " / " + need, true);
                bool can = G.Silk >= price; var buy = Btn(r, null, () => Buy(c, n), 160, 102, 398, 64, can ? Palette.Accent : (Color?)null); Pic(buy.transform, "silk", 60, 9, 42); Text(buy.transform, T("or buy for |ya da satın al: ") + price, 24, 112, 6, 270, 46, can ? Palette.Ink : Palette.Bone, TextAnchor.MiddleLeft, true);
            }
            Text(p, T("Skins are for looks only. Yours: |Kostümler yalnızca görünümü değiştirir. Sende: ") + G.SkinsOwned + " / " + Fighters.Champions.Count * Skins.Count, 21, 18, 784, 578, 56, Palette.Steel, TextAnchor.MiddleCenter);
        }

        // One question before the silk is gone.
        void Buy(Champion c, int skin)
        {
            int price = Skins.Price(c.Def, skin); if (G.Silk < price) { look = skin; Refresh(); Refuse(T("You need |Bunun için ") + (price - G.Silk) + T(" more moon silk. Win fights you watch, or master the champion.| ay ipeği daha gerekli. Savaş kazan ya da bu şampiyonda ustalaş.")); return; }
            var body = UI.Modal(c.Def.Name + ": " + Skins.Name(c.Id, skin), 820, 640); Put(Cards.Card(body, c.Def, c.Def.Element, c.Level, c.Rank, c.Ascend, 220, null, false, false, skin), 0, 10);
            Text(body, T("Price|Bedel"), 24, 256, 30, 160, 50, Palette.Steel); Pic(body, "silk", 420, 32, 46); Text(body, price.ToString(), 32, 474, 30, 200, 50, Palette.Accent, TextAnchor.MiddleLeft, true);
            Text(body, T("You keep|Sende kalır"), 24, 256, 86, 160, 50, Palette.Steel); Pic(body, "silk", 420, 88, 46); Text(body, Short(G.Silk - price), 32, 474, 86, 200, 50, Palette.Bone, TextAnchor.MiddleLeft, true);
            Text(body, T("Mastery opens this skin as well, without silk: |Bu kostüm ustalıkla, ipek harcamadan da açılır: ") + G.Mastery(c.Id) + "/" + Skins.Need(c.Def, skin) + ".", 22, 256, 156, 460, 100, Palette.Steel, TextAnchor.UpperLeft);
            UI.Button(T("Cancel|Vazgeç"), body, UI.CloseModal, 26).GetComponent<RectTransform>().At(0, 0, 0, 0, 280, 78);
            UI.Button(T("Buy and wear|Al ve giydir"), body, () => { UI.CloseModal(); look = -1; Do(S.BuySkin(c.Id, skin), "ui_buy", T("New skin: |Yeni kostüm: ") + c.Def.Name + ", " + Skins.Name(c.Id, skin)); }, 28, Palette.Accent).GetComponent<RectTransform>().At(1, 0, 0, 0, 400, 78);
        }

        // Copies and kin give more experience: a small seal on their card says how much.
        static void Bonus(Component card, Champion target, Champion food)
        {
            double k = GameSession.FeedBonus(target, food); if (k <= 1) return; var tag = UI.Skin("seal", card.transform, k >= Balance.FeedTwin ? Palette.Good : Palette.Accent); tag.raycastTarget = false; tag.rectTransform.At(1, 1, 5, 5, 60, 40);
            UI.Label("×" + Names.Fmt(k), tag.transform, 20, Palette.Ink, TextAnchor.MiddleCenter, true).rectTransform.Fill(0, 5, 0, 0);
        }

        static readonly StatId[] All = { StatId.Hp, StatId.Atk, StatId.Def, StatId.Spd, StatId.Crit, StatId.CritDmg, StatId.Acc, StatId.Res };
        void Values(Transform p, Champion c)
        {
            var full = G.StatsOf(c); var bare = GameState.StatsWith(c, new List<Item>());
            for (int i = 0; i < 8; i++)
            {
                float y = 100 + i * 44; var s = All[i]; Text(p, Names.Of(s), 23, 30, y, 230, 38, Palette.Steel); Text(p, Names.Value(s, full[s]), 25, 250, y, 150, 38, Palette.Bone, TextAnchor.MiddleRight, true);
                double more = full[s] - bare[s]; if (more > (s == StatId.Crit || s == StatId.CritDmg ? 0.004 : 0.5)) Text(p, "+" + Names.Value(s, more), 21, 420, y, 160, 38, Palette.Good);
            }
            float h = 466; if (c.Def.Aura != null) { Pic(p, "crown", 28, h, 44); Text(p, T("Leader aura: |Lider aurası: ") + c.Def.Aura.Text, 21, 84, h - 6, 500, 58, Palette.Accent); h += 66; }
            Pic(p, "book", 28, h, 44); Text(p, T("Skill level |Yetenek kademesi ") + c.Ups + " / " + Balance.MaxSkillUps, 22, 84, h, 290, 44, Palette.Bone, TextAnchor.MiddleLeft, true);
            Btn(p, c.Ups >= Balance.MaxSkillUps ? T("OK|Tamam") : T("Book (|Kitap (") + G.Books + ")", () => Do(S.UseBook(c.Uid), "ui_upgrade", T("The skills grew stronger.|Yetenekler güçlendi.")), 394, h - 6, 190, 58, G.Books > 0 && c.Ups < Balance.MaxSkillUps ? Palette.Accent : (Color?)null, 22, c.Ups < Balance.MaxSkillUps).Hint(T("Skill book|Yetenek kitabı"), T(BookText));
            Text(p, T("Each level adds 6% damage and shortens cooldowns. Training with a copy of the champion also gives a level.|Her kademe hasarı %6 artırır, bekleme süresini kısaltır. Eş şampiyonla eğitmek de kademe verir."), 20, 30, h + 58, 554, 60, Palette.Steel, TextAnchor.UpperLeft);
            Text(p, "“" + c.Def.Story + "”", 22, 30, High - 168, 554, 74, Palette.Steel, TextAnchor.MiddleCenter);
            Btn(p, c.Locked ? T("Unlock|Kilidi aç") : T("Lock|Kilitle"), () => Do(S.SetChampionLocked(c.Uid, !c.Locked), "ui_click"), 30, High - 86, 554, 62, null, 22);
        }

        void Gear(Transform p, Champion c)
        {
            for (int i = 0; i < 6; i++)
            {
                var slot = (GearSlot)i; var it = G.InSlot(c, slot); float x = 34 + i % 3 * 188, y = 98 + i / 3 * 196;
                if (it != null) { Put(ItemCell(p, it, false, () => Choose(c, slot), 150), x, y); }
                else { var b = UI.Button(null, p, () => Choose(c, slot), 20, Palette.Alpha(Color.white, 0.6f), "slot"); b.GetComponent<RectTransform>().At(0, 1, x, -y, 150, 150); UI.Icon("Icons/" + Cards.Icon(slot), b.transform, 72, Palette.Alpha(Palette.Steel, 0.4f)).rectTransform.At(0.5f, 0.5f, 0, 2, 72, 72); }
                Text(p, Names.Of(slot), 21, x, y + 150, 150, 34, Palette.Steel, TextAnchor.MiddleCenter);
            }
            Text(p, T("Sets|Setler"), 25, 30, 498, 200, 36, Palette.Bone, TextAnchor.MiddleLeft, true); float h = 538;
            var worn = Enumerable.Range(0, 6).Select(i => G.InSlot(c, (GearSlot)i)).Where(x => x != null).GroupBy(x => x.Set).OrderByDescending(g => g.Count() / Sets.Get(g.Key).Pieces).ToList();
            foreach (var g in worn) { var d = Sets.Get(g.Key); int times = g.Count() / d.Pieces; if (h > 680) break; Text(p, d.Name + " " + g.Count() + "/" + d.Pieces + (times > 1 ? " (×" + times + ")" : "") + ": " + d.Text, 21, 30, h, 554, 52, times > 0 ? Palette.Good : Palette.Steel, TextAnchor.UpperLeft); h += 52; }
            if (worn.Count == 0) Text(p, T("No gear yet. Pieces of the same set give extra power.|Henüz ekipman yok. Aynı setten parçalar takınca ek güç kazanır."), 21, 30, h, 554, 60, Palette.Steel, TextAnchor.UpperLeft);
            Btn(p, T("Equip best|En iyisini kuşan"), () => Do(S.EquipBest(c.Uid), "ui_equip", c.Def.Name + T(" put on the best gear.| en iyi ekipmanını kuşandı.")), 30, High - 98, 330, 76, Palette.Accent, 25);
            Btn(p, T("Remove all|Hepsini çıkar"), () => { bool any = false; for (int i = 0; i < 6; i++) any |= S.Unequip(c.Uid, (GearSlot)i).Ok; Do(any ? Result.Yes() : Result.No(T("No gear is equipped.|Üzerinde ekipman yok.")), "ui_back"); }, 372, High - 98, 212, 76, null, 22);
        }

        // Every item for one slot, with what it would change.
        void Choose(Champion c, GearSlot slot)
        {
            var body = UI.Modal(c.Def.Name + ": " + Names.Of(slot), 1240, 860); var now = G.InSlot(c, slot); var mine = G.StatsOf(c); int pick = now?.Uid ?? 0;
            var all = G.Items.Where(i => i.Slot == slot).OrderByDescending(i => i == now).ThenByDescending(i => GameSession.Fit(S.Preview(c, i), c.Def.Role)).ToList();
            var left = UI.Node("L", body); left.At(0, 1, 0, 0, 640, 700); var right = UI.Node("R", body); right.At(0, 1, 664, 0, 480, 700);
            Btn(body, T("Close|Kapat"), UI.CloseModal, 964, 616, 180, 76, null, 26);
            void Paint()
            {
                left.Clear(); right.Clear();
                var grid = Scroll(left, "choose" + c.Uid + slot, 0, 0, 640, 690, 10, true, new Vector2(118, 118));
                foreach (var i in all) { var it = i; ItemCell(grid, it, it.Uid == pick, () => { pick = it.Uid; Paint(); }); }
                var x = G.Find(pick); if (x == null) { Text(right, all.Count == 0 ? T("You have no gear for this slot. Lairs and the campaign give gear.|Bu yuva için ekipmanın yok. İnler ve sefer ekipman verir.") : T("Pick a piece on the left.|Soldan bir parça seç."), 24, 0, 240, 480, 100, Palette.Steel, TextAnchor.MiddleCenter); return; }
                Text(right, x.Name, 28, 0, 0, 480, 44, Color.Lerp(Palette.Rarity((int)x.Rarity), Color.white, 0.2f), TextAnchor.MiddleLeft, true); float y = 48 + ItemText(right, x, 0, 48, 480);
                if (x == now) Text(right, T("Equipped now|Şu an kuşanılı"), 23, 0, y, 480, 36, Palette.Good, TextAnchor.MiddleLeft, true);
                else foreach (var (text, better) in Compare(mine, S.Preview(c, x)).Take(8)) { Text(right, text, 22, 0, y, 480, 32, better ? Palette.Good : Palette.Bad); y += 32; }
                var owner = G.OwnerOf(x); if (owner != null && owner != c) Text(right, owner.Def.Name + T(" is wearing this; it will be taken over.| kuşanıyor; ondan alınır."), 20, 0, 574, 480, 32, Palette.Accent);
                Btn(right, x == now ? T("Remove|Çıkar") : T("Equip|Kuşan"), () => { UI.CloseModal(); if (x == now) Do(S.Unequip(c.Uid, slot), "ui_back"); else Do(S.Equip(c.Uid, x.Uid)); }, 0, 616, 288, 76, x == now ? (Color?)null : Palette.Good, 28);
            }
            Paint();
        }

        // ---------------------------------------------------------------- training

        void Train(Champion c) => Sacrifice(c, T("Training: |Eğitim: ") + c.Def.Name, 1, 0);
        void Rank(Champion c)
        {
            string why = S.WhyNoRank(c); if (why != null) { Refuse(why); return; }
            Sacrifice(c, T("Rank up: |Rütbe: ") + c.Rank + T(" stars to | yıldızdan ") + (c.Rank + 1) + T(" stars| yıldıza"), Balance.FoodRank(c.Rank), Balance.RankUpFood(c.Rank));
        }

        // Picks champions to spend. exact 0 = any number, for experience.
        void Sacrifice(Champion c, string title, int minRank, int exact)
        {
            var body = UI.Modal(title, 1240, 880); var picked = new List<int>(); var spare = S.Spare(c, minRank); if (exact > 0) picked.AddRange(spare.Take(exact).Select(x => x.Uid));
            var all = G.Champions.Where(x => x != c && x.Rank >= minRank).OrderByDescending(x => spare.Contains(x)).ThenBy(x => x.Locked || G.InAnyTeam(x)).ThenBy(x => x.Rank).ThenBy(x => x.Def.Rarity).ThenBy(x => x.Level).ToList();
            var area = UI.Node("Area", body); area.At(0.5f, 1, 0, 0, 1144, 730);
            void Paint()
            {
                area.Clear();
                Text(area, exact > 0 ? Turkish ? "En az " + minRank + " yıldızlı " + exact + " şampiyon seç. Bedel " + Short(Balance.RankUpGold(c.Rank)) + " altın." : "Pick " + exact + " champions with at least " + minRank + " stars. Cost: " + Short(Balance.RankUpGold(c.Rank)) + " gold." : T("The champions you pick leave for good and give their XP to |Seçtiklerin takımdan ayrılır, deneyimleri ") + c.Def.Name + T(". Copies ×2 and a skill level, same element ×1.5.| şampiyonuna geçer. Kopyası ×2 ve yetenek kademesi, aynı element ×1,5."), 23, 0, 0, 1144, 38, Palette.Steel);
                var grid = Scroll(area, "food", 0, 44, 1144, 566, 10, true, new Vector2(132, 172));
                foreach (var x in all)
                {
                    var f = x; bool on = picked.Contains(f.Uid), busy = f.Locked || G.InAnyTeam(f);
                    var b = Cards.Card(grid, f, 132, () => { if (on) picked.Remove(f.Uid); else if (busy) { Refuse(f.Locked ? T("This champion is locked.|Bu şampiyon kilitli.") : T("This champion is in a team.|Bu şampiyon bir takımda.")); return; } else if (exact > 0 && picked.Count >= exact) { Refuse(T("You have picked enough.|Yeterince seçtin.")); return; } else picked.Add(f.Uid); Paint(); }, false, on);
                    if (busy) { var g = b.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0.45f; } if (on) UI.Icon("Icons/check", b.transform, 44, Palette.Good).rectTransform.At(1, 1, -8, -8, 44, 44); else if (exact == 0) Bonus(b, c, f);
                }
                if (all.Count == 0) Text(area, T("No suitable champion. Find new ones on the Summon page.|Uygun şampiyonun yok. Çağrı sayfasında yeni şampiyonlar bul."), 26, 0, 280, 1144, 60, Palette.Steel, TextAnchor.MiddleCenter);
                int to = c.Level; long xp = c.Xp + S.FeedXp(c, picked); if (exact == 0) while (to < c.Cap && xp >= Balance.XpToNext(to)) { xp -= Balance.XpToNext(to); to++; }
                Text(area, exact > 0 ? picked.Count + " / " + exact + T(" picked| seçildi") : T("Level |Seviye ") + c.Level + " → " + to + (to >= c.Cap ? T(" (cap)| (sınır)") : ""), 28, 0, 622, 420, 80, to > c.Level || picked.Count == exact && exact > 0 ? Palette.Good : Palette.Bone, TextAnchor.MiddleLeft, true);
                Btn(area, T("Suggest|Öner"), () => { picked.Clear(); if (exact > 0) picked.AddRange(spare.Take(exact).Select(x => x.Uid)); else Advise(); Paint(); }, 440, 626, 200, 78, null, 25);
                Btn(area, T("Cancel|Vazgeç"), UI.CloseModal, 652, 626, 200, 78, null, 25);
                Btn(area, exact > 0 ? T("Rank up|Rütbe atlat") : T("Train|Eğit"), () =>
                {
                    int ups = c.Ups; if (exact > 0) { var r = S.RankUp(c.Uid, picked); if (r.Ok) UI.CloseModal(); Do(r, "level_up", c.Def.Name + T(" now has | artık ") + c.Rank + T(" stars!| yıldızlı!")); return; }
                    var fed = S.Feed(c.Uid, picked); if (fed.Ok) UI.CloseModal(); Do(fed, fed.LevelsGained > 0 ? "level_up" : "ui_upgrade", (fed.LevelsGained > 0 ? fed.LevelsGained + T(" levels gained.| seviye kazandı.") : "+" + Short(fed.Xp) + T(" XP.| deneyim.")) + (c.Ups > ups ? T(" Skill level | Yetenek kademesi ") + c.Ups + "." : ""));
                }, 864, 626, 280, 78, Palette.Accent, 27, exact > 0 ? picked.Count == exact : picked.Count > 0);
            }
            // The cheapest ones that fill the way to the cap. Four champions always stay: a full team.
            void Advise() { long want = -c.Xp; for (int l = c.Level; l < c.Cap; l++) want += Balance.XpToNext(l); int most = Math.Max(0, G.Champions.Count - 4); foreach (var x in spare) { if (picked.Count >= most || S.FeedXp(c, picked) >= want || x.Rank > 2 && x.Id != c.Id) break; picked.Add(x.Uid); } }
            if (exact == 0) Advise();
            Paint();
        }
    }
}

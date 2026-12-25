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
    // Shared frame of the menu pages: wallet on top, places at the bottom and a body that is rebuilt after every change.
    public abstract class MetaPage : Page
    {
        static readonly string[] Ids = { "map", "modes", "champs", "portal", "bag", "shop", "quests" };
        static readonly string[] Titles = { "Campaign|Sefer", "Arena|Meydan", "Champions|Şampiyonlar", "Summon|Çağrı", "Bag|Çanta", "Shop|Dükkân", "Quests|Görevler" };
        static readonly string[] Icons = { "map", "arena", "team", "portal", "bag", "shop", "quest" };
        static readonly Dictionary<string, float> scrolls = new Dictionary<string, float>();
        protected const float High = 860;

        protected GameSession S => Game.Session;
        protected GameState G => Game.Session.State;
        protected RectTransform Body;
        RectTransform top, nav;

        protected abstract string Id { get; }
        protected abstract void Draw();
        protected virtual float Veil => 0.35f;
        protected virtual void Backdrop() => Showcase.Show("bg_menu", Lead(G).Element);
        protected static FighterDef Lead(GameState g) => g.TeamOf(Mode.Campaign)[0].Def;

        public override void Open(object arg)
        {
            Sound.Music("map");
            Backdrop();
            UI.Box("Veil", Root, Palette.Alpha(Palette.Ink, Veil)).rectTransform.Fill(-600, -600, -600, -600);
            top = UI.Node("Top", Root); top.At(0.5f, 1, 0, 0, 1900, 90);
            Body = UI.Node("Body", Root); Body.At(0.5f, 1, 0, -94, 1864, High);
            nav = UI.Node("Nav", Root); nav.At(0.5f, 0, 0, 0, 1864, 116);
            Refresh();
        }

        public override bool Back() { Router.Go(Id == "map" ? "menu" : "map"); return true; }

        protected virtual void Refresh()
        {
            top.Clear(); nav.Clear();
            var bar = UI.Skin("beam", nav); bar.rectTransform.Fill(-10, -34, -10, 4);
            for (int i = 0; i < Ids.Length; i++)
            {
                string id = Ids[i]; bool here = id == Id;
                var b = UI.Button(null, nav, () => { if (!here) Router.Go(id); }, 24, here ? Palette.Accent : Palette.Alpha(Color.white, 0.02f), "button"); b.GetComponent<RectTransform>().At(0, 0, 14 + i * 263, 6, 256, 96);
                UI.Icon("Icons/" + Icons[i], b.transform, here ? 62 : 54).rectTransform.At(0, 0.5f, 18, 2, 62, 62);
                UI.Label(T(Titles[i]), b.transform, 24, here ? Palette.Ink : Palette.Bone, TextAnchor.MiddleLeft, true).rectTransform.Fill(88, 4, 4, 0);
                int n = id == "quests" ? S.ClaimableCount : id == "portal" ? G.Stones.Sum() : 0;
                if (n > 0) Badge(b.transform, n);
            }
            // Account and wallet
            var w = UI.Skin("panel_dark", top); w.rectTransform.At(0, 1, 18, -12, 330, 68);
            UI.Label(G.Level.ToString(), w.transform, 34, Palette.Accent, TextAnchor.MiddleCenter, true).rectTransform.At(0, 0.5f, 8, 0, 72, 50);
            var xp = UI.Bar(w.transform, Palette.Mana); xp.GetComponent<RectTransform>().At(0, 0.5f, 84, 0, 232, 34);
            bool max = G.Level >= Balance.MaxLevel; int need = max ? 1 : Balance.AccountXp(G.Level);
            xp.Set(max ? 1 : G.Xp, need, max ? T("Max|En yüksek") : G.Xp + " / " + need, true);
            float x = 1786;
            void Money(string icon, long n, float width, string title, string text) { x -= width + 10; var c = UI.Skin("panel_dark", top); c.rectTransform.At(0, 1, x, -12, width, 68); UI.Icon("Icons/" + icon, c.transform, 44).rectTransform.At(0, 0.5f, 12, 0, 44, 44); UI.Label(Short(n), c.transform, 25, Palette.Bone, TextAnchor.MiddleLeft, true).rectTransform.At(0, 0.5f, 64, 0, width - 66, 44); c.Hint(title, text); }
            Money("book", G.Books, 128, T("Skill books|Yetenek kitapları"), T(BookText)); Money("medal", G.Medals, 150, T("Medals|Madalyalar"), T("Won in the arena. Pay with them in the shop.|Arenada kazanılır, dükkânda harcanır.")); Money("silk", G.Silk, 150, T("Moon silk|Ay ipeği"), T(SilkText));
            Money("shard", G.Shards, 160, T("Essence|Öz"), T("Ascends champions: every level makes all stats grow for good.|Şampiyonları uyandırır: her uyanış bütün değerleri kalıcı olarak artırır.")); Money("gold", G.Gold, 200, T("Gold|Altın"), T("Pays for new stars, notices and goods in the shop.|Yıldız atlatmaya, ilan değiştirmeye ve dükkâna harcanır."));
            var set = UI.Button(null, top, () => Settings.Open(T("Main menu|Ana menü"), () => Router.Go("menu")), 20, null, "button_small"); set.GetComponent<RectTransform>().At(1, 1, -18, -12, 78, 70);
            UI.Icon("Icons/settings", set.transform, 42).rectTransform.At(0.5f, 0.5f, 0, 3, 42, 42);
            Body.Clear();
            Draw();
        }

        public static string Short(long n) => n < 100000 ? n.ToString("#,0", Culture) : n < 10000000 ? (n / 1000).ToString("#,0", Culture) + T("K| B") : (n / 1000000) + T("M| M");

        protected static void Badge(Transform p, int n)
        {
            var b = UI.Skin("seal", p, Palette.Bad); b.raycastTarget = false; b.rectTransform.At(1, 1, 2, 10, 52, 44);
            UI.Label(n > 99 ? "99" : n.ToString(), b.transform, 20, Palette.Ink, TextAnchor.MiddleCenter, true).rectTransform.Fill(0, 6, 0, 0);
        }

        protected static void Refuse(string why) { Sound.Play("ui_error"); UI.Toast(why, Palette.Bad); }

        // Runs a rule call, saves, redraws, and tells the player when it was refused.
        protected bool Do(Result r, string sound = "ui_equip", string message = null)
        {
            if (!r.Ok) { Refuse(r.Reason); return false; }
            Sound.Play(sound);
            if (message != null) UI.Toast(message, Palette.Good);
            Game.Save();
            Refresh();
            return true;
        }

        protected void Claim(ClaimResult r)
        {
            if (!Do(r, r.Ok && r.LevelsGained > 0 ? "level_up" : "ui_claim")) return;
            string text = r.Reward.Text + (r.Item != null ? "\n" + r.Item.Name : "") + (r.LevelsGained > 0 ? T("\nYour account reached level |\nHesap seviyen yükseldi: ") + G.Level : "");
            var body = UI.Modal(T("Reward|Ödül"), 760, 400);
            UI.Label(text, body, 28).rectTransform.Fill(0, 90, 0, 0);
            UI.Button(T("Claim|Al"), body, UI.CloseModal, 28, Palette.Accent).GetComponent<RectTransform>().At(0.5f, 0, 0, 0, 260, 74);
        }

        protected static RectTransform Panel(Transform p, float x, float y, float w, float h, string skin = "panel")
        {
            var i = UI.Skin(skin, p); i.rectTransform.At(0, 1, x, -y, w, h); if (skin == "panel" && h >= 380) UI.Crest(i.transform); return i.rectTransform;
        }

        protected static Text Text(Transform p, string s, int size, float x, float y, float w, float h, Color? c = null, TextAnchor a = TextAnchor.MiddleLeft, bool bold = false)
        {
            var t = UI.Label(s, p, size, c, a, bold); t.rectTransform.At(0, 1, x, -y, w, h); return t;
        }

        protected static Image Pic(Transform p, string icon, float x, float y, float size, Color? c = null)
        {
            var i = UI.Icon("Icons/" + icon, p, size, c); i.rectTransform.At(0, 1, x, -y, size, size); return i;
        }

        protected const string SilkText = "Pays for skins on the Champions page. Every fight you watch and win gives some: 1 normally, 3 in lairs, the arena and against bosses, more on a first win. Multi-battles give none.|Şampiyonlar sayfasındaki kostümlere harcanır. İzleyerek kazandığın her savaş verir: normalde 1; inlerde, arenada ve bosslarda 3; ilk zaferde daha çok. Çoklu savaş vermez.";
        protected const string BookText = "One book raises every skill of a champion by one level: 6% more damage and healing, and shorter cooldowns at some levels. A copy used in training does the same. Books come from lairs, quests and the shop.|Bir kitap, şampiyonun bütün yeteneklerini bir kademe yükseltir: %6 daha fazla hasar ve şifa, bazı kademelerde daha kısa bekleme. Eğitimde kullanılan kopya da aynısını yapar. Kitaplar inlerden, görevlerden ve dükkândan gelir.";
        // An element that tells what it beats and what beats it when it is clicked.
        protected static Button ElBtn(Transform p, Element e, float x, float y, float size)
        {
            var b = UI.Button(null, p, () => About(e), 20, Color.white, "gem"); var im = b.GetComponent<Image>(); im.type = Image.Type.Simple; im.rectTransform.At(0, 1, x, -y, size, size); float s = size * 0.66f;
            UI.Icon("Icons/el_" + Elements.Id(e), b.transform, s, Palette.Of(e)).rectTransform.At(0.5f, 0.5f, 0, 0, s, s); return b.Hint(Names.Of(e), Duel(e));
        }
        static string Duel(Element e) => T("Strong against: |Güçlü olduğu: ") + List(Elements.StrongAgainst(e)) + T("\nWeak against: |\nZayıf olduğu: ") + List(Elements.WeakTo(e)) + T("\nClick for more.|\nAyrıntı için tıkla.");
        static string List(IEnumerable<Element> l) => string.Join(", ", l.Select(v => Names.Of(v)));

        // What an element is good and bad at; the row on top switches between all eight.
        protected static void About(Element first)
        {
            var body = UI.Modal(T("Elements|Elementler"), 1040, 800); var area = UI.Node("Area", body); area.At(0.5f, 1, 0, 0, 944, 560);
            void Paint(Element e)
            {
                area.Clear();
                for (int i = 0; i < Elements.Count; i++) { var v = (Element)i; var b = Btn(area, null, () => Paint(v), 12 + i * 116, 0, 108, 92, v == e ? Palette.Accent : (Color?)null); UI.Icon("Icons/el_" + Elements.Id(v), b.transform, 56, v == e ? Palette.Ink : Palette.Of(v)).rectTransform.At(0.5f, 0.5f, 0, 3, 56, 56); }
                var mark = Statuses.Get(Elements.StatusOf(e)); Put(Cards.Gem(area, e, 116), 14, 112);
                Text(area, Names.Of(e), 44, 150, 112, 780, 58, Color.Lerp(Palette.Of(e), Color.white, 0.25f), TextAnchor.MiddleLeft, true); Text(area, T("Leaves behind: |Bıraktığı etki: ") + mark.Name + ". " + mark.Description, 22, 150, 168, 780, 60, Palette.Steel, TextAnchor.UpperLeft);
                string more = Names.Percent(Balance.WeakMult - 1), less = Names.Percent(1 - Balance.ResistMult);
                void Row(float x, float y, string title, string note, IEnumerable<Element> l, Color c)
                {
                    var r = Panel(area, x, y, 464, 150, "inset"); Text(r, title, 26, 20, 8, 424, 38, c, TextAnchor.MiddleLeft, true); Text(r, note, 20, 20, 42, 424, 30, Palette.Steel); int n = 0;
                    foreach (var v in l) { var q = v; var b = Btn(r, null, () => Paint(q), 18 + n * 216, 78, 208, 60, Palette.Panel); UI.Icon("Icons/el_" + Elements.Id(q), b.transform, 40, Palette.Of(q)).rectTransform.At(0, 0.5f, 14, 2, 40, 40); Text(b.transform, Names.Of(q), 23, 62, 0, 142, 56, Palette.Bone, TextAnchor.MiddleLeft, true); n++; }
                }
                Row(0, 244, T("Strong against|Güçlü olduğu"), T("Deals |Onlara ") + more + T(" more damage| fazla hasar verir"), Elements.StrongAgainst(e), Palette.Good); Row(480, 244, T("Weak against|Zayıf olduğu"), T("Takes |Onlardan ") + more + T(" more damage| fazla hasar alır"), Elements.WeakTo(e), Palette.Bad);
                Row(0, 406, T("Hits softly|Az işlediği"), T("Deals |Onlara ") + less + T(" less damage| az hasar verir"), Elements.FeebleAgainst(e), Palette.Accent); Row(480, 406, T("Resists|Dirençli olduğu"), T("Takes |Onlardan ") + less + T(" less damage| az hasar alır"), Elements.Resists(e), Palette.Mana);
            }
            Paint(first); UI.Button(T("Close|Kapat"), body, UI.CloseModal, 26).GetComponent<RectTransform>().At(0.5f, 0, 0, 0, 260, 70);
        }

        protected static Image El(Transform p, Element e, float x, float y, float size) => Pic(p, "el_" + Elements.Id(e), x, y, size, Palette.Of(e));
        protected static T Put<T>(T c, float x, float y) where T : Component { var r = (RectTransform)c.transform; r.At(0, 1, x, -y, r.sizeDelta.x, r.sizeDelta.y); return c; }

        // The picked card is a lighter plate with a gold foot.
        protected static Button Picked(Button b)
        {
            var im = b.GetComponent<Image>(); im.color = Color.Lerp(im.color, Palette.Accent, 0.35f);
            var foot = UI.Box("Picked", b.transform, Palette.Accent); foot.raycastTarget = false;
            var t = foot.rectTransform; t.anchorMin = Vector2.zero; t.anchorMax = new Vector2(1, 0); t.offsetMin = new Vector2(16, 6); t.offsetMax = new Vector2(-16, 10);
            return b;
        }

        protected static Button Btn(Transform p, string s, Action click, float x, float y, float w, float h, Color? tint = null, int size = 24, bool on = true)
        {
            var b = UI.Button(s, p, click, size, tint, h < 70 ? "button_small" : "button"); b.GetComponent<RectTransform>().At(0, 1, x, -y, w, h); b.interactable = on; return b;
        }

        protected static void Stars(Transform p, int n, float x, float y, float size, int of = 3)
        {
            for (int i = 0; i < of; i++) Pic(p, "star", x + i * (size + 2), y, size, i < n ? Palette.Accent : Palette.Alpha(Palette.Steel, 0.3f));
        }

        protected static void Ranks(Transform p, Champion c, float x, float y, float size)
        {
            for (int i = 0; i < c.Rank; i++) Pic(p, "star", x + i * (size + 1), y, size, i < c.Ascend ? Color.Lerp(Palette.Rarity(3), Color.white, 0.15f) : Palette.Accent);
        }

        // A scroll area that stays where it was when the page is redrawn.
        protected static RectTransform Scroll(Transform p, string key, float x, float y, float w, float h, float spacing = 10, bool grid = false, Vector2 cell = default)
        {
            var area = UI.Node("Area", p); area.At(0, 1, x, -y, w, h);
            var list = UI.Scroll(area, spacing, 6);
            if (grid)
            {
                DestroyImmediate(list.GetComponent<VerticalLayoutGroup>());
                var g = list.gameObject.AddComponent<GridLayoutGroup>(); g.cellSize = cell; g.spacing = new Vector2(spacing, spacing); g.padding = new RectOffset(6, 6, 6, 6);
            }
            var s = list.GetComponentInParent<ScrollRect>();
            list.gameObject.AddComponent<Remember>().Init(s, scrolls.TryGetValue(key, out float v) ? v : 0, o => scrolls[key] = o);
            return list;
        }

        class Remember : MonoBehaviour
        {
            ScrollRect s; float start; int wait = 2; Action<float> save;
            public void Init(ScrollRect r, float offset, Action<float> store) { s = r; start = offset; save = store; }
            void LateUpdate()
            {
                if (wait > 0) { wait--; s.content.anchoredPosition = new Vector2(0, start); return; }
                save(s.content.anchoredPosition.y);
            }
        }

        // ---------------------------------------------------------------- gear

        protected Button ItemCell(Transform p, Item it, bool chosen, Action click, float size = 118)
        {
            var c = Palette.Rarity((int)it.Rarity);
            var b = UI.Button(null, p, click, 20, Color.Lerp(c, Color.white, 0.15f), "slot"); if (chosen) Picked(b); ((RectTransform)b.transform).sizeDelta = new Vector2(size, size);
            float pic = size * 0.52f;
            UI.Icon("Icons/" + Cards.Icon(it.Slot), b.transform, pic, Color.Lerp(c, Color.white, 0.25f)).rectTransform.At(0.5f, 0.5f, 0, 4, pic, pic);
            for (int i = 0; i < it.Stars; i++) UI.Icon("Icons/star", b.transform, 17, Palette.Accent).rectTransform.At(0, 1, 9 + i * 15, -8, 17, 17);
            var owner = G.OwnerOf(it); if (owner != null) { var face = Cards.Bust(b.transform, owner.Def, owner.Def.Element, 36, 36, null, Cards.Skin(owner)); face.At(0, 0, 8, 10, 36, 36); }
            if (it.Locked) UI.Icon("Icons/lock", b.transform, 24, Palette.Steel).rectTransform.At(1, 1, -7, -8, 24, 24);
            return b;
        }

        // Main line, side lines and the set; returns the height used.
        protected static float ItemText(Transform p, Item it, float x, float y, float w)
        {
            float from = y;
            Text(p, it.MainText, 28, x, y, w, 40, Palette.Bone, TextAnchor.MiddleLeft, true); y += 42;
            for (int i = 0; i < it.Subs.Count; i++) { Text(p, it.SubText(i), 23, x, y, w, 32, Color.Lerp(Palette.Rarity(2), Color.white, 0.35f)); y += 33; }
            var set = Sets.Get(it.Set); y += 6;
            Text(p, set.Name + T(" set, | seti, ") + set.Pieces + T(" pieces: | parça: ") + set.Text, 21, x, y, w, 58, Palette.Accent, TextAnchor.UpperLeft); return y + 60 - from;
        }

        static readonly StatId[] AllStats = { StatId.Hp, StatId.Atk, StatId.Def, StatId.Spd, StatId.Crit, StatId.CritDmg, StatId.Acc, StatId.Res };
        // "Attack 52 → 60", only the lines that differ.
        protected static List<(string text, bool better)> Compare(Stats a, Stats b)
        {
            var l = new List<(string, bool)>();
            void N(string name, string x, string y, bool up) { if (x != y) l.Add((name + "  " + x + " → " + y, up)); }
            N(T("Power|Güç"), Short(a.Power), Short(b.Power), b.Power > a.Power);
            foreach (var s in AllStats) N(Names.Of(s), Names.Value(s, a[s]), Names.Value(s, b[s]), b[s] > a[s]);
            return l;
        }

        // ---------------------------------------------------------------- stages

        // Everything about one stage and the way into it; the map, the lairs and the tower share it.
        protected void StageCard(StageInfo i, float x, float w = 604)
        {
            var p = Panel(Body, x, 0, w, High); float full = w - 56;
            Text(p, (i.Id.IsCampaign ? i.Id.Label + "  " : "") + i.Name, 32, 28, 18, full, 46, Palette.Bone, TextAnchor.MiddleLeft, true);
            Text(p, i.Story, 21, 28, 64, full, 56, Palette.Steel, TextAnchor.UpperLeft);
            float y = 126; bool many = i.Waves.Count > 1;
            for (int n = 0; n < i.Waves.Count; n++)
            {
                if (many) Text(p, (n + 1).ToString(), 30, 28, y + 26, 34, 50, Palette.Steel, TextAnchor.MiddleCenter, true);
                float size = many ? 108 : 122;
                for (int k = 0; k < i.Waves[n].Count; k++) { var e = i.Waves[n][k]; Put(Cards.Tile(p, e.Def, e.Element, size, e.Def.Boss ? Palette.Bad : e.Elite ? Palette.Accent : Palette.Steel, () => Meet(e), T("Lv |Sv ") + e.Level), (many ? 72 : 28) + k * (size + 10), y); }
                y += size + 8;
            }
            y = Mathf.Max(y + 8, 270);
            if (i.Id.IsCampaign) for (int s = 0; s < 3; s++) { string[] want = { T("Win|Kazan"), T("No one falls|Kimse düşmesin"), T("Win within |En çok ") + i.ParTurns + T(" turns| turda bitir") }; if (y < 500) { Pic(p, "star", 30, y, 28, s < i.Stars ? Palette.Accent : Palette.Alpha(Palette.Steel, 0.4f)); Text(p, want[s], 21, 70, y - 2, full - 42, 32, Palette.Bone); y += 34; } }
            // Strength, reward and the way in stay at the bottom.
            y = High - 334;
            var strong = i.TeamPower >= i.EnemyPower ? Palette.Good : i.TeamPower >= i.EnemyPower * 0.8f ? Palette.Accent : Palette.Bad;
            Text(p, T("Team power|Takım gücü"), 21, 28, y, 170, 32, Palette.Steel); Text(p, Short(i.TeamPower), 28, 28, y + 28, 170, 42, strong, TextAnchor.MiddleLeft, true);
            Text(p, T("Enemy power|Düşman gücü"), 21, 200, y, 180, 32, Palette.Steel); Text(p, Short(i.EnemyPower), 28, 200, y + 28, 170, 42, Palette.Bone, TextAnchor.MiddleLeft, true);
            Text(p, T("Reward|Ödül"), 21, 392, y, 180, 32, Palette.Steel); Pic(p, "gold", 390, y + 30, 38); Text(p, Short(i.GoldReward), 25, 434, y + 28, 140, 42, Palette.Bone, TextAnchor.MiddleLeft, true);
            if (i.Resolve > 0) Text(p, T("Resolve |Azim ") + i.Resolve + ": " + T("team |takımın ") + Names.Percent(i.Resolve * Balance.ResolveBonus) + T(" stronger| daha güçlü"), 21, 28, y - 34, full, 32, Palette.Good, TextAnchor.MiddleLeft, true);
            y += 82;
            if (!i.Open) { Text(p, i.LockReason, 25, 28, y, full, 200, Palette.Bad, TextAnchor.MiddleCenter, true); return; }
            float half = (full - 12) / 2;
            Btn(p, PickText(i.Id.Mode), () => PickTeam(i.Id), 28, y, half, 62, null, 23).Hint(T("Choose team|Takım seç"), T("Pick one of your teams for this mode, or let the best one be found. Teams are built on the Champions page.|Bu mod için takımlarından birini seç ya da en iyisini buldur. Takımlar Şampiyonlar sayfasında kurulur."));
            Btn(p, Settings.AutoBattle ? T("Auto: On|Oto: Açık") : T("Auto: Off|Oto: Kapalı"), () => { Settings.AutoBattle = !Settings.AutoBattle; Refresh(); }, 40 + half, y, half, 62, Settings.AutoBattle ? Palette.Accent : (Color?)null, 23);
            Btn(p, T("Battle|Savaş"), () => Game.Fight(i.Id), 28, y + 76, i.CanRepeat ? full - 172 : full, 138, Palette.Hero, 44);
            if (i.CanRepeat) Btn(p, T("Multi\n×10|Çoklu\n×10"), () => Many(i.Id), 28 + full - 160, y + 76, 160, 138, null, 25).Hint(T("Multi-battle|Çoklu savaş"), T("Ten fights at once, with their gold, experience and gear. Moon silk and mastery come only from fights you watch.|On savaş bir anda; altın, deneyim ve ekipman gelir. Ay ipeği ve ustalık yalnızca izlediğin savaşlardan kazanılır."));
        }

        protected static string TeamName(int team) => team >= GameState.SavedTeams ? T("Auto|Oto") : T("Team |Takım ") + (team + 1);
        protected string PickText(Mode m) { int n = G.Use[(int)m]; return T("Choose team: |Takım seç: ") + (n >= GameState.SavedTeams ? TeamName(n) : (n + 1).ToString()); }
        protected static string ModeName(Mode m) => T(new[] { "Campaign|Sefer", "Tower|Kule", "Lairs|İnler", "Arena|Arena" }[(int)m]);
        protected static string ModeIcon(Mode m) => new[] { "map", "tower", "lair", "arena" }[(int)m];
        protected const string AutoText = "Tries the most promising teams in quick mock fights and looks at what the mode asks for. Campaign: three stars. Tower: the most health left. Lairs: the boss and its element, nobody falls. Arena: beat every rival, quickly. Your saved teams stay as they are.|En umut veren takımları hızlı deneme savaşlarında sınar ve modun ne istediğine bakar. Sefer: üç yıldız. Kule: en çok kalan can. İnler: boss ve elementi, kimse düşmesin. Arena: bütün rakipleri hızlıca yen. Kayıtlı takımların olduğu gibi kalır.";

        // Which team fights here: the automatic one or one of the saved ones.
        protected void PickTeam(StageId id)
        {
            var mode = id.Mode; int now = G.Use[(int)mode], auto = GameState.AutoTeamOf(mode); var body = UI.Modal(T("Choose team: |Takım seç: ") + ModeName(mode), 1180, 940);
            void Row(int n, float y, float h, Action click)
            {
                bool on = n == now; var four = G.TeamAt(n); var b = UI.Button(null, body, click, 24, on ? Color.Lerp(Palette.PanelLight, Palette.Accent, 0.4f) : n == auto ? Color.Lerp(Palette.PanelLight, Palette.Good, 0.25f) : (Color?)null, "button"); b.GetComponent<RectTransform>().At(0, 1, 0, -y, 1084, h); float mid = (h - 74) / 2 - 2;
                Text(b.transform, n == auto ? T("Auto best|Oto en iyi") : TeamName(n), 28, 30, 0, 220, h - 6, Palette.Bone, TextAnchor.MiddleLeft, true);
                for (int k = 0; k < four.Count; k++) { var t = Cards.Tile(b.transform, four[k].Def, four[k].Def.Element, 74, Palette.Rarity((int)four[k].Def.Rarity), null, null, true, Cards.Skin(four[k])); foreach (var g in t.GetComponentsInChildren<Graphic>()) g.raycastTarget = false; Put(t, 260 + k * 82, mid); }
                if (four.Count == 0) Text(b.transform, n == auto ? T("Finds the best four|En iyi dördü bulur") : T("Empty|Boş"), 22, 262, 0, 330, h - 6, Palette.Steel);
                else { Text(b.transform, T("Power |Güç ") + Short(S.PowerOfTeam(n, id)), 24, 610, 0, 190, h - 6, Palette.Bone, TextAnchor.MiddleLeft, true); }
                Text(b.transform, n == auto ? on ? T("In use, find again|Seçili, yeniden bul") : T("Find and use|Bul ve kullan") : on ? T("In use|Seçili") : four.Count == 0 ? T("Build|Kur") : T("Use|Kullan"), 23, 800, 0, 250, h - 6, on || n == auto ? Palette.Good : Palette.Steel, TextAnchor.MiddleRight, true);
            }
            Row(auto, 0, 100, () => { UI.CloseModal(); Do(S.AutoTeam(id), "ui_equip", T("The best team for this fight is set.|Bu savaşa en uygun takım kuruldu.")); });
            for (int i = 0; i < GameState.SavedTeams; i++)
            {
                int n = i; Row(n, 110 + i * 94, 88, () => { UI.CloseModal(); if (G.TeamAt(n).Count == 0) { Router.Go("team", new TeamPage.Way(id, n)); return; } if (n != now) Do(S.UseTeam(mode, n), "ui_equip", TeamName(n) + T(" fights here now.| artık burada dövüşüyor.")); });
            }
            UI.Button(T("Edit teams|Takımları düzenle"), body, () => { UI.CloseModal(); Router.Go("team", new TeamPage.Way(id, now)); }, 26).GetComponent<RectTransform>().At(0, 0, 0, 0, 420, 74);
            UI.Button(T("Close|Kapat"), body, UI.CloseModal, 26).GetComponent<RectTransform>().At(1, 0, 0, 0, 260, 74);
        }

        // Ten fights on automatic, with everything they brought.
        void Many(StageId id)
        {
            var r = S.Repeat(id, GameSession.MaxRepeat); if (!Do(r, "victory")) return;
            var body = UI.Modal(T("Multi-battle|Çoklu savaş"), 980, 720);
            UI.Label((Turkish ? r.Fights + " savaşın " + r.Wins + " tanesi kazanıldı." : r.Wins + " of " + r.Fights + " battles won.") + (r.Stopped != null ? " " + r.Stopped : ""), body, 27).rectTransform.Top(0, 44);
            float x = 40; void Got(string icon, int n) { if (n <= 0) return; Pic(body, icon, x, 60, 46); Text(body, "+" + Short(n), 25, x + 52, 60, 110, 46, Palette.Bone, TextAnchor.MiddleLeft, true); x += 158; }
            Got("gold", r.Gold); Got("shard", r.Shards); Got("book", r.Books); for (int i = 0; i < r.Stones.Length; i++) Got(Cards.Icon((StoneId)i), r.Stones[i]);
            for (int i = 0; i < r.Team.Count; i++) { var t = r.Team[i]; Put(Cards.Card(body, t.Champion, 120, null), 40 + i * 214, 124); Text(body, t.LevelAfter > t.LevelBefore ? "+" + (t.LevelAfter - t.LevelBefore) + T(" lv| sv") : t.AtCap ? T("At cap|Sınırda") : "+" + Short(t.Xp), 21, 164 + i * 214, 170, 90, 60, t.AtCap ? Palette.Bad : Palette.Good, TextAnchor.MiddleLeft, true); }
            var list = Scroll(body, "many", 0, 296, 884, 180, 8, true, new Vector2(100, 100));
            foreach (var c in r.Found) Cards.Tile(list, c.Def, c.Def.Element, 100, Palette.Rarity((int)c.Def.Rarity), null, null, true, Cards.Skin(c));
            foreach (var it in r.Items.OrderByDescending(v => v.Rarity).ThenByDescending(v => v.Score)) ItemCell(list, it, false, null, 100);
            if (r.Items.Count + r.Found.Count == 0) Text(body, T("No gear dropped this time.|Bu sefer ekipman düşmedi."), 23, 0, 340, 884, 40, Palette.Steel, TextAnchor.MiddleCenter);
            UI.Button(T("OK|Tamam"), body, UI.CloseModal, 28, Palette.Accent).GetComponent<RectTransform>().At(0.5f, 0, 0, 0, 280, 74);
        }

        // Who is this? Weak points and skills of an enemy or a champion.
        protected static void Meet(Combatant e) => Meet(e.Def, e.Name, e.Element, e.Level, Mathf.Min(6, e.Rank), e.Stats, e.Ups, null);
        protected static void Meet(FighterDef d, string name, Element e, int level, int rank, Stats stats, int ups, string note)
        {
            var body = UI.Modal(name, 1080, 820);
            Put(Cards.Card(body, d, e, level, rank, 0, 200, null), 0, 0);
            Text(body, (d.Boss ? "" : Names.Of(d.Rarity) + ", ") + Names.Of(e) + ", " + Lower(Names.Of(d.Role)) + (d.Boss ? T(", boss|, boss") : ""), 24, 224, 0, 740, 36, Palette.Accent, TextAnchor.MiddleLeft, true);
            Text(body, d.Story, 22, 224, 38, 740, 60, Palette.Steel, TextAnchor.UpperLeft);
            Text(body, T("Weak to|Zayıf"), 22, 224, 102, 90, 44, Palette.Steel); float x = 314; foreach (var v in Elements.WeakTo(e)) { ElBtn(body, v, x, 100, 48); x += 54; }
            Text(body, T("Resists|Dirençli"), 22, 440, 102, 100, 44, Palette.Steel); x = 540; foreach (var v in Elements.Resists(e)) { ElBtn(body, v, x, 100, 48); x += 54; }
            Text(body, T("Strong|Güçlü"), 22, 666, 102, 90, 44, Palette.Steel); x = 752; foreach (var v in Elements.StrongAgainst(e)) { ElBtn(body, v, x, 100, 48); x += 54; }
            StatId[] four = { StatId.Hp, StatId.Atk, StatId.Def, StatId.Spd };
            for (int i = 0; i < 4; i++) { Text(body, Names.Of(four[i]), 21, 224 + i * 186, 164, 180, 30, Palette.Steel); Text(body, Names.Value(four[i], stats[four[i]]), 27, 224 + i * 186, 192, 180, 40, Palette.Bone, TextAnchor.MiddleLeft, true); }
            var list = Scroll(body, "meet", 0, 276, 984, 312, 10); Kit(list, d, e, ups, 960);
            if (note != null) Text(body, note, 22, 0, 606, 340, 60, Palette.Steel);
            UI.Button(T("Close|Kapat"), body, UI.CloseModal, 26).GetComponent<RectTransform>().At(0.5f, 0, 0, 0, 260, 70);
        }

        // One box per skill, then the passive and the aura.
        protected static void Kit(Transform list, FighterDef d, Element e, int ups, float w)
        {
            void Box(string title, string right, string text, Color c)
            {
                var r = UI.Skin("inset", list).rectTransform; int lines = Mathf.CeilToInt(text.Length * 10.6f / (w - 40)); r.sizeDelta = new Vector2(0, 58 + lines * 27);
                Text(r, title, 24, 20, 10, w - 230, 34, c, TextAnchor.MiddleLeft, true); Text(r, right, 20, w - 210, 10, 190, 34, Palette.Steel, TextAnchor.MiddleRight);
                Text(r, text, 21, 20, 45, w - 40, lines * 27, Palette.Bone, TextAnchor.UpperLeft);
            }
            foreach (var s in d.Skills) Box(s.Name, s.Cooldown == 0 ? T("Every turn|Her tur") : s.CooldownAt(ups) + T("-turn cooldown| tur bekler"), s.Text(e), Palette.Bone);
            if (d.Passive != null) Box(d.Passive.Name, T("Passive|Pasif"), d.Passive.Text, Color.Lerp(Palette.Rarity(3), Color.white, 0.4f));
            if (d.Aura != null) Box(T("Leader aura|Lider aurası"), T("As leader|Lider iken"), d.Aura.Text, Palette.Accent);
            foreach (var f in d.Phases) Box(f.Name, T("At |Canı ") + Names.Percent(f.At) + T(" health|"), "“" + f.Line + "”", Palette.Bad);
        }
    }
}

using System.Linq;
using UnityEngine;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    // The book of champions: everybody there is, one column per element. Those never met stay shut.
    public class IndexPage : MetaPage
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<IndexPage>("index");
        protected override string Id => "index";
        public override bool Back() { Router.Go("champs"); return true; }

        static bool Knows(GameState g, FighterDef d) => g.Counter("met." + d.Id) > 0;
        public static int Met(GameState g) => Fighters.Champions.Count(d => Knows(g, d));

        protected override void Draw()
        {
            var p = Panel(Body, 0, 0, 1864, High); int met = Met(G), all = Fighters.Champions.Count;
            Text(p, T("Champion index|Şampiyon dizini"), 32, 34, 16, 420, 50, Palette.Bone, TextAnchor.MiddleLeft, true);
            var bar = UI.Bar(p, Palette.Accent); bar.GetComponent<RectTransform>().At(0, 1, 470, -26, 560, 34); bar.Set(met, all, met + " / " + all + T(" met| açıldı"), true);
            Text(p, T("A champion opens when it joins you once.|Bir şampiyon sana ilk katıldığında açılır."), 21, 1060, 22, 520, 42, Palette.Steel); Btn(p, T("Summon|Çağrı"), () => Router.Go("portal"), 1600, 14, 230, 58, Palette.Accent, 24);
            const float col = 224, w = 196;
            for (int e = 0; e < Elements.Count; e++)
            {
                var el = (Element)e; float x = 36 + e * col; ElBtn(p, el, x + 6, 82, 56); Text(p, Names.Of(el), 24, x + 68, 84, 120, 52, Color.Lerp(Palette.Of(el), Color.white, 0.25f), TextAnchor.MiddleLeft, true);
            }
            var list = Scroll(p, "index", 20, 146, 1824, High - 162, 0); var by = Fighters.Champions.GroupBy(d => d.Element).ToDictionary(g => g.Key, g => g.OrderByDescending(d => d.Rarity).ToList()); int rows = by.Values.Max(l => l.Count);
            for (int r = 0; r < rows; r++)
            {
                var line = UI.Node("Row", list); line.sizeDelta = new Vector2(0, w * Cards.Tall + 14);
                for (int e = 0; e < Elements.Count; e++)
                {
                    var l = by[(Element)e]; if (r >= l.Count) continue; var d = l[r]; float x = 10 + e * col;
                    if (Knows(G, d)) Put(Cards.Card(line, d, d.Element, -Owned(d), 0, 0, w, () => Show(d), true), x, 6); else Put(Cards.Shut(line, d, w, () => Missing(d)).Hint(T("Not met yet|Henüz açılmadı"), () => Way(d)), x, 6);
                }
            }
        }

        int Owned(FighterDef d) => G.Champions.Count(c => c.Id == d.Id);
        void Show(FighterDef d)
        {
            var c = new Champion { Id = d.Id, Rank = Balance.MaxRank, Level = Balance.LevelCap(Balance.MaxRank) }; int have = Owned(d);
            Meet(d, d.Name + ", " + Lower(d.Title), d.Element, c.Level, c.Rank, GameState.StatsWith(c, new System.Collections.Generic.List<Item>()), 0, (have > 0 ? T("You have |Sende ") + have : T("None with you now|Şu an yanında yok")) + T("\nShown at full level, no gear|\nEn yüksek seviyede, ekipmansız"));
        }
        static string Way(FighterDef d)
        {
            var from = Enumerable.Range(0, Balance.StoneKinds).Select(i => (StoneId)i).Where(s => s != StoneId.Twin && XHeroS.Core.Portal.Odds(s)[(int)d.Rarity] > 0 && (XHeroS.Core.Portal.Calls(s) == null || XHeroS.Core.Portal.Calls(s).Contains(d.Element)));
            return Names.Of(d.Rarity) + ", " + Names.Of(d.Element) + ", " + Lower(Names.Of(d.Role)) + T(".\nCan answer: |.\nÇağırabilen: ") + string.Join(", ", from.Select(s => Names.Of(s))) + ".";
        }
        void Missing(FighterDef d) { Refuse(T("You have not met this champion yet.|Bu şampiyonla henüz tanışmadın.")); }
    }
}

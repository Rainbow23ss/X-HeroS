using System.Linq;
using UnityEngine;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    public class BagPage : MetaPage
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<BagPage>("bag");
        protected override string Id => "bag";
        static int chosen, only = -1;

        protected override void Draw()
        {
            var all = G.Items.Where(i => only < 0 || (int)i.Slot == only).OrderByDescending(x => x.Rarity).ThenByDescending(x => x.Score).ToList();
            var it = G.Find(chosen); if (it == null || !all.Contains(it)) it = all.FirstOrDefault(); chosen = it?.Uid ?? 0;
            var left = Panel(Body, 0, 0, 1230, High);
            Text(left, T("Bag  |Çanta  ") + G.Items.Count + " / " + Balance.InventoryCap, 30, 26, 16, 330, 46, Palette.Bone, TextAnchor.MiddleLeft, true);
            for (int i = -1; i < 6; i++) { int n = i; var b = Btn(left, i < 0 ? T("All|Hepsi") : null, () => { only = n; Refresh(); }, 372 + (i + 1) * 118, 14, 110, 64, n == only ? Palette.Accent : (Color?)null, 22); if (i >= 0) UI.Icon("Icons/" + Cards.Icon((GearSlot)i), b.transform, 40).rectTransform.At(0.5f, 0.5f, 0, 3, 40, 40); }
            if (all.Count == 0) Text(left, T("There is no gear here. The campaign and lairs give gear.|Burada ekipman yok. Sefer ve inler ekipman verir."), 26, 30, 380, 1170, 60, Palette.Steel, TextAnchor.MiddleCenter);
            var grid = Scroll(left, "bag", 18, 88, 1194, High - 200, 10, true, new Vector2(121, 121));
            foreach (var x in all) { var y = x; ItemCell(grid, x, x == it, () => { chosen = y.Uid; Refresh(); }, 121); }
            for (int i = 0; i < 3; i++) { var r = (Rarity)i; Btn(left, i == 0 ? T("Sell commons|Sıradanları sat") : T("Sell |") + Names.Of(r) + T(" and lower| ve altını sat"), () => AskSell(r), 24 + i * 396, High - 98, 384, 74, null, 23); }
            var p = Panel(Body, 1250, 0, 614, High); if (it != null) Details(p, it);
        }

        void AskSell(Rarity r)
        {
            var hit = G.Items.Where(x => x.Rarity <= r && !x.Locked && G.OwnerOf(x) == null).ToList();
            if (hit.Count == 0) { Refuse(T("There is no gear to sell.|Satılacak uygun ekipman yok.")); return; }
            var body = UI.Modal(T("Sell many|Toplu satış"), 820, 420);
            UI.Label(hit.Count + T(" pieces will be sold for | ekipman ") + Short(hit.Sum(x => (long)x.SellGold)) + T(" gold. Equipped and locked gear stays.| altına satılacak. Kuşanılan ve kilitli olanlara dokunulmaz."), body, 28).rectTransform.Fill(0, 100, 0, 0);
            UI.Button(T("Cancel|Vazgeç"), body, UI.CloseModal, 26).GetComponent<RectTransform>().At(0, 0, 0, 0, 320, 76);
            UI.Button(T("Sell|Sat"), body, () => { UI.CloseModal(); var s = S.SellAll(r); Do(s, "ui_buy", "+" + Short(s.Gold) + T(" gold| altın")); }, 26, Palette.Bad).GetComponent<RectTransform>().At(1, 0, 0, 0, 320, 76);
        }

        void Details(Transform p, Item it)
        {
            var c = Color.Lerp(Palette.Rarity((int)it.Rarity), Color.white, 0.2f); var owner = G.OwnerOf(it);
            Put(ItemCell(p, it, false, null, 140), 26, 26);
            Text(p, it.Name, 29, 184, 28, 404, 48, c, TextAnchor.MiddleLeft, true); Text(p, Names.Of(it.Rarity) + ", " + it.Stars + T(" stars| yıldız"), 22, 184, 78, 404, 34, Palette.Steel);
            Text(p, owner != null ? owner.Def.Name + T(" is wearing this| kuşanıyor") : T("Not equipped|Boşta"), 22, 184, 114, 404, 34, owner != null ? Palette.Good : Palette.Steel);
            float y = 190; y += ItemText(p, it, 28, y, 558) + 14;
            if (owner != null) { Text(p, T("Found in lairs, the campaign and the shop. Rarity and stars decide how strong a piece is.|İnlerde, seferde ve dükkânda bulunur. Gücünü nadirliği ve yıldızı belirler."), 21, 28, y, 558, 60, Palette.Steel, TextAnchor.UpperLeft); }
            else
            {
                // Who would gain most from it.
                var best = S.Strongest().Take(GameSession.DressCount).Select(c => (c, gain: GameSession.Fit(S.Preview(c, it), c.Def.Role) / GameSession.Fit(G.StatsOf(c), c.Def.Role) - 1)).OrderByDescending(v => v.gain).First();
                if (best.gain > 0.002) { var w = best.c; Text(p, T("Fits best|En çok yakıştığı"), 21, 28, y, 558, 32, Palette.Steel); Put(Cards.Card(p, w, 92, null), 28, y + 38); Text(p, w.Def.Name, 25, 136, y + 40, 300, 40, Palette.Bone, TextAnchor.MiddleLeft, true); Text(p, "+" + Names.Percent(best.gain) + T(" strength| güç"), 23, 136, y + 78, 300, 36, Palette.Good); Btn(p, T("Equip|Kuşan"), () => Do(S.Equip(w.Uid, it.Uid)), 400, y + 58, 186, 66, Palette.Good, 24); }
                else Text(p, T("Your strongest champions already wear better.|En güçlü şampiyonların daha iyisini taşıyor."), 21, 28, y, 558, 60, Palette.Steel, TextAnchor.UpperLeft);
            }
            Btn(p, it.Locked ? T("Unlock|Kilidi aç") : T("Lock|Kilitle"), () => Do(S.SetLocked(it.Uid, !it.Locked), "ui_click"), 28, High - 180, 272, 70, null, 23);
            Btn(p, T("Sell (|Sat (") + Short(it.SellGold) + ")", () => Do(S.Sell(it.Uid), "ui_buy", "+" + Short(it.SellGold) + T(" gold| altın")), 312, High - 180, 274, 70, null, 23, owner == null && !it.Locked);
            Btn(p, owner != null ? T("Go to |") + owner.Def.Name + T("| sayfasına git") : T("Go to champions|Şampiyonlara git"), () => { if (owner != null) Router.Go("champs", owner.Uid); else Router.Go("champs", "2"); }, 28, High - 98, 558, 70, null, 23);
        }
    }
}

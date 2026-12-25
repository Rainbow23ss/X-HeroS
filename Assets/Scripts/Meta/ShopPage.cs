using System;
using UnityEngine;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    public class ShopPage : MetaPage
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<ShopPage>("shop");
        protected override string Id => "shop";
        static string Picture(Ware w) => w <= Ware.Star ? Cards.Icon((StoneId)(int)w) : w == Ware.Book ? "book" : "shard";
        static string Use(Ware w) => w <= Ware.Star ? XHeroS.Core.Portal.About((StoneId)(int)w) : w == Ware.Book ? T(BookText) : T("Ascends champions: every level makes all stats grow for good.|Şampiyonları uyandırır: her uyanış bütün değerleri kalıcı olarak artırır.");

        protected override void Draw()
        {
            var a = Panel(Body, 0, 0, 1864, 316);
            Text(a, T("Always in stock|Her zaman satılanlar"), 30, 28, 14, 500, 44, Palette.Bone, TextAnchor.MiddleLeft, true); Text(a, T("Medals are won in the arena|Madalya arenada kazanılır"), 22, 1100, 16, 736, 42, Palette.Steel, TextAnchor.MiddleRight);
            for (int i = 0; i < Shops.Wares; i++)
            {
                var w = (Ware)i; int medals = Shops.Medals(w), gold = Shops.Gold(G, w); bool pay = medals > 0 ? G.Medals >= medals : G.Gold >= gold;
                var c = Panel(a, 22 + i * 203, 62, 196, 238, "inset"); Pic(c, Picture(w), 53, 12, 90); c.Hint(Shops.NameOf(w), () => Use(w) + (medals > 0 ? "" : T("\nThe price rises with your level.|\nFiyatı seviyenle birlikte artar.")));
                Text(c, Shops.NameOf(w), 21, 8, 104, 180, 54, Palette.Bone, TextAnchor.MiddleCenter, true).lineSpacing = 0.85f;
                var buy = Btn(c, null, () => Do(S.BuyWare(w), "ui_buy", Shops.NameOf(w) + T(" bought.| alındı.")), 12, 162, 172, 64, pay ? Palette.Accent : (Color?)null); Pic(buy.transform, medals > 0 ? "medal" : "gold", 18, 10, 40); Text(buy.transform, Short(medals > 0 ? medals : gold), 25, 62, 8, 104, 42, pay ? Palette.Ink : Palette.Bad, TextAnchor.MiddleLeft, true);
            }
            var b = Panel(Body, 0, 330, 1864, High - 330); int left = Shops.RestockEvery - G.ShopBattles;
            Text(b, T("The smith's stall|Demircinin tezgâhı"), 30, 28, 14, 460, 44, Palette.Bone, TextAnchor.MiddleLeft, true); Text(b, left > 0 ? left + T(" battles until new stock| savaş sonra yenilenir") : T("New stock after the next battle|Sonraki savaşta yenilenir"), 22, 860, 18, 540, 42, Palette.Steel, TextAnchor.MiddleRight);
            Btn(b, T("Restock (|Şimdi yenile (") + Short(Shops.RefreshCost(G)) + T(" gold)| altın)"), () => Do(S.RefreshShop(), "ui_buy"), 1426, 12, 410, 60, null, 22);
            if (G.Shop.Count == 0) Text(b, T("The shelves are empty. New goods arrive after a few battles.|Raflar boş. Birkaç savaş sonra yeni mal gelir."), 26, 0, 250, 1864, 50, Palette.Steel, TextAnchor.MiddleCenter);
            for (int i = 0; i < G.Shop.Count; i++)
            {
                int n = i; var it = G.Shop[i]; var c = Panel(b, 24 + i * 304, 84, 294, 426, "inset");
                Put(ItemCell(c, it, false, null, 84), 14, 14); Text(c, it.Name, 21, 106, 12, 182, 56, Color.Lerp(Palette.Rarity((int)it.Rarity), Color.white, 0.2f), TextAnchor.MiddleLeft, true).lineSpacing = 0.85f; Text(c, Names.Of(it.Rarity), 20, 106, 68, 182, 30, Palette.Steel);
                Text(c, it.MainText, 23, 16, 106, 270, 34, Palette.Bone, TextAnchor.MiddleLeft, true); float y = 140; for (int k = 0; k < it.Subs.Count; k++) { Text(c, it.SubText(k), 20, 16, y, 270, 28, Color.Lerp(Palette.Rarity(2), Color.white, 0.35f)); y += 28; }
                var set = Sets.Get(it.Set); Text(c, set.Pieces + T(" pieces: | parça: ") + set.Text, 20, 16, Math.Max(y + 6, 262), 270, 78, Palette.Accent, TextAnchor.UpperLeft).lineSpacing = 0.85f;
                Btn(c, Short(it.Price) + T(" gold| altın"), () => Do(S.BuyItem(n), "ui_buy", T("Added to your bag.|Çantana eklendi.")), 14, 348, 266, 64, G.Gold >= it.Price ? Palette.Accent : (Color?)null, 24);
            }
        }
    }
}

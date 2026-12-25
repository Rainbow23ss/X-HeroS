using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    public class MenuPage : Page
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Router.Register<MenuPage>("menu");
            Tour.Add("menu", TourSteps);
        }

        static int Worn(string id) => Game.HasSave ? Game.Session.State.SkinOf(id) : 0;

        public override void Open(object arg)
        {
            Sound.Music("menu");
            Showcase.Show("bg_menu", Element.Light, new Stand(Fighters.Get("paladin"), 6.7f, 0.78f, 0.5f, true, Worn("paladin")), new Stand(Fighters.Get("elf"), 1.1f, 0.78f, 0.5f, false, Worn("elf")), new Stand(Fighters.Get("alper"), 3.9f, 1, 1.1f, true, Worn("alper")));

            var logo = UI.Icon("Ui/logo", Root, 760);
            logo.rectTransform.At(0, 1, 110, -70, 760, 300);
            var band = UI.Skin("ribbon", Root); band.raycastTarget = false; band.rectTransform.At(0, 1, 60, -372, 860, 84);
            UI.Label(T("Gather champions. Build your team. Finish the campaign.|Şampiyonlarını topla. Takımını kur. Seferi bitir."), band.transform, 25, Palette.Bone, TextAnchor.MiddleCenter, true).rectTransform.Fill(70, 17, 70, 4);

            float y = -480;
            void Add(string text, System.Action click, Color? tint = null, int size = 32)
            {
                UI.Button(text, Root, click, size, tint).GetComponent<RectTransform>().At(0, 1, 270, y, 440, 86);
                y -= 98;
            }
            if (Game.HasSave) Add(T("Continue|Devam Et"), () => Router.Go("map"), Palette.Accent, 36);
            Add(T("New Game|Yeni Oyun"), AskNewGame, Game.HasSave ? (Color?)null : Palette.Accent);
            Add(T("How to Play|Nasıl Oynanır"), Help);
            Add(T("Settings|Ayarlar"), () => Settings.Open());
            Add(T("Quit|Çıkış"), Application.Quit);
            UI.Label("v" + Application.version, Root, 20, Palette.Steel, TextAnchor.LowerRight).rectTransform.At(1, 0, -24, 16, 200, 30);
        }

        static void AskNewGame()
        {
            if (!Game.HasSave) { Begin(); return; }
            var body = UI.Modal(T("New game|Yeni oyun"), 820, 440);
            UI.Label(T("Your current save will be deleted and you will start over. This cannot be undone.|Mevcut kaydın silinecek ve baştan başlayacaksın. Bu geri alınamaz."), body, 30).rectTransform.Top(0, 150);
            UI.Button(T("Cancel|Vazgeç"), body, UI.CloseModal, 28).GetComponent<RectTransform>().At(0, 0, 0, 0, 320, 76);
            UI.Button(T("Delete and start|Sil ve başla"), body, Begin, 28, Palette.Bad).GetComponent<RectTransform>().At(1, 0, 0, 0, 320, 76);
        }

        static void Begin()
        {
            Game.NewGame();
            MapPage.Reset();
            Router.Go("map");
        }

        static void Help()
        {
            var body = UI.Modal(T("How to play|Nasıl oynanır"), 1180, 800);
            var list = UI.Scroll(UI.Node("Area", body).Fill(0, 96, 0, 0), 14);
            Tip(list, T("Team|Takım"), T("You fight with four champions. The first one is the leader, whose aura strengthens the whole team.|Savaşa dört şampiyonla girersin. İlk sıradaki liderdir; aurası bütün takımı güçlendirir."));
            Tip(list, T("Turns|Sıra"), T("Faster fighters act more often. On your turn pick a skill, then tap a target.|Hızı yüksek olan daha sık oynar. Sıra sana gelince bir yetenek seç, sonra hedefe dokun."));
            Tip(list, T("Skills|Yetenekler"), T("The first skill is always ready. The others are stronger but need a few turns to recover.|İlk yetenek her tur hazırdır. Ötekiler güçlüdür ama kullanınca birkaç tur bekler."));
            Tip(list, T("Element|Element"), T("An enemy hit by its weak element takes 30% more damage. A green “Strong” above an enemy shows that you have the upper hand.|Zayıf olduğu elementle vurulan düşman %30 fazla hasar alır. Düşmanın üstündeki yeşil “Güçlü” yazısı ona üstün olduğunu gösterir."));
            Tip(list, T("Reactions|Tepkimeler"), T("When one champion leaves an effect and another strikes with the right element, a reaction happens. Try lightning on a wet enemy.|Bir şampiyonun bıraktığı etkiye başkası doğru elementle vurursa tepkime olur. Örneğin ıslak düşmana yıldırım vur."));
            Tip(list, T("Summon|Çağrı"), T("Summon new champions with stones. Stones come from battles, quests and the shop; there is no real money.|Taşlarla yeni şampiyon çağırırsın. Taşlar savaşlardan, görevlerden ve dükkândan gelir; gerçek para yoktur."));
            Tip(list, T("Growing|Güçlenme"), T("Train with spare champions: copies give double XP, the same element half as much again. Rank up at the level cap, ascend with essence, equip gear.|Fazla şampiyonlarla eğit: kopyalar iki kat, aynı element bir buçuk kat deneyim verir. Sınırda rütbe atlat, özle uyandır, ekipman tak."));
            Tip(list, T("Bond|Bağ"), T(Bonds.Rule));
            Tip(list, T("Camp chest|Kamp sandığı"), T("Your team keeps marching while you are away. Its spoils wait in the camp chest on the campaign page; the chest is full after 12 hours.|Sen yokken takımın yürümeye devam eder. Ganimeti sefer sayfasındaki kamp sandığında birikir; sandık 12 saatte dolar."));
            Tip(list, T("Auto battle|Otomatik savaş"), T("The Auto button or the T key lets the team fight alone. 1, 2, 3 pick a skill, Space changes the speed.|Oto düğmesi ya da T tuşu takımı kendi hâline bırakır. 1, 2, 3 yetenek seçer, Boşluk hızı değiştirir."));
            UI.Button(T("Got it|Anladım"), body, UI.CloseModal, 28, Palette.Accent).GetComponent<RectTransform>().At(0.5f, 0, 0, 0, 280, 72);
        }

        static void Tip(Transform list, string title, string text)
        {
            var box = UI.Skin("inset", list);
            box.rectTransform.sizeDelta = new Vector2(0, 122);
            UI.Label(title, box.transform, 27, Palette.Accent, TextAnchor.UpperLeft, true).rectTransform.Fill(28, 0, 28, 14);
            UI.Label(text, box.transform, 23, Palette.Bone, TextAnchor.UpperLeft).rectTransform.Fill(28, 8, 28, 52);
        }

        static IEnumerator TourSteps()
        {
            yield return Tour.Go("menu");
            yield return Tour.Shot("menu");
            Help();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Tour.Shot("menu_help");
            UI.CloseModal();
            yield return null;
            Settings.Open(T("Leave the battle|Savaştan çekil"), () => { });
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Tour.Shot("menu_settings");
            UI.CloseModal();
        }
    }
}

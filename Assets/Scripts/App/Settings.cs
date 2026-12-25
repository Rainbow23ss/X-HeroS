using System;
using UnityEngine;
using UnityEngine.UI;
using static XHeroS.Core.Lang;

namespace XHeroS.App
{
    // Player preferences plus the settings dialog, shared by the menus and the pause screen of the fight.
    public static class Settings
    {
        public static bool Shake { get => PlayerPrefs.GetInt("shake", 1) == 1; private set => PlayerPrefs.SetInt("shake", value ? 1 : 0); }
        // The drawn pointer of the game, or the plain one of the system.
        public static bool OwnPointer { get => PlayerPrefs.GetInt("own_pointer", 1) == 1; private set { PlayerPrefs.SetInt("own_pointer", value ? 1 : 0); Pointer.Apply(); } }
        // How fast a fight runs: 1, 2 or 3 times.
        static int tourSpeed = 1;
        public static int Speed
        {
            get => Tour.Active ? tourSpeed : Mathf.Clamp(PlayerPrefs.GetInt("battle_speed", 1), 1, 3);
            set { if (Tour.Active) tourSpeed = value; else PlayerPrefs.SetInt("battle_speed", value); }
        }

        // The team fights on its own; everything outside the fight stays with the player.
        // The self-check keeps its own value, so it never touches the player's choice.
        static bool tourAuto;
        public static bool AutoBattle
        {
            get => Tour.Active ? tourAuto : PlayerPrefs.GetInt("auto_battle", 0) == 1;
            set { if (Tour.Active) tourAuto = value; else PlayerPrefs.SetInt("auto_battle", value ? 1 : 0); }
        }

        // English unless the player asks for Turkish.
        public static bool Turkish
        {
            get => Tour.Active ? Environment.GetEnvironmentVariable("XH_LANG") == "tr" : PlayerPrefs.GetInt("turkish", 0) == 1;
            private set { PlayerPrefs.SetInt("turkish", value ? 1 : 0); XHeroS.Core.Lang.Turkish = value; }
        }

        // extraText/extra add one more button, for example "Leave the battle".
        public static void Open(string extraText = null, Action extra = null)
        {
            bool menu = extra == null; // the language is chosen on the title page: everything else is already drawn
            var body = UI.Modal(T("Settings|Ayarlar"), 860, menu ? 806 : 816);
            Row(body, 0, T("Music|Müzik"));
            UI.Slider(body, Sound.MusicVolume, v => Sound.SetVolumes(v, Sound.SfxVolume)).GetComponent<RectTransform>().At(1, 1, 0, -14, 420, 36);
            Row(body, 1, T("Sound effects|Efekt sesi"));
            UI.Slider(body, Sound.SfxVolume, v => Sound.SetVolumes(Sound.MusicVolume, v)).GetComponent<RectTransform>().At(1, 1, 0, -90, 420, 36);
            Toggle(body, 2, T("Full screen|Tam ekran"), () => Screen.fullScreen, SetFullScreen);
            Toggle(body, 3, T("Screen shake|Ekran sarsıntısı"), () => Shake, v => Shake = v);
            Toggle(body, 4, T("Auto battle|Otomatik savaş"), () => AutoBattle, v => AutoBattle = v);
            Toggle(body, 5, T("Animated pointer|Animasyonlu imleç"), () => OwnPointer, v => OwnPointer = v);
            if (menu)
            {
                Row(body, 6, "Language / Dil");
                UI.Button(Turkish ? "Türkçe" : "English", body, () => { Turkish = !Turkish; UI.CloseModal(); Router.Go("menu"); }, 26, null, "button_small").GetComponent<RectTransform>().At(1, 1, 0, -6 * 76 - 4, 200, 56);
            }
            else
                Place(UI.Button(extraText, body, () => { UI.CloseModal(); extra(); }, 28, Palette.Bad), 0.5f, 84, 420);
            Place(UI.Button(T("Close|Kapat"), body, UI.CloseModal, 28), 0.5f, 0, 260);
        }

        static void SetFullScreen(bool on)
        {
            if (on) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
        }

        static void Row(RectTransform body, int i, string text) =>
            UI.Label(text, body, 30, null, TextAnchor.MiddleLeft).rectTransform.At(0, 1, 0, -i * 76, 360, 64);

        static void Toggle(RectTransform body, int i, string text, Func<bool> get, Action<bool> set)
        {
            Row(body, i, text);
            Text label = null;
            Image face = null;
            bool on = get();
            void Paint() { label.text = on ? T("On|Açık") : T("Off|Kapalı"); face.color = on ? Palette.Good : Palette.Steel; }
            var b = UI.Button("-", body, () => { on = !on; set(on); Paint(); }, 26, null, "button_small");
            b.GetComponent<RectTransform>().At(1, 1, 0, -i * 76 - 4, 200, 56);
            label = b.GetComponentInChildren<Text>();
            face = b.GetComponent<Image>();
            Paint();
        }

        static void Place(Button b, float ax, float y, float w) => b.GetComponent<RectTransform>().At(ax, 0, 0, y, w, 68);
    }
}

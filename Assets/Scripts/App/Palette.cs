using UnityEngine;
using XHeroS.Core;

namespace XHeroS.App
{
    // The only place colours are written. See docs/DESIGN.md, "Art book".
    public static class Palette
    {
        public static readonly Color Ink = Hex(0x1C111E), Panel = Hex(0x3A2E5C), PanelLight = Hex(0x6350A6),
            Steel = Hex(0xBFB3D2), Bone = Hex(0xF9EFD9), Hero = Hex(0xCF4452), Accent = Hex(0xF3BE5C), Good = Hex(0x62C596), Bad = Hex(0xF07A72), Mana = Hex(0x7DB6EE);

        static readonly Color[] Elements =
        {
            Hex(0xFF7A45), Hex(0x8FE0FA), Hex(0xFFDC5A), Hex(0x86E8B4),
            Hex(0xCB9A62), Hex(0x5596FF), Hex(0xFFF0BE), Hex(0xA671FF)
        };

        // The light of every place, laid over the figures so they belong to it.
        static readonly Color[] Airs = { Hex(0xF3E4F2), Hex(0xFFDCC4), Hex(0xD8ECFF), Hex(0xE6E0FF), Hex(0xE2F6EA), Hex(0xFFE8CC), Hex(0xD2EEFF), Hex(0xFFF4DC), Hex(0xE2D4FF), Hex(0xF2DCF0), Hex(0xDCD0F8) };
        public static Color Air(string place) => int.TryParse(place.Substring(place.LastIndexOf('_') + 1), out int i) && i > 0 && i < Airs.Length ? Airs[i] : Airs[0];

        static readonly Color[] Rarities = { Hex(0xC6BDB2), Hex(0x74CF92), Hex(0x5C9DFF), Hex(0xB07BFF), Hex(0xFFC654) };

        public static Color Of(Element e) => Elements[(int)e];
        public static Color Of(Element a, Element b) => Color.Lerp(Of(a), Of(b), 0.5f);
        public static Color Rarity(int tier) => Rarities[Mathf.Clamp(tier, 0, Rarities.Length - 1)];
        public static Color Alpha(Color c, float a) { c.a = a; return c; }

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}

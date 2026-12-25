using System;
using UnityEngine;
using UnityEngine.UI;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.App
{
    // Pictures of fighters: the tall card with a rarity rim and the small square bust. Used by the menus and by the fight.
    public static class Cards
    {
        public const float Tall = 1.3f; // height of a card for a width of one

        // Creatures have one picture per element, everyone else a single one; a skin has its own.
        public static string Picture(FighterDef d, Element e, int skin = 0)
        {
            if (skin > 0) return "Portraits/" + d.Id + Skins.Suffix(skin);
            if (d.Boss) return "Portraits/" + d.Id;
            return "Portraits/" + (Fighters.IsWild(d.Id) ? d.Id + "_" + Elements.Id(e) : d.Id);
        }

        static Image Layer(string skin, Transform p, Color c)
        {
            var i = UI.Skin(skin, p, c); i.type = Image.Type.Simple; i.raycastTarget = false; i.rectTransform.Fill(); return i;
        }

        // An element as a gem in a gilded seat.
        public static RectTransform Gem(Transform p, Element e, float size)
        {
            var seat = UI.Box("Gem", p, Color.white); seat.sprite = UI.Sprite("Ui/gem"); seat.raycastTarget = false; seat.rectTransform.sizeDelta = new Vector2(size, size);
            UI.Icon("Icons/el_" + Elements.Id(e), seat.transform, size * 0.66f, Palette.Of(e)).rectTransform.At(0.5f, 0.5f, 0, 0, size * 0.66f, size * 0.66f); return seat.rectTransform;
        }

        // The upper part of the picture, cut to a box.
        public static RectTransform Bust(Transform p, FighterDef d, Element e, float w, float h, Color? tint = null, int skin = 0)
        {
            var box = UI.Node("Bust", p); box.gameObject.AddComponent<RectMask2D>(); box.sizeDelta = new Vector2(w, h);
            var i = UI.Icon(Picture(d, e, skin), box, w, tint); i.preserveAspect = false; i.rectTransform.At(0.5f, 1, 0, 0, w * 1.12f, w * 1.12f * Tall); i.rectTransform.pivot = new Vector2(0.5f, 1);
            return box;
        }

        // A square bust on a plate in the colour of its element.
        public static Button Tile(Transform p, FighterDef d, Element e, float size, Color rim, Action click, string corner = null, bool known = true, int skin = 0)
        {
            var b = UI.Button(null, p, click, 20, Color.Lerp(rim, Color.white, 0.1f), "slot"); ((RectTransform)b.transform).sizeDelta = new Vector2(size, size);
            var back = UI.Box("Back", b.transform, Color.Lerp(Palette.Of(e), Palette.Ink, 0.35f)); back.raycastTarget = false; back.rectTransform.Fill(8, 10, 8, 8);
            var bust = Bust(b.transform, d, e, size - 14, size - 16, known ? Color.white : new Color(0.07f, 0.06f, 0.09f), skin); bust.At(0.5f, 0.5f, 0, 1, size - 14, size - 16);
            float gem = Mathf.Max(28, size * 0.32f); Gem(b.transform, e, gem).At(0, 1, -3, 3, gem, gem);
            if (corner != null) { var foot = UI.Skin("tile_foot", b.transform); foot.raycastTarget = false; foot.rectTransform.Fill(6, 8, 6, 6); }
            if (corner != null) UI.Label(corner, b.transform, 20, Palette.Bone, TextAnchor.LowerRight, true).Outlined(1.5f).rectTransform.Fill(4, 6, 9, 0);
            return b;
        }

        // The tall card. A level below zero is a number of copies. stars: rank, violet: how many of them are awakened.
        public static Button Card(Transform p, FighterDef d, Element e, int level, int stars, int violet, float w, Action click, bool named = false, bool picked = false, int skin = 0)
        {
            float k = w / 200;
            var root = UI.Box("Card", p, Color.clear); root.rectTransform.sizeDelta = new Vector2(w, w * Tall);
            var b = root.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => { Sound.Play("ui_click"); click?.Invoke(); }); b.interactable = click != null; root.raycastTarget = click != null;
            if (click != null) root.gameObject.AddComponent<Hover>();
            var rare = Palette.Rarity((int)d.Rarity); if (d.Boss) rare = Palette.Bad;
            var glass = Layer("card_back", root.transform, Color.Lerp(Palette.Of(e), Palette.Panel, 0.22f)); glass.gameObject.AddComponent<Mask>(); // the banner cuts the picture
            var pic = UI.Icon(Picture(d, e, skin), glass.transform, w); pic.preserveAspect = false; pic.rectTransform.Fill(6 * k, 8 * k, 6 * k, 6 * k);
            Layer("card_foot", root.transform, Color.white);
            Layer("card_rim", root.transform, picked ? Color.white : rare);
            float el = Mathf.Max(34, 50 * k); Gem(root.transform, e, el).At(0, 1, 2 * k, -2 * k, el, el);
            float size = Mathf.Max(15, 24 * k), step = size * 0.86f;
            for (int i = 0; i < stars; i++) UI.Icon("Icons/star", root.transform, size, i < violet ? Color.Lerp(Palette.Rarity(3), Color.white, 0.15f) : Palette.Accent).rectTransform.At(0.5f, 0, (i - (stars - 1) / 2f) * step, 21 * k, size, size);
            float y = 22 * k + size; int text = Mathf.Max(20, Mathf.RoundToInt(23 * k));
            UI.Label(named ? d.Name : T("Lv |Sv ") + level, root.transform, text, Palette.Bone, TextAnchor.LowerCenter, true).Outlined(1.5f).rectTransform.Fill(4, y, 4, 0);
            if (named && level != 0) UI.Label(level < 0 ? "×" + -level : level.ToString(), root.transform, text, Palette.Bone, TextAnchor.UpperRight, true).Outlined(1.5f).rectTransform.Fill(0, 0, 14 * k, 12 * k);
            if (picked) { var glow = Layer("card_rim", root.transform, Palette.Accent); glow.rectTransform.Fill(-5, -6, -5, -6); }
            return b;
        }

        public static Button Card(Transform p, Champion c, float w, Action click, bool named = false, bool picked = false) => Card(p, c.Def, c.Def.Element, c.Level, c.Rank, c.Ascend, w, click, named, picked, Skin(c));
        // What the player's champions wear.
        public static int Skin(Champion c) => Game.Session.State.SkinOf(c.Id);

        // Somebody the player has not met: a shut card with only a shape behind dark glass and a lock.
        public static Button Shut(Transform p, FighterDef d, float w, Action click)
        {
            float k = w / 200; var root = UI.Box("Card", p, Color.clear); root.rectTransform.sizeDelta = new Vector2(w, w * Tall);
            var b = root.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav; b.onClick.AddListener(() => { Sound.Play("ui_click"); click?.Invoke(); }); root.gameObject.AddComponent<Hover>();
            var glass = Layer("card_back", root.transform, Color.Lerp(Palette.Panel, Palette.Ink, 0.55f)); glass.gameObject.AddComponent<Mask>();
            var pic = UI.Icon(Picture(d, d.Element), glass.transform, w, Color.Lerp(Palette.Ink, Palette.Panel, 0.12f)); pic.preserveAspect = false; pic.rectTransform.Fill(6 * k, 8 * k, 6 * k, 6 * k);
            Layer("card_foot", root.transform, Color.Lerp(Color.white, Palette.Ink, 0.35f)); Layer("card_rim", root.transform, Color.Lerp(Palette.Rarity((int)d.Rarity), Palette.Ink, 0.5f));
            UI.Icon("Icons/lock", root.transform, 74 * k, Color.Lerp(Palette.Steel, Palette.Ink, 0.15f)).rectTransform.At(0.5f, 0.5f, 0, 8 * k, 74 * k, 74 * k);
            UI.Label("???", root.transform, Mathf.Max(20, Mathf.RoundToInt(23 * k)), Palette.Steel, TextAnchor.LowerCenter, true).rectTransform.Fill(4, 24 * k, 4, 0); return b;
        }

        // A place nobody stands in.
        public static Button Empty(Transform p, float w, string text, Action click)
        {
            var b = UI.Button(null, p, click, 20, Palette.Alpha(Color.white, 0.55f), "slot"); ((RectTransform)b.transform).sizeDelta = new Vector2(w, w * Tall);
            UI.Label(text, b.transform, 22, Palette.Steel, TextAnchor.MiddleCenter, true).rectTransform.Fill(10, 10, 10, 10); return b;
        }

        public static string Icon(Role r) => "role_" + new[] { "attack", "defense", "health", "support" }[(int)r];
        public static string Icon(GearSlot s) => "slot_" + new[] { "weapon", "helm", "shield", "gloves", "armor", "boots" }[(int)s];
        public static string Icon(StoneId s) => "stone_" + new[] { "green", "ancient", "sacred", "sun", "moon", "twin", "star" }[(int)s];
    }
}

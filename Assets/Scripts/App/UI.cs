using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace XHeroS.App
{
    // Small uGUI factory so every screen looks the same. Reference size 1920x1080.
    public static class UI
    {
        static Font font, strong, titles;
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        // Alegreya Sans for reading, Amarante (Art Nouveau) for big headings. Both travel with the game.
        public static Font Font => font != null ? font : font = Resources.Load<Font>("Fonts/AlegreyaSans-Medium");
        static Font Strong => strong != null ? strong : strong = Resources.Load<Font>("Fonts/AlegreyaSans-Bold");
        static Font Titles => titles != null ? titles : titles = Resources.Load<Font>("Fonts/Amarante-Regular");

        // path is relative to Resources/Art, for example "Icons/el_fire".
        public static Sprite Sprite(string path)
        {
            if (sprites.TryGetValue(path, out var s)) return s;
            s = Resources.Load<Sprite>("Art/" + path);
            if (s == null) Debug.LogWarning("XH_MISSING Art/" + path);
            return sprites[path] = s;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static Image Box(string name, Transform parent, Color color)
        {
            var img = Node(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        // Nine-slice piece from Art/Ui.
        public static Image Skin(string sprite, Transform parent, Color? tint = null)
        {
            var img = Box(sprite, parent, tint ?? Color.white);
            img.sprite = Sprite("Ui/" + sprite);
            img.type = Image.Type.Sliced;
            return img;
        }

        public static Image Icon(string path, Transform parent, float size, Color? tint = null)
        {
            var img = Box(path, parent, tint ?? Color.white);
            img.sprite = Sprite(path);
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        public static Text Label(string text, Transform parent, int size, Color? color = null,
            TextAnchor align = TextAnchor.MiddleCenter, bool bold = false)
        {
            var t = Node("Text", parent).gameObject.AddComponent<Text>();
            bool title = bold && size >= 26; t.font = title ? Titles : bold ? Strong : Font;
            t.text = XHeroS.Core.Lang.One(text);
            t.fontSize = Mathf.RoundToInt(size * (title ? 1.06f : 1.12f)); // both faces look as big as the size says
            t.color = color ?? Palette.Bone;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Text Outlined(this Text t, float width = 2)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Palette.Ink;
            o.effectDistance = new Vector2(width, -width);
            return t;
        }

        public static Button Button(string text, Transform parent, Action click, int size = 30, Color? tint = null, string skin = "button")
        {
            var face = tint ?? Palette.PanelLight;
            var img = Skin(skin, parent, face);
            var b = img.gameObject.AddComponent<Button>();
            var c = b.colors;
            c.highlightedColor = new Color(1, 1, 1, 1);
            c.normalColor = new Color(0.92f, 0.92f, 0.94f, 1);
            c.selectedColor = c.normalColor;
            c.pressedColor = new Color(0.65f, 0.65f, 0.7f, 1);
            c.disabledColor = new Color(0.78f, 0.74f, 0.7f, 0.5f);
            c.fadeDuration = 0.08f;
            b.colors = c;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None; // the keys of the fight must never press a focused button
            b.navigation = nav;
            b.onClick.AddListener(() => { Sound.Play("ui_click"); click?.Invoke(); });
            img.gameObject.AddComponent<Hover>();
            if (!string.IsNullOrEmpty(text)) Label(text, img.transform, size, face.grayscale > 0.62f ? Palette.Ink : Palette.Bone, TextAnchor.MiddleCenter, true).rectTransform.Fill(12, 6, 12, 6);
            return b;
        }

        public static Bar Bar(Transform parent, Color fill, bool withText = true)
        {
            var frame = Skin("bar_frame", parent);
            var bar = frame.gameObject.AddComponent<Bar>();
            bar.Build(fill, withText);
            return bar;
        }

        // Vertical scroll area. Returns the content node, which grows with its children.
        public static RectTransform Scroll(Transform parent, float spacing = 12, int padding = 8)
        {
            var view = Node("Scroll", parent).Fill();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            var content = Node("Content", view);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childControlHeight = v.childForceExpandHeight = false;
            v.childControlWidth = v.childForceExpandWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var s = view.gameObject.AddComponent<ScrollRect>();
            s.content = content;
            s.viewport = view;
            s.horizontal = false;
            s.scrollSensitivity = 40;
            s.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        public static Slider Slider(Transform parent, float value, Action<float> changed)
        {
            var back = Skin("bar_frame", parent);
            var area = Node("Area", back.transform).Fill(6, 6, 6, 6);
            var fill = Box("Fill", area, Palette.Accent).rectTransform.Fill();
            var knobArea = Node("KnobArea", back.transform).Fill(14, 0, 14, 0);
            var knob = Box("Knob", knobArea, Palette.Bone);
            knob.rectTransform.sizeDelta = new Vector2(20, 18);
            var s = back.gameObject.AddComponent<Slider>();
            s.fillRect = fill;
            s.handleRect = knob.rectTransform;
            s.targetGraphic = knob;
            s.value = value;
            var nav = s.navigation;
            nav.mode = Navigation.Mode.None;
            s.navigation = nav;
            s.onValueChanged.AddListener(v => changed(v));
            return s;
        }

        // Dimmed dialog in the modal layer. Destroy the returned node's parent, or call CloseModal, to close it.
        public static RectTransform Modal(string title, float w, float h)
        {
            XHeroS.App.Hint.Hide();
            var dim = Box("Modal", Router.Modals, Palette.Alpha(Palette.Ink, 0.75f));
            dim.rectTransform.Fill();
            var frame = Skin("dialog", dim.transform);
            frame.rectTransform.At(0.5f, 0.5f, 0, 0, w, h);
            var ribbon = Skin("ribbon", frame.transform); ribbon.raycastTarget = false; ribbon.rectTransform.At(0.5f, 1, 0, 24, Mathf.Clamp(title.Length * 23 + 210, 380, w - 60), 84);
            Label(title, ribbon.transform, 36, Palette.Bone, TextAnchor.MiddleCenter, true).rectTransform.Fill(40, 17, 40, 4);
            var body = Node("Body", frame.transform).Fill(48, 40, 48, 100);
            var f = frame.rectTransform;
            Tween.Run(Router.Modals.GetComponentInParent<Router>(), 0.22f,
                t => { if (f != null) f.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1, t); }, Ease.OutBack);
            return body;
        }

        // Explains something while the pointer rests on it.
        public static T Hint<T>(this T c, string title, string text) where T : Component { XHeroS.App.Hint.On(c, title, () => text); return c; }
        public static T Hint<T>(this T c, string title, Func<string> text) where T : Component { XHeroS.App.Hint.On(c, title, text); return c; }

        // A layer for things that never stand still: they redraw alone.
        public static RectTransform Alive(Transform parent) { var r = Node("Alive", parent); r.gameObject.AddComponent<Canvas>(); r.Fill(); return r; }
        public static Sway Sway(this Component c, float lift = 0, float tilt = 0, float turn = 0, float swell = 0, float speed = 1, float phase = 0) { var s = c.gameObject.AddComponent<Sway>(); s.Lift = lift; s.Tilt = tilt; s.Turn = turn; s.Swell = swell; s.Speed = speed; s.Phase = phase; return s; }

        // The star that crowns a big frame.
        public static void Crest(Transform frame)
        {
            var i = Box("Crest", frame, Color.white); i.sprite = Sprite("Ui/crest"); i.raycastTarget = false; i.rectTransform.At(0.5f, 1, 0, 29, 132, 54);
        }

        public static void CloseModal()
        {
            if (Router.ModalOpen) UnityEngine.Object.Destroy(Router.Modals.GetChild(Router.Modals.childCount - 1).gameObject);
        }

        public static void Toast(string text, Color? color = null, float w = 760)
        {
            var box = Skin("panel_dark", Router.Modals.parent);
            box.raycastTarget = false;
            var rt = box.rectTransform.At(0.5f, 1, 0, -150, w, text.Length * 15 > w - 40 ? 112 : 72);
            Label(text, rt, 28, color ?? Palette.Bone, TextAnchor.MiddleCenter, true).rectTransform.Fill(20, 4, 20, 4);
            var g = box.gameObject.AddComponent<CanvasGroup>();
            Tween.Run(Router.Modals.GetComponentInParent<Router>(), Mathf.Max(2.2f, text.Length * 0.03f), t =>
            {
                if (g == null) return;
                g.alpha = Mathf.Min(1, Mathf.Min(t * 12, (1 - t) * 5));
                rt.anchoredPosition = new Vector2(0, -150 - 20 * Mathf.Min(1, t * 8));
            }, Ease.Linear, true, () => { if (box != null) UnityEngine.Object.Destroy(box.gameObject); });
        }

        // Layout helpers.
        public static RectTransform Fill(this RectTransform r, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom);
            r.offsetMax = new Vector2(-right, -top);
            return r;
        }

        // Anchor point (ax, ay) in 0..1 is also the pivot, so (0,1) places from the top left corner.
        public static RectTransform At(this RectTransform r, float ax, float ay, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        public static RectTransform Top(this RectTransform r, float y, float height, float side = 0)
        {
            r.anchorMin = new Vector2(0, 1);
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 1);
            r.offsetMin = new Vector2(side, -y - height);
            r.offsetMax = new Vector2(-side, -y);
            return r;
        }

        public static void Clear(this Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i);
                child.SetParent(null, false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
    }

    // Grows a little under the pointer.
    public class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        float target = 1; static Hover over;
        // Whether the pointer rests on something that can be pressed.
        public static bool Any => over != null && over.isActiveAndEnabled;
        public void OnPointerEnter(PointerEventData e)
        {
            var b = GetComponent<Button>();
            if (b != null && !b.interactable) return;
            target = 1.04f; over = this;
            Sound.Play("ui_hover", 0.5f);
        }
        public void OnPointerExit(PointerEventData e) { target = 1; if (over == this) over = null; }
        void OnDisable() { target = 1; if (over == this) over = null; transform.localScale = Vector3.one; }
        void Update() => transform.localScale = Vector3.one * Mathf.Lerp(transform.localScale.x, target, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
    }

    // Progress bar with a pale trail that catches up, so losses are readable.
    public class Bar : MonoBehaviour
    {
        RectTransform fill, trail;
        Text label;
        float shown = 1, trailShown = 1, target = 1;
        public Image FillImage { get; private set; }

        public void Build(Color color, bool withText)
        {
            var area = UI.Node("Area", transform).Fill(5, 5, 5, 5);
            trail = UI.Box("Trail", area, Palette.Alpha(Palette.Bone, 0.65f)).rectTransform.Fill();
            FillImage = UI.Skin("bar_fill", area, color);
            fill = FillImage.rectTransform.Fill();
            if (withText)
            {
                label = UI.Label("", transform, 20, Palette.Bone, TextAnchor.MiddleCenter, true).Outlined(1.5f);
                label.rectTransform.Fill();
            }
            foreach (var g in GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        public void Set(float value, float max, string text = null, bool instant = false)
        {
            target = max <= 0 ? 0 : Mathf.Clamp01(value / max);
            if (label != null) label.text = text ?? Mathf.CeilToInt(value) + " / " + Mathf.CeilToInt(max);
            if (instant) { shown = trailShown = target; Apply(); }
        }

        void Update()
        {
            shown = Mathf.Lerp(shown, target, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime));
            trailShown = target > trailShown ? shown : Mathf.MoveTowards(trailShown, target, Time.unscaledDeltaTime * 0.45f);
            Apply();
        }

        void Apply()
        {
            fill.anchorMax = new Vector2(shown, 1);
            trail.anchorMax = new Vector2(Mathf.Max(trailShown, shown), 1);
            fill.gameObject.SetActive(shown > 0.004f);
        }
    }
}

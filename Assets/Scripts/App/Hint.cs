using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace XHeroS.App
{
    // A small box of text that appears while the pointer rests on something and says what it is for.
    public class Hint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        const float Wait = 0.22f, Width = 470;
        static Hint now; static GameObject box;
        public string Title => title;
        string title; Func<string> text; float since = -1;

        public static void On(Component c, string title, Func<string> text) { var h = c.gameObject.GetComponent<Hint>() ?? c.gameObject.AddComponent<Hint>(); h.title = title; h.text = text; }
        public void OnPointerEnter(PointerEventData e) { Hide(); now = this; since = Time.unscaledTime; }
        public void OnPointerExit(PointerEventData e) { if (now == this) Hide(); }
        public void OnPointerDown(PointerEventData e) { if (now == this) Hide(); }
        void OnDisable() { if (now == this) Hide(); }
        void Update() { if (now == this && box == null && since >= 0 && Time.unscaledTime - since > Wait) Show(); }

        public static void Hide() { if (box != null) Destroy(box); box = null; if (now != null) now.since = -1; now = null; }

        // Also called by the self-check, which has no pointer to rest anywhere.
        public void Show()
        {
            Hide(); now = this;
            var layer = (RectTransform)Router.Modals.parent; var skin = UI.Skin("panel", layer); skin.raycastTarget = false; box = skin.gameObject; var r = skin.rectTransform;
            var head = UI.Label(title, r, 25, Palette.Accent, TextAnchor.UpperLeft, true); head.rectTransform.Top(16, 36, 26);
            var body = UI.Label(text(), r, 22, Palette.Bone, TextAnchor.UpperLeft); body.rectTransform.Top(54, 40, 26);
            float h = body.cachedTextGeneratorForLayout.GetPreferredHeight(body.text, body.GetGenerationSettings(new Vector2(Width - 52, 0))) / body.pixelsPerUnit; h = Mathf.Ceil(h); body.rectTransform.Top(54, h, 26); h += 76;
            // Above the thing it explains, below it when there is no room; never outside the screen.
            var c = new Vector3[4]; ((RectTransform)transform).GetWorldCorners(c); Vector2 low = layer.InverseTransformPoint(c[0]), high = layer.InverseTransformPoint(c[2]); var all = layer.rect;
            float x = Mathf.Clamp((low.x + high.x) / 2, all.xMin + Width / 2 + 12, all.xMax - Width / 2 - 12), y = high.y + 10 + h < all.yMax - 8 ? high.y + 10 + h / 2 : low.y - 10 - h / 2;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.pivot = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(Width, h); r.localPosition = new Vector3(x, y, 0);
            var g = box.AddComponent<CanvasGroup>(); g.blocksRaycasts = false; Tween.Run(this, 0.14f, t => { if (g == null) return; g.alpha = t; r.localScale = Vector3.one * (0.96f + 0.04f * t); });
        }
    }

    // Gentle endless movement of a picture. Give it a canvas of its own (UI.Alive), so the page around it is not rebuilt every frame.
    public class Sway : MonoBehaviour
    {
        public float Lift, Tilt, Turn, Swell, Speed = 1, Phase; Vector2 home; RectTransform r;
        void Start() { r = (RectTransform)transform; home = r.anchoredPosition; Phase += home.x * 0.013f; }
        void Update()
        {
            float t = Time.unscaledTime * Speed + Phase; if (Lift != 0) r.anchoredPosition = home + new Vector2(0, Mathf.Sin(t * 1.7f) * Lift);
            if (Turn != 0) r.localRotation = Quaternion.Euler(0, 0, t * Turn); else if (Tilt != 0) r.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f + 1) * Tilt);
            if (Swell != 0) r.localScale = Vector3.one * (1 + Mathf.Sin(t * 2.3f) * Swell);
        }
    }
}

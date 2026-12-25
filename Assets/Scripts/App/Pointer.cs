using UnityEngine;
using UnityEngine.UI;

namespace XHeroS.App
{
    // The game's own mouse pointer: a gilded blade that breathes a little, leans over things that can be pressed,
    // dips when it clicks and leaves glints behind. It lives on a canvas of its own, so moving it never rebuilds a page.
    public class Pointer : MonoBehaviour
    {
        const int Glints = 14; const float Size = 58;
        static Pointer I;
        RectTransform root, blade; Image face, gem, ring; readonly Image[] glint = new Image[Glints]; readonly float[] life = new float[Glints]; readonly Vector2[] speed = new Vector2[Glints]; readonly float[] spin = new float[Glints];
        CanvasScaler scaler; Vector2 last, gate; float travelled, press, lean, wave = 1; int next; bool shown;
        // The self-check places the pointer itself; null = follow the mouse.
        public static Vector2? Held;
        public static bool Pressed;

        public static void Init(GameObject host)
        {
            if (!Settings.OwnPointer) return;
            var canvas = new GameObject("Pointer", typeof(RectTransform)).AddComponent<Canvas>(); canvas.transform.SetParent(host.transform); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 1000;
            I = canvas.gameObject.AddComponent<Pointer>(); I.scaler = canvas.gameObject.AddComponent<CanvasScaler>(); I.scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; I.scaler.referenceResolution = new Vector2(1920, 1080); I.scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            I.Build();
        }
        public static void Apply() { if (Settings.OwnPointer && I == null) Init(Boot.Host); else if (!Settings.OwnPointer && I != null) { Cursor.visible = true; Destroy(I.gameObject); I = null; } }

        void Build()
        {
            for (int i = 0; i < Glints; i++) { glint[i] = UI.Icon(i % 3 == 0 ? "Vfx/star_06" : "Vfx/magic_05", transform, 22, Color.clear); glint[i].rectTransform.anchorMin = glint[i].rectTransform.anchorMax = Vector2.zero; glint[i].enabled = false; }
            root = UI.Node("Root", transform); root.anchorMin = root.anchorMax = Vector2.zero; root.sizeDelta = Vector2.zero;
            ring = UI.Icon("Vfx/circle_02", root, 60, Color.clear); ring.enabled = false;
            blade = UI.Node("Blade", root); blade.sizeDelta = Vector2.zero;
            face = UI.Icon("Ui/cursor", blade, Size); face.rectTransform.pivot = new Vector2(14 / 128f, 1 - 10 / 128f); face.rectTransform.anchoredPosition = Vector2.zero;
            gem = UI.Icon("Ui/cursor_gem", blade, 20, Palette.Hero); gem.rectTransform.anchoredPosition = new Vector2(38, -41) * (Size / 58);
            Show(false);
        }
        void Show(bool on) { shown = on; root.gameObject.SetActive(on); }
        void OnDisable() => Cursor.visible = true;
        void OnApplicationFocus(bool on) { if (!on) Cursor.visible = true; }

        void LateUpdate()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime), k = Screen.width / 1920f; k = Mathf.Min(k, Screen.height / 1080f); if (k <= 0) return;
            Vector2 mouse = Held ?? (Vector2)Input.mousePosition; bool inside = Held != null || !Tour.Active && Application.isFocused && mouse.x >= 0 && mouse.y >= 0 && mouse.x <= Screen.width && mouse.y <= Screen.height;
            if (!Tour.Active && Cursor.visible == inside) Cursor.visible = !inside;
            if (inside != shown) { Show(inside); last = mouse / k; }
            if (inside)
            {
                var at = mouse / k; root.anchoredPosition = at; float t = Time.unscaledTime; bool hot = Hover.Any, down = Held != null ? Pressed : Input.GetMouseButton(0);
                if ((Held != null ? down && press < 0.02f : Input.GetMouseButtonDown(0))) { wave = 0; for (int i = 0; i < 5; i++) Glint(at, Quaternion.Euler(0, 0, i * 72 + 20) * Vector2.up * 150, 0.42f); }
                press = Mathf.Lerp(press, down ? 1 : 0, 1 - Mathf.Exp(-26 * dt)); lean = Mathf.Lerp(lean, hot ? 1 : 0, 1 - Mathf.Exp(-14 * dt));
                blade.localRotation = Quaternion.Euler(0, 0, lean * 13 + press * 9 + Mathf.Sin(t * 2.1f) * 1.6f); blade.localScale = Vector3.one * (1 + lean * 0.07f - press * 0.13f);
                // The heart turns like a coin and lights up over a button.
                float turn = Mathf.Cos(t * (2.2f + lean * 3.4f)); var gt = gem.rectTransform; gt.localScale = new Vector3(Mathf.Abs(turn) * 0.75f + 0.25f, 1 + 0.08f * Mathf.Sin(t * 3), 1); gem.color = Color.Lerp(Color.Lerp(Palette.Hero, Color.white, turn > 0 ? 0.12f : 0), Palette.Accent, lean);
                travelled += (at - last).magnitude; if (travelled > 95) { travelled = 0; Glint(at + new Vector2(30, -34), (last - at).normalized * 26 + Vector2.down * 30, 0.5f); }
                last = at;
            }
            if (wave < 1) { wave = Mathf.Min(1, wave + dt * 3.6f); ring.enabled = wave < 1; ring.rectTransform.localScale = Vector3.one * (0.25f + 0.95f * Ease.OutCubic(wave)); ring.color = Palette.Alpha(Palette.Accent, 0.8f * (1 - wave)); }
            for (int i = 0; i < Glints; i++)
            {
                if (life[i] <= 0) continue; life[i] -= dt * 2; var g = glint[i]; if (life[i] <= 0) { g.enabled = false; continue; }
                g.rectTransform.anchoredPosition += speed[i] * dt; speed[i] *= 1 - 3 * dt; g.rectTransform.localRotation = Quaternion.Euler(0, 0, life[i] * spin[i]); g.rectTransform.localScale = Vector3.one * Mathf.Sin(Mathf.Clamp01(life[i]) * Mathf.PI) * 0.9f; g.color = Palette.Alpha(Color.Lerp(Palette.Accent, Color.white, life[i] * 0.7f), Mathf.Clamp01(life[i] * 2));
            }
        }
        void Glint(Vector2 at, Vector2 v, float seconds) { int i = next = (next + 1) % Glints; life[i] = seconds * 2; speed[i] = v; spin[i] = (i % 2 * 2 - 1) * 90; glint[i].enabled = true; glint[i].rectTransform.anchoredPosition = at; }
    }
}

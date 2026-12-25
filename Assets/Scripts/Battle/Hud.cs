using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Battle
{
    // Health, turn gauge, element and statuses of one fighter. It floats over the head; bosses get a wide one at the top of the screen.
    public class Plate : MonoBehaviour
    {
        public RectTransform Rect;
        Bar hp, gauge;
        Text name, fit;
        RectTransform statuses;
        Image element;
        string shown = "";
        int max;
        bool boss;
        float scale = 1;

        public static Plate Create(Transform parent, UnitSnapshot u, Action click, Action<bool> hover)
        {
            var rt = UI.Node("Plate", parent); var p = rt.gameObject.AddComponent<Plate>(); p.Rect = rt; p.max = u.MaxHp; bool boss = p.boss = u.Boss;
            float w = boss ? 760 : u.Elite ? 176 : 156;
            if (boss) rt.At(0.5f, 1, 0, -96, w, 96); else { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0); rt.sizeDelta = new Vector2(w, 46); }
            var hit = rt.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            var b = rt.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => click());
            rt.gameObject.AddComponent<TipArea>().On = hover;
            float left = boss ? 0 : 30;
            p.hp = UI.Bar(rt, u.Ally ? Palette.Good : Palette.Bad, boss); p.hp.GetComponent<RectTransform>().At(0, 1, left, boss ? -40 : -8, w - left, boss ? 36 : 21);
            p.gauge = UI.Bar(rt, Palette.Mana, false); p.gauge.GetComponent<RectTransform>().At(0, 1, left + (boss ? 0 : 3), boss ? -76 : -27, w - left - (boss ? 0 : 6), boss ? 16 : 12);
            float e = boss ? 58 : 36;
            p.element = UI.Icon("Icons/el_" + Elements.Id(u.Element), rt, e, Palette.Of(u.Element)); p.element.rectTransform.At(0, 1, boss ? -66 : -2, boss ? -34 : -5, e, e);
            if (boss) { p.name = UI.Label(u.Name, rt, 30, Palette.Bone, TextAnchor.MiddleLeft, true).Outlined(1.5f); p.name.rectTransform.At(0, 1, 0, 2, w, 40); }
            else UI.Label(u.Level.ToString(), p.element.transform, 20, Palette.Bone, TextAnchor.LowerCenter, true).Outlined(1.5f).rectTransform.Fill(-12, -17, -12, 0);
            p.fit = UI.Label("", rt, boss ? 24 : 20, Palette.Good, boss ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter, true).Outlined(1.5f); p.fit.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (boss) p.fit.rectTransform.At(1, 1, 0, 0, 300, 36); else p.fit.rectTransform.At(0.5f, 1, 0, 50, w, 28);
            p.statuses = UI.Node("Statuses", rt);
            if (boss) p.statuses.At(0, 1, 0, -94, w, 34); else p.statuses.At(0.5f, 1, 0, 24, w + 40, 30);
            var row = p.statuses.gameObject.AddComponent<HorizontalLayoutGroup>(); row.childAlignment = boss ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter; row.spacing = 2;
            row.childControlHeight = row.childControlWidth = row.childForceExpandHeight = row.childForceExpandWidth = false;
            return p;
        }

        public void Element(Element e) { element.sprite = UI.Sprite("Icons/el_" + Elements.Id(e)); element.color = Palette.Of(e); }
        public void Health(int hp, int shield, bool instant = false) => this.hp.Set(hp, max, (shield > 0 ? Names.Big(hp) + " +" + Names.Big(shield) : Names.Big(hp) + " / " + Names.Big(max)), instant);
        public void Gauge(double v, bool instant = false) => gauge.Set((float)v, 100, null, instant);
        // Six fit over a head; the tooltip knows the rest.
        public void Statuses(List<StatusSnapshot> list) => Hud.Statuses(statuses, boss ? list : list.Take(5).ToList(), ref shown, boss ? 34 : 29);
        public void Fit(string text, Color c) { fit.text = text; fit.color = c; }
        public void Selected(bool on) => scale = on ? 1.12f : 1;
        void Update() => transform.localScale = Vector3.one * Mathf.Lerp(transform.localScale.x, scale, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime));
    }

    public class Hud : MonoBehaviour
    {
        // One power of the champion whose turn it is.
        class Slot { public RectTransform Root; public Image Face, Glow, Icon; public Text Name, Wait; public Button Button; public CanvasGroup Group; }

        public RectTransform World, Top;
        public Action<int> Chosen;
        readonly Slot[] slots = new Slot[3];
        RectTransform order, tooltip, who, bar;
        Text wave, tip, speed, auto, tipTitle, tipText, whoName, whoText;
        Image autoFace, tipBack;
        bool? autoShown;
        string shownOrder = "";
        GameObject banner;
        UnitSnapshot acting;
        readonly List<Vector4> pops = new List<Vector4>();

        static Sprite footSprite;
        static Sprite Foot()
        {
            if (footSprite != null) return footSprite;
            var t = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 32; y++) { float a = 1 - y / 31f; t.SetPixel(0, y, new Color(1, 1, 1, a * a)); }
            t.Apply(); return footSprite = Sprite.Create(t, new Rect(0, 0, 1, 32), new Vector2(0.5f, 0.5f));
        }

        public static Hud Create(RectTransform root, string title, Action pause, Func<string> speedToggle, string speedNow, Action autoToggle)
        {
            var h = UI.Node("Hud", root).Fill().gameObject.AddComponent<Hud>(); var r = (RectTransform)h.transform;
            h.World = UI.Node("World", r); h.World.At(0.5f, 0.5f, 0, 0, 0, 0);

            // The champion whose turn it is, and the powers
            h.bar = UI.Node("Bar", r); h.bar.At(0.5f, 0, 0, 0, 1880, 196);
            // A soft dark foot, so names stay readable on a bright floor.
            var foot = UI.Box("Foot", h.bar, Palette.Alpha(Palette.Ink, 0.72f)); foot.sprite = Foot(); foot.raycastTarget = false; foot.rectTransform.At(0.5f, 0, 0, 0, 2600, 250);
            h.who = UI.Node("Who", h.bar); h.who.At(0, 0, 0, 18, 700, 150);
            for (int i = 0; i < 3; i++)
            {
                int n = i; var b = UI.Button(null, h.bar, () => h.Chosen?.Invoke(n), 20, Color.white, "ring"); var s = h.slots[i] = new Slot { Button = b, Face = b.GetComponent<Image>(), Group = b.gameObject.AddComponent<CanvasGroup>() };
                s.Face.type = Image.Type.Simple; float size = i == 0 ? 128 : 146; s.Root = b.GetComponent<RectTransform>().At(1, 0, -10 - (2 - i) * 176, 42, size, size);
                s.Glow = UI.Icon("Vfx/glow", s.Root, size * 1.5f); s.Glow.transform.SetAsFirstSibling(); s.Glow.raycastTarget = false;
                s.Icon = UI.Icon("Icons/star", s.Root, size * 0.52f); s.Icon.rectTransform.At(0.5f, 0.5f, 0, 2, size * 0.52f, size * 0.52f);
                s.Wait = UI.Label("", s.Root, 58, Palette.Bone, TextAnchor.MiddleCenter, true).Outlined(3); s.Wait.rectTransform.Fill();
                s.Name = UI.Label("", s.Root, 20, Palette.Bone, TextAnchor.UpperCenter, true).Outlined(2); s.Name.rectTransform.At(0.5f, 0, 0, -42, 172, 48); s.Name.rectTransform.pivot = new Vector2(0.5f, 0); s.Name.lineSpacing = 0.82f;
                var key = UI.Skin("seal", s.Root, Palette.Steel); key.raycastTarget = false; key.rectTransform.At(0, 1, 2, 0, 40, 36); UI.Label((i + 1).ToString(), key.transform, 20, Palette.Ink, TextAnchor.MiddleCenter, true).rectTransform.Fill(0, 4, 0, 0);
                b.gameObject.AddComponent<TipArea>().On = on => h.About(on ? n : -1);
            }
            h.bar.gameObject.SetActive(false);

            // Top row
            h.Top = UI.Node("Top", r).Fill();
            h.order = UI.Node("Order", h.Top); h.order.At(0, 1, 22, -18, 660, 76);
            var row = h.order.gameObject.AddComponent<HorizontalLayoutGroup>(); row.spacing = 5; row.childAlignment = TextAnchor.UpperLeft; row.childControlHeight = row.childControlWidth = row.childForceExpandHeight = row.childForceExpandWidth = false;
            var plate = UI.Skin("panel_dark", h.Top, Palette.Alpha(Color.white, 0.8f)); plate.raycastTarget = false; plate.rectTransform.At(0.5f, 1, 0, -8, 400, 74);
            UI.Label(title, h.Top, 25, Palette.Bone, TextAnchor.MiddleCenter, true).Outlined(1.5f).rectTransform.At(0.5f, 1, 0, -14, 520, 36);
            h.wave = UI.Label("", h.Top, 20, Palette.Bone).Outlined(1); h.wave.rectTransform.At(0.5f, 1, 0, -48, 500, 28);
            var gear = UI.Button(null, h.Top, pause, 20, null, "button_small"); gear.GetComponent<RectTransform>().At(1, 1, -24, -20, 72, 64); UI.Icon("Icons/settings", gear.transform, 40).rectTransform.At(0.5f, 0.5f, 0, 3, 40, 40);
            var fast = UI.Button(speedNow, h.Top, null, 24, null, "button_small"); fast.GetComponent<RectTransform>().At(1, 1, -104, -20, 92, 64); h.speed = fast.GetComponentInChildren<Text>(); fast.onClick.AddListener(() => h.speed.text = speedToggle());
            var self = UI.Button(T("Auto|Oto"), h.Top, autoToggle, 22, null, "button_small"); self.GetComponent<RectTransform>().At(1, 1, -204, -20, 176, 64); h.auto = self.GetComponentInChildren<Text>(); h.autoFace = self.GetComponent<Image>();
            self.gameObject.AddComponent<TipArea>().On = on => h.Tooltip(on ? T("Auto battle (T)|Otomatik savaş (T)") : null, T("The team picks its own skills and targets. You watch, and can take over at any time.|Takım yeteneklerini ve hedeflerini kendi seçer. Sen izlersin; istediğin an geri alabilirsin."));

            h.tipBack = UI.Skin("panel_dark", r, Palette.Alpha(Color.white, 0.8f)); h.tipBack.raycastTarget = false; h.tipBack.enabled = false;
            h.tip = UI.Label("", r, 25, Palette.Bone, TextAnchor.MiddleCenter, true).Outlined(); h.tip.rectTransform.At(0.5f, 0, 0, 30, 760, 40);
            var box = UI.Skin("panel", r); box.raycastTarget = false; h.tooltip = box.rectTransform; h.tooltip.At(1, 0, -20, 226, 820, 170);
            h.tipTitle = UI.Label("", h.tooltip, 26, Palette.Accent, TextAnchor.UpperLeft, true); h.tipTitle.rectTransform.Fill(28, 0, 28, 16); h.tipText = UI.Label("", h.tooltip, 22, Palette.Bone, TextAnchor.UpperLeft); h.tipText.rectTransform.Fill(28, 10, 28, 54);
            h.tooltip.gameObject.SetActive(false);
            return h;
        }

        public void Speed(string text) => speed.text = text;
        public void Wave(int now, int all) => wave.text = all > 1 ? T("Wave |Dalga ") + now + " / " + all : "";
        public void Auto(bool on)
        {
            if (autoShown == on) return;
            autoShown = on; auto.text = on ? T("Auto: On|Oto: Açık") : T("Auto: Off|Oto: Kapalı"); auto.color = on ? Palette.Ink : Palette.Bone; autoFace.color = on ? Palette.Accent : Palette.PanelLight;
        }

        void About(int i)
        {
            if (i < 0 || acting == null || i >= acting.Skills.Count) { Tooltip(null, null); return; }
            var s = acting.Skills[i]; Tooltip(s.Skill.Name, s.Skill.Text(acting.Element) + (s.Skill.Cooldown > 0 ? T(" Cooldown: | Bekleme ") + s.Skill.Cooldown + T(" turns.| tur.") : "") + (s.Usable ? "" : " " + s.Reason));
        }

        public void Tooltip(string title, string text)
        {
            tooltip.gameObject.SetActive(title != null);
            if (title == null) return;
            tipTitle.text = title; tipText.text = Lang.One(text); tooltip.sizeDelta = new Vector2(820, 80 + tipText.preferredHeight);
        }

        public void Tip(string text)
        {
            tip.text = text; tipBack.enabled = !string.IsNullOrEmpty(text); tipBack.rectTransform.At(0.5f, 0, 0, 24, tip.preferredWidth + 60, 52);
        }

        static string Picture(SkillDef s)
        {
            if (s.Strikes) return "Icons/form_" + (s.Aim != Aim.Enemy ? "burst" : s.Hits > 1 ? "barrage" : s.Index == 0 ? "slash" : "ultimate");
            foreach (var e in s.Effects) if (e.Kind == Do.Heal || e.Kind == Do.Revive || e.Kind == Do.Cleanse) return "Icons/role_support";
            foreach (var e in s.Effects) if (e.Kind == Do.Shield) return "Icons/form_guard";
            foreach (var e in s.Effects) if (e.Kind == Do.Status) return "Icons/st_" + e.Status.ToString().ToLowerInvariant();
            return "Icons/st_haste";
        }

        // Shows whose turn it is with its powers; null hides them.
        public void Turn(UnitSnapshot u, int picked, bool open = true)
        {
            bar.gameObject.SetActive(u != null); if (u == null) Tooltip(null, null);
            if (u != null && (acting == null || acting.Id != u.Id || who.childCount == 0))
            {
                who.Clear(); Cards.Tile(who, u.Def, u.Element, 146, Palette.Accent, null, null, true, u.Skin).GetComponent<RectTransform>().At(0, 0, 0, 0, 146, 146);
                UI.Label(u.Name, who, 30, Palette.Bone, TextAnchor.MiddleLeft, true).Outlined(2).rectTransform.At(0, 0, 164, 88, 420, 42);
                UI.Label(u.Def.Title, who, 21, Palette.Bone, TextAnchor.MiddleLeft).Outlined(1.5f).rectTransform.At(0, 0, 164, 58, 420, 30);
                if (u.Def.Passive != null) UI.Label(T("Passive: |Pasif: ") + u.Def.Passive.Name, who, 20, Color.Lerp(Palette.Rarity(3), Color.white, 0.45f), TextAnchor.MiddleLeft).Outlined(1.5f).rectTransform.At(0, 0, 164, 28, 420, 30);
            }
            acting = u; if (u == null) return;
            for (int i = 0; i < 3; i++)
            {
                var s = slots[i]; bool have = i < u.Skills.Count; s.Root.gameObject.SetActive(have); if (!have) continue;
                var k = u.Skills[i]; var c = Palette.Of(u.Element);
                s.Icon.sprite = UI.Sprite(Picture(k.Skill)); s.Icon.color = Color.Lerp(c, Color.white, 0.55f); s.Name.text = k.Skill.Name; s.Wait.text = k.Cooldown > 0 ? k.Cooldown.ToString() : "";
                s.Face.color = i == picked ? Palette.Accent : Color.Lerp(c, Color.white, 0.2f); s.Glow.color = Palette.Alpha(i == picked ? Palette.Accent : c, i == picked ? 0.75f : 0.25f); s.Group.alpha = !open ? 0.6f : k.Usable ? 1 : 0.5f; s.Root.localScale = Vector3.one * (i == picked ? 1.08f : 1);
            }
        }

        public void Order(IReadOnlyList<UnitSnapshot> next)
        {
            string key = string.Join(",", next.Select(u => u.Id));
            if (key == shownOrder) return;
            shownOrder = key; order.Clear();
            for (int i = 0; i < next.Count; i++) { var t = Cards.Tile(order, next[i].Def, next[i].Element, i == 0 ? 76 : 60, next[i].Ally ? Palette.Good : Palette.Bad, null, null, true, next[i].Skin); t.interactable = false; foreach (var g in t.GetComponentsInChildren<Graphic>()) g.raycastTarget = false; }
        }

        public static void Statuses(RectTransform row, IReadOnlyList<StatusSnapshot> list, ref string shown, float size)
        {
            string key = ""; foreach (var s in list) key += (int)s.Id + ":" + s.Stacks + ":" + s.Duration + " ";
            if (key == shown) return;
            shown = key; row.Clear();
            foreach (var s in list)
            {
                var d = Core.Statuses.Get(s.Id); var back = UI.Skin("slot", row, d.Buff ? Palette.Good : Palette.Bad); back.raycastTarget = false; back.rectTransform.sizeDelta = new Vector2(size, size);
                UI.Icon("Icons/st_" + s.Id.ToString().ToLowerInvariant(), back.transform, size - 7, Color.Lerp(Palette.Of(d.Tint), Color.white, 0.25f));
                UI.Label((s.Stacks > 1 ? s.Stacks : s.Duration).ToString(), back.transform, 20, s.Stacks > 1 ? Palette.Accent : Palette.Bone, TextAnchor.LowerRight, true).Outlined(1.5f).rectTransform.Fill(-10, -9, -3, 0);
            }
        }

        // A status sign that rises from its new carrier.
        public void Sign(Vector2 world, StatusId id)
        {
            var i = UI.Icon("Icons/st_" + id.ToString().ToLowerInvariant(), World, 46, Color.Lerp(Palette.Of(Core.Statuses.Get(id).Tint), Color.white, 0.35f)); i.raycastTarget = false; var c = i.color;
            var from = world * 100 + new Vector2(UnityEngine.Random.Range(-46, 46), 30);
            Tween.Run(this, 0.8f, u => { if (i == null) return; i.rectTransform.anchoredPosition = from + Vector2.up * 46 * Ease.OutCubic(u); i.color = Palette.Alpha(c, Mathf.Clamp01((1 - u) * 3)); }, Ease.Linear, false, () => { if (i != null) Destroy(i.gameObject); });
        }

        // The last power of a champion: its picture slides in with the name of the power.
        public void CutIn(FighterDef d, Element e, string skill, bool left, int skin = 0)
        {
            var g = UI.Node("CutIn", transform).gameObject.AddComponent<CanvasGroup>(); g.blocksRaycasts = false; var rt = (RectTransform)g.transform; float side = left ? 0 : 1, way = left ? 1 : -1;
            rt.At(side, 0.5f, 0, 236, 700, 190); var back = UI.Box("Back", rt, Palette.Alpha(Color.Lerp(Palette.Of(e), Palette.Ink, 0.72f), 0.86f)); back.rectTransform.Fill(left ? -500 : 0, 0, left ? 0 : -500, 0);
            var line = UI.Box("Line", rt, Palette.Of(e)); line.rectTransform.Fill(left ? -500 : 0, 0, left ? 0 : -500, 186);
            var bust = Cards.Bust(rt, d, e, 250, 186, null, skin); bust.At(side, 0, way * 30, 2, 250, 186);
            UI.Label(skill, rt, 38, Palette.Bone, TextAnchor.MiddleCenter, true).Outlined(2).rectTransform.At(side, 0.5f, way * 280, 14, 400, 100); UI.Label(d.Name, rt, 22, Color.Lerp(Palette.Of(e), Color.white, 0.4f), TextAnchor.MiddleCenter, true).rectTransform.At(side, 0.5f, way * 280, -52, 400, 34);
            Tween.Run(this, 1.05f, u => { if (g == null) return; g.alpha = Mathf.Clamp01(Mathf.Min(u * 8, (1 - u) * 6)); rt.anchoredPosition = new Vector2(way * (Mathf.Lerp(-420, 0, Ease.OutCubic(Mathf.Clamp01(u * 5))) + u * 24), 236); }, Ease.Linear, false, () => { if (g != null) Destroy(g.gameObject); });
        }

        // Numbers and words that jump out of the fight.
        public void Pop(Vector2 world, string text, int size, Color color, float life = 0.9f, float rise = 50)
        {
            var t = UI.Label(text, World, size, color, TextAnchor.MiddleCenter, true).Outlined(3);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = t.rectTransform; rt.sizeDelta = new Vector2(500, 80);
            var from = world * 100 + new Vector2(UnityEngine.Random.Range(-26, 26), 0);
            float side = Mathf.Min(900, ((RectTransform)transform).rect.width / 2 - 20) - t.preferredWidth / 2;
            from.x = Mathf.Clamp(from.x, -side, side);
            // Words that appear together at one place are stacked instead of printed over each other.
            pops.RemoveAll(o => Time.unscaledTime - o.z > 0.45f);
            for (int i = 0; i < 12 && pops.Exists(o => Mathf.Abs(o.x - from.x) < 150 && Mathf.Abs(o.y - from.y) < (size + o.w) * 0.55f); i++) from.y += 14;
            pops.Add(new Vector4(from.x, from.y, Time.unscaledTime, size));
            Tween.Run(this, life, u =>
            {
                if (t == null) return;
                rt.anchoredPosition = from + Vector2.up * rise * Ease.OutCubic(u);
                rt.localScale = Vector3.one * (u < 0.14f ? Mathf.Lerp(1.45f, 1, u / 0.14f) : 1);
                t.color = Palette.Alpha(color, Mathf.Clamp01((1 - u) * 3.5f));
            }, Ease.Linear, true, () => { if (t != null) Destroy(t.gameObject); });
        }

        public void Banner(string text, string sub, Color color, float life = 1.3f)
        {
            if (banner != null) Destroy(banner);
            var g = UI.Node("Banner", transform).gameObject.AddComponent<CanvasGroup>(); g.blocksRaycasts = false;
            banner = g.gameObject;
            var rt = ((RectTransform)g.transform).At(0.5f, 0.5f, 0, 170, 1920, 170);
            var back = UI.Box("Back", rt, Palette.Alpha(Palette.Ink, 0.72f)); back.rectTransform.Fill(-400, 0, -400, 0);
            UI.Box("Line", rt, color).rectTransform.Top(164, 6, -400);
            var a = UI.Label(text, rt, 60, color, TextAnchor.MiddleCenter, true).Outlined(3); a.rectTransform.Fill(0, string.IsNullOrEmpty(sub) ? 0 : 50, 0, 0);
            if (!string.IsNullOrEmpty(sub)) UI.Label(sub, rt, 28, Palette.Bone).Outlined().rectTransform.Fill(0, 14, 0, 100);
            Tween.Run(this, life, u =>
            {
                if (g == null) return;
                g.alpha = Mathf.Clamp01(Mathf.Min(u * 9, (1 - u) * 6));
                a.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-260, 0, Ease.OutCubic(Mathf.Clamp01(u * 5))) + u * 30, a.rectTransform.anchoredPosition.y);
            }, Ease.Linear, true, () => { if (g != null) Destroy(g.gameObject); });
        }

        public void Flash(Color c, float seconds)
        {
            var i = UI.Box("Flash", transform, c); i.raycastTarget = false; i.rectTransform.Fill(-400, -400, -400, -400); i.transform.SetAsFirstSibling();
            float a = c.a;
            Tween.Run(this, seconds, u => { if (i != null) i.color = Palette.Alpha(c, a * (1 - u)); }, Ease.Linear, true, () => { if (i != null) Destroy(i.gameObject); });
        }
    }

    public class TipArea : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<bool> On;
        public void OnPointerEnter(PointerEventData e) => On(true);
        public void OnPointerExit(PointerEventData e) => On(false);
    }

    // One fighter on screen. Health, shield and statuses follow the events, so they are always right for the moment shown.
    public class UnitView
    {
        public UnitSnapshot Data;
        public Puppet Puppet;
        public Plate Plate;
        public Vector2 Home;
        public float Scale, Depth;
        public int Hp, Shield;
        public Element Element;
        public List<StatusSnapshot> Statuses = new List<StatusSnapshot>();
        public bool Dead, Away;
        public int Id => Data.Id;
        public int Face => Data.Ally ? 1 : -1;
        public Vector2 Hit => Puppet.Anchor("hit");
    }
}

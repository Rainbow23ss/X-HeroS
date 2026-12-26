using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using XHeroS.App;
using XHeroS.Core;
using static XHeroS.Core.Lang;

namespace XHeroS.Meta
{
    // Summoning: seven stones, each with its own way of moving. The chances are written beside the stone, and so is how far away the promised one is.
    public class PortalPage : MetaPage
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Router.Register<PortalPage>("portal");
        protected override string Id => "portal";
        protected override void Backdrop() => Showcase.Show("bg_10", Element.Shadow);
        static StoneId picked = StoneId.Ancient;

        // Argument: the stone to start with.
        public override void Open(object arg) { if (arg is StoneId s) picked = s; else if (S.State.Stones[(int)picked] == 0) for (int i = Balance.StoneKinds - 1; i >= 0; i--) if (S.State.Stones[i] > 0) picked = (StoneId)i; base.Open(arg); }

        static Color Tint(StoneId s) => new[] { Palette.Good, Palette.Rarity(2), Palette.Accent, Palette.Of(Element.Fire), Palette.Mana, Palette.Of(Element.Wind), Palette.Rarity(3) }[(int)s];

        // Every stone moves in its own way: the pebble rocks, the crystal floats, the sun turns, the moon swings, the twins breathe, the star twinkles.
        static void Stir(Image gem, StoneId s, float k, float phase = 0)
        {
            switch (s)
            {
                case StoneId.Green: gem.Sway(2 * k, 7, phase: phase); break;
                case StoneId.Ancient: gem.Sway(9 * k, 2, speed: 0.9f, phase: phase); break;
                case StoneId.Sacred: gem.Sway(3 * k, 0, 0, 0.035f, phase: phase); break;
                case StoneId.Sun: gem.Sway(0, 0, 14, 0.03f, phase: phase); break;
                case StoneId.Moon: gem.Sway(5 * k, 9, speed: 0.8f, phase: phase); break;
                case StoneId.Twin: gem.Sway(3 * k, 4, 0, 0.05f, 1.3f, phase); break;
                default: gem.Sway(6 * k, 6, 0, 0.07f, 1.2f, phase); break;
            }
        }

        protected override void Draw()
        {
            var s = picked; int have = G.Stones[(int)s]; var tint = Tint(s); var pale = Color.Lerp(tint, Color.white, 0.45f);
            // The chosen stone
            var p = Panel(Body, 0, 0, 640, 634);
            var niche = UI.Icon("Ui/niche", p, 240, Color.Lerp(tint, Color.white, 0.12f)); niche.preserveAspect = false; niche.rectTransform.At(0.5f, 1, 0, -20, 590, 420);
            var live = UI.Alive(p); var wheel = UI.Icon("Vfx/magic_02", live, 330, Palette.Alpha(pale, 0.34f)); wheel.rectTransform.anchoredPosition = new Vector2(0, 82); wheel.Sway(turn: -9);
            var halo = UI.Icon("Vfx/glow", live, 430, Palette.Alpha(pale, 0.55f)); halo.rectTransform.anchoredPosition = new Vector2(0, 82); halo.Sway(swell: 0.09f, speed: 0.7f);
            for (int i = 0; i < 5; i++) { float a = i * 72 + 18; var g = UI.Icon("Vfx/magic_05", live, 26 + i % 2 * 12, Palette.Alpha(pale, 0.9f)); g.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad) * 176, 82 + Mathf.Sin(a * Mathf.Deg2Rad) * 138); g.Sway(10, 0, 0, 0.45f, 0.9f + i * 0.13f, i * 1.7f); }
            var gem = UI.Icon("Icons/" + Cards.Icon(s), live, 210); gem.rectTransform.anchoredPosition = new Vector2(0, 82); Stir(gem, s, 1.4f);
            Text(p, Names.Of(s), 42, 0, 446, 640, 58, Palette.Bone, TextAnchor.MiddleCenter, true); Text(p, XHeroS.Core.Portal.About(s), 22, 40, 504, 560, 66, Palette.Steel, TextAnchor.MiddleCenter);
            Text(p, T("You have |Sende ") + have, 30, 0, 572, 640, 44, have > 0 ? pale : Palette.Steel, TextAnchor.MiddleCenter, true);

            // Chances, promises and the way in
            var q = Panel(Body, 656, 0, 1208, 634); Text(q, T("Chances|Olasılıklar"), 32, 36, 18, 500, 48, Palette.Bone, TextAnchor.MiddleLeft, true);
            Btn(q, T("Champion index (|Şampiyon dizini (") + IndexPage.Met(G) + " / " + Fighters.Champions.Count + ")", () => Router.Go("index"), 792, 18, 380, 60, null, 22);
            var odds = XHeroS.Core.Portal.Odds(G, s); float y = 92, top = (float)odds.Max();
            for (int r = 4; r >= 0; r--)
            {
                if (odds[r] <= 0) continue; var c = Color.Lerp(Palette.Rarity(r), Color.white, 0.15f); Text(q, Names.Of((Rarity)r), 25, 36, y, 180, 40, c, TextAnchor.MiddleLeft, true);
                var bar = UI.Bar(q, Palette.Rarity(r), false); bar.GetComponent<RectTransform>().At(0, 1, 216, -y - 4, 760, 32); bar.Set((float)odds[r], top, null, true); Text(q, Names.Sign(Names.Fmt(odds[r])), 26, 996, y, 176, 40, Palette.Bone, TextAnchor.MiddleRight, true); y += 48;
            }
            var calls = XHeroS.Core.Portal.Calls(s); y = 340; Text(q, calls != null ? T("Elements it calls|Çağırdığı elementler") : T("Calls every element|Her elementi çağırır"), 23, 36, y, 330, 52, Palette.Steel);
            var l = calls ?? Enumerable.Range(0, Elements.Count).Select(i => (Element)i).ToList(); for (int i = 0; i < l.Count; i++) ElBtn(q, l[i], 372 + i * 64, y - 2, 56);
            Text(q, XHeroS.Core.Portal.Promise(s), 23, 36, 398, 1136, 38, Palette.Bone, TextAnchor.MiddleLeft, true);
            int epic = XHeroS.Core.Portal.LeftToEpic(G, s), legend = XHeroS.Core.Portal.LeftToLegend(G, s);
            if (legend > 0) Text(q, (epic > 1 ? T("Epic within |Destansı için en çok ") + epic + ", " : "") + T("Legendary within |Efsanevi için en çok ") + legend + T(" summons| çağrı kaldı"), 22, 36, 434, 1136, 36, Palette.Accent);
            int many = Mathf.Clamp(have, 2, 10);
            Btn(q, T("Summon 1|1 çağır"), () => Call(s, 1), 36, 484, 440, 124, have >= 1 ? Palette.Accent : (Color?)null, 36, have >= 1);
            Btn(q, T("Summon |") + many + T("| çağır"), () => Call(s, many), 492, 484, 680, 124, have >= 2 ? Palette.Hero : (Color?)null, 38, have >= 2);

            // All stones
            var shelf = UI.Node("Shelf", Body); shelf.At(0, 1, 0, -648, 1864, 212);
            for (int i = 0; i < Balance.StoneKinds; i++)
            {
                var k = (StoneId)i; int n = G.Stones[i]; float x = i * 267; var b = Btn(shelf, null, () => { picked = k; Refresh(); }, x, 0, 260, 206, Color.Lerp(Palette.Panel, Tint(k), 0.22f)); if (k == s) Picked(b);
                b.Hint(Names.Of(k), XHeroS.Core.Portal.About(k)); Text(b.transform, Names.Of(k), 23, 4, 146, 252, 40, k == s ? Palette.Accent : Palette.Bone, TextAnchor.MiddleCenter, true);
                if (n > 0) Badge(b.transform, n);
            }
            var row = UI.Alive(shelf); // above the plates, redrawn alone
            for (int i = 0; i < Balance.StoneKinds; i++) { var k = (StoneId)i; bool any = G.Stones[i] > 0; var g = UI.Icon("Icons/" + Cards.Icon(k), row, 116, any ? Color.white : new Color(0.42f, 0.4f, 0.5f, 0.75f)); g.rectTransform.At(0, 1, i * 267 + 72, -26, 116, 116); g.rectTransform.pivot = new Vector2(0.5f, 0.5f); g.rectTransform.anchoredPosition = new Vector2(i * 267 + 130, -84); if (any) Stir(g, k, 0.7f, i); }
        }

        void Call(StoneId s, int n)
        {
            var r = S.Summon(s, n); if (!Do(r, "ult_charge")) return;
            StartCoroutine(Reveal(r, s));
        }

        // The stone rises over a glass wheel, trembles, bursts in the colour of the best champion inside, and the cards turn over one by one.
        // A click hurries it. Everything is a handful of plain pictures, made once.
        IEnumerator Reveal(SummonResult r, StoneId s)
        {
            int n = r.Champions.Count, best = r.Champions.Max(c => (int)c.Def.Rarity); bool hurry = false; var shine = Color.Lerp(Palette.Rarity(best), Color.white, 0.2f); var tint = Tint(s);
            var night = UI.Box("Summon", Router.Modals, Palette.Alpha(Palette.Ink, 0)); night.rectTransform.Fill(); var root = night.rectTransform;
            var tap = night.gameObject.AddComponent<Button>(); tap.transition = Selectable.Transition.None; tap.onClick.AddListener(() => hurry = true);
            var stage = UI.Alive(root); Image Part(string icon, float size, Color c, float y = 0) { var i = UI.Icon(icon, stage, size, c); i.rectTransform.anchoredPosition = new Vector2(0, y); return i; }
            var beam = Part("Vfx/trace_07", 10, Palette.Alpha(shine, 0)); beam.preserveAspect = false; beam.rectTransform.sizeDelta = new Vector2(1500, 1300);
            var wheel = Part("Vfx/light_02", 720, Palette.Alpha(tint, 0)); var ring = Part("Vfx/magic_02", 470, Palette.Alpha(tint, 0)); var glow = Part("Vfx/glow", 640, Palette.Alpha(tint, 0)); var gem = Part("Icons/" + Cards.Icon(s), 250, Palette.Alpha(Color.white, 0));
            var bits = new Image[16]; for (int i = 0; i < bits.Length; i++) bits[i] = Part(i % 3 == 0 ? "Vfx/magic_05" : "Vfx/shard", 30 + i % 4 * 14, Palette.Alpha(tint, 0));
            float spin = 0; void Turn() { spin += Time.unscaledDeltaTime * 60; wheel.transform.localRotation = Quaternion.Euler(0, 0, -spin * 0.35f); ring.transform.localRotation = Quaternion.Euler(0, 0, spin); }

            // Rise and tremble, small glints falling into the stone
            for (float t = 0; t < 1.25f && !hurry; t += Time.unscaledDeltaTime)
            {
                if (root == null) yield break; float k = t / 1.25f, up = Ease.OutCubic(Mathf.Clamp01(k * 2.4f)), charge = Mathf.Clamp01((k - 0.35f) / 0.65f); Turn();
                night.color = Palette.Alpha(Palette.Ink, 0.93f * up); wheel.color = Palette.Alpha(tint, 0.20f * up); ring.color = Palette.Alpha(Color.Lerp(tint, shine, charge), 0.75f * up); ring.transform.localScale = Vector3.one * (1.25f - 0.25f * up - 0.18f * charge);
                gem.color = Palette.Alpha(Color.white, up); gem.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t * 71) * 7 * charge, -260 + 260 * Ease.OutBack(Mathf.Clamp01(k * 2.4f)) + Mathf.Sin(t * 57) * 5 * charge); gem.transform.localScale = Vector3.one * (0.7f + 0.3f * up + 0.16f * charge); gem.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 43) * 5 * charge);
                glow.color = Palette.Alpha(Color.Lerp(tint, shine, charge), 0.25f * up + 0.65f * charge); glow.transform.localScale = Vector3.one * (0.6f + 0.7f * charge);
                for (int i = 0; i < bits.Length; i++) { float v = Mathf.Repeat(t * 1.5f + i * 0.31f, 1), a = i * 2.399f; bits[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 430 * (1 - v * v); bits[i].transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90); bits[i].color = Palette.Alpha(Color.Lerp(tint, Color.white, v), up * Mathf.Sin(v * Mathf.PI) * 0.9f); }
                yield return null;
            }
            if (root == null) yield break;
            // Burst
            Sound.Play(best >= 4 ? "ult_release" : best == 3 ? "level_up" : "unlock"); night.color = Palette.Alpha(Palette.Ink, 0.93f); gem.enabled = false; var flash = Part("Vfx/scorch_02", 900, Color.white); float length = hurry ? 0.2f : best >= 4 ? 0.75f : 0.45f;
            for (float t = 0; t < length; t += Time.unscaledDeltaTime)
            {
                if (root == null) yield break; float k = t / length, o = Ease.OutCubic(k); Turn();
                flash.color = Palette.Alpha(Color.Lerp(Color.white, shine, k), 1 - k); flash.transform.localScale = Vector3.one * (0.3f + 1.3f * o); glow.color = Palette.Alpha(shine, 0.9f - 0.45f * k); glow.transform.localScale = Vector3.one * (1.3f + 1.4f * o);
                ring.color = Palette.Alpha(shine, 0.8f * (1 - k)); ring.transform.localScale = Vector3.one * (0.9f + 1.5f * o); wheel.color = Palette.Alpha(Color.Lerp(tint, shine, k), 0.22f); if (best >= 4) { beam.color = Palette.Alpha(shine, 0.55f * Mathf.Sin(k * Mathf.PI)); beam.transform.localScale = new Vector3(0.3f + o, 1, 1); }
                for (int i = 0; i < bits.Length; i++) { float a = i * 2.399f; bits[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (90 + (430 + i % 4 * 90) * o) + Vector2.down * 160 * k * k; bits[i].transform.localRotation = Quaternion.Euler(0, 0, a * 57 + 340 * k); bits[i].color = Palette.Alpha(shine, 1 - k); }
                yield return null;
            }
            foreach (var x in bits.Concat(new[] { flash, ring, beam })) Destroy(x.gameObject); glow.color = Palette.Alpha(shine, 0.25f); glow.transform.localScale = Vector3.one * 3; wheel.color = Palette.Alpha(shine, 0.13f); wheel.transform.localScale = Vector3.one * 1.5f; wheel.Sway(turn: -5); hurry = false;

            // Cards: they lie face down first, then turn over from left to right
            int cols = Mathf.Min(5, n); float w = n == 1 ? 360 : n <= 5 ? 270 : 214, step = w + 38; var front = new RectTransform[n]; var back = new RectTransform[n]; var light = new Image[n];
            for (int i = 0; i < n; i++)
            {
                var c = r.Champions[i]; int row = i / cols, inRow = Mathf.Min(cols, n - row * cols); var at = new Vector2((i % cols - (inRow - 1) / 2f) * step, n <= 5 ? 50 : 210 - row * (w * Cards.Tall + 40)); int rare = (int)c.Def.Rarity;
                light[i] = UI.Icon("Vfx/glow", root, w * 2.1f, Palette.Alpha(Palette.Rarity(rare), 0)); light[i].rectTransform.anchoredPosition = at;
                var b = UI.Skin("card_back", root, Color.Lerp(tint, Palette.Ink, 0.55f)); b.type = Image.Type.Simple; b.raycastTarget = false; back[i] = b.rectTransform; back[i].sizeDelta = new Vector2(w, w * Cards.Tall); back[i].anchoredPosition = at;
                var rim = UI.Skin("card_rim", b.transform, Color.Lerp(tint, Color.white, 0.2f)); rim.type = Image.Type.Simple; rim.raycastTarget = false; rim.rectTransform.Fill(); UI.Icon("Icons/" + Cards.Icon(s), b.transform, w * 0.5f);
                front[i] = (RectTransform)Cards.Card(root, c, w, null, true).transform; front[i].anchorMin = front[i].anchorMax = front[i].pivot = new Vector2(0.5f, 0.5f); front[i].anchoredPosition = at; front[i].gameObject.SetActive(false);
                if (r.Fresh[i]) { var tag = UI.Skin("seal", front[i], Palette.Good); tag.raycastTarget = false; tag.rectTransform.At(1, 1, 12, 14, 84, 42); UI.Label(T("New|Yeni"), tag.transform, 20, Palette.Ink, TextAnchor.MiddleCenter, true).rectTransform.Fill(0, 5, 0, 0); }
            }
            for (int i = 0; i < n; i++)
            {
                int rare = (int)r.Champions[i].Def.Rarity; float time = hurry ? 0.05f : rare >= 4 ? 0.75f : rare == 3 ? 0.45f : 0.2f; if (rare >= 3 && !hurry) Sound.Play("ult_charge", 0.6f);
                for (float t = 0; t < time; t += Time.unscaledDeltaTime)
                {
                    if (root == null) yield break; float k = t / time, face = Mathf.Cos(k * Mathf.PI); bool open = face < 0; back[i].gameObject.SetActive(!open); front[i].gameObject.SetActive(open); float big = 1 + Mathf.Sin(k * Mathf.PI) * (rare >= 3 ? 0.16f : 0.06f);
                    (open ? front[i] : back[i]).localScale = new Vector3(Mathf.Max(0.02f, Mathf.Abs(face)) * big, big, 1); light[i].color = Palette.Alpha(Palette.Rarity(rare), k * (rare >= 3 ? 0.8f : 0.3f)); if (hurry && time > 0.06f) t += time / 8; yield return null;
                }
                if (root == null) yield break; back[i].gameObject.SetActive(false); front[i].gameObject.SetActive(true); front[i].localScale = Vector3.one; light[i].color = Palette.Alpha(Palette.Rarity(rare), rare >= 3 ? 0.8f : 0.3f); Sound.Play(rare >= 4 ? "ult_release" : rare == 3 ? "level_up" : "star", hurry ? 0.4f : 1);
            }
            var title = UI.Skin("ribbon", root); title.raycastTarget = false; string words = n == 1 ? T("Answered your call|Çağrına yanıt verdi") : n + T(" champions answered| şampiyon yanıt verdi"); title.rectTransform.At(0.5f, 1, 0, -26, words.Length * 23 + 210, 84); UI.Label(words, title.transform, 36, Palette.Bone, TextAnchor.MiddleCenter, true).rectTransform.Fill(40, 17, 40, 4);
            int again = Mathf.Min(n, G.Stones[(int)s]); tap.onClick.RemoveAllListeners();
            if (again > 0) UI.Button(T("Summon |Yine ") + again + T(" more| çağır"), root, () => { UI.CloseModal(); Call(s, again); }, 28, Palette.Hero).GetComponent<RectTransform>().At(0.5f, 0, -170, 34, 320, 82);
            UI.Button(T("OK|Tamam"), root, UI.CloseModal, 28, Palette.Accent).GetComponent<RectTransform>().At(0.5f, 0, again > 0 ? 170 : 0, 34, 320, 82);
        }
    }
}

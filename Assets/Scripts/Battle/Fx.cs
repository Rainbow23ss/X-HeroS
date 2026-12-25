using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using XHeroS.App;
using XHeroS.Core;

namespace XHeroS.Battle
{
    // Pooled effects. Sizes are world units (1 = 100 px). Everything runs on game time, so hit-stop and pause hold it.
    public class Fx : MonoBehaviour
    {
        public class Bit
        {
            internal SpriteRenderer r;
            internal float age;
            public Vector2 Pos, Vel;
            public float Life, From, To, Gravity, Drag, Spin, Angle, Wide = 1, Delay, FadeIn = 0.08f, Fade = 1.4f;
            public Color Color;
            public bool Aim; // points along its speed
            internal bool floor; // lies on the ground
            internal float z; public float floorZ;
            internal float tall = 1;
            public Bit V(float x, float y) { Vel = new Vector2(x, y); return this; }
            public Bit G(float g, float drag = 0) { Gravity = g; Drag = drag; return this; }
            public Bit Turn(float angle, float spin = 0) { Angle = angle; Spin = spin; return this; }
            public Bit W(float wide) { Wide = wide; return this; }
            public Bit After(float s) { Delay = s; r.enabled = false; return this; }
        }

        public const int Front = 6000, Back = 950;
        readonly List<Bit> live = new List<Bit>();
        readonly Stack<Bit> spare = new Stack<Bit>();
        Material glow, plain;

        void Awake()
        {
            glow = new Material(Resources.Load<Shader>("Shaders/Glow"));
            plain = new Material(Resources.Load<Shader>("Shaders/Unit"));
            glow.SetFloat("_Boost", 0.95f);
        }
        void OnDestroy() { Destroy(glow); Destroy(plain); }

        public Bit Add(string sprite, Vector2 pos, Color c, float life, float from, float to, bool additive = true, int order = Front)
        {
            Bit b;
            if (spare.Count > 0) b = spare.Pop();
            else
            {
                b = new Bit { r = new GameObject("bit").AddComponent<SpriteRenderer>() };
                b.r.transform.SetParent(transform, false);
            }
            var r = b.r;
            r.sprite = sprite == null ? null : UI.Sprite("Vfx/" + sprite);
            r.sharedMaterial = additive ? glow : plain;
            r.sortingOrder = order; b.floor = order == Back; b.z = order < 5000 ? 0.9f : 0;
            r.enabled = true;
            b.age = 0; b.Pos = pos; b.Vel = Vector2.zero; b.Life = life; b.From = from; b.To = to; b.Color = c;
            b.Gravity = b.Drag = b.Spin = b.Angle = b.Delay = 0; b.Wide = 1; b.tall = 1; b.floorZ = 0; b.FadeIn = 0.08f; b.Fade = 1.4f; b.Aim = false;
            live.Add(b);
            Draw(b);
            return b;
        }

        // Shown for exactly one frame; call it again every frame. While the game is paused the last one simply stays.
        public void Still(string sprite, Vector2 pos, Color c, float size, float wide = 1, int order = Front, bool additive = true)
        {
            if (Time.deltaTime <= 0) return;
            var b = Add(sprite, pos, c, 0.00001f, size, size, additive, order);
            b.Wide = wide;
            Draw(b);
            b.r.color = c;
        }

        // The mark under a chosen enemy, for one frame.
        public void Ring(Vector3 feet, Color c, float size)
        {
            if (Time.deltaTime <= 0) return;
            // Once darker and solid, once shining: so it can be seen on snow as well as on black rock.
            foreach (var (n, k, shine) in new[] { ("circle_02", 0.95f, false), ("circle_02", 0.7f, true), ("magic_03", 0.6f, false) }) { var b = Add(n, feet, c, 0.00001f, size, size, shine, Back); b.floorZ = feet.z; b.Angle = Time.time * 40; Draw(b); b.r.color = Palette.Alpha(shine ? c : Color.Lerp(c, Palette.Ink, 0.25f), k * c.a); }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                if (b.Delay > 0) { b.Delay -= dt; if (b.Delay > 0) continue; b.r.enabled = true; }
                b.age += dt;
                if (b.age >= b.Life) { b.r.enabled = false; spare.Push(b); live[i] = live[live.Count - 1]; live.RemoveAt(live.Count - 1); continue; }
                b.Vel.y -= b.Gravity * dt;
                b.Vel *= Mathf.Exp(-b.Drag * dt);
                b.Pos += b.Vel * dt;
                b.Angle += b.Spin * dt;
                Draw(b);
            }
        }

        void Draw(Bit b)
        {
            float u = b.age / b.Life;
            float size = Mathf.Lerp(b.From, b.To, Ease.OutCubic(u));
            float s = size / Mathf.Max(0.01f, b.r.sprite != null ? b.r.sprite.bounds.size.y : 1);
            var t = b.r.transform;
            t.position = b.floor ? new Vector3(b.Pos.x, Stage.Ground + 0.03f, b.floorZ) : new Vector3(b.Pos.x, b.Pos.y, b.z);
            t.localScale = new Vector3(s * b.Wide, s * b.tall, 1);
            t.rotation = b.floor ? Quaternion.Euler(90, b.Angle, 0) : Quaternion.Euler(0, 0, b.Aim ? Mathf.Atan2(b.Vel.y, b.Vel.x) * Mathf.Rad2Deg - 90 : b.Angle);
            var c = b.Color;
            c.a *= Mathf.Clamp01(u / b.FadeIn) * Mathf.Clamp01((1 - u) * b.Fade);
            b.r.color = c;
        }

        static float R(float a, float b) => Random.Range(a, b);
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        public void Sparks(Vector2 p, Color c, int n, float speed, float size = 0.5f, float spread = 360, float angle = 0)
        {
            for (int i = 0; i < n; i++)
            {
                var b = Add("trace_06", p, c, R(0.18f, 0.42f), size * R(0.7f, 1.4f), size * 0.3f);
                b.Vel = Dir(angle + R(-spread / 2, spread / 2)) * speed * R(0.4f, 1.2f); b.Drag = 3; b.Aim = true;
            }
        }

        // ---- elements: layers of inked shapes (tools/ink/vfx.py), a flash of real light, and stone or ice that breaks out of the floor
        struct Tone { public Color Core, Main, Deep; }
        static Tone Of(Element e)
        {
            var c = Palette.Of(e);
            return new Tone { Core = Color.Lerp(c, Color.white, 0.5f), Main = c, Deep = Color.Lerp(c, e == Element.Fire ? new Color(0.95f, 0.22f, 0.02f) : e == Element.Light ? new Color(1, 0.55f, 0.1f) : new Color(0.1f, 0, 0.45f), 0.55f) };
        }
        static string Any(string name, int from, int to) => name + "_0" + Random.Range(from, to + 1);
        static readonly Color Smoke = new Color(0.11f, 0.10f, 0.12f);

        // Two lamps that the figures' shader knows: a blow shines on everybody near it.
        class Lamp { public Vector2 At; public Color C; public float Left, Long, Power, Range; }
        readonly Lamp[] lamps = { new Lamp(), new Lamp() };
        public void Glow(Vector2 p, Color c, float power, float range, float seconds)
        {
            var l = lamps[0].Left <= lamps[1].Left ? lamps[0] : lamps[1]; l.At = p; l.C = c; l.Range = range; l.Left = l.Long = seconds; l.Power = power * 0.3f;
            Add("circle_05", new Vector2(p.x, Stage.Ground), Palette.Alpha(c, Mathf.Min(0.45f, power * 0.05f)), seconds, range * 1.1f, range * 1.3f, true, Back).FadeIn = 0.001f; // its shine on the painted floor
        }

        // Drawn pieces that shoot up from the floor, stand for a moment and sink again.
        class Spike { public Transform T; public Vector2 Size; public float Age, Life, Delay; }
        readonly List<Spike> spikes = new List<Spike>();
        void Grow(bool ice, Color c, float x, float z, float height, float lean, float delay, float life)
        {
            var t = new GameObject("spike").transform; t.SetParent(transform, false); var r = new GameObject("sheet").AddComponent<SpriteRenderer>(); r.transform.SetParent(t, false);
            r.sprite = UI.Sprite("Vfx/" + (ice ? "spike_ice_" : "spike_rock_") + Random.Range(1, 4)); r.sharedMaterial = plain; r.color = Color.Lerp(c, Color.white, 0.25f); r.sortingOrder = 1000 - Mathf.RoundToInt(z * 10); r.flipX = Random.value < 0.5f;
            float h = r.sprite != null ? r.sprite.bounds.size.y : 1; r.transform.localPosition = new Vector3(0, 0.47f); r.transform.localScale = Vector3.one / h;
            t.position = new Vector3(x, Stage.Ground - 0.05f, z); t.rotation = Quaternion.Euler(0, 0, -lean); t.localScale = Vector3.zero;
            spikes.Add(new Spike { T = t, Size = Vector2.one * height * 1.15f, Delay = delay, Life = life });
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < 2; i++) { var l = lamps[i]; l.Left -= dt; float u = l.Left <= 0 ? 0 : l.Left / l.Long; Shader.SetGlobalVector("_XHLamp" + i, new Vector4(l.At.x, l.At.y, 1 / Mathf.Max(1, l.Range), l.Power * u * u)); Shader.SetGlobalColor("_XHLampC" + i, l.C); }
            for (int i = spikes.Count - 1; i >= 0; i--)
            {
                var s = spikes[i];
                if (s.Delay > 0) { s.Delay -= dt; continue; }
                s.Age += dt;
                if (s.Age > s.Life) { Destroy(s.T.gameObject); spikes.RemoveAt(i); continue; }
                float up = Mathf.Clamp01(s.Age / 0.11f), down = Mathf.Clamp01((s.Life - s.Age) / 0.2f), h = up < 1 ? Ease.OutCubic(up) * 1.12f : Mathf.Lerp(1.12f, 1, Mathf.Clamp01((s.Age - 0.11f) / 0.12f));
                s.T.localScale = new Vector3(s.Size.x * Mathf.Lerp(0.6f, 1, down), s.Size.y * h * Mathf.Lerp(0.05f, 1, down), 1);
            }
        }

        // Loading textures in the middle of a blow would stutter.
        public static void Warm(Element e)
        {
            foreach (var n in new[] { "circle_01", "circle_02", "circle_05", "fire_01", "fire_02", "flame_01", "flame_02", "flame_03", "flame_04", "flame_05", "flame_06", "magic_05", "muzzle_02", "muzzle_04", "scorch_01", "scorch_02", "scorch_03", "slash_02", "slash_04", "smoke_04", "smoke_05", "smoke_07", "smoke_08", "smoke_10", "spark_01", "spark_02", "spark_03", "spark_04", "spark_05", "spark_06", "star_05", "star_06", "star_07", "star_08", "star_09", "trace_01", "trace_06", "twirl_01", "twirl_02", "twirl_03" }) UI.Sprite("Vfx/" + n);
            for (int i = 1; i < 4; i++) { if (e == Element.Ice) UI.Sprite("Vfx/spike_ice_" + i); if (e == Element.Earth) UI.Sprite("Vfx/spike_rock_" + i); }
        }

        // Small bright pieces thrown out of a point.
        void Bits(Vector2 p, Color c, int n, float speed, float size, float life, float gravity = 0, float up = 0, string sprite = "trace_06", bool aim = true)
        {
            for (int i = 0; i < n; i++)
            {
                var b = Add(sprite, p + Random.insideUnitCircle * 0.15f, c, life * R(0.6f, 1.3f), size * R(0.7f, 1.4f), size * 0.15f);
                b.Vel = Dir(R(0, 360)) * speed * R(0.35f, 1.15f) + Vector2.up * up; b.Gravity = gravity; b.Drag = 2.4f; b.Aim = aim; b.Wide = aim ? 0.8f : 1; b.FadeIn = 0.001f; b.Fade = 1.6f;
            }
        }

        // The blow of an element. A fusion plays both, so all 36 essences look different.
        public void Impact(Element e, Vector2 p, float s)
        {
            var t = Of(e);
            Glow(p, t.Main, 1.7f * Mathf.Min(1.6f, s), 7 + 3 * s, 0.35f);
            var f = Add("circle_05", p, Palette.Alpha(t.Core, 0.5f), 0.14f, 1.3f * s, 2.4f * s); f.FadeIn = 0.001f;
            switch (e)
            {
                case Element.Fire:
                    for (int i = 0; i < 3; i++) { var k = Add(Any("smoke", 4, 8), p + Random.insideUnitCircle * 0.5f * s, Palette.Alpha(Smoke, 0.5f), R(0.5f, 0.8f), 1.1f * s, 2.5f * s, false, Front - 20); k.V(R(-1, 1), R(1.2f, 2.4f)).Turn(R(0, 360), R(-50, 50)).After(0.05f); }
                    Add("fire_01", p, t.Deep, 0.42f, 1.5f * s, 4.2f * s).Turn(R(0, 360), 60).FadeIn = 0.01f; Add("fire_02", p, t.Main, 0.3f, 1 * s, 3.2f * s).Turn(R(0, 360), -80).FadeIn = 0.01f; Add("scorch_01", p, t.Core, 0.16f, 1.6f * s, 3.2f * s).Turn(R(0, 360)).FadeIn = 0.01f;
                    for (int i = 0; i < 7; i++) { var k = Add(Any("flame", 1, 4), p + Random.insideUnitCircle * 0.55f * s, i % 2 == 0 ? t.Main : t.Deep, R(0.25f, 0.5f), 1.4f * s, 0.5f * s); k.V(R(-1.4f, 1.4f), R(1, 4)).Turn(R(0, 360), R(-120, 120)); k.FadeIn = 0.05f; }
                    Bits(p, t.Core, (int)(14 * s), 9 * s, 0.32f * s, 0.45f, 7, 2, "circle_05", false); break;
                case Element.Ice:
                    Add("star_08", p, t.Core, 0.24f, 1.4f * s, 4 * s).Turn(R(0, 45)).FadeIn = 0.01f; Add("smoke_10", p, Palette.Alpha(t.Main, 0.35f), 0.45f, 1 * s, 3.8f * s).Turn(R(0, 360)).FadeIn = 0.02f;
                    for (int i = 0; i < 11; i++) { float a = R(0, 360); var k = Add("shard", p + Dir(a) * 0.3f * s, Color.Lerp(t.Main, Color.white, R(0.2f, 0.8f)), R(0.35f, 0.65f), R(0.5f, 0.95f) * s, 0.25f * s, false); k.Vel = Dir(a) * R(4, 9) * s; k.Gravity = 12; k.Drag = 1.6f; k.Turn(a - 90, R(-300, 300)); }
                    Bits(p, t.Core, (int)(12 * s), 8 * s, 0.4f * s, 0.4f); break;
                case Element.Lightning:
                    for (int i = 0; i < 4; i++) { var k = Add(Any("spark", 1, 4), p + Random.insideUnitCircle * 0.25f * s, i % 2 == 0 ? t.Core : t.Main, 0.09f, 2.4f * s, 3.8f * s).Turn(R(0, 360)); k.FadeIn = 0.001f; k.Fade = 9; if (i > 0) k.After(i * 0.055f); }
                    Add("scorch_02", p, t.Core, 0.13f, 1.8f * s, 3.6f * s).Turn(R(0, 360)).FadeIn = 0.001f; Bits(p, t.Main, (int)(16 * s), 13 * s, 0.55f * s, 0.3f); break;
                case Element.Wind:
                    for (int i = 0; i < 4; i++) { var k = Add(Any("twirl", 1, 3), p, Palette.Alpha(i % 2 == 0 ? t.Core : t.Main, 0.85f), 0.36f + i * 0.06f, 0.9f * s, (2.6f + i * 0.6f) * s).Turn(R(0, 360), 900 - i * 120); k.Wide = i % 2 == 0 ? 1 : -0.6f; k.FadeIn = 0.05f; }
                    for (int i = 0; i < 3; i++) { var k = Add("slash_04", p + Random.insideUnitCircle * 0.4f * s, t.Core, 0.2f, 1.4f * s, 3 * s).Turn(R(0, 360), 200); k.After(i * 0.05f + 0.01f); }
                    Bits(p, t.Main, (int)(10 * s), 8 * s, 0.5f * s, 0.4f); break;
                case Element.Earth:
                    for (int i = 0; i < 4; i++) Add(Any("smoke", 4, 8), p + Random.insideUnitCircle * 0.4f * s, new Color(0.42f, 0.33f, 0.24f, 0.6f), R(0.5f, 0.8f), 1 * s, 3 * s, false, Front - 20).V(R(-2, 2), R(0, 1.6f)).Turn(R(0, 360), R(-40, 40));
                    for (int i = 0; i < 10; i++) { float a = R(20, 160); var k = Add("rock", p, Color.Lerp(new Color(0.62f, 0.52f, 0.42f), new Color(0.4f, 0.34f, 0.3f), R(0, 1)), R(0.5f, 0.8f), R(0.3f, 0.7f) * s, 0.3f * s, false); k.Vel = Dir(a) * R(4, 9) * s; k.Gravity = 20; k.Turn(R(0, 360), R(-500, 500)); k.FadeIn = 0.001f; k.Fade = 4; }
                    Add("scorch_03", p, t.Main, 0.18f, 1.4f * s, 3.2f * s).Turn(R(0, 360)).FadeIn = 0.001f; break;
                case Element.Water:
                    Add("circle_02", p, t.Main, 0.36f, 0.8f * s, 3.4f * s).FadeIn = 0.01f; Add("smoke_10", p, Palette.Alpha(t.Core, 0.5f), 0.36f, 0.8f * s, 3 * s).Turn(R(0, 360), 60).FadeIn = 0.01f;
                    for (int i = 0; i < 18; i++) { var k = Add(i % 3 == 0 ? "smoke_03" : "drop", p, Color.Lerp(t.Main, Color.white, R(0.1f, 0.6f)), R(0.45f, 0.75f), R(0.25f, 0.6f) * s, 0.15f * s, i % 3 == 0); k.Vel = Dir(R(25, 155)) * R(4, 9.5f) * s; k.Gravity = 19; k.Aim = true; k.FadeIn = 0.001f; k.Fade = 3; } break;
                case Element.Light:
                    Add("star_09", p, t.Core, 0.3f, 1.2f * s, 4.4f * s).Turn(R(0, 60), 60).FadeIn = 0.01f; Add("star_07", p, Color.white, 0.22f, 1.6f * s, 5 * s).FadeIn = 0.01f; Add("circle_02", p, t.Main, 0.4f, 0.6f * s, 4.2f * s).FadeIn = 0.01f;
                    for (int i = 0; i < 10; i++) { var k = Add("star_06", p + Random.insideUnitCircle * s, t.Core, R(0.4f, 0.8f), 0.6f * s, 0.1f); k.V(R(-1.5f, 1.5f), R(0.5f, 3)).After(R(0, 0.15f)); } break;
                default: // Shadow
                    for (int i = 0; i < 5; i++) Add(Any("smoke", 4, 8), p + Random.insideUnitCircle * 0.4f * s, new Color(0.10f, 0.04f, 0.18f, 0.75f), R(0.45f, 0.75f), 0.9f * s, 3 * s, false, Front - 20).V(R(-1.5f, 1.5f), R(-0.3f, 2)).Turn(R(0, 360), R(-90, 90));
                    for (int i = 0; i < 3; i++) Add(Any("twirl", 1, 3), p, i == 0 ? t.Core : t.Main, 0.4f, (3.2f - i * 0.5f) * s, 0.8f * s).Turn(R(0, 360), -700); // pulls inward
                    for (int i = 0; i < 6; i++) Add(Any("flame", 1, 4), p + Random.insideUnitCircle * 0.5f * s, t.Main, R(0.3f, 0.5f), 1.5f * s, 0.4f * s).V(R(-1, 1), R(1, 3)).Turn(R(0, 360), R(-120, 120)); break;
            }
        }

        // Breaks out of the floor under x: flames, crystals, a whirlwind, a geyser, a pillar of light...
        public void Burst(Element e, float x, float size, float delay = 0, int order = Front, float depth = 0)
        {
            var t = Of(e); float h = size, w = size * 0.3f; var foot = Stage.Flat(new Vector3(x, Stage.Ground, depth));
            Bit L(Bit b) { b.FadeIn = Mathf.Min(b.FadeIn, 0.12f); return delay > 0 || b.Delay > 0 ? b.After(delay + b.Delay) : b; }
            StartCoroutine(After(delay, () => Glow(foot + Vector2.up * h * 0.3f, t.Main, 3, 5 + size * 1.6f, 0.6f)));
            L(Add("circle_01", foot + Vector2.up * 0.05f, t.Main, 0.5f, w * 0.6f, w * 3.2f, true, Back)).floorZ = depth; // ring that runs along the floor
            int n = Mathf.RoundToInt(5 + size);
            switch (e)
            {
                case Element.Fire:
                    L(Add("muzzle_02", foot + Vector2.up * h * 0.42f, t.Deep, 0.55f, h * 0.7f, h * 1.05f, true, order)); L(Add("muzzle_04", foot + Vector2.up * h * 0.36f, t.Main, 0.42f, h * 0.55f, h * 0.9f, true, order));
                    for (int i = 0; i < n * 2; i++) { var b = Add(Any("flame", 1, 4), foot + new Vector2(R(-w, w), R(0, h * 0.2f)), i % 3 == 0 ? t.Core : i % 3 == 1 ? t.Main : t.Deep, R(0.35f, 0.65f), h * R(0.22f, 0.36f), h * 0.1f, true, order); b.V(R(-0.6f, 0.6f), h * R(0.6f, 1.5f)).Turn(R(0, 360), R(-140, 140)).Delay = i * 0.015f; L(b); }
                    for (int i = 0; i < 4; i++) { var b = Add(Any("smoke", 4, 8), foot + new Vector2(R(-w, w), h * 0.5f), Palette.Alpha(Smoke, 0.45f), 0.8f, h * 0.25f, h * 0.5f, false, order - 30); b.V(R(-0.4f, 0.4f), h * 0.45f).Turn(R(0, 360), 30).Delay = 0.12f; L(b); } break;
                case Element.Ice:
                    int c = Mathf.RoundToInt(3 + size * 0.7f);
                    for (int i = 0; i < c; i++) { float u = c == 1 ? 0 : i / (c - 1f) * 2 - 1; Grow(true, t.Main, x + u * w * 1.1f, depth + (i % 2 == 0 ? -0.8f : 0.5f), h * (0.78f - Mathf.Abs(u) * 0.38f) * R(0.85f, 1.1f), u * 26 + R(-6, 6), delay + Mathf.Abs(u) * 0.07f, R(0.75f, 0.95f)); }
                    L(Add("smoke_08", foot + Vector2.up * 0.4f, Palette.Alpha(t.Core, 0.4f), 0.7f, w, w * 2.8f, false, order)); for (int i = 0; i < n; i++) { var b = Add("star_06", foot + new Vector2(R(-w, w), R(0, h * 0.7f)), t.Core, R(0.3f, 0.6f), 0.7f, 0.1f, true, order); b.V(0, R(0.5f, 2)).Delay = R(0.05f, 0.35f); L(b); } break;
                case Element.Lightning:
                    for (int i = 0; i < 4; i++) { var b = Add(i % 2 == 0 ? "spark_05" : "spark_06", new Vector2(foot.x + R(-0.3f, 0.3f) * w, foot.y + 4.6f), i % 2 == 0 ? Color.white : t.Main, 0.1f, 9.4f, 9.4f, true, order); b.W(R(0.35f, 0.6f) * (Random.value < 0.5f ? -1 : 1)); b.Fade = 6; b.FadeIn = 0.001f; b.Delay = i * 0.075f; if (b.Delay + delay > 0) b.After(delay + b.Delay); }
                    L(Add("scorch_02", foot + Vector2.up * 0.3f, Palette.Alpha(t.Core, 0.6f), 0.3f, w, w * 2.2f, true, order)); L(Add("spark_02", foot + Vector2.up * h * 0.25f, t.Main, 0.25f, h * 0.5f, h * 0.8f, true, order).Turn(R(0, 360)));
                    for (int i = 0; i < n * 2; i++) { var b = Add("trace_06", foot + Vector2.up * 0.2f, t.Core, R(0.25f, 0.5f), 0.7f, 0.1f, true, order); b.Vel = Dir(R(15, 165)) * R(5, 14); b.Gravity = 16; b.Aim = true; L(b); } break;
                case Element.Wind:
                    for (int i = 0; i < 9; i++) { float u = i / 8f; var b = Add(Any("twirl", 1, 3), foot + Vector2.up * h * (0.06f + u * 0.8f), Palette.Alpha(i % 2 == 0 ? t.Core : t.Main, 0.8f), 0.7f, w * (0.8f + u * 1.5f), w * (1.2f + u * 1.9f), true, order); b.Turn(R(0, 360), 1000); b.tall = 0.36f; b.Delay = u * 0.12f; L(b); }
                    for (int i = 0; i < n; i++) { var b = Add("trace_06", foot + new Vector2(R(-w, w), 0.2f), t.Main, R(0.35f, 0.6f), h * 0.16f, h * 0.05f, true, order); b.V(R(-2, 2), h * R(1, 2)); b.Aim = true; L(b); } break;
                case Element.Earth:
                    int k = Mathf.RoundToInt(3 + size * 0.5f);
                    for (int i = 0; i < k; i++) { float u = i / (k - 1f) * 2 - 1; Grow(false, new Color(0.72f, 0.62f, 0.52f), x + u * w * 1.1f, depth + (i % 2 == 0 ? -0.9f : 0.5f), h * (0.62f - Mathf.Abs(u) * 0.3f) * R(0.85f, 1.1f), u * 24, delay + Mathf.Abs(u) * 0.08f, R(0.8f, 1)); }
                    for (int i = 0; i < n; i++) { var b = Add(Any("smoke", 4, 8), foot + new Vector2(R(-w, w), 0.3f), new Color(0.45f, 0.36f, 0.27f, 0.55f), R(0.5f, 0.9f), w * 0.8f, w * 1.8f, false, order); b.V(R(-2.4f, 2.4f), R(0.5f, 2.4f)).Turn(R(0, 360), R(-40, 40)); L(b); }
                    for (int i = 0; i < n; i++) { var b = Add("rock", foot + Vector2.up * 0.3f, new Color(0.55f, 0.46f, 0.38f), 0.7f, R(0.3f, 0.6f), 0.3f, false, order); b.Vel = Dir(R(35, 145)) * R(5, 11); b.Gravity = 20; b.Turn(R(0, 360), R(-500, 500)); b.Fade = 4; L(b); } break;
                case Element.Water:
                    L(Add("muzzle_04", foot + Vector2.up * h * 0.42f, t.Main, 0.6f, h * 0.6f, h * 1.05f, true, order)); L(Add("muzzle_01", foot + Vector2.up * h * 0.36f, Color.Lerp(t.Core, Color.white, 0.4f), 0.45f, h * 0.4f, h * 0.85f, true, order).W(0.7f));
                    for (int i = 0; i < n * 3; i++) { var b = Add(i % 3 == 0 ? "smoke_03" : "drop", foot + new Vector2(R(-w, w) * 0.4f, R(0, h * 0.4f)), Color.Lerp(t.Main, Color.white, R(0.15f, 0.7f)), R(0.5f, 0.85f), R(0.3f, 0.7f), 0.2f, i % 3 == 0, order); b.V(R(-3, 3), h * R(0.9f, 1.8f)).G(h * 2.6f); b.Aim = true; b.Fade = 3; b.Delay = R(0, 0.12f); L(b); } break;
                case Element.Light:
                    L(Add("trace_06", foot + Vector2.up * 4.4f, Palette.Alpha(t.Main, 0.55f), 0.7f, 10.5f, 10.5f, true, order).W(size * 0.24f)); L(Add("trace_07", foot + Vector2.up * 4.4f, Palette.Alpha(Color.white, 0.5f), 0.5f, 10.5f, 10.5f, true, order).W(size * 0.10f));
                    L(Add("star_09", foot + Vector2.up * 0.5f, Palette.Alpha(t.Core, 0.6f), 0.5f, w, w * 2.4f, true, order)); L(Add("magic_03", foot + Vector2.up * 0.06f, t.Main, 0.8f, w * 2.2f, w * 3, true, Back).Turn(0, 90));
                    for (int i = 0; i < n * 2; i++) { var b = Add("star_06", foot + new Vector2(R(-w, w) * 1.2f, R(0, h * 0.3f)), t.Core, R(0.5f, 0.9f), R(0.3f, 0.7f), 0.1f, true, order); b.V(0, h * R(0.4f, 1.1f)).Delay = R(0, 0.2f); L(b); } break;
                default:
                    L(Add("smoke_10", foot + Vector2.up * 0.06f, new Color(0.08f, 0.02f, 0.16f, 0.9f), 0.8f, w, w * 3.4f, false, Back).Turn(0, 160)); L(Add("muzzle_02", foot + Vector2.up * h * 0.4f, t.Deep, 0.6f, h * 0.6f, h, true, order));
                    for (int i = 0; i < n * 2; i++) { bool dark = i % 2 == 0; var b = Add(dark ? Any("smoke", 4, 8) : Any("flame", 1, 4), foot + new Vector2(R(-w, w), R(0, h * 0.15f)), dark ? new Color(0.09f, 0.03f, 0.17f, 0.8f) : t.Main, R(0.45f, 0.8f), h * 0.3f, h * (dark ? 0.4f : 0.1f), !dark, dark ? order - 20 : order); b.V(R(-0.5f, 0.5f), h * R(0.5f, 1.2f)).Turn(R(0, 360), R(-120, 120)).Delay = i * 0.012f; L(b); }
                    for (int i = 0; i < 3; i++) { var b = Add("twirl_02", foot + Vector2.up * h * 0.35f, t.Core, 0.45f, h * 0.8f, h * 0.2f, true, order).Turn(R(0, 360), -800); b.Delay = i * 0.08f; L(b); } break;
            }
        }

        IEnumerator After(float s, System.Action a) { if (s > 0) yield return new WaitForSeconds(s); a(); }

        public void Dust(Vector2 p, float size)
        {
            for (int i = 0; i < 7; i++) { float side = i / 3f - 1; Add(Any("smoke", 4, 8), p + new Vector2(side * size * 0.16f, 0.12f), new Color(0.55f, 0.5f, 0.45f, 0.34f), R(0.4f, 0.7f), size * 0.16f, size * 0.42f, false, Front - 10).V(side * size * 0.8f, R(0.1f, 0.6f)).G(0, 2.5f).Turn(R(0, 360), R(-40, 40)); }
        }

        public void Clash(Vector2 p, float size)
        {
            Glow(p, Palette.Bone, 3.4f, 9, 0.25f);
            Add("star_07", p, Color.white, 0.2f, size * 0.5f, size * 1.5f).Turn(R(-20, 20)).FadeIn = 0.001f; Add("star_08", p, Palette.Accent, 0.26f, size * 0.4f, size * 1.2f).Turn(R(0, 45)).FadeIn = 0.001f; Add("circle_02", p, Palette.Bone, 0.28f, size * 0.3f, size * 1.15f).FadeIn = 0.001f;
            Bits(p, Palette.Accent, 14, size * 3.4f, 0.55f, 0.35f, 6);
        }

        // Something good settles on a fighter: motes that rise and a ring on the floor.
        public void Bless(Vector2 p, Color c, float depth, int n = 9)
        {
            Glow(p, c, 1.3f, 6, 0.5f);
            Add("circle_02", new Vector2(p.x * (1 + depth / Stage.Distance), Stage.Ground), Palette.Alpha(c, 0.8f), 0.6f, 1, 3.4f, true, Back).floorZ = depth;
            for (int i = 0; i < n; i++) Add("star_06", p + new Vector2(R(-0.8f, 0.8f), R(-1.3f, 0.6f)), c, R(0.5f, 0.8f), R(0.35f, 0.65f), 0.1f).V(0, R(1.2f, 2.4f)).After(i * 0.03f + 0.001f);
        }

        // A veil around a fighter.
        public void Dome(Vector2 p, Color a, Color b, float life, float size, float depth = 0)
        {
            Glow(p, a, 2.4f, 8, life);
            Add("circle_01", p, Palette.Alpha(a, 0.9f), life, size * 0.7f, size).FadeIn = 0.06f; Add("light_02", p, Palette.Alpha(b, 0.3f), life, size * 0.75f, size * 0.98f).Turn(0, 50).FadeIn = 0.08f; Add("magic_02", p, Palette.Alpha(a, 0.55f), life, size * 0.85f, size * 0.95f).Turn(0, -70).FadeIn = 0.08f;
            Add("circle_01", new Vector2(p.x * (1 + depth / Stage.Distance), Stage.Ground), Palette.Alpha(b, 0.8f), life, size * 0.6f, size * 1.2f, true, Back).floorZ = depth;
        }

        // A ball of the element, for one frame; call it again every frame.
        public void Orb(Element e, Vector2 p, float size, float clock, int order = Front)
        {
            if (Time.deltaTime <= 0) return;
            var t = Of(e);
            Still("circle_05", p, Palette.Alpha(t.Main, 0.55f), size * 1.9f, 1, order); Still("circle_05", p, Color.Lerp(t.Core, Color.white, 0.5f), size * 0.7f, 1, order);
            string s = e == Element.Fire ? "flame_04" : e == Element.Ice ? "star_08" : e == Element.Lightning ? "spark_0" + (1 + (int)(clock * 18) % 4) : e == Element.Wind ? "twirl_02" : e == Element.Earth ? "scorch_03" : e == Element.Water ? "smoke_10" : e == Element.Light ? "star_07" : "twirl_03";
            Turned(s, p, t.Main, size * 1.45f, clock * (e == Element.Lightning ? 1300 : e == Element.Light ? 90 : 420), order); Turned(e == Element.Lightning ? "spark_03" : e == Element.Fire ? "flame_02" : s, p, t.Core, size, -clock * 300, order);
        }
        void Turned(string sprite, Vector2 p, Color c, float size, float angle, int order) { var b = Add(sprite, p, c, 0.00001f, size, size, true, order); b.Angle = angle; Draw(b); b.r.color = c; }

        // Motes drawn into the hand while a blow is charged. Call every frame.
        public void Gather(Vector2 p, Color c, float power)
        {
            if (Random.value > Time.deltaTime * 60 * 0.4f) return;
            float a = R(0, 360), d = R(0.9f, 1.8f) * power, life = 0.32f;
            var b = Add("trace_06", p + Dir(a) * d, c, life, 0.5f, 0.15f);
            b.Vel = -Dir(a) * d / life; b.Aim = true;
        }

        public IEnumerator Fly(Element a, Element b, Vector2 from, Vector2 to, float seconds, float size)
        {
            float clock = R(0, 1), drop = 0; var ta = Of(a); var tb = Of(b);
            Glow(from, ta.Main, 2.5f, 7, 0.2f);
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float u = t / seconds, ang = Mathf.Atan2(to.y - from.y + Mathf.Cos(u * Mathf.PI) * 1.5f, to.x - from.x) * Mathf.Rad2Deg;
                var p = Vector2.Lerp(from, to, u) + Vector2.up * 0.5f * Mathf.Sin(u * Mathf.PI);
                if (a != b) Orb(b, p - Dir(ang) * 0.5f * size + Dir(ang + 90) * Mathf.Sin(u * 9) * 0.35f * size, 0.8f * size, clock + t + 0.2f, Front - 1);
                Orb(a, p, 1.15f * size, clock + t);
                for (drop += Time.deltaTime * 150; drop > 1; drop--)
                {
                    bool main = Random.value < 0.6f || a == b; var k = Add(main ? "circle_05" : "trace_06", p - Dir(ang) * R(0, 0.8f) + Random.insideUnitCircle * 0.22f * size, main ? ta.Main : tb.Main, R(0.15f, 0.34f), R(0.35f, 0.8f) * size, 0.05f, true, Front - 2);
                    k.Vel = -Dir(ang) * R(0.5f, 3); k.Aim = !main; k.FadeIn = 0.001f;
                }
                yield return null;
            }
        }
    }
}

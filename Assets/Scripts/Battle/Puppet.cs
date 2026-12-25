using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using XHeroS.App;

namespace XHeroS.Battle
{
    // A drawn figure in the fight: flat parts that hang on bones, bent every frame. Its own position is the flat battle plane (x, height); the paper itself may stand deeper in the scene.
    // Actions have fixed names (idle, windup, hit, ...); Figures.cs says how the figure stands in each. Feet stay on the ground, cloth and hair trail behind.
    public class Puppet : MonoBehaviour
    {
        Figure figure; Rig rig; Transform model, shadow; Mesh mesh; Material mat; MeshRenderer sheet; SpriteRenderer blot;
        Clip clip; string action = "idle";
        float time, rate = 1, fade, flash, flashTime = 1, life = 1, clock, blink = 3, unit;
        bool once;
        Color flashColor = Color.white, held = Color.clear;

        // The action that runs when nothing else does: "idle", or "broken" while the unit is staggered.
        public string Base = "idle";
        public float Height => figure.Tall * transform.localScale.y;
        public float Life { set => life = value; } // 0 stops every motion, for frozen units
        public int Face { get; private set; }
        public float Depth; // how far behind the battle plane the figure stands
        public Transform Model => model;
        public Vector3 Feet => new Vector3(transform.position.x, Stage.Ground, Depth);

        public static Puppet Create(string path, Transform parent, int face, Color a, Color b, int skin = 0)
        {
            var p = new GameObject(path).AddComponent<Puppet>();
            p.transform.SetParent(parent, false);
            p.Build(Figure.Of(path, skin), face, a, b);
            return p;
        }

        // ---- bones: where each one is and how far it has turned, in points of the drawing (y down)
        float[] turn, high; Vector2[] at, rest, swing, near, far; Vector3[] points;
        float[] pose, from;
        int root = -1, hips, chest, neck, head, armN, foreN, handN, armF, foreF, handF, eyes, brows, jaw, neckFirst = -1, neckLast = -1; float reach = 1;
        class Leg { public int A, B, C; public float First, Second, Side; public Vector2 Rest; public int DX, DY, DA; }
        readonly List<Leg> legs = new List<Leg>(); readonly List<(int, float)> flaps = new List<(int, float)>(), spins = new List<(int, float)>(), hovers = new List<(int, float)>();
        readonly List<Chain> chains = new List<Chain>();

        void Build(Figure f, int face, Color a, Color b)
        {
            figure = f; rig = f.Rig; Face = face; unit = f.Unit; int n = rig.bones.Length;
            turn = new float[n]; high = new float[n]; at = new Vector2[n]; rest = new Vector2[n]; pose = new float[Joint.Count]; from = new float[Joint.Count];
            for (int i = 0; i < n; i++) rest[i] = new Vector2(rig.x[i], rig.y[i]);
            hips = rig.Bone("hips"); chest = rig.Bone("chest"); neck = rig.Bone("neck"); head = rig.Bone("head"); armN = rig.Bone("arm_n"); foreN = rig.Bone("fore_n"); handN = rig.Bone("hand_n"); armF = rig.Bone("arm_f"); foreF = rig.Bone("fore_f"); handF = rig.Bone("hand_f"); eyes = rig.Bone("eyes"); brows = rig.Bone("brows"); jaw = rig.Bone("jaw");
            for (int i = 0; i < n; i++) if (rig.parent[i] < 0) { root = i; break; }
            void Limb(string x, string y, string z, int dx, int dy, int da, float side = 0)
            {
                int p = rig.Bone(x), q = rig.Bone(y), r = rig.Bone(z); if (p < 0 || q < 0 || r < 0) return; Vector2 u = rest[q] - rest[p], v = rest[r] - rest[p]; float cross = v.x * u.y - v.y * u.x;
                legs.Add(new Leg { A = p, B = q, C = r, First = u.magnitude, Second = (rest[r] - rest[q]).magnitude, Side = side != 0 ? side : cross >= 0 ? 1 : -1, Rest = rest[r], DX = dx, DY = dy, DA = da });
            }
            bool beast = f.Kind == Figure.Body.Beast;
            if (f.Kind == Figure.Body.Person || beast) { Limb("leg_n", "shin_n", "foot_n", Joint.NX, Joint.NY, Joint.NA, beast ? 0 : -1); Limb("leg_f", "shin_f", "foot_f", Joint.FX, Joint.FY, Joint.FA, beast ? 0 : -1); if (legs.Count > 0) reach = beast ? 1 : (legs[0].First + legs[0].Second) / 316; }
            if (beast) { Limb("arm_n", "fore_n", "hand_n", Joint.MX, Joint.MY, -1, 1); Limb("arm_f", "fore_f", "hand_f", Joint.GX, Joint.GY, -1, 1); armN = armF = -1; }
            if (f.Kind == Figure.Body.Spider) for (int i = 0; i < 8; i++) { bool front = i == 0 || i == 1 || i == 4 || i == 5; Limb($"spider_{i}a", $"spider_{i}b", $"spider_{i}c", front ? i < 2 ? Joint.MX : Joint.GX : Joint.NX, front ? i < 2 ? Joint.MY : Joint.GY : Joint.NY, -1); }
            for (int i = 0; i < n; i++)
            {
                string s = rig.bones[i];
                if (s.StartsWith("flap_")) flaps.Add((i, s == "flap_l" ? 1 : -1)); else if (s.StartsWith("spin_")) spins.Add((i, 9)); else if (s.StartsWith("hover_")) hovers.Add((i, 1));
                if (f.Kind == Figure.Body.Serpent && s.StartsWith("neck_")) { if (neckFirst < 0) neckFirst = i; neckLast = i; }
                else if (s.EndsWith("_0")) { var c = new List<int> { i }; string stem = s.Substring(0, s.Length - 1); for (int k = 1; ; k++) { int q = rig.Bone(stem + k); if (q < 0) break; c.Add(q); } if (c.Count > 1) chains.Add(new Chain(stem, c.ToArray(), rest)); }
            }

            model = new GameObject("paper").transform; model.SetParent(transform, false);
            mesh = new Mesh { name = f.Model }; mesh.MarkDynamic(); points = new Vector3[rig.a.Length]; near = new Vector2[points.Length]; far = new Vector2[points.Length]; var uv = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++) { var v = new Vector2(rig.verts[i * 2], rig.verts[i * 2 + 1]); near[i] = v - rest[rig.a[i]]; far[i] = v - rest[rig.b[i]]; uv[i] = new Vector2(rig.uv[i * 2], rig.uv[i * 2 + 1]); }
            mesh.vertices = points; mesh.uv = uv; mesh.triangles = rig.tris; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60);
            model.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; sheet = model.gameObject.AddComponent<MeshRenderer>(); sheet.shadowCastingMode = ShadowCastingMode.Off; sheet.receiveShadows = false; sheet.lightProbeUsage = LightProbeUsage.Off;
            mat = new Material(Resources.Load<Shader>("Shaders/Paper")) { mainTexture = rig.Art }; mat.SetTexture("_Mask", rig.Mask); sheet.sharedMaterial = mat;
            blot = new GameObject("shadow").AddComponent<SpriteRenderer>(); shadow = blot.transform; shadow.SetParent(transform, false); blot.sprite = UI.Sprite("Vfx/shadow");
            Tint(a, b);
            Play("idle", 0);
            time = Random.value * 3; clock = Random.value * 9; blink = Random.Range(0.6f, 4f); // a group must not breathe in step
            Apply(0);
        }

        void OnDestroy() { Destroy(mesh); Destroy(mat); }

        // The first colour goes on the body, the second on cloth and banners; the drawing's mask says where.
        public void Tint(Color a, Color b) { mat.SetColor("_First", a); mat.SetColor("_Second", b); }

        public bool Has(string name) => figure.Clips == null || figure.Clips.ContainsKey(name);

        // Seconds from the start of an action to its moment of contact.
        public float Mark(string name) => figure.Clips == null ? 0.28f : figure.Clips.TryGetValue(name, out var c) ? c.Mark : 0;

        // Plays an action; looping ones go on, others hold their last pose.
        public void Play(string name, float fade = 0.1f, float speed = 1, float start = 0)
        {
            once = false; rate = speed; action = name; time = start; System.Array.Copy(pose, from, pose.Length); this.fade = fade;
            if (figure.Clips == null) return;
            if (!figure.Clips.TryGetValue(name, out var c)) { Debug.LogError("XH_CLIP " + figure.Model + " " + name); return; }
            clip = c;
        }

        // Plays an action and falls back into the base on its own.
        public void Once(string name, float fade = 0.05f, float speed = 1) { Play(name, fade, speed); once = true; }

        // Back to the base, unless something that ends there by itself is still running.
        public void Rest(float fade = 0.25f) { if (!once && action != Base) Play(Base, fade); }

        // One moment of an action, held; for the self-check.
        public void Freeze(string name, float share) { Play(name, 0, 0); time = share * (clip?.Length ?? 0.6f); Apply(0); for (int i = 0; i < 30; i++) Apply(0.03f); }

        // A serpent coiled on its place fights from there.
        public bool Rooted => figure.Kind == Figure.Body.Serpent;

        // Entrances from above need a longer way down than the ones from the side.
        public bool Drops => figure.Falls && !figure.Flies;

        // Points on the body, flattened onto the battle plane as the camera sees them.
        public Vector2 Anchor(string name)
        {
            bool hit = name == "hit"; float[] p = hit ? rig.hit : name == "weapon_tip" ? rig.tip : rig.hand; int b = hit ? rig.hitBone : name == "weapon_tip" ? rig.tipBone : rig.handBone;
            return Stage.Flat(model.TransformPoint(Out(at[b] + Turned(new Vector2(p[0], p[1]) - rest[b], turn[b]))));
        }

        public void Flash(Color c, float seconds = 0.16f, float strength = 0.85f) { flashColor = Palette.Alpha(c, strength); flash = seconds; flashTime = seconds; }
        public void Hold(Color c) => held = c; // lasting tint, for frozen or broken units
        public void Dissolve(float seconds, Color edge)
        {
            mat.SetColor("_Edge", edge); Tween.Run(this, seconds, t => { mat.SetFloat("_Dissolve", t); blot.color = Palette.Alpha(Color.black, 0.5f * (1 - t)); }, Ease.Linear, false);
        }

        // Undoes a dissolve or a fall, for somebody who comes back.
        public void Whole() { mat.SetFloat("_Dissolve", 0); held = Color.clear; Base = "idle"; life = 1; }

        // LateUpdate, so the figure follows moves made by the fight in the same frame.
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            clock += dt * life; time += dt * life * rate;
            float length = clip?.Length ?? 0.6f; bool loop = clip != null && clip.Loop;
            if (once && time >= length) Play(Base, 0.22f); else if (!loop && clip != null) time = Mathf.Min(time, length);
            flash = Mathf.Max(0, flash - dt); blink -= dt * life; if (blink < -0.13f) blink = Random.Range(2.2f, 5.5f);
            Apply(dt);
        }

        static Vector2 Turned(Vector2 v, float a) { float s = Mathf.Sin(a), c = Mathf.Cos(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        const float Rad = Mathf.Deg2Rad;
        float leanS, leanC = 1, stretch = 1, wide = 1, lift; // the whole figure: falling, stretching
        Vector2 Out(Vector2 p)
        {
            float x = p.x * wide, y = (Rig.Ground - p.y) * stretch; float u = x * leanC + y * leanS, v = y * leanC - x * leanS; // clockwise is forward
            return new Vector2(u * unit * Face, (v + lift) * unit);
        }

        void Apply(float dt)
        {
            float k = Mathf.Min(1, life); var kind = figure.Kind;
            if (clip != null) clip.Sample(time, from, fade, pose);
            float breath = Mathf.Sin(clock * 2.6f), slow = Mathf.Sin(clock * 1.3f + 1); bool still = action == "die"; if (still) breath = slow = 0;
            float cycle = clip != null && clip.Gait != null ? time / clip.Length * Mathf.PI * 2 : 0;

            // Body
            for (int i = 0; i < turn.Length; i++) { turn[i] = float.NaN; high[i] = 1; }
            float bob = clip?.Gait == "run" ? -13 + 15 * Mathf.Abs(Mathf.Sin(cycle)) : clip?.Gait == "gallop" ? 26 * Mathf.Sin(cycle) : clip?.Gait == "crawl" ? 8 * Mathf.Sin(cycle * 2) : 0;
            var move = new Vector2(pose[Joint.X], pose[Joint.Y] * reach + bob + breath * 1.8f);
            float hover = figure.Flies && !still ? 60 + Mathf.Sin(clock * 1.7f) * 20 : 0;
            leanS = Mathf.Sin(pose[Joint.R] * Rad); leanC = Mathf.Cos(pose[Joint.R] * Rad); lift = pose[Joint.Up] + hover; stretch = 1 + pose[Joint.SY]; wide = 1 / Mathf.Sqrt(stretch); float slide = 0;
            if (kind == Figure.Body.Jelly) { Jelly(out stretch, out lift, out slide); wide = 1 / Mathf.Sqrt(Mathf.Max(0.2f, stretch)); }
            if (kind == Figure.Body.Serpent) Serpent(dt);

            for (int i = 0; i < turn.Length; i++)
            {
                int p = rig.parent[i]; float up = p < 0 ? 0 : turn[p];
                if (!float.IsNaN(turn[i])) continue; // legs and chains are set together with their first bone
                at[i] = p < 0 ? rest[i] + (kind == Figure.Body.Serpent ? Vector2.zero : move) : at[p] + Turned(rest[i] - rest[p], up);
                float a = up;
                if (i == hips) a += pose[Joint.Hips] * Rad + (clip?.Gait == "gallop" ? Mathf.Sin(cycle + 1) * 0.12f : 0);
                else if (i == chest) a += (pose[Joint.Chest] + breath * 0.9f) * Rad + (clip?.Gait == "gallop" ? -Mathf.Sin(cycle + 0.6f) * 0.16f : 0);
                else if (i == neck) a += pose[Joint.Neck] * Rad;
                else if (i == head) a += (pose[Joint.Head] + slow * 1.4f - breath * 0.5f) * Rad;
                else if (i == jaw) a += (pose[Joint.Jaw] + bite) * Rad;
                else if (i == armN) a -= (pose[Joint.Arm] + breath * 1.6f + (clip?.Gait == "run" ? Mathf.Sin(cycle) * 16 : 0)) * Rad;
                else if (i == armF) a -= (pose[Joint.ArmF] - breath * 1.6f - (clip?.Gait == "run" ? Mathf.Sin(cycle) * 24 : 0)) * Rad;
                else if (i == foreN) a -= pose[Joint.Fore] * Rad;
                else if (i == foreF) a -= pose[Joint.ForeF] * Rad;
                else if (i == handN) a = figure.Near && armN >= 0 ? (pose[Joint.Hand] + slow * 1.2f) * Rad : a;
                else if (i == handF) a = figure.Far && armF >= 0 ? (pose[Joint.HandF] - slow * 1.2f) * Rad : a;
                else if (i == eyes) { float shut = Mathf.Max(pose[Joint.Eye], blink < 0 && !still ? Mathf.Sin(-blink / 0.13f * Mathf.PI) : 0); high[i] = 1 - 0.88f * Mathf.Clamp01(shut); at[i] += Turned(new Vector2(slow * 0.7f, Mathf.Clamp01(shut) * 5), up); }
                else if (i == brows) at[i] += Turned(new Vector2(slow * 0.7f, pose[Joint.Brow] + (blink < 0 && !still ? 2 : 0)), up);
                else if (kind == Figure.Body.Serpent && i >= neckFirst && i <= neckLast) a += Bend(i - neckFirst, false) * Rad;
                if (kind == Figure.Body.Serpent && i == head) a = up + Bend(neckLast - neckFirst + 1, true) * Rad;
                foreach (var (b, side) in flaps) if (b == i) a += side * (spread + pose[Joint.Wing] + Mathf.Sin(clock * 2.1f) * (rig.bones[i].Length > 0 && head >= 0 && rig.parent[i] == head ? 3 : 7)) * Rad;
                foreach (var (b, speed) in spins) if (b == i) a = clock * speed * Rad;
                foreach (var (b, _) in hovers) if (b == i) { a = 0; at[i].y += Mathf.Sin(clock * 2.4f) * 7; }
                turn[i] = a;
                foreach (var l in legs) if (l.A == i) Stand(l, cycle, up, kind);
                foreach (var c in chains) if (c.Bones[0] == i) c.Run(dt * k, clock, at, turn, up, still);
            }
            if (kind == Figure.Body.Jelly) { var body = rig.Bone("body"); for (int i = 0; i < at.Length; i++) if (i != body) at[i].x += Mathf.Sin(clock * 3.2f + 0.6f) * 3; }

            // Points
            var s = swing ?? (swing = new Vector2[turn.Length]); for (int i = 0; i < s.Length; i++) s[i] = new Vector2(Mathf.Sin(turn[i]), Mathf.Cos(turn[i]));
            for (int i = 0; i < points.Length; i++)
            {
                int p = rig.a[i], q = rig.b[i]; float w = rig.w[i]; Vector2 v = near[i]; v.y *= high[p]; var o = new Vector2(at[p].x + v.x * s[p].y - v.y * s[p].x, at[p].y + v.x * s[p].x + v.y * s[p].y);
                if (w > 0) { v = far[i]; var e = new Vector2(at[q].x + v.x * s[q].y - v.y * s[q].x, at[q].y + v.x * s[q].x + v.y * s[q].y); o += (e - o) * w; }
                points[i] = Out(o);
            }
            mesh.vertices = points;

            var c0 = transform.position; float size = transform.localScale.y; model.position = new Vector3(c0.x + slide * Face * size, c0.y, c0.z + Depth); sheet.sortingOrder = 1000 - Mathf.RoundToInt(Depth * 10);
            float air = Mathf.Clamp01((c0.y - Stage.Ground) * 0.22f + hover * 0.002f + Mathf.Max(0, lift - 60) * unit * 0.2f), broad = figure.Size * 0.66f * (kind == Figure.Body.Person ? 1 : 1.5f) * (1 - air * 0.4f) * (1 + Mathf.Abs(leanS) * 0.7f);
            shadow.position = new Vector3(c0.x + (at[root].x * unit * 0.6f + leanS * figure.Tall * 0.45f) * Face * size, Mathf.Min(c0.y, Stage.Ground) + 0.03f, Depth); shadow.rotation = Quaternion.Euler(90, 0, 0);
            float ground = blot.sprite != null ? blot.sprite.bounds.size.x : 1; shadow.localScale = new Vector3(broad / ground, broad * 0.62f / ground, 1); blot.sortingOrder = 945; if (mat.GetFloat("_Dissolve") <= 0) blot.color = new Color(0.06f, 0.02f, 0.1f, 0.62f * (1 - air * 0.6f));
            mat.SetColor("_Flash", (flash > 0 ? Palette.Alpha(flashColor, flashColor.a * flash / flashTime) : held).linear);
            mat.SetFloat("_Shine", (0.55f + 0.3f * Mathf.Sin(clock * 2.3f)) * (held.a > 0 ? 0.2f : 1));
        }

        // Two bones reach for a place on the ground; the foot keeps its own direction.
        void Stand(Leg l, float cycle, float up, Figure.Body kind)
        {
            float dx = pose[l.DX], dy = pose[l.DY], tilt = l.DA >= 0 ? pose[l.DA] * Rad : 0; int n = legs.IndexOf(l);
            if (clip?.Gait == "run") { float ph = cycle + n * Mathf.PI; dx += Mathf.Cos(ph) * 96; dy -= Mathf.Max(0, Mathf.Sin(-ph)) * 82; tilt += (Mathf.Sin(-ph) > 0 ? Mathf.Sin(-ph) * 0.6f : 0) - Mathf.Cos(ph) * 0.18f; }
            else if (clip?.Gait == "gallop") { float ph = cycle + (n < 2 ? 2.4f : 0) + n % 2 * 0.5f; dx += Mathf.Cos(ph) * 120; dy -= Mathf.Max(0, Mathf.Sin(-ph)) * 90; }
            else if (clip?.Gait == "crawl") { float ph = cycle + n * 2.4f; dx += Mathf.Cos(ph) * 34; dy -= Mathf.Max(0, Mathf.Sin(-ph)) * 46; }
            else if (kind == Figure.Body.Spider && dy == 0) dy -= Mathf.Max(0, Mathf.Sin(clock * 0.9f + n * 1.9f) - 0.93f) * 260; // now and then one leg taps
            Vector2 a = at[l.A], goal = l.Rest + new Vector2(dx, dy) * reach, d = goal - a; float far = Mathf.Clamp(d.magnitude, Mathf.Abs(l.First - l.Second) + 1, l.First + l.Second - 0.2f), way = Mathf.Atan2(d.y, d.x);
            float bend = Mathf.Acos(Mathf.Clamp((l.First * l.First + far * far - l.Second * l.Second) / (2 * l.First * far), -1, 1)), first = way + l.Side * bend; Vector2 r1 = rest[l.B] - rest[l.A], r2 = rest[l.C] - rest[l.B];
            Vector2 knee = a + new Vector2(Mathf.Cos(first), Mathf.Sin(first)) * l.First, foot = a + new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * far;
            turn[l.A] = first - Mathf.Atan2(r1.y, r1.x); at[l.B] = knee; turn[l.B] = Mathf.Atan2(foot.y - knee.y, foot.x - knee.x) - Mathf.Atan2(r2.y, r2.x); at[l.C] = foot; turn[l.C] = tilt;
        }

        // Capes, robes, hair, tails, tentacles: loose bones that trail behind the body and swing back into the drawn line.
        class Chain
        {
            public readonly int[] Bones; readonly Vector2[] line, tip, speed; readonly float[] angle; readonly float stiff, damp, wave, follow, phase; bool started; Vector2 last;
            public Chain(string stem, int[] bones, Vector2[] rest)
            {
                Bones = bones; int n = bones.Length; line = new Vector2[n]; tip = new Vector2[n]; speed = new Vector2[n]; angle = new float[n]; phase = Mathf.Abs(stem.GetHashCode() % 100);
                for (int i = 0; i < n; i++) { line[i] = i + 1 < n ? rest[bones[i + 1]] - rest[bones[i]] : line[i - 1]; angle[i] = Mathf.Atan2(line[i].y, line[i].x); }
                bool robe = stem.StartsWith("robe") || stem.StartsWith("tabard") || stem.StartsWith("kilt") || stem.StartsWith("apron") || stem.StartsWith("tunic"), alive = stem.StartsWith("tent") || stem.StartsWith("tail") || stem.StartsWith("sway");
                stiff = robe ? 150 : alive ? 90 : 62; damp = robe ? 11 : 7; wave = robe ? 0.022f : alive ? 0.13f : 0.075f; follow = robe ? 0.35f : alive ? 0.7f : 0.45f;
            }
            public void Run(float dt, float clock, Vector2[] at, float[] turn, float up, bool still)
            {
                dt = Mathf.Min(dt, 0.04f); var root = at[Bones[0]]; var step = started ? root - last : Vector2.zero; last = root;
                for (int i = 0; i < Bones.Length; i++)
                {
                    int b = Bones[i]; if (i > 0) at[b] = tip[i - 1];
                    float w = (i + 1f) / Bones.Length, len = line[i].magnitude, goal = angle[i] + up * follow * (1 - 0.4f * w) + (still ? 0 : Mathf.Sin(clock * 1.8f + phase - i * 0.8f) * wave * (0.4f + w) + Mathf.Sin(clock * 3.1f + phase * 2 - i) * wave * 0.3f * w);
                    var aim = at[b] + new Vector2(Mathf.Cos(goal), Mathf.Sin(goal)) * len;
                    if (!started) { tip[i] = aim; speed[i] = Vector2.zero; } else tip[i] += step * (1 - 0.35f * w);
                    speed[i] += (aim - tip[i]) * stiff * dt; speed[i] *= Mathf.Exp(-damp * dt); tip[i] += speed[i] * dt;
                    var d = tip[i] - at[b]; if (d.sqrMagnitude < 1) d = aim - at[b]; float now = Mathf.Atan2(d.y, d.x), off = Mathf.DeltaAngle(goal * Mathf.Rad2Deg, now * Mathf.Rad2Deg); // cloth never folds over
                    if (Mathf.Abs(off) > 62) { now = (goal * Mathf.Rad2Deg + Mathf.Clamp(off, -62, 62)) * Mathf.Deg2Rad; speed[i] *= 0.5f; }
                    tip[i] = at[b] + new Vector2(Mathf.Cos(now), Mathf.Sin(now)) * len; turn[b] = now - angle[i];
                }
                started = true;
            }
        }

        // A serpent bends its neck: back before the bite, forward with it, down when it is beaten.
        Vector3 bend; float bite, spread;
        float Bend(int i, bool isHead)
        {
            int n = neckLast - neckFirst + 1; float a = isHead ? bend.z : i < 3 ? bend.x / 3 : bend.y / (n - 3); return a + Mathf.Sin(clock * 1.5f - i * 0.65f) * (isHead ? 2 : 2.6f);
        }
        void Serpent(float dt)
        {
            Vector3 goal = Vector3.zero; float quick = 7, open = 4, t = Mathf.Max(0, time); // lean of the lower neck, bend of the upper neck, head; forward is positive
            switch (action)
            {
                case "windup": goal = new Vector3(-26, -26, 34); open = 16; break;
                case "hit": goal = t < 0.42f ? new Vector3(52, 34, -50) : Vector3.zero; quick = t < 0.42f ? 17 : 5; open = t < 0.26f ? 30 : 2; break;
                case "cast": goal = new Vector3(-12, -28, 6 + Mathf.Sin(t * 26) * 3); open = 28; break;
                case "hurt": goal = new Vector3(-20, -20, 28) * Mathf.Clamp01(1.4f - t * 2.5f); quick = 16; open = 18; break;
                case "broken": goal = new Vector3(40, 44, 6); quick = 4; open = 14; break;
                case "die": goal = new Vector3(66, 62, -14); quick = 4.5f; open = 20; break;
                case "enter": goal = t < 0.3f ? new Vector3(60, 60, 0) : new Vector3(-10, -10, 12); quick = t < 0.3f ? 40 : 6; open = t > 0.4f ? 26 : 4; break;
            }
            bend = dt <= 0 ? goal : Vector3.Lerp(bend, goal, 1 - Mathf.Exp(-quick * dt)); bite = dt <= 0 ? open : Mathf.Lerp(bite, open, 1 - Mathf.Exp(-16 * dt));
        }

        // A body without bones moves by stretching.
        void Jelly(out float y, out float up, out float forward)
        {
            float t = Mathf.Max(0, time), w = Mathf.Sin(clock * 3.2f) * 0.035f; y = 1 + w; up = forward = 0;
            switch (action)
            {
                case "windup": y = Mathf.Lerp(1, 0.68f, Mathf.Clamp01(t * 4)); forward = -0.35f * Mathf.Clamp01(t * 4); break;
                case "hit": { float u = Mathf.Clamp01(t / 0.55f); y = 0.7f + 0.6f * Mathf.Sin(u * Mathf.PI) + 0.3f * u; up = Mathf.Sin(u * Mathf.PI) * 0.9f; forward = Mathf.Sin(u * Mathf.PI) * 1.1f; break; }
                case "cast": y = 1.14f + Mathf.Sin(t * 14) * 0.05f; break;
                case "hurt": y = 1 - 0.3f * Mathf.Exp(-t * 6) * Mathf.Cos(t * 24); break;
                case "broken": y = 0.62f + w; break;
                case "die": y = Mathf.Lerp(1, 0.28f, Ease.OutCubic(Mathf.Clamp01(t * 2))); break;
                case "enter": y = t < 0.28f ? 1.25f : 1 - 0.45f * Mathf.Exp(-(t - 0.28f) * 7) * Mathf.Cos((t - 0.28f) * 20); break;
                case "move": { float u = Mathf.Repeat(t * 3.2f, 1); up = Mathf.Sin(u * Mathf.PI) * 0.5f; y = 0.85f + 0.3f * Mathf.Sin(u * Mathf.PI); break; }
            }
            up /= unit;
        }
    }
}

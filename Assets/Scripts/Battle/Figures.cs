using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace XHeroS.Battle
{
    // The names of everything a pose can move. Angles are degrees; for the trunk, forward is positive; for arms, up in front is positive.
    // hand (and handf when the figure holds something there) is the direction of the held thing itself, so a staff stays upright while the arm moves.
    // x, y: the hips (down is positive). nx ny na / fx fy fa: near and far foot. mx my / gx gy: the front paws of a beast. r: the whole figure falls. up: lifted. sy: stretched.
    public static class Joint
    {
        public const int Hips = 0, Chest = 1, Neck = 2, Head = 3, Arm = 4, Fore = 5, Hand = 6, ArmF = 7, ForeF = 8, HandF = 9, X = 10, Y = 11, NX = 12, NY = 13, NA = 14, FX = 15, FY = 16, FA = 17, MX = 18, MY = 19, GX = 20, GY = 21, R = 22, Up = 23, SY = 24, Brow = 25, Eye = 26, Jaw = 27, Wing = 28, Count = 29;
        static readonly string[] names = "hips chest neck head arm fore hand armf foref handf x y nx ny na fx fy fa mx my gx gy r up sy brow eye jaw wing".Split(' ');
        public static int Of(string name) { int i = System.Array.IndexOf(names, name); if (i < 0) Debug.LogError("XH_POSE " + name); return Mathf.Max(0, i); }
    }

    // One action: moments and poses between which the figure moves. Mark is the moment of contact.
    public class Clip
    {
        public readonly float Length, Mark; public readonly bool Loop; public readonly string Gait;
        readonly float[] at; readonly float[][] pose; readonly bool[] sudden;

        // "0.12: arm 60 hand 110; 0.5!: arm 20": a "!" makes the step fast at first, like a blow.
        public Clip(float length, float mark, string keys, bool loop = false, string gait = null)
        {
            Length = length; Mark = mark < 0 ? length : mark; Loop = loop; Gait = gait; var parts = keys.Split(';'); at = new float[parts.Length]; pose = new float[parts.Length][]; sudden = new bool[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int c = parts[i].IndexOf(':'); string t = parts[i].Substring(0, c).Trim(); sudden[i] = t.EndsWith("!"); at[i] = float.Parse(t.TrimEnd('!'), CultureInfo.InvariantCulture); pose[i] = new float[Joint.Count];
                var w = parts[i].Substring(c + 1).Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); for (int k = 0; k + 1 < w.Length; k += 2) pose[i][Joint.Of(w[k])] = float.Parse(w[k + 1], CultureInfo.InvariantCulture);
            }
        }

        // from: how the figure stood when the action began.
        public void Sample(float t, float[] from, float fade, float[] into)
        {
            if (Loop && at.Length > 1) t = Mathf.Repeat(t, Length);
            int i = 0; while (i < at.Length && at[i] < t) i++;
            float first = Mathf.Max(at[0], fade); float[] a, b; float k;
            if (t < first && !(Loop && from == null)) { a = from; b = pose[0]; k = first <= 0 ? 1 : t / first; if (sudden[0]) k = 1 - (1 - k) * (1 - k) * (1 - k); else k = k * k * (3 - 2 * k); }
            else if (i >= at.Length) { a = b = pose[at.Length - 1]; k = 1; }
            else if (i == 0) { a = b = pose[0]; k = 1; }
            else { a = pose[i - 1]; b = pose[i]; k = (t - at[i - 1]) / Mathf.Max(0.0001f, at[i] - at[i - 1]); k = sudden[i] ? 1 - (1 - k) * (1 - k) * (1 - k) : k * k * (3 - 2 * k); }
            for (int j = 0; j < Joint.Count; j++) into[j] = Mathf.LerpUnclamped(a == null ? 0 : a[j], b[j], k);
        }
    }

    // The drawing itself, as tools/ink/export.py wrote it: bones, and a net of points that hangs on them. Points are pictured with y down; the ground lies at 990.
    [System.Serializable]
    public class Rig
    {
        public int top, tall, tipBone, hitBone, handBone; public string[] bones; public int[] parent, a, b, tris; public float[] x, y, verts, uv, w, tip, hit, hand;
        [System.NonSerialized] public Texture2D Art, Mask;
        public const float Ground = 990;
        public int Bone(string name) => System.Array.IndexOf(bones, name);
        public float High(string name) { int i = Bone(name); return i < 0 ? Ground : y[i]; }

        static readonly Dictionary<string, Rig> known = new Dictionary<string, Rig>();
        public static Rig Of(string name)
        {
            if (known.TryGetValue(name, out var r)) return r;
            var text = Resources.Load<TextAsset>("Figures/" + name); if (text == null) return null;
            r = JsonUtility.FromJson<Rig>(text.text); r.Art = Resources.Load<Texture2D>("Figures/" + name); r.Mask = Resources.Load<Texture2D>("Figures/" + name + "_mask"); known[name] = r; return r;
        }
    }

    // How a figure moves and how large it stands.
    public class Figure
    {
        public enum Body { Person, Beast, Spider, Jelly, Serpent }
        public string Model; public float Size; public Body Kind; public bool Flies, Falls = true, Near = true, Far; // Near, Far: that hand holds something whose direction the poses give
        public Dictionary<string, Clip> Clips; public Rig Rig;
        public float Unit => Size / 840; public float Tall => Rig.tall * Unit;

        static Clip C(float length, float mark, string keys) => new Clip(length, mark, keys);
        static Clip L(float length, string keys, string gait = null) => new Clip(length, -1, keys, true, gait);

        static readonly Dictionary<string, Clip> Sword = new Dictionary<string, Clip>
        {
            { "idle", L(2.1f, "0: arm 8 fore 16 hand 8 armf 8 foref 12 chest 2 y 5") },
            { "windup", C(0.36f, -1, "0.36: arm 150 fore 42 hand -34 armf 62 foref 34 chest -17 hips -4 head 13 x -34 y 30 nx -22 fx 16 brow 5") },
            { "hit", C(0.51f, 0.13f, "0.06: arm 118 fore 26 hand 26 armf 20 foref 30 chest 2 x 6 y 22 fx 46 fy -34 nx -22 brow 6; 0.13!: arm 58 fore 6 hand 116 armf -34 foref 40 chest 25 hips 6 head -16 x 52 y 34 nx -30 na 14 fx 78 brow 7; 0.27!: arm 22 fore 4 hand 158 armf -40 foref 44 chest 30 hips 8 head -18 x 58 y 38 nx -30 na 18 fx 78 brow 7; 0.51: arm 18 fore 14 hand 128 armf -14 foref 30 chest 18 head -10 x 42 y 24 nx -26 na 8 fx 70 brow 4") },
            { "slash_hit2", C(0.32f, 0.11f, "0.04: arm 20 fore 6 hand 150 armf -20 foref 40 chest 26 x 50 y 36 nx -26 fx 78 brow 6; 0.11!: arm 98 fore 14 hand 62 armf 26 foref 20 chest 4 head -4 x 62 y 22 nx -30 na 14 fx 82 brow 6; 0.22!: arm 142 fore 20 hand -8 armf 50 foref 20 chest -12 head 8 x 54 y 14 nx -30 fx 82 brow 6; 0.32: arm 130 fore 34 hand -20 armf 50 foref 24 chest -10 head 6 x 46 y 16 nx -28 fx 80 brow 5") },
            { "cast", C(0.5f, 0.05f, "0.07!: arm 128 fore 22 hand 4 armf 108 foref -14 chest -9 head -5 x -6 y -4 nx -14 fx 18 brow 5; 0.5: arm 136 fore 18 hand 0 armf 116 foref -8 chest -11 head -8 y -6 nx -14 fx 18 brow 5") },
            { "hurt", C(0.36f, 0.05f, "0.06!: chest -21 head -20 hips -7 x -30 y 14 arm -16 fore 44 hand -20 armf -18 foref 62 nx -18 fx 6 eye 1 brow -5; 0.36: chest 2 y 4 arm 8 fore 16 hand 8 armf 8 foref 12") },
            { "broken", C(0.4f, -1, "0.4: chest 36 head 26 hips 8 x 8 y 74 arm 4 fore 8 hand 112 armf 24 foref 10 nx -26 na 20 fx 26 eye 0.6 brow -6") },
            { "die", C(0.71f, 0.41f, "0.13!: chest -20 head -24 x -24 arm -14 fore 30 hand -30 armf -30 foref 70 eye 1 brow -6; 0.41: r -78 up 58 chest -7 head -10 arm 40 fore 40 hand 20 armf 84 foref 26 eye 1; 0.5: r -72 up 74 chest -4 arm 34 fore 40 hand 24 armf 70 foref 26 eye 1; 0.71: r -83 up 52 chest -5 head -8 arm 26 fore 30 hand 20 armf 40 foref 26 eye 1") },
            { "enter", C(1.3f, 0.42f, "0: arm 140 fore 30 hand -20 armf 120 foref 20 chest -7 y -16 nx -20 ny -70 na 24 fx 24 fy -44 fa 18 sy 0.04; 0.41: arm 148 fore 30 hand -20 armf 126 foref 20 chest -5 y -10 nx -14 ny -30 fx 24 fy -16 sy 0.05; 0.49!: arm 34 fore 12 hand 78 armf 46 foref 40 chest 34 head -12 y 104 x 6 nx -40 fx 44 sy -0.05 brow 6; 0.8: arm 30 fore 14 hand 70 armf 40 foref 40 chest 26 head -12 y 78 nx -36 fx 40 brow 6; 1.3: arm 8 fore 16 hand 8 armf 8 foref 12 chest 2 y 5") },
            { "victory", C(0.57f, -1, "0.32!: arm 164 fore 14 hand 4 armf 34 foref 76 chest -9 head -10 y -6 nx -16 fx 14 brow -4; 0.57: arm 158 fore 18 hand 6 armf 34 foref 80 chest -7 head -8 y -2 nx -16 fx 14 brow -4") },
            { "move", L(0.62f, "0: chest 17 head -10 arm 16 fore 48 hand 40 armf 22 foref 66 y 10 brow 4", "run") },
        };
        // Two fists or claws: both arms rise and come down together.
        static readonly Dictionary<string, Clip> Fists = With(Sword, new Dictionary<string, Clip>
        {
            { "idle", L(2.6f, "0: arm 6 fore 12 armf 6 foref 12 chest 4 y 8") },
            { "windup", C(0.49f, -1, "0.49: arm 152 fore 26 armf 146 foref 24 chest -18 hips -5 head 12 x -34 y 30 nx -22 fx 20 brow 6 wing 26") },
            { "hit", C(0.62f, 0.17f, "0.08: arm 128 fore 20 armf 122 foref 18 chest 4 x 20 y 20 fx 50 fy -30 brow 6; 0.17!: arm 48 fore 8 armf 52 foref 10 chest 34 hips 8 head -20 x 60 y 62 nx -34 na 18 fx 82 brow 7 wing -22; 0.34!: arm 34 fore 10 armf 38 foref 12 chest 38 hips 10 head -20 x 62 y 70 nx -34 na 22 fx 82 brow 7 wing -26; 0.62: arm 24 fore 14 armf 26 foref 14 chest 22 head -10 x 42 y 40 nx -26 fx 72 brow 4") },
            { "cast", C(0.48f, 0.3f, "0.3: arm 118 fore 30 armf 122 foref 24 chest -13 head -14 y -8 brow 6 wing 24; 0.48: arm 124 fore 30 armf 128 foref 24 chest -14 head -16 y -10 brow 6 wing 26") },
            { "victory", C(0.57f, -1, "0.32!: arm 140 fore 50 armf 140 foref 50 chest -10 head -12 y -4 brow 4 wing 24; 0.57: arm 134 fore 56 armf 136 foref 54 chest -8 head -10 brow 4 wing 24") },
        });
        // Heavy arms: like the sword, but slower and lower.
        static readonly Dictionary<string, Clip> Heavy = With(Sword, new Dictionary<string, Clip>
        {
            { "idle", L(2.3f, "0: arm 8 fore 16 hand 6 armf 10 foref 14 chest 4 y 8") },
            { "windup", C(0.5f, -1, "0.5: arm 158 fore 46 hand -52 armf 90 foref 40 chest -20 hips -6 head 15 x -40 y 34 nx -26 fx 18 brow 6") },
            { "hit", C(0.55f, 0.15f, "0.07: arm 120 fore 30 hand 16 armf 40 foref 30 chest 2 x 10 y 26 fx 50 fy -34 nx -26 brow 6; 0.15!: arm 52 fore 6 hand 124 armf -20 foref 40 chest 32 hips 8 head -20 x 60 y 56 nx -34 na 18 fx 86 brow 7; 0.3!: arm 30 fore 6 hand 150 armf -30 foref 44 chest 36 hips 10 head -20 x 64 y 62 nx -34 na 22 fx 86 brow 7; 0.55: arm 20 fore 14 hand 118 armf -8 foref 30 chest 20 head -10 x 44 y 34 nx -28 fx 74 brow 4") },
        });
        // A staff that hardly leaves the ground; the free hand does the magic.
        static readonly Dictionary<string, Clip> Staff = With(Sword, new Dictionary<string, Clip>
        {
            { "idle", L(2.5f, "0: arm 6 fore 10 armf 12 foref 20 y 3") },
            { "windup", C(0.53f, -1, "0.53: arm 62 fore 40 hand -12 armf 26 foref 92 chest -11 head 8 x -18 y 12 nx -14 fx 10 brow 4") },
            { "hit", C(0.5f, 0.06f, "0.06!: arm 52 fore 14 hand 30 armf 98 foref -10 chest 16 head -8 x 32 y 16 nx -22 na 8 fx 44 brow 5; 0.5: arm 40 fore 18 hand 20 armf 86 foref 0 chest 10 head -5 x 24 y 10 nx -18 fx 38 brow 3") },
            { "cast", C(0.48f, 0.3f, "0.3: arm 112 fore 34 hand 2 armf 126 foref 14 chest -11 head -12 y -8 brow 3; 0.48: arm 118 fore 34 hand 0 armf 132 foref 14 chest -12 head -14 y -10 brow 3") },
            { "move", L(0.72f, "0: chest 12 head -7 arm 20 fore 30 hand 14 armf 30 foref 40 y 4", "run") },
            { "victory", C(0.68f, 0.4f, "0.4: arm 108 fore 40 hand 4 armf 118 foref 24 chest -9 head -10 y -6 brow -4; 0.68: arm 104 fore 42 hand 4 armf 112 foref 30 chest -8 head -9 y -4 brow -4") },
            { "broken", C(0.4f, -1, "0.4: chest 34 head 26 x 8 y 60 arm 30 fore 20 hand 14 armf 24 foref 20 nx -20 na 16 fx 20 eye 0.6 brow -6") },
        });
        // The far hand holds the bow, the near one draws.
        static readonly Dictionary<string, Clip> Bow = With(Sword, new Dictionary<string, Clip>
        {
            { "idle", L(2.5f, "0: arm 4 fore 6 armf 2 foref 0 y 4") },
            { "windup", C(0.53f, -1, "0.53: arm 34 fore 66 armf 34 foref -8 handf -4 chest -8 head 6 x -14 y 14 nx -26 fx 24 brow 5") },
            { "hit", C(0.5f, 0.06f, "0.06!: arm 4 fore 84 armf 40 foref -10 handf 4 chest -3 x -4 y 10 nx -26 fx 24 brow 5; 0.5: arm 10 fore 60 armf 30 foref -6 chest 0 y 8 nx -24 fx 22 brow 3") },
            { "cast", C(0.48f, 0.3f, "0.3: arm 60 fore 60 armf 74 foref -10 handf -34 chest -14 head -12 y 4 nx -22 fx 20 brow 4; 0.48: arm 50 fore 74 armf 78 foref -10 handf -36 chest -14 head -12 y 4 nx -22 fx 20 brow 4") },
            { "victory", C(0.57f, -1, "0.32!: arm 20 fore 90 armf 96 foref -8 handf -10 chest -8 head -10 y -4 brow -4; 0.57: arm 20 fore 86 armf 92 foref -6 handf -8 chest -6 head -8 y -2 brow -4") },
            { "move", L(0.62f, "0: chest 16 head -9 arm 16 fore 48 armf 10 foref 30 handf 20 y 8 brow 4", "run") },
        });
        static readonly Dictionary<string, Clip> Beast = new Dictionary<string, Clip>
        {
            { "idle", L(3.2f, "0: y 4") }, { "windup", C(0.42f, -1, "0.42: x -56 y 54 hips -5 chest 8 neck 16 head -18 jaw 16 mx -10 gx -10 brow 4") },
            { "hit", C(0.72f, 0.18f, "0.07: x 20 y -10 chest -16 neck -16 head 8 jaw 34 mx 40 my -90 gx 50 gy -110; 0.18!: x 118 y -34 chest -10 neck 2 head 6 jaw 6 mx 110 my -40 gx 130 gy -70 nx 30 ny -20; 0.34!: x 112 y 24 chest 8 neck 14 head -8 jaw 2 mx 104 gx 118 nx 40 fx 40; 0.72: x 60 y 12 neck 6 jaw 10 mx 60 gx 60 nx 40 fx 40") },
            { "cast", C(0.9f, 0.4f, "0.4: x -14 y 6 chest -8 neck -34 head -28 jaw 26; 0.9: x -12 y 8 chest -8 neck -32 head -24 jaw 20") }, { "hurt", C(0.47f, 0.04f, "0.06!: x -40 y 22 chest -9 neck -22 head 26 jaw 20 mx -16 gx -16 eye 1; 0.47: y 4") },
            { "broken", C(0.5f, -1, "0.5: y 120 x 6 neck 34 head 14 jaw 8 mx 60 gx 50 nx -30 fx -24 eye 0.7") }, { "die", C(0.86f, 0.58f, "0.2!: x -30 y 20 neck -20 head 20 jaw 24 eye 1; 0.58: y 210 x -20 hips -4 neck 46 head 16 jaw 10 mx 120 my 0 gx 110 nx -60 fx -50 eye 1; 0.86: y 206 x -20 neck 44 head 18 jaw 6 mx 120 gx 110 nx -60 fx -50 eye 1") },
            { "enter", L(0.54f, "0: y -6 neck 10 jaw 12", "gallop") }, { "move", L(0.46f, "0: y -6 neck 10 jaw 12", "gallop") },
        };
        static readonly Dictionary<string, Clip> Spider = new Dictionary<string, Clip>
        {
            { "idle", L(2.6f, "0: y 0") }, { "windup", C(0.37f, -1, "0.37: x -50 y 60 chest -14 gx 30 gy -170 mx 20 my -120") }, { "hit", C(0.49f, 0.14f, "0.14!: x 110 y 40 chest 12 head 10 gx 150 gy -20 mx 130 my -30; 0.26!: x 104 y 70 chest 14 gx 150 mx 130; 0.49: x 50 y 20 chest 4 gx 60 mx 50") },
            { "cast", C(0.6f, 0.4f, "0.4: x -20 y -50 chest -26 gx 20 gy -190 mx 10 my -160; 0.6: x -20 y -46 chest -24 gx 26 gy -200 mx 16 my -170") }, { "hurt", C(0.29f, 0.04f, "0.05!: x -46 y 50 chest -14; 0.29: y 0") },
            { "broken", C(0.51f, -1, "0.51: y 170 chest 10 head 12") }, { "die", C(0.86f, 0.5f, "0.2!: x -30 y -60 chest -30; 0.5: y 200 chest 6 head 20; 0.86: y 196 chest 6 head 24") }, { "enter", C(0.6f, 0.4f, "0: y -90 gy -40 my -40 ny -40 fy -40; 0.4: y -60 gy -10 my -10; 0.46!: y 130 chest 6; 0.6: y 0") }, { "move", L(0.38f, "0: y 14 chest 4", "crawl") },
        };
        static Dictionary<string, Clip> With(Dictionary<string, Clip> basis, Dictionary<string, Clip> more) { var d = new Dictionary<string, Clip>(basis); foreach (var k in more) d[k.Key] = k.Value; return d; }

        // Size is the height in world units of an ordinary body drawn 840 points tall, at scale 1; every figure is drawn at the same measure.
        static readonly Dictionary<string, Figure> All = new Dictionary<string, Figure>
        {
            { "Hero", new Figure { Model = "hero", Size = 7.0f, Clips = Sword } },
            { "Champions/archer", new Figure { Model = "archer", Size = 6.8f, Clips = Bow, Near = false, Far = true } },
            { "Champions/dancer", new Figure { Model = "dancer", Size = 6.8f, Clips = Sword } },
            { "Champions/elf", new Figure { Model = "elf", Size = 7.0f, Clips = Staff } },
            { "Champions/monk", new Figure { Model = "monk", Size = 7.1f, Clips = Sword } },
            { "Champions/orc", new Figure { Model = "orc", Size = 7.5f, Clips = Heavy } },
            { "Champions/paladin", new Figure { Model = "paladin", Size = 7.3f, Clips = Heavy, Far = true } },
            { "Champions/priest", new Figure { Model = "priest", Size = 6.8f, Clips = Staff } },
            { "Champions/rogue", new Figure { Model = "rogue", Size = 6.9f, Clips = Sword } },
            { "Champions/seer", new Figure { Model = "seer", Size = 6.8f, Clips = Staff } },
            { "Champions/smith", new Figure { Model = "smith", Size = 7.1f, Clips = Heavy } },
            { "Champions/warden", new Figure { Model = "warden", Size = 7.5f, Clips = Heavy, Far = true } },
            { "Champions/harper", new Figure { Model = "harper", Size = 7.0f, Clips = Bow, Near = false, Far = true } },
            { "Champions/briar", new Figure { Model = "briar", Size = 7.0f, Clips = Sword } },
            { "Champions/captain", new Figure { Model = "captain", Size = 7.2f, Clips = Sword } },
            { "Champions/maestro", new Figure { Model = "maestro", Size = 7.1f, Clips = Staff } },
            { "Champions/witch", new Figure { Model = "witch", Size = 6.8f, Clips = Staff } },
            { "Enemies/slime", new Figure { Model = "slime", Size = 6.2f, Kind = Body.Jelly } },
            { "Enemies/imp", new Figure { Model = "imp", Size = 6.6f, Clips = Heavy } },
            { "Enemies/wolf", new Figure { Model = "wolf", Size = 6.9f, Clips = Beast, Kind = Body.Beast, Falls = false } },
            { "Enemies/golem", new Figure { Model = "golem", Size = 7.6f, Clips = Fists, Near = false } },
            { "Enemies/wraith", new Figure { Model = "wraith", Size = 6.7f, Clips = Heavy, Falls = false, Flies = true } },
            { "Enemies/beetle", new Figure { Model = "beetle", Size = 7.4f, Clips = Spider, Kind = Body.Spider } },
            { "Enemies/knight", new Figure { Model = "knight", Size = 7.0f, Clips = Sword, Far = true } },
            { "Enemies/shaman", new Figure { Model = "shaman", Size = 6.6f, Clips = Staff } },
            { "Enemies/boss_ember", new Figure { Model = "boss_ember", Size = 7.5f, Clips = Heavy } },
            { "Enemies/boss_frost", new Figure { Model = "boss_frost", Size = 7.1f, Clips = Staff } },
            { "Enemies/boss_storm", new Figure { Model = "boss_storm", Size = 7.4f, Clips = Sword } },
            { "Enemies/boss_gale", new Figure { Model = "boss_gale", Size = 6.6f, Kind = Body.Serpent, Falls = false } },
            { "Enemies/boss_quarry", new Figure { Model = "boss_quarry", Size = 7.2f, Clips = Fists, Near = false } },
            { "Enemies/boss_tide", new Figure { Model = "boss_tide", Size = 7.0f, Clips = Staff } },
            { "Enemies/boss_sun", new Figure { Model = "boss_sun", Size = 7.6f, Clips = Sword } },
            { "Enemies/boss_umbra", new Figure { Model = "boss_umbra", Size = 7.6f, Clips = Fists, Near = false } },
            { "Enemies/boss_chimera", new Figure { Model = "boss_chimera", Size = 7.6f, Clips = Fists, Near = false } },
            { "Enemies/boss_void", new Figure { Model = "boss_void", Size = 7.6f, Clips = Heavy } },
        };

        // An unknown or missing drawing falls back to the imp, so a broken file never stops a fight.
        // A skin moves like the plain figure and only has another drawing.
        public static Figure Of(string path, int skin = 0)
        {
            string key = path + Core.Skins.Suffix(skin);
            if (skin > 0 && !All.ContainsKey(key) && All.TryGetValue(path, out var plain)) { var other = (Figure)plain.MemberwiseClone(); other.Model += Core.Skins.Suffix(skin); other.Rig = Rig.Of(other.Model); if (other.Rig != null) All[key] = other; else Debug.LogError("XH_MISSING skin " + key); }
            if (skin > 0 && All.ContainsKey(key)) path = key;
            if (All.TryGetValue(path, out var f) && (f.Rig ?? (f.Rig = Rig.Of(f.Model))) != null) return f;
            Debug.LogError("XH_MISSING figure " + path);
            f = All["Enemies/imp"]; f.Rig = Rig.Of(f.Model); return f;
        }
    }
}

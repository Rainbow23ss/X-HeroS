using System.Collections.Generic;
using UnityEngine;
using XHeroS.App;

namespace XHeroS.Battle
{
    // The place: painted sheets one behind the other (Resources/Scenes/<name>_<layer>), so the picture gets depth when the eye moves.
    // Every sheet is drawn for the resting camera and scaled up by its distance; at rest they fit together exactly.
    public class Scenery : MonoBehaviour
    {
        public const float Wide = 24, High = 12; // what a sheet covers, in units of the battle plane
        struct Sheet { public string Name; public float Z, Drift, Sway, Pulse, Add; public int Order; }
        static readonly Sheet[] Sheets =
        {
            new Sheet { Name = "sky", Z = 80, Order = 0 }, new Sheet { Name = "cloud", Z = 60, Order = 1, Drift = 0.0035f }, new Sheet { Name = "far", Z = 36, Order = 2 }, new Sheet { Name = "mid", Z = 15, Order = 3 },
            new Sheet { Name = "glow", Z = 14.8f, Order = 4, Pulse = 0.22f, Add = 1 }, new Sheet { Name = "ground", Z = 4, Order = 5 }, new Sheet { Name = "front", Z = -4.5f, Order = 5600, Sway = 0.0022f },
        };

        readonly List<Material> mats = new List<Material>();
        static Mesh quad;

        public static Scenery Build(string name, Transform parent)
        {
            var s = new GameObject("scenery").AddComponent<Scenery>(); s.transform.SetParent(parent, false);
            foreach (var l in Sheets) { var t = Resources.Load<Texture2D>("Scenes/" + name + "_" + l.Name); if (t != null) s.Hang(l, t, Vector2.zero, new Vector2(Wide, High)); else if (l.Name == "sky" || l.Name == "ground") Debug.LogError("XH_MISSING scene " + name + "_" + l.Name); }
            Shader.SetGlobalColor("_XHAir", Palette.Air(name));
            return s;
        }

        void Hang(Sheet l, Texture2D t, Vector2 at, Vector2 size)
        {
            if (quad == null) { quad = new Mesh { vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } }; quad.RecalculateBounds(); }
            var g = new GameObject(l.Name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(transform, false); g.GetComponent<MeshFilter>().sharedMesh = quad;
            var m = new Material(Resources.Load<Shader>("Shaders/Layer")) { mainTexture = t }; m.SetFloat("_Drift", l.Drift); m.SetFloat("_Sway", l.Sway); m.SetFloat("_Pulse", l.Pulse); m.SetFloat("_Add", l.Add); mats.Add(m);
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.sortingOrder = l.Order; float k = (Stage.Distance + l.Z) / Stage.Distance;
            g.transform.position = new Vector3(at.x * k, Stage.Eye + (at.y - Stage.Eye) * k, l.Z); g.transform.localScale = new Vector3(size.x * k, size.y * k, 1);
        }

        // Dark for the great blows, so only the figures and the magic shine.
        public void Dim(float dark) { float g = 1 - dark * 0.78f; foreach (var m in mats) m.color = new Color(g, g, g * (1 - dark * 0.05f) + dark * 0.05f); }

        // A round window of glass to stand on.
        public void Pedestal(float x, float y) { var t = Resources.Load<Texture2D>("Scenes/pedestal"); if (t != null) Hang(new Sheet { Name = "pedestal", Z = 0.05f, Order = 940 }, t, new Vector2(x, y - 0.62f), new Vector2(5.6f, 5.6f * t.height / t.width)); }

        void OnDestroy() { foreach (var m in mats) Destroy(m); }
    }
}

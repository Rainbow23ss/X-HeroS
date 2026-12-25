using UnityEngine;
using XHeroS.App;
using XHeroS.Core;

namespace XHeroS.Battle
{
    // The drawn world of a fight or of a menu page: camera, scenery, figures and effects.
    // The plane z = 0 is the battle plane: 19.2 x 10.8 units of it fill the picture exactly, as the interface expects (1 unit = 100 px).
    public class Stage : MonoBehaviour
    {
        public const float Ground = -3.05f, Eye = 0.7f, Distance = 19;
        public Fx Fx { get; private set; }
        public Scenery Scenery { get; private set; }
        Post post;
        float shake, zoom = 1, zoomTarget = 1, darkTarget, dark, motes, clock;
        Vector2 focus, focusTarget, glance;
        Color mote;

        public static Stage Create(string background, Element mood)
        {
            var s = new GameObject("Stage").AddComponent<Stage>();
            QualitySettings.shadows = ShadowQuality.Disable; QualitySettings.antiAliasing = 0; QualitySettings.pixelLightCount = 0;
            var cam = Boot.Cam;
            cam.orthographic = false; cam.fieldOfView = 32; cam.nearClipPlane = 1; cam.farClipPlane = 260; cam.allowHDR = true; cam.allowMSAA = false;
            cam.renderingPath = RenderingPath.Forward; cam.transform.rotation = Quaternion.identity;
            s.post = cam.GetComponent<Post>(); if (s.post == null) s.post = cam.gameObject.AddComponent<Post>();
            s.post.enabled = true;
            s.Scenery = Scenery.Build(background, s.transform);
            s.mote = Palette.Alpha(Palette.Of(mood), 0.5f);
            s.Fx = new GameObject("Fx").AddComponent<Fx>();
            s.Fx.transform.SetParent(s.transform, false);
            s.View(Vector2.zero, 1);
            return s;
        }

        public void Shake(float amount) { if (Settings.Shake) shake = Mathf.Max(shake, amount); }
        public void Darken(float a) => darkTarget = a;
        public void Zoom(float z, Vector2 at) { zoomTarget = z; focusTarget = at; }

        // Where the resting camera sees a point of the scene, on the battle plane.
        public static Vector2 Flat(Vector3 p)
        {
            float k = Distance / Mathf.Max(1, Distance + p.z);
            return new Vector2(p.x * k, Eye + (p.y - Eye) * k);
        }

        // The point of the battle plane under a screen position.
        public static Vector2 Under(Vector2 screen)
        {
            var c = Boot.Cam; Vector3 p = c.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -c.transform.position.z));
            return p;
        }

        void Update()
        {
            motes += Time.deltaTime * 3;
            while (motes > 1)
            {
                motes--;
                float size = Random.Range(0.05f, 0.13f);
                var b = Fx.Add("circle_05", new Vector2(Random.Range(-9.6f, 9.6f), Random.Range(-3.2f, 3)), mote, Random.Range(3f, 6), size * 2, size, true, 940);
                b.V(Random.Range(-0.25f, 0.25f), Random.Range(0.08f, 0.4f)); b.FadeIn = 0.3f;
            }
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime, k = 1 - Mathf.Exp(-7 * dt);
            zoom = Mathf.Lerp(zoom, zoomTarget, k);
            focus = Vector2.Lerp(focus, focusTarget, k);
            shake = Mathf.MoveTowards(shake, 0, dt * (0.5f + shake * 5));
            dark = Mathf.MoveTowards(dark, darkTarget, dt * 3);
            Scenery.Dim(dark);
            var at = focus * (1 - 1 / zoom) + Random.insideUnitCircle * shake * 0.8f;
            // The eye wanders a little and follows the pointer; the battle plane stands still, everything behind and before it slides.
            clock += dt; var mouse = new Vector2(Mathf.Clamp01(Input.mousePosition.x / Mathf.Max(1, Screen.width)) - 0.5f, 0);
            glance = Vector2.Lerp(glance, new Vector2(mouse.x * 0.9f + Mathf.Sin(clock * 0.21f) * 0.22f, Mathf.Sin(clock * 0.17f) * 0.08f), 1 - Mathf.Exp(-2 * dt));
            View(at, zoom);
        }

        // Points the camera at a part of the battle plane.
        void View(Vector2 at, float zoom)
        {
            // Same rule as the canvas: 19.2 x 10.8 units always fit; on other screens more of the scene is visible.
            var cam = Boot.Cam;
            float aspect = cam.aspect, half = 5.4f * Mathf.Max(1, 16f / 9 / aspect) / zoom;
            // The eye stays above the picture's middle, so the ground is seen from slightly above without tilting anything.
            var eye = new Vector3(at.x * 0.8f + glance.x, at.y + (Eye - at.y) / Mathf.Lerp(1, zoom, 0.5f) + glance.y, -Distance);
            cam.transform.position = eye;
            float n = cam.nearClipPlane, s = n / Distance;
            cam.projectionMatrix = Matrix4x4.Frustum((at.x - half * aspect - eye.x) * s, (at.x + half * aspect - eye.x) * s, (at.y - half - eye.y) * s, (at.y + half - eye.y) * s, n, cam.farClipPlane);
        }

        void OnDestroy()
        {
            if (Boot.Cam == null) return;
            Boot.Cam.ResetProjectionMatrix();
            if (post != null) post.enabled = false;
        }
    }

    // The live figures behind see-through menu pages.
    static class ShowcaseView
    {
        static Stage stage;
        static string shown;
        static readonly System.Collections.Generic.List<Puppet> figures = new System.Collections.Generic.List<Puppet>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { Showcase.OnShow = Show; Showcase.OnHide = Hide; }

        static void Show(string background, Element mood, Stand[] who)
        {
            // Another figure on the same spot does not build the whole place again.
            string key = background; foreach (var w in who) key += "|" + w.X + "|" + w.Lower;
            if (stage == null || key != shown) { Hide(); stage = Stage.Create(background, mood); shown = key; if (who.Length == 1) stage.Scenery.Pedestal(who[0].X, Stage.Ground - who[0].Lower); }
            foreach (var f in figures) if (f != null) Object.DestroyImmediate(f.gameObject);
            figures.Clear();
            foreach (var w in who)
            {
                var c = Palette.Of(w.Element); var p = Puppet.Create(w.Who.Figure, stage.transform, w.FacesLeft ? -1 : 1, c, Color.Lerp(c, Palette.Bone, 0.25f), w.Skin);
                p.transform.localScale = Vector3.one * 0.86f * w.Scale; p.transform.position = new Vector3(w.X, Stage.Ground - w.Lower); figures.Add(p);
            }
        }

        static void Hide()
        {
            if (stage != null) Object.DestroyImmediate(stage.gameObject);
            stage = null; figures.Clear();
        }
    }
}

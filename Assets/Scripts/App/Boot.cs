using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace XHeroS.App
{
    // The scene is empty: camera, canvas, input and sound are created here.
    public static class Boot
    {
        public static Camera Cam { get; private set; }
        public static GameObject Host { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            Application.targetFrameRate = 60;
            var host = new GameObject("App");
            Object.DontDestroyOnLoad(host); Host = host;

            Cam = new GameObject("Camera", typeof(AudioListener)).AddComponent<Camera>();
            Cam.transform.SetParent(host.transform);
            Cam.transform.position = new Vector3(0, 0, -10);
            Cam.orthographic = true;
            Cam.orthographicSize = 5.4f; // 1080 px at 100 px per unit
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Palette.Ink;

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            es.transform.SetParent(host.transform);
            es.GetComponent<EventSystem>().sendNavigationEvents = false;

            var canvas = new GameObject("Canvas", typeof(RectTransform)).AddComponent<Canvas>();
            canvas.transform.SetParent(host.transform);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            Sound.Init(host);
            Router.Init(canvas);
            bool tour = Tour.TryStart(host);
            XHeroS.Core.Lang.Turkish = Settings.Turkish;
            Pointer.Init(host);
            if (!tour) Router.Go("menu");
        }
    }
}

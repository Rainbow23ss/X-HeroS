using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace XHeroS.App
{
    // A full-screen page. Built under its own stretched RectTransform and destroyed when the player leaves it.
    public abstract class Page : MonoBehaviour
    {
        public RectTransform Root => (RectTransform)transform;
        public abstract void Open(object arg);
        // Return true when the page handled Escape itself.
        public virtual bool Back() => false;
    }

    // Meta and Battle register pages by name and never reference each other.
    public class Router : MonoBehaviour
    {
        static Router I;
        static readonly Dictionary<string, Type> pages = new Dictionary<string, Type>();
        Page current;
        Image fade;
        RectTransform pageLayer, modalLayer;
        bool busy;

        public static string CurrentName { get; private set; } = "";
        public static bool Busy => I != null && I.busy;
        // Dialogs live here, above pages. The fight must hold still while one is open.
        public static RectTransform Modals => I.modalLayer;
        public static bool ModalOpen => I != null && I.modalLayer.childCount > 0;

        public static void Register<T>(string name) where T : Page => pages[name] = typeof(T);

        public static void Init(Canvas canvas)
        {
            I = canvas.gameObject.AddComponent<Router>();
            I.pageLayer = UI.Node("Pages", canvas.transform).Fill();
            I.modalLayer = UI.Node("Modals", canvas.transform).Fill();
            I.fade = UI.Box("Fade", canvas.transform, Palette.Ink);
            I.fade.rectTransform.Fill();
            I.fade.raycastTarget = false;
        }

        public static void Go(string name, object arg = null)
        {
            if (I.busy) return;
            if (!pages.TryGetValue(name, out var type)) { Debug.LogError("XH_NO_PAGE " + name); return; }
            I.busy = true;
            I.fade.raycastTarget = true;
            Tween.Run(I, I.current == null ? 0.01f : 0.18f, t => I.SetFade(t), null, true, () => I.Swap(name, type, arg));
        }

        void Swap(string name, Type type, object arg)
        {
            for (int i = modalLayer.childCount - 1; i >= 0; i--) DestroyImmediate(modalLayer.GetChild(i).gameObject);
            if (current != null) DestroyImmediate(current.gameObject);
            Time.timeScale = 1; Hint.Hide();
            Showcase.Hide();
            var node = UI.Node(name, pageLayer).Fill();
            current = (Page)node.gameObject.AddComponent(type);
            CurrentName = name;
            try { current.Open(arg); }
            catch (Exception e) { Debug.LogException(e); }
            Tween.Run(this, 0.25f, t => SetFade(1 - t), null, true, () => { busy = false; fade.raycastTarget = false; });
        }

        void SetFade(float a) => fade.color = Palette.Alpha(Palette.Ink, a);

        void Update()
        {
            if (busy || current == null || !Input.GetKeyDown(KeyCode.Escape)) return;
            if (ModalOpen)
            {
                Sound.Play("ui_back");
                Destroy(modalLayer.GetChild(modalLayer.childCount - 1).gameObject);
            }
            else current.Back();
        }
    }
}

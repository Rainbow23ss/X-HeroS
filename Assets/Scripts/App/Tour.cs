using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace XHeroS.App
{
    // Self-check for the finished exe: X-HeroS.exe -xhtour <folder> [-xhonly <text>]
    // Runs every registered step, saves a picture per Shot, logs XH_TOUR lines and quits. Never runs in normal play.
    public class Tour : MonoBehaviour
    {
        static readonly List<KeyValuePair<string, Func<IEnumerator>>> steps = new List<KeyValuePair<string, Func<IEnumerator>>>();
        static string folder;
        int errors;

        public static string Folder => folder;
        public static bool Active => folder != null;
        public static void Add(string name, Func<IEnumerator> step) => steps.Add(new KeyValuePair<string, Func<IEnumerator>>(name, step));

        public static bool TryStart(GameObject host)
        {
            folder = Arg("-xhtour");
            if (folder == null) return false;
            Directory.CreateDirectory(folder);
            AudioListener.volume = 0; // a self-check is always silent: somebody is working at this computer
            host.AddComponent<Tour>();
            return true;
        }

        public static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }

        public static IEnumerator Go(string page, object arg = null, float settle = 0.8f)
        {
            while (Router.Busy) yield return null;
            Router.Go(page, arg);
            while (Router.Busy) yield return null;
            yield return new WaitForSecondsRealtime(settle);
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += (m, s, type) => { if (type == LogType.Exception || type == LogType.Error) errors++; };
            string only = Arg("-xhonly");
            foreach (var step in steps)
            {
                if (only != null && !step.Key.Contains(only)) continue;
                int before = errors;
                yield return StartCoroutine(step.Value());
                Debug.Log("XH_TOUR " + step.Key + (errors == before ? " ok" : " ERRORS=" + (errors - before)));
            }
            int heard = 0; foreach (var a in FindObjectsByType<AudioSource>()) if (a.isPlaying) heard++;
            Debug.Log("XH_MUTED volume=" + AudioListener.volume + " playing=" + heard);
            if (heard > 0) errors++;
            Debug.Log("XH_TOUR_DONE errors=" + errors);
            Application.Quit(errors == 0 ? 0 : 1);
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }
    }
}

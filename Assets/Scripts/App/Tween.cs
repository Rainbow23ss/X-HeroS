using System;
using System.Collections;
using UnityEngine;

namespace XHeroS.App
{
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float InCubic(float t) => t * t * t;
        public static float OutCubic(float t) { t = 1 - t; return 1 - t * t * t; }
        public static float InOut(float t) => t * t * (3 - 2 * t);
        public static float OutBack(float t) { t -= 1; return 1 + 2.70158f * t * t * t + 1.70158f * t * t; }
        public static float OutElastic(float t) =>
            t <= 0 ? 0 : t >= 1 ? 1 : Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;
    }

    public static class Tween
    {
        // Unscaled by default so menus keep moving while the fight is paused or in hit-stop.
        // Stops quietly when the owner dies first.
        public static Coroutine Run(MonoBehaviour owner, float seconds, Action<float> apply,
            Func<float, float> ease = null, bool unscaled = true, Action done = null)
        {
            if (owner == null || !owner.isActiveAndEnabled) { apply(1); done?.Invoke(); return null; }
            return owner.StartCoroutine(Routine(seconds, apply, ease ?? Ease.OutCubic, unscaled, done));
        }

        public static IEnumerator Routine(float seconds, Action<float> apply, Func<float, float> ease,
            bool unscaled = true, Action done = null)
        {
            for (float t = 0; t < seconds; t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime)
            {
                apply(ease(t / seconds));
                yield return null;
            }
            apply(1);
            done?.Invoke();
        }
    }
}

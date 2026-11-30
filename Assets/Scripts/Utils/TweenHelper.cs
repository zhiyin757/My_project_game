using System.Collections;
using UnityEngine;

namespace BoardGame.Utils
{
    /// <summary>
    /// Coroutine-based tween utility for scale animations. DoTween replacement.
    /// </summary>
    public class TweenHelper : MonoBehaviour
    {
        private static TweenHelper s_Instance;

        public static TweenHelper Instance
        {
            get
            {
                if (s_Instance == null)
                {
                    var go = new GameObject("[TweenHelper]");
                    s_Instance = go.AddComponent<TweenHelper>();
                    DontDestroyOnLoad(go);
                }
                return s_Instance;
            }
        }

        public Coroutine ScaleAppear(Transform target, float duration, EaseType ease = EaseType.OutBack)
        {
            Vector3 defaultScale = target.localScale;
            target.localScale = Vector3.zero;
            return StartCoroutine(ScaleRoutine(target, Vector3.zero, defaultScale, duration, ease));
        }

        public Coroutine ScaleAppear(Transform target, Vector3 targetScale, float duration, EaseType ease = EaseType.OutBack)
        {
            return StartCoroutine(ScaleRoutine(target, target.localScale, targetScale, duration, ease));
        }

        public Coroutine ScaleDisappear(Transform target, float duration, EaseType ease = EaseType.InQuad)
        {
            return StartCoroutine(ScaleRoutine(target, target.localScale, Vector3.zero, duration, ease));
        }

        public Coroutine PunchScale(Transform target, float duration)
        {
            return StartCoroutine(PunchRoutine(target, duration));
        }

        private IEnumerator PunchRoutine(Transform target, float duration)
        {
            if (target == null) yield break;

            Vector3 original = target.localScale;
            Vector3 punched = original * 1.3f;
            float half = duration / 2f;

            float elapsed = 0f;
            while (elapsed < half)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                target.localScale = Vector3.Lerp(original, punched, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < half)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                target.localScale = Vector3.Lerp(punched, original, t);
                yield return null;
            }

            if (target != null)
                target.localScale = original;
        }

        private IEnumerator ScaleRoutine(Transform target, Vector3 from, Vector3 to, float duration, EaseType ease)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (target == null) yield break;

                elapsed += Time.deltaTime;
                float t = Ease.Evaluate(ease, Mathf.Clamp01(elapsed / duration));
                target.localScale = Vector3.LerpUnclamped(from, to, t);
                yield return null;
            }

            if (target != null)
                target.localScale = to;
        }
    }
}
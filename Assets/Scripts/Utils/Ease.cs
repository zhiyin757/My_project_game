using UnityEngine;

namespace BoardGame.Utils
{
    public enum EaseType
    {
        Linear,
        InQuad,
        OutBack,
        InCirc,
        InSine
    }

    /// <summary>
    /// Easing functions for animation interpolation.
    /// </summary>
    public static class Ease
    {
        public static float Evaluate(EaseType type, float t)
        {
            return type switch
            {
                EaseType.Linear  => t,
                EaseType.InQuad  => t * t,
                EaseType.OutBack => OutBack(t),
                EaseType.InCirc  => 1f - Mathf.Sqrt(1f - t * t),
                EaseType.InSine  => 1f - Mathf.Cos(t * Mathf.PI / 2f),
                _                => t
            };
        }

        private static float OutBack(float t)
        {
            const float c = 1.70158f;
            return 1f + (c + 1f) * Mathf.Pow(t - 1f, 3f) + c * Mathf.Pow(t - 1f, 2f);
        }
    }
}
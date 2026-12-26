using System.Collections;
using UnityEngine;

// The movements the notice board, the notebook and the packing screen share. Unscaled, because the game is paused at night.
public static class PanelMotion
{
    public static IEnumerator Slide(RectTransform target, Vector2 from, Vector2 to, float duration = 0.4f)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
        {
            target.anchoredPosition = Vector2.Lerp(from, to, 1f - Mathf.Pow(1f - t, 3f));
            yield return null;
        }
        target.anchoredPosition = to;
    }

    // Grows from nothing, a bit too far, and settles
    public static IEnumerator Pop(Transform target, float delay = 0f, float duration = 0.35f)
    {
        target.localScale = Vector3.zero;
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
        {
            float back = t - 1f;
            target.localScale = Vector3.one * (1f + 2.7f * back * back * back + 1.7f * back * back);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    public static IEnumerator Shake(RectTransform target, float strength = 14f)
    {
        Vector2 start = target.anchoredPosition;
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            target.anchoredPosition = start + Vector2.right * Mathf.Sin(t * 45f) * strength * (1f - t / 0.35f);
            yield return null;
        }
        target.anchoredPosition = start;
    }
}

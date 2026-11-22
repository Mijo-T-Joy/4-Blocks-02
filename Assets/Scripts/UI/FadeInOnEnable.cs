using System.Collections;
using UnityEngine;

/// <summary>
/// Fades in a CanvasGroup alpha from 0 to 1 when the GameObject is enabled.
/// </summary>
public class FadeInOnEnable : MonoBehaviour
{
    [Tooltip("Target CanvasGroup to fade in. Defaults to self if not assigned.")]
    public CanvasGroup target;

    [Tooltip("Duration of the fade in seconds.")]
    public float duration = 0.5f;

    private void OnEnable()
    {
        if (target == null) target = GetComponent<CanvasGroup>();
        if (target != null && Application.isPlaying)
        {
            target.alpha = 0f;
            StartCoroutine(FadeIn());
        }
    }

    private IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            target.alpha = Mathf.Lerp(0f, 1f, t / duration);
            yield return null;
        }
        target.alpha = 1f;
    }
}


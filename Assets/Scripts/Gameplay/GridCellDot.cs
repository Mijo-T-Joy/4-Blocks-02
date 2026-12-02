using System.Collections;
using UnityEngine;

/// <summary>
/// Controls the breathing animation for a single grid cell dot sprite.
/// 
/// BEHAVIOR:
///   When a sliding block passes above this dot:
///   1. Compresses / shrinks down quickly (simulating pressure from the block)
///   2. Springs back up with a subtle bounce / overshoot
///   3. Rests back at its original scale
/// </summary>
public class GridCellDot : MonoBehaviour
{
    // ──────────────────────────────────────────────
    //  INSPECTOR SETTINGS
    // ──────────────────────────────────────────────

    [Header("Breathing Animation")]
    [Tooltip("Optional child dot transforms to animate in-place. If empty, animates this transform.")]
    public Transform[] childDots;

    [Tooltip("Target scale multiplier when fully compressed by a block (e.g. 0.25 = 25% of original size)")]
    [Range(0.05f, 0.8f)]
    public float shrinkScale = 0.25f;

    [Tooltip("Duration to shrink down when the block moves above it (seconds)")]
    public float shrinkDuration = 0.08f;

    [Tooltip("Duration to bounce back to original size (seconds)")]
    public float recoverDuration = 0.22f;

    [Tooltip("Slight overshoot multiplier when restoring (e.g. 1.12 = 112% before settling)")]
    public float overshoot = 1.12f;

    // ──────────────────────────────────────────────
    //  PRIVATE STATE
    // ──────────────────────────────────────────────

    private Vector3 originalScale = Vector3.one;
    private bool hasCustomOriginalScale = false;
    private Coroutine breatheCoroutine;

    // ──────────────────────────────────────────────
    //  UNITY LIFECYCLE
    // ──────────────────────────────────────────────

    private void Awake()
    {
        // If childDots were already assigned before Awake (e.g. in prefab), capture their scale
        if (!hasCustomOriginalScale)
        {
            CaptureOriginalScale();
        }
    }

    private void Start()
    {
        if (!hasCustomOriginalScale)
        {
            CaptureOriginalScale();
        }
    }

    // ──────────────────────────────────────────────
    //  PUBLIC METHODS
    // ──────────────────────────────────────────────

    /// <summary>
    /// Explicitly initializes child dots and their rest scale.
    /// Prevents premature default scale caching during AddComponent.
    /// </summary>
    public void SetChildDots(Transform[] dots, float baseScale)
    {
        childDots = dots;
        originalScale = Vector3.one * baseScale;
        hasCustomOriginalScale = true;
    }

    private void CaptureOriginalScale()
    {
        if (childDots != null && childDots.Length > 0 && childDots[0] != null)
        {
            originalScale = childDots[0].localScale;
            hasCustomOriginalScale = true;
        }
        else
        {
            originalScale = transform.localScale;
        }
    }

    /// <summary>
    /// Triggers the shrink-and-recover breathing animation.
    /// Safe to call multiple times (cancels any in-progress animation).
    /// </summary>
    public void TriggerBreathe()
    {
        if (!gameObject.activeInHierarchy) return;

        // Safety check: if childDots have a different base scale, ensure originalScale is matched
        if (!hasCustomOriginalScale && childDots != null && childDots.Length > 0 && childDots[0] != null)
        {
            CaptureOriginalScale();
        }

        if (breatheCoroutine != null)
        {
            StopCoroutine(breatheCoroutine);
        }
        breatheCoroutine = StartCoroutine(BreatheRoutine());
    }

    /// <summary>
    /// Instantly restores the dot to its original scale.
    /// Used on reset, undo, or level cleanup.
    /// </summary>
    public void ResetToOriginal()
    {
        if (breatheCoroutine != null)
        {
            StopCoroutine(breatheCoroutine);
            breatheCoroutine = null;
        }
        ApplyScale(originalScale);
    }

    private void ApplyScale(Vector3 scale)
    {
        if (childDots != null && childDots.Length > 0)
        {
            for (int i = 0; i < childDots.Length; i++)
            {
                if (childDots[i] != null)
                {
                    childDots[i].localScale = scale;
                }
            }
        }
        else
        {
            transform.localScale = scale;
        }
    }

    // ──────────────────────────────────────────────
    //  COROUTINES
    // ──────────────────────────────────────────────

    private IEnumerator BreatheRoutine()
    {
        Vector3 targetShrink = originalScale * shrinkScale;
        Vector3 overshootScale = originalScale * overshoot;

        // 1. Quick shrink down as the block passes over
        float elapsed = 0f;
        while (elapsed < shrinkDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / shrinkDuration);
            // Ease-out quad for snappy compression
            float factor = 1f - (1f - t) * (1f - t);
            Vector3 current = Vector3.Lerp(originalScale, targetShrink, factor);
            ApplyScale(current);
            yield return null;
        }

        // 2. Spring back with subtle elastic overshoot
        elapsed = 0f;
        while (elapsed < recoverDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / recoverDuration);

            Vector3 current;
            if (t < 0.6f)
            {
                // Rebound from shrink to overshoot
                float subT = t / 0.6f;
                current = Vector3.Lerp(targetShrink, overshootScale, Mathf.SmoothStep(0f, 1f, subT));
            }
            else
            {
                // Settle from overshoot back to original rest scale
                float subT = (t - 0.6f) / 0.4f;
                current = Vector3.Lerp(overshootScale, originalScale, Mathf.SmoothStep(0f, 1f, subT));
            }

            ApplyScale(current);
            yield return null;
        }

        ApplyScale(originalScale);
        breatheCoroutine = null;
    }
}

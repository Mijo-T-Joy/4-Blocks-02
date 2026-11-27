using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Adapts the orthographic camera so the puzzle grid is always fully visible
/// on any device aspect ratio (phones, tablets, desktops).
/// 
/// Strategy for PORTRAIT game:
///   - Lock the horizontal width (what the player always sees left-to-right)
///   - Taller screens (modern phones 19.5:9) see more above/below
///   - Slightly wider screens (iPad 3:4) zoom out a bit to keep full width
///   - VERY wide screens (Windows landscape) use PILLARBOXING (black bars on sides)
///     instead of zooming out too far
/// 
/// Attach to the Main Camera. Set Projection to Orthographic.
/// </summary>
[ExecuteAlways]
public class CameraScaler : MonoBehaviour
{
    [Header("Reference Resolution (Portrait)")]
    [Tooltip("Reference width in pixels (portrait mode)")]
    public float referenceWidth = 1080f;

    [Tooltip("Reference height in pixels (portrait mode)")]
    public float referenceHeight = 1920f;

    [Tooltip("Orthographic size at reference resolution = refHeight / (2 * PPU)")]
    public float referenceOrthographicSize = 9.6f;

    [Header("Pillarbox Settings")]
    [Tooltip("Maximum aspect ratio before pillarboxing kicks in. " +
             "0.75 = iPad (3:4). Screens wider than this get black bars on the sides.")]
    public float maxAspectBeforePillarbox = 0.85f;

    [Header("Gradient Background")]
    [Tooltip("Enable procedural 2-color gradient background behind gameplay.")]
    public bool useGradientBackground = true;

    [Tooltip("Top color of the gradient background.")]
    public Color gradientTopColor = new Color(0.14f, 0.20f, 0.31f, 1f);

    [Tooltip("Bottom color of the gradient background.")]
    public Color gradientBottomColor = new Color(0.05f, 0.08f, 0.13f, 1f);

    [Header("Background & Border Matching")]
    [Tooltip("Optional background sprite renderer to scale and match camera bounds. Automatically finds 'Background' if unassigned.")]
    public SpriteRenderer backgroundRenderer;

    [Tooltip("If true, CameraScaler will force the camera background color to borderColor. Set false to use your own camera color or Canvas Backdrop gradient.")]
    public bool overrideCameraColor = false;

    [Tooltip("Color applied to the camera background and outer border margin if overrideCameraColor is true.")]
    public Color borderColor = new Color(0.1f, 0.12f, 0.18f, 1f);

    private Camera cam;
    private float lastAspect;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (backgroundRenderer == null)
        {
            GameObject bgObj = GameObject.Find("Background");
            if (bgObj != null)
            {
                backgroundRenderer = bgObj.GetComponent<SpriteRenderer>();
            }
        }

        AdjustCamera();
        ApplyGradientSettings();
    }

    void OnEnable()
    {
        AdjustCamera();
        ApplyGradientSettings();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        AdjustCamera();
        ApplyGradientSettings();
    }
#endif

    void Update()
    {
        if (Screen.height <= 0 || Screen.width <= 0) return;

        // Recalculate if aspect ratio changes (e.g., window resize on PC)
        float currentAspect = (float)Screen.width / Screen.height;
        if (!Mathf.Approximately(currentAspect, lastAspect))
        {
            AdjustCamera();
        }
    }

    void AdjustCamera()
    {
        if (Screen.height <= 0 || Screen.width <= 0) return;
        if (referenceHeight <= 0f || referenceWidth <= 0f) return;

        if (cam == null) cam = GetComponent<Camera>();
        if (cam != null && overrideCameraColor)
        {
            cam.backgroundColor = borderColor;
        }

        ApplyGradientSettings();

        float referenceAspect = referenceWidth / referenceHeight; // 0.5625 for 9:16
        float currentAspect = (float)Screen.width / Screen.height;
        if (float.IsNaN(currentAspect) || float.IsInfinity(currentAspect) || currentAspect <= 0f) return;
        lastAspect = currentAspect;

        if (currentAspect <= referenceAspect)
        {
            // Narrower or same as reference (tall phones like 9:19.5)
            // Keep ortho size, player sees more vertically
            cam.orthographicSize = referenceOrthographicSize;
            cam.rect = new Rect(0, 0, 1, 1); // Full screen, no bars
        }
        else if (currentAspect <= maxAspectBeforePillarbox)
        {
            // Slightly wider (e.g., iPad 3:4 = 0.75)
            // Zoom out a bit to keep the full width visible
            cam.orthographicSize = referenceOrthographicSize *
                                   (currentAspect / referenceAspect);
            cam.rect = new Rect(0, 0, 1, 1); // Full screen, no bars
        }
        else
        {
            // MUCH wider than reference (e.g., Windows landscape 16:9 = 1.78)
            // Use pillarboxing: cap the zoom, add black bars on sides
            cam.orthographicSize = referenceOrthographicSize *
                                   (maxAspectBeforePillarbox / referenceAspect);

            // Calculate how wide the game viewport should be
            float targetAspect = maxAspectBeforePillarbox;
            float viewportWidth = targetAspect / currentAspect;
            float offsetX = (1f - viewportWidth) / 2f;

            cam.rect = new Rect(offsetX, 0, viewportWidth, 1);
        }

        // Scale background sprite to seamlessly cover camera view on any device
        if (backgroundRenderer != null && backgroundRenderer.sprite != null && cam != null)
        {
            float camHeight = 2f * cam.orthographicSize;
            float camWidth = camHeight * cam.aspect;

            Vector2 spriteSize = backgroundRenderer.sprite.rect.size / backgroundRenderer.sprite.pixelsPerUnit;
            if (spriteSize.x > 0 && spriteSize.y > 0 && !float.IsNaN(camWidth) && !float.IsInfinity(camWidth) && camWidth > 0f)
            {
                float scaleX = camWidth / spriteSize.x;
                float scaleY = camHeight / spriteSize.y;
                float scale = Mathf.Max(scaleX, scaleY);
                if (!float.IsNaN(scale) && !float.IsInfinity(scale) && scale > 0f)
                {
                    backgroundRenderer.transform.localScale = new Vector3(scale, scale, 1f);
                    backgroundRenderer.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
                }
            }
        }
    }

    /// <summary>
    /// Configures the procedural gradient background on BGCanvas directly from the camera settings.
    /// Guarantees that Backdrop is at Z = 0, stretched full-screen, and rendered behind gameplay (-10).
    /// </summary>
    public void ApplyGradientSettings()
    {
        if (!useGradientBackground) return;

        GameObject bgCanvasObj = GameObject.Find("BGCanvas");
        if (bgCanvasObj == null)
        {
            bgCanvasObj = new GameObject("BGCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        }

        if (!bgCanvasObj.activeSelf)
        {
            bgCanvasObj.SetActive(true);
        }

        Canvas bgCanvas = bgCanvasObj.GetComponent<Canvas>();
        if (bgCanvas == null) bgCanvas = bgCanvasObj.AddComponent<Canvas>();
        bgCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        bgCanvas.worldCamera = cam != null ? cam : GetComponent<Camera>();
        bgCanvas.planeDistance = 100f;
        bgCanvas.sortingOrder = -10;

        CanvasScaler cs = bgCanvasObj.GetComponent<CanvasScaler>();
        if (cs == null) cs = bgCanvasObj.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1080f, 1920f);
        cs.matchWidthOrHeight = 0.5f;

        Transform backdropTr = bgCanvasObj.transform.Find("Backdrop");
        GameObject backdropObj;
        if (backdropTr == null)
        {
            backdropObj = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UIGradient));
            backdropObj.transform.SetParent(bgCanvasObj.transform, false);
        }
        else
        {
            backdropObj = backdropTr.gameObject;
        }

        if (!backdropObj.activeSelf)
        {
            backdropObj.SetActive(true);
        }

        RectTransform brt = backdropObj.GetComponent<RectTransform>();
        if (brt != null)
        {
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.anchoredPosition = Vector2.zero;
            brt.sizeDelta = Vector2.zero;
            brt.localPosition = Vector3.zero;
            brt.localScale = Vector3.one;
        }

        Image img = backdropObj.GetComponent<Image>();
        if (img == null) img = backdropObj.AddComponent<Image>();
        img.color = Color.white;
        img.raycastTarget = false;

        UIGradient grad = backdropObj.GetComponent<UIGradient>();
        if (grad == null) grad = backdropObj.AddComponent<UIGradient>();
        grad.ColorTop = gradientTopColor;
        grad.ColorBottom = gradientBottomColor;
    }
}

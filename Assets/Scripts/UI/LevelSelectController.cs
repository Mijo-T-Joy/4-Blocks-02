using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Candy Crush / Angry Birds style level select screen.
///
/// Dynamically creates numbered level buttons in a grid.
///   - UNLOCKED + COMPLETED  → colored button with "✓" + number
///   - UNLOCKED + NOT PLAYED → colored button with just the number
///   - LOCKED                → grayed out, non-interactable, shows "🔒"
///
/// SETUP IN UNITY:
///   1. Create a new scene called "LevelSelect"
///   2. Add a Canvas (Screen Space - Overlay, Scale With Screen Size 1080×1920)
///   3. Add a Panel with a GridLayoutGroup as the button container
///   4. Create a LevelButton prefab (Button + child TextMeshProUGUI)
///   5. Attach this script to an empty GameObject in the scene
///   6. Assign: levelRegistry, levelButtonPrefab, buttonParent
///   7. Add this scene as index 0 in Build Settings
/// </summary>
public class LevelSelectController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The master level registry asset")]
    public LevelRegistry levelRegistry;

    [Tooltip("Button prefab with a TextMeshProUGUI child for the label")]
    public GameObject levelButtonPrefab;

    [Tooltip("Parent transform with a GridLayoutGroup to hold the buttons")]
    public Transform buttonParent;

    [Tooltip("Optional text element to display total stars collected (e.g., 'Stars: 15 / 81')")]
    public TextMeshProUGUI totalStarsText;

    [Header("Colors")]
    [Tooltip("Color for unlocked, playable levels")]
    public Color unlockedColor = new Color(0.2f, 0.6f, 1f, 1f);    // Blue

    [Tooltip("Color for completed levels")]
    public Color completedColor = new Color(0.2f, 0.8f, 0.3f, 1f);  // Green

    [Tooltip("Color for locked levels")]
    public Color lockedColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);   // Gray

    [Header("Scene")]
    [Tooltip("Name of the gameplay scene to load")]
    public string playSceneName = "GamePlay";

    [Header("Star Sprites")]
    [Tooltip("Golden star sprite for earned stars (drag TargetStar_Golden here)")]
    public Sprite filledStarSprite;

    [Tooltip("Empty star sprite for unearned stars (drag TargetStar_Debossed here)")]
    public Sprite emptyStarSprite;

    [Tooltip("Color tint for earned stars")]
    public Color earnedStarColor = Color.white;

    [Tooltip("Color tint for empty/unearned stars")]
    public Color emptyStarColor = new Color(0.45f, 0.5f, 0.6f, 0.5f);

    /// <summary>
    /// Static field read by GameManager to know which level to load.
    /// Set right before loading the play scene.
    /// </summary>
    public static int SelectedLevelIndex = 0;

    void Awake()
    {
#if UNITY_EDITOR
        if (filledStarSprite == null)
        {
            filledStarSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/TargetStar_Golden.png");
        }
        if (emptyStarSprite == null)
        {
            emptyStarSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/TargetStar_Debossed.png");
        }
#endif
    }

    void Start()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBGM();
        }
        EnsureScrollViewSetup();
        BuildLevelButtons();
    }

    /// <summary>
    /// Configures ContentSizeFitter, RectTransform anchors, and ScrollRect references
    /// so the level grid expands dynamically and can scroll smoothly to all levels.
    /// </summary>
    private void EnsureScrollViewSetup()
    {
        if (buttonParent == null) return;

        // 1. Ensure ContentSizeFitter is attached to buttonParent (LevelGrid)
        var fitter = buttonParent.GetComponent<ContentSizeFitter>();
        if (fitter == null)
        {
            fitter = buttonParent.gameObject.AddComponent<ContentSizeFitter>();
        }
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 2. Ensure RectTransform anchors & pivot are top-aligned so grid expands downward
        var gridRt = buttonParent.GetComponent<RectTransform>();
        if (gridRt != null)
        {
            gridRt.anchorMin = new Vector2(0f, 1f);
            gridRt.anchorMax = new Vector2(1f, 1f);
            gridRt.pivot = new Vector2(0.5f, 1f);
            gridRt.anchoredPosition = Vector2.zero;
        }

        // 3. Ensure bottom padding exists so last levels are completely unobstructed
        var gridLayout = buttonParent.GetComponent<GridLayoutGroup>();
        if (gridLayout != null)
        {
            var p = gridLayout.padding;
            if (p.bottom < 100)
            {
                gridLayout.padding = new RectOffset(p.left, p.right, p.top, 120);
            }
        }

        // 4. Ensure ScrollRect is properly wired to Viewport and Content
        var scrollRect = buttonParent.GetComponentInParent<ScrollRect>();
        if (scrollRect != null)
        {
            scrollRect.content = gridRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.elasticity = 0.1f;
            scrollRect.scrollSensitivity = 30f;

            if (scrollRect.viewport == null)
            {
                var viewport = scrollRect.transform.Find("Viewport");
                if (viewport != null)
                {
                    scrollRect.viewport = viewport.GetComponent<RectTransform>();
                }
            }

            // 5. Ensure scroll view top is 330 and bottom is 165
            var scrollRt = scrollRect.GetComponent<RectTransform>();
            if (scrollRt != null)
            {
                scrollRt.offsetMin = new Vector2(scrollRt.offsetMin.x, 165f);
                scrollRt.offsetMax = new Vector2(scrollRt.offsetMax.x, -330f);
            }

            // 6. Make LevelScrollView and Viewport completely transparent (no white background block)
            var scrollImg = scrollRect.GetComponent<Image>();
            if (scrollImg != null)
            {
                scrollImg.color = new Color(1f, 1f, 1f, 0f);
                scrollImg.raycastTarget = false;
            }

            if (scrollRect.viewport != null)
            {
                var vpImg = scrollRect.viewport.GetComponent<Image>();
                if (vpImg != null)
                {
                    vpImg.color = new Color(1f, 1f, 1f, 0f);
                    vpImg.raycastTarget = false;
                }
            }
        }

        // Remove any residual Free Play button from LevelSelect (configured via Settings only)
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            var oldFp = canvas.transform.Find("FreePlayButton");
            if (oldFp != null)
            {
                Destroy(oldFp.gameObject);
            }
        }
    }

    /// <summary>
    /// Creates one button per level in the registry.
    /// </summary>
    private void BuildLevelButtons()
    {
        if (levelRegistry == null || levelRegistry.levels == null)
        {
            Debug.LogError("LevelSelectController: LevelRegistry is not assigned!");
            return;
        }

        // Clear any existing buttons (in case of re-entry)
        foreach (Transform child in buttonParent)
        {
            Destroy(child.gameObject);
        }

        // Update total stars if text element assigned
        if (totalStarsText != null && levelRegistry != null && levelRegistry.levels != null)
        {
            int earnedStars = LevelProgressManager.GetTotalStars(levelRegistry.levels.Length);
            int maxStars = levelRegistry.levels.Length * 3;
            totalStarsText.text = $"Stars: {earnedStars}/{maxStars}";
        }

        for (int i = 0; i < levelRegistry.levels.Length; i++)
        {
            int levelIndex = i; // Capture for lambda

            // Instantiate button
            GameObject buttonObj = Instantiate(levelButtonPrefab, buttonParent);
            buttonObj.name = $"LevelBtn_{levelIndex + 1}";

            Button button = buttonObj.GetComponent<Button>();
            TextMeshProUGUI label = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            Image bgImage = buttonObj.GetComponent<Image>();

            bool isUnlocked = LevelProgressManager.IsLevelUnlocked(levelIndex);
            bool isCompleted = LevelProgressManager.IsLevelCompleted(levelIndex);

            if (isUnlocked)
            {
                if (label != null) label.text = $"{levelIndex + 1}";

                if (isCompleted)
                {
                    if (bgImage != null) bgImage.color = completedColor;
                    int stars = LevelProgressManager.GetLevelStars(levelIndex);
                    UpdateLevelButtonStars(buttonObj, stars, isCompleted: true);
                }
                else
                {
                    if (bgImage != null) bgImage.color = unlockedColor;
                    UpdateLevelButtonStars(buttonObj, 0, isCompleted: false);
                }

                // Wire up click
                button.interactable = true;
                button.onClick.AddListener(() => OnLevelClicked(levelIndex));
            }
            else
            {
                // Locked — gray, non-interactable
                if (label != null) label.text = $"{levelIndex + 1}";
                if (bgImage != null) bgImage.color = lockedColor;
                button.interactable = false;
                UpdateLevelButtonStars(buttonObj, 0, isCompleted: false, isLocked: true);
            }
        }

        // Force layout update and start scroll view at top
        Canvas.ForceUpdateCanvases();
        var scroll = buttonParent.GetComponentInParent<ScrollRect>();
        if (scroll != null)
        {
            scroll.verticalNormalizedPosition = 1f;
        }
    }

    /// <summary>
    /// Displays 3 star sprites at the bottom of the level button based on performance.
    /// Works with prefab stars if already present, or creates them dynamically.
    /// </summary>
    private void UpdateLevelButtonStars(GameObject buttonObj, int stars, bool isCompleted, bool isLocked = false)
    {
        Transform container = buttonObj.transform.Find("StarsContainer");

        // If prefab does not have StarsContainer yet, create it dynamically
        if (container == null)
        {
            var containerObj = new GameObject("StarsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            containerObj.transform.SetParent(buttonObj.transform, false);

            var crt = containerObj.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0f);
            crt.anchorMax = new Vector2(0.5f, 0f);
            crt.pivot = new Vector2(0.5f, 0f);
            crt.anchoredPosition = new Vector2(0f, 18f);
            crt.sizeDelta = new Vector2(150f, 40f);

            var hlg = containerObj.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 8f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            for (int s = 1; s <= 3; s++)
            {
                var starObj = new GameObject($"Star_{s}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                starObj.transform.SetParent(containerObj.transform, false);
                var srt = starObj.GetComponent<RectTransform>();
                srt.sizeDelta = new Vector2(36f, 36f);
                var img = starObj.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            container = containerObj.transform;

            // Offset the number text slightly upward so it doesn't overlap the stars
            var label = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                var lrt = label.GetComponent<RectTransform>();
                lrt.anchoredPosition = new Vector2(0f, 16f);
            }
        }

        if (isLocked)
        {
            container.gameObject.SetActive(false);
            return;
        }

        container.gameObject.SetActive(true);

        // Auto-fallback: if not assigned in Inspector, load TargetStar sprites from Resources/Assets
        var gold = filledStarSprite;
        var debossed = emptyStarSprite;

        for (int s = 0; s < 3; s++)
        {
            Transform starTr = container.Find($"Star_{s + 1}");
            if (starTr == null && container.childCount > s) starTr = container.GetChild(s);
            if (starTr == null) continue;

            Image img = starTr.GetComponent<Image>();
            if (img == null) continue;

            bool earned = isCompleted && (s < stars);

            if (gold != null && debossed != null)
            {
                img.sprite = earned ? gold : debossed;
                img.color = earned ? earnedStarColor : emptyStarColor;
            }
            else if (gold != null)
            {
                img.sprite = gold;
                img.color = earned ? earnedStarColor : new Color(0.35f, 0.4f, 0.5f, 0.4f);
            }
            else
            {
                img.color = earned ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(0.35f, 0.4f, 0.5f, 0.35f);
            }
        }
    }

    /// <summary>
    /// Called when a level button is tapped. Stores the index and loads the play scene.
    /// </summary>
    private void OnLevelClicked(int levelIndex)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }
        SelectedLevelIndex = levelIndex;
        SceneManager.LoadScene(playSceneName);
    }

    /// <summary>
    /// Returns to the Home / Title scene.
    /// Link this to the Back button's OnClick event in the LevelSelect scene.
    /// </summary>
    public void OnBackClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }
        SceneManager.LoadScene("Home");
    }
}

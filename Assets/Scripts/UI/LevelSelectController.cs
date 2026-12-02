using System.Collections.Generic;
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
/// Tabs:
///   - Tab 1: No target color match levels (Any target)
///   - Tab 2: Exact color match levels
/// </summary>
public class LevelSelectController : MonoBehaviour
{
    public enum LevelTab
    {
        NoColorMatch = 0,
        ExactColorMatch = 1
    }

    [Header("References")]
    [Tooltip("The master level registry asset")]
    public LevelRegistry levelRegistry;

    [Tooltip("Button prefab with a TextMeshProUGUI child for the label")]
    public GameObject levelButtonPrefab;

    [Tooltip("Parent transform with a GridLayoutGroup to hold the buttons")]
    public Transform buttonParent;

    [Tooltip("Optional text element to display total stars collected (e.g., 'Stars: 15 / 81')")]
    public TextMeshProUGUI totalStarsText;

    [Tooltip("Optional Back button returning to Home (auto-found by name 'BackButton' if unassigned)")]
    public Button backButton;

    [Header("Mode Tabs")]
    [Tooltip("Button for Tab 1 (no target color match levels)")]
    public Button tabButton1;

    [Tooltip("Button for Tab 2 (exact color match levels)")]
    public Button tabButton2;

    [Tooltip("Text label for Tab 1 button")]
    public TextMeshProUGUI tab1Text;

    [Tooltip("Text label for Tab 2 button")]
    public TextMeshProUGUI tab2Text;

    [Tooltip("Display title for Tab 1")]
    public string tab1Title = "No Color Match";

    [Tooltip("Display title for Tab 2")]
    public string tab2Title = "Color Match";

    [Tooltip("Active tab button background tint")]
    public Color activeTabColor = new Color(0.22f, 0.58f, 0.98f, 1f);

    [Tooltip("Inactive tab button background tint")]
    public Color inactiveTabColor = new Color(0.18f, 0.24f, 0.32f, 0.5f);

    [Tooltip("Active tab text label color")]
    public Color activeTabTextColor = Color.white;

    [Tooltip("Inactive tab text label color")]
    public Color inactiveTabTextColor = new Color(0.70f, 0.78f, 0.88f, 0.8f);

    [Tooltip("If true, buttons in each tab are numbered starting from 1 (1, 2, 3...). If false, buttons display the registry level index + 1 (e.g. 37, 38).")]
    public bool useTabRelativeNumbering = false;

    [Tooltip("If true, the top stars counter displays total stars across all tabs. If false, it displays stars for the currently active tab.")]
    public bool showAllStarsAcrossTabs = false;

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

    /// <summary>
    /// Remembers the currently active tab across scenes.
    /// </summary>
    public static LevelTab ActiveTab = LevelTab.NoColorMatch;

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
        EnsureTabsSetup();
        UpdateTabVisuals();
    }

    void Start()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBGM();
        }
        EnsureScrollViewSetup();
        EnsureTabsSetup();
        EnsureBackButtonSetup();
        UpdateTabVisuals();
        BuildLevelButtons();
    }

    /// <summary>
    /// Ensures the BackButton is found, interactable, has a valid targetGraphic,
    /// and is wired to OnBackClicked() even if Inspector OnClick entries were overwritten.
    /// </summary>
    private void EnsureBackButtonSetup()
    {
        if (backButton == null)
        {
            Canvas canvas = GetCanvas();
            if (canvas != null)
            {
                Transform direct = canvas.transform.Find("BackButton");
                if (direct != null)
                {
                    backButton = direct.GetComponent<Button>();
                }
                else
                {
                    Button[] allButtons = canvas.GetComponentsInChildren<Button>(true);
                    for (int i = 0; i < allButtons.Length; i++)
                    {
                        if (allButtons[i] != null && allButtons[i].gameObject.name == "BackButton")
                        {
                            backButton = allButtons[i];
                            break;
                        }
                    }
                }
            }
        }

        if (backButton == null) return;

        backButton.interactable = true;
        Image backImg = backButton.GetComponent<Image>();
        if (backImg != null)
        {
            backImg.raycastTarget = true;
            if (backButton.targetGraphic == null)
            {
                backButton.targetGraphic = backImg;
            }
        }

        // Reset onClick so stale/cross-scene pasted listeners never break or double-fire
        backButton.onClick = new Button.ButtonClickedEvent();
        backButton.onClick.AddListener(OnBackClicked);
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

            // 5. Ensure scroll view top is 350 (leaving room for the TabBar) and bottom is 165
            var scrollRt = scrollRect.GetComponent<RectTransform>();
            if (scrollRt != null)
            {
                scrollRt.offsetMin = new Vector2(scrollRt.offsetMin.x, 165f);
                scrollRt.offsetMax = new Vector2(scrollRt.offsetMax.x, -350f);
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
        var canvas = GetCanvas();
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
    /// Helper to find Canvas regardless of whether LevelSelectController is on a root GameObject or child of Canvas.
    /// </summary>
    private Canvas GetCanvas()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null) return canvas;
        if (buttonParent != null)
        {
            canvas = buttonParent.GetComponentInParent<Canvas>();
            if (canvas != null) return canvas;
        }
        return FindFirstObjectByType<Canvas>();
    }

    /// <summary>
    /// Finds or creates tab buttons and binds their click events.
    /// </summary>
    private void EnsureTabsSetup()
    {
        var canvas = GetCanvas();
        if (canvas == null) return;

        // Auto-reposition TitleText slightly upward to leave room for the TabBar
        var titleTr = canvas.transform.Find("TitleText");
        if (titleTr != null)
        {
            var tRt = titleTr.GetComponent<RectTransform>();
            if (tRt != null)
            {
                tRt.anchorMin = new Vector2(0.5f, 1f);
                tRt.anchorMax = new Vector2(0.5f, 1f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.anchoredPosition = new Vector2(0f, -175f);
                tRt.sizeDelta = new Vector2(650f, 80f);
            }
        }

        // Auto-locate TabBar and buttons if unassigned
        Transform tabBarTransform = canvas.transform.Find("TabBar");
        if (tabBarTransform != null)
        {
            if (tabButton1 == null)
            {
                var b1 = tabBarTransform.Find("TabButton_NoMatch");
                if (b1 != null) tabButton1 = b1.GetComponent<Button>();
            }
            if (tabButton2 == null)
            {
                var b2 = tabBarTransform.Find("TabButton_ColorMatch");
                if (b2 != null) tabButton2 = b2.GetComponent<Button>();
            }
        }
        else if (tabButton1 == null || tabButton2 == null)
        {
            // Try to borrow button sprite and font from existing scene elements
            Sprite btnSprite = null;
            if (levelButtonPrefab != null)
            {
                var pImg = levelButtonPrefab.GetComponent<Image>();
                if (pImg != null) btnSprite = pImg.sprite;
            }
            if (btnSprite == null)
            {
                var backImg = canvas.transform.Find("BackButton")?.GetComponent<Image>();
                if (backImg != null) btnSprite = backImg.sprite;
            }

            TMP_FontAsset font = null;
            if (totalStarsText != null) font = totalStarsText.font;
            if (font == null)
            {
                var anyTmp = canvas.GetComponentInChildren<TextMeshProUGUI>();
                if (anyTmp != null) font = anyTmp.font;
            }

            // Dynamically create TabBar at runtime if not present in scene hierarchy
            var tabBarObj = new GameObject("TabBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup));
            tabBarObj.transform.SetParent(canvas.transform, false);
            tabBarObj.layer = 5;

            var tbRt = tabBarObj.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0.5f, 1f);
            tbRt.anchorMax = new Vector2(0.5f, 1f);
            tbRt.pivot = new Vector2(0.5f, 0.5f);
            tbRt.anchoredPosition = new Vector2(0f, -270f);
            tbRt.sizeDelta = new Vector2(800f, 84f);

            var tbImg = tabBarObj.GetComponent<Image>();
            if (btnSprite != null)
            {
                tbImg.sprite = btnSprite;
                tbImg.type = Image.Type.Sliced;
            }
            tbImg.color = new Color(0.12f, 0.17f, 0.24f, 0.85f);

            var hlg = tabBarObj.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 6, 6);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            // Tab 1: No Color Match
            var tab1Obj = new GameObject("TabButton_NoMatch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            tab1Obj.transform.SetParent(tabBarObj.transform, false);
            tab1Obj.layer = 5;
            var t1Rt = tab1Obj.GetComponent<RectTransform>();
            t1Rt.sizeDelta = new Vector2(380f, 72f);
            var le1 = tab1Obj.GetComponent<LayoutElement>();
            le1.minWidth = 100f;
            le1.preferredWidth = 380f;
            le1.preferredHeight = 72f;
            le1.flexibleWidth = 1f;
            le1.flexibleHeight = 1f;

            var tab1Img = tab1Obj.GetComponent<Image>();
            if (btnSprite != null)
            {
                tab1Img.sprite = btnSprite;
                tab1Img.type = Image.Type.Sliced;
            }
            tab1Img.color = activeTabColor;
            tabButton1 = tab1Obj.GetComponent<Button>();
            tabButton1.targetGraphic = tab1Img;

            var tab1LabelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            tab1LabelObj.transform.SetParent(tab1Obj.transform, false);
            tab1LabelObj.layer = 5;
            var lRt1 = tab1LabelObj.GetComponent<RectTransform>();
            lRt1.anchorMin = Vector2.zero;
            lRt1.anchorMax = Vector2.one;
            lRt1.offsetMin = Vector2.zero;
            lRt1.offsetMax = Vector2.zero;
            lRt1.pivot = new Vector2(0.5f, 0.5f);
            lRt1.anchoredPosition = Vector2.zero;
            lRt1.sizeDelta = Vector2.zero;
            tab1Text = tab1LabelObj.GetComponent<TextMeshProUGUI>();
            tab1Text.text = tab1Title;
            tab1Text.fontSize = 28f;
            tab1Text.fontStyle = FontStyles.Bold;
            tab1Text.alignment = TextAlignmentOptions.Center;
            tab1Text.color = activeTabTextColor;
            tab1Text.textWrappingMode = TextWrappingModes.NoWrap;
            tab1Text.overflowMode = TextOverflowModes.Ellipsis;
            if (font != null) tab1Text.font = font;

            // Tab 2: Color Match
            var tab2Obj = new GameObject("TabButton_ColorMatch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            tab2Obj.transform.SetParent(tabBarObj.transform, false);
            tab2Obj.layer = 5;
            var t2Rt = tab2Obj.GetComponent<RectTransform>();
            t2Rt.sizeDelta = new Vector2(380f, 72f);
            var le2 = tab2Obj.GetComponent<LayoutElement>();
            le2.minWidth = 100f;
            le2.preferredWidth = 380f;
            le2.preferredHeight = 72f;
            le2.flexibleWidth = 1f;
            le2.flexibleHeight = 1f;

            var tab2Img = tab2Obj.GetComponent<Image>();
            if (btnSprite != null)
            {
                tab2Img.sprite = btnSprite;
                tab2Img.type = Image.Type.Sliced;
            }
            tab2Img.color = inactiveTabColor;
            tabButton2 = tab2Obj.GetComponent<Button>();
            tabButton2.targetGraphic = tab2Img;

            var tab2LabelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            tab2LabelObj.transform.SetParent(tab2Obj.transform, false);
            tab2LabelObj.layer = 5;
            var lRt2 = tab2LabelObj.GetComponent<RectTransform>();
            lRt2.anchorMin = Vector2.zero;
            lRt2.anchorMax = Vector2.one;
            lRt2.offsetMin = Vector2.zero;
            lRt2.offsetMax = Vector2.zero;
            lRt2.pivot = new Vector2(0.5f, 0.5f);
            lRt2.anchoredPosition = Vector2.zero;
            lRt2.sizeDelta = Vector2.zero;
            tab2Text = tab2LabelObj.GetComponent<TextMeshProUGUI>();
            tab2Text.text = tab2Title;
            tab2Text.fontSize = 28f;
            tab2Text.fontStyle = FontStyles.Normal;
            tab2Text.alignment = TextAlignmentOptions.Center;
            tab2Text.color = inactiveTabTextColor;
            tab2Text.textWrappingMode = TextWrappingModes.NoWrap;
            tab2Text.overflowMode = TextOverflowModes.Ellipsis;
            if (font != null) tab2Text.font = font;
        }

        if (tabButton1 != null && tab1Text == null)
        {
            tab1Text = tabButton1.GetComponentInChildren<TextMeshProUGUI>();
        }
        if (tabButton2 != null && tab2Text == null)
        {
            tab2Text = tabButton2.GetComponentInChildren<TextMeshProUGUI>();
        }

        // Wire click listeners
        if (tabButton1 != null)
        {
            tabButton1.onClick.RemoveListener(SelectNoColorMatchTab);
            tabButton1.onClick.AddListener(SelectNoColorMatchTab);
        }

        if (tabButton2 != null)
        {
            tabButton2.onClick.RemoveListener(SelectExactColorMatchTab);
            tabButton2.onClick.AddListener(SelectExactColorMatchTab);
        }
    }

    /// <summary>
    /// Updates the color and font weight of each tab button according to ActiveTab.
    /// </summary>
    public void UpdateTabVisuals()
    {
        bool isTab1 = (ActiveTab == LevelTab.NoColorMatch);

        if (tabButton1 != null)
        {
            var img1 = tabButton1.GetComponent<Image>();
            if (img1 != null) img1.color = isTab1 ? activeTabColor : inactiveTabColor;
        }

        if (tab1Text != null)
        {
            tab1Text.text = tab1Title;
            tab1Text.color = isTab1 ? activeTabTextColor : inactiveTabTextColor;
            if (GlobalFontApplier.IsOverridingFontStyle())
                GlobalFontApplier.ApplyToText(tab1Text);
            else
                tab1Text.fontStyle = isTab1 ? FontStyles.Bold : FontStyles.Normal;
        }

        if (tabButton2 != null)
        {
            var img2 = tabButton2.GetComponent<Image>();
            if (img2 != null) img2.color = !isTab1 ? activeTabColor : inactiveTabColor;
        }

        if (tab2Text != null)
        {
            tab2Text.text = tab2Title;
            tab2Text.color = !isTab1 ? activeTabTextColor : inactiveTabTextColor;
            if (GlobalFontApplier.IsOverridingFontStyle())
                GlobalFontApplier.ApplyToText(tab2Text);
            else
                tab2Text.fontStyle = !isTab1 ? FontStyles.Bold : FontStyles.Normal;
        }
    }

    /// <summary>
    /// Selects Tab 1 (no target color match levels).
    /// </summary>
    public void SelectNoColorMatchTab()
    {
        SwitchTab(LevelTab.NoColorMatch);
    }

    /// <summary>
    /// Selects Tab 2 (exact color match levels).
    /// </summary>
    public void SelectExactColorMatchTab()
    {
        SwitchTab(LevelTab.ExactColorMatch);
    }

    /// <summary>
    /// Switches the active level tab, updates UI styling, and refreshes the buttons.
    /// </summary>
    public void SwitchTab(LevelTab tab)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        ActiveTab = tab;
        UpdateTabVisuals();
        BuildLevelButtons();
    }

    /// <summary>
    /// Creates buttons for the active tab's levels in the registry.
    /// </summary>
    private void BuildLevelButtons()
    {
        if (levelRegistry == null || levelRegistry.levels == null)
        {
            Debug.LogError("LevelSelectController: LevelRegistry is not assigned!");
            return;
        }

        // Clear any existing buttons (in case of re-entry or tab switch)
        foreach (Transform child in buttonParent)
        {
            Destroy(child.gameObject);
        }

        // Filter levels based on the active tab
        bool targetExact = (ActiveTab == LevelTab.ExactColorMatch);
        List<int> filteredLevelIndices = levelRegistry.GetLevelIndices(targetExact);

        // Ensure unlock progression for this tab:
        // The first level in each tab is always unlocked. Subsequent levels unlock sequentially upon beating the predecessor.
        if (filteredLevelIndices.Count > 0)
        {
            LevelProgressManager.UnlockLevel(filteredLevelIndices[0]);
            for (int k = 1; k < filteredLevelIndices.Count; k++)
            {
                int prevIdx = filteredLevelIndices[k - 1];
                if (LevelProgressManager.IsLevelCompleted(prevIdx))
                {
                    LevelProgressManager.UnlockLevel(filteredLevelIndices[k]);
                }
            }
        }

        // Update total stars display
        if (totalStarsText != null)
        {
            if (showAllStarsAcrossTabs)
            {
                int earnedStars = LevelProgressManager.GetTotalStars(levelRegistry.levels.Length);
                int maxStars = levelRegistry.levels.Length * 3;
                totalStarsText.text = $"Stars: {earnedStars}/{maxStars}";
            }
            else
            {
                int earnedStars = LevelProgressManager.GetTotalStarsForLevels(filteredLevelIndices);
                int maxStars = filteredLevelIndices.Count * 3;
                totalStarsText.text = $"Stars: {earnedStars}/{maxStars}";
            }
        }

        for (int tabOrder = 0; tabOrder < filteredLevelIndices.Count; tabOrder++)
        {
            int levelIndex = filteredLevelIndices[tabOrder];
            int orderNumber = tabOrder;

            // Instantiate button
            GameObject buttonObj = Instantiate(levelButtonPrefab, buttonParent);
            buttonObj.name = $"LevelBtn_{levelIndex + 1}";
            GlobalFontApplier.ApplyToGameObject(buttonObj);

            Button button = buttonObj.GetComponent<Button>();
            TextMeshProUGUI label = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            Image bgImage = buttonObj.GetComponent<Image>();

            bool isUnlocked = LevelProgressManager.IsLevelUnlocked(levelIndex);
            bool isCompleted = LevelProgressManager.IsLevelCompleted(levelIndex);

            int displayNumber = useTabRelativeNumbering ? (orderNumber + 1) : (levelIndex + 1);

            if (isUnlocked)
            {
                if (label != null) label.text = $"{displayNumber}";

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
                if (label != null) label.text = $"{displayNumber}";
                if (bgImage != null) bgImage.color = lockedColor;
                button.interactable = false;
                UpdateLevelButtonStars(buttonObj, 0, isCompleted: false, isLocked: true);
            }
        }

        // Force layout update and start scroll view at top safely
        Canvas.ForceUpdateCanvases();
        var scroll = buttonParent.GetComponentInParent<ScrollRect>();
        if (scroll != null && scroll.content != null)
        {
            scroll.StopMovement();
            var viewport = scroll.viewport != null ? scroll.viewport : scroll.GetComponent<RectTransform>();
            float contentHeight = scroll.content.rect.height;
            float viewportHeight = viewport != null ? viewport.rect.height : 0f;

            if (contentHeight > viewportHeight && viewportHeight > 0f)
            {
                scroll.verticalNormalizedPosition = 1f;
            }
            else
            {
                scroll.content.anchoredPosition = Vector2.zero;
            }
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
                var starObj = new GameObject($"Star_{s}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                starObj.transform.SetParent(containerObj.transform, false);
                var srt = starObj.GetComponent<RectTransform>();
                srt.sizeDelta = new Vector2(36f, 36f);
                var le = starObj.GetComponent<LayoutElement>();
                le.minWidth = 36f;
                le.minHeight = 36f;
                le.preferredWidth = 36f;
                le.preferredHeight = 36f;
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
    /// Called when a level button is tapped. Stores the index, remembers active tab mode, and loads the play scene.
    /// </summary>
    private void OnLevelClicked(int levelIndex)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }
        SelectedLevelIndex = levelIndex;
        if (levelRegistry != null && levelIndex >= 0 && levelIndex < levelRegistry.levels.Length && levelRegistry.levels[levelIndex] != null)
        {
            ActiveTab = levelRegistry.levels[levelIndex].requireExactTargetMatch
                ? LevelTab.ExactColorMatch
                : LevelTab.NoColorMatch;
        }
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

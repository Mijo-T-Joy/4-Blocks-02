using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Editor utility that validates, creates, and wires up missing UI elements
/// across all scenes (Home, LevelSelect, GamePlay), including the 3-star achievement mechanism.
/// Run via Unity Menu: Tools -> Perfect Game Scenes
/// </summary>
public static class SceneSetupUtility
{
    private const string SpriteButtonPath = "Assets/Images/canvas/Button_Square_Gray.png";
    private const string FontAssetPath = "Assets/Font/TiltWarp-Regular SDF_Outline.asset";
    private const string SpriteGoldStarPath = "Assets/Images/TargetStar_Golden.png";
    private const string SpriteDebossedStarPath = "Assets/Images/TargetStar_Debossed.png";
    private const string SpriteLightBulbPath = "Assets/Images/Icon_LightBulb.png";

    [MenuItem("Tools/Perfect Game Scenes")]
    public static void FixAllScenes()
    {
        FixHomeScene();
        FixLevelSelectScene();
        FixGamePlayScene();

        AssetDatabase.SaveAssets();
        Debug.Log("[SceneSetupUtility] All scene validations, UI fixes, and 3-star mechanisms applied successfully!");
    }

    [MenuItem("Tools/Setup 3 Star Thresholds for All Levels")]
    public static void EnsureLevelStarThresholds()
    {
        var registry = AssetDatabase.LoadAssetAtPath<LevelRegistry>("Assets/Scripts/Data/Levels/MainLevelRegistry.asset");
        if (registry == null || registry.levels == null) return;

        for (int i = 0; i < registry.levels.Length; i++)
        {
            var level = registry.levels[i];
            if (level == null) continue;

            // Set progressive thresholds only if not customized yet
            if (level.threeStarMoves <= 0 || level.twoStarMoves <= 0)
            {
                if (i < 3)
                {
                    // Levels 1 - 3: 3-star <= 9 moves, 2-star <= 13 moves
                    level.threeStarMoves = 9;
                    level.twoStarMoves = 13;
                }
                else if (i < 8)
                {
                    level.threeStarMoves = 10;
                    level.twoStarMoves = 14;
                }
                else if (i < 15)
                {
                    level.threeStarMoves = 12;
                    level.twoStarMoves = 17;
                }
                else if (i < 22)
                {
                    level.threeStarMoves = 14;
                    level.twoStarMoves = 20;
                }
                else
                {
                    level.threeStarMoves = 16;
                    level.twoStarMoves = 24;
                }
                EditorUtility.SetDirty(level);
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[SceneSetupUtility] 3-star movement thresholds verified for all levels.");
    }

    // ──────────────────────────────────────────────
    //  HOME SCENE
    // ──────────────────────────────────────────────
    public static void FixHomeScene()
    {
        const string scenePath = "Assets/Scenes/Home.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError("[SceneSetupUtility] Cannot open Home scene."); return; }

        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas != null && canvas.gameObject.GetComponent<CanvasGroup>() == null)
        {
            var cg = canvas.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            var fade = canvas.gameObject.AddComponent<FadeInOnEnable>();
            fade.target = cg;
            Debug.Log("[Home] Added CanvasGroup + FadeInOnEnable.");
        }

        // Wire / Add Free Play button inside OptionsPanel in Home scene
        var optionsController = Object.FindFirstObjectByType<OptionsController>();
        var optionsPanel = GameObject.Find("OptionsPanel");
        if (optionsPanel != null && optionsController != null)
        {
            var freePlayBtnObj = optionsPanel.transform.Find("FreePlayButton");
            if (freePlayBtnObj == null)
            {
                var resetBtnObj = optionsPanel.transform.Find("ResetButton");
                if (resetBtnObj != null)
                {
                    var newBtnObj = Object.Instantiate(resetBtnObj.gameObject, optionsPanel.transform);
                    newBtnObj.name = "FreePlayButton";
                    var rt = newBtnObj.GetComponent<RectTransform>();
                    var resetRt = resetBtnObj.GetComponent<RectTransform>();
                    if (rt != null && resetRt != null)
                    {
                        rt.anchoredPosition = new Vector2(resetRt.anchoredPosition.x, resetRt.anchoredPosition.y - 140f);
                    }

                    var btn = newBtnObj.GetComponent<Button>();
                    btn.onClick = new Button.ButtonClickedEvent();
                    UnityEventTools.AddPersistentListener(btn.onClick, optionsController.ToggleFreePlay);

                    var tmp = newBtnObj.GetComponentInChildren<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.text = LevelProgressManager.IsFreePlayEnabled() ? "Free Play: ON" : "Free Play: OFF";
                    }

                    optionsController.freePlayButton = btn;
                    optionsController.freePlayLabel = tmp;
                    optionsController.freePlayButtonImage = newBtnObj.GetComponent<Image>();
                    EditorUtility.SetDirty(optionsController);
                    Debug.Log("[Home] Created FreePlayButton inside OptionsPanel.");
                }
            }
            else
            {
                var btn = freePlayBtnObj.GetComponent<Button>();
                btn.onClick = new Button.ButtonClickedEvent();
                UnityEventTools.AddPersistentListener(btn.onClick, optionsController.ToggleFreePlay);
                var tmp = freePlayBtnObj.GetComponentInChildren<TextMeshProUGUI>();
                optionsController.freePlayButton = btn;
                optionsController.freePlayLabel = tmp;
                optionsController.freePlayButtonImage = freePlayBtnObj.GetComponent<Image>();
                EditorUtility.SetDirty(optionsController);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ──────────────────────────────────────────────
    //  LEVEL SELECT SCENE
    // ──────────────────────────────────────────────
    public static void FixLevelSelectScene()
    {
        const string scenePath = "Assets/Scenes/LevelSelect.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError("[SceneSetupUtility] Cannot open LevelSelect scene."); return; }

        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("[LevelSelect] Canvas not found."); return; }

        var controller = Object.FindFirstObjectByType<LevelSelectController>();
        var buttonSprite = LoadSprite(SpriteButtonPath);
        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        // 1️⃣ Add Back Button (returns to Home)
        var backBtnObj = GameObject.Find("BackButton");
        if (backBtnObj == null)
        {
            backBtnObj = new GameObject("BackButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            backBtnObj.transform.SetParent(canvas.transform, false);

            var rt = backBtnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(50f, -60f);
            rt.sizeDelta = new Vector2(160f, 90f);

            var img = backBtnObj.GetComponent<Image>();
            if (buttonSprite != null)
            {
                img.sprite = buttonSprite;
                img.type = Image.Type.Sliced;
            }
            img.color = new Color(0.2f, 0.28f, 0.36f, 0.95f);

            var btn = backBtnObj.GetComponent<Button>();
            btn.targetGraphic = img;

            var labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObj.transform.SetParent(backBtnObj.transform, false);
            var labelRt = labelObj.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.sizeDelta = Vector2.zero;

            var tmp = labelObj.GetComponent<TextMeshProUGUI>();
            tmp.text = "< Back";
            tmp.fontSize = 32f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            if (fontAsset != null) tmp.font = fontAsset;

            if (controller != null)
            {
                UnityEventTools.AddPersistentListener(btn.onClick, controller.OnBackClicked);
            }

            Debug.Log("[LevelSelect] Created BackButton returning to Home.");
        }
        else
        {
            var tmp = backBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = "< Back";
                if (fontAsset != null) tmp.font = fontAsset;
            }
        }

        // 2️⃣ Add Total Stars Display in LevelSelect (Top-Right)
        var totalStarsObj = GameObject.Find("TotalStarsText");
        if (totalStarsObj == null)
        {
            totalStarsObj = new GameObject("TotalStarsText", typeof(RectTransform), typeof(TextMeshProUGUI));
            totalStarsObj.transform.SetParent(canvas.transform, false);

            var rt = totalStarsObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-50f, -65f);
            rt.sizeDelta = new Vector2(280f, 80f);

            var tmp = totalStarsObj.GetComponent<TextMeshProUGUI>();
            tmp.text = "Stars: 0/81";
            tmp.fontSize = 32f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Right;
            tmp.color = new Color(1f, 0.85f, 0.25f, 1f);
            if (fontAsset != null) tmp.font = fontAsset;

            if (controller != null)
            {
                controller.totalStarsText = tmp;
                EditorUtility.SetDirty(controller);
            }
            Debug.Log("[LevelSelect] Added TotalStarsText progression tracker.");
        }
        else if (controller != null && controller.totalStarsText == null)
        {
            controller.totalStarsText = totalStarsObj.GetComponent<TextMeshProUGUI>();
            EditorUtility.SetDirty(controller);
        }

        // Ensure no FreePlay button exists in LevelSelect (Free Play is configured in Settings only)
        var freePlayObj = GameObject.Find("FreePlayButton");
        if (freePlayObj != null)
        {
            Object.DestroyImmediate(freePlayObj);
        }

        // 3️⃣ Reposition TitleText to make space for Mode Tabs
        var titleObj = GameObject.Find("TitleText");
        if (titleObj != null)
        {
            var tRt = titleObj.GetComponent<RectTransform>();
            if (tRt != null)
            {
                tRt.anchorMin = new Vector2(0.5f, 1f);
                tRt.anchorMax = new Vector2(0.5f, 1f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.anchoredPosition = new Vector2(0f, -175f);
                tRt.sizeDelta = new Vector2(650f, 80f);
            }
            var tTmp = titleObj.GetComponent<TextMeshProUGUI>();
            if (tTmp != null)
            {
                tTmp.fontSize = 54f;
                if (fontAsset != null) tTmp.font = fontAsset;
            }
        }

        // 4️⃣ Create or configure TabBar (No Color Match vs Color Match)
        var tabBarObj = GameObject.Find("TabBar");
        if (tabBarObj == null)
        {
            tabBarObj = new GameObject("TabBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup));
            tabBarObj.transform.SetParent(canvas.transform, false);
            Debug.Log("[LevelSelect] Created TabBar container.");
        }
        tabBarObj.layer = 5;

        var tbRt = tabBarObj.GetComponent<RectTransform>();
        tbRt.anchorMin = new Vector2(0.5f, 1f);
        tbRt.anchorMax = new Vector2(0.5f, 1f);
        tbRt.pivot = new Vector2(0.5f, 0.5f);
        tbRt.anchoredPosition = new Vector2(0f, -270f);
        tbRt.sizeDelta = new Vector2(800f, 84f);

        var tbImg = tabBarObj.GetComponent<Image>();
        if (buttonSprite != null)
        {
            tbImg.sprite = buttonSprite;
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
        var tab1Tr = tabBarObj.transform.Find("TabButton_NoMatch");
        GameObject tab1Obj = tab1Tr != null ? tab1Tr.gameObject : null;
        if (tab1Obj == null)
        {
            tab1Obj = new GameObject("TabButton_NoMatch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            tab1Obj.transform.SetParent(tabBarObj.transform, false);
        }
        tab1Obj.layer = 5;
        var t1Rt = tab1Obj.GetComponent<RectTransform>();
        t1Rt.sizeDelta = new Vector2(380f, 72f);
        var le1 = tab1Obj.GetComponent<LayoutElement>();
        if (le1 == null) le1 = tab1Obj.AddComponent<LayoutElement>();
        le1.minWidth = 100f;
        le1.preferredWidth = 380f;
        le1.preferredHeight = 72f;
        le1.flexibleWidth = 1f;
        le1.flexibleHeight = 1f;

        var tab1Img = tab1Obj.GetComponent<Image>();
        if (buttonSprite != null)
        {
            tab1Img.sprite = buttonSprite;
            tab1Img.type = Image.Type.Sliced;
        }
        tab1Img.color = new Color(0.22f, 0.58f, 0.98f, 1f);
        var tab1Btn = tab1Obj.GetComponent<Button>();
        tab1Btn.targetGraphic = tab1Img;

        var tab1LabelTr = tab1Obj.transform.Find("Label");
        GameObject tab1LabelObj = tab1LabelTr != null ? tab1LabelTr.gameObject : null;
        if (tab1LabelObj == null)
        {
            tab1LabelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            tab1LabelObj.transform.SetParent(tab1Obj.transform, false);
        }
        tab1LabelObj.layer = 5;
        var tab1LabelRt = tab1LabelObj.GetComponent<RectTransform>();
        tab1LabelRt.anchorMin = Vector2.zero;
        tab1LabelRt.anchorMax = Vector2.one;
        tab1LabelRt.offsetMin = Vector2.zero;
        tab1LabelRt.offsetMax = Vector2.zero;
        tab1LabelRt.pivot = new Vector2(0.5f, 0.5f);
        tab1LabelRt.anchoredPosition = Vector2.zero;
        tab1LabelRt.sizeDelta = Vector2.zero;
        var tab1Tmp = tab1LabelObj.GetComponent<TextMeshProUGUI>();
        tab1Tmp.text = "No Color Match";
        tab1Tmp.fontSize = 28f;
        tab1Tmp.fontStyle = FontStyles.Bold;
        tab1Tmp.alignment = TextAlignmentOptions.Center;
        tab1Tmp.color = Color.white;
        tab1Tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tab1Tmp.overflowMode = TextOverflowModes.Ellipsis;
        if (fontAsset != null) tab1Tmp.font = fontAsset;

        // Tab 2: Color Match
        var tab2Tr = tabBarObj.transform.Find("TabButton_ColorMatch");
        GameObject tab2Obj = tab2Tr != null ? tab2Tr.gameObject : null;
        if (tab2Obj == null)
        {
            tab2Obj = new GameObject("TabButton_ColorMatch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            tab2Obj.transform.SetParent(tabBarObj.transform, false);
        }
        tab2Obj.layer = 5;
        var t2Rt = tab2Obj.GetComponent<RectTransform>();
        t2Rt.sizeDelta = new Vector2(380f, 72f);
        var le2 = tab2Obj.GetComponent<LayoutElement>();
        if (le2 == null) le2 = tab2Obj.AddComponent<LayoutElement>();
        le2.minWidth = 100f;
        le2.preferredWidth = 380f;
        le2.preferredHeight = 72f;
        le2.flexibleWidth = 1f;
        le2.flexibleHeight = 1f;

        var tab2Img = tab2Obj.GetComponent<Image>();
        if (buttonSprite != null)
        {
            tab2Img.sprite = buttonSprite;
            tab2Img.type = Image.Type.Sliced;
        }
        tab2Img.color = new Color(0.18f, 0.24f, 0.32f, 0.5f);
        var tab2Btn = tab2Obj.GetComponent<Button>();
        tab2Btn.targetGraphic = tab2Img;

        var tab2LabelTr = tab2Obj.transform.Find("Label");
        GameObject tab2LabelObj = tab2LabelTr != null ? tab2LabelTr.gameObject : null;
        if (tab2LabelObj == null)
        {
            tab2LabelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            tab2LabelObj.transform.SetParent(tab2Obj.transform, false);
        }
        tab2LabelObj.layer = 5;
        var tab2LabelRt = tab2LabelObj.GetComponent<RectTransform>();
        tab2LabelRt.anchorMin = Vector2.zero;
        tab2LabelRt.anchorMax = Vector2.one;
        tab2LabelRt.offsetMin = Vector2.zero;
        tab2LabelRt.offsetMax = Vector2.zero;
        tab2LabelRt.pivot = new Vector2(0.5f, 0.5f);
        tab2LabelRt.anchoredPosition = Vector2.zero;
        tab2LabelRt.sizeDelta = Vector2.zero;
        var tab2Tmp = tab2LabelObj.GetComponent<TextMeshProUGUI>();
        tab2Tmp.text = "Color Match";
        tab2Tmp.fontSize = 28f;
        tab2Tmp.fontStyle = FontStyles.Normal;
        tab2Tmp.alignment = TextAlignmentOptions.Center;
        tab2Tmp.color = new Color(0.70f, 0.78f, 0.88f, 0.8f);
        tab2Tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tab2Tmp.overflowMode = TextOverflowModes.Ellipsis;
        if (fontAsset != null) tab2Tmp.font = fontAsset;

        if (controller != null)
        {
            controller.tabButton1 = tab1Btn;
            controller.tabButton2 = tab2Btn;
            controller.tab1Text = tab1Tmp;
            controller.tab2Text = tab2Tmp;
            UnityEventTools.RemovePersistentListener(tab1Btn.onClick, controller.SelectNoColorMatchTab);
            UnityEventTools.AddPersistentListener(tab1Btn.onClick, controller.SelectNoColorMatchTab);
            UnityEventTools.RemovePersistentListener(tab2Btn.onClick, controller.SelectExactColorMatchTab);
            UnityEventTools.AddPersistentListener(tab2Btn.onClick, controller.SelectExactColorMatchTab);
            EditorUtility.SetDirty(controller);
        }

        // 5️⃣ Perfect ScrollRect and LevelGrid layout
        var grid = GameObject.Find("LevelGrid");
        if (grid != null)
        {
            var gridRt = grid.GetComponent<RectTransform>();
            grid.layer = 5; // UI layer

            // Anchor & Pivot to top so grid content expands downward dynamically
            gridRt.anchorMin = new Vector2(0f, 1f);
            gridRt.anchorMax = new Vector2(1f, 1f);
            gridRt.pivot = new Vector2(0.5f, 1f);
            gridRt.anchoredPosition = Vector2.zero;
            gridRt.sizeDelta = Vector2.zero;

            // ContentSizeFitter on LevelGrid (essential for ScrollRect to know content height)
            var fitter = grid.GetComponent<ContentSizeFitter>();
            if (fitter == null)
            {
                fitter = grid.AddComponent<ContentSizeFitter>();
            }
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // GridLayoutGroup adjustments
            var glg = grid.GetComponent<GridLayoutGroup>();
            if (glg != null)
            {
                glg.childAlignment = TextAnchor.UpperCenter;
                glg.padding = new RectOffset(30, 30, 30, 140); // 140px bottom padding so last levels are fully accessible
                glg.cellSize = new Vector2(200f, 200f);
                glg.spacing = new Vector2(30f, 30f);
                glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                glg.constraintCount = 3;
            }

            // ScrollView root setup
            var scrollViewObj = GameObject.Find("LevelScrollView");
            if (scrollViewObj != null)
            {
                scrollViewObj.layer = 5;
                var sRt = scrollViewObj.GetComponent<RectTransform>();
                sRt.anchorMin = Vector2.zero;
                sRt.anchorMax = Vector2.one;
                sRt.pivot = new Vector2(0.5f, 0.5f);
                sRt.offsetMin = new Vector2(0f, 165f);     // 165px above bottom edge
                sRt.offsetMax = new Vector2(0f, -350f);    // 350px below top edge (leaves room for TabBar)

                // Remove redundant mask on root if present
                var rootMask = scrollViewObj.GetComponent<Mask>();
                if (rootMask != null) Object.DestroyImmediate(rootMask);

                // Make LevelScrollView root completely transparent
                var scrollImg = scrollViewObj.GetComponent<Image>();
                if (scrollImg != null)
                {
                    scrollImg.color = new Color(1f, 1f, 1f, 0f);
                    scrollImg.raycastTarget = false;
                }

                var sr = scrollViewObj.GetComponent<ScrollRect>();
                if (sr == null) sr = scrollViewObj.AddComponent<ScrollRect>();

                var viewportObj = scrollViewObj.transform.Find("Viewport");
                if (viewportObj != null)
                {
                    viewportObj.gameObject.layer = 5;
                    var vRt = viewportObj.GetComponent<RectTransform>();
                    vRt.anchorMin = Vector2.zero;
                    vRt.anchorMax = Vector2.one;
                    vRt.offsetMin = Vector2.zero;
                    vRt.offsetMax = Vector2.zero;
                    vRt.pivot = new Vector2(0.5f, 0.5f);

                    // Make Viewport completely transparent
                    var vpImg = viewportObj.GetComponent<Image>();
                    if (vpImg != null)
                    {
                        vpImg.color = new Color(1f, 1f, 1f, 0f);
                        vpImg.raycastTarget = false;
                    }

                    // Use RectMask2D for clean masking
                    var mask = viewportObj.GetComponent<Mask>();
                    if (mask != null) Object.DestroyImmediate(mask);

                    if (viewportObj.GetComponent<RectMask2D>() == null)
                    {
                        viewportObj.gameObject.AddComponent<RectMask2D>();
                    }

                    sr.viewport = vRt;
                }

                sr.content = gridRt;
                sr.horizontal = false;
                sr.vertical = true;
                sr.movementType = ScrollRect.MovementType.Elastic;
                sr.elasticity = 0.1f;
                sr.inertia = true;
                sr.decelerationRate = 0.135f;
                sr.scrollSensitivity = 30f;
            }

            if (controller != null)
            {
                controller.buttonParent = grid.transform;
                EditorUtility.SetDirty(controller);
            }

            Debug.Log("[LevelSelect] Configured dynamic scrollable LevelGrid with ContentSizeFitter.");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ──────────────────────────────────────────────
    //  GAMEPLAY SCENE
    // ──────────────────────────────────────────────
    public static void FixGamePlayScene()
    {
        const string scenePath = "Assets/Scenes/GamePlay.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError("[SceneSetupUtility] Cannot open GamePlay scene."); return; }

        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("[GamePlay] Canvas not found."); return; }

        var gm = Object.FindFirstObjectByType<GameManager>();
        var hud = Object.FindFirstObjectByType<HUDController>();
        var winScreen = Object.FindFirstObjectByType<WinScreenController>();
        var buttonSprite = LoadSprite(SpriteButtonPath);
        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        var goldStarSprite = LoadSprite(SpriteGoldStarPath);
        var debossedStarSprite = LoadSprite(SpriteDebossedStarPath);

        // 1️⃣ Find or create HUD_Panel
        var hudPanel = GameObject.Find("HUD_Panel");
        if (hudPanel == null)
        {
            hudPanel = new GameObject("HUD_Panel", typeof(RectTransform));
            hudPanel.transform.SetParent(canvas.transform, false);
            var hudRt = hudPanel.GetComponent<RectTransform>();
            hudRt.anchorMin = Vector2.zero;
            hudRt.anchorMax = Vector2.one;
            hudRt.sizeDelta = Vector2.zero;
        }

        // 2️⃣ In-Game Pause Button (Top-Left)
        var pauseBtnObj = GameObject.Find("HUD_PauseButton");
        if (pauseBtnObj == null)
        {
            pauseBtnObj = new GameObject("HUD_PauseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            pauseBtnObj.transform.SetParent(hudPanel.transform, false);

            var rt = pauseBtnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(50f, -60f);
            rt.sizeDelta = new Vector2(100f, 100f);

            var img = pauseBtnObj.GetComponent<Image>();
            if (buttonSprite != null)
            {
                img.sprite = buttonSprite;
                img.type = Image.Type.Sliced;
            }
            img.color = new Color(0.2f, 0.28f, 0.36f, 0.95f);

            var btn = pauseBtnObj.GetComponent<Button>();
            btn.targetGraphic = img;

            var labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObj.transform.SetParent(pauseBtnObj.transform, false);
            var labelRt = labelObj.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.sizeDelta = Vector2.zero;

            var tmp = labelObj.GetComponent<TextMeshProUGUI>();
            tmp.text = "II";
            tmp.fontSize = 38f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            if (fontAsset != null) tmp.font = fontAsset;

            if (hud != null)
            {
                UnityEventTools.AddPersistentListener(btn.onClick, hud.OnPauseClicked);
            }
            else if (gm != null)
            {
                UnityEventTools.AddPersistentListener(btn.onClick, gm.PauseGame);
            }

            Debug.Log("[GamePlay] Created in-game HUD_PauseButton.");
        }
        else
        {
            var tmp = pauseBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = "II";
                tmp.fontStyle = FontStyles.Bold;
                if (fontAsset != null) tmp.font = fontAsset;
            }
        }

        // 3️⃣ In-Game Bottom Action Bar (Undo, Hint, Restart)
        var actionBarObj = GameObject.Find("HUD_ActionBar");
        var bulbSprite = LoadSprite(SpriteLightBulbPath);

        if (actionBarObj == null)
        {
            actionBarObj = new GameObject("HUD_ActionBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            actionBarObj.transform.SetParent(hudPanel.transform, false);

            var rt = actionBarObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 70f);
            rt.sizeDelta = new Vector2(640f, 110f);

            var hlg = actionBarObj.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 20f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Undo Button
            var undoBtn = CreateActionButton("UndoButton", "UNDO", new Color(0.18f, 0.52f, 0.85f, 1f),
                actionBarObj.transform, buttonSprite, fontAsset, new Vector2(210f, 100f));
            if (hud != null)
            {
                UnityEventTools.AddPersistentListener(undoBtn.onClick, hud.OnUndoClicked);
            }
            else if (gm != null)
            {
                UnityEventTools.AddPersistentListener(undoBtn.onClick, gm.Undo);
            }

            // Lightbulb Hint Button (starts hidden, appears at minMoves + 25)
            var hintBtn = CreateIconButton("HintButton", bulbSprite, new Color(0.95f, 0.72f, 0.12f, 1f),
                actionBarObj.transform, buttonSprite, new Vector2(110f, 100f), new Vector2(64f, 64f));
            if (hud != null)
            {
                UnityEventTools.AddPersistentListener(hintBtn.onClick, hud.OnHintClicked);
                hud.hintButton = hintBtn;
                EditorUtility.SetDirty(hud);
            }
            hintBtn.gameObject.SetActive(false);

            // Restart Button
            var restartBtn = CreateActionButton("RestartButton", "RESTART", new Color(0.85f, 0.45f, 0.25f, 1f),
                actionBarObj.transform, buttonSprite, fontAsset, new Vector2(210f, 100f));
            if (hud != null)
            {
                UnityEventTools.AddPersistentListener(restartBtn.onClick, hud.OnRestartClicked);
            }
            else if (gm != null)
            {
                UnityEventTools.AddPersistentListener(restartBtn.onClick, gm.RestartLevel);
            }

            Debug.Log("[GamePlay] Created HUD_ActionBar with Undo, Hint, and Restart buttons.");
        }
        else
        {
            var rt = actionBarObj.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(640f, 110f);

            var hlg = actionBarObj.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null) hlg.spacing = 20f;

            var undoObj = actionBarObj.transform.Find("UndoButton");
            if (undoObj != null)
            {
                var undoRt = undoObj.GetComponent<RectTransform>();
                if (undoRt != null) undoRt.sizeDelta = new Vector2(210f, 100f);
                var tmp = undoObj.GetComponentInChildren<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = "UNDO";
                    if (fontAsset != null) tmp.font = fontAsset;
                }
            }

            var restartObj = actionBarObj.transform.Find("RestartButton");
            if (restartObj != null)
            {
                var restartRt = restartObj.GetComponent<RectTransform>();
                if (restartRt != null) restartRt.sizeDelta = new Vector2(210f, 100f);
                var tmp = restartObj.GetComponentInChildren<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = "RESTART";
                    if (fontAsset != null) tmp.font = fontAsset;
                }
            }

            var hintObj = actionBarObj.transform.Find("HintButton");
            Button hintBtn;
            if (hintObj == null)
            {
                hintBtn = CreateIconButton("HintButton", bulbSprite, new Color(0.95f, 0.72f, 0.12f, 1f),
                    actionBarObj.transform, buttonSprite, new Vector2(110f, 100f), new Vector2(64f, 64f));
                hintBtn.transform.SetSiblingIndex(1); // Place between Undo and Restart
                if (hud != null)
                {
                    UnityEventTools.AddPersistentListener(hintBtn.onClick, hud.OnHintClicked);
                }
            }
            else
            {
                hintBtn = hintObj.GetComponent<Button>();
                var iconTr = hintObj.Find("Icon");
                if (iconTr != null)
                {
                    var iconImg = iconTr.GetComponent<Image>();
                    if (iconImg != null && bulbSprite != null) iconImg.sprite = bulbSprite;
                }
            }

            if (hud != null)
            {
                hud.hintButton = hintBtn;
                EditorUtility.SetDirty(hud);
            }

            if (hintBtn != null)
            {
                hintBtn.gameObject.SetActive(false);
            }
        }

        // 4️⃣ 3-Star UI in WinScreen_Panel
        var winPanelObj = GameObject.Find("WinScreen_Panel");
        if (winPanelObj != null && winScreen != null)
        {
            var starsContainer = winPanelObj.transform.Find("WinScreen_Stars");
            Image[] starImgs = new Image[3];

            if (starsContainer == null)
            {
                var starsObj = new GameObject("WinScreen_Stars", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                starsObj.transform.SetParent(winPanelObj.transform, false);

                var rt = starsObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 75f);
                rt.sizeDelta = new Vector2(440f, 140f);

                var hlg = starsObj.GetComponent<HorizontalLayoutGroup>();
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.spacing = 25f;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                // 3 Stars: Star_1, Star_2 (hero), Star_3
                starImgs[0] = CreateStarImage("Star_1", starsObj.transform, goldStarSprite, new Vector2(100f, 100f));
                starImgs[1] = CreateStarImage("Star_2", starsObj.transform, goldStarSprite, new Vector2(130f, 130f));
                starImgs[2] = CreateStarImage("Star_3", starsObj.transform, goldStarSprite, new Vector2(100f, 100f));

                Debug.Log("[GamePlay] Created WinScreen_Stars 3-star display container.");
            }
            else
            {
                var s1 = starsContainer.Find("Star_1");
                var s2 = starsContainer.Find("Star_2");
                var s3 = starsContainer.Find("Star_3");
                if (s1 != null) starImgs[0] = s1.GetComponent<Image>();
                if (s2 != null) starImgs[1] = s2.GetComponent<Image>();
                if (s3 != null) starImgs[2] = s3.GetComponent<Image>();
            }

            // Rating Text ("PERFECT!", "GREAT!", "CLEARED!")
            var ratingObj = winPanelObj.transform.Find("WinScreen_RatingText");
            TextMeshProUGUI ratingTmp = null;
            if (ratingObj == null)
            {
                var rObj = new GameObject("WinScreen_RatingText", typeof(RectTransform), typeof(TextMeshProUGUI));
                rObj.transform.SetParent(winPanelObj.transform, false);

                var rt = rObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -10f);
                rt.sizeDelta = new Vector2(500f, 70f);

                ratingTmp = rObj.GetComponent<TextMeshProUGUI>();
                ratingTmp.text = "PERFECT!";
                ratingTmp.fontSize = 46f;
                ratingTmp.fontStyle = FontStyles.Bold;
                ratingTmp.alignment = TextAlignmentOptions.Center;
                ratingTmp.color = new Color(1f, 0.85f, 0.25f, 1f);
                if (fontAsset != null) ratingTmp.font = fontAsset;

                Debug.Log("[GamePlay] Created WinScreen_RatingText element.");
            }
            else
            {
                ratingTmp = ratingObj.GetComponent<TextMeshProUGUI>();
            }

            // Wire WinScreenController references only if not set (preserves manual inspector settings)
            if (winScreen.starImages == null || winScreen.starImages.Length == 0 || winScreen.starImages[0] == null)
            {
                winScreen.starImages = starImgs;
            }
            if (winScreen.filledStarSprite == null && goldStarSprite != null)
            {
                winScreen.filledStarSprite = goldStarSprite;
            }
            if (winScreen.emptyStarSprite == null && debossedStarSprite != null)
            {
                winScreen.emptyStarSprite = debossedStarSprite;
            }
            if (winScreen.ratingText == null)
            {
                winScreen.ratingText = ratingTmp;
            }
            EditorUtility.SetDirty(winScreen);
            Debug.Log("[GamePlay] Wired 3-star references to WinScreenController.");
        }

        // 5️⃣ Pause Menu Modal Overlay
        var pausePanelObj = GameObject.Find("PauseMenu_Panel");
        PauseMenuController pauseController = null;
        if (pausePanelObj == null)
        {
            pausePanelObj = new GameObject("PauseMenu_Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(PauseMenuController));
            pausePanelObj.transform.SetParent(canvas.transform, false);

            var rt = pausePanelObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            var bg = pausePanelObj.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.8f);

            pauseController = pausePanelObj.GetComponent<PauseMenuController>();
            pauseController.pausePanel = pausePanelObj;

            // Card
            var cardObj = new GameObject("ModalCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardObj.transform.SetParent(pausePanelObj.transform, false);
            var cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(680f, 760f);

            var cardImg = cardObj.GetComponent<Image>();
            if (buttonSprite != null)
            {
                cardImg.sprite = buttonSprite;
                cardImg.type = Image.Type.Sliced;
            }
            cardImg.color = new Color(0.12f, 0.16f, 0.22f, 0.98f);

            // Title
            var titleObj = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(cardObj.transform, false);
            var titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -50f);
            titleRt.sizeDelta = new Vector2(500f, 80f);

            var titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
            titleTmp.text = "PAUSED";
            titleTmp.fontSize = 58f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(1f, 0.85f, 0.3f, 1f);
            if (fontAsset != null) titleTmp.font = fontAsset;

            // Button Container
            var btnContainer = new GameObject("Buttons", typeof(RectTransform), typeof(VerticalLayoutGroup));
            btnContainer.transform.SetParent(cardObj.transform, false);
            var bcRt = btnContainer.GetComponent<RectTransform>();
            bcRt.anchorMin = new Vector2(0.5f, 0.5f);
            bcRt.anchorMax = new Vector2(0.5f, 0.5f);
            bcRt.pivot = new Vector2(0.5f, 0.5f);
            bcRt.anchoredPosition = new Vector2(0f, -40f);
            bcRt.sizeDelta = new Vector2(520f, 500f);

            var vlg = btnContainer.GetComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.spacing = 22f;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            // 1. Resume
            var resumeBtn = CreateActionButton("ResumeBtn", "RESUME", new Color(0.2f, 0.75f, 0.42f, 1f),
                btnContainer.transform, buttonSprite, fontAsset, new Vector2(480f, 90f));
            UnityEventTools.AddPersistentListener(resumeBtn.onClick, pauseController.OnResumeClicked);

            // 2. Restart Level
            var restartModalBtn = CreateActionButton("RestartBtn", "RESTART LEVEL", new Color(0.22f, 0.58f, 0.92f, 1f),
                btnContainer.transform, buttonSprite, fontAsset, new Vector2(480f, 90f));
            UnityEventTools.AddPersistentListener(restartModalBtn.onClick, pauseController.OnRestartClicked);

            // 3. Level Select
            var levelSelectBtn = CreateActionButton("LevelSelectBtn", "LEVEL SELECT", new Color(0.95f, 0.6f, 0.2f, 1f),
                btnContainer.transform, buttonSprite, fontAsset, new Vector2(480f, 90f));
            UnityEventTools.AddPersistentListener(levelSelectBtn.onClick, pauseController.OnLevelSelectClicked);

            // 4. Main Menu
            var homeBtn = CreateActionButton("HomeBtn", "MAIN MENU", new Color(0.85f, 0.32f, 0.32f, 1f),
                btnContainer.transform, buttonSprite, fontAsset, new Vector2(480f, 90f));
            UnityEventTools.AddPersistentListener(homeBtn.onClick, pauseController.OnHomeClicked);

            pausePanelObj.SetActive(false);
            Debug.Log("[GamePlay] Created PauseMenu_Panel overlay modal.");
        }
        else
        {
            pauseController = pausePanelObj.GetComponent<PauseMenuController>();
        }

        // 6️⃣ Wire pauseController to GameManager
        if (gm != null && pauseController != null)
        {
            gm.pauseMenuController = pauseController;
            EditorUtility.SetDirty(gm);
            Debug.Log("[GamePlay] Linked PauseMenuController to GameManager.");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static Image CreateStarImage(string name, Transform parent, Sprite sprite, Vector2 size)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);

        var rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = size;

        var img = obj.GetComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
        }
        img.preserveAspect = true;
        img.color = Color.white;

        return img;
    }

    private static Button CreateActionButton(string name, string text, Color color, Transform parent,
        Sprite buttonSprite, TMP_FontAsset fontAsset, Vector2 size)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        var rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = size;

        var img = obj.GetComponent<Image>();
        if (buttonSprite != null)
        {
            img.sprite = buttonSprite;
            img.type = Image.Type.Sliced;
        }
        img.color = color;

        var btn = obj.GetComponent<Button>();
        btn.targetGraphic = img;

        var labelObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObj.transform.SetParent(obj.transform, false);
        var labelRt = labelObj.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.sizeDelta = Vector2.zero;

        var tmp = labelObj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 32f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        if (fontAsset != null) tmp.font = fontAsset;

        return btn;
    }

    private static Button CreateIconButton(string name, Sprite iconSprite, Color bgColor, Transform parent,
        Sprite buttonSprite, Vector2 size, Vector2 iconSize)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        var rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = size;

        var img = obj.GetComponent<Image>();
        if (buttonSprite != null)
        {
            img.sprite = buttonSprite;
            img.type = Image.Type.Sliced;
        }
        img.color = bgColor;

        var btn = obj.GetComponent<Button>();
        btn.targetGraphic = img;

        if (iconSprite != null)
        {
            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(obj.transform, false);
            var iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = iconSize;

            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }

        return btn;
    }

    private static Sprite LoadSprite(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null) return sprite;

        var all = AssetDatabase.LoadAllAssetsAtPath(path);
        if (all != null)
        {
            foreach (var item in all)
            {
                if (item is Sprite s) return s;
            }
        }
        return null;
    }
}

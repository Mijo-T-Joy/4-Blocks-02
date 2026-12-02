using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Dockable Editor window for configuring the global TextMeshPro font family and
/// selecting which FontStyles apply globally across scenes and UI prefabs.
///
/// Open via: Tools -> 4Blocks -> Global Font Settings
/// </summary>
public class GlobalFontSettingsWindow : EditorWindow
{
    private const string ThemeAssetPath = "Assets/Resources/GlobalFontTheme.asset";
    private const string DefaultFontAssetPath = "Assets/Font/TiltWarp-Regular SDF_Outline.asset";
    private const string ScenesFolder = "Assets/Scenes";
    private const string PrefabsFolder = "Assets/Prefabs";

    private GlobalFontTheme theme;
    private bool autoReflectInOpenScene = true;
    private Vector2 scrollPos;
    private Vector2 sceneListScroll;
    private bool showSceneBreakdown = true;
    private string statusMessage = string.Empty;
    private MessageType statusType = MessageType.Info;

    [MenuItem("Tools/4Blocks/Global Font Settings", false, 21)]
    [MenuItem("Window/4Blocks/Global Font Settings", false, 21)]
    public static void OpenWindow()
    {
        GlobalFontSettingsWindow window = GetWindow<GlobalFontSettingsWindow>("Global Font Settings");
        window.minSize = new Vector2(460f, 540f);
        window.LoadOrCreateTheme();
    }

    private void OnEnable()
    {
        LoadOrCreateTheme();
    }

    private void LoadOrCreateTheme()
    {
        theme = AssetDatabase.LoadAssetAtPath<GlobalFontTheme>(ThemeAssetPath);
        if (theme == null)
        {
            theme = CreateThemeAsset();
        }
        else if (theme.fontAsset == null)
        {
            TMP_FontAsset defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultFontAssetPath);
            if (defaultFont != null)
            {
                theme.fontAsset = defaultFont;
                EditorUtility.SetDirty(theme);
                AssetDatabase.SaveAssets();
            }
        }
    }

    private static GlobalFontTheme CreateThemeAsset()
    {
        string dir = Path.GetDirectoryName(ThemeAssetPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        GlobalFontTheme created = CreateInstance<GlobalFontTheme>();
        created.fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultFontAssetPath);
        created.applyGlobalFontStyle = true;
        created.globalFontStyle = FontStyles.Bold;
        created.applyOnSceneLoad = true;

        AssetDatabase.CreateAsset(created, ThemeAssetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        GlobalFontApplier.InvalidateCache();
        return created;
    }

    private void OnGUI()
    {
        if (theme == null)
        {
            LoadOrCreateTheme();
            if (theme == null) return;
        }

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        EditorGUILayout.Space(6);

        EditorGUILayout.LabelField("Global Font & Style Settings", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Choose one Font Family and pick which Font Styles should apply globally.\n" +
            "With 'Auto-Reflect in Open Scene' enabled, every TextMeshPro text in the active scene updates immediately.",
            MessageType.None
        );

        EditorGUILayout.Space(6);

        // Theme asset link
        EditorGUI.BeginDisabledGroup(true);
        EditorGUILayout.ObjectField("Theme Asset", theme, typeof(GlobalFontTheme), false);
        EditorGUI.EndDisabledGroup();

        EditorGUILayout.Space(6);

        EditorGUI.BeginChangeCheck();

        // 1. Font Family
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("1. Global Font Family", EditorStyles.boldLabel);
        TMP_FontAsset newFont = (TMP_FontAsset)EditorGUILayout.ObjectField(
            new GUIContent("Font Asset", "Master TMP_FontAsset applied to all text"),
            theme.fontAsset,
            typeof(TMP_FontAsset),
            false
        );

        if (newFont != theme.fontAsset)
        {
            Undo.RecordObject(theme, "Change Global Font Asset");
            theme.fontAsset = newFont;
            // Clear custom material preset if switching to a font from a different atlas
            if (theme.fontMaterial != null && newFont != null && theme.fontMaterial != newFont.material)
            {
                theme.fontMaterial = null;
            }
        }

        Material newMat = (Material)EditorGUILayout.ObjectField(
            new GUIContent("Material Preset (Optional)", "Leave empty (None) to use the font asset's default material"),
            theme.fontMaterial,
            typeof(Material),
            false
        );
        if (newMat != theme.fontMaterial)
        {
            Undo.RecordObject(theme, "Change Global Font Material");
            theme.fontMaterial = newMat;
        }

        if (theme.fontAsset != null && GUILayout.Button("Reset Material to Font Default", GUILayout.Height(20f)))
        {
            Undo.RecordObject(theme, "Reset Global Font Material");
            theme.fontMaterial = null;
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(6);

        // 2. Global Font Styles Selector
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("2. Global Font Styles", EditorStyles.boldLabel);

        bool newOverrideStyle = EditorGUILayout.ToggleLeft(
            new GUIContent("Apply Selected Font Styles Globally (Uncheck to preserve per-text styles)",
                "When checked, every text in the scene uses the chosen FontStyles below."),
            theme.applyGlobalFontStyle
        );
        if (newOverrideStyle != theme.applyGlobalFontStyle)
        {
            Undo.RecordObject(theme, "Toggle Global Font Style Override");
            theme.applyGlobalFontStyle = newOverrideStyle;
        }

        EditorGUI.BeginDisabledGroup(!theme.applyGlobalFontStyle);
        EditorGUILayout.Space(4);

        FontStyles updatedStyle = DrawFontStyleCheckboxes(theme.globalFontStyle);
        if (updatedStyle != theme.globalFontStyle)
        {
            Undo.RecordObject(theme, "Change Global Font Styles");
            theme.globalFontStyle = updatedStyle;
        }

        EditorGUILayout.Space(4);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Active Style Flags: {FormatFontStyleLabel(theme.globalFontStyle)}", EditorStyles.miniLabel);
        if (GUILayout.Button("Set Normal (Clear All)", GUILayout.Width(140f), GUILayout.Height(20f)))
        {
            Undo.RecordObject(theme, "Clear Global Font Styles");
            theme.globalFontStyle = FontStyles.Normal;
        }
        EditorGUILayout.EndHorizontal();

        EditorGUI.EndDisabledGroup();
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(6);

        // 3. Runtime & Live Sync Options
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("3. Sync & Apply", EditorStyles.boldLabel);

        bool newApplyOnLoad = EditorGUILayout.ToggleLeft(
            new GUIContent("Auto-Apply on Scene Load at Runtime",
                "Also applies this theme dynamically when any scene loads or buttons spawn at runtime."),
            theme.applyOnSceneLoad
        );
        if (newApplyOnLoad != theme.applyOnSceneLoad)
        {
            Undo.RecordObject(theme, "Toggle Runtime Scene Load Font Apply");
            theme.applyOnSceneLoad = newApplyOnLoad;
        }

        autoReflectInOpenScene = EditorGUILayout.ToggleLeft(
            new GUIContent("Auto-Reflect Changes in Current Open Scene",
                "Updates every TextMeshPro text in the currently open scene immediately as you change font or styles."),
            autoReflectInOpenScene
        );

        bool themeEdited = EditorGUI.EndChangeCheck();

        if (themeEdited)
        {
            EditorUtility.SetDirty(theme);
            GlobalFontApplier.InvalidateCache();

            if (autoReflectInOpenScene && !Application.isPlaying)
            {
                int count = ApplyThemeToOpenScene(theme);
                statusMessage = $"Updated {count} text element(s) in '{SceneManager.GetActiveScene().name}'.";
                statusType = MessageType.Info;
            }
        }

        EditorGUILayout.Space(6);

        EditorGUILayout.BeginHorizontal();
        GUI.enabled = theme.fontAsset != null && !Application.isPlaying;
        if (GUILayout.Button("Apply to Current Scene", GUILayout.Height(30f)))
        {
            AssetDatabase.SaveAssets();
            int count = ApplyThemeToOpenScene(theme);
            statusMessage = $"Applied to {count} text element(s) in '{SceneManager.GetActiveScene().name}'.";
            statusType = MessageType.Info;
        }

        if (GUILayout.Button("Apply to All Scenes & UI Prefabs", GUILayout.Height(30f)))
        {
            ApplyThemeToAllScenesAndPrefabs(theme);
        }
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        if (Application.isPlaying)
        {
            if (GUILayout.Button("Refresh Active Runtime Scene", GUILayout.Height(24f)))
            {
                int count = GlobalFontApplier.ApplyToScene(SceneManager.GetActiveScene(), theme);
                statusMessage = $"Refreshed {count} runtime text element(s).";
                statusType = MessageType.Info;
            }
        }

        EditorGUILayout.EndVertical();

        if (!string.IsNullOrEmpty(statusMessage))
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.HelpBox(statusMessage, statusType);
        }

        // 4. Current Scene Text Overview
        EditorGUILayout.Space(6);
        DrawCurrentSceneTextList();

        EditorGUILayout.EndScrollView();
    }

    private FontStyles DrawFontStyleCheckboxes(FontStyles current)
    {
        EditorGUILayout.BeginHorizontal();
        current = ToggleStyleFlag(current, FontStyles.Bold, "Bold");
        current = ToggleStyleFlag(current, FontStyles.Italic, "Italic");
        current = ToggleStyleFlag(current, FontStyles.Underline, "Underline");
        current = ToggleStyleFlag(current, FontStyles.Strikethrough, "Strike");
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        bool wasUpper = (current & FontStyles.UpperCase) != 0;
        bool wasLower = (current & FontStyles.LowerCase) != 0;
        bool wasSmall = (current & FontStyles.SmallCaps) != 0;

        bool isUpper = GUILayout.Toggle(wasUpper, "UPPERCASE", EditorStyles.miniButtonLeft, GUILayout.Height(22f));
        bool isLower = GUILayout.Toggle(wasLower, "lowercase", EditorStyles.miniButtonMid, GUILayout.Height(22f));
        bool isSmall = GUILayout.Toggle(wasSmall, "Small Caps", EditorStyles.miniButtonRight, GUILayout.Height(22f));

        // Text case flags are mutually exclusive in TextMeshPro
        if (isUpper != wasUpper)
        {
            current = SetFlag(current, FontStyles.UpperCase, isUpper);
            if (isUpper) current = SetFlag(SetFlag(current, FontStyles.LowerCase, false), FontStyles.SmallCaps, false);
        }
        else if (isLower != wasLower)
        {
            current = SetFlag(current, FontStyles.LowerCase, isLower);
            if (isLower) current = SetFlag(SetFlag(current, FontStyles.UpperCase, false), FontStyles.SmallCaps, false);
        }
        else if (isSmall != wasSmall)
        {
            current = SetFlag(current, FontStyles.SmallCaps, isSmall);
            if (isSmall) current = SetFlag(SetFlag(current, FontStyles.UpperCase, false), FontStyles.LowerCase, false);
        }
        EditorGUILayout.EndHorizontal();

        return current;
    }

    private static FontStyles ToggleStyleFlag(FontStyles current, FontStyles flag, string label)
    {
        bool hasFlag = (current & flag) != 0;
        bool next = GUILayout.Toggle(hasFlag, label, "Button", GUILayout.Height(24f));
        return SetFlag(current, flag, next);
    }

    private static FontStyles SetFlag(FontStyles value, FontStyles flag, bool enabled)
    {
        return enabled ? (value | flag) : (value & ~flag);
    }

    private static string FormatFontStyleLabel(FontStyles styles)
    {
        return styles == FontStyles.Normal ? "Normal (None)" : styles.ToString();
    }

    private void DrawCurrentSceneTextList()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.isLoaded) return;

        List<TMP_Text> allTexts = CollectSceneTexts(scene);
        showSceneBreakdown = EditorGUILayout.Foldout(
            showSceneBreakdown,
            $"Current Scene Text Elements ({allTexts.Count} found in '{scene.name}')",
            true
        );

        if (!showSceneBreakdown || allTexts.Count == 0) return;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        sceneListScroll = EditorGUILayout.BeginScrollView(sceneListScroll, GUILayout.MaxHeight(190f));
        foreach (TMP_Text t in allTexts)
        {
            if (t == null) continue;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(t.gameObject.name, EditorStyles.linkLabel, GUILayout.Width(170f)))
            {
                Selection.activeGameObject = t.gameObject;
                EditorGUIUtility.PingObject(t.gameObject);
            }
            string fontName = t.font != null ? t.font.name : "<None>";
            EditorGUILayout.LabelField(fontName, EditorStyles.miniLabel, GUILayout.Width(170f));
            EditorGUILayout.LabelField(FormatFontStyleLabel(t.fontStyle), EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private static List<TMP_Text> CollectSceneTexts(Scene scene)
    {
        List<TMP_Text> list = new List<TMP_Text>();
        if (!scene.isLoaded) return list;

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] == null) continue;
            TMP_Text[] found = roots[i].GetComponentsInChildren<TMP_Text>(true);
            list.AddRange(found);
        }
        return list;
    }

    public static int ApplyThemeToOpenScene(GlobalFontTheme targetTheme)
    {
        if (targetTheme == null) return 0;
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.isLoaded) return 0;

        List<TMP_Text> texts = CollectSceneTexts(scene);
        int changedCount = 0;

        foreach (TMP_Text tmp in texts)
        {
            if (tmp == null) continue;
            Undo.RecordObject(tmp, "Apply Global Font Theme");
            if (GlobalFontApplier.ApplyToText(tmp, targetTheme))
            {
                EditorUtility.SetDirty(tmp);
                changedCount++;
            }
        }

        if (changedCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        return texts.Count;
    }

    private void ApplyThemeToAllScenesAndPrefabs(GlobalFontTheme targetTheme)
    {
        if (targetTheme == null || targetTheme.fontAsset == null)
        {
            statusMessage = "Assign a Font Asset first before applying to all scenes.";
            statusType = MessageType.Warning;
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        AssetDatabase.SaveAssets();
        string originalScenePath = SceneManager.GetActiveScene().path;

        int totalTextsUpdated = 0;
        int scenesModified = 0;
        int prefabsModified = 0;

        // 1. Update all scene files in Assets/Scenes
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { ScenesFolder });
        foreach (string guid in sceneGuids)
        {
            string scenePath = AssetDatabase.GUIDToAssetPath(guid);
            Scene loaded = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            List<TMP_Text> texts = CollectSceneTexts(loaded);

            bool sceneDirty = false;
            foreach (TMP_Text tmp in texts)
            {
                if (GlobalFontApplier.ApplyToText(tmp, targetTheme))
                {
                    EditorUtility.SetDirty(tmp);
                    totalTextsUpdated++;
                    sceneDirty = true;
                }
            }

            if (sceneDirty)
            {
                EditorSceneManager.SaveScene(loaded);
                scenesModified++;
            }
        }

        // Restore original open scene
        if (!string.IsNullOrEmpty(originalScenePath))
        {
            EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
        }

        // 2. Update all UI prefabs
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabsFolder });
        foreach (string guid in prefabGuids)
        {
            string prefabPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) continue;

            try
            {
                TMP_Text[] prefabTexts = root.GetComponentsInChildren<TMP_Text>(true);
                bool prefabDirty = false;
                for (int i = 0; i < prefabTexts.Length; i++)
                {
                    if (GlobalFontApplier.ApplyToText(prefabTexts[i], targetTheme))
                    {
                        totalTextsUpdated++;
                        prefabDirty = true;
                    }
                }

                if (prefabDirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    prefabsModified++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();

        statusMessage = $"Applied global font & styles across {scenesModified} scene(s) and {prefabsModified} prefab(s) ({totalTextsUpdated} text change(s)).";
        statusType = MessageType.Info;
    }
}

/// <summary>
/// Custom Inspector on GlobalFontTheme assets providing quick access to the
/// Global Font Settings window and one-click Apply to Open Scene.
/// </summary>
[CustomEditor(typeof(GlobalFontTheme))]
public class GlobalFontThemeInspector : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();
        bool changed = EditorGUI.EndChangeCheck();

        GlobalFontTheme theme = (GlobalFontTheme)target;

        if (changed)
        {
            GlobalFontApplier.InvalidateCache();
            if (!Application.isPlaying)
            {
                GlobalFontSettingsWindow.ApplyThemeToOpenScene(theme);
            }
            else
            {
                GlobalFontApplier.ApplyToScene(SceneManager.GetActiveScene(), theme);
            }
        }

        EditorGUILayout.Space(8);
        if (GUILayout.Button("Open Global Font Settings Window", GUILayout.Height(28f)))
        {
            GlobalFontSettingsWindow.OpenWindow();
        }

        if (!Application.isPlaying && GUILayout.Button("Apply to Current Scene", GUILayout.Height(24f)))
        {
            GlobalFontSettingsWindow.ApplyThemeToOpenScene(theme);
        }
    }
}

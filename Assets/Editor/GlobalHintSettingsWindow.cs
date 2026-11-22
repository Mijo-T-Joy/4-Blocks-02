using System;
using System.IO;
using UnityEngine;
using UnityEditor;

/// <summary>
/// Unity Editor window to configure the Light Bulb Hint Trigger move count globally
/// and manage per-level overrides.
///
/// Priority Rule:
///   1. Per-Level Override: If LevelData.customHintExtraMoves > 0, it is used first.
///   2. Global Setting: If customHintExtraMoves == 0, LevelRegistry.globalHintThresholdExtraMoves is used.
/// </summary>
public class GlobalHintSettingsWindow : EditorWindow
{
    private const string RegistryPath = "Assets/Scripts/Data/Levels/MainLevelRegistry.asset";

    private LevelRegistry registry;
    private int globalExtraMoves = 25;
    private Vector2 scrollPos;
    private string statusMessage = "";
    private MessageType statusType = MessageType.Info;

    [MenuItem("Tools/4Blocks/Global Hint Trigger Settings", false, 20)]
    [MenuItem("Window/4Blocks/Global Hint Trigger Settings", false, 20)]
    public static void OpenWindow()
    {
        var window = GetWindow<GlobalHintSettingsWindow>("Hint Settings");
        window.minSize = new Vector2(480f, 520f);
        window.LoadSettings();
    }

    private void OnEnable()
    {
        LoadSettings();
    }

    public void LoadSettings()
    {
        registry = AssetDatabase.LoadAssetAtPath<LevelRegistry>(RegistryPath);
        if (registry != null)
        {
            globalExtraMoves = registry.globalHintThresholdExtraMoves > 0 
                ? registry.globalHintThresholdExtraMoves 
                : 25;
            statusMessage = "Loaded settings from MainLevelRegistry.";
            statusType = MessageType.Info;
        }
        else
        {
            statusMessage = "MainLevelRegistry asset not found at " + RegistryPath;
            statusType = MessageType.Error;
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("💡 Light Bulb Hint Trigger Settings", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Priority Order:\n" +
            "1. Level-wise override: If a level has a custom move count > 0, it takes precedence.\n" +
            "2. Global setting: All other levels automatically use the global move count configured below.",
            MessageType.None
        );

        EditorGUILayout.Space(8);

        if (registry == null)
        {
            EditorGUILayout.HelpBox("Could not find MainLevelRegistry at: " + RegistryPath, MessageType.Error);
            if (GUILayout.Button("Retry Load", GUILayout.Height(28)))
            {
                LoadSettings();
            }
            return;
        }

        DrawGlobalConfigSection();

        EditorGUILayout.Space(10);
        DrawStatusMessage();

        EditorGUILayout.Space(10);
        DrawLevelOverridesSection();
    }

    private void DrawGlobalConfigSection()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Global Configuration (Applies to All Levels)", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Global Extra Moves:", GUILayout.Width(140));
        globalExtraMoves = EditorGUILayout.IntSlider(globalExtraMoves, 1, 50);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.HelpBox(
            string.Format("Formula: Player Move Count >= (Level 3-Star Min Moves + {0})\n" +
                          "Example: On an 8-move level, the 💡 button appears at {1} moves.",
                          globalExtraMoves, 8 + globalExtraMoves),
            MessageType.Info
        );

        EditorGUILayout.Space(4);
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Apply Global Setting", GUILayout.Height(30)))
        {
            ApplyGlobalSetting();
        }

        if (GUILayout.Button("Reset All Levels to Use Global", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog(
                "Reset All Level Overrides?",
                string.Format("This will clear any level-specific overrides so all {0} levels use the global setting (+{1} moves).",
                    registry.levels != null ? registry.levels.Length : 0, globalExtraMoves),
                "Reset to Global", "Cancel"))
            {
                ResetAllLevelsToGlobal();
            }
        }

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }

    private void ApplyGlobalSetting()
    {
        if (registry == null) return;

        Undo.RecordObject(registry, "Change Global Hint Trigger");
        registry.globalHintThresholdExtraMoves = globalExtraMoves;
        EditorUtility.SetDirty(registry);
        AssetDatabase.SaveAssets();

        statusMessage = string.Format("Successfully saved global trigger to +{0} moves in MainLevelRegistry!", globalExtraMoves);
        statusType = MessageType.Info;
        Debug.Log("[HintSettings] " + statusMessage);
    }

    private void ResetAllLevelsToGlobal()
    {
        if (registry == null || registry.levels == null) return;

        int count = 0;
        foreach (var lvl in registry.levels)
        {
            if (lvl != null && lvl.customHintExtraMoves != 0)
            {
                Undo.RecordObject(lvl, "Reset Level Hint Override");
                lvl.customHintExtraMoves = 0;
                EditorUtility.SetDirty(lvl);
                count++;
            }
        }

        AssetDatabase.SaveAssets();
        statusMessage = string.Format("Reset {0} level overrides. All levels now use the global +{1} moves setting.", count, globalExtraMoves);
        statusType = MessageType.Info;
    }

    private void DrawStatusMessage()
    {
        if (!string.IsNullOrEmpty(statusMessage))
        {
            EditorGUILayout.HelpBox(statusMessage, statusType);
        }
    }

    private void DrawLevelOverridesSection()
    {
        if (registry.levels == null || registry.levels.Length == 0) return;

        EditorGUILayout.LabelField("Level Overview & Per-Level Overrides", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Set 'Custom Extra' to 0 to use the Global setting.", EditorStyles.miniLabel);

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos, EditorStyles.helpBox, GUILayout.Height(280));

        // Header
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Level", EditorStyles.boldLabel, GUILayout.Width(70));
        EditorGUILayout.LabelField("3★ Min", EditorStyles.boldLabel, GUILayout.Width(50));
        EditorGUILayout.LabelField("Custom Extra", EditorStyles.boldLabel, GUILayout.Width(90));
        EditorGUILayout.LabelField("Status / Effective Trigger", EditorStyles.boldLabel, GUILayout.ExpandWidth(true));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(2);

        bool anyModified = false;

        for (int i = 0; i < registry.levels.Length; i++)
        {
            var level = registry.levels[i];
            if (level == null) continue;

            EditorGUILayout.BeginHorizontal();

            // Name
            string name = string.IsNullOrEmpty(level.levelName) ? ("Level " + (i + 1)) : level.levelName;
            EditorGUILayout.LabelField(name, GUILayout.Width(70));

            // Min moves
            int minMoves = level.threeStarMoves > 0 ? level.threeStarMoves : 9;
            EditorGUILayout.LabelField(minMoves.ToString(), GUILayout.Width(50));

            // Custom extra field
            EditorGUI.BeginChangeCheck();
            int newCustom = EditorGUILayout.IntField(level.customHintExtraMoves, GUILayout.Width(80));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(level, "Edit Level Hint Extra Moves");
                level.customHintExtraMoves = Mathf.Max(0, newCustom);
                EditorUtility.SetDirty(level);
                anyModified = true;
            }

            // Effective status display
            if (level.customHintExtraMoves > 0)
            {
                int trigger = minMoves + level.customHintExtraMoves;
                GUI.color = new Color(1f, 0.85f, 0.4f);
                EditorGUILayout.LabelField(string.Format("Custom: +{0} (Trigger at {1} moves)", level.customHintExtraMoves, trigger), GUILayout.ExpandWidth(true));
                GUI.color = Color.white;

                if (GUILayout.Button("Clear", GUILayout.Width(45)))
                {
                    Undo.RecordObject(level, "Clear Level Hint Override");
                    level.customHintExtraMoves = 0;
                    EditorUtility.SetDirty(level);
                    anyModified = true;
                }
            }
            else
            {
                int trigger = minMoves + globalExtraMoves;
                GUI.color = new Color(0.7f, 1f, 0.7f);
                EditorGUILayout.LabelField(string.Format("Global: +{0} (Trigger at {1} moves)", globalExtraMoves, trigger), GUILayout.ExpandWidth(true));
                GUI.color = Color.white;
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();

        if (anyModified)
        {
            AssetDatabase.SaveAssets();
        }
    }
}

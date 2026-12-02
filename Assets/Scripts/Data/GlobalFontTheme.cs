using UnityEngine;
using TMPro;

/// <summary>
/// Central ScriptableObject storing the global font family, optional material preset,
/// and global FontStyles selection applied across scenes and UI prefabs.
///
/// Stored at: Assets/Resources/GlobalFontTheme.asset
/// Managed via: Tools -> 4Blocks -> Global Font Settings
/// </summary>
[CreateAssetMenu(fileName = "GlobalFontTheme", menuName = "4Blocks/Global Font Theme")]
public class GlobalFontTheme : ScriptableObject
{
    // ──────────────────────────────────────────────
    //  GLOBAL FONT FAMILY
    // ──────────────────────────────────────────────

    [Header("Global Font Family")]
    [Tooltip("Master TextMeshPro font asset applied to all UI text elements")]
    public TMP_FontAsset fontAsset;

    [Tooltip("Optional material preset (leave None to use the selected font's default material)")]
    public Material fontMaterial;

    // ──────────────────────────────────────────────
    //  GLOBAL FONT STYLES
    // ──────────────────────────────────────────────

    [Header("Global Font Styles")]
    [Tooltip("If enabled, forces the chosen Global Font Style flags onto every text element. If disabled, each text keeps its own style (Bold/Normal/etc.).")]
    public bool applyGlobalFontStyle = true;

    [Tooltip("Global TextMeshPro font style flags applied when Apply Global Font Style is enabled")]
    public FontStyles globalFontStyle = FontStyles.Bold;

    // ──────────────────────────────────────────────
    //  RUNTIME BEHAVIOR
    // ──────────────────────────────────────────────

    [Header("Runtime Auto-Sync")]
    [Tooltip("Automatically apply this font theme whenever any scene loads at runtime")]
    public bool applyOnSceneLoad = true;
}

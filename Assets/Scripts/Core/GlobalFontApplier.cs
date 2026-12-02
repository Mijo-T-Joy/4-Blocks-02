using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Applies the project's GlobalFontTheme asset across scenes and dynamically spawned UI text.
/// Automatically subscribes to SceneManager.sceneLoaded when enabled in GlobalFontTheme.
/// </summary>
public static class GlobalFontApplier
{
    private const string ThemeResourcePath = "GlobalFontTheme";

    private static GlobalFontTheme cachedTheme;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        GlobalFontTheme theme = GetTheme();
        if (theme != null && theme.applyOnSceneLoad)
        {
            ApplyToScene(scene, theme);
        }
    }

    /// <summary>
    /// Loads the GlobalFontTheme from Resources (cached at runtime).
    /// </summary>
    public static GlobalFontTheme GetTheme()
    {
        if (cachedTheme == null)
        {
            cachedTheme = Resources.Load<GlobalFontTheme>(ThemeResourcePath);
        }
        return cachedTheme;
    }

    /// <summary>
    /// Clears cached theme reference (used by Editor tools when creating/updating the asset).
    /// </summary>
    public static void InvalidateCache()
    {
        cachedTheme = null;
    }

    /// <summary>
    /// Returns true if the active GlobalFontTheme forces a global FontStyles override.
    /// </summary>
    public static bool IsOverridingFontStyle()
    {
        GlobalFontTheme theme = GetTheme();
        return theme != null && theme.applyOnSceneLoad && theme.applyGlobalFontStyle;
    }

    /// <summary>
    /// Applies the active GlobalFontTheme to every TMP_Text in the given scene.
    /// </summary>
    public static int ApplyToScene(Scene scene, GlobalFontTheme explicitTheme = null)
    {
        GlobalFontTheme theme = explicitTheme != null ? explicitTheme : GetTheme();
        if (theme == null || !scene.isLoaded) return 0;

        int updated = 0;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            updated += ApplyToGameObject(roots[i], theme);
        }
        return updated;
    }

    /// <summary>
    /// Applies the GlobalFontTheme to every TMP_Text under a GameObject hierarchy (including inactive children).
    /// </summary>
    public static int ApplyToGameObject(GameObject root, GlobalFontTheme explicitTheme = null)
    {
        if (root == null) return 0;
        GlobalFontTheme theme = explicitTheme != null ? explicitTheme : GetTheme();
        if (theme == null) return 0;

        int updated = 0;
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (ApplyToText(texts[i], theme))
            {
                updated++;
            }
        }
        return updated;
    }

    /// <summary>
    /// Applies the given (or active) GlobalFontTheme to a single TMP_Text component.
    /// </summary>
    public static bool ApplyToText(TMP_Text tmp, GlobalFontTheme explicitTheme = null)
    {
        if (tmp == null) return false;
        GlobalFontTheme theme = explicitTheme != null ? explicitTheme : GetTheme();
        if (theme == null) return false;

        bool changed = false;

        if (theme.fontAsset != null)
        {
            if (tmp.font != theme.fontAsset)
            {
                tmp.font = theme.fontAsset;
                changed = true;
            }

            Material targetMaterial = theme.fontMaterial != null
                ? theme.fontMaterial
                : theme.fontAsset.material;

            if (targetMaterial != null && tmp.fontSharedMaterial != targetMaterial)
            {
                tmp.fontSharedMaterial = targetMaterial;
                changed = true;
            }
        }

        if (theme.applyGlobalFontStyle && tmp.fontStyle != theme.globalFontStyle)
        {
            tmp.fontStyle = theme.globalFontStyle;
            changed = true;
        }

        return changed;
    }
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Master list of all levels in order.
///
/// Both the Level Select scene and the Play scene reference this single
/// asset so the level order is always consistent.
///
/// CREATE IN UNITY:
///   Right-click in Project → Create → 4Blocks → Level Registry
///   Then drag Level_01, Level_02, Level_03, etc. into the levels array.
/// </summary>
[CreateAssetMenu(fileName = "LevelRegistry", menuName = "4Blocks/Level Registry")]
public class LevelRegistry : ScriptableObject
{
    [Header("Global Hint / Assistance Settings")]
    [Tooltip("Default extra moves beyond 3-star rating before the lightbulb hint button appears. Applies globally to all levels unless overridden on a specific LevelData.")]
    public int globalHintThresholdExtraMoves = 25;

    [Header("Levels")]
    [Tooltip("All levels in play order. Index 0 = first level the player sees.")]
    public LevelData[] levels;

    // ──────────────────────────────────────────────
    //  TAB & MODE QUERIES
    // ──────────────────────────────────────────────

    /// <summary>
    /// Returns all level indices matching the specified target matching rule.
    /// requireExactTargetMatch: false for Tab 1 (Any target / no color match),
    /// true for Tab 2 (Exact color match).
    /// </summary>
    public List<int> GetLevelIndices(bool requireExactTargetMatch)
    {
        var list = new List<int>();
        if (levels == null) return list;

        for (int i = 0; i < levels.Length; i++)
        {
            if (levels[i] != null && levels[i].requireExactTargetMatch == requireExactTargetMatch)
            {
                list.Add(i);
            }
        }
        return list;
    }

    /// <summary>
    /// Finds the next level index in the registry with the same color match mode.
    /// Returns -1 if there are no more levels in this mode.
    /// </summary>
    public int GetNextLevelIndexInMode(int currentIndex)
    {
        if (levels == null || currentIndex < 0 || currentIndex >= levels.Length) return -1;
        if (levels[currentIndex] == null) return -1;

        bool targetMode = levels[currentIndex].requireExactTargetMatch;
        for (int i = currentIndex + 1; i < levels.Length; i++)
        {
            if (levels[i] != null && levels[i].requireExactTargetMatch == targetMode)
            {
                return i;
            }
        }
        return -1;
    }
}

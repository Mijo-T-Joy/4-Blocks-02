using UnityEngine;

/// <summary>
/// Static helper that persists level completion using PlayerPrefs.
///
/// KEY FORMAT:
///   "LevelComplete_0" = 1   → Level 0 (first level) is completed
///   "HighestUnlocked" = 2   → Levels 0, 1, 2 are playable
///
/// Level 0 is always unlocked. Completing level N unlocks level N+1.
/// </summary>
public static class LevelProgressManager
{
    private const string COMPLETED_KEY = "LevelComplete_";
    private const string HIGHEST_KEY = "HighestUnlocked";
    private const string STARS_KEY = "LevelStars_";
    private const string BEST_MOVES_KEY = "BestMoves_";
    private const string FREE_PLAY_KEY = "FreePlayMode";
    private const string UNLOCKED_KEY = "LevelUnlocked_";

    // ──────────────────────────────────────────────
    //  SESSION WIN DATA (for LevelComplete scene)
    // ──────────────────────────────────────────────
    public static int LastCompletedLevelIndex { get; set; } = 0;
    public static string LastLevelName { get; set; } = "Level 1";
    public static int LastEarnedStars { get; set; } = 3;
    public static int LastMoveCount { get; set; } = 0;
    public static int LastOptimalMoves { get; set; } = 0;
    public static bool LastUsedHint { get; set; } = false;

    /// <summary>
    /// Returns true if Free Play mode is enabled (removes level selection lock, unlocks all levels).
    /// </summary>
    public static bool IsFreePlayEnabled()
    {
        return PlayerPrefs.GetInt(FREE_PLAY_KEY, 0) == 1;
    }

    /// <summary>
    /// Enables or disables Free Play mode in settings.
    /// </summary>
    public static void SetFreePlayEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(FREE_PLAY_KEY, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Returns the highest level index the player can access.
    /// Level 0 is always unlocked.
    /// </summary>
    public static int GetHighestUnlockedLevel()
    {
        return PlayerPrefs.GetInt(HIGHEST_KEY, 0);
    }

    /// <summary>
    /// Returns true if the given level index is playable.
    /// When Free Play is enabled, all levels are playable.
    /// Level 0 is always unlocked. Completed or explicitly unlocked levels are playable.
    /// </summary>
    public static bool IsLevelUnlocked(int levelIndex)
    {
        if (IsFreePlayEnabled())
        {
            return true;
        }

        if (levelIndex == 0)
        {
            return true;
        }

        if (IsLevelCompleted(levelIndex))
        {
            return true;
        }

        if (PlayerPrefs.GetInt(UNLOCKED_KEY + levelIndex, 0) == 1)
        {
            return true;
        }

        return levelIndex <= GetHighestUnlockedLevel();
    }

    /// <summary>
    /// Explicitly marks a level as unlocked (e.g., first level of a mode tab or next level in sequence).
    /// </summary>
    public static void UnlockLevel(int levelIndex)
    {
        PlayerPrefs.SetInt(UNLOCKED_KEY + levelIndex, 1);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Returns true if the player has already completed this level.
    /// </summary>
    public static bool IsLevelCompleted(int levelIndex)
    {
        return PlayerPrefs.GetInt(COMPLETED_KEY + levelIndex, 0) == 1;
    }

    /// <summary>
    /// Returns the star rating earned for this level (0 = not played/won, 1 to 3 stars).
    /// </summary>
    public static int GetLevelStars(int levelIndex)
    {
        return PlayerPrefs.GetInt(STARS_KEY + levelIndex, 0);
    }

    /// <summary>
    /// Returns the player's personal best (minimum moves) for this level, or 0 if uncompleted.
    /// </summary>
    public static int GetBestMoves(int levelIndex)
    {
        return PlayerPrefs.GetInt(BEST_MOVES_KEY + levelIndex, 0);
    }

    /// <summary>
    /// Saves level completion, star rating, and best move count.
    /// Retains the highest stars and lowest moves if replayed.
    /// </summary>
    public static void SaveLevelResult(int levelIndex, int stars, int moves)
    {
        // Keep highest star count
        int previousStars = GetLevelStars(levelIndex);
        if (stars > previousStars)
        {
            PlayerPrefs.SetInt(STARS_KEY + levelIndex, stars);
        }

        // Keep lowest move count (best score)
        int previousBest = GetBestMoves(levelIndex);
        if (previousBest == 0 || moves < previousBest)
        {
            PlayerPrefs.SetInt(BEST_MOVES_KEY + levelIndex, moves);
        }

        CompleteLevel(levelIndex);
    }

    /// <summary>
    /// Marks a level as completed and unlocks the next one.
    /// Call this when the player wins a level.
    /// </summary>
    public static void CompleteLevel(int levelIndex)
    {
        // Mark this level as completed
        PlayerPrefs.SetInt(COMPLETED_KEY + levelIndex, 1);

        // Unlock the next level if it hasn't been unlocked yet
        int currentHighest = GetHighestUnlockedLevel();
        if (levelIndex >= currentHighest)
        {
            PlayerPrefs.SetInt(HIGHEST_KEY, levelIndex + 1);
        }

        PlayerPrefs.Save();
    }

    /// <summary>
    /// Calculates the total stars collected across all levels in the game.
    /// </summary>
    public static int GetTotalStars(int totalLevels)
    {
        int total = 0;
        for (int i = 0; i < totalLevels; i++)
        {
            total += GetLevelStars(i);
        }
        return total;
    }

    /// <summary>
    /// Calculates the total stars collected for a specific subset of level indices (e.g., active tab).
    /// </summary>
    public static int GetTotalStarsForLevels(System.Collections.Generic.IEnumerable<int> levelIndices)
    {
        if (levelIndices == null) return 0;
        int total = 0;
        foreach (int idx in levelIndices)
        {
            total += GetLevelStars(idx);
        }
        return total;
    }

    /// <summary>
    /// Wipes all saved progress. Useful for testing or a "Reset" button.
    /// </summary>
    public static void ResetAllProgress()
    {
        // We don't know how many levels exist, so just clear a generous range
        for (int i = 0; i < 200; i++)
        {
            PlayerPrefs.DeleteKey(COMPLETED_KEY + i);
            PlayerPrefs.DeleteKey(STARS_KEY + i);
            PlayerPrefs.DeleteKey(BEST_MOVES_KEY + i);
            PlayerPrefs.DeleteKey(UNLOCKED_KEY + i);
        }
        PlayerPrefs.DeleteKey(HIGHEST_KEY);
        PlayerPrefs.Save();
    }
}

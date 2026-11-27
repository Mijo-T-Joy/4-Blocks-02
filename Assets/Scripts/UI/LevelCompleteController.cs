using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Controls the dedicated LevelComplete celebration scene.
/// Reads the win results from LevelProgressManager and updates all UI elements.
///
/// Easily editable in Unity Inspector:
///   - Link text labels, star images, and action buttons.
///   - Configure star sprites and color tints.
/// </summary>
public class LevelCompleteController : MonoBehaviour
{
    [Header("Level Info")]
    [Tooltip("Text showing level number/name (e.g., 'Level 7')")]
    public TextMeshProUGUI levelNameText;

    [Tooltip("Main title text (e.g., 'LEVEL COMPLETED!')")]
    public TextMeshProUGUI titleText;

    [Tooltip("Text showing performance summary (e.g., 'Completed in 10 moves')")]
    public TextMeshProUGUI moveCountText;

    [Tooltip("Text showing best moves (e.g., 'Personal Best: 8 moves')")]
    public TextMeshProUGUI bestMovesText;

    [Tooltip("Celebration shout (e.g., 'PERFECT!', 'GREAT!', 'CLEARED!')")]
    public TextMeshProUGUI ratingText;

    [Header("Stars")]
    [Tooltip("The 3 star images in order: Left, Center, Right")]
    public Image[] starImages;

    [Tooltip("Sprite for an earned/filled star")]
    public Sprite filledStarSprite;

    [Tooltip("Sprite for an unearned/empty star")]
    public Sprite emptyStarSprite;

    [Tooltip("Color tint for earned stars")]
    public Color earnedStarColor = new Color(1f, 0.85f, 0.2f, 1f); // Gold

    [Tooltip("Color tint for empty stars")]
    public Color emptyStarColor = new Color(0.4f, 0.45f, 0.55f, 0.4f); // Dim

    [Header("Buttons")]
    [Tooltip("Button to replay the level")]
    public Button replayButton;

    [Tooltip("Button to return to the level select grid")]
    public Button levelSelectButton;

    [Tooltip("Button to proceed to the next level")]
    public Button nextLevelButton;

    [Header("Registry Reference")]
    [Tooltip("Optional master LevelRegistry reference to check total level count")]
    public LevelRegistry levelRegistry;

    private int currentLevelIndex;
    private int starsEarned;
    private int moveCount;

    void Start()
    {
        // Read win data from session
        currentLevelIndex = LevelProgressManager.LastCompletedLevelIndex;
        starsEarned = Mathf.Clamp(LevelProgressManager.LastEarnedStars, 1, 3);
        moveCount = LevelProgressManager.LastMoveCount;

        // Populate texts
        if (levelNameText != null)
        {
            string name = !string.IsNullOrEmpty(LevelProgressManager.LastLevelName)
                ? LevelProgressManager.LastLevelName
                : $"Level {currentLevelIndex + 1}";
            levelNameText.text = name;
        }

        if (titleText != null)
        {
            titleText.text = "LEVEL COMPLETE!";
        }

        if (moveCountText != null)
        {
            moveCountText.text = moveCount > 0
                ? $"Completed in {moveCount} moves"
                : "Level Cleared!";
        }

        if (bestMovesText != null)
        {
            int best = LevelProgressManager.GetBestMoves(currentLevelIndex);
            bestMovesText.text = best > 0 ? $"Best: {best} moves" : "";
        }

        if (ratingText != null)
        {
            ratingText.text = starsEarned switch
            {
                3 => "PERFECT!",
                2 => "GREAT!",
                _ => "CLEARED!"
            };
        }

        // Setup stars
        UpdateStars(starsEarned);

        // Setup button listeners
        if (replayButton != null)
        {
            replayButton.onClick.RemoveAllListeners();
            replayButton.onClick.AddListener(OnReplayClicked);
        }

        if (levelSelectButton != null)
        {
            levelSelectButton.onClick.RemoveAllListeners();
            levelSelectButton.onClick.AddListener(OnLevelSelectClicked);
        }

        if (nextLevelButton != null)
        {
            nextLevelButton.onClick.RemoveAllListeners();
            nextLevelButton.onClick.AddListener(OnNextLevelClicked);

            // If player finished the last level in this mode, adjust next button label
            bool hasNextLevel = false;
            if (levelRegistry != null)
            {
                hasNextLevel = levelRegistry.GetNextLevelIndexInMode(currentLevelIndex) != -1;
            }
            else
            {
                int totalLevels = 27;
                hasNextLevel = currentLevelIndex + 1 < totalLevels;
            }

            if (!hasNextLevel)
            {
                var label = nextLevelButton.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = "FINISH";
            }
        }
    }

    private void UpdateStars(int stars)
    {
        if (starImages == null) return;

        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] == null) continue;

            bool isEarned = i < stars;

            if (filledStarSprite != null && emptyStarSprite != null)
            {
                starImages[i].sprite = isEarned ? filledStarSprite : emptyStarSprite;
            }

            starImages[i].color = isEarned ? earnedStarColor : emptyStarColor;
        }
    }

    // ──────────────────────────────────────────────
    //  BUTTON ACTIONS
    // ──────────────────────────────────────────────

    public void OnReplayClicked()
    {
        PlayClickSound();
        LevelSelectController.SelectedLevelIndex = currentLevelIndex;
        SceneManager.LoadScene("GamePlay");
    }

    public void OnLevelSelectClicked()
    {
        PlayClickSound();
        SceneManager.LoadScene("LevelSelect");
    }

    public void OnNextLevelClicked()
    {
        PlayClickSound();
        int nextIndex = -1;
        if (levelRegistry != null)
        {
            nextIndex = levelRegistry.GetNextLevelIndexInMode(currentLevelIndex);
        }
        else
        {
            int totalLevels = 27;
            if (currentLevelIndex + 1 < totalLevels) nextIndex = currentLevelIndex + 1;
        }

        if (nextIndex != -1)
        {
            LevelSelectController.SelectedLevelIndex = nextIndex;
            SceneManager.LoadScene("GamePlay");
        }
        else
        {
            SceneManager.LoadScene("LevelSelect");
        }
    }

    private void PlayClickSound()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }
    }
}

using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Controls the Win Screen overlay that appears when a level is completed.
///
/// WHAT THIS DOES:
///   - Shows the final move count
///   - Provides buttons to Restart or go to the Next Level
///
/// SETUP IN UNITY:
///   1. Create a Panel inside your Canvas to be the Win Screen
///   2. Add TextMeshPro text for "Level Complete!" and "Moves: X"
///   3. Add 2 Buttons (Restart, Next Level)
///   4. Attach this script to the Panel
///   5. Drag the Moves Text into the inspector slot
///   6. Disable the Panel GameObject by default (GameManager will enable it)
///   7. On your Buttons, set the OnClick() events to call:
///      - WinScreenController.OnRestartClicked()
///      - WinScreenController.OnNextLevelClicked()
///   8. Finally, drag this Panel into GameManager's "Win Screen Controller" slot
/// </summary>
public class WinScreenController : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("TextMeshPro text element showing the final move count")]
    public TextMeshProUGUI moveCountText;

    [Tooltip("TextMeshPro text element showing the achievement title (e.g. 'PERFECT!', 'GREAT!')")]
    public TextMeshProUGUI ratingText;

    [Header("Manual Star Configuration")]
    [Tooltip("The 3 star Image components in order: Left, Center, Right")]
    public Image[] starImages;

    [Tooltip("Sprite used for an earned star (drag your custom filled star sprite here)")]
    public Sprite filledStarSprite;

    [Tooltip("Sprite used for an unearned star (drag your custom empty/gray star sprite here)")]
    public Sprite emptyStarSprite;

    [Tooltip("Check to let script swap between filled and empty sprites")]
    public bool swapSprites = true;

    [Tooltip("Color tint applied to earned stars")]
    public Color earnedStarColor = Color.white;

    [Tooltip("Color tint applied to unearned stars")]
    public Color emptyStarColor = new Color(0.4f, 0.45f, 0.55f, 0.5f);

    [Tooltip("Check to let script apply earnedStarColor and emptyStarColor")]
    public bool applyColors = true;

    /// <summary>
    /// Activates the Win Screen and displays the stars earned and final move count.
    /// Called by GameManager when all blocks reach their targets.
    /// </summary>
    public void Show(int finalMoveCount, int starsEarned = 3)
    {
        gameObject.SetActive(true);

        if (moveCountText != null)
        {
            moveCountText.text = $"Completed in {finalMoveCount} moves!";
        }

        UpdateStars(starsEarned);
    }

    /// <summary>
    /// Overload for compatibility if called with only move count.
    /// </summary>
    public void Show(int finalMoveCount)
    {
        Show(finalMoveCount, 3);
    }

    /// <summary>
    /// Updates the star images and rating text based on stars earned (1-3).
    /// </summary>
    public void UpdateStars(int stars)
    {
        stars = Mathf.Clamp(stars, 1, 3);

        if (starImages != null)
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;

                bool isEarned = i < stars;

                // 1. Manually configured sprite swap
                if (swapSprites)
                {
                    if (isEarned && filledStarSprite != null)
                    {
                        starImages[i].sprite = filledStarSprite;
                    }
                    else if (!isEarned && emptyStarSprite != null)
                    {
                        starImages[i].sprite = emptyStarSprite;
                    }
                }

                // 2. Manually configured color tint
                if (applyColors)
                {
                    starImages[i].color = isEarned ? earnedStarColor : emptyStarColor;
                }
            }
        }

        if (ratingText != null)
        {
            ratingText.text = stars switch
            {
                3 => "PERFECT!",
                2 => "GREAT!",
                _ => "CLEARED!"
            };
        }
    }

    /// <summary>
    /// Deactivates the Win Screen.
    /// Called by GameManager when a level starts or restarts.
    /// </summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // ──────────────────────────────────────────────
    //  BUTTON CALLBACKS
    // ──────────────────────────────────────────────

    /// <summary>
    /// Link this to the "Restart" Button's OnClick event in the Inspector.
    /// </summary>
    public void OnRestartClicked()
    {
        GameManager.Instance.RestartLevel();
    }

    /// <summary>
    /// Link this to the "Next Level" Button's OnClick event in the Inspector.
    /// </summary>
    public void OnNextLevelClicked()
    {
        GameManager.Instance.LoadNextLevel();
    }

    /// <summary>
    /// Link this to a "Level Select" Button's OnClick event in the Inspector.
    /// Returns the player to the level select screen.
    /// </summary>
    public void OnLevelSelectClicked()
    {
        GameManager.Instance.GoToLevelSelect();
    }
}

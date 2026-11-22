using UnityEngine;

/// <summary>
/// Controls the in-game Pause Menu modal.
/// Handles Resume, Restart, Level Select, and Quit to Main Menu actions.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The pause panel root GameObject to show/hide")]
    public GameObject pausePanel;

    void Awake()
    {
        if (pausePanel == null)
        {
            pausePanel = gameObject;
        }
    }

    /// <summary>
    /// Displays the pause menu overlay.
    /// </summary>
    public void Show()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }
    }

    /// <summary>
    /// Hides the pause menu overlay.
    /// </summary>
    public void Hide()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    // ──────────────────────────────────────────────
    //  BUTTON CALLBACKS
    // ──────────────────────────────────────────────

    /// <summary>
    /// Link to Resume Button OnClick in Inspector.
    /// </summary>
    public void OnResumeClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        Hide();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResumeGame();
        }
    }

    /// <summary>
    /// Link to Restart Button OnClick in Inspector.
    /// </summary>
    public void OnRestartClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        Hide();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartLevel();
        }
    }

    /// <summary>
    /// Link to Level Select Button OnClick in Inspector.
    /// </summary>
    public void OnLevelSelectClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        Hide();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.GoToLevelSelect();
        }
    }

    /// <summary>
    /// Link to Main Menu / Quit Button OnClick in Inspector.
    /// </summary>
    public void OnHomeClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        Hide();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.GoToHome();
        }
    }
}


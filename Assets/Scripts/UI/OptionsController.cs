using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Handles UI logic for the Options Menu:
/// - Music & SFX Volume Sliders
/// - Global Sound Mute Toggle Button
/// - Free Play Mode Toggle Button
/// - Reset Settings Button (Resets Options only; does NOT touch game levels or progress)
/// - Back / Close Button
/// </summary>
public class OptionsController : MonoBehaviour
{
    // ──────────────────────────────────────────────
    //  UI REFERENCES
    // ──────────────────────────────────────────────
    [Header("Panels")]
    [Tooltip("Drag the Options Panel GameObject here so the script can show/hide it")]
    public GameObject optionsPanel;

    [Header("Audio Sliders")]
    [Tooltip("Slider for controlling background music volume (Min 0, Max 1)")]
    public Slider musicSlider;
    
    [Tooltip("Slider for controlling sound effects volume (Min 0, Max 1)")]
    public Slider sfxSlider;

    [Header("Sound Mute")]
    [Tooltip("Button for toggling sound mute on/off")]
    public Button muteButton;

    [Tooltip("Label for sound mute button (e.g., '🔊 Sound: ON')")]
    public TextMeshProUGUI muteLabel;

    [Tooltip("Background Image of mute button to tint")]
    public Image muteButtonImage;

    [Tooltip("Color of mute button when sound is active")]
    public Color unmutedColor = new Color(0.18f, 0.52f, 0.85f, 1f); // Blue

    [Tooltip("Color of mute button when sound is muted")]
    public Color mutedColor = new Color(0.85f, 0.35f, 0.25f, 1f);   // Coral / Red

    [Header("Free Play Mode")]
    [Tooltip("Toggle for enabling Free Play mode (unlocks all levels)")]
    public Toggle freePlayToggle;

    [Tooltip("Button for toggling Free Play mode")]
    public Button freePlayButton;

    [Tooltip("Text label for Free Play button/toggle")]
    public TextMeshProUGUI freePlayLabel;

    [Tooltip("Background Image of Free Play button to tint")]
    public Image freePlayButtonImage;

    [Tooltip("Color when Free Play is enabled")]
    public Color freePlayOnColor = new Color(0.18f, 0.75f, 0.45f, 1f);  // Emerald Green

    [Tooltip("Color when Free Play is disabled")]
    public Color freePlayOffColor = new Color(0.35f, 0.42f, 0.52f, 1f); // Slate Gray

    [Header("Reset Settings (Options Only)")]
    [Tooltip("Button to reset options settings to defaults")]
    public Button resetButton;

    [Tooltip("Label for reset button")]
    public TextMeshProUGUI resetLabel;

    [Header("Navigation")]
    [Tooltip("Button to close options panel")]
    public Button backButton;

    // ──────────────────────────────────────────────
    //  LIFECYCLE
    // ──────────────────────────────────────────────
    void Awake()
    {
        EnsureUIElements();
    }

    void Start()
    {
        // 1. Initialize sliders with saved values from PlayerPrefs / AudioManager
        if (musicSlider != null)
        {
            musicSlider.value = PlayerPrefs.GetFloat("MusicVolume", 1f);
            musicSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
            musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = PlayerPrefs.GetFloat("SFXVolume", 1f);
            sfxSlider.onValueChanged.RemoveListener(OnSFXVolumeChanged);
            sfxSlider.onValueChanged.AddListener(OnSFXVolumeChanged);
        }

        // 2. Wire up Mute button
        if (muteButton != null)
        {
            muteButton.onClick = new Button.ButtonClickedEvent();
            muteButton.onClick.AddListener(ToggleMute);
        }
        UpdateMuteUI();

        // 3. Wire up Free Play UI
        if (freePlayToggle != null)
        {
            freePlayToggle.isOn = LevelProgressManager.IsFreePlayEnabled();
            freePlayToggle.onValueChanged.RemoveListener(OnFreePlayToggled);
            freePlayToggle.onValueChanged.AddListener(OnFreePlayToggled);
        }

        if (freePlayButton != null)
        {
            freePlayButton.onClick = new Button.ButtonClickedEvent();
            freePlayButton.onClick.AddListener(ToggleFreePlay);
        }
        UpdateFreePlayUI();

        // 4. Wire up Reset Settings button
        if (resetButton != null)
        {
            resetButton.onClick = new Button.ButtonClickedEvent();
            resetButton.onClick.AddListener(ResetSettings);
            if (resetLabel != null)
            {
                resetLabel.text = "Reset Settings";
            }
        }

        // 5. Wire up Back button
        if (backButton != null)
        {
            backButton.interactable = true;
            Image backImg = backButton.GetComponent<Image>();
            if (backImg != null)
            {
                backImg.raycastTarget = true;
                if (backButton.targetGraphic == null)
                {
                    backButton.targetGraphic = backImg;
                }
            }

            backButton.onClick = new Button.ButtonClickedEvent();
            backButton.onClick.AddListener(CloseOptions);
        }

        // Make sure the panel starts hidden unless opened
        if (optionsPanel != null && optionsPanel != gameObject)
        {
            optionsPanel.SetActive(false);
        }
    }

    // ──────────────────────────────────────────────
    //  AUDIO CONTROLS
    // ──────────────────────────────────────────────

    /// <summary>
    /// Called automatically when the Music Slider value changes.
    /// </summary>
    public void OnMusicVolumeChanged(float value)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(value);
        }
        else
        {
            PlayerPrefs.SetFloat("MusicVolume", value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Called automatically when the SFX Slider value changes.
    /// </summary>
    public void OnSFXVolumeChanged(float value)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(value);
        }
        else
        {
            PlayerPrefs.SetFloat("SFXVolume", value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Toggles sound mute on or off. Link to Mute Button OnClick.
    /// </summary>
    public void ToggleMute()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ToggleMute();
            if (!AudioManager.Instance.IsMuted)
            {
                AudioManager.Instance.PlayClickSound();
            }
        }
        else
        {
            bool current = PlayerPrefs.GetInt("IsMuted", 0) == 1;
            PlayerPrefs.SetInt("IsMuted", current ? 0 : 1);
            PlayerPrefs.Save();
        }

        UpdateMuteUI();
    }

    /// <summary>
    /// Updates the Mute Button text, icon, and background color.
    /// </summary>
    public void UpdateMuteUI()
    {
        bool isMuted = AudioManager.Instance != null
            ? AudioManager.Instance.IsMuted
            : PlayerPrefs.GetInt("IsMuted", 0) == 1;

        if (muteLabel != null)
        {
            muteLabel.text = isMuted ? "Sound: MUTED" : "Sound: ON";
        }

        if (muteButtonImage != null)
        {
            muteButtonImage.color = isMuted ? mutedColor : unmutedColor;
        }
    }

    // ──────────────────────────────────────────────
    //  FREE PLAY MODE
    // ──────────────────────────────────────────────

    /// <summary>
    /// Called automatically when the Free Play toggle state changes.
    /// </summary>
    public void OnFreePlayToggled(bool isEnabled)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        LevelProgressManager.SetFreePlayEnabled(isEnabled);
        UpdateFreePlayUI();
    }

    /// <summary>
    /// Flips Free Play state on or off. Link to Free Play button OnClick event.
    /// </summary>
    public void ToggleFreePlay()
    {
        bool currentState = LevelProgressManager.IsFreePlayEnabled();
        OnFreePlayToggled(!currentState);
    }

    /// <summary>
    /// Updates Free Play UI labels, toggle states, and visual tint colors.
    /// </summary>
    public void UpdateFreePlayUI()
    {
        bool isEnabled = LevelProgressManager.IsFreePlayEnabled();

        if (freePlayToggle != null && freePlayToggle.isOn != isEnabled)
        {
            freePlayToggle.isOn = isEnabled;
        }

        if (freePlayLabel != null)
        {
            freePlayLabel.text = isEnabled ? "Free Play: ON" : "Free Play: OFF";
        }

        if (freePlayButtonImage != null)
        {
            freePlayButtonImage.color = isEnabled ? freePlayOnColor : freePlayOffColor;
        }
    }

    // ──────────────────────────────────────────────
    //  RESET SETTINGS (OPTIONS ONLY - NEVER RESETS LEVELS)
    // ──────────────────────────────────────────────

    /// <summary>
    /// Resets ONLY OptionPanel configurations to defaults:
    /// - Music Volume: 100%
    /// - SFX Volume: 100%
    /// - Sound Mute: Unmuted
    /// - Free Play: OFF
    ///
    /// NOTE: This does NOT delete completed levels, stars, or gameplay progress!
    /// </summary>
    public void ResetSettings()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
            AudioManager.Instance.SetMusicVolume(1f);
            AudioManager.Instance.SetSFXVolume(1f);
            AudioManager.Instance.SetMuted(false);
        }
        else
        {
            PlayerPrefs.SetFloat("MusicVolume", 1f);
            PlayerPrefs.SetFloat("SFXVolume", 1f);
            PlayerPrefs.SetInt("IsMuted", 0);
            PlayerPrefs.Save();
        }

        if (musicSlider != null) musicSlider.value = 1f;
        if (sfxSlider != null) sfxSlider.value = 1f;

        LevelProgressManager.SetFreePlayEnabled(false);

        UpdateMuteUI();
        UpdateFreePlayUI();

        Debug.Log("[OptionsController] Options settings successfully reset to defaults. Player level progress was NOT touched!");
    }

    /// <summary>
    /// Legacy alias for existing Inspector button bindings so existing references don't break.
    /// Redirects to safe ResetSettings().
    /// </summary>
    public void ResetProgress()
    {
        ResetSettings();
    }

    // ──────────────────────────────────────────────
    //  PANEL OPEN / CLOSE
    // ──────────────────────────────────────────────

    /// <summary>
    /// Opens the options menu. Link this to an "Options" button on your main menu.
    /// </summary>
    public void OpenOptions()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(true);
        }
        else
        {
            gameObject.SetActive(true);
        }

        // Refresh slider positions to current volume levels
        if (musicSlider != null)
        {
            musicSlider.value = PlayerPrefs.GetFloat("MusicVolume", 1f);
        }
        if (sfxSlider != null)
        {
            sfxSlider.value = PlayerPrefs.GetFloat("SFXVolume", 1f);
        }

        UpdateMuteUI();
        UpdateFreePlayUI();
    }

    /// <summary>
    /// Closes the options menu. Link this to a "Back" or "X" button.
    /// </summary>
    public void CloseOptions()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    // ──────────────────────────────────────────────
    //  AUTO-WIRING HELPER
    // ──────────────────────────────────────────────
    private void EnsureUIElements()
    {
        Transform panelT = optionsPanel != null ? optionsPanel.transform : transform;

        // Auto-find Sliders
        if (musicSlider == null)
        {
            var ms = panelT.Find("MusicSlider");
            if (ms != null) musicSlider = ms.GetComponent<Slider>();
        }
        if (sfxSlider == null)
        {
            var ss = panelT.Find("SFXSlider");
            if (ss != null) sfxSlider = ss.GetComponent<Slider>();
        }

        // Auto-find MuteButton
        if (muteButton == null)
        {
            var mb = panelT.Find("MuteButton");
            if (mb != null)
            {
                muteButton = mb.GetComponent<Button>();
                muteLabel = mb.GetComponentInChildren<TextMeshProUGUI>();
                muteButtonImage = mb.GetComponent<Image>();
            }
        }

        // Auto-find FreePlayButton
        if (freePlayButton == null)
        {
            var fb = panelT.Find("FreePlayButton");
            if (fb != null)
            {
                freePlayButton = fb.GetComponent<Button>();
                freePlayLabel = fb.GetComponentInChildren<TextMeshProUGUI>();
                freePlayButtonImage = fb.GetComponent<Image>();
            }
        }

        // Auto-find ResetButton
        if (resetButton == null)
        {
            var rb = panelT.Find("ResetButton");
            if (rb != null)
            {
                resetButton = rb.GetComponent<Button>();
                resetLabel = rb.GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        // Auto-find BackButton
        if (backButton == null)
        {
            var bb = panelT.Find("BackButton");
            if (bb != null) backButton = bb.GetComponent<Button>();
        }
    }
}

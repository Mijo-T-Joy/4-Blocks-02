using UnityEngine;
using TMPro;

/// <summary>
/// Controls the Heads-Up Display (HUD) shown during gameplay.
///
/// WHAT THIS DOES:
///   Updates the on-screen text for:
///   - Current Move Count
///   - Current Level Name
///
/// SETUP IN UNITY:
///   1. Create a TextMeshPro object in your Canvas for the Moves (e.g., "Moves: 0")
///   2. Create a TextMeshPro object in your Canvas for the Level Name
///   3. Attach this script to the Canvas or a HUD Panel
///   4. Drag the TMP text objects into the public slots in the Inspector
///   5. Drag this HUDController component into the GameManager's "HUD Controller" slot
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("TextMeshPro text element that displays the move count")]
    public TextMeshProUGUI moveCountText;

    [Tooltip("TextMeshPro text element that displays the level name")]
    public TextMeshProUGUI levelNameText;

    [Header("Hint UI")]
    [Tooltip("Button with light bulb icon that shows when player needs assistance")]
    public UnityEngine.UI.Button hintButton;

    [Header("Pause UI")]
    [Tooltip("Optional Pause button (auto-finds 'HUD_PauseButton' or 'BackButton' if unassigned)")]
    public UnityEngine.UI.Button pauseButton;

    private void Awake()
    {
        EnsureHintButtonUI();
        EnsurePauseButtonUI();
    }

    /// <summary>
    /// Ensures the HUD pause/back button is found, interactable, has a valid targetGraphic,
    /// and is wired to OnPauseClicked() even if Inspector OnClick entries were overwritten.
    /// </summary>
    public void EnsurePauseButtonUI()
    {
        if (pauseButton == null)
        {
            Transform found = transform.Find("HUD_PauseButton");
            if (found == null) found = transform.Find("BackButton");
            if (found != null)
            {
                pauseButton = found.GetComponent<UnityEngine.UI.Button>();
            }
        }

        if (pauseButton == null)
        {
            var pauseObj = GameObject.Find("HUD_PauseButton");
            if (pauseObj != null) pauseButton = pauseObj.GetComponent<UnityEngine.UI.Button>();
        }

        if (pauseButton == null) return;

        pauseButton.interactable = true;
        var pauseImg = pauseButton.GetComponent<UnityEngine.UI.Image>();
        if (pauseImg != null)
        {
            pauseImg.raycastTarget = true;
            if (pauseButton.targetGraphic == null)
            {
                pauseButton.targetGraphic = pauseImg;
            }
        }

        pauseButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        pauseButton.onClick.AddListener(OnPauseClicked);
    }

    /// <summary>
    /// Ensures the hint button exists in the HUD hierarchy, wired to OnHintClicked.
    /// Can resolve both serialized inspector references or dynamically wire at runtime.
    /// </summary>
    public void EnsureHintButtonUI()
    {
        if (hintButton != null)
        {
            // Reset any persistent listeners copied when duplicating UndoButton
            hintButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            hintButton.onClick.AddListener(OnHintClicked);
            hintButton.gameObject.SetActive(false);
            return;
        }

        // Search for existing HintButton in the scene
        var existingHint = GameObject.Find("HintButton");
        if (existingHint != null)
        {
            hintButton = existingHint.GetComponent<UnityEngine.UI.Button>();
            if (hintButton != null)
            {
                hintButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                hintButton.onClick.AddListener(OnHintClicked);
                hintButton.gameObject.SetActive(false);
                return;
            }
        }

        // If not found, attach inside HUD_ActionBar
        var actionBar = GameObject.Find("HUD_ActionBar");
        if (actionBar == null) return;

        var undoObj = actionBar.transform.Find("UndoButton");
        if (undoObj == null) return;

        // Clone button styling for visual consistency
        GameObject hintObj = Instantiate(undoObj.gameObject, actionBar.transform, false);
        hintObj.name = "HintButton";
        hintButton = hintObj.GetComponent<UnityEngine.UI.Button>();
        hintButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        hintButton.onClick.AddListener(OnHintClicked);

        var rt = hintObj.GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(110f, 100f);

        var img = hintObj.GetComponent<UnityEngine.UI.Image>();
        if (img != null) img.color = new Color(0.95f, 0.72f, 0.12f, 1f); // Warm amber gold

        // Configure light bulb icon inside the button
        Sprite bulbSprite = Resources.Load<Sprite>("Icon_LightBulb");
        var tmp = hintObj.GetComponentInChildren<TextMeshProUGUI>();

        if (bulbSprite != null)
        {
            if (tmp != null) Destroy(tmp.gameObject);

            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            iconObj.transform.SetParent(hintObj.transform, false);
            var iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(64f, 64f);

            var iconImg = iconObj.GetComponent<UnityEngine.UI.Image>();
            iconImg.sprite = bulbSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }
        else if (tmp != null)
        {
            tmp.text = "💡";
            tmp.fontSize = 42f;
        }

        hintObj.transform.SetSiblingIndex(1); // Place between Undo and Restart
        hintObj.SetActive(false);
    }

    /// <summary>
    /// Shows or hides the light bulb hint button.
    /// </summary>
    public void SetHintButtonVisible(bool visible)
    {
        if (hintButton != null && hintButton.gameObject.activeSelf != visible)
        {
            hintButton.gameObject.SetActive(visible);
        }
    }

    /// <summary>
    /// Link to Light Bulb / Hint button OnClick.
    /// Moves the blocks one step closer to the destination.
    /// </summary>
    public void OnHintClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ExecuteHintStep();
        }
    }

    /// <summary>
    /// Updates the move counter on screen.
    /// Called by GameManager whenever a move finishes or is undone.
    /// </summary>
    public void UpdateMoveCount(int count)
    {
        if (moveCountText != null)
        {
            moveCountText.text = $"Moves: {count}";
        }
    }

    /// <summary>
    /// Updates the level name on screen.
    /// Called by GameManager when a new level loads.
    /// </summary>
    public void UpdateLevelName(string name)
    {
        if (levelNameText != null)
        {
            levelNameText.text = name;
        }
    }

    // ──────────────────────────────────────────────
    //  BUTTON CALLBACKS
    // ──────────────────────────────────────────────

    /// <summary>
    /// Link to Pause button OnClick in Inspector.
    /// </summary>
    public void OnPauseClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.PauseGame();
        }
    }

    /// <summary>
    /// Link to Undo button OnClick in Inspector.
    /// </summary>
    public void OnUndoClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.Undo();
        }
    }

    /// <summary>
    /// Link to Restart button OnClick in Inspector.
    /// </summary>
    public void OnRestartClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartLevel();
        }
    }

    /// <summary>
    /// Link to Level Select / Quit button OnClick in Inspector.
    /// </summary>
    public void OnLevelSelectClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.GoToLevelSelect();
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using SmallHedge.SoundManager;
using UnityEngine.UI;

public class MainMenuSelectUI : MonoBehaviour
{
    #region Serialized Fields
    [Header("UI Elements")]
    [SerializeField] private GameObject mainMenuUI;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private List<MenuOption> menuOptions = new List<MenuOption>();
    [SerializeField] private GameObject selectionIndicator;
    [SerializeField] private Image backgroundImage;
    
    [Header("Settings")]
    [SerializeField] private float inputDeadzone = 0.5f;
    [SerializeField] private float shakeDuration = 0.2f;
    [SerializeField] private float shakeMagnitude = 1.5f;
    [SerializeField] private Color selectedColor = Color.yellow;
    [SerializeField] private Color normalColor = Color.white;
    #endregion

    #region Menu Option Class
    [System.Serializable]
    public class MenuOption
    {
        public string optionName = "Option";
        public GameObject optionUI;
        public TextMeshProUGUI optionText;
        public MenuAction action;
        public bool enabled = true;
    }

    public enum MenuAction
    {
        StartGame,
        Settings,
        Credits,
        Quit,
        Custom
    }
    #endregion

    #region Private Fields
    private int currentSelection = 0;
    private bool axisInUse = false;
    private Coroutine shakeCoroutine;
    private PlayerInput linkedPlayer;
    #endregion

    #region Properties
    public bool IsLinked => linkedPlayer != null;
    public PlayerInput LinkedPlayer => linkedPlayer;
    #endregion

    #region Unity Lifecycle
    void Start()
    {
        UpdateMenuDisplay();
    }

    void OnEnable()
    {
        if (mainMenuUI != null)
            mainMenuUI.SetActive(true);
    }

    void OnDisable()
    {
        if (mainMenuUI != null)
            mainMenuUI.SetActive(false);
    }
    #endregion

    #region Player Linking
    public void LinkPlayer(PlayerInput player)
    {
        if (linkedPlayer != null && linkedPlayer != player)
        {
            Debug.LogWarning("MainMenuSelectUI: Replacing existing player link");
            UnlinkPlayer();
        }

        linkedPlayer = player;
        Debug.Log($"MainMenuSelectUI: Player {player.playerIndex} linked to main menu");
        
        // Visual feedback
        if (backgroundImage != null)
        {
            StartCoroutine(FlashBackground());
        }
        
    }

    public void UnlinkPlayer()
    {
        if (linkedPlayer != null)
        {
            Debug.Log($"MainMenuSelectUI: Player {linkedPlayer.playerIndex} unlinked from main menu");
            linkedPlayer = null;
        }
    }

    public bool IsLinkedToPlayer(PlayerInput player)
    {
        return linkedPlayer == player;
    }
    #endregion

    #region Input Handling
    public void OnMove(InputValue input)
    {
        if (!IsLinked) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameStates.MainMenu) return;

        Vector2 v = input.Get<Vector2>();
        bool significant = Mathf.Abs(v.y) > inputDeadzone;

        if (!significant)
        {
            axisInUse = false;
            return;
        }

        if (axisInUse) return;
        axisInUse = true;

        MoveCursor(v);
    }

    private void MoveCursor(Vector2 v)
    {
        var enabledOptions = GetEnabledOptions();
        if (enabledOptions.Count == 0) return;

        int direction = Mathf.RoundToInt(-v.y); // Negative because up is positive in Unity's input
        currentSelection = Mod(currentSelection + direction, enabledOptions.Count);

        UpdateMenuDisplay();
        SoundManager.PlaySound(SoundType.UIMove, null, 0.5f);
    }

    public void OnSelect(InputValue input)
    {
        if (!IsLinked) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameStates.MainMenu) return;

        var enabledOptions = GetEnabledOptions();
        if (currentSelection < 0 || currentSelection >= enabledOptions.Count) return;

        var selectedOption = enabledOptions[currentSelection];
        ExecuteMenuAction(selectedOption);
        SoundManager.PlaySound(SoundType.UISelect, null, 1f);
    }

    public void OnCancel(InputValue input)
    {
        if (!IsLinked) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameStates.MainMenu) return;

        // Optional: Handle back/cancel action in main menu
        SoundManager.PlaySound(SoundType.UICancel, null, 0.7f);
    }
    #endregion

    #region Menu Logic
    private List<MenuOption> GetEnabledOptions()
    {
        var enabled = new List<MenuOption>();
        foreach (var option in menuOptions)
        {
            if (option != null && option.enabled && option.optionUI != null)
            {
                enabled.Add(option);
            }
        }
        return enabled;
    }

    private void UpdateMenuDisplay()
    {
        var enabledOptions = GetEnabledOptions();
        
        for (int i = 0; i < enabledOptions.Count; i++)
        {
            var option = enabledOptions[i];
            if (option.optionText != null)
            {
                option.optionText.color = (i == currentSelection) ? selectedColor : normalColor;
            }

            if (option.optionUI != null)
            {
                // Optional: Scale or highlight selected option
                float scale = (i == currentSelection) ? 1.1f : 1.0f;
                option.optionUI.transform.localScale = Vector3.one * scale;
            }
        }

        // Move selection indicator if available
        if (selectionIndicator != null && currentSelection >= 0 && currentSelection < enabledOptions.Count)
        {
            var selectedOption = enabledOptions[currentSelection];
            if (selectedOption.optionUI != null)
            {
                selectionIndicator.transform.SetParent(selectedOption.optionUI.transform, false);
                selectionIndicator.transform.localPosition = Vector3.zero;
                ShakeSelected(selectionIndicator.transform);
            }
        }
    }

    private void ExecuteMenuAction(MenuOption option)
    {
        if (option == null) return;

        switch (option.action)
        {
            case MenuAction.StartGame:
                StartGame();
                break;

            case MenuAction.Settings:
                OpenSettings();
                break;

            case MenuAction.Credits:
                OpenCredits();
                break;

            case MenuAction.Quit:
                QuitGame();
                break;

            case MenuAction.Custom:
                // Custom action - can be extended
                Debug.Log($"Custom action triggered for: {option.optionName}");
                break;
        }
    }

    private void StartGame()
    {
        Debug.Log("Starting game...");
        
        if (GameManager.Instance != null)
        {
            GameManager.Instance.CharacterSelect();
            MainMenuController.Instance.HideMainMenu();
        }
        else
        {
            Debug.LogError("GameManager instance not found!");
        }
    }

    private void OpenSettings()
    {
        Debug.Log("Opening settings...");
        // Implement settings menu logic
    }

    private void OpenCredits()
    {
        Debug.Log("Opening credits...");
        // Implement credits screen logic
    }

    private void QuitGame()
    {
        Debug.Log("Quitting game...");
        
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
    #endregion

    #region Visual Effects
    private void ShakeSelected(Transform t)
    {
        if (t == null || shakeCoroutine != null) return;
        if (this.isActiveAndEnabled)
            shakeCoroutine = StartCoroutine(ShakeTransform(t, shakeDuration, shakeMagnitude));
    }

    private IEnumerator ShakeTransform(Transform target, float duration, float magnitude)
    {
        Vector3 original = target.localPosition;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            float x = (Random.value * 2f - 1f) * magnitude;
            float y = (Random.value * 2f - 1f) * magnitude;
            target.localPosition = original + new Vector3(x, y, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        target.localPosition = original;
        shakeCoroutine = null;
    }

    private IEnumerator FlashBackground()
    {
        if (backgroundImage == null) yield break;

        Color originalColor = backgroundImage.color;
        Color flashColor = Color.gray;
        
        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            backgroundImage.color = Color.Lerp(flashColor, originalColor, t);
            yield return null;
        }

        backgroundImage.color = originalColor;
    }
    #endregion

    #region Utility
    private int Mod(int a, int m)
    {
        if (m <= 0) return 0;
        int r = a % m;
        return r < 0 ? r + m : r;
    }

    public void SetMenuOptionEnabled(int index, bool enabled)
    {
        if (index >= 0 && index < menuOptions.Count)
        {
            menuOptions[index].enabled = enabled;
            
            // Adjust selection if current selection is now disabled
            var enabledOptions = GetEnabledOptions();
            if (currentSelection >= enabledOptions.Count)
            {
                currentSelection = Mathf.Max(0, enabledOptions.Count - 1);
            }
            
            UpdateMenuDisplay();
        }
    }

    public void SetMenuOptionEnabled(MenuAction action, bool enabled)
    {
        foreach (var option in menuOptions)
        {
            if (option.action == action)
            {
                option.enabled = enabled;
            }
        }
        
        UpdateMenuDisplay();
    }
    #endregion
}

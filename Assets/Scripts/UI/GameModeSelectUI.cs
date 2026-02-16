using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using SmallHedge.SoundManager;

/// <summary>
/// UI for selecting the battle mode (Stock / Timed) and configuring settings
/// before starting a match. Controlled by the player currently linked to the main menu.
///
/// Setup:
///   - Create a Canvas with this script. Assign TMP texts for mode name, description,
///     and value display. This panel is shown by MainMenuSelectUI before transitioning to character select.
///   - The player navigates with left/right to switch modes, up/down to adjust values,
///     confirm to start, cancel to go back.
///
/// Flow:
///   MainMenuSelectUI.StartSinglePlayer/StartLocalMultiplayer
///     → GameModeSelectUI.Show(callback)
///     → Player picks mode + settings
///     → Confirm → callback invoked → GameManager proceeds
/// </summary>
public class GameModeSelectUI : MonoBehaviour
{
    #region Serialized Fields
    [Header("UI References")]
    [SerializeField] private GameObject modeSelectPanel;
    [SerializeField] private TextMeshProUGUI modeTitleText;
    [SerializeField] private TextMeshProUGUI modeDescriptionText;
    [SerializeField] private TextMeshProUGUI valueText;
    [SerializeField] private TextMeshProUGUI valueLabelText;
    [SerializeField] private TextMeshProUGUI confirmHintText;

    [Header("Settings")]
    [SerializeField] private float inputDeadzone = 0.5f;
    [SerializeField] private Color selectedColor = Color.yellow;
    [SerializeField] private Color normalColor = Color.white;
    #endregion

    #region Mode Definitions
    private static readonly ModeDefinition[] modes = new ModeDefinition[]
    {
        new ModeDefinition
        {
            mode = BattleMode.Stock,
            title = "STOCK BATTLE",
            description = "Each player has a set number of lives.\nLose all your stocks and you're out!\nLast one standing wins.",
            valueName = "Stocks",
            defaultValue = 3,
            minValue = 1,
            maxValue = 10,
            step = 1
        },
        new ModeDefinition
        {
            mode = BattleMode.Timed,
            title = "TIME BATTLE",
            description = "Battle for a set time limit.\nInfinite respawns — rack up KOs!\nMost KOs when time runs out wins.",
            valueName = "Time (sec)",
            defaultValue = 120,
            minValue = 30,
            maxValue = 300,
            step = 30
        }
    };

    private struct ModeDefinition
    {
        public BattleMode mode;
        public string title;
        public string description;
        public string valueName;
        public int defaultValue;
        public int minValue;
        public int maxValue;
        public int step;
    }
    #endregion

    #region Private Fields
    private int currentModeIndex = 0;
    private int currentValue;
    private bool isActive = false;
    private bool inputCooldown = false;
    private System.Action onConfirm;
    private System.Action onCancel;
    private PlayerInput linkedPlayer;
    #endregion

    #region Public API

    /// <summary>
    /// Show the mode select UI. Call onConfirm when the player confirms,
    /// or onCancel if they back out.
    /// </summary>
    public void Show(System.Action onConfirmCallback, System.Action onCancelCallback = null)
    {
        onConfirm = onConfirmCallback;
        onCancel = onCancelCallback;

        // Load last-used settings from Register
        currentModeIndex = (int)Register.CurrentBattleMode;
        currentModeIndex = Mathf.Clamp(currentModeIndex, 0, modes.Length - 1);
        currentValue = modes[currentModeIndex].defaultValue;

        // Restore saved value
        if (modes[currentModeIndex].mode == BattleMode.Stock)
            currentValue = Register.LastStockCount;
        else
            currentValue = Mathf.RoundToInt(Register.LastTimeDuration);

        isActive = true;
        if (modeSelectPanel != null) modeSelectPanel.SetActive(true);
        UpdateDisplay();
    }

    /// <summary>Hide the mode select UI.</summary>
    public void Hide()
    {
        isActive = false;
        if (modeSelectPanel != null) modeSelectPanel.SetActive(false);
    }

    /// <summary>Link a player for input control.</summary>
    public void LinkPlayer(PlayerInput player)
    {
        linkedPlayer = player;
    }

    /// <summary>Process navigation input (called by MainMenuPlayerController or MainMenuSelectUI).</summary>
    public void Navigate(Vector2 input)
    {
        if (!isActive || inputCooldown) return;

        // Left/Right = switch mode
        if (input.x > inputDeadzone)
        {
            currentModeIndex = (currentModeIndex + 1) % modes.Length;
            currentValue = GetSavedValueForMode(modes[currentModeIndex].mode);
            SoundManager.PlaySound(SoundType.UIMove, null, 0.5f);
            UpdateDisplay();
            StartInputCooldown();
        }
        else if (input.x < -inputDeadzone)
        {
            currentModeIndex--;
            if (currentModeIndex < 0) currentModeIndex = modes.Length - 1;
            currentValue = GetSavedValueForMode(modes[currentModeIndex].mode);
            SoundManager.PlaySound(SoundType.UIMove, null, 0.5f);
            UpdateDisplay();
            StartInputCooldown();
        }

        // Up/Down = adjust value
        if (input.y > inputDeadzone)
        {
            AdjustValue(modes[currentModeIndex].step);
            SoundManager.PlaySound(SoundType.UIMove, null, 0.3f);
            StartInputCooldown();
        }
        else if (input.y < -inputDeadzone)
        {
            AdjustValue(-modes[currentModeIndex].step);
            SoundManager.PlaySound(SoundType.UIMove, null, 0.3f);
            StartInputCooldown();
        }
    }

    /// <summary>Confirm the current selection.</summary>
    public void Confirm()
    {
        if (!isActive) return;

        // Apply settings to GameModeManager and Register
        var def = modes[currentModeIndex];
        Register.CurrentBattleMode = def.mode;

        if (GameModeManager.Instance != null)
        {
            GameModeManager.Instance.SetBattleMode(def.mode);

            if (def.mode == BattleMode.Stock)
            {
                GameModeManager.Instance.SetStockCount(currentValue);
                Register.LastStockCount = currentValue;
            }
            else
            {
                GameModeManager.Instance.SetTimeDuration(currentValue);
                Register.LastTimeDuration = currentValue;
            }
        }

        SoundManager.PlaySound(SoundType.UISelect, null, 0.7f);
        Debug.Log($"GameModeSelectUI: Confirmed — {def.mode}, Value={currentValue}");

        Hide();
        onConfirm?.Invoke();
    }

    /// <summary>Cancel / go back.</summary>
    public void Cancel()
    {
        if (!isActive) return;

        SoundManager.PlaySound(SoundType.GameCancel, null, 0.5f);
        Hide();
        onCancel?.Invoke();
    }
    #endregion

    #region Private Helpers

    private void AdjustValue(int delta)
    {
        var def = modes[currentModeIndex];
        currentValue = Mathf.Clamp(currentValue + delta, def.minValue, def.maxValue);
        UpdateDisplay();
    }

    private int GetSavedValueForMode(BattleMode mode)
    {
        if (mode == BattleMode.Stock)
            return Mathf.Clamp(Register.LastStockCount, modes[0].minValue, modes[0].maxValue);
        else
            return Mathf.Clamp(Mathf.RoundToInt(Register.LastTimeDuration), modes[1].minValue, modes[1].maxValue);
    }

    private void UpdateDisplay()
    {
        var def = modes[currentModeIndex];

        if (modeTitleText != null)
            modeTitleText.text = def.title;

        if (modeDescriptionText != null)
            modeDescriptionText.text = def.description;

        if (valueLabelText != null)
            valueLabelText.text = def.valueName;

        if (valueText != null)
        {
            if (def.mode == BattleMode.Timed)
            {
                int minutes = currentValue / 60;
                int seconds = currentValue % 60;
                valueText.text = $"< {minutes}:{seconds:D2} >";
            }
            else
            {
                valueText.text = $"< {currentValue} >";
            }
        }

        if (confirmHintText != null)
        {
            confirmHintText.text = "← → Switch Mode  |  ↑ ↓ Adjust  |  Confirm to Start  |  Cancel to Go Back";
        }
    }

    private void StartInputCooldown()
    {
        if (inputCooldown) return;
        inputCooldown = true;
        StartCoroutine(InputCooldownRoutine());
    }

    private System.Collections.IEnumerator InputCooldownRoutine()
    {
        yield return new WaitForSecondsRealtime(0.15f);
        inputCooldown = false;
    }
    #endregion
}

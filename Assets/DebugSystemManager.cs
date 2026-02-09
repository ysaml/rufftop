using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using SmallHedge.SoundManager;

public class DebugSystemManager : MonoBehaviour
{
    #region Singleton
    public static DebugSystemManager Instance { get; private set; }
    #endregion

    #region Serialized Fields
    [Header("Debug UI")]
    [SerializeField] private GameObject debugPanel;
    [SerializeField] private KeyCode toggleKey = KeyCode.F1;
    
    [Header("Debug Buttons (Optional - will auto-create if null)")]
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button resetArenaButton;
    [SerializeField] private Button skipCountdownButton;
    [SerializeField] private Button forceWinnerButton;
    [SerializeField] private Button toggleTimeScaleButton;
    [SerializeField] private Button spawnAllPlayersButton;
    [SerializeField] private Button clearAllPlayersButton;
    
    [Header("Debug Info Display")]
    [SerializeField] private TextMeshProUGUI debugInfoText;
    [SerializeField] private bool showDebugInfo = true;
    
    [Header("Settings")]
    [SerializeField] private bool enableDebugMode = true;
    [SerializeField] private float fastTimeScale = 5f;
    [SerializeField] private float slowTimeScale = 0.5f;
    #endregion

    #region Private Fields
    private bool isDebugPanelVisible = false;
    private bool isFastTimeScale = false;
    private float updateInfoTimer = 0f;
    private const float INFO_UPDATE_INTERVAL = 0.5f;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        if (debugPanel != null)
        {
            debugPanel.SetActive(false);
        }
    }

    private void Start()
    {
        SetupDebugButtons();
        UpdateDebugInfo();
    }

    private void Update()
    {
        if (!enableDebugMode) return;
        
        // Toggle debug panel with F1
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleDebugPanel();
        }
        
        // Update debug info periodically
        if (showDebugInfo && debugInfoText != null && isDebugPanelVisible)
        {
            updateInfoTimer += Time.unscaledDeltaTime;
            if (updateInfoTimer >= INFO_UPDATE_INTERVAL)
            {
                UpdateDebugInfo();
                updateInfoTimer = 0f;
            }
        }
        
        // Quick hotkeys (even when panel is closed)
        if (Input.GetKeyDown(KeyCode.F2)) QuickStartGame();
        if (Input.GetKeyDown(KeyCode.F3)) QuickResetArena();
        if (Input.GetKeyDown(KeyCode.F4)) ToggleTimeScale();
    }
    #endregion

    #region Debug Panel Control
    public void ToggleDebugPanel()
    {
        if (debugPanel == null) return;
        
        isDebugPanelVisible = !isDebugPanelVisible;
        debugPanel.SetActive(isDebugPanelVisible);
        
        if (isDebugPanelVisible)
        {
            UpdateDebugInfo();
        }
    }

    public void ShowDebugPanel()
    {
        if (debugPanel == null) return;
        isDebugPanelVisible = true;
        debugPanel.SetActive(true);
        UpdateDebugInfo();
    }

    public void HideDebugPanel()
    {
        if (debugPanel == null) return;
        isDebugPanelVisible = false;
        debugPanel.SetActive(false);
    }
    #endregion

    #region Setup
    private void SetupDebugButtons()
    {
        if (startGameButton != null)
            startGameButton.onClick.AddListener(QuickStartGame);
        
        if (resetArenaButton != null)
            resetArenaButton.onClick.AddListener(QuickResetArena);
        
        if (skipCountdownButton != null)
            skipCountdownButton.onClick.AddListener(SkipCountdown);
        
        if (forceWinnerButton != null)
            forceWinnerButton.onClick.AddListener(ForceWinner);
        
        if (toggleTimeScaleButton != null)
            toggleTimeScaleButton.onClick.AddListener(ToggleTimeScale);
        
        if (spawnAllPlayersButton != null)
            spawnAllPlayersButton.onClick.AddListener(SpawnAllPlayers);
        
        if (clearAllPlayersButton != null)
            clearAllPlayersButton.onClick.AddListener(ClearAllPlayers);
    }
    #endregion

    #region Debug Functions
    public void QuickStartGame()
    {
        Debug.Log("[Debug] Quick Start Game");
        
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("[Debug] GameManager instance not found!");
            return;
        }
        
        // Force all players to ready state and start immediately
        var spawnManager = GameManager.Instance.PlayerSpawnManager;
        MainMenuController.Instance.HideMainMenu();
        if (spawnManager != null)
        {
            var player = spawnManager.GetOnePlayerSelectUI(0);
            if (player != null)
            {
                if (!player.IsReady())
                {
                    // Try to force ready state - may need to adjust based on your PlayerSelectUI implementation
                    // TODO : fix , not working movement
                    player.Initialize();
                    player.InitializeBuild(true); // Fast build 
                    player.GetMainBey().StartSpinGradual(3f);
                    player.transform.SetPositionAndRotation(Vector3.up * 0.5f, Quaternion.identity);
                }
                SoundManager.PlaySound(SoundType.GameStart, null, 1.2f);
                AdvancedCameraController.Instance.StartFollow();
                InGameUIController.Instance.StartSequence();
                GameManager.Instance.OnCountdownComplete();
            }
            else
            {
                Debug.LogWarning("[Debug] No players spawned yet!");
            }
        }
    }

    public void QuickResetArena()
    {
        Debug.Log("[Debug] Reset Arena");
        
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetGame();
            Debug.Log("[Debug] Arena reset complete");
        }
        else
        {
            Debug.LogWarning("[Debug] GameManager instance not found!");
        }
    }

    public void SkipCountdown()
    {
        Debug.Log("[Debug] Skip Countdown");
        
        if (GameManager.Instance != null)
        {
            StopAllCoroutines(); // Stop countdown coroutines
            GameManager.Instance.OnCountdownComplete();
            Debug.Log("[Debug] Countdown skipped");
        }
    }

    public void ForceWinner()
    {
        Debug.Log("[Debug] Force Winner Check");
        
        if (GameManager.Instance != null)
        {
            GameManager.Instance.CheckForWinner();
        }
    }

    public void ToggleTimeScale()
    {
        if (GameManager.Instance == null) return;
        
        isFastTimeScale = !isFastTimeScale;
        float targetScale = isFastTimeScale ? fastTimeScale : GameManager.Instance.DefaultTimeScale;
        GameManager.Instance.SetTimeScale(targetScale);
        
        Debug.Log($"[Debug] Time Scale: {targetScale}x");
        UpdateDebugInfo();
    }

    public void SpawnAllPlayers()
    {
        Debug.Log("[Debug] Spawn All Players");
        
        var spawnManager = GameManager.Instance?.PlayerSpawnManager;
        if (spawnManager != null)
        {
            // Spawn max number of players (typically 2-4)
            int maxPlayers = 4; // Adjust based on your game
            int currentPlayers = spawnManager.GetCurrentPlayerCount;
            
            for (int i = currentPlayers; i < maxPlayers; i++)
            {
                // You may need to adjust this based on your PlayerSpawnManager implementation
                Debug.Log($"[Debug] Spawning player {i + 1}");
            }
        }
    }

    public void ClearAllPlayers()
    {
        Debug.Log("[Debug] Clear All Players");
        
        var spawnManager = GameManager.Instance?.PlayerSpawnManager;
        if (spawnManager != null)
        {
            var players = spawnManager.GetAllPlayerSelectUIs();
            if (players != null)
            {
                foreach (var player in players)
                {
                    if (player != null)
                    {
                        Destroy(player.gameObject);
                    }
                }
            }
        }
        
        QuickResetArena();
    }

    public void SetTimeScale(float scale)
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetTimeScale(scale);
            Debug.Log($"[Debug] Time Scale set to: {scale}x");
            UpdateDebugInfo();
        }
    }

    public void InstantWin()
    {
        Debug.Log("[Debug] Instant Win - Eliminating all but one player");
        
        var spawnManager = GameManager.Instance?.PlayerSpawnManager;
        if (spawnManager != null)
        {
            var players = spawnManager.GetAllPlayerSelectUIs();
            if (players != null && players.Count > 1)
            {
                // Keep first player, eliminate others
                for (int i = 1; i < players.Count; i++)
                {
                    var bey = players[i]?.GetMainBey();
                    if (bey != null)
                    {
                        // Force the bey to stop/burst
                        bey.ResetBlade();
                    }
                }
                
                // Check for winner
                GameManager.Instance?.CheckForWinner();
            }
        }
    }
    #endregion

    #region Debug Info Display
    private void UpdateDebugInfo()
    {
        if (debugInfoText == null || !showDebugInfo) return;
        
        var info = new System.Text.StringBuilder();
        info.AppendLine("=== DEBUG INFO ===");
        info.AppendLine($"Press {toggleKey} to toggle this panel");
        info.AppendLine("");
        
        // Game State
        if (GameManager.Instance != null)
        {
            info.AppendLine($"Game State: {GameManager.Instance.CurrentState}");
            info.AppendLine($"Is Paused: {GameManager.Instance.IsPaused}");
            info.AppendLine($"Has Winner: {GameManager.Instance.HasWinner}");
            info.AppendLine($"Is Checking: {GameManager.Instance.IsChecking}");
        }
        else
        {
            info.AppendLine("GameManager: NOT FOUND");
        }
        
        info.AppendLine("");
        
        // Time Info
        info.AppendLine($"Time Scale: {Time.timeScale:F2}x");
        info.AppendLine($"FPS: {(1f / Time.unscaledDeltaTime):F0}");
        info.AppendLine("");
        
        // Player Info
        var spawnManager = GameManager.Instance?.PlayerSpawnManager;
        if (spawnManager != null)
        {
            int playerCount = spawnManager.GetCurrentPlayerCount;
            info.AppendLine($"Active Players: {playerCount}");
            
            var players = spawnManager.GetAllPlayerSelectUIs();
            if (players != null)
            {
                int readyCount = 0;
                int spinningCount = 0;
                
                foreach (var player in players)
                {
                    if (player != null)
                    {
                        if (player.IsReady()) readyCount++;
                        
                        var bey = player.GetMainBey();
                        if (bey != null && bey.CurrentState == BeyState.Spinning)
                            spinningCount++;
                    }
                }
                
                info.AppendLine($"Ready Players: {readyCount}");
                info.AppendLine($"Spinning Beys: {spinningCount}");
            }
        }
        else
        {
            info.AppendLine("PlayerSpawnManager: NOT FOUND");
        }
        
        info.AppendLine("");
        info.AppendLine("=== HOTKEYS ===");
        info.AppendLine("F1: Toggle Debug Panel");
        info.AppendLine("F2: Quick Start Game");
        info.AppendLine("F3: Reset Arena");
        info.AppendLine("F4: Toggle Time Scale");
        
        debugInfoText.text = info.ToString();
    }
    #endregion

    #region Public Utilities
    public void EnableDebugMode(bool enable)
    {
        enableDebugMode = enable;
        if (!enable && debugPanel != null)
        {
            debugPanel.SetActive(false);
            isDebugPanelVisible = false;
        }
    }

    public bool IsDebugModeEnabled()
    {
        return enableDebugMode;
    }
    #endregion
}

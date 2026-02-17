using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using SmallHedge.SoundManager;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    #region Constants
    private const float COUNTDOWN_DURATION = 2f;
    private const float COUNTDOWN_NUMBER_DELAY = 1f;
    private const float GAME_START_DELAY = 1f;
    private const float CHARACTER_SELECT_DELAY = 0.1f;
    private const float LOADING_DELAY = 0.5f;
    private const float WINNER_DELAY = 3f;
    private const float WINNER_SLOWDOWN_SCALE = 0.8f;
    private const float WINNER_SLOWDOWN_DURATION = 3f;
    private const float MIN_TIMESCALE = 0.0001f;
    #endregion

    #region Cached WaitForSeconds
    private static readonly WaitForSecondsRealtime _wait0_1 = new(0.1f);
    private static readonly WaitForSecondsRealtime _wait0_5 = new(0.5f);
    private static readonly WaitForSecondsRealtime _wait1_0 = new(1f);
    private static readonly WaitForSecondsRealtime _wait5_0 = new(5f);
    #endregion

    #region Singleton
    public static GameManager Instance { get; private set; }
    #endregion

    #region Enums
    public enum GameStates
    {
        MainMenu,
        PlayerSelect,
        InGame,
        Countdown,
        Paused,
        Loading
    }
    #endregion

    #region Properties
    public GameStates CurrentState { get; private set; } = GameStates.MainMenu;
    public bool IsPaused => Mathf.Approximately(Time.timeScale, 0f);
    public bool IsChecking => isChecking;
    public bool HasWinner => hasWinner;
    public PlayerSpawnManager PlayerSpawnManager => playerSpawnManager;

    /// <summary>Called by GameModeManager to set winner state externally.</summary>
    public void SetHasWinner(bool value) => hasWinner = value;
    #endregion

    #region Serialized Fields
    [Header("Managers")]
    [SerializeField] private BladeManager bladeManager;
    [SerializeField] private PlayerSpawnManager playerSpawnManager;
    [SerializeField] private AbilityUI abilityUI;

    [Header("Settings")]
    [SerializeField] private float defaultTimeScale = 2f;
    public float DefaultTimeScale => defaultTimeScale;

    [Header("UI Elements")]
    [SerializeField] private TextMeshProUGUI countdownText;
    [SerializeField] private Image countDownImage;
    [SerializeField] private GameObject mainPlayerSelectUI;
    #endregion

    #region Private Fields
    private float previousTimeScale = 1f;
    private bool isChecking = false;
    private bool hasWinner = false;
    
    // Coroutine tracking
    private Coroutine smoothCoroutine;
    private Coroutine slowdownCoroutine;
    private Coroutine checkingCoroutine;
    private Coroutine gameStartCoroutine;
    private Coroutine characterSelectCoroutine;
    private Coroutine resetDelayCoroutine;

    private List<PlayerSelectUI> playerSelectUIs = new();
    #endregion

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        // Validate required components
        ValidateReferences();
        
        // Set default timescale
        Time.timeScale = Mathf.Max(0f, defaultTimeScale);
        previousTimeScale = Time.timeScale;
        playerSelectUIs = playerSpawnManager.GetAllPlayerSelectUIs();
    }

    void Start()
    {
        Register.ResetAllPlayers();
    }

    #region Validation
    private void ValidateReferences()
    {
        if (bladeManager == null) Debug.LogWarning("GameManager: BladeManager reference is missing!");
        if (playerSpawnManager == null) Debug.LogError("GameManager: PlayerSpawnManager reference is missing!");
        if (abilityUI == null) Debug.LogWarning("GameManager: AbilityUI reference is missing!");
        if (countdownText == null) Debug.LogWarning("GameManager: Countdown text reference is missing!");
        if (countDownImage == null) Debug.LogWarning("GameManager: Countdown image reference is missing!");
        if (mainPlayerSelectUI == null) Debug.LogWarning("GameManager: Player Select UI reference is missing!");
    }

    private bool CanTransitionToState(GameStates newState)
    {
        // Add state transition validation logic here if needed
        return true;
    }

    private void TransitionToState(GameStates newState)
    {
        if (CurrentState == newState) return;
        if (!CanTransitionToState(newState)) return;
        
        CurrentState = newState;
    }
    #endregion

    #region Time Scale Management

    // Immediately set time scale (non-negative)
    public void SetTimeScale(float scale)
    {
        Time.timeScale = Mathf.Max(0f, scale);
        if (Time.timeScale > 0f) previousTimeScale = Time.timeScale;
    }

    // Smoothly interpolate time scale to target over duration (seconds, uses unscaled time)
    public void SetTimeScaleSmooth(float targetScale, float duration)
    {
        targetScale = Mathf.Max(0f, targetScale);
        if (smoothCoroutine != null) StopCoroutine(smoothCoroutine);
        smoothCoroutine = StartCoroutine(SmoothTimeScale(targetScale, Mathf.Max(0f, duration)));
    }

    // Slowdown: immediately set to targetScale, hold for holdDuration (unscaled seconds),
    // then smoothly return to defaultTimeScale over returnDuration.
    public void Slowdown(float targetScale, float holdDuration, float returnDuration = 0.5f)
    {
        targetScale = Mathf.Max(0f, targetScale);
        if (slowdownCoroutine != null) StopCoroutine(slowdownCoroutine);
        slowdownCoroutine = StartCoroutine(SlowdownRoutine(targetScale, Mathf.Max(0f, holdDuration), Mathf.Max(0f, returnDuration)));
    }

    // Pause (sets timescale to 0)
    public void Pause()
    {
        if (!IsPaused)
        {
            CurrentState = GameStates.Paused;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
    }

    // Resume to previous timescale (or 1 if previous was 0)
    public void Resume()
    {
        if (IsPaused)
        {
            CurrentState = GameStates.InGame;
            Time.timeScale = Mathf.Max(0.0001f, previousTimeScale);
        }
    }

    // Toggle pause/resume
    public void TogglePause()
    {
        if (IsPaused) Resume(); else Pause();
    }

    // Internal smooth coroutine
    private IEnumerator SmoothTimeScale(float target, float duration)
    {
        float start = Time.timeScale;
        if (Mathf.Approximately(start, target) || duration <= 0f)
        {
            Time.timeScale = target;
            smoothCoroutine = null;
            if (Time.timeScale > 0f) previousTimeScale = Time.timeScale;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(start, target, Mathf.Clamp01(t / duration));
            yield return null;
        }

        Time.timeScale = target;
        if (Time.timeScale > 0f) previousTimeScale = Time.timeScale;
        smoothCoroutine = null;
    }

    // Internal slowdown coroutine
    private IEnumerator SlowdownRoutine(float target, float holdDuration, float returnDuration)
    {
        // cancel any smooth transition in progress
        if (smoothCoroutine != null)
        {
            StopCoroutine(smoothCoroutine);
            smoothCoroutine = null;
        }

        // apply target slowdown immediately
        Time.timeScale = target;
        if (Time.timeScale > 0f) previousTimeScale = Time.timeScale;

        // hold for the specified duration (use unscaled time so it's unaffected by timescale)
        float elapsed = 0f;
        while (elapsed < holdDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // clear this coroutine handle
        slowdownCoroutine = null;

        // smoothly return to defaultTimeScale
        SetTimeScaleSmooth(defaultTimeScale, returnDuration);
    }
    #endregion

    #region Game Flow
    public void CheckAllReady()
    {
        if (checkingCoroutine != null) StopCoroutine(checkingCoroutine);
        checkingCoroutine = StartCoroutine(StartChecking());
    }

    public IEnumerator StartChecking()
    {
        if (isChecking) yield break;
        if (playerSpawnManager == null)
        {
            Debug.LogError("GameManager: Cannot start checking - PlayerSpawnManager is null!");
            yield break;
        }
        
        isChecking = true;
        // ReadyAIPlayers(playerSpawnManager.GetAllAIPlayerSelectUIs());
        
        List<PlayerSelectUI> activePlayers = playerSpawnManager.GetAllActivePlayerSelectUIs();
        if (activePlayers == null || activePlayers.Count == 0)
        {
            Debug.LogWarning("GameManager: No players found to check!");
            isChecking = false;
            yield break;
        }
        
        // Initial check - are all players ready?
        if (!AreAllPlayersReady(activePlayers))
        {
            isChecking = false;
            yield break;
        }
        // Disable new player joining
        playerSpawnManager.DisableJoining();
        
        // Start countdown
        float countDown = 0f;
        if (countDownImage != null) countDownImage.gameObject.SetActive(true);
        
        while (countDown < COUNTDOWN_DURATION)
        {
            countDown += Time.unscaledDeltaTime;
            if (countDownImage != null) countDownImage.fillAmount = countDown / COUNTDOWN_DURATION;
            
            // Check if any player canceled
            if (!AreAllPlayersReady(activePlayers))
            {
                CancelCountdown();
                yield break;
            }
            
            yield return null;
        }

        // All checks passed - proceed to game
        TransitionToState(GameStates.Loading);
        yield return _wait0_1;
        

        
        if (gameStartCoroutine != null) StopCoroutine(gameStartCoroutine);
        gameStartCoroutine = StartCoroutine(StartGame());
        checkingCoroutine = null;
    }
    private void ReadyAIPlayers(List<PlayerSelectUI> playerSelectUIs)
    {
        if (playerSelectUIs == null) return;
        
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.isAIPlayer && !ui.IsReady())
            {
                ui.SetReady(true);
            }
        }
    }
    private bool AreAllPlayersReady(List<PlayerSelectUI> playerSelectUIs)
    {
        if (playerSelectUIs == null) return false;
        
        foreach (var ui in playerSelectUIs)
        {
            if (ui == null || !ui.IsReady())
                return false;
        }
        return true;
    }

    private void CancelCountdown()
    {
        SoundManager.PlaySound(SoundType.GameCancel, null, 0.7f);
        ToastManager.ShowToast("Countdown canceled", ToastType.Error, 3f, ToastPosition.TopLeft);
        if (checkingCoroutine != null) StopCoroutine(checkingCoroutine);
        isChecking = false;
        countDownImage.gameObject.SetActive(false);
        playerSpawnManager.EnableJoining();
    }

    public IEnumerator StartGame()
    {
        if (countDownImage != null) countDownImage.gameObject.SetActive(false);
        if (mainPlayerSelectUI != null) mainPlayerSelectUI.SetActive(false);
        List<PlayerSelectUI> activePlayers = playerSpawnManager.GetAllActivePlayerSelectUIs();
        foreach (var ui in activePlayers)
        {
            if (ui != null) ui.InitializeBuild();
        }

        TransitionToState(GameStates.InGame);
        
        if (abilityUI != null && playerSpawnManager != null)
            abilityUI.ActivatePlayers(playerSpawnManager.GetCurrentPlayerCount);
        
        if (bladeManager != null) bladeManager.StartSpin();
        // if (beyUI != null) beyUI.ResetCycle();
        
        AdvancedCameraController.Instance.StartCountdown();
        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(true);
            
            for (int i = 3; i > 0; i--)
            {
                countdownText.text = i.ToString();
                SoundManager.PlaySound(SoundType.GameStartCountdown, null, 1.0f);
                yield return _wait1_0;
            }
            
            countdownText.text = "GO!";
            SoundManager.PlaySound(SoundType.GameStart, null, 1.2f);
            AdvancedCameraController.Instance.StartFollow();
            InGameUIController.Instance.StartSequence();
            OnCountdownComplete();
            yield return _wait1_0;
            countdownText.gameObject.SetActive(false);
        }
        else
        {
            OnCountdownComplete();
        }
        foreach(var ui in activePlayers)
        {
            if (ui != null) ui.StartGame();
        }
        gameStartCoroutine = null;
    }

    public void OnCountdownComplete()
    {
        if (bladeManager != null) bladeManager.StartFall();
        isChecking = false; 
        hasWinner = false;

        // Initialize GameModeManager with all active players
        if (GameModeManager.Instance != null)
        {
            List<PlayerSelectUI> activePlayers = playerSpawnManager.GetAllActivePlayerSelectUIs();
            GameModeManager.Instance.Initialize(activePlayers);
        }
    }
    #endregion
    public void ReturnToMainMenu()
    {
        // Stop all game coroutines and reset state
        StopAllGameCoroutines();
        countDownImage.gameObject.SetActive(false);
        hasWinner = false;
        isChecking = false;

        // Clean up game mode manager
        if (GameModeManager.Instance != null)
            GameModeManager.Instance.Cleanup();
        
        // Reset managers and UI
        if (abilityUI != null) abilityUI.DeactivateBeyUI();
        mainPlayerSelectUI.SetActive(false);
        // Show main menu
        MainMenuController.Instance.ShowMainMenu();
        AdvancedCameraController.Instance.SetState(CameraState.MainMenu);
        TransitionToState(GameStates.MainMenu);
    }

    public void StartLocalMultiplayer()
    {
        playerSpawnManager.RemoveAIPlayersAndRemapHumans();
        CharacterSelect();
    }

    public void StartOnlineMultiplayer()
    {
        CharacterSelect();
    }

    public void StartSinglePlayer()
    {
        playerSpawnManager.EnableNumOfAIPlayers(1);
        CharacterSelect();
    }
    #region Character Selection
    private void CharacterSelect()
    {
        if (mainPlayerSelectUI != null) mainPlayerSelectUI.SetActive(true);
        TransitionToState(GameStates.PlayerSelect);
        AdvancedCameraController.Instance.SetState(CameraState.CharacterSelect);
    }
    #endregion

    #region Winner Detection
    public void CheckForWinner()
    {
        if (hasWinner) return;

        // If GameModeManager is active, it handles win detection for Stock/Timed modes
        if (GameModeManager.Instance != null && GameModeManager.Instance.IsMatchActive)
        {
            // GameModeManager handles this via OnPlayerDied — 
            // only do a fallback check for Stock mode (last standing)
            if (GameModeManager.Instance.CurrentMode == BattleMode.Stock)
            {
                // Stock mode winner check is done inside GameModeManager.OnPlayerDied
                return;
            }
            else if (GameModeManager.Instance.CurrentMode == BattleMode.Timed)
            {
                // Timed mode — don't check for traditional winner, timer handles it
                return;
            }
        }

        // Fallback: original last-standing check (for modes without GameModeManager)
        List<PlayerSelectUI> playerSelectUIs = playerSpawnManager?.GetAllPlayerSelectUIs();
        if (playerSelectUIs == null || playerSelectUIs.Count == 0) return;
        
        int activePlayers = 0;
        BeyMovement lastStanding = null;
        
        Slowdown(WINNER_SLOWDOWN_SCALE, WINNER_SLOWDOWN_DURATION);
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.GetMainBey() != null && ui.GetMainBey().CurrentState == BeyState.Spinning)
            {
                activePlayers++;
                lastStanding = ui.GetMainBey();
            }
        }
        
        if (activePlayers == 1 && lastStanding != null)
        {
            hasWinner = true;
            // lastStanding.Winner();
            SoundManager.PlaySound(SoundType.GameWinner, null, 0.7f);
            AdvancedCameraController.Instance.TriggerVictory(lastStanding.transform);
            InGameLogger.Instance.LogSuccess($"{lastStanding.getBeyName} WINS! #rainbow#Victory!#/rainbow#");
            // if (resetDelayCoroutine != null) StopCoroutine(resetDelayCoroutine);
            // resetDelayCoroutine = StartCoroutine(ResetAfterDelay(WINNER_DELAY));
        }
    }

    public IEnumerator ResetAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        ResetGame();
        resetDelayCoroutine = null;
    }
    #endregion

    #region Game Reset
    public void ResetGame()
    {
        if (playerSpawnManager == null) return;
        
        InGameUIController.Instance.StopSequence();
        // Stop all running coroutines
        StopAllGameCoroutines();
        
        // Reset game state
        hasWinner = false;
        isChecking = false;

        // Clean up game mode manager
        if (GameModeManager.Instance != null)
            GameModeManager.Instance.Cleanup();
        
        // Reset managers and UI
        playerSpawnManager.EnableJoining();
        if (abilityUI != null) abilityUI.DeactivateBeyUI();
        if (bladeManager != null) bladeManager.BreakAllBlades();
        
        ArenaController.Instance.ResetArena();
        // Return to character select
        CharacterSelect();
        // Reset all players
        playerSelectUIs = playerSpawnManager.GetAllActivePlayerSelectUIs();
        if (playerSelectUIs != null)
        {
            foreach (var ui in playerSelectUIs)
            {
                if (ui != null) ui.ResetGame();
            }
        }
    }
    #endregion

    #region Cleanup
    private void StopAllGameCoroutines()
    {
        if (checkingCoroutine != null)
        {
            StopCoroutine(checkingCoroutine);
            checkingCoroutine = null;
        }
        if (gameStartCoroutine != null)
        {
            StopCoroutine(gameStartCoroutine);
            gameStartCoroutine = null;
        }
        if (characterSelectCoroutine != null)
        {
            StopCoroutine(characterSelectCoroutine);
            characterSelectCoroutine = null;
        }
        if (resetDelayCoroutine != null)
        {
            StopCoroutine(resetDelayCoroutine);
            resetDelayCoroutine = null;
        }
    }

    private void OnDestroy()
    {
        // Clean up singleton reference
        if (Instance == this)
        {
            Instance = null;
        }
        
        // Stop all coroutines
        StopAllGameCoroutines();
        if (smoothCoroutine != null) StopCoroutine(smoothCoroutine);
        if (slowdownCoroutine != null) StopCoroutine(slowdownCoroutine);
    }
    #endregion
}

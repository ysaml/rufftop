using UnityEngine;

/// <summary>
/// Bridge component to integrate AdvancedCameraController with GameManager
/// Automatically syncs camera states with game states
/// </summary>
public class CameraGameManagerBridge : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AdvancedCameraController cameraController;
    [SerializeField] private GameManager gameManager;
    
    [Header("State Mapping")]
    [SerializeField] private CameraState mainMenuCamera = CameraState.MainMenu;
    [SerializeField] private CameraState playerSelectCamera = CameraState.CharacterSelect;
    [SerializeField] private CameraState inGameCamera = CameraState.InGame;
    [SerializeField] private CameraState pausedCamera = CameraState.Overview;
    [SerializeField] private CameraState loadingCamera = CameraState.Countdown;
    
    [Header("Transitions")]
    [SerializeField] private CameraTransition defaultTransition = CameraTransition.Smooth;
    [SerializeField] private float transitionDuration = 0.5f;
    
    [Header("Auto-Detection")]
    [SerializeField] private bool autoFindReferences = true;
    [SerializeField] private bool autoSyncOnStateChange = true;
    
    private GameManager.GameStates lastGameState;
    
    void Start()
    {
        if (autoFindReferences)
        {
            if (cameraController == null)
                cameraController = AdvancedCameraController.Instance;
            if (gameManager == null)
                gameManager = GameManager.Instance;
        }
        
        if (gameManager != null)
            lastGameState = gameManager.CurrentState;
        
        // Initial sync
        SyncCameraToGameState();
    }
    
    // void Update()
    // {
    //     if (!autoSyncOnStateChange || gameManager == null || cameraController == null) return;
        
    //     // Detect state changes
    //     if (gameManager.CurrentState != lastGameState)
    //     {
    //         lastGameState = gameManager.CurrentState;
    //         SyncCameraToGameState();
    //     }
        
    //     // Detect winner
    //     if (gameManager.HasWinner && cameraController.CurrentState != CameraState.Victory)
    //     {
    //         TriggerVictoryCamera();
    //     }
    // }
    
    /// <summary>
    /// Syncs the camera state to match the current game state
    /// </summary>
    public void SyncCameraToGameState()
    {
        if (gameManager == null || cameraController == null) return;
        
        CameraState targetState = gameManager.CurrentState switch
        {
            GameManager.GameStates.MainMenu => mainMenuCamera,
            GameManager.GameStates.PlayerSelect => playerSelectCamera,
            GameManager.GameStates.InGame => inGameCamera,
            GameManager.GameStates.Paused => pausedCamera,
            GameManager.GameStates.Countdown => loadingCamera,
            _ => inGameCamera
        };
        
        cameraController.SetState(targetState, defaultTransition, transitionDuration);
    }
    
    /// <summary>
    /// Triggers the victory camera sequence
    /// </summary>
    public void TriggerVictoryCamera()
    {
        if (cameraController == null) return;
        
        // Find the winner (last spinning bey)
        var targets = cameraController.Targets;
        Transform winner = null;
        
        foreach (var target in targets)
        {
            if (target != null && target.CurrentState == BeyState.Spinning)
            {
                winner = target.transform;
                break;
            }
        }
        
        if (winner != null)
        {
            cameraController.TriggerVictory(winner);
        }
    }
    
    /// <summary>
    /// Forces camera to follow specific targets
    /// </summary>
    public void StartFollowingTargets()
    {
        if (cameraController != null)
        {
            cameraController.StartFollow();
        }
    }
    
    /// <summary>
    /// Triggers a countdown camera sequence
    /// </summary>
    public void StartCountdownCamera()
    {
        if (cameraController != null)
        {
            cameraController.SetState(CameraState.Countdown, CameraTransition.Smooth);
        }
    }
    
    /// <summary>
    /// Enters replay mode
    /// </summary>
    public void StartReplayMode()
    {
        if (cameraController != null)
        {
            cameraController.StartReplayMode();
        }
    }
    
    /// <summary>
    /// Exits replay mode
    /// </summary>
    public void StopReplayMode()
    {
        if (cameraController != null)
        {
            cameraController.StopReplayMode();
        }
    }
}

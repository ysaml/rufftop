using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class MainMenuController : MonoBehaviour
{
    #region Singleton
    public static MainMenuController Instance { get; private set; }
    #endregion

    #region Serialized Fields
    [Header("Main Menu")]
    [SerializeField] private MainMenuSelectUI mainMenuSelectUI;
    [SerializeField] private PlayerInputManager playerInputManager;
    
    [Header("Settings")]
    [SerializeField] private bool autoLinkFirstPlayer = true;
    [SerializeField] private bool allowPlayerSwitching = true;
    #endregion

    #region Private Fields
    private List<PlayerInput> activePlayers = new List<PlayerInput>();
    private PlayerInput currentMenuPlayer;
    #endregion

    #region Unity Lifecycle
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        ValidateReferences();
    }

    void OnEnable()
    {
        if (playerInputManager != null)
        {
            playerInputManager.onPlayerJoined += OnPlayerJoined;
            playerInputManager.onPlayerLeft += OnPlayerLeft;
        }
    }

    void OnDisable()
    {
        if (playerInputManager != null)
        {
            playerInputManager.onPlayerJoined -= OnPlayerJoined;
            playerInputManager.onPlayerLeft -= OnPlayerLeft;
        }
    }
    #endregion
    public void HideMainMenu()
    {
        if (mainMenuSelectUI != null)
        {
            mainMenuSelectUI.gameObject.SetActive(false);
        }
    }

    public void ShowMainMenu()
    {
        if (mainMenuSelectUI != null)
        {
            mainMenuSelectUI.gameObject.SetActive(true);
        }
    }
    #region Validation
    private void ValidateReferences()
    {
        if (mainMenuSelectUI == null)
        {
            Debug.LogError("MainMenuController: MainMenuSelectUI reference is missing!");
        }
        if (playerInputManager == null)
        {
            Debug.LogWarning("MainMenuController: PlayerInputManager reference is missing!");
        }
    }
    #endregion

    #region Player Management
    private void OnPlayerJoined(PlayerInput playerInput)
    {
        if (playerInput == null) return;

        // Add to active players list
        if (!activePlayers.Contains(playerInput))
        {
            activePlayers.Add(playerInput);
        }

        // Auto-link first player to main menu if enabled
        if (autoLinkFirstPlayer && mainMenuSelectUI != null && !mainMenuSelectUI.IsLinked)
        {
            LinkPlayerToMenu(playerInput);
        }

        Debug.Log($"MainMenuController: Player {playerInput.playerIndex} joined. Total players: {activePlayers.Count}");
    }

    private void OnPlayerLeft(PlayerInput playerInput)
    {
        if (playerInput == null) return;

        // Remove from active players
        activePlayers.Remove(playerInput);

        // If this was the menu controller, assign to next available player
        if (mainMenuSelectUI != null && mainMenuSelectUI.IsLinkedToPlayer(playerInput))
        {
            mainMenuSelectUI.UnlinkPlayer();
            
            // Auto-assign to next available player
            if (activePlayers.Count > 0)
            {
                LinkPlayerToMenu(activePlayers[0]);
            }
        }

        Debug.Log($"MainMenuController: Player {playerInput.playerIndex} left. Total players: {activePlayers.Count}");
    }

    public void LinkPlayerToMenu(PlayerInput playerInput)
    {
        if (mainMenuSelectUI == null || playerInput == null) return;

        // Unlink previous player's menu controller if exists
        if (currentMenuPlayer != null && currentMenuPlayer != playerInput)
        {
            if (currentMenuPlayer.TryGetComponent<MainMenuPlayerController>(out var oldController))
            {
                oldController.SetUI(null);
            }
        }

        // Link new player
        mainMenuSelectUI.LinkPlayer(playerInput);
        currentMenuPlayer = playerInput;

        // Set up the player's controller
        if (playerInput.TryGetComponent<MainMenuPlayerController>(out var controller))
        {
            controller.SetUI(mainMenuSelectUI);
        }
        else
        {
            // Add controller if missing
            var newController = playerInput.gameObject.AddComponent<MainMenuPlayerController>();
            newController.SetUI(mainMenuSelectUI);
        }
    }

    public void UnlinkPlayerFromMenu(PlayerInput playerInput)
    {
        if (mainMenuSelectUI == null || playerInput == null) return;
        
        if (mainMenuSelectUI.IsLinkedToPlayer(playerInput))
        {
            mainMenuSelectUI.UnlinkPlayer();
            currentMenuPlayer = null;

            if (playerInput.TryGetComponent<MainMenuPlayerController>(out var controller))
            {
                controller.SetUI(null);
            }
        }
    }

    public void SwitchMenuPlayerToNext()
    {
        if (!allowPlayerSwitching || activePlayers.Count <= 1) return;

        int currentIndex = currentMenuPlayer != null ? activePlayers.IndexOf(currentMenuPlayer) : -1;
        int nextIndex = (currentIndex + 1) % activePlayers.Count;

        if (nextIndex >= 0 && nextIndex < activePlayers.Count)
        {
            LinkPlayerToMenu(activePlayers[nextIndex]);
        }
    }

    public void SwitchMenuPlayerToPrevious()
    {
        if (!allowPlayerSwitching || activePlayers.Count <= 1) return;

        int currentIndex = currentMenuPlayer != null ? activePlayers.IndexOf(currentMenuPlayer) : -1;
        int prevIndex = currentIndex - 1;
        if (prevIndex < 0) prevIndex = activePlayers.Count - 1;

        if (prevIndex >= 0 && prevIndex < activePlayers.Count)
        {
            LinkPlayerToMenu(activePlayers[prevIndex]);
        }
    }
    #endregion

    #region Public API
    public PlayerInput GetCurrentMenuPlayer() => currentMenuPlayer;
    
    public int GetActivePlayerCount() => activePlayers.Count;
    
    public List<PlayerInput> GetActivePlayers() => new List<PlayerInput>(activePlayers);

    public bool IsPlayerControllingMenu(PlayerInput player)
    {
        return currentMenuPlayer == player;
    }
    #endregion

    #region Cleanup
    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion
}

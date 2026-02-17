using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using SmallHedge.SoundManager;

public class PlayerSpawnManager : MonoBehaviour
{
    [SerializeField]  PlayerInputManager playerInputManager;
    [SerializeField] List<PlayerSelectUI> playerSelectUIs;
    private int nextSpawnIndex = 0;
    private int playerCount = 0;
    private int aiPlayerCount = 0;
    public int GetCurrentPlayerCount => playerCount + aiPlayerCount;

    void Start()
    {
        // Ensure UIs start disabled
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null)
            {
                ui.gameObject.SetActive(false);
            }
        }

        // Pre-warm TMP and other UI cost across frames to avoid a single hitch
        StartCoroutine(PrewarmUI());
    }

    void OnEnable()
    {
        playerInputManager.onPlayerJoined += OnPlayerJoined;
        playerInputManager.onPlayerLeft += OnPlayerLeft;
    }
     void OnDisable()
    {
        playerInputManager.onPlayerJoined -= OnPlayerJoined;
        playerInputManager.onPlayerLeft -= OnPlayerLeft;
    }

    IEnumerator PrewarmUI()
    {
        // Find all TMP elements (including inactive) and force a mesh update in small batches
        var tmps = FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None);
        int batch = 8;
        for (int i = 0; i < tmps.Length; i++)
        {
            tmps[i].ForceMeshUpdate();
            if ((i % batch) == 0) yield return null; // spread workload over frames
        }

        // Also warm PlayerSelectUI components (call a lightweight init if present)
        for (int i = 0; i < playerSelectUIs.Count; i++)
        {
            var ui = playerSelectUIs[i];
            if (ui != null)
            {
                // If PlayerSelectUI has an inexpensive Prepare / Warmup method, call it here.
                // Example (uncomment if implemented): ui.PrepareForEnable();
            }
            if ((i % batch) == 0) yield return null;
        }
    }

    // This method is called automatically when a player joins
    public void OnPlayerJoined(PlayerInput playerInput)
    {
        // Get the next available PlayerSelectUI using a rotating index to avoid scanning from start each time
        PlayerSelectUI selectedUI = GetNextAvailablePlayerSelectUI();
        if (selectedUI != null)
        {
            selectedUI.isLinked = true;
            selectedUI.gameObject.SetActive(true);
            selectedUI.enabled = true;
            selectedUI.SetIsAI(false);

            // Assign player ID based on slot position (P1, P2, P3, P4)
            int slotIndex = playerSelectUIs.IndexOf(selectedUI);
            string playerId = $"P{slotIndex + 1}";
            selectedUI.SetPlayerId(playerId);

            // Use TryGetComponent to avoid creating temporary allocations from GetComponent
            if (playerInput.TryGetComponent<PlayerSelectController>(out var controller))
            {
                controller.SetUI(selectedUI);
            }
            else
            {
                Debug.LogWarning("PlayerSelectController missing on joined player.");
            }
            playerCount++;
            SoundManager.PlaySound(SoundType.PlayerJoin, null, 1f);
            ToastManager.ShowToast($"Player {playerInput.playerIndex + 1} Joined!", ToastType.Success, 3f, ToastPosition.BottomRight);
        }
        else
        {
            Debug.LogWarning("No available PlayerSelectUI for new player.");
        }
    }
    public void DisableJoining()
    {
        playerInputManager.DisableJoining();
        // Debug.Log("Player joining disabled.");
    }

    // Call this method when you want to allow new players to join
    public void EnableJoining()
    {
        playerInputManager.EnableJoining();
        // Debug.Log("Player joining enabled.");
    }
    private PlayerSelectUI GetNextAvailablePlayerSelectUI()
    {
        // Start searching at nextSpawnIndex, wrap around once
        int count = playerSelectUIs.Count;
        if (count == 0) return null;

        for (int i = 0; i < count; i++)
        {
            int idx = (nextSpawnIndex + i) % count;
            var ui = playerSelectUIs[idx];
            if (ui != null && !ui.isLinked)
            {
                // update nextSpawnIndex to the following slot for next time
                nextSpawnIndex = (idx + 1) % count;
                return ui;
            }
        }
        return null;
    }

    public void OnPlayerLeft(PlayerInput player)
    {
        PlayerSelectUI ui = GetPlayerSelectUI(player);
        if (ui != null)
        {
            ui.isLinked = false;
            ui.gameObject.SetActive(false);
            ui.enabled = false;
            
            // Update nextSpawnIndex to point to the freed slot for optimal reuse
            int freedSlotIndex = playerSelectUIs.IndexOf(ui);
            if (freedSlotIndex >= 0 && freedSlotIndex < nextSpawnIndex)
            {
                nextSpawnIndex = freedSlotIndex;
            }
        }
        
        if (playerCount > 0)
        {
            playerCount--;
        }
        
        // Remove the specific instance of the player prefab from the scene
        Destroy(player.gameObject);

        // Debug.Log($"Player left: {player.playerIndex}, remaining players: {playerCount}");
        ToastManager.ShowToast($"Player {player.playerIndex + 1} Left!", ToastType.Info, 3f, ToastPosition.Top);
        SoundManager.PlaySound(SoundType.PlayerLeft, null, 1f);
    }

    private PlayerSelectUI GetPlayerSelectUI(PlayerInput player)
    {
        // Try to find the UI through the PlayerSelectController
        if (player.TryGetComponent<PlayerSelectController>(out var controller))
        {
            return controller.GetCurrentUI();
        }
        
        // Fallback: return the first linked non-AI UI
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.isLinked && !ui.isAIPlayer)
            {
                return ui;
            }
        }
        return null;
    }

    public void EnableNumOfAIPlayers(int numAI)
    {
        // First disable all existing AI players to clean slate
        DisableAllAIPlayers();
        
        aiPlayerCount = numAI;
        
        // Find available slots (starting after human players if possible)
        int count = 0;
        for (int i = 0; i < playerSelectUIs.Count && count < numAI; i++)
        {
            var ui = playerSelectUIs[i];
            if (ui != null && !ui.isLinked)
            {
                ui.gameObject.SetActive(true);
                ui.SetIsAI(true);
                ui.enabled = true;
                ui.SetReady(true);

                // Assign player ID based on slot position
                string playerId = $"P{i + 1}";
                ui.SetPlayerId(playerId);

                count++;
            }
        }
        Debug.Log($"Enabled {count} AI players out of {numAI} requested");
    }

    public void DisableAllAIPlayers()
    {
        aiPlayerCount = 0;

        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.isAIPlayer)
            {
                ui.gameObject.SetActive(false);
                ui.SetIsAI(false);
                ui.enabled = false;
                ui.SetReady(false);
            }
        }
    }

    /// <summary>
    /// Removes all AI players and remaps human players to start from the beginning slots
    /// Useful when switching from single player (with AI) to multiplayer
    /// </summary>
    public void RemoveAIPlayersAndRemapHumans()
    {
        // First, collect all human players
        List<PlayerSelectController> humanControllers = new List<PlayerSelectController>();
        
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.isLinked && !ui.isAIPlayer)
            {
                // Find the associated PlayerSelectController
                var controllers = FindObjectsByType<PlayerSelectController>(FindObjectsSortMode.None);
                foreach (var controller in controllers)
                {
                    if (controller.GetCurrentUI() == ui)
                    {
                        humanControllers.Add(controller);
                        break;
                    }
                }
            }
        }

        // Disable all AI players
        DisableAllAIPlayers();

        // Clear all UI links temporarily
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null)
            {
                ui.isLinked = false;
                ui.gameObject.SetActive(false);
                ui.enabled = false;
            }
        }

        // Remap human players starting from slot 0
        for (int i = 0; i < humanControllers.Count && i < playerSelectUIs.Count; i++)
        {
            var ui = playerSelectUIs[i];
            var controller = humanControllers[i];
            
            if (ui != null && controller != null)
            {
                ui.isLinked = true;
                ui.gameObject.SetActive(true);
                ui.enabled = true;
                ui.SetIsAI(false);
                controller.SetUI(ui);
            }
        }

        // Update nextSpawnIndex to the next available slot after remapped players
        nextSpawnIndex = humanControllers.Count % playerSelectUIs.Count;
        
        Debug.Log($"Remapped {humanControllers.Count} human players, next spawn index: {nextSpawnIndex}");
    }

    public List<PlayerSelectUI> GetAllPlayerSelectUIs()
    {
        List<PlayerSelectUI> allUIs = new List<PlayerSelectUI>();
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null)
            {
                allUIs.Add(ui);
            }
        }
        return allUIs;
    }

    public PlayerSelectUI GetOnePlayerSelectUI(int index)
    {
        if (index >= 0 && index < playerSelectUIs.Count)
        {
            return playerSelectUIs[index];
        }
        return null;
    }

    public List<PlayerSelectUI> GetAllActivePlayerSelectUIs()
    {
        List<PlayerSelectUI> allActiveUIs = new();
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.isLinked)
            {
                allActiveUIs.Add(ui);
            } else if(Register.CurrentGameMode == GameMode.SinglePlayer && ui != null && ui.isAIPlayer)
            {
                allActiveUIs.Add(ui);
            }
        }
        return allActiveUIs;
    }

    public List<PlayerSelectUI> GetAllAIPlayerSelectUIs()
    {
        List<PlayerSelectUI> allAIUIs = new();
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.isAIPlayer)
            {
                allAIUIs.Add(ui);
            }
        }
        return allAIUIs;
    }

    public List<PlayerSelectUI> GetAllHumanPlayerSelectUIs()
    {
        List<PlayerSelectUI> humanUIs = new();
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.isLinked && !ui.isAIPlayer)
            {
                humanUIs.Add(ui);
            }
        }
        return humanUIs;
    }

    public int GetHumanPlayerCount()
    {
        return GetAllHumanPlayerSelectUIs().Count;
    }

    public int GetAIPlayerCount()
    {
        return GetAllAIPlayerSelectUIs().Count;
    }

    /// <summary>
    /// Switches from single player mode to multiplayer mode by removing AI players and optimizing human player slots
    /// </summary>
    public void SwitchToMultiplayerMode()
    {
        RemoveAIPlayersAndRemapHumans();
        Debug.Log("Switched to multiplayer mode - AI players removed, human players remapped");
    }

    /// <summary>
    /// Switches to single player mode by ensuring one human player and adding AI as needed
    /// </summary>
    public void SwitchToSinglePlayerMode(int numAI = 1)
    {
        // If we have more than one human player, we might want to keep only one
        // But for now, just add AI players to fill slots
        EnableNumOfAIPlayers(numAI);
        Debug.Log($"Switched to single player mode with {numAI} AI player(s)");
    }
}

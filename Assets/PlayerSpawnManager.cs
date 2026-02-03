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
        }
        playerCount--;
        nextSpawnIndex = (nextSpawnIndex - 1 + playerSelectUIs.Count) % playerSelectUIs.Count;
        // Remove the specific instance of the player prefab from the scene
        Destroy(player.gameObject);

        Debug.Log("Player left: " + player.playerIndex);
        ToastManager.ShowToast($"Player {player.playerIndex + 1} Left!", ToastType.Info, 3f, ToastPosition.Top);
        SoundManager.PlaySound(SoundType.PlayerLeft, null, 1f);
    }

    private PlayerSelectUI GetPlayerSelectUI(PlayerInput player)
    {
        // If PlayerSelectUI should be associated to a particular player, store that mapping in PlayerSelectUI (recommended).
        // For now, return the first linked UI to preserve original behavior.
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.isLinked)
            {
                return ui;
            }
        }
        return null;
    }

    public void EnableNumOfAIPlayers(int numAI)
    {
        aiPlayerCount = numAI;
        
        // Solo game: make an AI if only a single real player is linked
        int count = 0 ;
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && !ui.isLinked)
            {
                if(count >= numAI)
                    break;
                ui.SetIsAI(true);
                ui.enabled = true;
                ui.setReady(true);
                ui.gameObject.SetActive(true);
                count++;
            }
        }
    }

    public void DisableAllAIPlayers()
    {
        aiPlayerCount = 0;

        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.isAIPlayer)
            {
                ui.SetIsAI(false);
                ui.enabled = false;
                ui.setReady(false);
                ui.gameObject.SetActive(false);
            }
        }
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

    public List<PlayerSelectUI> GetAllActivePlayerSelectUIs()
    {
        List<PlayerSelectUI> allActiveUIs = new List<PlayerSelectUI>();
        foreach (var ui in playerSelectUIs)
        {
            if (ui != null && ui.isLinked)
            {
                allActiveUIs.Add(ui);
            }
        }
        return allActiveUIs;
    }
}

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using SmallHedge.SoundManager;

/// <summary>
/// Manages battle mode rules (Stock, Timed) — tracks stocks per player,
/// handles respawn logic, integrates with InGameUIController for timer,
/// and determines win conditions.
///
/// Setup:
///   - Attach to a persistent GameObject (uses DontDestroyOnLoad).
///   - GameModeSelectUI sets CurrentBattleMode and settings before match start.
///   - GameManager calls Initialize() after transitioning to InGame.
///   - BeyMovement.Die() calls OnPlayerDied() instead of directly checking winner.
/// </summary>
public class GameModeManager : MonoBehaviour
{
    #region Singleton
    public static GameModeManager Instance { get; private set; }
    #endregion

    #region Constants
    private const float RESPAWN_DELAY = 2f;
    private const float RESPAWN_HEIGHT = 3f;
    private const float RESPAWN_INVINCIBILITY = 1.5f;
    #endregion

    #region Settings (set before match via UI)
    [Header("Mode Settings")]
    [SerializeField] private BattleMode currentMode = BattleMode.Stock;
    [SerializeField] private int defaultStockCount = 3;
    [SerializeField] private float defaultTimeDuration = 120f;

    [Header("Respawn")]
    [SerializeField] private float respawnDelay = RESPAWN_DELAY;
    [SerializeField] private float respawnHeight = RESPAWN_HEIGHT;
    #endregion

    #region Properties
    public BattleMode CurrentMode => currentMode;
    public int DefaultStockCount => defaultStockCount;
    public float DefaultTimeDuration => defaultTimeDuration;
    public bool IsMatchActive => isMatchActive;
    #endregion

    #region Private Fields
    private Dictionary<BeyMovement, int> playerStocks = new();
    private Dictionary<BeyMovement, int> playerKOs = new();
    private Dictionary<BeyMovement, PlayerSelectUI> beyToPlayerUI = new();
    private bool isMatchActive = false;
    private Coroutine timerCoroutine;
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
    }

    #region Public API — Configuration

    /// <summary>Set the battle mode before the match starts.</summary>
    public void SetBattleMode(BattleMode mode)
    {
        currentMode = mode;
    }

    /// <summary>Set the number of stocks for Stock mode.</summary>
    public void SetStockCount(int stocks)
    {
        defaultStockCount = Mathf.Max(1, stocks);
    }

    /// <summary>Set the time limit for Timed mode (seconds).</summary>
    public void SetTimeDuration(float seconds)
    {
        defaultTimeDuration = Mathf.Max(10f, seconds);
    }
    #endregion

    #region Public API — Match Lifecycle

    /// <summary>
    /// Called by GameManager after all players are spawned and game starts.
    /// Initializes stocks/KO tracking for all active players.
    /// </summary>
    public void Initialize(List<PlayerSelectUI> activePlayers)
    {
        playerStocks.Clear();
        playerKOs.Clear();
        beyToPlayerUI.Clear();
        isMatchActive = true;

        // Reset battle stats for all players before match
        foreach (var ui in activePlayers)
        {
            if (ui == null) continue;
            string playerId = ui.GetPlayerId;
            if (!string.IsNullOrEmpty(playerId))
            {
                Register.GetPlayerData(playerId).ResetBattleStats();
            }
        }

        foreach (var ui in activePlayers)
        {
            if (ui == null) continue;
            BeyMovement bey = ui.GetMainBey();
            if (bey == null) continue;

            beyToPlayerUI[bey] = ui;

            if (currentMode == BattleMode.Stock)
            {
                playerStocks[bey] = defaultStockCount;
            }
            playerKOs[bey] = 0;
        }

        // For Timed mode, hook into InGameUIController's countdown end
        if (currentMode == BattleMode.Timed)
        {
            if (InGameUIController.Instance != null)
            {
                InGameUIController.Instance.OnCountdownEnd += OnTimerExpired;
            }
        }

        Debug.Log($"GameModeManager: Initialized — Mode={currentMode}, Players={activePlayers.Count}" +
                  (currentMode == BattleMode.Stock ? $", Stocks={defaultStockCount}" : $", Time={defaultTimeDuration}s"));
    }

    /// <summary>
    /// Called by BeyMovement.Die() — handles stock deduction, respawn, or elimination.
    /// </summary>
    public void OnPlayerDied(BeyMovement deadBey)
    {
        if (!isMatchActive || deadBey == null) return;

        // Credit KO to the last player who hit them (if tracked), 
        // for now just track deaths
        switch (currentMode)
        {
            case BattleMode.Stock:
                HandleStockDeath(deadBey);
                break;

            case BattleMode.Timed:
                HandleTimedDeath(deadBey);
                break;
        }
    }

    /// <summary>
    /// Clean up when returning to menu or resetting.
    /// </summary>
    public void Cleanup()
    {
        isMatchActive = false;
        playerStocks.Clear();
        playerKOs.Clear();
        beyToPlayerUI.Clear();

        if (InGameUIController.Instance != null)
        {
            InGameUIController.Instance.OnCountdownEnd -= OnTimerExpired;
        }

        StopAllCoroutines();
    }

    /// <summary>Get remaining stocks for a player (Stock mode).</summary>
    public int GetStocks(BeyMovement bey)
    {
        return playerStocks.TryGetValue(bey, out int stocks) ? stocks : 0;
    }

    /// <summary>Get KO count for a player.</summary>
    public int GetKOs(BeyMovement bey)
    {
        return playerKOs.TryGetValue(bey, out int kos) ? kos : 0;
    }

    /// <summary>Check if a player is eliminated (Stock mode only).</summary>
    public bool IsEliminated(BeyMovement bey)
    {
        if (currentMode != BattleMode.Stock) return false;
        return playerStocks.TryGetValue(bey, out int stocks) && stocks <= 0;
    }
    #endregion

    #region Stock Mode

    private void HandleStockDeath(BeyMovement deadBey)
    {
        if (!playerStocks.ContainsKey(deadBey)) return;

        playerStocks[deadBey]--;
        int remaining = playerStocks[deadBey];

        // Track death in battle stats
        string deadPlayerId = deadBey.GetPlayerId;
        if (!string.IsNullOrEmpty(deadPlayerId))
        {
            var deadPlayerData = Register.GetPlayerData(deadPlayerId);
            
            // Check if this was a self-destruct (no attacker or attacker is self)
            if (deadBey.LastAttacker == null || deadBey.LastAttacker == deadBey)
            {
                deadPlayerData.RecordSelfDestruct();
            }
            else
            {
                deadPlayerData.RecordDeath(deadBey.LastAttacker.GetPlayerId);
                
                // Credit kill to attacker
                string attackerId = deadBey.LastAttacker.GetPlayerId;
                if (!string.IsNullOrEmpty(attackerId))
                {
                    Register.GetPlayerData(attackerId).RecordKill(deadBey.GetPlayerId);
                }
            }
        }

        // Credit KO to all other surviving players (for legacy KO tracking)
        foreach (var kvp in playerStocks)
        {
            if (kvp.Key != deadBey && kvp.Value > 0 && kvp.Key.CurrentState == BeyState.Spinning)
            {
                playerKOs[kvp.Key] = playerKOs.GetValueOrDefault(kvp.Key) + 1;
            }
        }

        string beyName = deadBey.getBeyName ?? "Player";
        InGameLogger.Instance?.LogWarning($"{beyName} lost a stock! ({remaining} remaining)");

        if (remaining <= 0)
        {
            // Player is eliminated
            InGameLogger.Instance.LogError($"{beyName} has been #rainbow#ELIMINATED!#/rainbow#");
            CheckForStockWinner();
        }
        else
        {
            // Respawn
            StartCoroutine(RespawnPlayer(deadBey));
        }
    }

    private void CheckForStockWinner()
    {
        if (!isMatchActive) return;

        int aliveCount = 0;
        BeyMovement lastAlive = null;

        foreach (var kvp in playerStocks)
        {
            if (kvp.Value > 0)
            {
                aliveCount++;
                lastAlive = kvp.Key;
            }
        }

        if (aliveCount <= 1 && lastAlive != null)
        {
            // We have a winner!
            EndMatch(lastAlive);
        }
        else if (aliveCount == 0)
        {
            // Everyone eliminated at same time — draw
            InGameLogger.Instance.LogWarning("DRAW! All players eliminated!");
            isMatchActive = false;
            GameManager.Instance.CheckForWinner();
        }
    }
    #endregion

    #region Timed Mode

    private void HandleTimedDeath(BeyMovement deadBey)
    {
        // In timed mode, deaths don't eliminate — just respawn
        // Track death in battle stats
        string deadPlayerId = deadBey.GetPlayerId;
        if (!string.IsNullOrEmpty(deadPlayerId))
        {
            var deadPlayerData = Register.GetPlayerData(deadPlayerId);
            
            // Check if this was a self-destruct
            if (deadBey.LastAttacker == null || deadBey.LastAttacker == deadBey)
            {
                deadPlayerData.RecordSelfDestruct();
            }
            else
            {
                deadPlayerData.RecordDeath(deadBey.LastAttacker.GetPlayerId);
                
                // Credit kill to attacker
                string attackerId = deadBey.LastAttacker.GetPlayerId;
                if (!string.IsNullOrEmpty(attackerId))
                {
                    Register.GetPlayerData(attackerId).RecordKill(deadBey.GetPlayerId);
                }
            }
        }

        // Track KO for legacy scoring
        foreach (var kvp in beyToPlayerUI)
        {
            if (kvp.Key != deadBey && kvp.Key.CurrentState == BeyState.Spinning)
            {
                playerKOs[kvp.Key] = playerKOs.GetValueOrDefault(kvp.Key) + 1;
            }
        }

        string beyName = deadBey.getBeyName ?? "Player";
        InGameLogger.Instance.Log($"{beyName} was KO'd! Respawning...");

        StartCoroutine(RespawnPlayer(deadBey));
    }

    private void OnTimerExpired()
    {
        if (!isMatchActive || currentMode != BattleMode.Timed) return;

        // Timer ran out — determine winner by most KOs
        BeyMovement winner = null;
        int highestKOs = -1;

        foreach (var kvp in playerKOs)
        {
            if (kvp.Value > highestKOs)
            {
                highestKOs = kvp.Value;
                winner = kvp.Key;
            }
        }

        if (winner != null)
        {
            InGameLogger.Instance.LogSuccess($"TIME'S UP! {winner.getBeyName ?? "Player"} wins with {highestKOs} KOs!");
            EndMatch(winner);
        }
        else
        {
            InGameLogger.Instance.LogWarning("TIME'S UP! It's a DRAW!");
            isMatchActive = false;
        }
    }
    #endregion

    #region Respawn

    private IEnumerator RespawnPlayer(BeyMovement bey)
    {
        if (bey == null) yield break;

        // Find a safe spawn position on the arena
        Vector3 spawnPos = GetRespawnPosition();

        // Re-enable the bey
        bey.ResetBlade();
        // Restart spinning
        bey.StartSpinGradual(2f);
        bey.transform.SetPositionAndRotation(spawnPos, Quaternion.identity);
        AdvancedCameraController.Instance.AddTarget(bey);

        yield return new WaitForSecondsRealtime(respawnDelay);

        if (!isMatchActive) yield break;
        
        bey.ActivateGravity();
        SoundManager.PlaySound(SoundType.UIReady, null, 0.5f);
        ParticleEffectManager.Instance.PlayEffect(spawnPos, ParticleEffectType.LightImpact);

        string beyName = bey.getBeyName ?? "Player";
        if (currentMode == BattleMode.Stock)
        {
            int stocks = GetStocks(bey);
            InGameLogger.Instance.LogWarning($"{beyName} respawned! ({stocks} stocks left)");
        }
        else
        {
            InGameLogger.Instance.Log($"{beyName} respawned!");
        }
    }

    /// <summary>
    /// Gets a random position on the arena for respawning.
    /// Uses the arena center with a random offset + height.
    /// </summary>
    private Vector3 GetRespawnPosition()
    {
        Vector3 arenaCenter = Vector3.zero;
        // Random position within arena radius
        float arenaRadius = 3f; // Conservative radius
        Vector2 randomCircle = Random.insideUnitCircle * arenaRadius;
        return new Vector3(
            arenaCenter.x + randomCircle.x,
            arenaCenter.y + respawnHeight,
            arenaCenter.z + randomCircle.y
        );
    }
    #endregion

    #region Match End Processing

    /// <summary>
    /// Process the winning player - award victory points and coins, mark as winner.
    /// </summary>
    private void ProcessWinner(BeyMovement winner)
    {
        if (winner == null) return;

        string playerId = winner.GetPlayerId;
        if (string.IsNullOrEmpty(playerId)) return;

        var playerData = Register.GetPlayerData(playerId);
        
        // Award victory rewards
        int victoryCoins = 100 + winner.EffectiveCoinBonus;
        
        // Bonus coins based on performance
        int performanceBonus = 0;
        if (currentMode == BattleMode.Timed)
        {
            int kos = GetKOs(winner);
            performanceBonus = kos * 10; // 10 coins per KO
        }
        else if (currentMode == BattleMode.Stock)
        {
            int stocksRemaining = GetStocks(winner);
            performanceBonus = stocksRemaining * 15; // 15 coins per stock remaining
        }

        int totalCoins = victoryCoins + performanceBonus;
        playerData.AddPoints(1);
        playerData.AddCoins(totalCoins);
        playerData.SetWinner(true);

        string beyName = winner.getBeyName ?? "Player";
        Debug.Log($"{beyName} (WINNER) received {totalCoins} coins ({victoryCoins} victory + {performanceBonus} performance)");
    }

    /// <summary>
    /// Process a losing player - award participation coins and mark as loser.
    /// </summary>
    private void ProcessLoser(BeyMovement loser)
    {
        if (loser == null) return;

        string playerId = loser.GetPlayerId;
        if (string.IsNullOrEmpty(playerId)) return;

        var playerData = Register.GetPlayerData(playerId);
        
        // Award participation coins (base amount + a portion of their coin bonus)
        int participationCoins = 25 + (loser.EffectiveCoinBonus / 2);
        
        // Bonus coins based on KOs in timed mode or survival in stock mode
        int performanceBonus = 0;
        if (currentMode == BattleMode.Timed)
        {
            int kos = GetKOs(loser);
            performanceBonus = kos * 5; // 5 coins per KO
        }
        else if (currentMode == BattleMode.Stock)
        {
            int stocksRemaining = GetStocks(loser);
            performanceBonus = stocksRemaining * 10; // 10 coins per stock remaining
        }

        int totalCoins = participationCoins + performanceBonus;
        playerData.AddCoins(totalCoins);
        playerData.SetWinner(false);

        string beyName = loser.getBeyName ?? "Player";
        Debug.Log($"{beyName} received {totalCoins} coins ({participationCoins} base + {performanceBonus} performance)");
    }

    /// <summary>
    /// End the match with a winner - process all players and trigger victory effects.
    /// </summary>
    private void EndMatch(BeyMovement winner)
    {
        if (!isMatchActive) return;
        isMatchActive = false;

        // Process all losers first
        foreach (var kvp in beyToPlayerUI)
        {
            if (kvp.Key != winner)
            {
                ProcessLoser(kvp.Key);
            }
        }

        // Process the winner
        ProcessWinner(winner);

        // Victory effects
        SoundManager.PlaySound(SoundType.GameWinner, null, 0.7f);
        GameManager.Instance.Slowdown(0.8f, 3f);
        AdvancedCameraController.Instance.TriggerVictory(winner.transform);

        // Victory message
        string name = winner.getBeyName ?? "Player";
        int kos = GetKOs(winner);

        if (currentMode == BattleMode.Stock)
        {
            InGameLogger.Instance?.LogSuccess($"{name} WINS! #rainbow#Victory!#/rainbow#");
        }
        else
        {
            InGameLogger.Instance?.LogSuccess($"{name} WINS with {kos} KOs! #rainbow#Victory!#/rainbow#");
        }

        // Mark winner in GameManager
        GameManager.Instance.SetHasWinner(true);
    }
    #endregion

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (InGameUIController.Instance != null)
        {
            InGameUIController.Instance.OnCountdownEnd -= OnTimerExpired;
        }
    }
}

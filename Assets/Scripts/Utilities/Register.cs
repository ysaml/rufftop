using System.Collections.Generic;

public static class Register
{
    public const string PLAYER_PREFS_COINS = "PlayerCoins";
    public const string PLAYER_PREFS_HIGHSCORE = "PlayerHighScore";

    // Add other constants as needed

    static readonly string[] tips = new string[]
    {
        "Tip: When shield is broken, you lose 50% control until it recovers!",
        "Tip: Use the dash ability to evade attacks.",
        "Tip: Use the dash ability to attack opponents quickly.",
        "Tip: Timing your shield can save you from heavy damage.",
        "Tip: Practice makes perfect! Keep battling to improve your skills.",
        "Tip: Some parts will break after battles. Buy replacements in the Shop!",
    };
    public static string GetRandomTip()
    {
        int randomIndex = UnityEngine.Random.Range(0, tips.Length);
        return tips[randomIndex];
    }

    public static GameMode CurrentGameMode { get;  set; } = GameMode.SinglePlayer;

    // Battle mode settings (Stock vs Timed) — set by GameModeSelectUI before match
    public static BattleMode CurrentBattleMode { get; set; } = BattleMode.Stock;
    public static int LastStockCount { get; set; } = 3;
    public static float LastTimeDuration { get; set; } = 120f;

    #region Player Data System
    /// <summary>
    /// Global player data store. Keyed by player ID ("P1", "P2", "P3", "P4").
    /// Any script can access a player's coins/points without needing a BeyMovement reference.
    /// Usage: Register.GetPlayerData("P1").coins
    /// </summary>
    private static readonly Dictionary<string, PlayerData> playerDataMap = new();

    /// <summary>
    /// Get player data by ID. Creates a new entry if it doesn't exist.
    /// </summary>
    public static PlayerData GetPlayerData(string playerId)
    {
        if (string.IsNullOrEmpty(playerId)) return new PlayerData();
        if (!playerDataMap.TryGetValue(playerId, out var data))
        {
            data = new PlayerData { playerId = playerId };
            playerDataMap[playerId] = data;
        }
        return data;
    }

    /// <summary>
    /// Initialize a player slot with default values. Call when a player joins.
    /// </summary>
    public static PlayerData InitPlayer(string playerId, int startingCoins = 0, int startingPoints = 0)
    {
        var data = new PlayerData(playerId);
        playerDataMap[playerId] = data;
        return data;
    }

    /// <summary>Check if a player ID exists in the data map.</summary>
    public static bool HasPlayer(string playerId)
    {
        return !string.IsNullOrEmpty(playerId) && playerDataMap.ContainsKey(playerId);
    }

    /// <summary>Remove a specific player's data.</summary>
    public static void RemovePlayer(string playerId)
    {
        if (!string.IsNullOrEmpty(playerId))
            playerDataMap.Remove(playerId);
    }

    /// <summary>Reset all player data (e.g. returning to main menu).</summary>
    public static void ResetAllPlayers()
    {
        playerDataMap.Clear();
    }

    /// <summary>Get all active player IDs.</summary>
    public static List<string> GetAllPlayerIds()
    {
        return new List<string>(playerDataMap.Keys);
    }

    /// <summary>Get all player data entries.</summary>
    public static List<PlayerData> GetAllPlayerData()
    {
        return new List<PlayerData>(playerDataMap.Values);
    }

    /// <summary>
    /// Get all player data sorted by kills (descending) for scoreboard display.
    /// Useful for end-of-match results screen.
    /// </summary>
    public static List<PlayerData> GetPlayerDataSortedByKills()
    {
        var allData = GetAllPlayerData();
        allData.Sort((a, b) => b.kills.CompareTo(a.kills));
        return allData;
    }

    /// <summary>
    /// Get all player data sorted by points (descending).
    /// </summary>
    public static List<PlayerData> GetPlayerDataSortedByPoints()
    {
        var allData = GetAllPlayerData();
        allData.Sort((a, b) => b.Points.CompareTo(a.Points));
        return allData;
    }
    #endregion
}

public enum Rarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

public enum GameMode
{
    SinglePlayer,
    LocalMultiplayer,
    OnlineMultiplayer,
    TimeAttack,
    Survival
}

/// <summary>
/// Battle rule mode — determines win conditions and respawn behavior.
/// Stock: finite lives, last one standing wins.
/// Timed: infinite respawns, most KOs when timer ends wins.
/// </summary>
public enum BattleMode
{
    Stock,
    Timed
}

/// <summary>
/// Per-player data stored globally in Register.
/// Any script can read/write a player's coins, points, etc. via Register.GetPlayerData("P1").
/// </summary>
[System.Serializable]
public class PlayerData
{
    public string playerId;
    public int Coins { get; private set; }
    public int Points { get; private set; }
    public bool IsWinner { get; private set; }

    // Battle stats (like Smash Bros Melee)
    public int kills;           // KOs (eliminated other players)
    public int deaths;          // Times this player died/fell
    public List<string> killLog = new(); // Log of player IDs this player has killed (for end-of-match summary) 
    public List<string> deathLog = new(); // Log of player IDs that killed this player (for end-of-match summary)
    public int selfDestructs;   // Deaths without an attacker
    public float damageDealt;   // Total damage dealt to others
    public float damageTaken;   // Total damage received

    public PlayerData(string id = "") { 
        playerId = id;
        Coins = 100;
        Points = 0;
        IsWinner = false;
        kills = 0;
        deaths = 0;
        selfDestructs = 0;
        damageDealt = 0f;
        damageTaken = 0f;
    }
    public void AddCoins(int amount)
    {
        if (amount > 0) Coins += amount;
    }

    public void DeductCoins(int amount)
    {
        if (amount > 0) Coins = UnityEngine.Mathf.Max(0, Coins - amount);
    }

    public void AddPoints(int amount)
    {
        if (amount > 0) Points += amount;
    }

    public void DeductPoints(int amount)
    {
        if (amount > 0) Points = UnityEngine.Mathf.Max(0, Points - amount);
    }

    // Battle stat tracking methods
    public void RecordKill(string victimId)
    {
        killLog.Add(victimId);
        kills++;
    }

    public void RecordDeath(string attackerId)
    {
        deathLog.Add(attackerId);
        deaths++;
    }

    public void RecordSelfDestruct()
    {
        selfDestructs++;
        deaths++; // Self-destructs also count as deaths
    }

    public void RecordDamageDealt(float amount)
    {
        if (amount > 0) damageDealt += amount;
    }

    public void RecordDamageTaken(float amount)
    {
        if (amount > 0) damageTaken += amount;
    }

    /// <summary>Reset only battle stats (preserve coins/points).</summary>
    public void ResetBattleStats()
    {
        kills = 0;
        deaths = 0;
        selfDestructs = 0;
        damageDealt = 0f;
        damageTaken = 0f;
        killLog.Clear();
        deathLog.Clear();
    }

    /// <summary>Reset all data including coins/points.</summary>
    public void Reset()
    {
        Coins = 0;
        Points = 0;
        IsWinner = false;
        ResetBattleStats();
    }
    
    public void SetWinner(bool winnerStatus)
    {
        IsWinner = winnerStatus;
    }

    /// <summary>Get K/D ratio (kills per death). Returns 0 if no deaths.</summary>
    public float GetKDRatio()
    {
        if (deaths == 0) return kills;
        return (float)kills / deaths;
    }

    /// <summary>Get formatted stats summary for UI display.</summary>
    public string GetStatsSummary()
    {
        return $"Kills: {kills} | Deaths: {deaths} | SD: {selfDestructs}\n" +
               $"Damage Dealt: {damageDealt:F1} | Damage Taken: {damageTaken:F1}\n" +
               $"K/D Ratio: {GetKDRatio():F2}";
    }
}

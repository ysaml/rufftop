# Battle Stats System - README

## Overview
The battle stats system tracks detailed player performance data similar to **Super Smash Bros Melee's results screen**. All stats are stored in `PlayerData` within the global `Register` class, accessible from any script.

## Tracked Statistics

Each player has the following battle stats:

| Stat | Type | Description |
|------|------|-------------|
| `kills` | int | Number of KOs (eliminated other players) |
| `deaths` | int | Total times this player died/fell |
| `selfDestructs` | int | Deaths without an attacker (also counted in deaths) |
| `damageDealt` | float | Total damage dealt to other players |
| `damageTaken` | float | Total damage received from others |

## Usage

### Accessing Player Stats

```csharp
// Get any player's stats
var p1Data = Register.GetPlayerData("P1");
Debug.Log($"P1 Kills: {p1Data.kills}");
Debug.Log($"P1 Deaths: {p1Data.deaths}");
Debug.Log($"P1 K/D Ratio: {p1Data.GetKDRatio():F2}");

// Get formatted summary
string summary = p1Data.GetStatsSummary();
// Output: "Kills: 5 | Deaths: 2 | SD: 0
//          Damage Dealt: 1250.5 | Damage Taken: 450.3
//          K/D Ratio: 2.50"
```

### Displaying Scoreboard

```csharp
// Get all players sorted by kills (highest first)
List<PlayerData> scoreboard = Register.GetPlayerDataSortedByKills();

for (int i = 0; i < scoreboard.Count; i++)
{
    var player = scoreboard[i];
    Debug.Log($"#{i+1}: {player.playerId} - {player.kills} kills");
}
```

### Alternative: Sort by Points

```csharp
List<PlayerData> byPoints = Register.GetPlayerDataSortedByPoints();
```

## How It Works

### Automatic Tracking

The system automatically tracks stats during gameplay:

1. **Damage Tracking**
   - `BeyMovement.TakeDamage()` records damage taken
   - `ImpactManager` passes attacker info to credit damage dealt
   
2. **Kill/Death Tracking**
   - `GameModeManager.HandleStockDeath()` / `HandleTimedDeath()` check `LastAttacker`
   - If attacker exists: credits kill to attacker, death to victim
   - If no attacker: records as self-destruct

3. **Reset Between Matches**
   - `GameModeManager.Initialize()` calls `ResetBattleStats()` for all players
   - This preserves coins/points while clearing battle stats

### Key Components

| Component | Responsibility |
|-----------|---------------|
| `Register.PlayerData` | Stores all stats and provides helper methods |
| `BeyMovement` | Tracks `LastAttacker`, records damage taken |
| `ImpactManager` | Credits damage dealt to attacker |
| `GameModeManager` | Records kills/deaths/self-destructs on player death |

## Implementation Details

### PlayerData Methods

```csharp
// Recording stats
playerData.RecordKill();               // Increment kills
playerData.RecordDeath();              // Increment deaths
playerData.RecordSelfDestruct();       // Increment selfDestructs AND deaths
playerData.RecordDamageDealt(amount);  // Add to damageDealt
playerData.RecordDamageTaken(amount);  // Add to damageTaken

// Resetting
playerData.ResetBattleStats();  // Clear kills/deaths/damage (keep coins/points)
playerData.Reset();             // Clear everything including coins/points

// Utility
float kdRatio = playerData.GetKDRatio();      // Kills per death (0 if no deaths)
string summary = playerData.GetStatsSummary(); // Formatted multi-line string
```

### Register Helper Methods

```csharp
// Get sorted leaderboards
List<PlayerData> byKills = Register.GetPlayerDataSortedByKills();
List<PlayerData> byPoints = Register.GetPlayerDataSortedByPoints();

// Get all player IDs
List<string> playerIds = Register.GetAllPlayerIds();
```

## UI Integration

See `BattleStatsUI_Example.cs` for a complete reference implementation.

### Quick Example

```csharp
using UnityEngine;
using TMPro;

public class SimpleStatsDisplay : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI statsText;
    
    void Start()
    {
        // Display stats for player 1
        var p1 = Register.GetPlayerData("P1");
        statsText.text = $@"
            Player 1 Stats
            Kills: {p1.kills}
            Deaths: {p1.deaths}
            K/D: {p1.GetKDRatio():F2}
            Damage: {p1.damageDealt:F0}
        ";
    }
}
```

## Notes

- **Self-destructs** (falling off without being hit) increment both `selfDestructs` AND `deaths`
- Stats persist across rounds until manually reset via `ResetBattleStats()`
- Coins and points are separate and only reset via `Reset()` or manual methods
- All stats are tracked per-player by ID (`"P1"`, `"P2"`, etc.)
- Works with both Stock and Timed battle modes

## See Also

- `Register.cs` - Core data structure
- `GameModeManager.cs` - Kill/death tracking logic
- `BeyMovement.cs` - Damage tracking and last attacker
- `ImpactManager.cs` - Damage dealt attribution

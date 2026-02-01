# Debug Manager - Setup Instructions

## Overview
The DebugManager provides a comprehensive debug panel for testing and debugging your game. It includes hotkeys and buttons for common debug operations.

## Features
- **Toggle Debug Panel**: Press F1 to show/hide the debug menu
- **Quick Start Game**: F2 or button - Instantly start the game
- **Reset Arena**: F3 or button - Reset the game and return to character select
- **Toggle Time Scale**: F4 or button - Switch between normal and fast time scale
- **Real-time Debug Info**: Shows game state, player count, FPS, etc.

## Setup Instructions

### 1. Create Debug Panel UI

1. In your scene, create a new Canvas (if you don't have one)
2. Right-click on Canvas → UI → Panel (name it "DebugPanel")
3. Set the panel color to semi-transparent black (e.g., RGBA: 0, 0, 0, 150)
4. Anchor it to top-right or wherever you prefer

### 2. Add Debug Info Text

1. Right-click on DebugPanel → UI → Text - TextMeshPro (name it "DebugInfoText")
2. Set alignment to Top-Left
3. Set font size to ~14-16
4. Enable Rich Text if needed

### 3. Add Buttons Container

1. Right-click on DebugPanel → UI → Vertical Layout Group (name it "ButtonsContainer")
2. Configure the Vertical Layout Group:
   - Padding: 10 on all sides
   - Spacing: 5
   - Child Alignment: Upper Center
   - Child Force Expand: Width = true, Height = false

### 4. Create Debug Buttons

Add these buttons inside ButtonsContainer (Right-click → UI → Button - TextMeshPro):

- **StartGameButton** - Text: "Start Game (F2)"
- **ResetArenaButton** - Text: "Reset Arena (F3)"
- **SkipCountdownButton** - Text: "Skip Countdown"
- **ForceWinnerButton** - Text: "Force Winner Check"
- **ToggleTimeScaleButton** - Text: "Toggle Time Scale (F4)"
- **SpawnAllPlayersButton** - Text: "Spawn All Players"
- **ClearAllPlayersButton** - Text: "Clear All Players"

### 5. Setup DebugManager GameObject

1. Create an empty GameObject in your scene (name it "DebugManager")
2. Add the DebugManager script component
3. Assign references:
   - **Debug Panel**: Your DebugPanel GameObject
   - **Debug Info Text**: Your DebugInfoText component
   - **All Buttons**: Assign each button to its corresponding field
4. Configure settings:
   - **Enable Debug Mode**: Check this box
   - **Show Debug Info**: Check this box
   - **Toggle Key**: F1 (or your preferred key)
   - **Fast Time Scale**: 5.0 (or your preference)
   - **Slow Time Scale**: 0.5 (or your preference)

## Hotkey Reference

| Key | Action |
|-----|--------|
| F1  | Toggle Debug Panel |
| F2  | Quick Start Game |
| F3  | Reset Arena |
| F4  | Toggle Time Scale (Normal/Fast) |

## Debug Functions

### Quick Start Game
Attempts to start the game immediately by forcing all players to ready state.

### Reset Arena
Calls GameManager.ResetGame() to reset the arena and return to character select.

### Skip Countdown
Skips the countdown timer and immediately starts gameplay.

### Force Winner
Manually triggers the winner check routine.

### Toggle Time Scale
Switches between normal speed (1x) and fast speed (default 5x).

### Spawn All Players
Spawns the maximum number of players (useful for testing multiplayer).

### Clear All Players
Removes all players and resets the arena.

## Customization

You can modify the following in the DebugManager script:
- `toggleKey`: Change the key to toggle the debug panel
- `fastTimeScale`: Adjust the fast time scale multiplier
- `slowTimeScale`: Adjust the slow time scale multiplier
- `INFO_UPDATE_INTERVAL`: How often debug info refreshes (in seconds)

## Production Build

Before building for production:
1. Uncheck "Enable Debug Mode" in the DebugManager
2. Or remove the DebugManager GameObject entirely
3. Or use preprocessor directives to exclude debug code:

```csharp
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Debug code here
#endif
```

## Notes

- The DebugManager persists across scenes (DontDestroyOnLoad)
- The debug panel is hidden by default when the game starts
- All debug functions include console logging for verification
- Some functions may need adjustment based on your specific PlayerSelectUI implementation

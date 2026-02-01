# Debug System - Complete Guide

## Overview
A comprehensive debug system for your game with multiple options for testing and debugging gameplay. This system includes:

1. **DebugManager** - Main debug controller with UI panel
2. **DebugOverlay** - Lightweight on-screen debug info (no UI setup needed)
3. **DebugPanelCreator** - Editor tool to auto-create debug UI

---

## Quick Setup

### Option 1: Automatic Setup (Recommended)
1. Go to **Tools → Create Debug Panel** in the Unity menu
2. This automatically creates the DebugManager GameObject and UI
3. Press **Play** and hit **F1** to toggle the debug panel

### Option 2: Manual Setup
See the detailed instructions in `DebugManager_Setup.md`

### Option 3: Minimal Setup (No UI)
1. Create an empty GameObject and add the **DebugOverlay** component
2. Press **F12** in Play Mode to toggle the overlay
3. Use **F2**, **F3**, **F4** hotkeys for quick actions

---

## Features

### Debug Panel (F1)
Full-featured debug UI with buttons and real-time information display.

**Buttons:**
- **Start Game** - Instantly start the game (bypasses player ready checks)
- **Reset Arena** - Reset the game to character select
- **Skip Countdown** - Skip the countdown and start immediately
- **Force Winner Check** - Manually trigger winner detection
- **Toggle Time Scale** - Switch between normal and fast time
- **Spawn All Players** - Spawn maximum number of players
- **Clear All Players** - Remove all players and reset

**Real-time Info:**
- Current game state
- Pause status
- Winner status
- Time scale
- FPS
- Active player count
- Ready player count
- Spinning beys count

### Debug Overlay (F12)
Lightweight debug info overlay with quick action buttons.
- Draggable window
- Shows essential debug info
- Quick Start and Reset buttons
- No UI prefab setup required

---

## Hotkeys Reference

| Key | Function | Description |
|-----|----------|-------------|
| **F1** | Toggle Debug Panel | Show/hide the main debug panel |
| **F2** | Quick Start Game | Instantly start the game |
| **F3** | Reset Arena | Reset the game to character select |
| **F4** | Toggle Time Scale | Switch between 1x and 5x speed |
| **F12** | Toggle Debug Overlay | Show/hide the simple overlay |

---

## Debug Functions Explained

### Quick Start Game
```csharp
DebugManager.Instance.QuickStartGame();
```
- Forces all players to ready state
- Bypasses countdown timer
- Immediately starts the game
- Useful for rapid iteration testing

### Reset Arena
```csharp
DebugManager.Instance.QuickResetArena();
```
- Calls `GameManager.ResetGame()`
- Stops all coroutines
- Resets game state
- Returns to character select
- Resets all players

### Skip Countdown
```csharp
DebugManager.Instance.SkipCountdown();
```
- Stops countdown coroutines
- Immediately triggers `OnCountdownComplete()`
- Useful for testing gameplay immediately after start

### Force Winner
```csharp
DebugManager.Instance.ForceWinner();
```
- Manually triggers winner check logic
- Useful for testing winner detection and victory screens

### Toggle Time Scale
```csharp
DebugManager.Instance.ToggleTimeScale();
```
- Switches between normal speed (1x) and fast speed (default 5x)
- Helps speed up testing of longer gameplay sequences
- Configurable in inspector (fastTimeScale field)

### Set Time Scale
```csharp
DebugManager.Instance.SetTimeScale(2.5f);
```
- Set specific time scale value
- Useful for slow-motion debugging or fast-forwarding

### Instant Win
```csharp
DebugManager.Instance.InstantWin();
```
- Eliminates all but one player
- Forces winner check
- Useful for testing victory conditions

---

## Customization

### Changing Hotkeys
Edit the keys in the DebugManager inspector:
- `toggleKey` - Key to show/hide debug panel (default: F1)

Or modify in code:
```csharp
[SerializeField] private KeyCode toggleKey = KeyCode.F1;
```

### Adjusting Time Scale Values
In the DebugManager inspector:
- `fastTimeScale` - Speed multiplier for fast mode (default: 5.0)
- `slowTimeScale` - Speed multiplier for slow mode (default: 0.5)

### Customizing Debug Info Display
Modify the `UpdateDebugInfo()` method in DebugManager.cs to show/hide specific information.

---

## Production Build Checklist

Before releasing your game:

1. **Disable Debug Mode**
   - Uncheck "Enable Debug Mode" in DebugManager inspector
   - Or remove DebugManager GameObject from scene

2. **Use Preprocessor Directives** (Recommended)
   ```csharp
   #if UNITY_EDITOR || DEVELOPMENT_BUILD
       // Debug code here
   #endif
   ```

3. **Remove Debug Components**
   - Remove DebugManager from scene
   - Remove DebugOverlay from scene
   - Keep the scripts in your project (they won't be included if not used)

4. **Build Settings**
   - Uncheck "Development Build" in Build Settings
   - This will automatically disable debug features if using preprocessor directives

---

## Troubleshooting

### Debug Panel doesn't show
- Make sure "Enable Debug Mode" is checked in DebugManager
- Verify the debugPanel GameObject is assigned in inspector
- Check that the Canvas is properly set up

### Hotkeys don't work
- Ensure DebugManager is in the scene and enabled
- Check that the Input System isn't blocking keyboard input
- Verify the correct key is set in the inspector

### "GameManager instance not found" error
- Make sure GameManager is in the scene
- Verify GameManager.Instance is properly initialized
- Check that GameManager runs before DebugManager in Script Execution Order

### Functions don't work properly
- Some functions depend on your specific PlayerSelectUI implementation
- You may need to adjust the code in DebugManager to match your setup
- Check console for warnings or errors

---

## Advanced Usage

### Calling Debug Functions from Code
```csharp
// Start game
if (DebugManager.Instance != null)
{
    DebugManager.Instance.QuickStartGame();
}

// Reset with custom time scale
GameManager.Instance.SetTimeScale(3.0f);
DebugManager.Instance.QuickResetArena();

// Chain multiple operations
DebugManager.Instance.QuickResetArena();
yield return new WaitForSeconds(0.5f);
DebugManager.Instance.QuickStartGame();
```

### Adding Custom Debug Functions
Add new functions to DebugManager.cs:

```csharp
public void MyCustomDebugFunction()
{
    Debug.Log("[Debug] My custom function");
    // Your custom debug logic here
}
```

Then create a button for it in the UI and link it in Setup.

### Extending Debug Info
Modify `UpdateDebugInfo()` to add custom information:

```csharp
// Add custom info
info.AppendLine($"Custom Value: {myCustomValue}");
info.AppendLine($"Special State: {mySpecialState}");
```

---

## File Structure

```
Assets/
├── DebugManager.cs              # Main debug controller
├── DebugOverlay.cs              # Simple overlay (no UI needed)
├── DebugManager_Setup.md        # Detailed setup instructions
├── DebugSystem_README.md        # This file
└── Editor/
    └── DebugPanelCreator.cs     # Auto-creates debug UI
```

---

## Tips & Best Practices

1. **Use F2 for rapid testing** - Skip menus and start playing immediately
2. **F4 for speeding through slow sections** - Test later game states quickly
3. **Keep debug mode enabled during development** - Toggle on/off as needed
4. **Use the overlay (F12) for minimal intrusion** - Less screen clutter
5. **Combine hotkeys** - F3 (reset) → F2 (start) for quick iteration
6. **Check console logs** - All debug functions log their actions

---

## Support

If you encounter issues:
1. Check the console for error messages
2. Verify all references are assigned in the inspector
3. Ensure GameManager is properly initialized
4. Check that required managers (PlayerSpawnManager, etc.) exist in the scene

For custom implementations, you may need to adjust the code to match your specific game structure.

# MainMenuSelectUI System

## Overview
The MainMenuSelectUI system provides a player-driven main menu navigation similar to the PlayerSelectUI in character selection. It automatically links to the first player who joins and seamlessly transfers control when players leave.

## Components

### 1. MainMenuSelectUI
Main menu UI component that handles input and menu navigation.

**Features:**
- Player-driven navigation (up/down/select/cancel)
- Automatic visual feedback (color changes, scaling, shake effects)
- Support for multiple menu actions (Start Game, Settings, Credits, Quit, Custom)
- Dynamic enabling/disabling of menu options
- Smooth transitions and effects

**Key Methods:**
- `LinkPlayer(PlayerInput player)` - Links a player to control this menu
- `UnlinkPlayer()` - Removes player control
- `SetMenuOptionEnabled(int index, bool enabled)` - Enable/disable specific menu options

### 2. MainMenuController
Singleton manager that handles player linking logic.

**Features:**
- Automatic first-player linking
- Seamless player switching when current player leaves
- Support for manual player switching
- Player state tracking

**Key Methods:**
- `LinkPlayerToMenu(PlayerInput player)` - Manually assign a player to control the menu
- `SwitchMenuPlayerToNext()` - Switch control to next player
- `SwitchMenuPlayerToPrevious()` - Switch control to previous player
- `GetCurrentMenuPlayer()` - Get the player currently controlling the menu

### 3. MainMenuPlayerController
Bridge component between PlayerInput and MainMenuSelectUI.

**Features:**
- Routes input events from PlayerInput to MainMenuSelectUI
- Automatically added to player prefabs
- Lightweight and efficient

## Setup Instructions

### Step 1: Scene Setup
1. Create a Canvas for your main menu
2. Add a GameObject called "MainMenuSystem"
3. Add the `MainMenuController` component to it

### Step 2: Configure MainMenuSelectUI
1. Create a GameObject called "MainMenuUI" (can be child of Canvas)
2. Add the `MainMenuSelectUI` component
3. Configure in Inspector:
   - **Main Menu UI**: Reference to the root UI GameObject
   - **Title Text**: Optional title TextMeshPro element
   - **Menu Options**: List of menu items with:
     - Option Name
     - Option UI GameObject (contains button/text)
     - Option Text (TextMeshPro)
     - Menu Action (StartGame, Settings, Credits, Quit, Custom)
     - Enabled checkbox
   - **Selection Indicator**: Optional GameObject that moves to show selection
   - **Background Image**: Optional image for flash effect

### Step 3: Configure MainMenuController
1. Select the MainMenuSystem GameObject
2. In the MainMenuController Inspector:
   - **Main Menu Select UI**: Drag your MainMenuSelectUI component
   - **Player Input Manager**: Drag your PlayerInputManager
   - **Auto Link First Player**: Check to automatically link first player (recommended)
   - **Allow Player Switching**: Check to allow manual player switching

### Step 4: Player Prefab Setup
Your player prefab should have:
- `PlayerInput` component (Unity's new Input System)
- `MainMenuPlayerController` component (automatically added if missing)

The MainMenuPlayerController will be added automatically when a player joins.

### Step 5: Input Actions
Ensure your Input Actions asset includes:
- **Move**: Vector2 (for navigation)
- **Select**: Button (for confirming selection)
- **Cancel**: Button (for going back)

## Usage Examples

### Basic Setup
```csharp
// The system works automatically once configured!
// First player joins -> automatically controls menu
// Player leaves -> next player takes control
```

### Manual Player Switching
```csharp
// Switch to next player
MainMenuController.Instance.SwitchMenuPlayerToNext();

// Switch to previous player
MainMenuController.Instance.SwitchMenuPlayerToPrevious();

// Manually assign a specific player
MainMenuController.Instance.LinkPlayerToMenu(specificPlayer);
```

### Dynamic Menu Options
```csharp
// Disable a specific menu option
mainMenuSelectUI.SetMenuOptionEnabled(2, false); // Disable option at index 2

// Enable/disable by action type
mainMenuSelectUI.SetMenuOptionEnabled(MainMenuSelectUI.MenuAction.Settings, false);
```

### Custom Menu Actions
For custom menu actions:
1. Set MenuAction to "Custom" in Inspector
2. Extend the `ExecuteMenuAction` method in MainMenuSelectUI:

```csharp
case MenuAction.Custom:
    if (option.optionName == "My Custom Action")
    {
        // Your custom logic here
    }
    break;
```

## Integration with GameManager

The system integrates seamlessly with your GameManager:

```csharp
// MainMenuSelectUI automatically calls:
GameManager.Instance.CharacterSelect(); // When "Start Game" is selected
```

## Player Flow

1. **Main Menu State**
   - First player joins → Controls main menu
   - Player selects "Start Game"
   - Transitions to Character Select

2. **Character Select State**
   - PlayerSpawnManager takes over
   - Players join for character selection
   - MainMenuController remains inactive

3. **Player Leaving**
   - If menu-controlling player leaves → Next player automatically takes control
   - If no players remain → Menu awaits new player

## Best Practices

1. **Always use GameManager states** - Check `GameManager.Instance.CurrentState` before processing input
2. **Cache references** - The system caches player references for efficiency
3. **Test with multiple players** - Ensure smooth transitions when players join/leave
4. **Visual feedback** - Use the built-in shake/flash effects for better UX
5. **Sound integration** - The system uses SoundManager for audio feedback

## Troubleshooting

### Menu not responding to input
- Ensure PlayerInput component is on player prefab
- Check Input Actions are properly configured
- Verify MainMenuPlayerController is attached
- Confirm GameManager state is MainMenu

### Player not auto-linking
- Check "Auto Link First Player" is enabled in MainMenuController
- Verify MainMenuSelectUI reference is set
- Ensure PlayerInputManager is assigned

### Multiple players controlling menu
- This shouldn't happen - check for duplicate MainMenuController instances
- Verify only one MainMenuSelectUI is active

## Performance Notes

- The system uses cached references to avoid repeated lookups
- Input events are only processed when menu is active
- Visual effects use coroutines for smooth animations
- No GC allocations during normal operation

## API Reference

See inline documentation in the source files for detailed API information.

## Version
1.0.0 - Initial release

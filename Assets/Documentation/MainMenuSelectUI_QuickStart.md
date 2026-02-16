# MainMenuSelectUI System - Quick Start Guide

## System Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                    Main Menu Flow                            │
└─────────────────────────────────────────────────────────────┘

Player Joins
     │
     ▼
┌─────────────────────┐
│ PlayerInputManager  │ ──── Notifies ───▶ ┌──────────────────────┐
└─────────────────────┘                     │ MainMenuController   │
                                            │ (Singleton Manager)  │
                                            └──────────────────────┘
                                                      │
                                    ┌─────────────────┴─────────────────┐
                                    │                                   │
                              First Player?                        Not First?
                                    │                                   │
                                    ▼                                   ▼
                        ┌──────────────────────┐              Wait for current
                        │ Auto-Link to Menu    │              player to leave
                        └──────────────────────┘
                                    │
                                    ▼
                        ┌──────────────────────┐
                        │ Add/Get Controller   │
                        │ Component to Player  │
                        └──────────────────────┘
                                    │
                                    ▼
                        ┌─────────────────────────────┐
                        │ MainMenuPlayerController    │
                        │ (Routes Input to UI)        │
                        └─────────────────────────────┘
                                    │
                                    ▼
                        ┌─────────────────────────────┐
                        │ MainMenuSelectUI            │
                        │ (Handles Navigation & UI)   │
                        └─────────────────────────────┘
                                    │
                                    ▼
                        ┌─────────────────────────────┐
                        │ Menu Actions Executed       │
                        │ - Start Game                │
                        │ - Settings                  │
                        │ - Credits                   │
                        │ - Quit                      │
                        └─────────────────────────────┘
```

## Player Leave Flow

```
Player Controlling Menu Leaves
         │
         ▼
┌──────────────────────┐
│ MainMenuController   │
│ Detects Player Left  │
└──────────────────────┘
         │
         ▼
┌──────────────────────┐
│ Unlink from Menu     │
└──────────────────────┘
         │
         ▼
   Are there other
   players waiting?
         │
    ┌────┴────┐
   Yes       No
    │          │
    ▼          ▼
Link Next   Menu Waits
Player      for New Player
```

## Component Relationships

```
GameObject Hierarchy:
─────────────────────

Scene
├── MainMenuSystem (Singleton)
│   └── MainMenuController ────────┐
│                                   │
├── Canvas                          │
│   └── MainMenuUI                  │
│       └── MainMenuSelectUI ◄──────┘
│           ├── Menu Options
│           ├── Selection Indicator
│           └── Background
│
└── Player Prefab (spawned at runtime)
    ├── PlayerInput
    └── MainMenuPlayerController (added automatically)
```

## State Transitions

```
Main Menu State
      │
      │ Player presses "Start Game"
      ▼
Character Select State
      │
      │ PlayerSpawnManager takes over
      │ MainMenuController becomes inactive
      ▼
In Game State
      │
      │ Game ends
      ▼
Back to Character Select
      │
      │ (Optional) Return to Main Menu
      ▼
Main Menu State
```

## Input Flow

```
Controller Input
      │
      ▼
┌──────────────┐
│ PlayerInput  │
└──────────────┘
      │
      ▼
┌─────────────────────────┐
│ MainMenuPlayerController│ ─── Check if linked ──▶ Yes ──┐
└─────────────────────────┘                                │
                                                            ▼
                                               ┌──────────────────────┐
                                               │ MainMenuSelectUI     │
                                               │ - OnMove()           │
                                               │ - OnSelect()         │
                                               │ - OnCancel()         │
                                               └──────────────────────┘
                                                            │
                                                            ▼
                                               ┌──────────────────────┐
                                               │ Update Visual        │
                                               │ Execute Action       │
                                               │ Play Sound           │
                                               └──────────────────────┘
```

## Quick Setup Checklist

- [ ] Create MainMenuSystem GameObject
- [ ] Add MainMenuController component
- [ ] Create MainMenuUI GameObject
- [ ] Add MainMenuSelectUI component
- [ ] Configure menu options in Inspector
- [ ] Assign references in MainMenuController
- [ ] Ensure PlayerInputManager is in scene
- [ ] Verify Input Actions are configured
- [ ] Test with player join/leave
- [ ] Verify automatic player switching works

## Key Features

✅ **Automatic First Player Linking**
   - First player to join automatically controls menu
   - No manual assignment needed

✅ **Seamless Player Switching**
   - When controlling player leaves, next player takes over
   - Smooth transition with visual feedback

✅ **PlayerSelectUI-like Controls**
   - Same navigation feel as character select
   - Familiar input scheme for players

✅ **Robust & Clean Code**
   - Singleton pattern for easy access
   - Proper component references
   - Null safety checks throughout
   - Optimized for performance

✅ **Extensible**
   - Easy to add custom menu actions
   - Configurable visual effects
   - Support for dynamic menu options

## Common Use Cases

### 1. Solo Player Experience
```
Player 1 joins → Controls menu → Selects "Start Game" → Character Select
```

### 2. Multiplayer Lobby
```
Player 1 joins → Controls menu
Player 2 joins → Waits
Player 3 joins → Waits
Player 1 selects "Start Game" → All proceed to Character Select
```

### 3. Player Leaves Scenario
```
Player 1 (controlling) → Leaves
Player 2 → Automatically takes control
Player 3 → Waits
```

## Integration Points

| System | Integration |
|--------|-------------|
| GameManager | Receives CharacterSelect() call on Start Game |
| PlayerSpawnManager | Handles players in Character Select state |
| SoundManager | Plays UI feedback sounds |
| Input System | Routes player inputs through new Input System |

## Performance Characteristics

- ⚡ O(1) player lookup and linking
- ⚡ Cached component references
- ⚡ No allocations during normal operation
- ⚡ Coroutine-based visual effects (smooth, no frame drops)
- ⚡ Minimal CPU usage when idle

---

**Ready to Use!** Just follow the setup checklist and you're good to go! 🚀

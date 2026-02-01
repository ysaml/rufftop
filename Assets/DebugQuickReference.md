# Debug System - Quick Reference Card

## 🎮 Hotkeys

| Key | Action |
|-----|--------|
| `F1` | Toggle Debug Panel |
| `F2` | **Quick Start Game** |
| `F3` | **Reset Arena** |
| `F4` | Toggle Time Scale (1x ↔ 5x) |
| `F12` | Toggle Debug Overlay |

## 🚀 Quick Start

### Fastest Way to Test:
1. Press **F2** to instantly start the game
2. Press **F3** to reset and try again
3. Press **F4** to speed up/slow down time

### With UI:
1. Press **F1** to open debug panel
2. Click any button to execute function
3. Watch real-time debug info

### Without UI Setup:
1. Add **DebugOverlay** component to any GameObject
2. Press **F12** in Play Mode
3. Use hotkeys (F2, F3, F4)

## 🛠️ Auto-Create UI

In Unity Editor:
```
Tools → Create Debug Panel
```
This automatically sets up everything!

## 📋 Common Workflows

### Rapid Testing Loop:
```
F3 (Reset) → F2 (Start) → Test → Repeat
```

### Speed Testing:
```
F4 (Fast Mode) → F2 (Start) → Test quickly
```

### Debug with Info:
```
F1 (Show Panel) → Watch live stats → F2 (Start)
```

## 💡 Pro Tips

- **F2** is your friend - use it constantly for rapid iteration
- **F4** speeds up slow parts of gameplay
- **F1** shows all game state info in real-time
- Hotkeys work even when debug panel is hidden
- DebugOverlay (F12) is great for minimal screen clutter

## 🎯 What Each Function Does

**Quick Start Game (F2)**
→ Instantly start playing, bypassing all menus

**Reset Arena (F3)**
→ Go back to character select, reset everything

**Toggle Time Scale (F4)**
→ Speed up or slow down time for testing

**Force Winner**
→ Manually trigger winner detection

**Skip Countdown**
→ Skip 3-2-1-GO and start immediately

## 📦 Files Created

- `DebugManager.cs` - Main controller
- `DebugOverlay.cs` - Simple overlay
- `Editor/DebugPanelCreator.cs` - UI creator tool
- `DebugManager_Setup.md` - Detailed setup guide
- `DebugSystem_README.md` - Full documentation

## ⚠️ Before Release

Uncheck "Enable Debug Mode" in DebugManager inspector
or remove DebugManager GameObject from the scene.

---

**Need help?** Check `DebugSystem_README.md` for full documentation.

# 🎮 Centralized Sticker System - Updated Architecture

## Overview

The sticker system has been refactored to use a **centralized StickerSystemManager** that manages all sticker prefabs, with individual **BeyLocalStickerManagers** handling per-Bey sticker lifecycle.

### Key Changes

✅ **StickerSystemManager** (Singleton)
- Global registry of all sticker prefabs
- Instantiates stickers on demand
- No need to manually add components to GameObjects

✅ **BeyLocalStickerManager** (Per-Bey)
- Replaces old StickerManager
- Handles sticker updates for individual Beys
- Auto-created when needed

✅ **StickerApplier** (Helper Utility)
- Clean API for applying stickers
- Static methods for easy access
- No reflection needed in your code

---

## Architecture

```
                    StickerSystemManager (Singleton)
                    - Central prefab registry
                    - Instantiates stickers
                    - DontDestroyOnLoad
                              ↑
                    Prefab Cache Dictionary
                    - "Bubblegum" → prefab
                    - "Reactor" → prefab
                    - "Inferno" → prefab
                    - etc.
                              ↓
                    ApplyStickerByID() called
                              ↓
        ┌─────────────────────┴──────────────────────┐
        ↓                                              ↓
    BeyMovement.Initialize()          PartsManager.SetupBey()
        or custom code                 or anywhere else
                   ↓                                    ↓
    StickerApplier.ApplySticker()     StickerApplier.ApplyStickers()
                   ↓                                    ↓
    StickerSystemManager.ApplyStickerByID()
                   ↓
    Instantiate sticker prefab
                   ↓
    Create/Get BeyLocalStickerManager
                   ↓
    RegisterSticker() → BeyLocalStickerManager
                   ↓
    Every frame: BeyLocalStickerManager updates stickers
```

---

## Setup

### 1. Create StickerSystemManager in Scene

1. Create empty GameObject named "StickerSystemManager"
2. Add component: `StickerSystemManager`
3. In Inspector, add sticker entries:
   - Click "+" to add entries
   - Set Sticker ID (e.g., "Bubblegum")
   - Drag prefab from Assets/Stickers/Examples/
4. (Optional) Enable "Debug Mode" to see logs

**Result:** Prefabs are cached and ready to use

### 2. No Changes Needed in Bey Prefabs

- Remove StickerSetup if it exists
- Remove manual sticker instantiation
- Beys now auto-create BeyLocalStickerManager on demand

---

## Usage Examples

### Apply Single Sticker

```csharp
// In your Bey initialization code:
BeyMovement bey = SpawnBey();
StickerApplier.ApplySticker(bey, "Bubblegum");
```

### Apply Multiple Stickers

```csharp
// Apply multiple at once:
var stickerIDs = new List<string> { "Bubblegum", "Reactor", "Inferno" };
StickerApplier.ApplyStickers(bey, stickerIDs);
```

### Apply Based on Part

```csharp
// Get a part (e.g., from Parts system)
Crown crownPart = GetCrownPart();
StickerApplier.ApplyStickerFromPart(crownPart, bey);
```

### Remove a Sticker

```csharp
StickerApplier.RemoveSticker(bey, "Bubblegum");
```

### Check if Has Sticker

```csharp
if (StickerApplier.HasSticker(bey, "Reactor"))
{
    Debug.Log("This Bey has Reactor!");
}
```

### Get All Stickers

```csharp
var allStickers = StickerApplier.GetAllStickers(bey);
foreach (var sticker in allStickers.Values)
{
    Debug.Log($"Has sticker: {sticker.GetStickerID()}");
}
```

---

## Integration Points

### For Bey Initialization

```csharp
// In BeyMovement.Initialize() or wherever Beys are set up:
public void Initialize(float spin, float weight, float resistance, string beyName)
{
    // ... existing code ...
    
    // Apply stickers based on configuration
    StickerApplier.ApplyStickers(this, new List<string> 
    { 
        "Bubblegum",  // From Constructor config
        "Reactor"     // From Part config
    });
}
```

### For Parts System

```csharp
// In PartsManager or when equipping parts:
public void EquipPart(Crown crown, BeyMovement bey)
{
    // Apply stickers from the part
    StickerApplier.ApplyStickerFromPart(crown, bey);
}
```

### For Player Selection

```csharp
// In PlayerSelectUI or similar:
void OnBeySelected(BeyData beyData)
{
    BeyMovement bey = InstantiateBey(beyData);
    
    // Apply all stickers for this Bey config
    foreach (string stickerID in beyData.stickerIDs)
    {
        StickerApplier.ApplySticker(bey, stickerID);
    }
}
```

---

## How Stickers Work (Updated)

### On Dash Input

```
1. Player presses Dash
2. BeyMovement.Dash() called
3. Calls localStickerManager.ActivateAllActiveStickers()
4. Each ActiveSticker.Activate() fires
5. Ability executes with cooldown
```

### Every Frame (Passive)

```
1. BeyLocalStickerManager.Update() called
2. For each PassiveSticker:
   - Reduce cooldown timer
   - Check CanTriggerPassive()
   - If true and ready, call Trigger()
3. Ability executes with cooldown
```

---

## Files Changed

### New Files
- `StickerSystemManager.cs` - Centralized manager
- `BeyLocalStickerManager.cs` - Per-Bey manager
- `StickerApplier.cs` - Helper utility

### Modified Files
- `BeyMovement.cs` - References local manager, uses reflection for calling

### Deprecated Files
- `StickerManager.cs` - Replaced by BeyLocalStickerManager
- `StickerSetup.cs` - No longer needed

---

## Configuration Example

### StickerSystemManager Inspector Setup

```
StickerSystemManager
├─ Debug Mode: ☐ (check for logs)
├─ Sticker Prefabs: Size 4
│  ├─ [0] Sticker ID: "Bubblegum"
│  │    Prefab: BubblegumSticker (prefab)
│  ├─ [1] Sticker ID: "Reactor"
│  │    Prefab: ReactorSticker (prefab)
│  ├─ [2] Sticker ID: "Inferno"
│  │    Prefab: InfernoSticker (prefab)
│  └─ [3] Sticker ID: "ShieldBoost"
│       Prefab: ShieldBoostSticker (prefab)
```

---

## Benefits of New Architecture

✅ **No Manual Component Addition**
- Stickers automatically instantiated as needed
- No need to call AddComponent()

✅ **Prefab-Based**
- Configure stickers once as prefabs
- Reuse everywhere

✅ **Centralized Configuration**
- All sticker prefabs in one place
- Easy to add/remove stickers

✅ **Clean API**
- StickerApplier provides simple static methods
- No reflection in user code

✅ **Scalable**
- Many Beys with different stickers
- Minimal memory overhead

✅ **Easy to Manage**
- Apply, remove, query stickers easily
- Per-Bey managers handle updates

---

## Migration from Old System

### Before (Old Way)
```csharp
// Manual component addition
var bubblegum = bey.gameObject.AddComponent<BubblegumSticker>();
var reactor = bey.gameObject.AddComponent<ReactorSticker>();
stickerManager.GetType().GetMethod("ApplySticker")
    .Invoke(stickerManager, new object[] { bubblegum });
```

### After (New Way)
```csharp
// Simple one-liner
StickerApplier.ApplySticker(bey, "Bubblegum");
StickerApplier.ApplySticker(bey, "Reactor");
```

---

## Prefab Setup

Each sticker needs to be set up as a prefab:

1. Create empty GameObject
2. Add sticker component (e.g., `BubblegumSticker`)
3. Configure in Inspector (cooldown, effects, etc.)
4. Drag to Assets/Stickers/Prefabs/
5. Delete from scene
6. Reference in StickerSystemManager

**Result:** Reusable sticker prefabs

---

## Quick Reference

| Task | Code |
|------|------|
| Apply sticker | `StickerApplier.ApplySticker(bey, "Bubblegum");` |
| Apply multiple | `StickerApplier.ApplyStickers(bey, ids);` |
| Remove sticker | `StickerApplier.RemoveSticker(bey, "Bubblegum");` |
| Check if has | `StickerApplier.HasSticker(bey, "Reactor");` |
| Get all | `StickerApplier.GetAllStickers(bey);` |
| Access manager | `bey.GetLocalStickerManager;` |

---

## Console Logs

When debug mode is enabled:

```
[StickerSystemManager] Cached sticker prefab: Bubblegum
[StickerSystemManager] Applied sticker 'Bubblegum' to Player1
[BeyLocalStickerManager] Sticker 'Bubblegum' registered on Player1
[BeyLocalStickerManager] Activated 2 active sticker(s)
```

---

## System Flow Diagram

```
┌─────────────────────────────────────┐
│     Game Initialization             │
└────────────────┬────────────────────┘
                 │
                 ▼
    ┌──────────────────────────┐
    │ StickerSystemManager     │
    │ Setup & Cache Prefabs    │
    └────────────┬─────────────┘
                 │
    ┌────────────┴──────────────┐
    │ Prefab Dictionary Ready   │
    │ "Bubblegum" → Prefab      │
    │ "Reactor" → Prefab        │
    │ etc.                      │
    └──────────┬────────────────┘
               │
               ▼
    ┌──────────────────────────┐
    │ Create Bey               │
    │ BeyMovement spawned      │
    └────────────┬─────────────┘
                 │
                 ▼
    ┌──────────────────────────┐
    │ Apply Stickers           │
    │ StickerApplier.Apply...()│
    └────────────┬─────────────┘
                 │
        ┌────────┴────────┐
        ▼                 ▼
    ┌─────────────┐  ┌──────────────────┐
    │ System finds│  │ System creates   │
    │ prefab      │  │ BeyLocalManager  │
    │             │  │                  │
    └──────┬──────┘  └────────┬─────────┘
           │                  │
           └────────┬─────────┘
                    │
                    ▼
    ┌──────────────────────────┐
    │ Instantiate & Register   │
    │ Sticker added to Bey     │
    └────────────┬─────────────┘
                 │
                 ▼
    ┌──────────────────────────┐
    │ Every Frame              │
    │ BeyLocalManager.Update() │
    │ - Update stickers        │
    │ - Check conditions       │
    │ - Trigger abilities      │
    └──────────────────────────┘
```

---

## Next Steps

1. ✅ Create StickerSystemManager in your scene
2. ✅ Add sticker prefabs to the registry
3. ✅ Use StickerApplier in your initialization code
4. ✅ Test with different Bey configurations
5. ✅ Enable debug mode to verify stickers are applied


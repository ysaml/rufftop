# 🔄 Migration Guide: Old System → Centralized System

## What Changed?

The sticker system has been refactored to use a **centralized prefab registry** instead of manually adding components to GameObjects.

---

## Before vs After

### OLD SYSTEM ❌
```csharp
// 1. Add components manually
var bubblegum = bey.gameObject.AddComponent<BubblegumSticker>();
var reactor = bey.gameObject.AddComponent<ReactorSticker>();

// 2. Use reflection to register
stickerManager.GetType().GetMethod("ApplySticker")
    .Invoke(stickerManager, new object[] { bubblegum });
```

### NEW SYSTEM ✅
```csharp
// 1. Just call the helper
StickerApplier.ApplySticker(bey, "Bubblegum");
StickerApplier.ApplySticker(bey, "Reactor");

// That's it!
```

---

## Step-by-Step Migration

### Step 1: Create StickerSystemManager in Scene

1. Create empty GameObject: `StickerSystemManager`
2. Add component: `StickerSystemManager`
3. Drag the following as prefabs into the Sticker Prefabs list:
   - BubblegumSticker
   - ReactorSticker
   - InfernoSticker
   - ShieldBoostSticker
4. Set the Sticker IDs to match:
   - "Bubblegum"
   - "Reactor"
   - "Inferno"
   - "ShieldBoost"

**Screenshot of what it should look like in Inspector:**
```
StickerSystemManager
├─ Debug Mode: checked (optional)
└─ Sticker Prefabs: Size 4
   ├─ [0] Sticker ID: "Bubblegum"
   │      Prefab: BubblegumSticker
   ├─ [1] Sticker ID: "Reactor"
   │      Prefab: ReactorSticker
   ├─ [2] Sticker ID: "Inferno"
   │      Prefab: InfernoSticker
   └─ [3] Sticker ID: "ShieldBoost"
          Prefab: ShieldBoostSticker
```

### Step 2: Remove Old Setup Components

Find and remove these if they exist:
- ❌ `StickerSetup` components on Bey prefabs
- ❌ Manual component additions in code

### Step 3: Update Your Bey Initialization Code

**OLD WAY:**
```csharp
public void SpawnBey(BeyData data)
{
    BeyMovement bey = Instantiate(beyPrefab);
    
    // OLD: Manual addition
    var bubblegum = bey.gameObject.AddComponent<BubblegumSticker>();
    bey.stickerManager.GetType().GetMethod("ApplySticker")
        .Invoke(bey.stickerManager, new object[] { bubblegum });
}
```

**NEW WAY:**
```csharp
public void SpawnBey(BeyData data)
{
    BeyMovement bey = Instantiate(beyPrefab);
    
    // NEW: One-liner
    StickerApplier.ApplySticker(bey, "Bubblegum");
}
```

### Step 4: Update Anywhere Stickers Are Applied

**In PartsManager:**
```csharp
// OLD
var sticker = gameObject.AddComponent<MySticker>();

// NEW
StickerApplier.ApplySticker(bey, "MySticker");
```

**In PlayerSelectUI:**
```csharp
// OLD
foreach (var stickerType in selectedBeyConfig.stickers)
{
    // complex instantiation code
}

// NEW
foreach (var stickerId in selectedBeyConfig.stickerIds)
{
    StickerApplier.ApplySticker(bey, stickerId);
}
```

### Step 5: Update Any Sticker Queries

**OLD:**
```csharp
bool hasReactor = bey.stickerManager.HasSticker("Reactor");
```

**NEW:**
```csharp
bool hasReactor = StickerApplier.HasSticker(bey, "Reactor");
```

---

## Common Patterns

### Pattern 1: Apply Stickers on Bey Creation

```csharp
BeyMovement bey = CreateBey(configuration);
StickerApplier.ApplyStickers(bey, configuration.requiredStickers);
```

### Pattern 2: Apply Stickers Based on Parts

```csharp
Crown crownPart = GetCrownPart();
StickerApplier.ApplyStickerFromPart(crownPart, bey);
```

### Pattern 3: Apply Multiple Stickers at Once

```csharp
var stickers = new List<string> { "Bubblegum", "Reactor", "Inferno" };
StickerApplier.ApplyStickers(bey, stickers);
```

### Pattern 4: Check Before Applying

```csharp
if (!StickerApplier.HasSticker(bey, "Bubblegum"))
{
    StickerApplier.ApplySticker(bey, "Bubblegum");
}
```

---

## Files to Know

### NEW Files
- `StickerSystemManager.cs` - Central registry (Singleton)
- `BeyLocalStickerManager.cs` - Per-Bey manager
- `StickerApplier.cs` - Helper static class (USE THIS!)

### REMOVED (Deprecated)
- `StickerManager.cs` - Old system (no longer needed)
- `StickerSetup.cs` - No longer needed

### UNCHANGED
- Core sticker classes still work the same:
  - `ISticker.cs`
  - `Sticker.cs`
  - `ActiveSticker.cs`
  - `PassiveSticker.cs`
  - Example stickers (Bubblegum, Reactor, etc.)

---

## Properties Changed on BeyMovement

### OLD
```csharp
public StickerManager GetStickerManager => stickerManager;
```

### NEW
```csharp
public MonoBehaviour GetLocalStickerManager => localStickerManager;
```

**Usage:**
```csharp
// If you need direct access to the local manager:
var localManager = bey.GetLocalStickerManager;
```

---

## Troubleshooting

### "StickerSystemManager not found"
**Solution:** Create the StickerSystemManager GameObject in your scene and configure it

### "Sticker prefab not found"
**Solution:** Make sure the Sticker ID matches exactly and the prefab is assigned

### "Stickers not applying"
**Solution:** 
1. Enable debug mode on StickerSystemManager
2. Check console logs
3. Verify sticker IDs match prefab entries

### BeyLocalStickerManager not created
**Solution:** It's auto-created when first sticker is applied, should happen automatically

---

## Checklist

- [ ] Created StickerSystemManager GameObject in scene
- [ ] Assigned all sticker prefabs to registry
- [ ] Set Sticker IDs correctly
- [ ] Removed old StickerSetup components
- [ ] Updated initialization code to use StickerApplier
- [ ] Tested applying stickers
- [ ] Tested removing stickers
- [ ] Verified stickers trigger correctly on Dash
- [ ] Enabled debug mode and checked console logs
- [ ] Removed old StickerManager and StickerSetup scripts (optional cleanup)

---

## Before/After Code Examples

### Example 1: Simple Bey Setup

**BEFORE:**
```csharp
void SpawnBeyOld(BeyMovement beyPrefab)
{
    BeyMovement bey = Instantiate(beyPrefab);
    bey.Initialize(1000f, 50f, 0.1f, "MyBey");
    
    // Add stickers manually
    var sticker1 = bey.gameObject.AddComponent<BubblegumSticker>();
    var sticker2 = bey.gameObject.AddComponent<ReactorSticker>();
    
    bey.stickerManager.GetType().GetMethod("ApplySticker")
        .Invoke(bey.stickerManager, new object[] { sticker1 });
    bey.stickerManager.GetType().GetMethod("ApplySticker")
        .Invoke(bey.stickerManager, new object[] { sticker2 });
}
```

**AFTER:**
```csharp
void SpawnBeyNew(BeyMovement beyPrefab)
{
    BeyMovement bey = Instantiate(beyPrefab);
    bey.Initialize(1000f, 50f, 0.1f, "MyBey");
    
    // Apply stickers
    StickerApplier.ApplySticker(bey, "Bubblegum");
    StickerApplier.ApplySticker(bey, "Reactor");
}
```

### Example 2: Configuration-Based Setup

**BEFORE:**
```csharp
void ConfigureBeyOld(BeyMovement bey, BeyConfig config)
{
    foreach (var stickerClass in config.stickerClasses)
    {
        var instance = (Sticker)bey.gameObject.AddComponent(stickerClass);
        bey.stickerManager.GetType().GetMethod("ApplySticker")
            .Invoke(bey.stickerManager, new object[] { instance });
    }
}
```

**AFTER:**
```csharp
void ConfigureBeyNew(BeyMovement bey, BeyConfig config)
{
    StickerApplier.ApplyStickers(bey, config.stickerIds);
}
```

### Example 3: Query Stickers

**BEFORE:**
```csharp
bool BeyHasReactorOld(BeyMovement bey)
{
    var hasMethod = bey.stickerManager.GetType().GetMethod("HasSticker");
    return (bool)hasMethod.Invoke(bey.stickerManager, new object[] { "Reactor" });
}
```

**AFTER:**
```csharp
bool BeyHasReactorNew(BeyMovement bey)
{
    return StickerApplier.HasSticker(bey, "Reactor");
}
```

---

## Questions?

**Q: Do I need to keep the old StickerManager.cs?**
A: No, you can delete it. BeyLocalStickerManager replaces it.

**Q: Can I apply stickers at any time?**
A: Yes! Use `StickerApplier.ApplySticker()` anytime during gameplay.

**Q: What if a sticker ID is not registered?**
A: A warning will be logged and null returned. Check console.

**Q: Do I need to create prefabs?**
A: Yes, stickers must be set up as prefabs in the registry.

**Q: Can I use both old and new system?**
A: No, they're incompatible. Use one or the other.

---

**Migration complete! 🎉**


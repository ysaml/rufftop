# 🚀 SETUP GUIDE - Centralized Sticker System

## 5-Minute Setup

Follow these steps to get the centralized sticker system working in your game.

---

## Step 1: Create StickerSystemManager (2 minutes)

### In Unity Editor:

1. **Create empty GameObject**
   - Right-click in Hierarchy
   - Create Empty
   - Name it: `StickerSystemManager`

2. **Add Component**
   - Select StickerSystemManager GameObject
   - Inspector → Add Component
   - Search: `StickerSystemManager`
   - Click to add

3. **Configure in Inspector**
   ```
   StickerSystemManager
   ├─ Debug Mode: ☑️ (optional, for logs)
   └─ Sticker Prefabs: Size 4
   ```

4. **Make it Persistent (Optional)**
   - (Optional) Remove from scene before build
   - Or mark as DontDestroyOnLoad in code

---

## Step 2: Create Sticker Prefabs (1 minute)

Your stickers need to be set up as prefabs in a known folder.

### If You Already Have Them:

If your example stickers are already in `Assets/Stickers/Examples/`, you can reference them directly.

### If Not:

1. Create `Assets/Stickers/Prefabs/` folder
2. For each sticker (BubblegumSticker, ReactorSticker, etc.):
   - Create empty GameObject
   - Add the sticker component
   - Configure settings
   - Drag to Prefabs folder
   - Delete from scene

---

## Step 3: Add Stickers to Registry (2 minutes)

### In Inspector on StickerSystemManager:

1. **Click "+" next to "Sticker Prefabs"** to add entries

2. **Add each sticker:**

   **Entry 1:**
   - Sticker ID: `Bubblegum`
   - Prefab: `BubblegumSticker` (from Examples or Prefabs)

   **Entry 2:**
   - Sticker ID: `Reactor`
   - Prefab: `ReactorSticker` (from Examples or Prefabs)

   **Entry 3:**
   - Sticker ID: `Inferno`
   - Prefab: `InfernoSticker` (from Examples or Prefabs)

   **Entry 4:**
   - Sticker ID: `ShieldBoost`
   - Prefab: `ShieldBoostSticker` (from Examples or Prefabs)

3. **Save Scene**

### Result: Registry should look like this
```
StickerSystemManager
├─ Debug Mode: ☑️
└─ Sticker Prefabs
   ├─ Size: 4
   ├─ [0]
   │  ├─ Sticker ID: Bubblegum
   │  └─ Prefab: BubblegumSticker
   ├─ [1]
   │  ├─ Sticker ID: Reactor
   │  └─ Prefab: ReactorSticker
   ├─ [2]
   │  ├─ Sticker ID: Inferno
   │  └─ Prefab: InfernoSticker
   └─ [3]
      ├─ Sticker ID: ShieldBoost
      └─ Prefab: ShieldBoostSticker
```

---

## Step 4: Update Your Code (2 minutes)

### Find where Beys are initialized

Look for where you do:
- `Instantiate(beyPrefab)`
- `bey.Initialize(...)`
- Part creation
- Player selection

### Add sticker application

```csharp
// After Bey is created and initialized
BeyMovement bey = Instantiate(beyPrefab);
bey.Initialize(...);

// NEW: Apply stickers
StickerApplier.ApplySticker(bey, "Bubblegum");
StickerApplier.ApplySticker(bey, "Reactor");
```

### Or apply multiple at once:
```csharp
var stickers = new List<string> { "Bubblegum", "Reactor", "Inferno" };
StickerApplier.ApplyStickers(bey, stickers);
```

---

## Step 5: Test (1 minute)

1. **Play Game**
2. **Spawn/Select a Bey**
3. **Press Dash**
4. **Check Console**
   - Should see: "Applied sticker 'Bubblegum' to BeyName"
   - Should see Bubble effect on Dash

5. **Lower Shield Below 50%**
   - Should see explosion effect (Reactor)
   - Should see "Reactor triggered" in console (if debug mode enabled)

---

## Verification Checklist

- ✅ StickerSystemManager GameObject created in scene
- ✅ StickerSystemManager component added
- ✅ All 4 sticker prefabs assigned to registry
- ✅ Sticker IDs match prefab names
- ✅ Code uses `StickerApplier.ApplySticker()`
- ✅ Bey spawns and stickers apply
- ✅ Dash triggers active sticker
- ✅ Shield < 50% triggers passive sticker
- ✅ No errors in console

---

## Common Issues & Fixes

### ❌ "StickerSystemManager not found in scene"

**Fix:** Create the GameObject and component (see Step 1)

### ❌ "Sticker prefab not found: Bubblegum"

**Fix:** 
- Check spelling of Sticker ID (case-sensitive!)
- Make sure prefab is assigned in registry

### ❌ Stickers not applying

**Fix:**
1. Enable Debug Mode on StickerSystemManager
2. Play game
3. Check console for errors
4. Verify StickerApplier.ApplySticker() is called

### ❌ No effects when pressing Dash

**Fix:**
- Make sure sticker was applied (check console)
- Enable debug mode on sticker component
- Check that Bey state is "Spinning"

### ❌ BeyLocalStickerManager not created

**Fix:** It's auto-created when first sticker is applied - should be automatic

---

## Optional: Advanced Setup

### Load Sticker Prefabs from Resources

```csharp
// In your startup code, before spawning Beys:
var prefab = Resources.Load<GameObject>("Stickers/BubblegumSticker");
StickerSystemManager.Instance.RegisterStickerPrefab("Bubblegum", prefab);
```

### Load All Stickers from a Folder

```csharp
// Automatically load all sticker prefabs
var prefabs = Resources.LoadAll<GameObject>("Stickers/Prefabs");
foreach (var prefab in prefabs)
{
    var sticker = prefab.GetComponent<Sticker>();
    if (sticker != null)
    {
        StickerSystemManager.Instance.RegisterStickerPrefab(
            sticker.GetStickerID(), 
            prefab
        );
    }
}
```

---

## Quick Reference

### Apply Sticker
```csharp
StickerApplier.ApplySticker(bey, "Bubblegum");
```

### Apply Multiple
```csharp
StickerApplier.ApplyStickers(bey, 
    new List<string> { "Bubblegum", "Reactor" });
```

### Remove Sticker
```csharp
StickerApplier.RemoveSticker(bey, "Bubblegum");
```

### Check if Has
```csharp
if (StickerApplier.HasSticker(bey, "Reactor"))
{
    // Has it
}
```

### Get Sticker
```csharp
Sticker sticker = StickerApplier.GetSticker(bey, "Bubblegum");
if (sticker != null)
{
    // Use it
}
```

### Get All Stickers
```csharp
var all = StickerApplier.GetAllStickers(bey);
foreach (var entry in all)
{
    Debug.Log($"Has: {entry.Key}");
}
```

---

## Next Steps

After setup is complete:

1. ✅ **Read** `CENTRALIZED_SYSTEM_GUIDE.md` (detailed info)
2. ✅ **Read** `MIGRATION_GUIDE.md` (if coming from old system)
3. ✅ **Create** custom stickers (see examples)
4. ✅ **Balance** cooldowns for gameplay
5. ✅ **Add** VFX and sounds

---

## Troubleshooting

### Still Having Issues?

1. **Enable Debug Mode**
   - StickerSystemManager → Debug Mode: ☑️
   - BeyLocalStickerManager → Debug Mode: ☑️
   
2. **Check Console**
   - Look for logs starting with `[StickerSystemManager]`
   - Look for logs starting with `[BeyLocalStickerManager]`

3. **Verify Setup**
   - Check all prefabs are assigned
   - Check sticker IDs are exact match
   - Check StickerApplier.ApplySticker() is called

4. **Test Manually**
   - Spawn a Bey in scene
   - Apply sticker via code in Start()
   - Check if it works in play mode

---

## Getting Help

**For more info:**
- `CENTRALIZED_SYSTEM_GUIDE.md` - Architecture and usage
- `MIGRATION_GUIDE.md` - Migrating from old system
- `REFACTORING_COMPLETE.md` - Overview of changes
- Example sticker code in `Assets/Stickers/Examples/`

---

## You're All Set! 🎉

Your centralized sticker system is now ready to use!

**Next:** Open `CENTRALIZED_SYSTEM_GUIDE.md` for detailed usage.


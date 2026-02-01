# Sticker System Documentation

## Overview

The Sticker System is a modular, robust framework for implementing **Active** and **Passive** abilities on Beyblades. Each sticker represents a unique ability that can be attached to a Bey's parts.

### Key Features
- ✅ **Modular Design**: Easily create new stickers by inheriting from `ActiveSticker` or `PassiveSticker`
- ✅ **Automatic Integration**: StickerManager automatically handles updates and lifecycle
- ✅ **Event-Driven**: Active stickers trigger on specific inputs (Dash/Shield)
- ✅ **Condition-Based**: Passive stickers trigger when their conditions are met
- ✅ **Cooldown System**: Built-in cooldown management for both active and passive stickers
- ✅ **Debug Mode**: Enable per-sticker debugging for development

---

## Architecture

### Core Classes

#### 1. **ISticker** (Interface)
```csharp
public interface ISticker
{
    string GetStickerID();
    void OnApplied(BeyMovement beyMovement);
    void OnRemoved();
    bool IsActive();
    void UpdatePassive();
    bool CanTriggerPassive();
}
```
Defines the contract for all sticker abilities.

#### 2. **Sticker** (Base Class)
```csharp
public abstract class Sticker : MonoBehaviour, ISticker
```
- Implements common functionality
- Handles lifecycle (OnApplied, OnRemoved)
- Provides debug logging
- Caches reference to owner BeyMovement

#### 3. **ActiveSticker** (Base Class)
```csharp
public abstract class ActiveSticker : Sticker
```
- Triggers on player input (Dash/Shield)
- Manages ability cooldown
- Override `Activate()` to implement ability logic

#### 4. **PassiveSticker** (Base Class)
```csharp
public abstract class PassiveSticker : Sticker
```
- Triggers automatically based on conditions
- Manages trigger cooldown
- Override `CanTriggerPassive()` for condition logic
- Override `Trigger()` for ability logic

#### 5. **StickerManager** (Manager)
```csharp
public class StickerManager : MonoBehaviour
```
- Manages all stickers applied to a Bey
- Handles updating active and passive stickers each frame
- Provides API for applying/removing stickers
- Automatically calls `ActivateAllActiveStickers()` on Dash

---

## Usage Guide

### Creating a New Active Sticker

Example: **Bubblegum Sticker**

```csharp
public class BubblegumSticker : ActiveSticker
{
    [SerializeField] private float bubbleRadius = 2f;
    [SerializeField] private float slowdownAmount = 0.5f;
    
    protected override void Awake()
    {
        base.Awake();
        stickerID = "Bubblegum";
        activeCooldown = 4f;  // 4 second cooldown
    }

    public override void Activate()
    {
        // Trigger ability when Dash is pressed
        CreateBubble(ownerBey.transform.position);
    }

    private void CreateBubble(Vector3 position)
    {
        // Implementation here
    }
}
```

### Creating a New Passive Sticker

Example: **Reactor Sticker**

```csharp
public class ReactorSticker : PassiveSticker
{
    [SerializeField] private float shieldThreshold = 0.5f;
    
    protected override void Awake()
    {
        base.Awake();
        stickerID = "Reactor";
        triggerCooldown = 2f;  // 2 second cooldown between triggers
    }

    public override bool CanTriggerPassive()
    {
        // Return true when condition is met
        float shieldPercent = ownerBey.getShieldBar / 100f;
        return shieldPercent < shieldThreshold;
    }

    public override void Trigger()
    {
        // Execute ability when condition is met
        CreateExplosion();
    }
    
    private void CreateExplosion()
    {
        // Implementation here
    }
}
```

### Applying Stickers to a Bey

#### Method 1: Using StickerSetup Script (Recommended for Setup)

```csharp
// Attach StickerSetup to your Bey GameObject
// Set "Auto Apply Stickers On Start" to true in Inspector
```

#### Method 2: Runtime Application

```csharp
// Get the StickerManager from a Bey
var stickerManager = beyMovement.GetStickerManager;

// Create and apply a sticker
var bubblegum = gameObject.AddComponent<BubblegumSticker>();

// Use reflection to call ApplySticker (since it's stored as MonoBehaviour)
var applyMethod = stickerManager.GetType().GetMethod("ApplySticker");
applyMethod.Invoke(stickerManager, new object[] { bubblegum });
```

#### Method 3: Direct Sticker Code

```csharp
BubblegumSticker bubblegum = bey.gameObject.AddComponent<BubblegumSticker>();
bubblegum.OnApplied(beyMovement);
```

---

## Sticker System Flow

### Active Stickers (on Dash)

```
Player presses Dash input
    ↓
BeyMovement.Dash() called
    ↓
StickerManager.ActivateAllActiveStickers() invoked
    ↓
For each ActiveSticker:
    - Check CanActivate() (cooldown check)
    - Call TriggerAbility()
        - Calls Activate()
        - Sets cooldown timer
    ↓
Sticker's custom ability executes
```

### Passive Stickers (every frame)

```
Every Update():
    ↓
StickerManager.Update()
    ↓
For each PassiveSticker:
    - Call OnUpdate() (reduces cooldown timer)
    - Call UpdatePassive() (custom logic)
    - Call CheckAndTrigger()
        - Check CanTriggerPassive() (condition)
        - If true and cooldown ready:
            - Call Trigger()
            - Set cooldown timer
    ↓
Sticker's custom ability executes
```

---

## API Reference

### ActiveSticker Methods

```csharp
public override void Activate()                    // Implement this
public virtual bool CanActivate()                  // Override if needed
public void TriggerAbility()                       // Call to trigger
public float GetCooldownRemaining()                // Get remaining cooldown
public float GetCooldownPercent()                  // Get cooldown as 0-1
```

### PassiveSticker Methods

```csharp
public override bool CanTriggerPassive()           // Implement this
public override void Trigger()                     // Implement this
public void CheckAndTrigger()                      // Automatically called
public float GetCooldownRemaining()                // Get remaining cooldown
public float GetCooldownPercent()                  // Get cooldown as 0-1
```

### StickerManager Methods

```csharp
public void ApplySticker(Sticker sticker)         // Apply a sticker
public bool RemoveSticker(string stickerID)       // Remove by ID
public void ActivateAllActiveStickers()           // Activate all active stickers
public Sticker GetSticker(string stickerID)       // Get sticker by ID
public bool HasSticker(string stickerID)          // Check if sticker exists
public IReadOnlyDictionary<string, Sticker> GetAllStickers()
public IReadOnlyList<ActiveSticker> GetActiveStickers()
public IReadOnlyList<PassiveSticker> GetPassiveStickers()
```

---

## Examples

### Example 1: Bubblegum Sticker (Active)

**Effect**: Creates a bubble at the Bey's position when Dash is pressed. Any Bey that collides with it is slowed down.

```csharp
public class BubblegumSticker : ActiveSticker
{
    [SerializeField] private float bubbleLifetime = 3f;
    [SerializeField] private float bubbleRadius = 2f;
    [SerializeField] private float slowdownAmount = 0.5f;
    
    protected override void Awake()
    {
        base.Awake();
        stickerID = "Bubblegum";
        activeCooldown = 4f;
    }

    public override void Activate()
    {
        CreateBubble(ownerBey.transform.position);
    }

    private void CreateBubble(Vector3 position)
    {
        // Create bubble with trigger sphere
        // Apply slowdown to colliding Beys
    }
}
```

### Example 2: Reactor Sticker (Passive)

**Effect**: When shield drops below 50%, creates a mini explosion that repels nearby Beys.

```csharp
public class ReactorSticker : PassiveSticker
{
    [SerializeField] private float shieldThreshold = 0.5f;
    [SerializeField] private float explosionRadius = 3f;
    [SerializeField] private float explosionForce = 10f;
    
    protected override void Awake()
    {
        base.Awake();
        stickerID = "Reactor";
        triggerCooldown = 2f;
    }

    public override bool CanTriggerPassive()
    {
        float shieldPercent = ownerBey.getShieldBar / 100f;
        return shieldPercent < shieldThreshold;
    }

    public override void Trigger()
    {
        CreateExplosion();
    }

    private void CreateExplosion()
    {
        // Repel nearby Beys away
    }
}
```

### Example 3: Custom Sticker Template

```csharp
public class MyCustomSticker : ActiveSticker  // or PassiveSticker
{
    [SerializeField] private float myParameter = 1f;
    
    protected override void Awake()
    {
        base.Awake();
        stickerID = "MyCustomSticker";
        activeCooldown = 5f;  // Set appropriate cooldown
    }

    public override void Activate()  // For ActiveSticker
    {
        Log("Ability activated!");
        
        // Implement your ability logic here
        // Access owner Bey via: ownerBey
        // Example: ownerBey.transform.position
        //          ownerBey.getCurrentSpin
        //          ownerBey.GetRigidbody
    }

    // For PassiveSticker, override instead:
    // public override bool CanTriggerPassive()
    // {
    //     return /* your condition */;
    // }
    // public override void Trigger()
    // {
    //     // Your ability logic
    // }
}
```

---

## Integration with Parts System

### Attaching Stickers to Parts

You can now attach stickers to Part objects for organization:

```csharp
// In Part.cs
public List<MonoBehaviour> GetStickers() => stickers;
public void AddSticker(MonoBehaviour sticker)
public void RemoveSticker(MonoBehaviour sticker)
```

When a Bey is spawned with specific parts, you can apply those part stickers:

```csharp
// Example: When Bey is initialized
foreach (Part part in beyParts)
{
    foreach (var stickerComponent in part.GetStickers())
    {
        // Apply sticker to the Bey
    }
}
```

---

## Debugging

### Enable Debug Mode

Each sticker has a `debugMode` flag in the Inspector:

1. Select the sticker component
2. Enable "Debug Mode" in Inspector
3. Check Console for detailed logs

### StickerManager Debug Logs

The StickerManager also has a debug mode that logs all sticker operations.

Example output:
```
[StickerManager] Sticker 'Bubblegum' applied to Player1
[Bubblegum] Ability triggered, cooldown: 4s
[Reactor] Passive triggered, cooldown: 2s
```

---

## Performance Considerations

- **Active Stickers**: Zero overhead when not triggered (just cooldown tracking)
- **Passive Stickers**: Minimal overhead (condition check + cooldown tracking per frame)
- **StickerManager**: O(n) complexity where n = number of stickers (typically < 5)
- **VFX**: Control particle emission to avoid performance issues

---

## Best Practices

1. **Use Descriptive IDs**: Make sticker IDs unique and descriptive
   ```csharp
   stickerID = "Bubblegum";  // Good
   stickerID = "s1";         // Avoid
   ```

2. **Set Appropriate Cooldowns**: Balance gameplay
   ```csharp
   activeCooldown = 4f;      // Active abilities: 3-5s
   triggerCooldown = 2f;     // Passive abilities: 1-3s
   ```

3. **Optimize Conditions**: Keep CanTriggerPassive() cheap
   ```csharp
   // Good: Direct value check
   return ownerBey.getShieldBar < 50f;
   
   // Avoid: Complex calculations every frame
   return CalculateComplexCondition();
   ```

4. **Use Pooling for VFX**: If creating many objects
   ```csharp
   // Consider object pooling for bubbles, explosions, etc.
   ```

5. **Add Sound Feedback**: Make abilities feel responsive
   ```csharp
   SoundManager.PlaySound(SoundType.BeyDash, null, 0.5f);
   ```

---

## Troubleshooting

### Sticker Not Triggering

**Passive Sticker:**
- Check if `CanTriggerPassive()` returns true
- Verify cooldown has elapsed
- Ensure `debugMode` is enabled to see logs

**Active Sticker:**
- Confirm `CanActivate()` returns true
- Check cooldown hasn't just been triggered
- Verify Dash input is being detected

### Type Not Found Errors

This system uses reflection to avoid circular dependencies. If you get type errors:
1. Ensure all sticker scripts are in the Assets folder
2. Recompile the project
3. Restart Unity if necessary

### Sticker Not Applied

- Verify `StickerManager` exists on the Bey GameObject
- Check if `ApplySticker()` is being called
- Enable debug mode on StickerManager to verify

---

## Future Enhancements

Potential additions to the system:
- [ ] Sticker hierarchies (combine multiple stickers)
- [ ] Sticker upgrade system (leveling)
- [ ] UI integration for cooldown display
- [ ] Sticker skill trees
- [ ] Sticker collision interactions
- [ ] Sticker durations (temporary abilities)


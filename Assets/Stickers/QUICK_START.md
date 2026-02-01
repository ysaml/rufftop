# Sticker System - Quick Start Guide

## 5-Minute Setup

### Step 1: Add StickerManager to Your Bey

1. Select your Bey GameObject in the scene
2. In the Inspector, click **Add Component**
3. Search for and add **StickerManager**
4. Enable **Debug Mode** if desired

This is already automatic if you use `BeyMovement` (which has `[RequireComponent(typeof(StickerManager))]`).

### Step 2: Apply a Pre-Made Sticker

**Option A: Using StickerSetup Script (Recommended)**

1. Add **StickerSetup** component to your Bey
2. Check **Auto Apply Stickers On Start**
3. Play the game - Bubblegum and Reactor stickers will automatically apply

**Option B: Manual at Runtime**

```csharp
// In your initialization code
BubblegumSticker bubblegum = bey.gameObject.AddComponent<BubblegumSticker>();
var stickerManager = bey.GetStickerManager;
var applyMethod = stickerManager.GetType().GetMethod("ApplySticker");
applyMethod.Invoke(stickerManager, new object[] { bubblegum });
```

### Step 3: Test It

1. Play the game
2. Press **Dash** input
3. Watch for Bubblegum bubble effect
4. Watch the Debug Console for logs

---

## Creating Your First Custom Sticker

### Active Sticker Example: Lightning Strike

```csharp
using UnityEngine;

public class LightningStrike : ActiveSticker
{
    [SerializeField] private float strikeRadius = 3f;
    [SerializeField] private float strikeDamage = 15f;

    protected override void Awake()
    {
        base.Awake();
        stickerID = "LightningStrike";
        activeCooldown = 3.5f;
    }

    public override void Activate()
    {
        Log("Lightning strikes!");
        
        // Find all nearby Beys
        Collider[] nearby = Physics.OverlapSphere(ownerBey.transform.position, strikeRadius);
        
        foreach (Collider col in nearby)
        {
            BeyMovement target = col.GetComponent<BeyMovement>();
            if (target != null && target != ownerBey)
            {
                target.TakeDamage(strikeDamage);
            }
        }
    }
}
```

**That's it!** Now add it to your Bey:

```csharp
var lightning = bey.gameObject.AddComponent<LightningStrike>();
bey.GetStickerManager.GetType().GetMethod("ApplySticker")
    .Invoke(bey.GetStickerManager, new object[] { lightning });
```

### Passive Sticker Example: Spin Multiplier

```csharp
using UnityEngine;

public class SpinMultiplier : PassiveSticker
{
    [SerializeField] private float spinThreshold = 500f;  // Trigger when spin > 500
    [SerializeField] private float bonusSpinAmount = 50f;

    protected override void Awake()
    {
        base.Awake();
        stickerID = "SpinMultiplier";
        triggerCooldown = 1.5f;
    }

    public override bool CanTriggerPassive()
    {
        // Trigger when spin is high
        return ownerBey.getCurrentSpin > spinThreshold;
    }

    public override void Trigger()
    {
        Log("Spin multiplier activated!");
        ownerBey.AddSpin(bonusSpinAmount);
    }
}
```

---

## Common Scenarios

### Scenario 1: Apply Sticker Based on Part Type

```csharp
// In your Bey initialization
if (crownPart is FireCrown)
{
    InfernoSticker inferno = bey.gameObject.AddComponent<InfernoSticker>();
    ApplySticker(inferno);
}
```

### Scenario 2: Remove Sticker After Battle

```csharp
// When battle ends
var stickerManager = bey.GetStickerManager;
var removeMethod = stickerManager.GetType().GetMethod("RemoveSticker");
removeMethod.Invoke(stickerManager, new object[] { "Bubblegum" });
```

### Scenario 3: Check if Bey Has Sticker

```csharp
var stickerManager = bey.GetStickerManager;
var hasMethod = stickerManager.GetType().GetMethod("HasSticker");
bool hasReactor = (bool)hasMethod.Invoke(stickerManager, new object[] { "Reactor" });

if (hasReactor)
{
    Debug.Log("This Bey has Reactor!");
}
```

### Scenario 4: Create Complex Condition

```csharp
public class CombatSticker : PassiveSticker
{
    protected override void Awake()
    {
        base.Awake();
        stickerID = "CombatSticker";
        triggerCooldown = 0.5f;
    }

    public override bool CanTriggerPassive()
    {
        if (ownerBey == null) return false;
        
        // Multiple conditions
        bool shieldLow = ownerBey.getShieldBar < 30f;
        bool spinHigh = ownerBey.getCurrentSpin > 800f;
        bool inCombat = ownerBey.CurrentState == BeyState.Spinning;
        
        return shieldLow && spinHigh && inCombat;
    }

    public override void Trigger()
    {
        // Activate when all conditions met
        Log("Combat mode activated!");
    }
}
```

---

## File Structure

Your Sticker system should be organized like this:

```
Assets/
├── Stickers/
│   ├── ISticker.cs                  (Interface)
│   ├── Sticker.cs                   (Base class)
│   ├── ActiveSticker.cs             (Base for active)
│   ├── PassiveSticker.cs            (Base for passive)
│   ├── StickerManager.cs            (Manager component)
│   ├── StickerSetup.cs              (Helper for setup)
│   ├── STICKER_SYSTEM_README.md     (Full documentation)
│   └── Examples/
│       ├── BubblegumSticker.cs      (Slow enemies)
│       ├── ReactorSticker.cs        (Repel at low shield)
│       ├── InfernoSticker.cs        (Fire trail damage)
│       └── ShieldBoostSticker.cs    (Shield regen boost)
```

---

## Debugging Tips

### Enable Logs

1. Select sticker component in Inspector
2. Enable **Debug Mode** checkbox
3. Check Console tab while game runs

Example output:
```
[Bubblegum] Ability triggered, cooldown: 4s
[Reactor] Passive triggered, cooldown: 2s
[StickerManager] Sticker 'Bubblegum' applied to Player1
```

### Common Issues

| Issue | Solution |
|-------|----------|
| Sticker not applying | Check if StickerManager exists on Bey |
| Sticker not triggering | Enable debug mode to see why `CanTriggerPassive()` returns false |
| No visual effect | Verify ParticleSystem component is assigned in Inspector |
| Script errors | Make sure all sticker scripts are in Assets folder, then recompile |

---

## Next Steps

1. ✅ **Understand the architecture** - Read STICKER_SYSTEM_README.md
2. ✅ **Create your own sticker** - Follow examples above
3. ✅ **Apply to parts** - Use StickerSetup or runtime code
4. ✅ **Polish with VFX/Sound** - Add ParticleSystem and SoundManager calls
5. ✅ **Balance cooldowns** - Test and tweak for gameplay feel

---

## API Cheat Sheet

### Apply Sticker
```csharp
var sticker = bey.gameObject.AddComponent<MySticker>();
bey.GetStickerManager.GetType().GetMethod("ApplySticker")
    .Invoke(bey.GetStickerManager, new object[] { sticker });
```

### Remove Sticker
```csharp
bey.GetStickerManager.GetType().GetMethod("RemoveSticker")
    .Invoke(bey.GetStickerManager, new object[] { "StickerID" });
```

### Check Sticker Exists
```csharp
bool exists = (bool)bey.GetStickerManager.GetType()
    .GetMethod("HasSticker")
    .Invoke(bey.GetStickerManager, new object[] { "StickerID" });
```

### Access Owner Bey
```csharp
BeyMovement owner = sticker.GetOwnerBey;
```

### Get Cooldown Info (Active)
```csharp
float remaining = activeSticker.GetCooldownRemaining();   // Seconds left
float percent = activeSticker.GetCooldownPercent();       // 0-1 for UI
```

---

## Support

For more details, see **STICKER_SYSTEM_README.md**

For examples, see the `Examples/` folder with:
- **BubblegumSticker** - Active ability
- **ReactorSticker** - Passive ability  
- **InfernoSticker** - Active with trail
- **ShieldBoostSticker** - Always-on passive


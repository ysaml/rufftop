# Sticker System Visual Guide

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────────────────────┐
│                          STICKER SYSTEM OVERVIEW                        │
└─────────────────────────────────────────────────────────────────────────┘

                              ┌──────────────┐
                              │  ISticker    │
                              │ (Interface)  │
                              └──────┬───────┘
                                     │
                         ┌───────────┴───────────┐
                         │                       │
                      ┌──┴──┐                ┌──┴──────┐
                      │Must │                │Must     │
                      │Impl │                │Impl     │
                      └─────┘                └─────────┘
                         ▼                       ▼
                    ┌──────────────────┐   ┌─────────────┐
                    │ ActiveSticker    │   │PassiveSticker│
                    │ (Triggered by    │   │(Triggered by│
                    │  Input/Events)   │   │ Conditions) │
                    └────────┬─────────┘   └──────┬──────┘
                             │                    │
              ┌──────────────┼──────────────┐     │
              │              │              │     │
              ▼              ▼              ▼     ▼
        ┌──────────┐  ┌──────────┐  ┌──────────┬─────────┐
        │Bubblegum │  │ Inferno  │  │ Reactor  │ Shield  │
        │ (Slow)   │  │(Fire Dmg)│  │(Repel)   │ Boost   │
        └──────────┘  └──────────┘  └──────────┴─────────┘
              │              │              │          │
              └──────────────┴──────────────┴──────────┘
                             ▼
                    ┌─────────────────┐
                    │ StickerManager  │
                    │   (On Bey)      │
                    └────────┬────────┘
                             │
                    ┌────────┴────────┐
                    │ Updates Stickers│
                    │ Every Frame     │
                    └─────────────────┘
```

## Data Flow - Active Sticker (Triggered by Dash)

```
User Input (Dash Key)
    │
    ▼
BeyMovement.Dash()
    │
    ├─ Play sound
    ├─ Play dash effect
    │
    └─► Get StickerManager
        │
        ▼
        ActivateAllActiveStickers()
        │
        ▼
        For each ActiveSticker:
        │
        ├─ Check CanActivate()
        │  │
        │  ├─ cooldownTimer <= 0? ✓
        │  └─ isApplied? ✓
        │
        └─►If TRUE:
           │
           └─ TriggerAbility()
              │
              ├─ Call Activate() ◄─── YOUR CODE HERE
              │  (Create bubble, spawn particles, etc.)
              │
              └─ Set cooldownTimer = activeCooldown

Result: Ability executes, cooldown starts
```

## Data Flow - Passive Sticker (Condition-Based)

```
Every Frame Update()
    │
    ▼
StickerManager.Update()
    │
    ▼
For each PassiveSticker:
│
├─ OnUpdate()
│  └─ Reduce cooldownTimer
│
├─ UpdatePassive()
│  └─ YOUR continuous effect code (if any)
│
└─ CheckAndTrigger()
   │
   ├─ Is cooldownTimer <= 0? ✓
   ├─ Is isApplied? ✓
   │
   └─ Call CanTriggerPassive() ◄─── YOUR CONDITION HERE
      │
      └─ If TRUE:
         │
         ├─ Call Trigger() ◄─── YOUR CODE HERE
         │  (Create explosion, apply damage, etc.)
         │
         └─ Set cooldownTimer = triggerCooldown

Result: Ability executes when condition met, cooldown starts
```

## Class Hierarchy

```
MonoBehaviour
    │
    ├─► Sticker (implements ISticker)
    │   ├─► ActiveSticker
    │   │   ├─► BubblegumSticker
    │   │   ├─► InfernoSticker
    │   │   └─► (Your custom stickers)
    │   │
    │   └─► PassiveSticker
    │       ├─► ReactorSticker
    │       ├─► ShieldBoostSticker
    │       └─► (Your custom stickers)
    │
    ├─► StickerManager
    │   └─ Attached to BeyMovement GameObject
    │
    └─► StickerSetup (optional helper)
```

## State Diagram - ActiveSticker Cooldown

```
         ┌─────────────────────────┐
         │  CanActivate() = true   │
         │  cooldownTimer <= 0     │
         └────────────┬────────────┘
                      │
                      │ TriggerAbility()
                      │ (Player presses Dash)
                      ▼
         ┌─────────────────────────┐
         │ Activate() called       │
         │ (Ability executes)      │
         └────────────┬────────────┘
                      │
                      │ Set cooldownTimer = activeCooldown
                      │ (Usually 3-5 seconds)
                      ▼
         ┌─────────────────────────┐
         │  CanActivate() = false  │
         │  cooldownTimer > 0      │
         │  "Recharging..."        │
         └────────────┬────────────┘
                      │
                      │ Each Update():
                      │ cooldownTimer -= Time.deltaTime
                      │
                      ▼ (After N seconds)
         ┌─────────────────────────┐
         │  CanActivate() = true   │
         │  cooldownTimer <= 0     │
         │  "Ready!"               │
         └─────────────────────────┘
```

## State Diagram - PassiveSticker Trigger

```
Every Frame Update()
    │
    ├─ OnUpdate()
    │  └─ cooldownTimer -= Time.deltaTime
    │
    └─ CheckAndTrigger()
       │
       ├─ cooldownTimer > 0?
       │  ├─ YES ─► Exit (still cooling down)
       │  └─ NO ──► Continue
       │
       └─ CanTriggerPassive()
          │
          ├─ Check your condition
          │  ├─ "Is shield < 50%?"
          │  ├─ "Is spin > 800?"
          │  ├─ "Is enemy nearby?"
          │
          ├─ YES ─► Trigger()
          │         │
          │         ├─ Execute ability
          │         │  (Create explosion, apply effect)
          │         │
          │         └─ Set cooldownTimer = triggerCooldown
          │
          └─ NO ──► Exit (wait for condition)
```

## Cooldown UI Display

```
Cooldown Progress Bar (0-100%)
┌──────────────────────────────────┐
│████████░░░░░░░░░░░░░░░░░░░░░░░░░░│  3.5s / 4.0s
└──────────────────────────────────┘
 GetCooldownPercent() = 0.875 (87.5%)
 GetCooldownRemaining() = 0.5 (seconds)

Display Code:
    float percent = sticker.GetCooldownPercent();
    float remaining = sticker.GetCooldownRemaining();
    
    progressBar.fillAmount = percent;
    cooldownText.text = remaining.ToString("F1") + "s";
```

## Creating a Sticker - Step by Step

```
1. Choose Type
   ├─ Active? (triggered by Dash)
   └─ Passive? (triggered by condition)

2. Create Class
   public class MySticker : [Active|Passive]Sticker

3. Setup in Awake()
   stickerID = "MySticker"
   [active|trigger]Cooldown = 3f

4. Implement Core Logic
   ├─ ActiveSticker.Activate()
   └─ PassiveSticker:
      ├─ CanTriggerPassive()
      └─ Trigger()

5. Add to Bey
   gameObject.AddComponent<MySticker>()

6. Apply via StickerManager
   stickerManager.ApplySticker(mySticker)

7. Test & Debug
   Enable "Debug Mode" in Inspector
   Check Console for logs
```

## Integration Points in Existing Code

```
BeyMovement.cs (Modified)
┌────────────────────────────┐
│ Dash() method              │
├────────────────────────────┤
│ • Play sound/effect        │
│ • Start dash movement      │
│ • [NEW] Trigger stickers   │ ◄── StickerManager.ActivateAllActiveStickers()
│ • Update cooldown          │
└────────────────────────────┘

Part.cs (Modified)
┌────────────────────────────┐
│ Properties                 │
├────────────────────────────┤
│ • resistance               │
│ • spin                     │
│ • [NEW] stickers list      │ ◄── Can store stickers on parts
│ • GetStickers()            │
│ • AddSticker()             │
│ • RemoveSticker()          │
└────────────────────────────┘
```

## Example Usage Timeline

```
T = 0.0s: Player spawned with Bubblegum + Reactor stickers
          │
          ├─ Bubblegum: cooldown = 0 (ready)
          └─ Reactor:   ready to check conditions

T = 0.5s: Reactor checks: shield = 80% > 50%
          └─ Condition not met, no trigger

T = 1.5s: Reactor checks: shield = 60% > 50%
          └─ Condition not met, no trigger

T = 2.0s: Player presses Dash
          │
          ├─ Bubblegum.Activate() ──► Bubble created
          │  cooldown = 4 seconds
          │
          └─ Dash move executes

T = 2.5s: Reactor checks: shield = 45% < 50%
          │
          └─ Reactor.Trigger() ──► Explosion created
             cooldown = 2 seconds

T = 3.0s: Reactor cooldown = 1.5s (still on cooldown)
          └─ Won't trigger even if condition met

T = 4.0s: Bubblegum cooldown = 0 (ready again)
          Player can press Dash to trigger bubble

T = 4.5s: Reactor cooldown = 0 (ready again)
          Reactor can trigger if condition is met
```

## Memory & Performance

```
Memory per Sticker:
├─ stickerID (string)
├─ cooldownTimer (float)
├─ isApplied (bool)
├─ ownerBey (reference)
└─ Custom properties (varies)
   └─ Total: ~100 bytes per sticker

CPU per Frame (StickerManager):
├─ Update() loop through stickers: O(n)
│  └─ Where n = number of stickers (typically 2-5)
├─ For each ActiveSticker: cooldownTimer -= deltaTime
├─ For each PassiveSticker:
│  ├─ cooldownTimer -= deltaTime
│  ├─ CanTriggerPassive() check (YOUR CODE - keep fast)
│  └─ Trigger() if ready (YOUR CODE)
│
└─ Total: Negligible unless many stickers or heavy conditions

Optimization Tips:
✓ Keep CanTriggerPassive() simple (direct checks)
✗ Avoid complex calculations or loops in CanTriggerPassive()
✗ Don't do heavy math in Trigger()
```

## Troubleshooting Flowchart

```
Sticker not triggering?
│
├─ Active Sticker?
│  ├─ Is Dash being pressed?
│  │  └─ NO ─► Press Dash!
│  │
│  └─ Can cooldown ready?
│     ├─ NO ─► Wait for cooldown (check time)
│     └─ YES ──► Check logs
│
└─ Passive Sticker?
   ├─ Is condition met?
   │  ├─ NO ─► Condition not satisfied yet
   │  └─ YES ──► Continue
   │
   └─ Is cooldown ready?
      ├─ NO ─► Wait for cooldown (check time)
      └─ YES ──► Check logs with DebugMode enabled
         │
         └─ Is sticker applied?
            ├─ NO ─► Use StickerSetup or apply manually
            └─ YES ──► Should be triggering!
```

This visual guide helps understand the flow and architecture of the sticker system!


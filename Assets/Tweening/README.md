# Squish/Squash Tweening Library

An optimized, modular tweening library specifically designed for squish and squash scale animations in Unity.

## Features

- **Performance Optimized**: Object pooling, minimal allocations, capped delta time
- **Modular Design**: Separate concerns for tweener, easing, presets, and sequences
- **Flexible**: Multiple squish types (XY, X, Y, Z, XY, XZ, YZ, Uniform)
- **Rich Easing Functions**: 30+ easing functions (quad, cubic, sine, elastic, bounce, back, etc.)
- **Preset Animations**: Common patterns like bounce, squash, squish, jelly, etc.
- **Sequence Support**: Chain multiple tweens together
- **Callbacks**: OnComplete and OnUpdate handlers
- **Pause/Resume**: Full control over tween playback

## Installation

Simply add the Tweening folder to your Assets directory.

## Quick Start

### Basic Squash Animation

```csharp
SquishSquashTweener.Create(transform)
    .To(new Vector3(1.2f, 0.8f, 1f), 0.2f)
    .SetSquishType(SquishType.XY)
    .SetEasing(EasingFunctions.EaseOutQuad);
```

### Using Presets

```csharp
// Quick squash
SquishSquashPresets.Squash(transform, 0.1f);

// Bounce effect
SquishSquashPresets.Bounce(transform, 0.3f);

// Subtle UI feedback
SquishSquashPresets.SubtleSquash(transform, 0.15f);

// Jelly effect
SquishSquashPresets.Jelly(transform, 0.5f);
```

### With Callbacks

```csharp
SquishSquashTweener.Create(transform)
    .To(new Vector3(0.9f, 1.1f, 1f), 0.3f)
    .SetSquishType(SquishType.XY)
    .SetEasing(EasingFunctions.EaseOutElastic)
    .OnUpdate(progress => Debug.Log($"Progress: {progress}"))
    .OnComplete(() => Debug.Log("Animation complete!"));
```

### Sequences

```csharp
var sequence = new SequenceTween();
sequence.Append(SquishSquashPresets.Squash(transform, 0.1f));
sequence.AppendDelay(0.1f);
sequence.Append(SquishSquashPresets.Squish(transform, 0.1f));
sequence.SetLoop(false);
sequence.OnComplete(() => Debug.Log("Sequence done!"));
sequence.Play();
```

## Squish Types

- **Uniform**: Scales all axes equally
- **XY**: 2D squish/squash (common for UI)
- **XZ**: Horizontal and depth scaling
- **YZ**: Vertical and depth scaling
- **X**: Horizontal scaling only
- **Y**: Vertical scaling only
- **Z**: Depth scaling only

## Easing Functions

- Linear
- Quadratic (InQuad, OutQuad, InOutQuad)
- Cubic (InCubic, OutCubic, InOutCubic)
- Quartic (InQuart, OutQuart, InOutQuart)
- Quintic (InQuint, OutQuint, InOutQuint)
- Sine (InSine, OutSine, InOutSine)
- Exponential (InExpo, OutExpo, InOutExpo)
- Elastic (InElastic, OutElastic, InOutElastic)
- Back (InBack, OutBack, InOutBack)
- Bounce (InBounce, OutBounce, InOutBounce)
- Circular (InCirc, OutCirc, InOutCirc)

## Presets

- **Squash(target, duration)**: Quick horizontal squash
- **Squish(target, duration)**: Quick vertical squish
- **Bounce(target, duration)**: Bounce effect
- **Elastic(target, duration)**: Elastic bounce
- **SubtleSquash(target, duration)**: Subtle horizontal squash
- **SubtleSquish(target, duration)**: Subtle vertical squish
- **Punch(target, magnitude, duration)**: Punch/overshoot effect
- **ScaleDown(target, targetScale, duration)**: Scale down animation
- **ScaleUp(target, targetScale, duration)**: Scale up animation
- **Breathe(target, magnitude, duration)**: Breathing effect
- **Jelly(target, duration)**: Jelly/springy effect
- **Smooth(target, targetScale, duration)**: Smooth scale animation

## API Reference

### SquishSquashTweener

Static singleton manager for all tweens.

- `Create(target)`: Create a new tween
- `KillTweensOf(target)`: Kill all tweens for a target
- `KillAll()`: Kill all active tweens
- `ActiveTweenCount`: Get count of active tweens (debugging)

### SquishSquashTween

Represents a single tween with fluent API.

- `To(scale, duration)`: Set target scale and duration
- `SetSquishType(type)`: Set squish type
- `SetEasing(easing)`: Set easing function
- `OnComplete(callback)`: Set completion callback
- `OnUpdate(callback)`: Set update callback
- `Pause()`: Pause tween
- `Resume()`: Resume tween
- `Kill()`: Kill tween immediately

### SequenceTween

Chain multiple tweens together.

- `Append(tween, delay)`: Add tween to sequence
- `AppendDelay(delay)`: Add delay
- `SetLoop(loop)`: Enable/disable looping
- `OnComplete(callback)`: Set sequence completion callback
- `Play()`: Start sequence
- `Pause()`: Pause sequence
- `Resume()`: Resume sequence
- `Stop()`: Stop sequence
- `IsPlaying`: Get playing state
- `IsComplete`: Get completion state
- `StepCount`: Get number of steps

## Best Practices

1. **Reuse tweens when possible** - The library uses object pooling internally
2. **Kill unused tweens** - Call `KillTweensOf()` on objects being destroyed
3. **Use presets** - They're optimized for common cases
4. **Choose appropriate easing** - EaseOut functions are generally best for animations
5. **Monitor active tweens** - Use `ActiveTweenCount` to debug performance
6. **Avoid excessive callbacks** - Minimize work in OnUpdate callbacks

## Performance Notes

- Object pooling reduces garbage collection pressure
- Delta time is capped at ~30fps for consistent animations across frame rates
- No list allocations during steady state
- Efficient easing calculations with minimal branching
- Supports thousands of concurrent tweens efficiently

## Examples

### Button Click Feedback

```csharp
void OnClickButton()
{
    SquishSquashPresets.SubtleSquash(transform, 0.1f)
        .OnComplete(() => Debug.Log("Button pressed!"));
}
```

### Damage Feedback

```csharp
void TakeDamage()
{
    SquishSquashPresets.Squash(transform, 0.15f);
}
```

### Item Collected

```csharp
void OnItemCollected()
{
    var sequence = new SequenceTween();
    sequence.Append(SquishSquashPresets.Punch(transform, 0.2f, 0.4f));
    sequence.AppendDelay(0.1f);
    sequence.Append(SquishSquashPresets.ScaleDown(transform, 0.5f, 0.3f));
    sequence.Play();
}
```

### Continuous Breathing Animation

```csharp
void Start()
{
    SquishSquashPresets.Breathe(transform, 0.1f, 2f)
        .OnComplete(() => SquishSquashPresets.Breathe(transform, 0.1f, 2f));
}
```

## Troubleshooting

**Tweens not animating?**
- Make sure the target Transform still exists
- Check that duration is > 0
- Verify the SquishSquashTweener singleton exists (it auto-creates if needed)

**Performance issues?**
- Check ActiveTweenCount to see if tweens are being properly cleaned up
- Kill tweens when objects are destroyed: `SquishSquashTweener.KillTweensOf(transform)`
- Reduce the number of OnUpdate callbacks if possible

**Unexpected scaling?**
- Check the SquishType - XY is 2D, Uniform is 3D
- Verify target scale isn't being modified externally
- Remember tweens animate localScale, not worldScale

# BeyAIController - Documentation

## Overview
The `BeyAIController` is a dedicated AI system for Beyblade movement and combat. It provides human-like behavior with strategic decision-making, making AI opponents feel more natural and challenging.

## Features

### Human-Like Movement
- **Smooth Direction Changes**: AI doesn't instantly snap to targets
- **Reaction Delays**: Simulates human reaction time (configurable)
- **Imperfect Control**: Adds slight randomness to movements for natural feel
- **Strategic Positioning**: AI moves to tactical positions rather than random locations

### Combat Modes
The AI dynamically switches between 4 combat modes:

1. **Aggressive**: Actively pursues and attacks enemies
2. **Defensive**: Maintains distance and uses shield more often
3. **Evasive**: Low health mode - runs away and tries to survive
4. **Positioning**: Moves to strategic positions around the arena

### AI Personalities
Choose from 4 personality types:

- **Aggressive**: Always attacks, rarely shields, uses dash offensively
- **Defensive**: Keeps distance, shields frequently, plays safe
- **Balanced**: Mix of aggressive and defensive tactics
- **Adaptive**: Changes strategy based on health and enemy position

## Setup Instructions

### Automatic Setup (Recommended)
The AI controller is automatically added when you set `isAI = true` in the `BeyMovement.Initialize()` method:

```csharp
beyMovement.Initialize(spin, weight, resistance, "AI Bey", isAI: true);
```

### Manual Setup
1. Add the `BeyAIController` component to any GameObject with `BeyMovement`
2. The controller will automatically integrate with the BeyMovement component
3. Configure settings in the Inspector

## Inspector Settings

### AI Behavior Settings
- **Personality**: Choose AI personality type (Aggressive, Defensive, Balanced, Adaptive)
- **Reaction Time**: How fast AI reacts to events (0.1s = very fast, 0.6s = slow)
- **Decision Update Interval**: How often AI reconsiders strategy (0.3s - 0.8s)

### Movement Settings
- **Movement Smoothness**: How smooth movements are (0-1, higher = smoother)
- **Direction Change Delay**: Delay before changing direction (simulates human control)
- **Target Update Radius**: Distance before picking new target position

### Combat Settings
- **Aggressive Range**: Distance to engage enemies (default: 8 units)
- **Defensive Range**: Distance to maintain when defending (default: 12 units)
- **Shield Health Threshold**: Use shield when health drops below this % (default: 0.4 = 40%)
- **Critical Health Threshold**: Enter panic mode below this % (default: 0.2 = 20%)

### Ability Usage
- **Dash Cooldown Buffer**: Extra time before using dash again
- **Shield Cooldown Buffer**: Extra time before using shield again
- **Dash Chance When Close**: Probability to dash when near enemy (0-1)
- **Shield Chance When Hit**: Probability to shield after taking damage (0-1)

## Runtime Control

### Change Personality
```csharp
BeyAIController aiController = beyMovement.GetComponent<BeyAIController>();
aiController.SetPersonality(BeyAIController.AIPersonality.Aggressive);
```

### Adjust Difficulty
```csharp
// difficulty: 0 = easy, 0.5 = medium, 1 = hard
aiController.SetDifficulty(0.8f);
```

This adjusts:
- Reaction time (faster at higher difficulty)
- Decision-making speed
- Ability usage probability

## How It Works

### Decision-Making Loop
1. **Find Enemies**: Scans arena for active opponents
2. **Determine Mode**: Based on health, personality, and situation
3. **Choose Target**: Selects movement target based on mode
4. **Execute Movement**: Smoothly moves toward target with delays
5. **Use Abilities**: Dash/Shield based on situation and cooldowns

### Movement Behavior
- **Aggressive Mode**: Targets enemy position (with prediction)
- **Defensive Mode**: Moves away from enemies
- **Evasive Mode**: Runs to arena edges
- **Positioning Mode**: Circles around center at strategic distances

### Ability Usage
- **Shield**: Used when health is low or after taking damage
- **Dash**: Used when close to enemy (aggressive) or to escape (evasive)
- Both abilities have reaction delays to simulate human timing

## Debug Visualization

Enable `Show Debug Gizmos` in Inspector to see:
- **Red Sphere**: Current movement target
- **Yellow Line**: Path to target
- **Colored Sphere Above Bey**: Current mode indicator
  - Red = Aggressive
  - Blue = Defensive
  - Magenta = Evasive
  - Green = Positioning

## Integration with BeyMovement

The AI controller seamlessly integrates with `BeyMovement`:
- Automatically detects when attached
- Uses `SetMoveInput()` for movement control
- Calls `Dash()` and `Shield()` methods directly
- Respects cooldowns and game state

## Performance Notes

- AI updates decisions every 0.3-0.8 seconds (configurable)
- Movement updates every frame but smoothed
- Minimal performance impact even with multiple AI opponents
- Uses object pooling for enemy detection

## Tips for Best Results

1. **Arena Setup**: Name your arena GameObject "Arena" or it will use the bey's parent
2. **Balancing**: Adjust reaction time and decision interval for desired difficulty
3. **Personality Mix**: Use different personalities for varied AI opponents
4. **Testing**: Enable debug gizmos to visualize AI behavior during development

## Common Issues

**AI not moving**: 
- Ensure BeyMovement state is `Spinning`
- Check that `isAI` is set to `true`
- Verify component is enabled

**AI too predictable**:
- Increase reaction time
- Use Balanced or Adaptive personality
- Adjust movement smoothness

**AI too aggressive/defensive**:
- Change personality type
- Adjust aggressive/defensive range values
- Modify ability usage probabilities

## Example Code

### Setting up an AI opponent:
```csharp
// In PlayerSelectUI or spawn manager
BeyMovement aiBey = Instantiate(beyPrefab);
aiBey.Initialize(1200f, 50f, 10f, "AI Opponent", isAI: true);

// Optionally customize AI
BeyAIController ai = aiBey.GetComponent<BeyAIController>();
ai.SetPersonality(BeyAIController.AIPersonality.Adaptive);
ai.SetDifficulty(0.7f); // Medium-hard difficulty
```

### Creating multiple AI with different personalities:
```csharp
for (int i = 0; i < 3; i++)
{
    BeyMovement aiBey = Instantiate(beyPrefab);
    aiBey.Initialize(1200f, 50f, 10f, $"AI Bot {i}", isAI: true);
    
    BeyAIController ai = aiBey.GetComponent<BeyAIController>();
    
    // Vary personalities
    if (i == 0) ai.SetPersonality(BeyAIController.AIPersonality.Aggressive);
    else if (i == 1) ai.SetPersonality(BeyAIController.AIPersonality.Defensive);
    else ai.SetPersonality(BeyAIController.AIPersonality.Balanced);
}
```

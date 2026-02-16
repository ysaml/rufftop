# AI Part Selection System

## Overview
The PlayerSelectUI now includes an intelligent AI system that automatically selects the best value parts for AI players. The system evaluates parts based on a cost-to-value ratio, considering stats like weight, spin, and resistance.

## Features

### Smart Part Evaluation
- **Value Calculation**: Parts are evaluated using the formula: `(weight × 0.3 + spin × 0.4 + resistance × 0.3) / cost`
- **Affordability Bonus**: Parts within budget get a 20% value bonus
- **Best Choice Selection**: AI selects the part with the highest value rating in each category

### Visual Navigation
- **Animated Selection**: AI moves through the UI with 1-second intervals between rows
- **Step-by-Step Column Selection**: Smooth animation when changing columns
- **Audio Feedback**: Plays UI sounds for each navigation step
- **Completion Notice**: Shows "AI Selection Complete!" when finished

### Manual Controls
- **Auto-Start**: AI selection starts automatically when a player is set as AI
- **Manual Trigger**: Use `TriggerAISelection()` method or the Context Menu option "Start AI Selection"
- **Input Blocking**: Manual input is blocked during AI selection to prevent conflicts

## Configuration

### Inspector Settings
- `aiSelectionInterval`: Time between row selections (default: 1.0 seconds)
- `enableSmartSelection`: Toggle between smart AI and simple low-cost selection
- `isAI`: Whether this player uses AI selection

### Usage in Code
```csharp
// Set player as AI (triggers auto-selection)
playerSelectUI.SetIsAI(true);

// Manually trigger AI selection
playerSelectUI.TriggerAISelection();

// Stop AI selection
playerSelectUI.StopAISelection();

// Check if AI is currently selecting
bool isSelecting = playerSelectUI.isAISelecting;
```

## Algorithm Details

### Part Value Calculation
1. **Stats Weighting**: Spin (40%), Weight (30%), Resistance (30%)
2. **Cost Efficiency**: Total stats divided by cost
3. **Budget Consideration**: 20% bonus for affordable parts
4. **Fallback**: Minimum cost of 0.1 to avoid division by zero

### Selection Process
1. **Calculate Best Parts**: Determine optimal choice for each category
2. **Navigate Rows**: Move through each part type sequentially
3. **Animate Columns**: Step-by-step movement to target column
4. **Apply Selection**: Update part selection and UI
5. **Audio Feedback**: Play appropriate UI sounds

## Benefits
- **Balanced Selection**: Considers both performance and cost
- **Visual Appeal**: Smooth, animated selection process
- **User Experience**: Clear feedback and completion notification
- **Flexible**: Can be enabled/disabled and manually triggered

## Fallback Behavior
If `enableSmartSelection` is disabled, the system falls back to the original simple low-cost selection that picks the cheapest part in each category.

## Integration Notes
- Works seamlessly with existing input system
- Preserves all existing functionality
- Thread-safe with proper coroutine management
- Automatically handles cleanup on disable
# Advanced Camera System for Beyblade Game

A professional, arcade-style camera system with multiple states, cinematic features, replay modes, and render texture support.

## 🎮 Features

### Camera States
- **MainMenu** - Static or gentle idle animation
- **CharacterSelect** - Showcase angle for character selection
- **Countdown** - Wide view before battle starts
- **InGame** - Dynamic target tracking with prediction
- **FocusTarget** - Close follow of a specific target
- **OutOfBounds** - Dramatic chase when beys escape the arena
- **Victory** - Cinematic orbit around the winner
- **Replay** - Mario Kart-style dynamic angle changes
- **Spectator** - Free camera for viewing
- **ImpactCinematic** - Quick zoom for dramatic impacts
- **Overview** - Bird's eye view of the arena
- **Scripted** - Custom camera paths

### Shake System
Multiple shake profiles for different impact types:
- **Light** - Small collisions
- **Medium** - Standard impacts
- **Heavy** - Big collisions
- **Explosive** - Knockouts and special moves

### Secondary Cameras
- Render to textures for UI displays
- Mini-map support
- Picture-in-picture replays
- Multiple angle views

### Cinematic Director
- Intro sequences
- Victory celebrations with slow-mo
- Knockout replays from multiple angles
- Special move cameras
- Clash effects

## 📦 Components

### Core
- `AdvancedCameraController.cs` - Main camera controller
- `CameraState.cs` - State and transition enums
- `CameraPreset.cs` - ScriptableObject for camera behavior
- `ShakePreset.cs` - ScriptableObject for shake behavior
- `CameraRig.cs` - Secondary camera configuration
- `CameraPath.cs` - Scripted camera paths

### Utilities
- `CameraGameManagerBridge.cs` - GameManager integration
- `CameraImpactTrigger.cs` - Auto-trigger shakes on collision
- `CameraRenderTextureDisplay.cs` - UI render texture helper
- `CinematicCameraDirector.cs` - Cinematic sequence manager
- `CameraPathCreator.cs` - Editor tool for path creation

## 🚀 Quick Start

### Basic Setup

1. Add `AdvancedCameraController` to your main camera
2. Create camera presets in `Assets > Create > Camera System > Camera Preset`
3. Assign presets to the controller
4. Add `CameraGameManagerBridge` for automatic GameManager sync

### State Changes

```csharp
// Change camera state
AdvancedCameraController.Instance.SetState(CameraState.InGame, CameraTransition.Smooth);

// Trigger victory
AdvancedCameraController.Instance.TriggerVictory(winnerTransform);

// Enter replay mode
AdvancedCameraController.Instance.StartReplayMode();
```

### Shake Effects

```csharp
// Use preset profiles
AdvancedCameraController.Instance.Shake(ShakeProfile.Heavy);

// Directional shake
AdvancedCameraController.Instance.Shake(ShakeProfile.Medium, impactDirection);

// Custom shake
AdvancedCameraController.Instance.Shake(duration: 0.5f, magnitude: 1f, rotation: 5f);
```

### Secondary Cameras

```csharp
// Setup render textures
AdvancedCameraController.Instance.SetupAllRenderTextures(512, 512);

// Get render texture for UI
RenderTexture rt = AdvancedCameraController.Instance.GetSecondaryRenderTexture("MiniMap");
```

### Cinematic Sequences

```csharp
// Get the director
CinematicCameraDirector director = FindObjectOfType<CinematicCameraDirector>();

// Play intro
director.PlayIntro();

// Victory sequence
director.PlayVictory(winnerTransform);

// Knockout replay
director.PlayKnockoutReplay(knockedOutBey, attackingBey);

// Special move camera
director.PlaySpecialMoveCamera(userTransform);
```

## 🎨 Creating Camera Presets

### In-Game Preset Example
```
Position Offset: (0, 10, -15)
Smooth Time: 0.25
Rotation Speed: 5
Dynamic Zoom: true
Min Zoom: 5
Max Zoom: 20
Use Prediction: true
Prediction Time: 0.3
```

### Victory Preset Example
```
Enable Orbit: true
Orbit Speed: 20
Orbit Radius: 8
Orbit Height: 4
Look At Targets: true
```

### Replay Preset Example
```
Enable Orbit: true
Orbit Speed: 45
Orbit Radius: 12
Orbit Height: 6
Orbit Bobbing: true
Bob Amplitude: 1.5
Bob Frequency: 0.3
```

## 📐 Creating Camera Paths

1. Create a `CameraPath` asset: `Assets > Create > Camera System > Camera Path`
2. Add `CameraPathCreator` to a GameObject in your scene
3. Assign the path to the creator
4. Use the editor buttons to add points at camera positions
5. Adjust durations and ease curves in the inspector

## 🔧 Integration with GameManager

The `CameraGameManagerBridge` automatically syncs camera states:

| GameManager State | Camera State |
|-------------------|--------------|
| MainMenu | MainMenu |
| PlayerSelect | CharacterSelect |
| InGame | InGame |
| Paused | Overview |
| Loading | Countdown |

Winner detection automatically triggers the Victory camera.

## 🎯 Impact Trigger Setup

Add `CameraImpactTrigger` to your Beys for automatic camera effects:

```
Min Impact Velocity: 5
Heavy Impact Velocity: 15
Explosive Impact Velocity: 25
Enable Shake: true
Enable Freeze Frame: true
Freeze Duration: 0.05
```

## 📺 Render Texture Display

For mini-maps or replay monitors:

1. Add a `RawImage` to your UI
2. Add `CameraRenderTextureDisplay` component
3. Set the rig name to match your secondary camera
4. Configure visibility states

## 🎬 Events

Subscribe to camera events:

```csharp
var cam = AdvancedCameraController.Instance;
cam.events.OnStateChanged.AddListener((state) => Debug.Log($"State: {state}"));
cam.events.OnShakeStarted.AddListener(() => Debug.Log("Shake!"));
cam.events.OnTransitionCompleted.AddListener(() => Debug.Log("Transition done"));
```

## 💡 Tips

1. **Performance**: Limit secondary cameras when not needed
2. **Smoothness**: Adjust `smoothTime` based on game speed
3. **Prediction**: Enable for fast-paced gameplay
4. **Bounds**: Set arena bounds to prevent camera from going too far
5. **Shake**: Use directional shake for more impactful collisions

## 🔄 Migration from Old CameraController

Replace `CameraController` with `AdvancedCameraController`:

```csharp
// Old
CameraController.Instance.ShakeImpact();

// New
AdvancedCameraController.Instance.Shake(ShakeProfile.Medium);
```

The new system maintains backward compatibility with:
- `StartFollow()`
- `AddTarget()`/`RemoveTarget()`
- `Shake()` with duration/magnitude parameters
- `FreezeFrame()`

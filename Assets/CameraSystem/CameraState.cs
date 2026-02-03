using UnityEngine;

/// <summary>
/// Defines all possible camera states for the game
/// </summary>
public enum CameraState
{
    /// <summary>Main menu - static or slow pan camera</summary>
    MainMenu,
    
    /// <summary>Character selection screen - showcase angle</summary>
    CharacterSelect,
    
    /// <summary>Countdown before battle starts</summary>
    Countdown,
    
    /// <summary>Active gameplay - dynamic target tracking</summary>
    InGame,
    
    /// <summary>Following a specific target closely</summary>
    FocusTarget,
    
    /// <summary>When a bey goes out of bounds - dramatic chase</summary>
    OutOfBounds,
    
    /// <summary>Winner celebration - cinematic orbit</summary>
    Victory,
    
    /// <summary>Replay mode - Mario Kart style dynamic angles</summary>
    Replay,
    
    /// <summary>Free camera for spectating</summary>
    Spectator,
    
    /// <summary>Dramatic slow-mo impact shot</summary>
    ImpactCinematic,
    
    /// <summary>Overview shot showing entire arena</summary>
    Overview,
    
    /// <summary>Custom scripted camera path</summary>
    Scripted
}

/// <summary>
/// Camera transition types for smooth state changes
/// </summary>
public enum CameraTransition
{
    /// <summary>Instant cut to new position</summary>
    Cut,
    
    /// <summary>Smooth linear interpolation</summary>
    Smooth,
    
    /// <summary>Ease in/out for cinematic feel</summary>
    EaseInOut,
    
    /// <summary>Quick snap with slight overshoot</summary>
    Snappy,
    
    /// <summary>Dramatic zoom transition</summary>
    ZoomTransition,
    
    /// <summary>Whip pan effect</summary>
    WhipPan
}

/// <summary>
/// Shake profiles for different impact types
/// </summary>
public enum ShakeProfile
{
    /// <summary>Light tap or small collision</summary>
    Light,
    
    /// <summary>Standard impact</summary>
    Medium,
    
    /// <summary>Heavy collision or knockout</summary>
    Heavy,
    
    /// <summary>Explosive dramatic impact</summary>
    Explosive,
    
    /// <summary>Continuous rumble effect</summary>
    Rumble,
    
    /// <summary>Victory celebration shake</summary>
    Victory
}

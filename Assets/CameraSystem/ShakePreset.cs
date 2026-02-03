using UnityEngine;

/// <summary>
/// Scriptable Object defining shake behavior profiles
/// </summary>
[CreateAssetMenu(fileName = "ShakePreset", menuName = "Camera System/Shake Preset")]
public class ShakePreset : ScriptableObject
{
    [Header("Basic Settings")]
    [Tooltip("Duration of the shake effect")]
    [Range(0.05f, 2f)]
    public float duration = 0.3f;
    
    [Tooltip("Position shake magnitude")]
    [Range(0f, 3f)]
    public float positionMagnitude = 0.5f;
    
    [Tooltip("Rotation shake magnitude (degrees)")]
    [Range(0f, 30f)]
    public float rotationMagnitude = 3f;
    
    [Header("Shake Behavior")]
    [Tooltip("Noise frequency - higher = more rapid shake")]
    [Range(1f, 50f)]
    public float frequency = 25f;
    
    [Tooltip("How quickly the shake decays")]
    public AnimationCurve decayCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
    
    [Tooltip("Enable directional shake (shake in impact direction)")]
    public bool directionalShake = false;
    
    [Tooltip("Directional influence (0 = random, 1 = fully directional)")]
    [Range(0f, 1f)]
    public float directionalInfluence = 0.5f;
    
    [Header("Advanced")]
    [Tooltip("Scale shake by impact velocity")]
    public bool scaleByVelocity = false;
    
    [Tooltip("Velocity scale multiplier")]
    [Range(0.01f, 1f)]
    public float velocityScale = 0.1f;
    
    [Tooltip("Maximum velocity-scaled magnitude")]
    [Range(0.5f, 5f)]
    public float maxVelocityMagnitude = 2f;
    
    [Tooltip("Enable chromatic aberration burst")]
    public bool chromaticAberration = false;
    
    [Tooltip("Chromatic aberration intensity")]
    [Range(0f, 1f)]
    public float chromaticIntensity = 0.3f;
    
    /// <summary>
    /// Creates a default light shake preset
    /// </summary>
    public static ShakePreset CreateLight()
    {
        var preset = CreateInstance<ShakePreset>();
        preset.duration = 0.15f;
        preset.positionMagnitude = 0.2f;
        preset.rotationMagnitude = 1f;
        preset.frequency = 30f;
        return preset;
    }
    
    /// <summary>
    /// Creates a default medium shake preset
    /// </summary>
    public static ShakePreset CreateMedium()
    {
        var preset = CreateInstance<ShakePreset>();
        preset.duration = 0.3f;
        preset.positionMagnitude = 0.5f;
        preset.rotationMagnitude = 3f;
        preset.frequency = 25f;
        return preset;
    }
    
    /// <summary>
    /// Creates a default heavy shake preset
    /// </summary>
    public static ShakePreset CreateHeavy()
    {
        var preset = CreateInstance<ShakePreset>();
        preset.duration = 0.5f;
        preset.positionMagnitude = 1f;
        preset.rotationMagnitude = 8f;
        preset.frequency = 20f;
        return preset;
    }
    
    /// <summary>
    /// Creates a default explosive shake preset
    /// </summary>
    public static ShakePreset CreateExplosive()
    {
        var preset = CreateInstance<ShakePreset>();
        preset.duration = 0.8f;
        preset.positionMagnitude = 1.5f;
        preset.rotationMagnitude = 12f;
        preset.frequency = 35f;
        preset.chromaticAberration = true;
        preset.chromaticIntensity = 0.5f;
        return preset;
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_URP
using UnityEngine.Rendering.Universal;
#endif

/// <summary>
/// Handles post-processing effects triggered by camera events
/// Works with URP Volume system for dramatic visual effects
/// </summary>
public class CameraPostProcessing : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AdvancedCameraController cameraController;
    [SerializeField] private Volume globalVolume;
    
    [Header("Impact Effects")]
    [SerializeField] private bool enableImpactEffects = true;
    [SerializeField] private float chromaticAberrationIntensity = 0.5f;
    [SerializeField] private float vignetteIntensity = 0.4f;
    [SerializeField] private float effectDuration = 0.3f;
    
    [Header("Victory Effects")]
    [SerializeField] private bool enableVictoryEffects = true;
    [SerializeField] private float victoryBloom = 1.5f;
    [SerializeField] private float victoryVignette = 0.3f;
    [SerializeField] private Color victoryTint = new Color(1f, 0.95f, 0.8f);
    
    [Header("Slow Motion")]
    [SerializeField] private bool enableSlowMoEffects = true;
    [SerializeField] private float slowMoSaturation = 0.8f;
    [SerializeField] private float slowMoContrast = 1.1f;
    
    // Cached components
    private ChromaticAberration chromaticAberration;
    private Bloom bloom;
    private ColorAdjustments colorAdjustments;
    
    // State
    private float impactTimer = 0f;
    private float targetChromaticAberration = 0f;
    private float targetVignette = 0f;
    private float targetBloom = 0f;
    private float lastTimeScale = 1f;
    
    void Start()
    {
        if (cameraController == null)
            cameraController = AdvancedCameraController.Instance;
        
        CacheVolumeComponents();
        SubscribeToEvents();
    }
    
    void CacheVolumeComponents()
    {
        if (globalVolume == null) {
            Debug.LogWarning("CameraPostProcessing: No global Volume assigned.");
            return;
        }
        
        if (globalVolume.profile == null)
        {
            Debug.LogError("CameraPostProcessing: Global Volume has no profile assigned!");
            return;
        }
        
        var profile = globalVolume.profile;
        
        if (!profile.TryGet(out chromaticAberration))
            Debug.LogWarning("CameraPostProcessing: ChromaticAberration not found in volume profile.");
            
            
        if (!profile.TryGet(out bloom))
            Debug.LogWarning("CameraPostProcessing: Bloom not found in volume profile.");
            
        if (!profile.TryGet(out colorAdjustments))
            Debug.LogWarning("CameraPostProcessing: ColorAdjustments not found in volume profile.");
            
        Debug.Log($"CameraPostProcessing: Components cached - CA: {chromaticAberration != null}, B: {bloom != null}, Col: {colorAdjustments != null}");
    }
    
    void SubscribeToEvents()
    {
        if (cameraController == null) return;
        
        cameraController.events.OnShakeStarted.AddListener(OnShakeStarted);
    }
    void OnShakeStarted()
    {
        if (!enableImpactEffects) return;
        
        // Ensure components are cached
        if (globalVolume == null || chromaticAberration == null)
        {
            Debug.LogWarning("CameraPostProcessing: Missing components, attempting to recache...");
            CacheVolumeComponents();
            if (chromaticAberration == null)
            {
                Debug.LogError("CameraPostProcessing: Failed to cache volume components!");
                return;
            }
        }
        
        Debug.Log("CameraPostProcessing: Shake started, applying impact effects immediately.");
        
        // Set target values
        targetChromaticAberration = chromaticAberrationIntensity;
        targetVignette = vignetteIntensity;
        impactTimer = effectDuration;
        
        // Apply effects immediately for instant feedback
        if (chromaticAberration != null)
        {
            chromaticAberration.active = true;
            chromaticAberration.intensity.value = targetChromaticAberration;
        }
        
        
        // Ensure global volume is active
        if (globalVolume != null && !globalVolume.enabled)
        {
            globalVolume.enabled = true;
        }
    }
    
    void Update()
    {
        // Handle impact effect decay
        if (impactTimer > 0f)
        {
            impactTimer -= Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(impactTimer / effectDuration);
            
            if (chromaticAberration != null)
            {
                chromaticAberration.active = true;
                chromaticAberration.intensity.value = Mathf.Lerp(0f, targetChromaticAberration, t);
            }
        }
        else if (impactTimer <= 0f && (targetChromaticAberration > 0f || targetVignette > 0f))
        {
            // Reset effects when timer expires
            if (chromaticAberration != null)
                chromaticAberration.intensity.value = 0f;
            
                
            // Clear targets to prevent repeated resets
            targetChromaticAberration = 0f;
            targetVignette = 0.2f;
        }
        
        // Handle slow-mo effects
        if (enableSlowMoEffects)
        {
            float currentTimeScale = Time.timeScale;
            if (Mathf.Abs(currentTimeScale - lastTimeScale) > 0.1f)
            {
                if (currentTimeScale < 0.5f)
                    ApplySlowMoEffects();
                else
                    RemoveSlowMoEffects();
            }
            lastTimeScale = currentTimeScale;
        }
    }
    
    void ApplyImpactEffects()
    {
#if UNITY_URP
        if (chromaticAberration != null)
        {
            chromaticAberration.active = true;
            chromaticAberration.intensity.value = chromaticAberrationIntensity;
        }
        
        if (vignette != null)
        {
            vignette.active = true;
            vignette.intensity.value = vignetteIntensity;
        }
#endif
        
        impactTimer = effectDuration;
    }
    
    void ApplyVictoryEffects()
    {
#if UNITY_URP
        if (bloom != null)
        {
            bloom.active = true;
            bloom.intensity.value = victoryBloom;
        }
        
        if (vignette != null)
        {
            vignette.active = true;
            vignette.intensity.value = victoryVignette;
        }
        
        if (colorAdjustments != null)
        {
            colorAdjustments.active = true;
            colorAdjustments.colorFilter.value = victoryTint;
        }
#endif
    }
    
    void ApplySlowMoEffects()
    {
#if UNITY_URP
        if (colorAdjustments != null)
        {
            colorAdjustments.active = true;
            colorAdjustments.saturation.value = (slowMoSaturation - 1f) * 100f;
            colorAdjustments.contrast.value = (slowMoContrast - 1f) * 100f;
        }
#endif
    }
    
    void RemoveSlowMoEffects()
    {
#if UNITY_URP
        if (colorAdjustments != null)
        {
            colorAdjustments.saturation.value = 0f;
            colorAdjustments.contrast.value = 0f;
        }
#endif
    }
    
    void ResetEffects()
    {
#if UNITY_URP
        if (chromaticAberration != null)
            chromaticAberration.intensity.value = 0f;
        
        if (vignette != null)
            vignette.intensity.value = 0.2f;
        
        if (bloom != null)
            bloom.intensity.value = 0.5f;
        
        if (colorAdjustments != null)
        {
            colorAdjustments.saturation.value = 0f;
            colorAdjustments.contrast.value = 0f;
            colorAdjustments.colorFilter.value = Color.white;
        }
#endif
    }
    
    /// <summary>
    /// Triggers a flash effect
    /// </summary>
    public void TriggerFlash(Color color, float duration = 0.1f)
    {
        StartCoroutine(FlashCoroutine(color, duration));
    }
    
    private System.Collections.IEnumerator FlashCoroutine(Color color, float duration)
    {
#if UNITY_URP
        if (colorAdjustments != null)
        {
            colorAdjustments.active = true;
            colorAdjustments.colorFilter.value = color;
            
            yield return new WaitForSecondsRealtime(duration);
            
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                colorAdjustments.colorFilter.value = Color.Lerp(color, Color.white, t);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            
            colorAdjustments.colorFilter.value = Color.white;
        }
#else
        yield return null;
#endif
    }
    
    /// <summary>
    /// Sets the overall intensity of all effects
    /// </summary>
    public void SetEffectIntensity(float intensity)
    {
        intensity = Mathf.Clamp01(intensity);
        chromaticAberrationIntensity *= intensity;
        vignetteIntensity *= intensity;
        victoryBloom *= intensity;
    }
    
    /// <summary>
    /// Manually trigger impact effects (for testing/debugging)
    /// </summary>
    [ContextMenu("Force Trigger Impact Effects")]
    public void ManualTriggerEffects()
    {
        OnShakeStarted();
    }
    
    /// <summary>
    /// Test if shake events are properly connected
    /// </summary>
    [ContextMenu("Test Shake Connection")]
    public void TestShakeConnection()
    {
        if (cameraController == null)
        {
            Debug.LogError("CameraPostProcessing: No camera controller assigned!");
            return;
        }
        
        if (cameraController.events.OnShakeStarted == null)
        {
            Debug.LogError("CameraPostProcessing: OnShakeStarted event is null!");
            return;
        }
        
        int listenerCount = cameraController.events.OnShakeStarted.GetPersistentEventCount();
        Debug.Log($"CameraPostProcessing: Shake event has {listenerCount} persistent listeners.");
        
        // Test trigger a shake effect
        if (AdvancedCameraController.Instance != null)
        {
            Debug.Log("CameraPostProcessing: Testing shake trigger...");
            AdvancedCameraController.Instance.ShakeImpact();
        }
    }
    
    void OnDestroy()
    {
        if (cameraController != null)
        {
            cameraController.events.OnShakeStarted.RemoveListener(OnShakeStarted);
        }
        
        ResetEffects();
    }
}

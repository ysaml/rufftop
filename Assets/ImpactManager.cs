using System;
using System.Collections;
using System.Collections.Generic;
using SmallHedge.SoundManager;
using UnityEngine;
using Random = UnityEngine.Random;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Advanced Impact Manager with combo system, randomness, and extensive tweaking options.
/// </summary>
public class ImpactManager : MonoBehaviour
{
    public static ImpactManager Instance;

    #region Enums & Structs
    
    public enum ImpactIntensity { Light, Normal, Heavy, Critical }
    
    [Serializable]
    public class ImpactProfile
    {
        public string profileName = "Default";
        [Range(0f, 100f)] public float baseForce = 10f;
        [Range(0f, 2f)] public float spinInfluence = 0.5f;
        [Range(0f, 1f)] public float massInfluence = 0.3f;
        [Range(0f, 1f)] public float resistanceReduction = 0.2f;
        [Range(0f, 0.5f)] public float verticalBoostFactor = 0.15f;
        
        public ImpactProfile Clone()
        {
            return new ImpactProfile
            {
                profileName = profileName + " (Copy)",
                baseForce = baseForce,
                spinInfluence = spinInfluence,
                massInfluence = massInfluence,
                resistanceReduction = resistanceReduction,
                verticalBoostFactor = verticalBoostFactor
            };
        }
    }

    [Serializable]
    public class RandomnessSettings
    {
        [Header("Force Randomness")]
        [Tooltip("Enable random variation in force calculations")]
        public bool enableForceRandomness = true;
        [Range(0f, 0.5f), Tooltip("How much the force can randomly vary (0-50%)")]
        public float forceVariation = 0.15f;
        
        [Header("Direction Randomness")]
        [Tooltip("Enable random scatter in impact direction")]
        public bool enableDirectionRandomness = true;
        [Range(0f, 30f), Tooltip("Maximum angle deviation from true impact direction")]
        public float directionScatterAngle = 5f;
        
        [Header("Critical Hits")]
        [Tooltip("Enable critical hit system (uses material data for base chance)")]
        public bool enableCriticalHits = true;
        [Range(0f, 1f), Tooltip("DEPRECATED: Base chance now comes from material data")]
        public float criticalHitChance = 0.1f;
        [Range(1f, 5f), Tooltip("Damage multiplier on critical hit")]
        public float criticalHitMultiplier = 2f;
        
        [Header("Glancing Blows")]
        [Tooltip("Enable glancing blow system (uses material data for base chance)")]
        public bool enableGlancingBlows = true;
        [Range(0f, 1f), Tooltip("DEPRECATED: Base chance now comes from material data")]
        public float glancingBlowChance = 0.1f;
        [Range(0f, 1f), Tooltip("Damage multiplier on glancing blow")]
        public float glancingBlowMultiplier = 0.5f;
    }

    [Serializable]
    public class ComboSettings
    {
        [Tooltip("Enable combo system for consecutive hits")]
        public bool enableComboSystem = true;
        [Range(0.5f, 5f), Tooltip("Time window to chain combos")]
        public float comboTimeWindow = 1.5f;
        [Range(1, 20), Tooltip("Maximum combo multiplier achievable")]
        public int maxComboCount = 10;
        [Range(0f, 0.5f), Tooltip("Force bonus per combo level")]
        public float comboForceBonus = 0.1f;
        [Range(0f, 0.5f), Tooltip("Damage bonus per combo level")]
        public float comboDamageBonus = 0.15f;
        
        [Header("Combo Effects")]
        public bool enableComboShakeEscalation = true;
        [Range(0f, 2f)] public float comboShakeMultiplier = 0.1f;
        public bool enableComboPitchEscalation = true;
        [Range(0f, 0.2f)] public float comboPitchIncrease = 0.05f;
    }

    [Serializable]
    public class EffectsSettings
    {
        [Header("Camera Effects")]
        public bool enableFreezeFrame = true;
        [Range(0f, 0.5f)] public float freezeFrameDuration = 0.1f;
        public bool enableScreenShake = true;
        [Range(0f, 1f)] public float baseShakeDuration = 0.2f;
        [Range(0f, 20f)] public float baseShakeMagnitude = 5f;
        
        [Header("Audio")]
        public bool enableImpactSound = true;
        [Range(0f, 1f)] public float baseVolume = 0.7f;
        [Range(0.5f, 1.5f)] public float minPitch = 0.9f;
        [Range(0.5f, 1.5f)] public float maxPitch = 1.1f;
        
        [Header("Particles")]
        public bool enableParticles = true;
        public bool scaleParticlesWithForce = true;
        [Range(0.5f, 3f)] public float particleScaleMultiplier = 1f;
        
        [Header("Intensity Thresholds")]
        [Tooltip("Force threshold for Light impacts")]
        public float lightThreshold = 10f;
        [Tooltip("Force threshold for Normal impacts")]
        public float normalThreshold = 25f;
        [Tooltip("Force threshold for Heavy impacts")]
        public float heavyThreshold = 40f;
    }

    [Serializable]
    public class VerticalImpactSettings
    {
        [Tooltip("Enable upward force on impact")]
        public bool enableVerticalImpact = true;
        
        [Header("Base Vertical Force")]
        [Tooltip("Constant upward force applied on every impact")]
        [Range(0f, 30f)] public float baseUpwardForce = 3f;
        
        [Header("Force Scaling")]
        [Tooltip("Scale vertical force based on horizontal impact force")]
        public bool scaleWithImpactForce = true;
        [Range(0f, 1f), Tooltip("How much horizontal impact force contributes to vertical force")]
        public float impactForceToVerticalRatio = 0.2f;
        
        [Tooltip("Scale vertical force based on spin speed")]
        public bool scaleWithSpin = false;
        [Range(0f, 0.01f), Tooltip("Spin-to-vertical-force multiplier")]
        public float spinToVerticalRatio = 0.002f;
        
        [Header("Intensity Scaling")]
        [Tooltip("Multiply vertical force based on impact intensity")]
        public bool scaleWithIntensity = true;
        [Range(0.5f, 2f)] public float lightIntensityMult = 0.5f;
        [Range(0.5f, 3f)] public float normalIntensityMult = 1f;
        [Range(1f, 5f)] public float heavyIntensityMult = 1.5f;
        [Range(1f, 8f)] public float criticalIntensityMult = 2.5f;
        
        [Header("Limits")]
        [Range(0f, 50f), Tooltip("Maximum vertical force that can be applied")]
        public float maxVerticalForce = 15f;
        [Range(0f, 10f), Tooltip("Maximum upward velocity a bey can have from impacts")]
        public float maxUpwardVelocity = 8f;
        
        [Header("Randomness")]
        [Tooltip("Add random variation to vertical force")]
        public bool enableRandomVariation = true;
        [Range(0f, 0.5f), Tooltip("Random variation range (0-50%)")]
        public float randomVariation = 0.15f;
    }

    [Serializable]
    public class AdvancedPhysicsSettings
    {
        [Header("Bounce")]
        [Tooltip("Apply additional bounce on impact")]
        public bool enableBounce = true;
        [Range(0f, 1f)] public float bounceCoefficient = 0.3f;
        
        [Header("Momentum Conservation")]
        [Tooltip("How much momentum is conserved (1 = elastic, 0 = inelastic)")]
        [Range(0f, 1f)] public float elasticity = 0.7f;
        
        [Header("Knockback Scaling")]
        public AnimationCurve knockbackCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Range(0f, 2f)] public float knockbackScaleMultiplier = 1f;
    }

    [Serializable]
    public class ImpactEvent
    {
        public float timestamp;
        public Vector3 position;
        public float force;
        public ImpactIntensity intensity;
        public bool wasCritical;
        public bool wasGlancing;
        public int comboCount;
    }

    #endregion

    #region Serialized Fields

    [Header("═══ IMPACT PROFILES ═══")]
    [SerializeField] private int activeProfileIndex = 0;
    [SerializeField] private List<ImpactProfile> impactProfiles = new List<ImpactProfile>
    {
        new ImpactProfile { profileName = "Default" },
        new ImpactProfile { profileName = "Aggressive", baseForce = 15f, spinInfluence = 0.8f },
        new ImpactProfile { profileName = "Defensive", baseForce = 8f, resistanceReduction = 0.1f }
    };

    [Header("═══ CORE SETTINGS ═══")]
    [SerializeField, Range(1f, 100f)] private float minimumForce = 1f;
    [SerializeField, Range(1f, 9999f)] private float maximumForce = 50f;
    [SerializeField, Range(1f, 100f)] private float forceMultiplier = 1f;
    [SerializeField, Range(0.001f, 3f)] private float damageMultiplier = 1f;
    [SerializeField, Range(0.01f, 1f)] private float impactCooldownDuration = 0.2f;

    [Header("═══ RANDOMNESS ═══")]
    [SerializeField] private RandomnessSettings randomness = new RandomnessSettings();

    [Header("═══ COMBO SYSTEM ═══")]
    [SerializeField] private ComboSettings combo = new ComboSettings();

    [Header("═══ EFFECTS ═══")]
    [SerializeField] private EffectsSettings effects = new EffectsSettings();

    [Header("═══ VERTICAL IMPACT ═══")]
    [SerializeField] private VerticalImpactSettings verticalImpact = new VerticalImpactSettings();

    [Header("═══ ADVANCED PHYSICS ═══")]
    [SerializeField] private AdvancedPhysicsSettings physics = new AdvancedPhysicsSettings();

    [Header("═══ DEBUG ═══")]
    [SerializeField] private bool debugMode = false;
    [SerializeField] private bool logImpactDetails = false;
    [SerializeField] private int maxEventHistory = 50;

    #endregion

    #region Runtime State

    private bool hasImpact = false;
    private int currentCombo = 0;
    private float lastImpactTime = 0f;
    private float currentPitch = 1f;
    
    // Statistics
    private int totalImpacts = 0;
    private int criticalHits = 0;
    private int glancingBlows = 0;
    private int maxComboAchieved = 0;
    private float totalDamageDealt = 0f;
    private List<ImpactEvent> impactHistory = new List<ImpactEvent>();

    // Public accessors for editor
    public int TotalImpacts => totalImpacts;
    public int CriticalHits => criticalHits;
    public int GlancingBlows => glancingBlows;
    public int MaxComboAchieved => maxComboAchieved;
    public float TotalDamageDealt => totalDamageDealt;
    public int CurrentCombo => currentCombo;
    public List<ImpactEvent> ImpactHistory => impactHistory;
    public ImpactProfile ActiveProfile => impactProfiles.Count > activeProfileIndex ? impactProfiles[activeProfileIndex] : null;
    public List<ImpactProfile> Profiles => impactProfiles;
    public int ActiveProfileIndex { get => activeProfileIndex; set => activeProfileIndex = Mathf.Clamp(value, 0, impactProfiles.Count - 1); }
    public RandomnessSettings Randomness => randomness;
    public ComboSettings Combo => combo;
    public EffectsSettings Effects => effects;
    public VerticalImpactSettings VerticalImpact => verticalImpact;
    public AdvancedPhysicsSettings Physics => physics;

    #endregion

    #region Unity Callbacks

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        // Decay combo if time window exceeded
        if (combo.enableComboSystem && currentCombo > 0)
        {
            if (Time.time - lastImpactTime > combo.comboTimeWindow)
            {
                if (debugMode) Debug.Log($"[ImpactManager] Combo ended at {currentCombo}x");
                currentCombo = 0;
                currentPitch = effects.minPitch;
            }
        }
    }

    #endregion

    #region Public Methods

    public void CreateImpact(Vector3 position, List<BeyMovement> beyMovements)
    {
        if (hasImpact) return;
        if (beyMovements.Count != 2)
        {
            Debug.LogWarning("[ImpactManager] Expects exactly 2 BeyMovements for collision.");
            return;
        }

        hasImpact = true;
        totalImpacts++;

        BeyMovement bey1 = beyMovements[0];
        BeyMovement bey2 = beyMovements[1];

        Rigidbody rb1 = bey1.GetComponent<Rigidbody>();
        Rigidbody rb2 = bey2.GetComponent<Rigidbody>();

        if (rb1 == null || rb2 == null)
        {
            Debug.LogError("[ImpactManager] One or both Beys are missing Rigidbody components.");
            hasImpact = false;
            return;
        }

        // Update combo
        UpdateCombo();

        // Calculate impact direction with optional randomness
        Vector3 impactDirection = CalculateImpactDirection(rb1.position, rb2.position);

        // Calculate forces with all modifiers
        var (force1ToBey2, hitInfo1) = CalculateImpactForce(bey1, bey2);
        var (force2ToBey1, hitInfo2) = CalculateImpactForce(bey2, bey1);

        // Apply forces with physics settings
        ApplyImpactForces(rb1, rb2, impactDirection, force1ToBey2, force2ToBey1);

        // Determine impact intensity
        float maxForce = Mathf.Max(force1ToBey2, force2ToBey1);
        ImpactIntensity verticalIntensity = DetermineIntensity(maxForce);

        // Apply vertical impact force
        ApplyVerticalImpact(rb1, rb2, bey1, bey2, force2ToBey1, force1ToBey2, verticalIntensity);

        // Transfer spin
        TransferSpin(bey1, bey2);

        ImpactIntensity intensity = verticalIntensity;

        // Apply effects based on intensity
        ApplyEffects(bey1.transform, intensity, maxForce, hitInfo1.wasCritical || hitInfo2.wasCritical);

        // Record event
        // RecordImpactEvent(position, maxForce, intensity, hitInfo1.wasCritical || hitInfo2.wasCritical, 
        //                   hitInfo1.wasGlancing || hitInfo2.wasGlancing);

        if (logImpactDetails)
        {
            LogImpactDetails(position, force1ToBey2, force2ToBey1, intensity, hitInfo1, hitInfo2);
        }
        StartCoroutine(ImpactCooldown());
    }

    public void ResetStatistics()
    {
        totalImpacts = 0;
        criticalHits = 0;
        glancingBlows = 0;
        maxComboAchieved = 0;
        totalDamageDealt = 0f;
        currentCombo = 0;
        impactHistory.Clear();
    }

    public void AddProfile(ImpactProfile profile)
    {
        impactProfiles.Add(profile);
    }

    public void RemoveProfile(int index)
    {
        if (impactProfiles.Count > 1 && index >= 0 && index < impactProfiles.Count)
        {
            impactProfiles.RemoveAt(index);
            if (activeProfileIndex >= impactProfiles.Count)
                activeProfileIndex = impactProfiles.Count - 1;
        }
    }

    #endregion

    #region Material Integration Methods

    /// <summary>
    /// Gets the effective critical hit chance for a BeyMovement based on its material data
    /// </summary>
    public float GetEffectiveCriticalChance(BeyMovement bey)
    {
        if (!randomness.enableCriticalHits) return 0f;
        
        MaterialData materialData = bey?.GetAggregatedMaterialData();
        return materialData != null ? materialData.CriticalChance: 0f;
    }

    /// <summary>
    /// Gets the effective glancing blow chance for a BeyMovement based on its material data
    /// </summary>
    public float GetEffectiveGlanceChance(BeyMovement bey)
    {
        if (!randomness.enableGlancingBlows) return 0f;
        
        MaterialData materialData = bey?.GetAggregatedMaterialData();
        return materialData != null ? materialData.GlanceChance : 0f;
    }

    #endregion

    #region Private Methods

    private void UpdateCombo()
    {
        if (!combo.enableComboSystem) return;

        if (Time.time - lastImpactTime <= combo.comboTimeWindow)
        {
            currentCombo = Mathf.Min(currentCombo + 1, combo.maxComboCount);
            if (currentCombo > maxComboAchieved)
                maxComboAchieved = currentCombo;
        }
        else
        {
            currentCombo = 1;
        }

        lastImpactTime = Time.time;
        
        if (debugMode && currentCombo > 1)
            Debug.Log($"[ImpactManager] Combo: {currentCombo}x");
    }

    private Vector3 CalculateImpactDirection(Vector3 pos1, Vector3 pos2)
    {
        Vector3 baseDirection = (pos2 - pos1).normalized;

        if (randomness.enableDirectionRandomness && randomness.directionScatterAngle > 0f)
        {
            // Add random scatter to direction
            float scatterX = Random.Range(-randomness.directionScatterAngle, randomness.directionScatterAngle);
            float scatterY = Random.Range(-randomness.directionScatterAngle, randomness.directionScatterAngle);
            Quaternion scatter = Quaternion.Euler(scatterX, scatterY, 0f);
            baseDirection = scatter * baseDirection;
        }

        return baseDirection.normalized;
    }

    private (float force, HitInfo hitInfo) CalculateImpactForce(BeyMovement attacker, BeyMovement defender)
    {
        ImpactProfile profile = ActiveProfile ?? new ImpactProfile();
        HitInfo hitInfo = new HitInfo();
        hitInfo.attackerName = attacker.name;

        // Base impact force from profile
        float force = profile.baseForce;

        // Velocity contribution
        force += attacker.GetRigidbody.linearVelocity.magnitude * 2f;

        // Weight factor
        float weightFactor = 1f / (1f + attacker.getWeight * profile.massInfluence);
        force *= weightFactor;

        // Spin bonus
        float spinBonus = attacker.getCurrentSpin * profile.spinInfluence;
        force += spinBonus;

        // Combo bonus
        if (combo.enableComboSystem && currentCombo > 1)
        {
            force *= (1f + (currentCombo - 1) * combo.comboForceBonus);
        }

        // Apply randomness
        if (randomness.enableForceRandomness)
        {
            float variation = Random.Range(-randomness.forceVariation, randomness.forceVariation);
            force *= (1f + variation);
        }

        // Get material data for critical/glance calculations
        MaterialData attackerMaterialData = attacker.GetAggregatedMaterialData();
        float materialCriticalChance = attackerMaterialData != null ? attackerMaterialData.CriticalChance : 0f;
        float materialGlanceChance = attackerMaterialData != null ? attackerMaterialData.GlanceChance : 0f;

        // Check for critical hit using material data
        if (randomness.enableCriticalHits && Random.value < materialCriticalChance)
        {
            force *= randomness.criticalHitMultiplier;
            hitInfo.wasCritical = true;
            criticalHits++;
        }
        // Check for glancing blow using material data (only if not critical)
        else if (randomness.enableGlancingBlows && Random.value < materialGlanceChance)
        {
            force *= randomness.glancingBlowMultiplier;
            hitInfo.wasGlancing = true;
            glancingBlows++;
            if (debugMode) Debug.Log($"[ImpactManager] Glancing blow... ({attacker.getBeyName} - {materialGlanceChance:P2} chance)");
        }

        // Apply knockback curve
        float normalizedForce = Mathf.InverseLerp(minimumForce, maximumForce, force);
        float curveMultiplier = physics.knockbackCurve.Evaluate(normalizedForce);
        force *= curveMultiplier * physics.knockbackScaleMultiplier;

        // Clamp force
        force = Mathf.Clamp(force * forceMultiplier, minimumForce, maximumForce);

        // Calculate damage
        float damageForce = force;
        if (combo.enableComboSystem && currentCombo > 1)
        {
            damageForce *= (1f + (currentCombo - 1) * combo.comboDamageBonus);
        }

        // Resistance calculation
        float resist = Mathf.Max(0f, 51f - (defender.getCurrentResistance * profile.resistanceReduction));
        float finalDamage = damageForce * resist * damageMultiplier;
        
        if (hitInfo.wasCritical) finalDamage *= 1.5f; // Extra damage on crits
        if (hitInfo.wasGlancing) finalDamage *= 0.5f; // Reduced damage on glancing

        totalDamageDealt += finalDamage;

        // Apply damage
        float remainingShield = defender.TakeDamage(finalDamage);
        if (remainingShield < 0f)
        {
            SoundManager.PlaySound(SoundType.BeyShieldBreak, null, effects.baseVolume);
        }

        hitInfo.force = force;
        hitInfo.damage = finalDamage;
        return (force, hitInfo);
    }

    private void ApplyImpactForces(Rigidbody rb1, Rigidbody rb2, Vector3 direction, float force1, float force2)
    {
        // Apply elasticity
        float elasticForce1 = force1 * physics.elasticity;
        float elasticForce2 = force2 * physics.elasticity;

        rb1.linearVelocity += elasticForce2 * Time.fixedDeltaTime * -direction;
        rb2.linearVelocity += elasticForce1 * Time.fixedDeltaTime * direction;

        // Apply bounce if enabled
        if (physics.enableBounce)
        {
            Vector3 bounce1 = Vector3.Reflect(rb1.linearVelocity.normalized, direction) * physics.bounceCoefficient;
            Vector3 bounce2 = Vector3.Reflect(rb2.linearVelocity.normalized, -direction) * physics.bounceCoefficient;
            rb1.linearVelocity += bounce1;
            rb2.linearVelocity += bounce2;
        }
    }

    private void ApplyVerticalImpact(Rigidbody rb1, Rigidbody rb2, BeyMovement bey1, BeyMovement bey2, float forceOnBey1, float forceOnBey2, ImpactIntensity intensity)
    {
        if (!verticalImpact.enableVerticalImpact) return;
        
        float verticalForce1 = CalculateVerticalImpactForce(rb1, bey1, forceOnBey1, intensity);
        float verticalForce2 = CalculateVerticalImpactForce(rb2, bey2, forceOnBey2, intensity);
        
        // Clamp upward velocity so beys don't fly off
        ApplyClampedVerticalForce(rb1, verticalForce1);
        ApplyClampedVerticalForce(rb2, verticalForce2);
        
        if (debugMode && (verticalForce1 > 0f || verticalForce2 > 0f))
        {
            Debug.Log($"[ImpactManager] Vertical Impact - Bey1: {verticalForce1:F2}, Bey2: {verticalForce2:F2} ({intensity})");
        }
    }
    
    private float CalculateVerticalImpactForce(Rigidbody rb, BeyMovement bey, float horizontalForce, ImpactIntensity intensity)
    {
        // Start with base upward force
        float force = verticalImpact.baseUpwardForce;
        
        // Scale with horizontal impact force
        if (verticalImpact.scaleWithImpactForce)
        {
            force += horizontalForce * verticalImpact.impactForceToVerticalRatio;
        }
        
        // Scale with spin speed
        if (verticalImpact.scaleWithSpin && bey != null)
        {
            force += bey.getCurrentSpin * verticalImpact.spinToVerticalRatio;
        }
        
        // Apply intensity multiplier
        if (verticalImpact.scaleWithIntensity)
        {
            float intensityMult = intensity switch
            {
                ImpactIntensity.Light => verticalImpact.lightIntensityMult,
                ImpactIntensity.Normal => verticalImpact.normalIntensityMult,
                ImpactIntensity.Heavy => verticalImpact.heavyIntensityMult,
                ImpactIntensity.Critical => verticalImpact.criticalIntensityMult,
                _ => 1f
            };
            force *= intensityMult;
        }
        
        // Apply legacy vertical boost factor from profile
        ImpactProfile profile = ActiveProfile ?? new ImpactProfile();
        if (rb.linearVelocity.y < 0)
        {
            force += Mathf.Abs(rb.linearVelocity.y) * profile.verticalBoostFactor;
        }
        
        // Apply random variation
        if (verticalImpact.enableRandomVariation)
        {
            float variation = Random.Range(-verticalImpact.randomVariation, verticalImpact.randomVariation);
            force *= (1f + variation);
        }
        
        // Clamp to max vertical force
        return Mathf.Clamp(force, 0f, verticalImpact.maxVerticalForce);
    }
    
    private void ApplyClampedVerticalForce(Rigidbody rb, float verticalForce)
    {
        if (verticalForce <= 0f) return;
        
        float currentUpVelocity = rb.linearVelocity.y;
        float newUpVelocity = currentUpVelocity + verticalForce;
        
        // Clamp so we don't exceed max upward velocity
        newUpVelocity = Mathf.Min(newUpVelocity, verticalImpact.maxUpwardVelocity);
        
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, newUpVelocity, rb.linearVelocity.z);
    }

    private void TransferSpin(BeyMovement bey1, BeyMovement bey2)
    {
        float spinTransfer1 = bey1.getCurrentSpin * bey1.getSpinTransferRatio;
        float spinTransfer2 = bey2.getCurrentSpin * bey2.getSpinTransferRatio;

        bey1.AddSpin(spinTransfer1);
        bey2.AddSpin(spinTransfer2);
    }

    private ImpactIntensity DetermineIntensity(float force)
    {
        if (force >= effects.heavyThreshold) return ImpactIntensity.Critical;
        if (force >= effects.normalThreshold) return ImpactIntensity.Heavy;
        if (force >= effects.lightThreshold) return ImpactIntensity.Normal;
        return ImpactIntensity.Light;
    }

    private void ApplyEffects(Transform epicenter, ImpactIntensity intensity, float force, bool wasCritical)
    {
        // Freeze frame
        if (effects.enableFreezeFrame)
        {
            float freezeDuration = effects.freezeFrameDuration;
            if (wasCritical) freezeDuration *= 1.5f;
            if (intensity == ImpactIntensity.Critical) freezeDuration *= 1.3f;
            AdvancedCameraController.Instance.FreezeFrame(freezeDuration);
            // CameraController.Instance.FreezeFrame(freezeDuration);
        }

        // Screen shake
        if (effects.enableScreenShake)
        {
            ShakeProfile shakeProfile = intensity switch
            {
                ImpactIntensity.Light => ShakeProfile.Light,
                ImpactIntensity.Normal => ShakeProfile.Medium,
                ImpactIntensity.Heavy => ShakeProfile.Heavy,
                ImpactIntensity.Critical => ShakeProfile.Explosive,
                _ => ShakeProfile.Medium
            };

            // Use profile-based shake for consistency with the new camera system
            AdvancedCameraController.Instance.Shake(shakeProfile);
        }

        // Particles
        if (effects.enableParticles)
        {
            switch(intensity)
            {
                case ImpactIntensity.Light:
                    ParticleEffectManager.Instance.PlayEffect(epicenter.position, ParticleEffectType.LightImpact);
                    break;
                case ImpactIntensity.Normal:
                    ParticleEffectManager.Instance.PlayEffect(epicenter.position, ParticleEffectType.MediumImpact);
                    break;
                case ImpactIntensity.Heavy:
                    ParticleEffectManager.Instance.PlayEffect(epicenter.position, ParticleEffectType.HeavyImpact);
                    break;
                case ImpactIntensity.Critical:
                    ParticleEffectManager.Instance.PlayEffect(epicenter.position, ParticleEffectType.ExplosiveImpact);
                    break;
            }
        }

        // Audio
        if (effects.enableImpactSound)
        {
            // Calculate pitch with randomness and combo
            float pitch = Random.Range(effects.minPitch, effects.maxPitch);
            
            if (combo.enableComboPitchEscalation && currentCombo > 1)
            {
                currentPitch = Mathf.Min(currentPitch + combo.comboPitchIncrease, effects.maxPitch);
                pitch = currentPitch;
            }

            float volume = effects.baseVolume;
            if (wasCritical) volume = Mathf.Min(1f, volume * 1.3f);
            
            SoundManager.PlaySound(SoundType.BeyHit, null, volume, pitch);
        }
    }

    private void RecordImpactEvent(Vector3 position, float force, ImpactIntensity intensity, bool wasCritical, bool wasGlancing)
    {
        var impactEvent = new ImpactEvent
        {
            timestamp = Time.time,
            position = position,
            force = force,
            intensity = intensity,
            wasCritical = wasCritical,
            wasGlancing = wasGlancing,
            comboCount = currentCombo
        };

        impactHistory.Add(impactEvent);
        
        // Trim history if too long
        while (impactHistory.Count > maxEventHistory)
        {
            impactHistory.RemoveAt(0);
        }
    }

    private void LogImpactDetails(Vector3 position, float force1, float force2, ImpactIntensity intensity, HitInfo hit1, HitInfo hit2)
    {
        string specialText = string.Empty;
        
        // Check for glancing blows first
        if (hit1.wasGlancing)
        {
            specialText = $"#wavy#{hit1.attackerName} [GLANCING]#/wavy# ";
        }
        else if (hit2.wasGlancing)
        {
            specialText = $"#wavy#{hit2.attackerName} [GLANCING]#/wavy# ";
        }
        
        // Check for critical hits (can override glancing display)
        if (hit1.wasCritical)
        {
            specialText = $"#shake#{hit1.attackerName} CRITICAL! {hit1.damage:F2} dmg#/shake# ";
        }
        else if (hit2.wasCritical)
        {
            specialText = $"#shake#{hit2.attackerName} CRITICAL! {hit2.damage:F2} dmg#/shake# ";
        }
        
        // Build the complete message with intensity-based effects
        string intensityText = intensity switch
        {
            ImpactIntensity.Critical => $"#pulse#CRITICAL IMPACT#/pulse#",
            ImpactIntensity.Heavy => $"#wavy#HEAVY IMPACT#/wavy#",
            ImpactIntensity.Normal => "NORMAL IMPACT",
            _ => "light impact"
        };
        
        string message = $"{specialText}[{intensityText}] - combo: {currentCombo}x";
        
        InGameLogger.Instance.Log(message);
    }

    private IEnumerator ImpactCooldown()
    {
        yield return new WaitForSeconds(impactCooldownDuration);
        hasImpact = false;
    }

    private struct HitInfo
    {
        public string attackerName;
        public bool wasCritical;
        public bool wasGlancing;
        public float force;
        public float damage;
    }

    #endregion
}

#if UNITY_EDITOR
[CustomEditor(typeof(ImpactManager))]
public class ImpactManagerEditor : Editor
{
    private ImpactManager manager;
    
    // Foldout states
    private bool showProfiles = true;
    private bool showCoreSettings = true;
    private bool showRandomness = true;
    private bool showCombo = true;
    private bool showEffects = true;
    private bool showVerticalImpact = true;
    private bool showPhysics = true;
    private bool showDebug = true;
    private bool showStatistics = false;
    private bool showHistory = false;
    private bool showTestingTools = false;
    
    // Styles
    private GUIStyle headerStyle;
    private GUIStyle boxStyle;
    private GUIStyle statsLabelStyle;
    private GUIStyle criticalStyle;
    
    // Colors
    private readonly Color profileColor = new Color(0.4f, 0.7f, 1f);
    private readonly Color randomnessColor = new Color(0.9f, 0.5f, 0.9f);
    private readonly Color comboColor = new Color(1f, 0.8f, 0.2f);
    private readonly Color effectsColor = new Color(0.5f, 1f, 0.5f);
    private readonly Color physicsColor = new Color(1f, 0.5f, 0.3f);
    private readonly Color statsColor = new Color(0.3f, 0.9f, 0.9f);
    
    private Vector2 historyScrollPos;

    private void OnEnable()
    {
        manager = (ImpactManager)target;
    }

    private void InitStyles()
    {
        if (headerStyle == null)
        {
            headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
        }
        
        if (boxStyle == null)
        {
            boxStyle = new GUIStyle("box")
            {
                padding = new RectOffset(10, 10, 10, 10),
                margin = new RectOffset(0, 0, 5, 5)
            };
        }

        if (statsLabelStyle == null)
        {
            statsLabelStyle = new GUIStyle(EditorStyles.label)
            {
                fontSize = 11,
                richText = true
            };
        }

        if (criticalStyle == null)
        {
            criticalStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter
            };
            criticalStyle.normal.textColor = Color.yellow;
        }
    }

    public override void OnInspectorGUI()
    {
        InitStyles();
        serializedObject.Update();

        drawHeader();
        EditorGUILayout.Space(5);

        // Profile Section
        DrawProfileSection();
        EditorGUILayout.Space(5);

        // Core Settings
        DrawCoreSettingsSection();
        EditorGUILayout.Space(5);

        // Randomness
        DrawRandomnessSection();
        EditorGUILayout.Space(5);

        // Combo
        DrawComboSection();
        EditorGUILayout.Space(5);

        // Effects
        DrawEffectsSection();
        EditorGUILayout.Space(5);

        // Vertical Impact
        DrawVerticalImpactSection();
        EditorGUILayout.Space(5);

        // Physics
        DrawPhysicsSection();
        EditorGUILayout.Space(5);

        // Debug & Statistics
        DrawDebugSection();
        EditorGUILayout.Space(5);

        // Testing Tools
        DrawTestingSection();

        serializedObject.ApplyModifiedProperties();
    }

    private void drawHeader()
    {
        EditorGUILayout.BeginVertical(boxStyle);
        
        GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = new Color(1f, 0.6f, 0.2f);
        
        EditorGUILayout.LabelField("⚡ IMPACT MANAGER ⚡", titleStyle);
        
        EditorGUILayout.Space(5);
        
        // Quick stats bar
        if (Application.isPlaying && manager != null)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            
            GUIStyle quickStatStyle = new GUIStyle(EditorStyles.miniLabel) { richText = true };
            EditorGUILayout.LabelField($"<color=#88ff88>Impacts: {manager.TotalImpacts}</color>", quickStatStyle, GUILayout.Width(80));
            EditorGUILayout.LabelField($"<color=#ffff44>Combo: {manager.CurrentCombo}x</color>", quickStatStyle, GUILayout.Width(70));
            EditorGUILayout.LabelField($"<color=#ff8888>Crits: {manager.CriticalHits}</color>", quickStatStyle, GUILayout.Width(60));
            
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawProfileSection()
    {
        DrawSectionHeader("🎯 IMPACT PROFILES", ref showProfiles, profileColor);
        
        if (showProfiles)
        {
            EditorGUILayout.BeginVertical(boxStyle);
            
            var profiles = manager.Profiles;
            var profileNames = new string[profiles.Count];
            for (int i = 0; i < profiles.Count; i++)
                profileNames[i] = profiles[i].profileName;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Active Profile:", GUILayout.Width(100));
            
            int newIndex = EditorGUILayout.Popup(manager.ActiveProfileIndex, profileNames);
            if (newIndex != manager.ActiveProfileIndex)
            {
                Undo.RecordObject(manager, "Change Active Profile");
                manager.ActiveProfileIndex = newIndex;
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            // Profile details
            var activeProfile = manager.ActiveProfile;
            if (activeProfile != null)
            {
                EditorGUI.BeginChangeCheck();
                
                EditorGUILayout.BeginVertical("helpbox");
                activeProfile.profileName = EditorGUILayout.TextField("Name", activeProfile.profileName);
                activeProfile.baseForce = EditorGUILayout.Slider("Base Force", activeProfile.baseForce, 0f, 100f);
                activeProfile.spinInfluence = EditorGUILayout.Slider("Spin Influence", activeProfile.spinInfluence, 0f, 2f);
                activeProfile.massInfluence = EditorGUILayout.Slider("Mass Influence", activeProfile.massInfluence, 0f, 1f);
                activeProfile.resistanceReduction = EditorGUILayout.Slider("Resistance Reduction", activeProfile.resistanceReduction, 0f, 1f);
                activeProfile.verticalBoostFactor = EditorGUILayout.Slider("Vertical Boost", activeProfile.verticalBoostFactor, 0f, 0.5f);
                EditorGUILayout.EndVertical();

                if (EditorGUI.EndChangeCheck())
                {
                    EditorUtility.SetDirty(manager);
                }
            }

            EditorGUILayout.Space(5);
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("➕ Add Profile", GUILayout.Height(25)))
            {
                Undo.RecordObject(manager, "Add Impact Profile");
                manager.AddProfile(new ImpactManager.ImpactProfile { profileName = "New Profile" });
            }
            
            EditorGUI.BeginDisabledGroup(profiles.Count <= 1);
            if (GUILayout.Button("🗑️ Remove Current", GUILayout.Height(25)))
            {
                Undo.RecordObject(manager, "Remove Impact Profile");
                manager.RemoveProfile(manager.ActiveProfileIndex);
            }
            EditorGUI.EndDisabledGroup();
            
            if (GUILayout.Button("📋 Duplicate", GUILayout.Height(25)))
            {
                Undo.RecordObject(manager, "Duplicate Impact Profile");
                manager.AddProfile(activeProfile.Clone());
            }
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.EndVertical();
        }
    }

    private void DrawCoreSettingsSection()
    {
        DrawSectionHeader("⚙️ CORE SETTINGS", ref showCoreSettings, Color.white);
        
        if (showCoreSettings)
        {
            EditorGUILayout.BeginVertical(boxStyle);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("minimumForce"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("maximumForce"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("forceMultiplier"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("damageMultiplier"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("impactCooldownDuration"));
            EditorGUILayout.EndVertical();
        }
    }

    private void DrawRandomnessSection()
    {
        DrawSectionHeader("🎲 RANDOMNESS", ref showRandomness, randomnessColor);
        
        if (showRandomness)
        {
            EditorGUILayout.BeginVertical(boxStyle);
            
            var randomness = serializedObject.FindProperty("randomness");
            
            // Force Randomness
            EditorGUILayout.LabelField("Force Variation", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(randomness.FindPropertyRelative("enableForceRandomness"), new GUIContent("Enable"));
            if (manager.Randomness.enableForceRandomness)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(randomness.FindPropertyRelative("forceVariation"), new GUIContent("Variation %"));
                DrawVariationPreview(manager.Randomness.forceVariation);
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.Space(5);
            
            // Direction Randomness
            EditorGUILayout.LabelField("Direction Scatter", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(randomness.FindPropertyRelative("enableDirectionRandomness"), new GUIContent("Enable"));
            if (manager.Randomness.enableDirectionRandomness)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(randomness.FindPropertyRelative("directionScatterAngle"), new GUIContent("Scatter Angle"));
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.Space(5);
            
            // Critical Hits
            EditorGUILayout.LabelField("💥 Critical Hits", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(randomness.FindPropertyRelative("enableCriticalHits"), new GUIContent("Enable"));
            if (manager.Randomness.enableCriticalHits)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(randomness.FindPropertyRelative("criticalHitChance"), new GUIContent("Chance"));
                EditorGUILayout.PropertyField(randomness.FindPropertyRelative("criticalHitMultiplier"), new GUIContent("Multiplier"));
                DrawChanceBar(manager.Randomness.criticalHitChance, Color.yellow, "Crit Chance");
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.Space(5);
            
            // Glancing Blows
            EditorGUILayout.LabelField("↘️ Glancing Blows", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(randomness.FindPropertyRelative("enableGlancingBlows"), new GUIContent("Enable"));
            if (manager.Randomness.enableGlancingBlows)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(randomness.FindPropertyRelative("glancingBlowChance"), new GUIContent("Chance"));
                EditorGUILayout.PropertyField(randomness.FindPropertyRelative("glancingBlowMultiplier"), new GUIContent("Multiplier"));
                DrawChanceBar(manager.Randomness.glancingBlowChance, Color.gray, "Glance Chance");
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.EndVertical();
        }
    }

    private void DrawComboSection()
    {
        DrawSectionHeader("🔥 COMBO SYSTEM", ref showCombo, comboColor);
        
        if (showCombo)
        {
            EditorGUILayout.BeginVertical(boxStyle);
            
            var combo = serializedObject.FindProperty("combo");
            
            EditorGUILayout.PropertyField(combo.FindPropertyRelative("enableComboSystem"), new GUIContent("Enable Combo System"));
            
            if (manager.Combo.enableComboSystem)
            {
                EditorGUILayout.Space(5);
                EditorGUILayout.PropertyField(combo.FindPropertyRelative("comboTimeWindow"), new GUIContent("Time Window (s)"));
                EditorGUILayout.PropertyField(combo.FindPropertyRelative("maxComboCount"), new GUIContent("Max Combo"));
                EditorGUILayout.PropertyField(combo.FindPropertyRelative("comboForceBonus"), new GUIContent("Force Bonus/Level"));
                EditorGUILayout.PropertyField(combo.FindPropertyRelative("comboDamageBonus"), new GUIContent("Damage Bonus/Level"));
                
                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Combo Effects", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(combo.FindPropertyRelative("enableComboShakeEscalation"), new GUIContent("Shake Escalation"));
                if (manager.Combo.enableComboShakeEscalation)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(combo.FindPropertyRelative("comboShakeMultiplier"));
                    EditorGUI.indentLevel--;
                }
                
                EditorGUILayout.PropertyField(combo.FindPropertyRelative("enableComboPitchEscalation"), new GUIContent("Pitch Escalation"));
                if (manager.Combo.enableComboPitchEscalation)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(combo.FindPropertyRelative("comboPitchIncrease"));
                    EditorGUI.indentLevel--;
                }
                
                // Combo multiplier preview
                EditorGUILayout.Space(5);
                DrawComboPreview();
            }
            
            EditorGUILayout.EndVertical();
        }
    }

    private void DrawEffectsSection()
    {
        DrawSectionHeader("✨ EFFECTS", ref showEffects, effectsColor);
        
        if (showEffects)
        {
            EditorGUILayout.BeginVertical(boxStyle);
            
            var effects = serializedObject.FindProperty("effects");
            
            // Camera Effects
            EditorGUILayout.LabelField("📷 Camera", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(effects.FindPropertyRelative("enableFreezeFrame"));
            if (manager.Effects.enableFreezeFrame)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(effects.FindPropertyRelative("freezeFrameDuration"));
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.PropertyField(effects.FindPropertyRelative("enableScreenShake"));
            if (manager.Effects.enableScreenShake)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(effects.FindPropertyRelative("baseShakeDuration"));
                EditorGUILayout.PropertyField(effects.FindPropertyRelative("baseShakeMagnitude"));
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.Space(5);
            
            // Audio
            EditorGUILayout.LabelField("🔊 Audio", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(effects.FindPropertyRelative("enableImpactSound"));
            if (manager.Effects.enableImpactSound)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(effects.FindPropertyRelative("baseVolume"));
                EditorGUILayout.PropertyField(effects.FindPropertyRelative("minPitch"));
                EditorGUILayout.PropertyField(effects.FindPropertyRelative("maxPitch"));
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.Space(5);
            
            // Particles
            EditorGUILayout.LabelField("💫 Particles", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(effects.FindPropertyRelative("enableParticles"));
            if (manager.Effects.enableParticles)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(effects.FindPropertyRelative("scaleParticlesWithForce"));
                EditorGUILayout.PropertyField(effects.FindPropertyRelative("particleScaleMultiplier"));
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.Space(5);
            
            // Intensity Thresholds
            EditorGUILayout.LabelField("📊 Intensity Thresholds", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(effects.FindPropertyRelative("lightThreshold"));
            EditorGUILayout.PropertyField(effects.FindPropertyRelative("normalThreshold"));
            EditorGUILayout.PropertyField(effects.FindPropertyRelative("heavyThreshold"));
            
            DrawIntensityVisualizer();
            
            EditorGUILayout.EndVertical();
        }
    }

    private void DrawVerticalImpactSection()
    {
        DrawSectionHeader("🚀 VERTICAL IMPACT", ref showVerticalImpact, new Color(0.4f, 0.9f, 1f));
        
        if (showVerticalImpact)
        {
            EditorGUILayout.BeginVertical(boxStyle);
            
            var vi = serializedObject.FindProperty("verticalImpact");
            
            EditorGUILayout.PropertyField(vi.FindPropertyRelative("enableVerticalImpact"), new GUIContent("Enable Vertical Impact"));
            
            if (manager.VerticalImpact.enableVerticalImpact)
            {
                EditorGUILayout.Space(5);
                
                // Base Force
                EditorGUILayout.LabelField("⬆️ Base Upward Force", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(vi.FindPropertyRelative("baseUpwardForce"), new GUIContent("Base Force"));
                
                EditorGUILayout.Space(5);
                
                // Force Scaling
                EditorGUILayout.LabelField("📐 Force Scaling", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(vi.FindPropertyRelative("scaleWithImpactForce"), new GUIContent("Scale With Impact"));
                if (manager.VerticalImpact.scaleWithImpactForce)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(vi.FindPropertyRelative("impactForceToVerticalRatio"), new GUIContent("Impact → Vertical Ratio"));
                    EditorGUI.indentLevel--;
                }
                
                EditorGUILayout.PropertyField(vi.FindPropertyRelative("scaleWithSpin"), new GUIContent("Scale With Spin"));
                if (manager.VerticalImpact.scaleWithSpin)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(vi.FindPropertyRelative("spinToVerticalRatio"), new GUIContent("Spin → Vertical Ratio"));
                    EditorGUI.indentLevel--;
                }
                
                EditorGUILayout.Space(5);
                
                // Intensity Scaling
                EditorGUILayout.LabelField("💥 Intensity Multipliers", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(vi.FindPropertyRelative("scaleWithIntensity"), new GUIContent("Scale With Intensity"));
                if (manager.VerticalImpact.scaleWithIntensity)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(vi.FindPropertyRelative("lightIntensityMult"), new GUIContent("Light"));
                    EditorGUILayout.PropertyField(vi.FindPropertyRelative("normalIntensityMult"), new GUIContent("Normal"));
                    EditorGUILayout.PropertyField(vi.FindPropertyRelative("heavyIntensityMult"), new GUIContent("Heavy"));
                    EditorGUILayout.PropertyField(vi.FindPropertyRelative("criticalIntensityMult"), new GUIContent("Critical"));
                    DrawVerticalIntensityPreview();
                    EditorGUI.indentLevel--;
                }
                
                EditorGUILayout.Space(5);
                
                // Limits
                EditorGUILayout.LabelField("🔒 Limits", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(vi.FindPropertyRelative("maxVerticalForce"), new GUIContent("Max Vertical Force"));
                EditorGUILayout.PropertyField(vi.FindPropertyRelative("maxUpwardVelocity"), new GUIContent("Max Upward Velocity"));
                
                EditorGUILayout.Space(5);
                
                // Randomness
                EditorGUILayout.LabelField("🎲 Randomness", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(vi.FindPropertyRelative("enableRandomVariation"), new GUIContent("Enable Variation"));
                if (manager.VerticalImpact.enableRandomVariation)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(vi.FindPropertyRelative("randomVariation"), new GUIContent("Variation %"));
                    EditorGUI.indentLevel--;
                }
            }
            
            EditorGUILayout.EndVertical();
        }
    }

    private void DrawVerticalIntensityPreview()
    {
        EditorGUILayout.Space(3);
        Rect rect = EditorGUILayout.GetControlRect(false, 25);
        rect = EditorGUI.IndentedRect(rect);
        
        float totalWidth = rect.width;
        float segWidth = totalWidth / 4f;
        
        var vi = manager.VerticalImpact;
        float maxMult = Mathf.Max(vi.lightIntensityMult, vi.normalIntensityMult, vi.heavyIntensityMult, vi.criticalIntensityMult);
        
        // Light
        float lightH = (vi.lightIntensityMult / maxMult) * rect.height;
        EditorGUI.DrawRect(new Rect(rect.x, rect.y + rect.height - lightH, segWidth - 2, lightH), new Color(0.5f, 0.8f, 0.5f));
        GUI.Label(new Rect(rect.x, rect.y + 4, segWidth, 14), $"{vi.lightIntensityMult:F1}x", EditorStyles.centeredGreyMiniLabel);
        
        // Normal
        float normalH = (vi.normalIntensityMult / maxMult) * rect.height;
        EditorGUI.DrawRect(new Rect(rect.x + segWidth, rect.y + rect.height - normalH, segWidth - 2, normalH), new Color(0.8f, 0.8f, 0.3f));
        GUI.Label(new Rect(rect.x + segWidth, rect.y + 4, segWidth, 14), $"{vi.normalIntensityMult:F1}x", EditorStyles.centeredGreyMiniLabel);
        
        // Heavy
        float heavyH = (vi.heavyIntensityMult / maxMult) * rect.height;
        EditorGUI.DrawRect(new Rect(rect.x + segWidth * 2, rect.y + rect.height - heavyH, segWidth - 2, heavyH), new Color(1f, 0.6f, 0.3f));
        GUI.Label(new Rect(rect.x + segWidth * 2, rect.y + 4, segWidth, 14), $"{vi.heavyIntensityMult:F1}x", EditorStyles.centeredGreyMiniLabel);
        
        // Critical
        float critH = (vi.criticalIntensityMult / maxMult) * rect.height;
        EditorGUI.DrawRect(new Rect(rect.x + segWidth * 3, rect.y + rect.height - critH, segWidth - 2, critH), new Color(1f, 0.3f, 0.3f));
        GUI.Label(new Rect(rect.x + segWidth * 3, rect.y + 4, segWidth, 14), $"{vi.criticalIntensityMult:F1}x", EditorStyles.centeredGreyMiniLabel);
    }

    private void DrawPhysicsSection()
    {
        DrawSectionHeader("🎱 ADVANCED PHYSICS", ref showPhysics, physicsColor);
        
        if (showPhysics)
        {
            EditorGUILayout.BeginVertical(boxStyle);
            
            var physics = serializedObject.FindProperty("physics");
            
            EditorGUILayout.Space(5);
            
            // Bounce
            EditorGUILayout.LabelField("⚾ Bounce", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(physics.FindPropertyRelative("enableBounce"));
            if (manager.Physics.enableBounce)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(physics.FindPropertyRelative("bounceCoefficient"));
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.Space(5);
            
            // Elasticity
            EditorGUILayout.LabelField("🧲 Momentum Conservation", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(physics.FindPropertyRelative("elasticity"), new GUIContent("Elasticity (0=Inelastic, 1=Elastic)"));
            
            EditorGUILayout.Space(5);
            
            // Knockback Curve
            EditorGUILayout.LabelField("📈 Knockback Scaling", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(physics.FindPropertyRelative("knockbackCurve"), new GUIContent("Force Curve"));
            EditorGUILayout.PropertyField(physics.FindPropertyRelative("knockbackScaleMultiplier"));
            
            EditorGUILayout.EndVertical();
        }
    }

    private void DrawDebugSection()
    {
        DrawSectionHeader("🐛 DEBUG & STATISTICS", ref showDebug, statsColor);
        
        if (showDebug)
        {
            EditorGUILayout.BeginVertical(boxStyle);
            
            EditorGUILayout.PropertyField(serializedObject.FindProperty("debugMode"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("logImpactDetails"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("maxEventHistory"));
            
            EditorGUILayout.Space(10);
            
            // Statistics
            showStatistics = EditorGUILayout.Foldout(showStatistics, "📊 Live Statistics", true);
            if (showStatistics && Application.isPlaying)
            {
                EditorGUILayout.BeginVertical("helpbox");
                
                EditorGUILayout.LabelField($"Total Impacts: <color=#88ff88>{manager.TotalImpacts}</color>", statsLabelStyle);
                EditorGUILayout.LabelField($"Critical Hits: <color=#ffff44>{manager.CriticalHits}</color> ({(manager.TotalImpacts > 0 ? (manager.CriticalHits * 100f / manager.TotalImpacts).ToString("F1") : "0")}%)", statsLabelStyle);
                EditorGUILayout.LabelField($"Glancing Blows: <color=#888888>{manager.GlancingBlows}</color> ({(manager.TotalImpacts > 0 ? (manager.GlancingBlows * 100f / manager.TotalImpacts).ToString("F1") : "0")}%)", statsLabelStyle);
                EditorGUILayout.LabelField($"Current Combo: <color=#ff8844>{manager.CurrentCombo}x</color>", statsLabelStyle);
                EditorGUILayout.LabelField($"Max Combo: <color=#ff4444>{manager.MaxComboAchieved}x</color>", statsLabelStyle);
                EditorGUILayout.LabelField($"Total Damage: <color=#ff6666>{manager.TotalDamageDealt:F0}</color>", statsLabelStyle);
                
                EditorGUILayout.Space(5);
                
                if (GUILayout.Button("Reset Statistics", GUILayout.Height(25)))
                {
                    manager.ResetStatistics();
                }
                
                EditorGUILayout.EndVertical();
            }
            else if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Statistics available during Play Mode", MessageType.Info);
            }
            
            // Impact History
            showHistory = EditorGUILayout.Foldout(showHistory, "📜 Impact History", true);
            if (showHistory && Application.isPlaying && manager.ImpactHistory.Count > 0)
            {
                EditorGUILayout.BeginVertical("helpbox");
                
                historyScrollPos = EditorGUILayout.BeginScrollView(historyScrollPos, GUILayout.MaxHeight(150));
                
                for (int i = manager.ImpactHistory.Count - 1; i >= Mathf.Max(0, manager.ImpactHistory.Count - 10); i--)
                {
                    var evt = manager.ImpactHistory[i];
                    string critMark = evt.wasCritical ? " 💥" : "";
                    string glanceMark = evt.wasGlancing ? " ↘️" : "";
                    string comboMark = evt.comboCount > 1 ? $" ({evt.comboCount}x)" : "";
                    
                    EditorGUILayout.LabelField($"[{evt.timestamp:F2}s] {evt.intensity}{critMark}{glanceMark}{comboMark} - Force: {evt.force:F1}", EditorStyles.miniLabel);
                }
                
                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
            }
            
            EditorGUILayout.EndVertical();
        }
    }

    private void DrawTestingSection()
    {
        DrawSectionHeader("🧪 TESTING TOOLS", ref showTestingTools, new Color(0.8f, 0.6f, 1f));
        
        if (showTestingTools)
        {
            EditorGUILayout.BeginVertical(boxStyle);
            
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Testing tools available during Play Mode", MessageType.Info);
            }
            else
            {
                EditorGUILayout.LabelField("Simulate Impacts", EditorStyles.boldLabel);
                
                EditorGUILayout.BeginHorizontal();
                
                if (GUILayout.Button("Simulate 10 Impacts", GUILayout.Height(30)))
                {
                    for (int i = 0; i < 10; i++)
                    {
                        SimulateRandomImpact();
                    }
                }
                
                if (GUILayout.Button("Simulate 100 Impacts", GUILayout.Height(30)))
                {
                    for (int i = 0; i < 100; i++)
                    {
                        SimulateRandomImpact();
                    }
                }
                
                EditorGUILayout.EndHorizontal();
                
                EditorGUILayout.Space(5);
                
                // Randomness distribution test
                if (GUILayout.Button("🎲 Test Randomness Distribution (1000 samples)", GUILayout.Height(30)))
                {
                    TestRandomnessDistribution();
                }
            }
            
            EditorGUILayout.EndVertical();
        }
    }

    private void SimulateRandomImpact()
    {
        // This simulates impact statistics without actual GameObjects
        // Just for testing purposes
        manager.GetType().GetField("totalImpacts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(manager, manager.TotalImpacts + 1);
        
        if (manager.Randomness.enableCriticalHits && UnityEngine.Random.value < manager.Randomness.criticalHitChance)
        {
            manager.GetType().GetField("criticalHits", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(manager, manager.CriticalHits + 1);
        }
        else if (manager.Randomness.enableGlancingBlows && UnityEngine.Random.value < manager.Randomness.glancingBlowChance)
        {
            manager.GetType().GetField("glancingBlows", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(manager, manager.GlancingBlows + 1);
        }
    }

    private void TestRandomnessDistribution()
    {
        // int samples = 1000;
        // int crits = 0;
        // int glances = 0;
        // float totalVariation = 0f;
        
        // // Find a BeyMovement in the scene to test with
        // BeyMovement testBey = FindObjectOfType<BeyMovement>();
        // float critChance = testBey != null ? GetEffectiveCriticalChance(testBey) : manager.Randomness.criticalHitChance;
        // float glanceChance = testBey != null ? GetEffectiveGlanceChance(testBey) : manager.Randomness.glancingBlowChance;
        
        // for (int i = 0; i < samples; i++)
        // {
        //     if (manager.Randomness.enableCriticalHits && UnityEngine.Random.value < critChance)
        //         crits++;
        //     else if (manager.Randomness.enableGlancingBlows && UnityEngine.Random.value < glanceChance)
        //         glances++;
            
        //     if (manager.Randomness.enableForceRandomness)
        //         totalVariation += Mathf.Abs(UnityEngine.Random.Range(-manager.Randomness.forceVariation, manager.Randomness.forceVariation));
        // }
        
        // string testBeyName = testBey != null ? testBey.getBeyName : "Default Values";
        // Debug.Log($"[ImpactManager Test] {samples} samples ({testBeyName}):\n" +
        //           $"  Critical Hits: {crits} ({crits * 100f / samples:F1}% - Expected: {critChance * 100:F1}%)\n" +
        //           $"  Glancing Blows: {glances} ({glances * 100f / samples:F1}% - Expected: {glanceChance * 100:F1}%)\n" +
        //           $"  Normal Hits: {samples - crits - glances} ({(samples - crits - glances) * 100f / samples:F1}%)\n" +
        //           $"  Avg Force Variation: {totalVariation / samples * 100:F2}%");
    }

    #region Helper Methods

    private void DrawSectionHeader(string title, ref bool foldout, Color color)
    {
        Rect rect = EditorGUILayout.GetControlRect(false, 24);
        
        // Background
        Color bgColor = color * 0.3f;
        bgColor.a = 0.5f;
        EditorGUI.DrawRect(rect, bgColor);
        
        // Border
        Color borderColor = color * 0.8f;
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, 3, rect.height), borderColor);
        
        // Foldout
        Rect foldoutRect = new Rect(rect.x + 5, rect.y + 2, rect.width - 10, rect.height - 4);
        foldout = EditorGUI.Foldout(foldoutRect, foldout, title, true, headerStyle);
    }

    private void DrawVariationPreview(float variation)
    {
        Rect rect = EditorGUILayout.GetControlRect(false, 20);
        rect = EditorGUI.IndentedRect(rect);
        
        float baseWidth = rect.width * 0.6f;
        float variationWidth = baseWidth * variation;
        
        // Base bar
        EditorGUI.DrawRect(new Rect(rect.x + (rect.width - baseWidth) / 2, rect.y + 5, baseWidth, 10), new Color(0.3f, 0.6f, 1f));
        
        // Variation range
        EditorGUI.DrawRect(new Rect(rect.x + (rect.width - baseWidth) / 2 - variationWidth / 2, rect.y + 5, variationWidth / 2, 10), new Color(1f, 0.5f, 0.5f, 0.5f));
        EditorGUI.DrawRect(new Rect(rect.x + (rect.width + baseWidth) / 2, rect.y + 5, variationWidth / 2, 10), new Color(0.5f, 1f, 0.5f, 0.5f));
    }

    private void DrawChanceBar(float chance, Color color, string label)
    {
        Rect rect = EditorGUILayout.GetControlRect(false, 20);
        rect = EditorGUI.IndentedRect(rect);
        
        // Background
        EditorGUI.DrawRect(rect, new Color(0.2f, 0.2f, 0.2f));
        
        // Fill
        Rect fillRect = new Rect(rect.x, rect.y, rect.width * chance, rect.height);
        EditorGUI.DrawRect(fillRect, color);
        
        // Label
        GUI.Label(rect, $"  {label}: {chance * 100:F1}%", EditorStyles.miniLabel);
    }

    private void DrawComboPreview()
    {
        EditorGUILayout.LabelField("Combo Multiplier Preview:", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        for (int i = 1; i <= Mathf.Min(5, manager.Combo.maxComboCount); i++)
        {
            float forceBonus = 1f + (i - 1) * manager.Combo.comboForceBonus;
            float damageBonus = 1f + (i - 1) * manager.Combo.comboDamageBonus;
            
            EditorGUILayout.BeginVertical("helpbox", GUILayout.Width(60));
            EditorGUILayout.LabelField($"{i}x", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"F: {forceBonus:F2}x", EditorStyles.miniLabel);
            EditorGUILayout.LabelField($"D: {damageBonus:F2}x", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }
        
        if (manager.Combo.maxComboCount > 5)
        {
            EditorGUILayout.LabelField($"... up to {manager.Combo.maxComboCount}x", EditorStyles.miniLabel);
        }
        
        EditorGUILayout.EndHorizontal();
    }

    private void DrawIntensityVisualizer()
    {
        EditorGUILayout.Space(5);
        Rect rect = EditorGUILayout.GetControlRect(false, 30);
        
        float totalWidth = rect.width;
        float lightW = manager.Effects.lightThreshold / manager.Effects.heavyThreshold * totalWidth * 0.5f;
        float normalW = (manager.Effects.normalThreshold - manager.Effects.lightThreshold) / manager.Effects.heavyThreshold * totalWidth * 0.5f;
        float heavyW = (manager.Effects.heavyThreshold - manager.Effects.normalThreshold) / manager.Effects.heavyThreshold * totalWidth * 0.5f;
        float criticalW = totalWidth - lightW - normalW - heavyW;
        
        // Light
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, lightW, rect.height), new Color(0.5f, 0.8f, 0.5f));
        GUI.Label(new Rect(rect.x, rect.y + 8, lightW, 14), "Light", EditorStyles.centeredGreyMiniLabel);
        
        // Normal
        EditorGUI.DrawRect(new Rect(rect.x + lightW, rect.y, normalW, rect.height), new Color(0.8f, 0.8f, 0.3f));
        GUI.Label(new Rect(rect.x + lightW, rect.y + 8, normalW, 14), "Normal", EditorStyles.centeredGreyMiniLabel);
        
        // Heavy
        EditorGUI.DrawRect(new Rect(rect.x + lightW + normalW, rect.y, heavyW, rect.height), new Color(1f, 0.6f, 0.3f));
        GUI.Label(new Rect(rect.x + lightW + normalW, rect.y + 8, heavyW, 14), "Heavy", EditorStyles.centeredGreyMiniLabel);
        
        // Critical
        EditorGUI.DrawRect(new Rect(rect.x + lightW + normalW + heavyW, rect.y, criticalW, rect.height), new Color(1f, 0.3f, 0.3f));
        GUI.Label(new Rect(rect.x + lightW + normalW + heavyW, rect.y + 8, criticalW, 14), "Critical", EditorStyles.centeredGreyMiniLabel);
    }

    #endregion
}
#endif

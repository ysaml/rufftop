using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using SmallHedge.SoundManager;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;
public enum BeyState
    {
        Spinning,
        Fallen,
        Offline
    }
[RequireComponent(typeof(Rigidbody))]
public class BeyMovement : MonoBehaviour, IGravityAffected
{
    public BeyState CurrentState { get; private set; } = BeyState.Offline;

    public BeyState GetState()
    {
        return CurrentState;
    }

    private MonoBehaviour localStickerManager;
    public MonoBehaviour GetLocalStickerManager => localStickerManager;

    // Player ID for Register.GetPlayerData() lookups (e.g. "P1", "P2")
    // Set by PlayerSelectUI during TransferBuild, used by Register for global score/coin data
    private string playerId;
    public string GetPlayerId => playerId;
    public void SetPlayerId(string id) => playerId = id;
    [Header("Bey UI")]
    [SerializeField] string beyName = "DefaultBey";
    public string getBeyName => beyName;
    [SerializeField] bool isAI = false;
    public bool GetIsAI => isAI;
    
    public MaterialData GetAggregatedMaterialData() => aggregatedMaterialData;

    [SerializeField] float shieldBar = 100f;
    float maxShieldBar = 100f;
    public float GetShieldBar => shieldBar;
    [SerializeField] float shieldRegenRate = 5f; // shield health per second based on resistance
    [SerializeField] float shieldRegenDelay = 0.5f; // delay before shield starts regenerating
    float shieldRegenTimer = 0f; // countdown timer
    Coroutine shieldRegenCoroutine;

    public string SetBeyName(string value)
    {
        beyName = value;
        return beyName;
    }

    [Header("Spin / Visual")]
    [SerializeField] float visualSpin = 1200f;
    float startVisualSpin;
    [SerializeField] float initialSpin = 1200f;            // degrees per second when started
    [SerializeField] float spinToMoveSpeedRatio = 0.01f;     // scales spin to movement speed
    //[SerializeField] float spinDecayPerSecond = 60f;       // degrees/s lost per second
    [SerializeField] Transform visualTransform = null;     // child to rotate for visual spin (optional)
    [SerializeField] ParticleSystem shieldBreakEffect;
    
    // Track last attacker for battle stats
    private BeyMovement lastAttacker;
    public BeyMovement LastAttacker 
    { 
        get => lastAttacker; 
        set => lastAttacker = value; 
    }
    
    [Header("Collision / Interaction")]
    [SerializeField] float collisionForceMultiplier = 1.0f; // scales force applied during collision
    public float getCollisionForceMultiplier => collisionForceMultiplier;
    [SerializeField] float spinTransferRatio = 0.25f;       // fraction of spin transferred to 
    [SerializeField] float resistance = 0.1f;              
    [SerializeField] float weight = 0f;
    public float getWeight => weight;
    public float getSpinTransferRatio => spinTransferRatio; 
    public float getCurrentResistance => resistance;
    public float getCurrentSpin => currentSpin;
    public float getInitialSpin => initialSpin;
    [SerializeField] LayerMask beyLayer = ~0;              // layer mask to detect other beys
    [SerializeField] GameObject shieldObject;
    [SerializeField] ParticleSystem dashEffect;
    [SerializeField] ParticleSystem shieldEffect;
    [Header("Movement")]
    [SerializeField] float dashForce = 5f;
    [SerializeField] float moveSpeed = 10f; // Speed multiplier for directional movement
    [SerializeField] float maxMoveSpeed = 15f; // Maximum velocity from player input
    [SerializeField] float moveAcceleration = 20f; // How fast the bey accelerates
    [SerializeField] float directionLerpSpeed = 15f; // How fast the direction lerps to target
    [SerializeField] float initialShieldCooldown = 3f;
    [SerializeField] float initialDashCooldown = 3f;
    [SerializeField] Transform directionIndicator;
    float shieldCooldown = 3f;
    public float GetCurrentShieldCooldown => shieldCooldown;
    public float GetInitialShieldCooldown => initialShieldCooldown;
    float dashCooldown = 3f;
    public float GetCurrentDashCooldown => dashCooldown;
    public float GetInitialDashCooldown => initialDashCooldown;
    
    [Header("Buffer System")]
    [SerializeField] float inputBufferTime = 0.2f; // Buffer window in seconds
    float dashBufferTime = 0f;
    float shieldBufferTime = 0f;
    
    [Header("Recovery System")]
    [SerializeField] float recoveryDuration = 1.5f; // Recovery time after taking damage
    [SerializeField] float recoveryEffectivenessReduction = 0.5f; // How much to reduce effectiveness during recovery
    [SerializeField] float recoveryTurnSpeedReduction = 0.3f; // How much to reduce turn speed during recovery
    float recoveryTimer = 0f;
    public bool IsInRecovery => recoveryTimer > 0f;
    
    private Vector2 moveInput = Vector2.zero;
    private Vector3 currentMoveDirection = Vector3.zero;
    public void SetCurrentMoveDirection(Vector3 dir)
    {
        currentMoveDirection = dir.normalized;
    }

    [Header("Events")]
    public UnityEvent<BeyMovement> onDash = new();
    public UnityEvent<BeyMovement> onShield = new();
    public UnityEvent<BeyMovement> onShieldBreak = new();
    public UnityEvent<BeyMovement> onTakeDamage = new();

    [Header("Surface Alignment")]
    [SerializeField] LayerMask surfaceMask = ~0;
    [SerializeField] float surfaceRayDistance = 2f;
    [SerializeField] float alignSpeed = 8f;                 // how fast to align rotation to surface
    [SerializeField] float alignRayOffset = 0.2f;           // cast start height above bey origin

    [SerializeField] List<GameObject> objectsToAddColliders;
    [SerializeField]Rigidbody selfRigidbody;
    public Rigidbody GetRigidbody => selfRigidbody;
    float currentSpin;    // degrees/sec

    // new coroutine handle for spin ramp
    Coroutine spinUpCoroutine;

    [Header("Smoke Trail")]
    [SerializeField] ParticleSystem smokeTrailPrefab = null; // assign a smoke/trail prefab in inspector

    private Crown crown;
    private Link link;
    private Driver driver;
    const float inputDeadzone = 0.1f;
    private BeyAIController aiController;
    
    [Header("Material Properties")]
    [SerializeField] private MaterialData aggregatedMaterialData;
    
    // Cached material properties for quick access
    private int totalFlatCoinBonus = 0;
    private float totalSpinMultiplier = 1f;
    private float totalResistanceMultiplier = 1f;
    private float totalWeightMultiplier = 1f;
    private float totalCriticalChance = 0f;

    private float totalGlanceChance = 0f;
    private bool materialDataDirty = true;
    
    [Header("Custom Gravity")]
    [SerializeField] private bool useCustomGravity = true;
    private float gravityMultiplier = 1f;
    private bool isRegisteredWithGravity = false;
    
    // IGravityAffected implementation
    public bool IsDestroyed => this == null || gameObject == null;
    
    /// <summary>
    /// Gets the effective coin bonus including material properties
    /// </summary>
    public int EffectiveCoinBonus => totalFlatCoinBonus;
    
    public void ApplyGravity(Vector3 gravityForce)
    {
        if (CurrentState != BeyState.Spinning || selfRigidbody == null) return;
        selfRigidbody.AddForce(gravityMultiplier * gravityForce, ForceMode.Force);
    }

    void Awake()
    {
        // Get or create local sticker manager
        localStickerManager = GetComponent<MonoBehaviour>();
        if (localStickerManager == null || localStickerManager.GetType().Name != "BeyLocalStickerManager")
        {
            localStickerManager = gameObject.AddComponent(System.Type.GetType("BeyLocalStickerManager")) as MonoBehaviour;
        }
        
        // Get AI controller if this is an AI bey
        aiController = GetComponent<BeyAIController>();
    }
    void Start()
    {
        // start with NO initial spin by default
        currentSpin = 0f;
        dashCooldown = initialDashCooldown;
        shieldCooldown = initialShieldCooldown;
        dashEffect.Stop();
        
        // Set initial move direction towards center (0,0,0)
        currentMoveDirection = (Vector3.zero - transform.position).normalized;
        currentMoveDirection.y = 0; // Keep movement on horizontal plane
        
        // intentionally do not start spinning automatically
        // use StartSpin, StartSpinGradual or AddSpin externally to begin spinning
        smokeTrailPrefab.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        
        // Register with gravity manager if using custom gravity
        if (useCustomGravity && GravityManager.Instance != null)
        {
            GravityManager.Instance.RegisterObject(this);
            isRegisteredWithGravity = true;
        }
    }


    void OnDestroy()
    {
        // Auto-unregister
        if (BeyGroundIndicatorManager.instance != null)
        {
            BeyGroundIndicatorManager.instance.UnregisterBey(this);
        }
        
        // Unregister from gravity manager
        if (isRegisteredWithGravity && GravityManager.Instance != null)
        {
            GravityManager.Instance.UnregisterObject(this);
            isRegisteredWithGravity = false;
        }
    }

    void OnDisable()
    {
        // Unregister when disabled
        if (BeyGroundIndicatorManager.instance != null)
        {
            BeyGroundIndicatorManager.instance.UnregisterBey(this);
        }
        
        // Unregister from gravity manager
        if (isRegisteredWithGravity && GravityManager.Instance != null)
        {
            GravityManager.Instance.UnregisterObject(this);
            isRegisteredWithGravity = false;
        }
    }

    void OnEnable()
    {
        // Re-register when enabled
        if (BeyGroundIndicatorManager.instance != null)
        {
            BeyGroundIndicatorManager.instance.RegisterBey(this);
        }
        
        // Re-register with gravity manager if using custom gravity
        if (useCustomGravity && GravityManager.Instance != null && !isRegisteredWithGravity)
        {
            GravityManager.Instance.RegisterObject(this);
            isRegisteredWithGravity = true;
        }
    }

    public void Initialize(float spin, float weight, float resistance, string beyName, bool isAI = false)
    {
        initialSpin = spin;
        this.resistance = resistance;
        this.weight = weight;
        this.isAI = isAI;
        gravityMultiplier = Mathf.Lerp(0.5f, 1f, weight / 50f); // Example: heavier beys are less affected by gravity
        Debug.Log($"Gravity multiplier set to {gravityMultiplier} based on weight {weight}");
        selfRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        selfRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        
        // Register with gravity manager if using custom gravity
        if (useCustomGravity && GravityManager.Instance != null && !isRegisteredWithGravity)
        {
            GravityManager.Instance.RegisterObject(this);
            isRegisteredWithGravity = true;
        }

        directionIndicator.gameObject.SetActive(true);
        // Add AI controller if this is an AI bey and it doesn't have one
        if (isAI && aiController == null)
        {
            aiController = gameObject.AddComponent<BeyAIController>();
        }
        // Remove AI controller if this is not an AI bey but has one
        else if (!isAI && aiController != null)
        {
            Destroy(aiController);
            aiController = null;
        }

        StartCoroutine(UpdateCollider());
    }

    private IEnumerator UpdateCollider()
    {
        // Collect all mesh renderers from the parts
        List<MeshRenderer> childrens = new();
        foreach (var obj in objectsToAddColliders)
        {
            childrens.AddRange(obj.transform.GetComponentsInChildren<MeshRenderer>());
        }

        // Remove any existing colliders (MeshCollider or SphereCollider) from children
        foreach (var child in childrens)
        {
            if (child.GetComponent<MeshCollider>() != null)
                Destroy(child.GetComponent<MeshCollider>());
            if (child.GetComponent<SphereCollider>() != null)
                Destroy(child.GetComponent<SphereCollider>());
        }

        yield return new WaitForEndOfFrame();

        // Calculate the average bounds size across all mesh renderers
        Bounds combinedBounds = new Bounds(transform.position, Vector3.zero);
        foreach (var child in childrens)
        {
            combinedBounds.Encapsulate(child.bounds);
        }

        // Use the average of the combined extents as the sphere radius
        Vector3 extents = combinedBounds.extents;
        float averageRadius = (extents.x + extents.y + extents.z) / 3f;


        yield return new WaitForEndOfFrame();
            
        foreach (var obj in objectsToAddColliders)
        {   // remove all the current sphere collider
            foreach (var col in obj.GetComponents<SphereCollider>())
            {
                Destroy(col);
            }
            // Create a single SphereCollider on this gameObject
            var sphereCollider = obj.AddComponent<SphereCollider>();
            sphereCollider.radius = averageRadius;
            sphereCollider.center = transform.InverseTransformPoint(combinedBounds.center);
            sphereCollider.providesContacts = true;
            sphereCollider.isTrigger = false;
            sphereCollider.excludeLayers = surfaceMask; // Ensure it doesn't collide with the surface
            // Set the gameObject layer so it only collides with the bey layer
            obj.tag = "Bey";
        }


        // Force physics engine to recognize newly created colliders immediately
        // This prevents missed collisions in builds where timing differs from the editor
        Physics.SyncTransforms();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        if (CurrentState != BeyState.Spinning || isAI) return;
        Vector2 v = context.ReadValue<Vector2>();
        // Store the input for use in FixedUpdate
        moveInput = v;
    }
    
    /// <summary>
    /// Public method for AI to set movement input directly (bypasses InputSystem).
    /// </summary>
    public void SetMoveInput(Vector2 input)
    {
        if (CurrentState != BeyState.Spinning) return;
        moveInput = input;
    }
    
    /// <summary>
    /// Public method for AI to attempt dash with buffer system.
    /// </summary>
    public void AIAttemptDash()
    {
        AttemptDash();
    }
    
    /// <summary>
    /// Public method for AI to attempt shield with buffer system.
    /// </summary>
    public void AIAttemptShield()
    {
        AttemptShield();
    }
    
    // public void OnDash(InputValue input)
    // {
    //     if (CurrentState != BeyState.Spinning || isAI) return;
    //     if (input.isPressed)
    //         AttemptDash();
    // }
    
    // public void OnShield(InputValue input)
    // {
    //     if (CurrentState != BeyState.Spinning || isAI) return;
    //     if (input.isPressed)
    //         AttemptShield();
    // }
    public void SetComponent(Crown crown, Link link, Driver driver)
    {
        this.crown = crown;
        this.link = link;
        this.driver = driver;
        UpdateMaterialProperties();
    }

    public void ResetBlade()
    {
        directionIndicator.gameObject.SetActive(true);
        CurrentState = BeyState.Offline;
        selfRigidbody.collisionDetectionMode = CollisionDetectionMode.Discrete;
        selfRigidbody.isKinematic = true;
        selfRigidbody.interpolation = RigidbodyInterpolation.None;
        
        // Unregister from gravity manager when resetting
        if (isRegisteredWithGravity && GravityManager.Instance != null)
        {
            GravityManager.Instance.UnregisterObject(this);
            isRegisteredWithGravity = false;
        }
        currentSpin = 0f;
        visualTransform.localRotation = Quaternion.identity;
        shieldBar = 100f;
        shieldBreakEffect.Stop();
        shieldObject.SetActive(false);
        lowShield = true;
        smokeTrailPrefab.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if(isAI && aiController != null)
            aiController.ResetAI();
    }

    void Update()
    {
        if (CurrentState != BeyState.Spinning) return;
        // rotate the visual to show spin around the bey local up (which will be aligned to surface)
        // rotate in world space around the current up vector for consistent visuals on tilted surface
        visualTransform.Rotate(transform.up, visualSpin * Time.deltaTime, Space.World);
        
        // Update cooldowns
        shieldCooldown -= Time.deltaTime;
        dashCooldown -= Time.deltaTime;
        // Update recovery timer
        recoveryTimer = Mathf.Max(0f, recoveryTimer - Time.deltaTime);
        // Update buffer timers and check for buffered inputs
        UpdateBufferSystem();
        // Shield regeneration
        UpdateShieldRegeneration();
        // AI Logic is now handled by BeyAIController component
    }

    void FixedUpdate()
    {
        if (CurrentState != BeyState.Spinning) return;
        
        // Apply movement based on current direction
        ApplyMovement();
        UpdateDirectionIndicator();
        UpdateDashEffectDirection();
        // Surface alignment (sample below the bey and orient to the surface normal)
        Vector3 rayStart = transform.position + Vector3.up * alignRayOffset;
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, surfaceRayDistance, surfaceMask))
        {
            Vector3 desiredUp = hit.normal;
            // compute forward tangent so bey faces along the surface tangent rather than pointing into the slope
            Vector3 desiredForward = Vector3.ProjectOnPlane(transform.forward, desiredUp);
            if (desiredForward.sqrMagnitude < 1e-4f) desiredForward = Vector3.ProjectOnPlane(Vector3.forward, desiredUp);
            desiredForward.Normalize();

            // Manually calculate the desired rotation
            Quaternion desiredRot = Quaternion.LookRotation(desiredForward, desiredUp);
            
            // Smoothly interpolate using Lerp on the quaternion components
            float lerpT = Mathf.Clamp01(alignSpeed * Time.fixedDeltaTime);
            Quaternion smoothedRot = Quaternion.Lerp(selfRigidbody.rotation, desiredRot, lerpT);
            
            // use MoveRotation so physics stays coherent
            selfRigidbody.MoveRotation(smoothedRot);

            if (!smokeTrailPrefab.isPlaying)
                smokeTrailPrefab.Play(true);
        }
        else
        {
            // no surface contact -> stop smoke trail
            if (smokeTrailPrefab.isPlaying)
            {
                smokeTrailPrefab.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    private void ApplyMovement()
    {
        // No input means no force applied
        if (Mathf.Abs(moveInput.x) <= inputDeadzone && Mathf.Abs(moveInput.y) <= inputDeadzone)
        {
            return;
        }
        
        // Calculate turn speed modifier based on recovery state
        float turnSpeedModifier = IsInRecovery ? (1f - recoveryTurnSpeedReduction) : 1f;
        
        // Lerp to target direction with input
        Vector3 targetDirection = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
        
        // Calculate dot product to detect sharp direction changes
        float directionDot = Vector3.Dot(currentMoveDirection, targetDirection);
        
        // Use faster lerping for sharp turns (when directions are more opposite)
        float baseLerpSpeed = directionLerpSpeed;
        if (directionDot < 0.3f) // Sharp turn detected
        {
            baseLerpSpeed *= 1.25f; // Double the lerp speed for sharp turns
        }
        
        // Reduced penalty for low shield to make movement more responsive
        float effectiveLerpSpeed = baseLerpSpeed * turnSpeedModifier * (lowShield ? 0.2f : 1f);
        
        // Use Slerp for smoother directional transitions
        currentMoveDirection = Vector3.Slerp(currentMoveDirection, targetDirection, effectiveLerpSpeed * Time.fixedDeltaTime).normalized;
        
        // Calculate target velocity based on current direction
        Vector3 targetVelocity = currentSpin * moveSpeed * spinToMoveSpeedRatio * currentMoveDirection;
        
        // Get current horizontal velocity
        Vector3 currentVelocity = new(selfRigidbody.linearVelocity.x, 0f, selfRigidbody.linearVelocity.z);
        
        // Calculate the force needed to reach target velocity
        Vector3 velocityDifference = targetVelocity - currentVelocity;
        
        // Apply acceleration force
        Vector3 force = velocityDifference * moveAcceleration;
        
        // Clamp the force to prevent excessive acceleration
        if (force.magnitude > moveAcceleration)
        {
            force = force.normalized * moveAcceleration;
        }
        
        // Apply the force
        selfRigidbody.AddForce(force, ForceMode.Force);
        
        // Clamp the horizontal velocity to max speed
        Vector3 horizontalVelocity = new(selfRigidbody.linearVelocity.x, 0f, selfRigidbody.linearVelocity.z);
        if (horizontalVelocity.magnitude > maxMoveSpeed)
        {
            horizontalVelocity = horizontalVelocity.normalized * maxMoveSpeed;
            selfRigidbody.linearVelocity = new Vector3(horizontalVelocity.x, selfRigidbody.linearVelocity.y, horizontalVelocity.z);
        }
    }

    private void UpdateDashEffectDirection()
    {
        dashEffect.transform.rotation = Quaternion.LookRotation(-currentMoveDirection, transform.up);
    }

    private void UpdateDirectionIndicator()
    {
        directionIndicator.rotation = Quaternion.LookRotation(currentMoveDirection, transform.up);
    }
    
    private void UpdateBufferSystem()
    {
        // Countdown buffer timers
        dashBufferTime = Mathf.Max(0f, dashBufferTime - Time.deltaTime);
        shieldBufferTime = Mathf.Max(0f, shieldBufferTime - Time.deltaTime);
        
        // Check if buffered dash can be executed
        if (dashBufferTime > 0f && dashCooldown <= 0f)
        {
            dashBufferTime = 0f;
            Dash();
        }
        
        // Check if buffered shield can be executed
        if (shieldBufferTime > 0f && shieldCooldown <= 0f)
        {
            shieldBufferTime = 0f;
            Shield();
        }
    }
    
    private void AttemptDash()
    {
        if (dashCooldown <= 0f)
        {
            Dash();
        }
        else
        {
            // Buffer the input
            dashBufferTime = inputBufferTime;
        }
    }
    
    private void AttemptShield()
    {
        if (shieldCooldown <= 0f)
        {
            Shield();
        }
        else
        {
            // Buffer the input
            shieldBufferTime = inputBufferTime;
        }
    }
    void OnCollisionEnter(Collision collision)
    {
        // if collided with a bey, apply explosion-style repulsion
        if (((1 << collision.gameObject.layer) & beyLayer) != 0)
        // if(collision.gameObject.CompareTag("Bey"))
        {
            BeyMovement otherBey = collision.gameObject.GetComponent<BeyMovement>();
            Vector3 contactPoint = collision.contacts != null && collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position;
            ImpactManager.Instance.CreateImpact(contactPoint, new List<BeyMovement> { otherBey, this });
            SquishSquashPresets.Squash(visualTransform, 0.2f).OnComplete(() => {
                // Do something when the squish is complete
                SquishSquashPresets.Squish(visualTransform, 0.2f).OnComplete(() => {
                    // Return to normal
                    SquishSquashPresets.Elastic(visualTransform, 0.1f);
                });
            });
            return;
        }
    }
    public void AddSpin(float spin)
    {
        currentSpin += spin;
    }

    // read-only current spin for others
    // New: start spinning gradually from currentSpin up to targetSpin over duration (seconds)
    public void StartSpinGradual(float duration)
    {
        CurrentState = BeyState.Spinning;
        currentSpin = initialSpin;
        if (spinUpCoroutine != null) StopCoroutine(spinUpCoroutine);
        spinUpCoroutine = StartCoroutine(VisualSpinUpRoutine(duration));
    }
    public bool IsMaxSpinReached {
        get; private set;
    } = false;
    IEnumerator VisualSpinUpRoutine(float duration)
    {
        IsMaxSpinReached = false;
        
        // Store the target visual spin and set current spin immediately
        float targetVisualSpin = visualSpin;
        visualSpin = 0f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration; // No need for Clamp01 since elapsed < duration in loop
            visualSpin = Mathf.Lerp(0f, targetVisualSpin, t);
            yield return null;
        }
        
        // Ensure final value is exact
        visualSpin = targetVisualSpin;
        spinUpCoroutine = null;
        IsMaxSpinReached = true;
    }
    public void Shield()
    {
        if (CurrentState != BeyState.Spinning) return;
        if(shieldCooldown <= 0)
            StartCoroutine(StartShield());
    }
    bool isShielding = false;
    public bool IsShielding => isShielding;
    bool lowShield = true;
    IEnumerator StartShield()
    {
        onShield.Invoke(this);
        isShielding = true;
        SoundManager.PlaySound(SoundType.BeyShield, null, 0.7f);
        shieldCooldown = initialShieldCooldown;
        
        float shieldDuration = lowShield ? 0.2f : 0.5f;
        
        // Activate shield visuals/effects
        float resist = resistance;
        resistance = resist * 3f;
        shieldEffect.Emit(30);
        shieldObject.SetActive(true);
        yield return new WaitForSeconds(shieldDuration);
        shieldObject.SetActive(false);
        resistance = resist;
        isShielding = false;
    }

    public void Dash()
    {
        if (CurrentState != BeyState.Spinning) return;
        if (dashCooldown <= 0)
        {
            onDash.Invoke(this);
            SoundManager.PlaySound(SoundType.BeyDash, null, 0.7f);
            
            // Trigger active stickers when dashing
            if (localStickerManager != null)
            {
                var activateMethod = localStickerManager.GetType().GetMethod("ActivateAllActiveStickers");
                activateMethod?.Invoke(localStickerManager, null);
            }
            
            StartCoroutine(DashMovement());
            dashCooldown = initialDashCooldown;
        }
    }

    IEnumerator DashMovement()
    {
        float dashDuration = 0.05f; // how long the dash lasts
        float elapsed = 0f;
        
        // Calculate effectiveness based on recovery state
        float effectiveness = IsInRecovery ? recoveryEffectivenessReduction : 1f;
        float effectiveDashForce = dashForce * effectiveness;
        
        while (elapsed < dashDuration)
        {
            elapsed += Time.fixedDeltaTime;
            // Apply velocity in physics step for consistent behavior across editor and builds
            selfRigidbody.linearVelocity += effectiveDashForce * Time.fixedDeltaTime * currentMoveDirection;
            yield return new WaitForFixedUpdate();
        }
        
        StartCoroutine(DashParticles());
    }

    IEnumerator DashParticles()
    {
        float timeToTurnOff = 0.5f;
        dashEffect.Play();
        yield return new WaitForSeconds(timeToTurnOff);
        dashEffect.Stop();
    }

    // New: enable gravity on this rigidbody (activates custom gravity)
    public void ActivateGravity()
    {
        if (selfRigidbody == null) selfRigidbody = GetComponent<Rigidbody>();
        selfRigidbody.isKinematic = false;
        
        selfRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        selfRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        selfRigidbody.WakeUp();
        
        // Register with gravity manager if using custom gravity
        if (useCustomGravity && GravityManager.Instance != null && !isRegisteredWithGravity)
        {
            GravityManager.Instance.RegisterObject(this);
            isRegisteredWithGravity = true;
        }
    }


    public void Die()
    {
        if(CurrentState.Equals(BeyState.Offline)) return;
        AdvancedCameraController.Instance.Shake(0.5f, 0.5f);
        AdvancedCameraController.Instance.RemoveTarget(this);
        SoundManager.PlaySound(SoundType.BeyFall, null, 0.7f);
        ParticleEffectManager.Instance.PlayEffect(transform.position, ParticleEffectType.Death);
        
        // Route through GameModeManager for stock/timed mode handling
        if (GameModeManager.Instance != null && GameModeManager.Instance.IsMatchActive)
        {
            GameModeManager.Instance.OnPlayerDied(this);
        }
        else
        {
            // Fallback: original behavior
            ResetBlade();
            GameManager.Instance.CheckForWinner();
            // Award coins via global player data
            if (!string.IsNullOrEmpty(playerId))
                Register.GetPlayerData(playerId).AddCoins(EffectiveCoinBonus + 50);
        }
        
    }

    public void SetState(BeyState state)
    {
        CurrentState = state;
    }
     public float CurrentDamageAmount{
        get; set;
     }
    // Shield and Damage System
    public float TakeDamage(float damageAmount, BeyMovement attacker = null)
    {
        if (CurrentState != BeyState.Spinning) return 0f;
        CurrentDamageAmount = damageAmount;

        onTakeDamage.Invoke(this);

        // Track last attacker for kill attribution
        if (attacker != null && attacker != this)
            lastAttacker = attacker;

        // Track damage stats
        if (!string.IsNullOrEmpty(playerId))
            Register.GetPlayerData(playerId).RecordDamageTaken(damageAmount);

        if (attacker != null && attacker != this && !string.IsNullOrEmpty(attacker.GetPlayerId))
            Register.GetPlayerData(attacker.GetPlayerId).RecordDamageDealt(damageAmount);
        
        // Reduce shield bar
        shieldBar -= CurrentDamageAmount / (1f + resistance);
        float trueShieldBar = shieldBar;
        shieldBar = Mathf.Max(0f, shieldBar);
        
        // Reset shield regeneration timer on impact
        shieldRegenTimer = shieldRegenDelay;
        if(IsShielding) {
            PopupSystem.Instance.ShowPopup("parried", transform.position, PopupSystem.PopupMode.Move, Color.darkCyan);
        } else {
            // Start recovery timer
            recoveryTimer = recoveryDuration;
        }
        // Check if shield broke
        if (trueShieldBar <= 0f )
        {
            ShieldBreak();
        }
        return trueShieldBar;
    }

    void ShieldBreak()
    {
        onShieldBreak.Invoke(this);
        lowShield = true;
        PopupSystem.Instance.ShowPopup("BREAK!", transform.position, PopupSystem.PopupMode.Shake, Color.red);
        shieldBreakEffect.Play();
    }

    void UpdateShieldRegeneration()
    {
        if (CurrentState != BeyState.Spinning || shieldBar >= maxShieldBar)
            return;
        
        // Countdown delay before regeneration starts
        if (shieldRegenTimer > 0f)
        {
            shieldRegenTimer -= Time.deltaTime;
            return;
        }
        // Regenerate shield based on resistance
        shieldBar = Mathf.Min(shieldBar + (shieldRegenRate * Time.deltaTime), maxShieldBar);
        if(shieldBar >= maxShieldBar)
        {
            lowShield = false;
            shieldBreakEffect.Stop();
        }
    }

    public float GetMaxShieldBar()
    {
        return maxShieldBar;
    }

    public void SetMaxShieldBar(float maxValue)
    {
        maxShieldBar = maxValue;
        shieldBar = Mathf.Min(shieldBar, maxShieldBar);
    }

    public bool IsShieldBroken()
    {
        return shieldBar <= 0f;
    }

    public void BreakRandomComponent()
    {
        // Check for fragile parts first and break the first fragile one found
        if (crown != null && crown.IsFragile())
        {
            crown.Break();
        }
        else if (link != null && link.IsFragile())
        {
            link.Break();
        }
        else if (driver != null && driver.IsFragile())
        {
            driver.Break();
        }
        else
        {
            // If no fragile parts, break a random component
            float randomValue = Random.value;
            if (randomValue < 0.33f)
            {
                // Break left component
                crown.Break();
            }
            else if (randomValue < 0.66f)
            {
                // Break right component
                link.Break();
            }
            else
            {
                // Break top component
                driver.Break();
            }
        }
    }
    
    /// <summary>
    /// Updates the aggregated material properties from all attached components
    /// </summary>
    private void UpdateMaterialProperties()
    {
        if (!materialDataDirty) return;
        
        // Reset values
        totalFlatCoinBonus = 0;
        totalSpinMultiplier = 1f;
        totalResistanceMultiplier = 1f;
        totalWeightMultiplier = 1f;
        totalCriticalChance = 0f;
        
        // Initialize aggregated material data if null
        if (aggregatedMaterialData == null)
        {
            aggregatedMaterialData = ScriptableObject.CreateInstance<MaterialData>();
        }
        
        // Aggregate from Crown
        if (crown != null && crown.Material != null)
        {
            totalFlatCoinBonus += crown.Material.FlatCoinBonus;
            totalSpinMultiplier *= crown.Material.SpinMultiplier;
            totalResistanceMultiplier *= crown.Material.ResistanceMultiplier;
            totalCriticalChance += crown.Material.CriticalChance;
            totalGlanceChance += crown.Material.GlanceChance;
        }
        
        // Aggregate from Link
        if (link != null && link.Material != null)
        {
            totalFlatCoinBonus += link.Material.FlatCoinBonus;
            totalSpinMultiplier *= link.Material.SpinMultiplier;
            totalResistanceMultiplier *= link.Material.ResistanceMultiplier;
            totalCriticalChance += link.Material.CriticalChance;
            totalGlanceChance += link.Material.GlanceChance;
        }
        
        // Aggregate from Driver
        if (driver != null && driver.Material != null)
        {
            totalFlatCoinBonus += driver.Material.FlatCoinBonus;
            totalSpinMultiplier *= driver.Material.SpinMultiplier;
            totalResistanceMultiplier *= driver.Material.ResistanceMultiplier;
            totalCriticalChance += driver.Material.CriticalChance;
            totalGlanceChance += driver.Material.GlanceChance;
        }
        
        // Update the aggregated material data
        aggregatedMaterialData.SetFlatCoinBonus(totalFlatCoinBonus);
        aggregatedMaterialData.SetSpinMultiplier(totalSpinMultiplier);
        aggregatedMaterialData.SetResistanceMultiplier(totalResistanceMultiplier);
        aggregatedMaterialData.SetCriticalChance(totalCriticalChance);
        aggregatedMaterialData.SetGlanceChance(totalGlanceChance);
        
        materialDataDirty = false;
        
        // Apply material modifiers to base stats
        ApplyMaterialModifiers();
    }
    
    /// <summary>
    /// Applies material property modifiers to the bey's base stats
    /// </summary>
    private void ApplyMaterialModifiers()
    {
        // Apply multipliers to base stats (you may want to store original values)
        // This is a basic implementation - you might want to store original values separately
        if (totalSpinMultiplier != 1f)
        {
            initialSpin *= totalSpinMultiplier;
        }
        
        if (totalResistanceMultiplier != 1f)
        {
            resistance *= totalResistanceMultiplier;
        }
        
        if (totalWeightMultiplier != 1f)
        {
            weight *= totalWeightMultiplier;
        }
    }
    
    /// <summary>
    /// Forces a recalculation of material properties on the next update
    /// </summary>
    public void RefreshMaterialProperties()
    {
        materialDataDirty = true;
        UpdateMaterialProperties();
    }
}
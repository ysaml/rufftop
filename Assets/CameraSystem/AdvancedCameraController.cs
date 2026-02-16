using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Advanced Camera Controller System for arcade-style Beyblade game
/// Features: Multiple states, cinematic modes, replay system, render textures, and dynamic effects
/// </summary>
[RequireComponent(typeof(Camera))]
public class AdvancedCameraController : MonoBehaviour
{
    #region Singleton
    public static AdvancedCameraController Instance { get; private set; }
    #endregion

    #region Events
    [System.Serializable]
    public class CameraEvents
    {
        public UnityEvent<CameraState> OnStateChanged;
        public UnityEvent<Transform> OnTargetChanged;
        public UnityEvent OnShakeStarted;
        public UnityEvent OnShakeEnded;
        public UnityEvent OnTransitionStarted;
        public UnityEvent OnTransitionCompleted;
    }
    
    [Header("Events")]
    public CameraEvents events = new CameraEvents();
    #endregion

    #region Serialized Fields
    [Header("=== CAMERA PRESETS ===")]
    [SerializeField] private CameraPreset mainMenuPreset;
    [SerializeField] private CameraPreset characterSelectPreset;
    [SerializeField] private CameraPreset countdownPreset;
    [SerializeField] private CameraPreset inGamePreset;
    [SerializeField] private CameraPreset victoryPreset;
    [SerializeField] private CameraPreset replayPreset;
    [SerializeField] private CameraPreset overviewPreset;
    
    [Header("=== SHAKE PRESETS ===")]
    [SerializeField] private ShakePreset lightShake;
    [SerializeField] private ShakePreset mediumShake;
    [SerializeField] private ShakePreset heavyShake;
    [SerializeField] private ShakePreset explosiveShake;
    
    [Header("=== TARGETS ===")]
    [SerializeField] private List<BeyMovement> targets = new List<BeyMovement>();
    [SerializeField] private Transform focusTarget;
    [SerializeField] private Transform arenaCenter;
    
    [Header("=== DEFAULT SETTINGS ===")]
    [SerializeField] private Vector3 defaultOffset = new Vector3(0f, 10f, -15f);
    [SerializeField] private float defaultSmoothTime = 0.25f;
    [SerializeField] private float defaultRotationSpeed = 5f;
    [SerializeField] private float minZoom = 5f;
    [SerializeField] private float maxZoom = 20f;
    [SerializeField] private float zoomDamping = 0.1f;
    
    [Header("=== DYNAMIC ZOOM ===")]
    [SerializeField] private float minTargetDistance = 2f;
    [SerializeField] private float maxTargetDistance = 25f;
    [SerializeField] private float targetOffsetXMult = 0.3f;
    [SerializeField] private float targetOffsetYMult = 0.2f;
    
    [Header("=== OUT OF BOUNDS ===")]
    [SerializeField] private float boundsRadius = 15f;
    [SerializeField] private float outOfBoundsZoomOut = 5f;
    [SerializeField] private float outOfBoundsTrackSpeed = 0.15f;
    [SerializeField] private float outOfBoundsTrackDuration = 3f;
    
    [Header("=== TRANSITIONS ===")]
    [SerializeField] private float defaultTransitionDuration = 0.5f;
    [SerializeField] private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    
    [Header("=== REPLAY SETTINGS ===")]
    [SerializeField] private float replayOrbitSpeed = 45f;
    [SerializeField] private float replayOrbitRadius = 12f;
    [SerializeField] private float replayOrbitHeight = 6f;
    [SerializeField] private float replayAngleChangeInterval = 3f;
    [SerializeField] private bool replayDynamicAngles = true;
    
    [Header("=== VICTORY SETTINGS ===")]
    [SerializeField] private float victoryOrbitSpeed = 20f;
    [SerializeField] private float victoryZoomIn = 6f;
    [SerializeField] private float victoryDuration = 3f;
    [SerializeField] private float victorySlowMoScale = 0.3f;
    
    [Header("=== IMPACT CINEMATIC ===")]
    [SerializeField] private float impactZoomAmount = 3f;
    [SerializeField] private float impactDuration = 0.5f;
    [SerializeField] private float impactSlowMo = 0.2f;
    
    [Header("=== SECONDARY CAMERA RIGS ===")]
    [SerializeField] private List<CameraRig> secondaryCameras = new List<CameraRig>();
    
    [Header("=== CAMERA PATHS ===")]
    [SerializeField] private CameraPath currentPath;
    
    [Header("=== CLIPPING ===")]
    [SerializeField] private float nearClipPlane = 0.1f;
    [SerializeField] private float farClipPlane = 200f;
    [SerializeField] private float farClipSmoothSpeed = 0.1f;
    
    [Header("=== DEBUG ===")]
    [SerializeField] private bool showDebugGizmos = true;
    [SerializeField] private bool logStateChanges = false;
    #endregion

    #region Private Fields
    private Camera mainCamera;
    private CameraState currentState = CameraState.MainMenu;
    private CameraState previousState;
    private CameraPreset activePreset;
    
    // Movement
    private Vector3 velocity = Vector3.zero;
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private float currentZoom;
    private float targetZoom;
    private float initialZoom;
    
    // Shake
    private Coroutine shakeCoroutine;
    private Vector3 shakeOffset;
    private Quaternion shakeRotation = Quaternion.identity;
    private bool isShaking;
    
    // Transition
    private Coroutine transitionCoroutine;
    private bool isTransitioning;
    
    // Orbit (for victory/replay)
    private float orbitAngle = 0f;
    private float orbitTimer = 0f;
    private float replayAngleTimer = 0f;
    private Vector3 replayTargetOffset;
    
    // Out of bounds tracking
    private BeyMovement outOfBoundsTarget;
    private bool isTrackingOutOfBounds;
    private float outOfBoundsTimer;
    
    // Victory
    private Transform victoryTarget;
    private float victoryTimer;
    private bool isVictorySequence;
    
    // Path following
    private float pathTime;
    private bool isFollowingPath;
    
    // Target removal (from original)
    private BeyMovement targetToRemove;
    private float removalTimer;
    private bool isRemovingTarget;
    private float timeBeforeRemoval = 0.5f;
    
    // Spectator
    private Vector3 spectatorPosition;
    private Vector3 spectatorRotation;
    private float spectatorSpeed = 10f;
    
    // Smooth Time Curve
    private bool isSmoothTimeCurveActive;
    private float smoothTimeCurveTimer;
    private float smoothTimeCurveStartDistance;
    #endregion

    #region Properties
    public CameraState CurrentState => currentState;
    public bool IsShaking => isShaking;
    public bool IsTransitioning => isTransitioning;
    public Camera MainCamera => mainCamera;
    public List<BeyMovement> Targets => targets;
    public Transform FocusTarget => focusTarget;
    #endregion

    #region Unity Lifecycle
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        
        mainCamera = GetComponent<Camera>();
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        initialZoom = mainCamera.orthographicSize;
        currentZoom = initialZoom;
        targetZoom = initialZoom;
        
        // Initialize default presets if not assigned
        InitializeDefaultPresets();
        
        // Set initial preset
        activePreset = mainMenuPreset;
    }
    
    void Start()
    {
        spectatorPosition = transform.position;
        spectatorRotation = transform.eulerAngles;
    }
    
    void LateUpdate()
    {
        // Handle target validation
        // HandleTargetValidation();
        
        // Update based on current state
        switch (currentState)
        {
            case CameraState.MainMenu:
                UpdateMainMenu();
                break;
            case CameraState.CharacterSelect:
                UpdateCharacterSelect();
                break;
            case CameraState.Countdown:
                UpdateCountdown();
                break;
            case CameraState.InGame:
                UpdateInGame();
                break;
            case CameraState.FocusTarget:
                UpdateFocusTarget();
                break;
            case CameraState.OutOfBounds:
                UpdateOutOfBounds();
                break;
            case CameraState.Victory:
                UpdateVictory();
                break;
            case CameraState.Replay:
                UpdateReplay();
                break;
            case CameraState.Spectator:
                UpdateSpectator();
                break;
            case CameraState.ImpactCinematic:
                UpdateImpactCinematic();
                break;
            case CameraState.Overview:
                UpdateOverview();
                break;
            case CameraState.Scripted:
                UpdateScripted();
                break;
        }
        
        // Apply shake offset
        if (isShaking)
        {
            transform.position += shakeOffset;
            transform.rotation *= shakeRotation;
        }
        
        // Update secondary cameras
        UpdateSecondaryCameras();
        
        // Check for out of bounds targets
        // CheckOutOfBounds();
    }
    
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        
        // Cleanup render textures
        foreach (var rig in secondaryCameras)
        {
            rig.ReleaseRenderTexture();
        }
    }
    #endregion

    #region Initialization
    private void InitializeDefaultPresets()
    {
        // Create runtime presets if not assigned
        if (inGamePreset == null)
        {
            inGamePreset = ScriptableObject.CreateInstance<CameraPreset>();
            inGamePreset.positionOffset = defaultOffset;
            inGamePreset.smoothTime = defaultSmoothTime;
            inGamePreset.rotationSpeed = defaultRotationSpeed;
            inGamePreset.minZoom = minZoom;
            inGamePreset.maxZoom = maxZoom;
            inGamePreset.dynamicZoom = true;
            inGamePreset.usePrediction = true;
            inGamePreset.predictionTime = 0.3f;
        }
        
        if (victoryPreset == null)
        {
            victoryPreset = ScriptableObject.CreateInstance<CameraPreset>();
            victoryPreset.enableOrbit = true;
            victoryPreset.orbitSpeed = victoryOrbitSpeed;
            victoryPreset.orbitRadius = 8f;
            victoryPreset.orbitHeight = 4f;
            victoryPreset.lookAtTargets = true;
        }
        
        if (replayPreset == null)
        {
            replayPreset = ScriptableObject.CreateInstance<CameraPreset>();
            replayPreset.enableOrbit = true;
            replayPreset.orbitSpeed = replayOrbitSpeed;
            replayPreset.orbitRadius = replayOrbitRadius;
            replayPreset.orbitHeight = replayOrbitHeight;
            replayPreset.orbitBobbing = true;
            replayPreset.bobAmplitude = 1.5f;
            replayPreset.bobFrequency = 0.3f;
        }
        
        if (mainMenuPreset == null)
        {
            mainMenuPreset = ScriptableObject.CreateInstance<CameraPreset>();
            mainMenuPreset.useFixedPosition = true;
            mainMenuPreset.fixedPosition = initialPosition;
            mainMenuPreset.fixedRotation = initialRotation.eulerAngles;
            mainMenuPreset.lookAtTargets = false;
        }
        
        if (characterSelectPreset == null)
        {
            characterSelectPreset = ScriptableObject.CreateInstance<CameraPreset>();
            characterSelectPreset.useFixedPosition = true;
            characterSelectPreset.fixedPosition = initialPosition + new Vector3(0f, 2f, 3f);
            characterSelectPreset.fixedRotation = new Vector3(25f, 0f, 0f);
            characterSelectPreset.lookAtTargets = false;
        }
        
        // Initialize shake presets
        if (lightShake == null) lightShake = ShakePreset.CreateLight();
        if (mediumShake == null) mediumShake = ShakePreset.CreateMedium();
        if (heavyShake == null) heavyShake = ShakePreset.CreateHeavy();
        if (explosiveShake == null) explosiveShake = ShakePreset.CreateExplosive();
    }
    #endregion

    #region State Management
    /// <summary>
    /// Changes the camera state with optional transition
    /// </summary>
    public void SetState(CameraState newState, CameraTransition transition = CameraTransition.Smooth, float transitionDuration = -1f)
    {
        if (currentState == newState && !isTransitioning) return;
        
        previousState = currentState;
        currentState = newState;
        
        if (logStateChanges)
            Debug.Log($"[Camera] State changed: {previousState} -> {newState}");
        
        // Get appropriate preset
        activePreset = GetPresetForState(newState);
        
        // Handle transition
        if (transitionDuration < 0f) transitionDuration = defaultTransitionDuration;
        
        if (transition != CameraTransition.Cut && transitionDuration > 0f)
        {
            StartTransition(transition, transitionDuration);
        }
        
        // State-specific initialization
        InitializeState(newState);
        
        events.OnStateChanged?.Invoke(newState);
    }
    
    private CameraPreset GetPresetForState(CameraState state)
    {
        return state switch
        {
            CameraState.MainMenu => mainMenuPreset,
            CameraState.CharacterSelect => characterSelectPreset,
            CameraState.Countdown => countdownPreset,
            CameraState.InGame => inGamePreset,
            CameraState.Victory => victoryPreset,
            CameraState.Replay => replayPreset,
            CameraState.Overview => overviewPreset ?? inGamePreset,
            _ => inGamePreset
        };
    }
    
    private void InitializeState(CameraState state)
    {
        // Reset smooth time curve on any state change
        ResetSmoothTimeCurve();
        
        switch (state)
        {
            case CameraState.Victory:
                // orbitAngle = 0f;
                victoryTimer = 0f;
                isVictorySequence = true;
                break;
            case CameraState.Countdown:
                orbitAngle = 0f;
                break;
            case CameraState.Replay:
                orbitAngle = 0f;
                replayAngleTimer = 0f;
                replayTargetOffset = Random.insideUnitSphere * 3f;
                break;
            case CameraState.Spectator:
                spectatorPosition = transform.position;
                spectatorRotation = transform.eulerAngles;
                break;
            case CameraState.Scripted:
                pathTime = 0f;
                isFollowingPath = currentPath != null;
                break;
            case CameraState.InGame:

                break;
        }
    }
    
    /// <summary>
    /// Returns to the previous camera state
    /// </summary>
    public void ReturnToPreviousState(CameraTransition transition = CameraTransition.Smooth)
    {
        SetState(previousState, transition);
    }
    #endregion

    #region Update Methods
    private void UpdateMainMenu()
    {
        CameraPreset preset = mainMenuPreset ?? activePreset;
        if (preset == null) return;
        
        if (preset.useFixedPosition)
        {
            Vector3 targetPos = preset.fixedPosition;
            transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref velocity, preset.smoothTime);
            
            Quaternion targetRot = Quaternion.Euler(preset.fixedRotation);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * preset.rotationSpeed);
        }
        
        // Gentle idle movement
        float idleOffset = Mathf.Sin(Time.time * 0.5f) * 0.5f;
        transform.position += new Vector3(0f, idleOffset * Time.deltaTime, 0f);
        
        UpdateZoom(preset, initialZoom);
    }
    
    private void UpdateCharacterSelect()
    {
        CameraPreset preset = characterSelectPreset ?? activePreset;
        if (preset == null) return;
        
        Vector3 targetPos = preset.useFixedPosition ? preset.fixedPosition : initialPosition;
        transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref velocity, preset.smoothTime);
        
        Quaternion targetRot = Quaternion.Euler(preset.fixedRotation);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * preset.rotationSpeed);
        
        UpdateZoom(preset, initialZoom);
    }
    
    private void UpdateCountdown()
    {
        Vector3 centerPoint = Vector3.zero;
        
        // Orbit around center
        orbitAngle += countdownPreset.orbitSpeed * Time.unscaledDeltaTime;
        
        float rad = orbitAngle * Mathf.Deg2Rad;
        Vector3 orbitPos = centerPoint + new Vector3(
            Mathf.Sin(rad) * countdownPreset.orbitRadius,
            countdownPreset.orbitHeight,
            Mathf.Cos(rad) * countdownPreset.orbitRadius
        );
        
        transform.position = Vector3.SmoothDamp(transform.position, orbitPos, ref velocity, 0.5f);
        LookAt(centerPoint);
        UpdateZoom(countdownPreset, countdownPreset.maxZoom);
    }
    
    private void UpdateInGame()
    {
        if (targets == null || targets.Count == 0)
        {
            // ReturnToIdle();
            return;
        }
        
        UpdateFollowTargets(inGamePreset);
    }
    
    private void UpdateFocusTarget()
    {
        if (focusTarget == null)
        {
            SetState(CameraState.InGame);
            return;
        }
        
        CameraPreset preset = inGamePreset;
        Vector3 targetPos = focusTarget.position + defaultOffset;
        transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref velocity, preset.smoothTime * 0.5f);
        
        LookAt(focusTarget.position);
        UpdateZoom(preset, victoryZoomIn);
    }
    
    private void UpdateOutOfBounds()
    {
        if (outOfBoundsTarget == null || !isTrackingOutOfBounds)
        {
            SetState(CameraState.InGame);
            return;
        }
        
        // Update out of bounds timer
        outOfBoundsTimer += Time.deltaTime;
        
        // Check if tracking duration has expired
        if (outOfBoundsTimer >= outOfBoundsTrackDuration)
        {
            // Remove the target from tracking and transition back to in-game
            RemoveOutOfBoundsTarget();
            return;
        }
        
        // Chase the out of bounds target dramatically
        Vector3 targetPos = outOfBoundsTarget.transform.position;
        Vector3 offset = defaultOffset;
        offset.y += outOfBoundsZoomOut;
        offset.z -= outOfBoundsZoomOut;
        
        Vector3 desiredPos = targetPos + offset;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, outOfBoundsTrackSpeed);
        
        LookAt(targetPos);
        
        // Zoom out to show the escape
        targetZoom = maxZoom + outOfBoundsZoomOut;
        currentZoom = Mathf.Lerp(currentZoom, targetZoom, zoomDamping);
        mainCamera.orthographicSize = currentZoom;
    }
    
    private void UpdateVictory()
    {
        if (victoryTarget == null)
        {
            SetState(CameraState.InGame);
            return;
        }
        
        var preset = victoryPreset;
        victoryTimer += Time.unscaledDeltaTime;
        
        // Orbit around winner
        orbitAngle += preset.orbitSpeed * Time.unscaledDeltaTime;
        
        float rad = orbitAngle * Mathf.Deg2Rad;
        Vector3 orbitPos = victoryTarget.position + new Vector3(
            Mathf.Sin(rad) * preset.orbitRadius,
            preset.orbitHeight,
            Mathf.Cos(rad) * preset.orbitRadius
        );
        
        transform.position = Vector3.SmoothDamp(transform.position, orbitPos, ref velocity, 0.2f);
        LookAt(victoryTarget.position);
        
        // Zoom in on winner
        UpdateZoom(preset, victoryZoomIn);
        
        // End victory sequence
        if (victoryTimer >= victoryDuration)
        {
            isVictorySequence = false;
            events.OnTransitionCompleted?.Invoke();
            GameManager.Instance.ResetGame();
        }
    }
    
    private void UpdateReplay()
    {
        Vector3 centerPoint = GetCenterPoint();
        
        // Mario Kart style - dynamic angle changes
        if (replayDynamicAngles)
        {
            replayAngleTimer += Time.unscaledDeltaTime;
            if (replayAngleTimer >= replayAngleChangeInterval)
            {
                replayAngleTimer = 0f;
                // Random dramatic angle change
                replayTargetOffset = Random.insideUnitSphere.normalized * Random.Range(2f, 5f);
                replayTargetOffset.y = Mathf.Abs(replayTargetOffset.y); // Keep above
            }
        }
        
        // Smooth orbit with bobbing
        var preset = replayPreset;
        orbitAngle += preset.orbitSpeed * Time.deltaTime;
        
        float rad = orbitAngle * Mathf.Deg2Rad;
        float bob = preset.orbitBobbing 
            ? Mathf.Sin(Time.time * preset.bobFrequency * Mathf.PI * 2f) * preset.bobAmplitude 
            : 0f;
        
        Vector3 orbitPos = centerPoint + new Vector3(
            Mathf.Sin(rad) * preset.orbitRadius,
            preset.orbitHeight + bob,
            Mathf.Cos(rad) * preset.orbitRadius
        ) + replayTargetOffset;
        
        transform.position = Vector3.SmoothDamp(transform.position, orbitPos, ref velocity, preset.smoothTime);
        LookAt(centerPoint);
        
        UpdateDynamicZoom(preset);
    }
    
    private void UpdateSpectator()
    {
        // Free camera controlled by external input
        transform.position = Vector3.Lerp(transform.position, spectatorPosition, Time.deltaTime * spectatorSpeed);
        transform.rotation = Quaternion.Euler(spectatorRotation);
    }
    
    private void UpdateImpactCinematic()
    {
        // Quick zoom and slow-mo for impacts
        if (focusTarget != null)
        {
            Vector3 targetPos = focusTarget.position + defaultOffset * 0.5f;
            transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref velocity, 0.1f);
            LookAt(focusTarget.position);
        }
        
        targetZoom = minZoom - impactZoomAmount;
        currentZoom = Mathf.Lerp(currentZoom, targetZoom, zoomDamping * 2f);
        mainCamera.orthographicSize = Mathf.Max(2f, currentZoom);
    }
    
    private void UpdateOverview()
    {
        var preset = overviewPreset ?? inGamePreset;
        
        Vector3 center = arenaCenter != null ? arenaCenter.position : GetCenterPoint();
        Vector3 targetPos = center + new Vector3(0f, preset.maxZoom, -preset.maxZoom * 0.5f);
        
        transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref velocity, preset.smoothTime);
        LookAt(center);
        
        UpdateZoom(preset, preset.maxZoom);
    }
    
    private void UpdateScripted()
    {
        if (!isFollowingPath || currentPath == null)
        {
            SetState(CameraState.InGame);
            return;
        }
        
        pathTime += currentPath.useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        
        Transform lookTarget = focusTarget != null ? focusTarget : (targets.Count > 0 ? targets[0].transform : null);
        var (pos, rot, zoom) = currentPath.Evaluate(pathTime, lookTarget);
        
        transform.position = pos;
        transform.rotation = rot;
        
        if (mainCamera.orthographic)
            mainCamera.orthographicSize = zoom;
        else
            mainCamera.fieldOfView = zoom;
        
        // Check if path completed
        if (!currentPath.loop && !currentPath.pingPong && pathTime >= currentPath.GetTotalDuration())
        {
            isFollowingPath = false;
            SetState(CameraState.InGame);
        }
    }
    
    private void UpdateFollowTargets(CameraPreset preset, float zoomMultiplier = 1f)
    {
        // if (targets == null || targets.Count == 0)
        // {
        //     ReturnToIdle();
        //     return;
        // }
        foreach (var target in targets)
        {
            Debug.Log($"[UpdateFollowTargets] Target: {target.name}");
        }
        
        Vector3 centerPoint = GetCenterPoint();
        
        // Calculate prediction if enabled
        Vector3 predictedCenter = centerPoint;
        if (preset != null && preset.usePrediction)
        {
            Vector3 averageVelocity = GetAverageTargetVelocity();
            predictedCenter += averageVelocity * preset.predictionTime;
        }
        
        // Calculate dynamic offset
        Vector3 dynamicOffset = preset != null ? preset.positionOffset : defaultOffset;
        dynamicOffset.x -= predictedCenter.x * (preset?.targetOffsetXMultiplier ?? targetOffsetXMult);
        dynamicOffset.y -= predictedCenter.y * (preset?.targetOffsetYMultiplier ?? targetOffsetYMult);
        
        Vector3 desiredPos = predictedCenter + dynamicOffset;
        
        // Apply bounds if set
        if (preset != null && preset.useBounds)
        {
            desiredPos = ClampToBounds(desiredPos, preset.minBounds, preset.maxBounds);
        }
        
        float smoothTime = GetCurrentSmoothTime(preset, desiredPos);
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);
        
        // Look at center
        if (preset == null || preset.lookAtTargets)
        {
            LookAt(predictedCenter);
        }
        
        // Update zoom
        UpdateDynamicZoom(preset, zoomMultiplier);
        UpdateFarClipPlane(true);
    }
    
    private void ReturnToIdle()
    {
        transform.position = Vector3.SmoothDamp(transform.position, initialPosition, ref velocity, defaultSmoothTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, initialRotation, Time.deltaTime * defaultRotationSpeed);
        
        currentZoom = Mathf.Lerp(currentZoom, initialZoom, zoomDamping);
        mainCamera.orthographicSize = currentZoom;
        
        UpdateFarClipPlane(false);
    }
    #endregion

    #region Helper Methods
    private void HandleTargetValidation()
    {
        if (targets.Any(t => t == null || t.CurrentState != BeyState.Spinning))
        {
            if (!isRemovingTarget)
            {
                StartCoroutine(RemoveInvalidTargetsDelayed(0.5f));
            }
        }
        
        // Handle focus on target being removed
        if (targetToRemove != null)
        {
            removalTimer -= Time.deltaTime;
            if (removalTimer <= 0f)
            {
                targets.Remove(targetToRemove);
                targetToRemove = null;
                isRemovingTarget = false;
            }
            else if (currentState == CameraState.InGame)
            {
                // Focus on the dying target briefly
                Vector3 focusPos = targetToRemove.transform.position + defaultOffset;
                transform.position = Vector3.SmoothDamp(transform.position, focusPos, ref velocity, defaultSmoothTime);
                LookAt(targetToRemove.transform.position);
                UpdateDynamicZoom(inGamePreset);
            }
        }
    }
    
    private IEnumerator RemoveInvalidTargetsDelayed(float delay)
    {
        isRemovingTarget = true;
        yield return new WaitForSeconds(delay);
        
        BeyMovement invalidTarget = targets.FirstOrDefault(t => t == null || t.CurrentState != BeyState.Spinning);
        if (invalidTarget != null)
        {
            targetToRemove = invalidTarget;
            removalTimer = timeBeforeRemoval;
        }
        else
        {
            targets.RemoveAll(t => t == null || t.CurrentState != BeyState.Spinning);
            isRemovingTarget = false;
        }
    }
    
    private Vector3 GetCenterPoint()
    {
        if (targets == null || targets.Count == 0)
            return arenaCenter != null ? arenaCenter.position : Vector3.zero;
        
        if (targets.Count == 1)
            return targets[0].transform.position;
        
        var bounds = new Bounds(targets[0].transform.position, Vector3.zero);
        for (int i = 1; i < targets.Count; i++)
        {
            if (targets[i] != null)
                bounds.Encapsulate(targets[i].transform.position);
        }
        
        return bounds.center;
    }
    
    private float GetTargetsSpread()
    {
        if (targets == null || targets.Count <= 1) return minTargetDistance;
        
        var bounds = new Bounds(targets[0].transform.position, Vector3.zero);
        for (int i = 1; i < targets.Count; i++)
        {
            if (targets[i] != null)
                bounds.Encapsulate(targets[i].transform.position);
        }
        
        return bounds.size.magnitude;
    }
    
    private Vector3 GetAverageTargetVelocity()
    {
        if (targets == null || targets.Count == 0) return Vector3.zero;
        
        Vector3 totalVelocity = Vector3.zero;
        int count = 0;
        
        foreach (var target in targets)
        {
            if (target != null && target.TryGetComponent<Rigidbody>(out var rb))
            {
                totalVelocity += rb.linearVelocity;
                count++;
            }
        }
        
        return count > 0 ? totalVelocity / count : Vector3.zero;
    }
    
    private void LookAt(Vector3 target)
    {
        Vector3 direction = (target - transform.position).normalized;
        if (direction.sqrMagnitude < 0.001f) return;
        
        Quaternion targetRot = Quaternion.LookRotation(direction, Vector3.up);
        float speed = activePreset?.rotationSpeed ?? defaultRotationSpeed;
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, speed * Time.deltaTime);
    }
    
    /// <summary>
    /// Calculates the current smooth time based on curve settings.
    /// When curve is enabled, starts smooth and transitions to snappy over time.
    /// </summary>
    private float GetCurrentSmoothTime(CameraPreset preset, Vector3 desiredPosition)
    {
        if (preset == null)
            return defaultSmoothTime;
        
        // If curve-based smooth time is not enabled, use default
        if (!preset.useSmoothTimeCurve)
            return preset.smoothTime;
        
        float distanceToTarget = Vector3.Distance(transform.position, desiredPosition);
        
        // Check if we should start/continue the curve-based transition
        if (!isSmoothTimeCurveActive)
        {
            // Only activate if we're far enough from the target
            if (distanceToTarget >= preset.smoothTimeCurveDistanceThreshold)
            {
                isSmoothTimeCurveActive = true;
                smoothTimeCurveTimer = 0f;
                smoothTimeCurveStartDistance = distanceToTarget;
            }
            else
            {
                // Not far enough, use default smooth time
                return preset.smoothTime;
            }
        }
        
        // Update the curve timer
        smoothTimeCurveTimer += Time.deltaTime;
        
        // Calculate normalized progress (0 to 1)
        float normalizedTime = Mathf.Clamp01(smoothTimeCurveTimer / preset.smoothTimeCurveDuration);
        
        // Evaluate the curve to get the blend factor
        float curveValue = preset.smoothTimeCurve.Evaluate(normalizedTime);
        
        // Interpolate between start (smooth) and end (snappy) based on curve
        float currentSmoothTime = Mathf.Lerp(preset.smoothTimeStart, preset.smoothTimeEnd, curveValue);
        
        // Check if we should deactivate (close enough to target or curve completed)
        if (distanceToTarget < 0.1f || normalizedTime >= 1f)
        {
            isSmoothTimeCurveActive = false;
            smoothTimeCurveTimer = 0f;
        }
        
        return currentSmoothTime;
    }
    
    /// <summary>
    /// Resets the smooth time curve state (call when changing states or targets)
    /// </summary>
    public void ResetSmoothTimeCurve()
    {
        isSmoothTimeCurveActive = false;
        smoothTimeCurveTimer = 0f;
        smoothTimeCurveStartDistance = 0f;
    }
    
    private void UpdateZoom(CameraPreset preset, float targetZoomValue)
    {
        if (preset == null) return;
        
        targetZoom = Mathf.Clamp(targetZoomValue, preset.minZoom, preset.maxZoom);
        currentZoom = Mathf.Lerp(currentZoom, targetZoom, preset.zoomDamping);
        
        if (mainCamera.orthographic)
            mainCamera.orthographicSize = currentZoom;
        else
            mainCamera.fieldOfView = currentZoom * 6f; // Rough conversion
    }
    
    private void UpdateDynamicZoom(CameraPreset preset, float multiplier = 1f)
    {
        if (preset == null || !preset.dynamicZoom)
        {
            currentZoom = Mathf.Lerp(currentZoom, initialZoom * multiplier, zoomDamping);
            mainCamera.orthographicSize = currentZoom;
            return;
        }
        
        float spread = GetTargetsSpread();
        float desiredZoom = Mathf.Lerp(preset.minZoom, preset.maxZoom,
            Mathf.InverseLerp(minTargetDistance, maxTargetDistance, spread));
        
        desiredZoom *= multiplier;
        targetZoom = Mathf.Clamp(desiredZoom, preset.minZoom, preset.maxZoom);
        currentZoom = Mathf.Lerp(currentZoom, targetZoom, preset.zoomDamping);
        
        if (mainCamera.orthographic)
            mainCamera.orthographicSize = currentZoom;
        else
            mainCamera.fieldOfView = currentZoom * 6f;
    }
    
    private void UpdateFarClipPlane(bool hasTargets)
    {
        float targetFar = hasTargets ? farClipPlane : farClipPlane * 0.5f;
        mainCamera.farClipPlane = Mathf.Lerp(mainCamera.farClipPlane, targetFar, farClipSmoothSpeed);
    }
    
    private Vector3 ClampToBounds(Vector3 position, Vector3 min, Vector3 max)
    {
        return new Vector3(
            Mathf.Clamp(position.x, min.x, max.x),
            Mathf.Clamp(position.y, min.y, max.y),
            Mathf.Clamp(position.z, min.z, max.z)
        );
    }
    
    private void CheckOutOfBounds()
    {
        if (currentState != CameraState.InGame) return;
        
        foreach (var target in targets)
        {
            if (target == null) continue;
            
            float distance = arenaCenter != null 
                ? Vector3.Distance(target.transform.position, arenaCenter.position)
                : target.transform.position.magnitude;
            
            if (distance > boundsRadius)
            {
                outOfBoundsTarget = target;
                isTrackingOutOfBounds = true;
                outOfBoundsTimer = 0f; // Reset timer when starting to track
                SetState(CameraState.OutOfBounds, CameraTransition.Snappy, 0.2f);
                return;
            }
        }
        
        // Return from out of bounds if all targets are back
        if (isTrackingOutOfBounds)
        {
            bool allInBounds = true;
            foreach (var target in targets)
            {
                if (target == null) continue;
                
                float distance = arenaCenter != null 
                    ? Vector3.Distance(target.transform.position, arenaCenter.position)
                    : target.transform.position.magnitude;
                
                if (distance > boundsRadius)
                {
                    allInBounds = false;
                    break;
                }
            }
            
            if (allInBounds)
            {
                isTrackingOutOfBounds = false;
                outOfBoundsTarget = null;
                outOfBoundsTimer = 0f;
                SetState(CameraState.InGame, CameraTransition.Smooth);
            }
        }
    }
    
    /// <summary>
    /// Removes the out of bounds target from tracking and transitions back to in-game state
    /// </summary>
    private void RemoveOutOfBoundsTarget()
    {
        if (outOfBoundsTarget.CurrentState != BeyState.Spinning)
        {
            // Remove the target from the targets list
            if (targets.Contains(outOfBoundsTarget))
            {
                targets.Remove(outOfBoundsTarget);
                
                if (logStateChanges)
                {
                    Debug.Log($"[AdvancedCameraController] Removed out of bounds target: {outOfBoundsTarget.name} after {outOfBoundsTrackDuration}s");
                }
            }
        }
        
        // Clean up out of bounds tracking
        isTrackingOutOfBounds = false;
        outOfBoundsTarget = null;
        outOfBoundsTimer = 0f;
        
        // Transition back to in-game state
        SetState(CameraState.InGame, CameraTransition.Smooth);
    }
    
    private void UpdateSecondaryCameras()
    {
        Vector3 mainPos = transform.position;
        Quaternion mainRot = transform.rotation;
        
        foreach (var rig in secondaryCameras)
        {
            if (!rig.ShouldBeActiveInState(currentState))
            {
                if (rig.camera != null) rig.camera.enabled = false;
                continue;
            }
            
            rig.camera.enabled = true;
            rig.UpdateRig(mainPos, mainRot, currentZoom);
        }
    }
    #endregion

    #region Transitions
    private void StartTransition(CameraTransition type, float duration)
    {
        if (transitionCoroutine != null)
            StopCoroutine(transitionCoroutine);
        
        transitionCoroutine = StartCoroutine(TransitionRoutine(type, duration));
    }
    
    private IEnumerator TransitionRoutine(CameraTransition type, float duration)
    {
        isTransitioning = true;
        events.OnTransitionStarted?.Invoke();
        
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        float startZoom = currentZoom;
        
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            
            // Apply easing based on transition type
            t = type switch
            {
                CameraTransition.EaseInOut => transitionCurve.Evaluate(t),
                CameraTransition.Snappy => EaseOutBack(t),
                CameraTransition.ZoomTransition => EaseInOutQuad(t),
                CameraTransition.WhipPan => EaseInOutCubic(t),
                _ => t
            };
            
            yield return null;
        }
        
        isTransitioning = false;
        transitionCoroutine = null;
        events.OnTransitionCompleted?.Invoke();
    }
    
    private float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
    
    private float EaseInOutQuad(float t)
    {
        return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
    }
    
    private float EaseInOutCubic(float t)
    {
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }
    #endregion

    #region Shake System
    /// <summary>
    /// Triggers a camera shake with the specified profile
    /// </summary>
    public void Shake(ShakeProfile profile, Vector3? direction = null)
    {
        ShakePreset preset = profile switch
        {
            ShakeProfile.Light => lightShake,
            ShakeProfile.Medium => mediumShake,
            ShakeProfile.Heavy => heavyShake,
            ShakeProfile.Explosive => explosiveShake,
            _ => mediumShake
        };
        
        ShakeWithPreset(preset, direction);
    }
    
    /// <summary>
    /// Triggers a camera shake with custom parameters
    /// </summary>
    public void Shake(float duration, float magnitude, float rotation = 0f)
    {
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeCoroutine(duration, magnitude, rotation));
    }
    
    /// <summary>
    /// Triggers a camera shake with a preset
    /// </summary>
    public void ShakeWithPreset(ShakePreset preset, Vector3? direction = null)
    {
        if (preset == null) return;
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeWithPresetCoroutine(preset, direction));
    }
    
    /// <summary>
    /// Triggers an impact shake (default medium)
    /// </summary>
    public void ShakeImpact()
    {
        Shake(ShakeProfile.Medium);
    }
    
    /// <summary>
    /// Stops any active shake
    /// </summary>
    public void StopShake()
    {
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeCoroutine = null;
        }
        
        isShaking = false;
        shakeOffset = Vector3.zero;
        shakeRotation = Quaternion.identity;
        events.OnShakeEnded?.Invoke();
    }
    
    private IEnumerator ShakeCoroutine(float duration, float magnitude, float rotation)
    {
        isShaking = true;
        events.OnShakeStarted?.Invoke();
        if(logStateChanges)
            Debug.Log($"[Camera] Shake triggered: {magnitude} magnitude for {duration} seconds");
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            float damper = 1f - Mathf.Clamp01(elapsed / duration);
            
            float x = (Mathf.PerlinNoise(Time.time * 25f, 0f) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(0f, Time.time * 25f) - 0.5f) * 2f;
            float z = (Mathf.PerlinNoise(Time.time * 25f, Time.time * 25f) - 0.5f) * 2f;
            
            shakeOffset = new Vector3(x, y, 0f) * magnitude * damper;
            shakeRotation = Quaternion.Euler(0f, 0f, z * rotation * damper);
            
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        
        shakeOffset = Vector3.zero;
        shakeRotation = Quaternion.identity;
        isShaking = false;
        shakeCoroutine = null;
        events.OnShakeEnded?.Invoke();
    }
    
    private IEnumerator ShakeWithPresetCoroutine(ShakePreset preset, Vector3? direction)
    { 
        isShaking = true;
        events.OnShakeStarted?.Invoke();
        
        float elapsed = 0f;
        Vector3 shakeDir = direction ?? Vector3.zero;
        
        while (elapsed < preset.duration)
        {
            float t = elapsed / preset.duration;
            float damper = preset.decayCurve.Evaluate(t);
            
            float noiseX = (Mathf.PerlinNoise(Time.time * preset.frequency, 0f) - 0.5f) * 2f;
            float noiseY = (Mathf.PerlinNoise(0f, Time.time * preset.frequency) - 0.5f) * 2f;
            float noiseZ = (Mathf.PerlinNoise(Time.time * preset.frequency, Time.time * preset.frequency) - 0.5f) * 2f;
            
            Vector3 randomShake = new Vector3(noiseX, noiseY, 0f);
            
            if (preset.directionalShake && shakeDir != Vector3.zero)
            {
                randomShake = Vector3.Lerp(randomShake, shakeDir.normalized, preset.directionalInfluence);
            }
            
            shakeOffset = randomShake * preset.positionMagnitude * damper;
            shakeRotation = Quaternion.Euler(0f, 0f, noiseZ * preset.rotationMagnitude * damper);
            
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        
        shakeOffset = Vector3.zero;
        shakeRotation = Quaternion.identity;
        isShaking = false;
        shakeCoroutine = null;
        events.OnShakeEnded?.Invoke();
    }
    #endregion

    #region Public API - Targets
    /// <summary>
    /// Finds all BeyMovement targets in the scene
    /// </summary>
    public void FindTargets()
    {
        targets = FindObjectsByType<BeyMovement>(FindObjectsSortMode.None).ToList();
    }
    
    /// <summary>
    /// Starts following found targets
    /// </summary>
    public void StartFollow()
    {
        FindTargets();
        SetState(CameraState.InGame);
    }

    public void StartCountdown()
    {
        FindTargets();
        SetState(CameraState.Countdown);
    }
    
    /// <summary>
    /// Adds a target to follow
    /// </summary>
    public void AddTarget(BeyMovement target)
    {
        Debug.Log($"[AdvancedCameraController] Adding target: {target.name}");
        if (target == null || targets.Contains(target))
        {
            Debug.LogWarning($"[AdvancedCameraController] Attempted to add null or duplicate target: {target?.name}");
            return;
        }
        
        targets.Add(target);
        Debug.Log($"[AdvancedCameraController] Target added successfully. Total targets: {targets.Count}");
        events.OnTargetChanged?.Invoke(target.transform);
    }
    
    /// <summary>
    /// Removes a target from following
    /// </summary>
    public void RemoveTarget(BeyMovement target)
    {
        if (target == null) return;
        targets.Remove(target);
    }
    
    /// <summary>
    /// Clears all targets
    /// </summary>
    public void ClearTargets()
    {
        targets.Clear();
    }
    
    /// <summary>
    /// Sets a specific focus target
    /// </summary>
    public void SetFocusTarget(Transform target)
    {
        focusTarget = target;
        events.OnTargetChanged?.Invoke(target);
    }
    #endregion

    #region Public API - Cinematic
    /// <summary>
    /// Triggers the victory cinematic sequence
    /// </summary>
    public void TriggerVictory(Transform winner, float slowMoScale = -1f)
    {
        if (winner == null) return;
        
        victoryTarget = winner;
        focusTarget = winner;
        victoryTimer = 0f;
        
        SetState(CameraState.Victory, CameraTransition.EaseInOut, 0.5f);
        
        // Apply slow-mo if requested
        if (slowMoScale < 0f) slowMoScale = victorySlowMoScale;
        if (slowMoScale > 0f && slowMoScale < 1f)
        {
            Time.timeScale = slowMoScale;
        }
    }
    
    /// <summary>
    /// Triggers an impact cinematic
    /// </summary>
    public void TriggerImpactCinematic(Transform impactPoint, float duration = -1f)
    {
        if (impactPoint == null) return;
        
        focusTarget = impactPoint;
        SetState(CameraState.ImpactCinematic);
        
        // Auto-return after duration
        if (duration < 0f) duration = impactDuration;
        StartCoroutine(ReturnFromCinematicAfter(duration));
    }
    
    private IEnumerator ReturnFromCinematicAfter(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        SetState(CameraState.InGame, CameraTransition.Smooth);
    }
    
    /// <summary>
    /// Starts the replay camera mode
    /// </summary>
    public void StartReplayMode()
    {
        SetState(CameraState.Replay, CameraTransition.Smooth);
    }
    
    /// <summary>
    /// Stops replay mode and returns to normal
    /// </summary>
    public void StopReplayMode()
    {
        SetState(CameraState.InGame, CameraTransition.Smooth);
    }
    
    /// <summary>
    /// Plays a camera path
    /// </summary>
    public void PlayPath(CameraPath path)
    {
        if (path == null) return;
        
        currentPath = path;
        pathTime = 0f;
        isFollowingPath = true;
        SetState(CameraState.Scripted, CameraTransition.Cut);
    }
    
    /// <summary>
    /// Stops the current camera path
    /// </summary>
    public void StopPath()
    {
        isFollowingPath = false;
        currentPath = null;
        SetState(CameraState.InGame, CameraTransition.Smooth);
    }
    #endregion

    #region Public API - Spectator
    /// <summary>
    /// Enters spectator mode
    /// </summary>
    public void EnterSpectatorMode()
    {
        SetState(CameraState.Spectator, CameraTransition.Smooth);
    }
    
    /// <summary>
    /// Updates spectator camera position (call from input system)
    /// </summary>
    public void UpdateSpectatorInput(Vector3 movement, Vector2 rotation)
    {
        if (currentState != CameraState.Spectator) return;
        
        spectatorPosition += transform.TransformDirection(movement) * spectatorSpeed * Time.unscaledDeltaTime;
        spectatorRotation += new Vector3(-rotation.y, rotation.x, 0f);
        spectatorRotation.x = Mathf.Clamp(spectatorRotation.x, -89f, 89f);
    }
    
    /// <summary>
    /// Exits spectator mode
    /// </summary>
    public void ExitSpectatorMode()
    {
        SetState(previousState, CameraTransition.Smooth);
    }
    #endregion

    #region Public API - Secondary Cameras
    /// <summary>
    /// Adds a secondary camera rig
    /// </summary>
    public void AddSecondaryCamera(CameraRig rig)
    {
        if (rig == null || secondaryCameras.Contains(rig)) return;
        secondaryCameras.Add(rig);
    }
    
    /// <summary>
    /// Removes a secondary camera rig
    /// </summary>
    public void RemoveSecondaryCamera(CameraRig rig)
    {
        if (rig == null) return;
        rig.ReleaseRenderTexture();
        secondaryCameras.Remove(rig);
    }
    
    /// <summary>
    /// Gets a secondary camera's render texture by name
    /// </summary>
    public RenderTexture GetSecondaryRenderTexture(string rigName)
    {
        var rig = secondaryCameras.FirstOrDefault(r => r.rigName == rigName);
        return rig?.renderTexture;
    }
    
    /// <summary>
    /// Sets up all secondary camera render textures
    /// </summary>
    public void SetupAllRenderTextures(int width = 512, int height = 512)
    {
        foreach (var rig in secondaryCameras)
        {
            rig.SetupRenderTexture(width, height);
        }
    }
    #endregion

    #region Public API - Effects
    /// <summary>
    /// Triggers a freeze frame effect
    /// </summary>
    public void FreezeFrame(float duration, float timeScale = 0f)
    {
        StartCoroutine(FreezeFrameCoroutine(duration, timeScale));
    }
    
    private IEnumerator FreezeFrameCoroutine(float duration, float timeScale)
    {
        float storedScale = Time.timeScale;
        Time.timeScale = timeScale;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = storedScale;
    }
    
    /// <summary>
    /// Punches the camera in a direction (quick offset and return)
    /// </summary>
    public void Punch(Vector3 direction, float magnitude = 0.5f, float duration = 0.2f)
    {
        StartCoroutine(PunchCoroutine(direction.normalized * magnitude, duration));
    }
    
    private IEnumerator PunchCoroutine(Vector3 offset, float duration)
    {
        Vector3 originalPos = transform.position;
        float elapsed = 0f;
        
        // Quick out
        while (elapsed < duration * 0.3f)
        {
            float t = elapsed / (duration * 0.3f);
            transform.position = Vector3.Lerp(originalPos, originalPos + offset, t);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        
        // Slow return
        elapsed = 0f;
        Vector3 punchedPos = transform.position;
        while (elapsed < duration * 0.7f)
        {
            float t = elapsed / (duration * 0.7f);
            t = EaseOutBack(t);
            transform.position = Vector3.Lerp(punchedPos, originalPos, t);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        
        transform.position = originalPos;
    }
    #endregion

    #region Debug
    void OnDrawGizmos()
    {
        if (!showDebugGizmos) return;
        
        // Draw bounds radius
        Gizmos.color = Color.yellow;
        Vector3 center = arenaCenter != null ? arenaCenter.position : Vector3.zero;
        Gizmos.DrawWireSphere(center, boundsRadius);
        
        // Draw targets
        Gizmos.color = Color.green;
        if (targets != null)
        {
            foreach (var target in targets)
            {
                if (target != null)
                {
                    Gizmos.DrawWireSphere(target.transform.position, 0.5f);
                }
            }
        }
        
        // Draw center point
        Gizmos.color = Color.cyan;
        if (Application.isPlaying)
        {
            Gizmos.DrawWireSphere(GetCenterPoint(), 0.3f);
        }
        
        // Draw camera frustum
        if (mainCamera != null)
        {
            Gizmos.color = Color.white;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawFrustum(Vector3.zero, mainCamera.fieldOfView, mainCamera.farClipPlane, mainCamera.nearClipPlane, mainCamera.aspect);
        }
    }
    #endregion
}

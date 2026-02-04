using UnityEngine;

/// <summary>
/// Scriptable Object defining camera behavior presets for different states
/// </summary>
[CreateAssetMenu(fileName = "CameraPreset", menuName = "Camera System/Camera Preset")]
public class CameraPreset : ScriptableObject
{
    [Header("Position & Rotation")]
    [Tooltip("Offset from target or fixed position depending on mode")]
    public Vector3 positionOffset = new Vector3(0f, 10f, -15f);
    
    [Tooltip("Fixed world position (used when useFixedPosition is true)")]
    public Vector3 fixedPosition = Vector3.zero;
    
    [Tooltip("Use fixed position instead of offset from targets")]
    public bool useFixedPosition = false;
    
    [Tooltip("Fixed rotation (Euler angles)")]
    public Vector3 fixedRotation = new Vector3(30f, 0f, 0f);
    
    [Tooltip("Should the camera look at targets")]
    public bool lookAtTargets = true;
    
    [Header("Movement")]
    [Tooltip("How fast the camera moves to desired position")]
    [Range(0.01f, 2f)]
    public float smoothTime = 0.3f;
    
    [Tooltip("Enable curve-based smooth time that transitions from smooth to snappy")]
    public bool useSmoothTimeCurve = false;
    
    [Tooltip("Starting smooth time (at the beginning of transition, typically smoother/higher value)")]
    [Range(0.01f, 2f)]
    public float smoothTimeStart = 0.8f;
    
    [Tooltip("Ending smooth time (at the end of transition, typically snappier/lower value)")]
    [Range(0.01f, 2f)]
    public float smoothTimeEnd = 0.1f;
    
    [Tooltip("Duration over which the smooth time transitions from start to end")]
    [Range(0.1f, 5f)]
    public float smoothTimeCurveDuration = 1.5f;
    
    [Tooltip("Curve controlling the transition from smoothTimeStart to smoothTimeEnd. X = normalized time (0-1), Y = blend factor (0=start, 1=end)")]
    public AnimationCurve smoothTimeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    
    [Tooltip("Distance threshold to trigger curve-based smooth time (only applies when camera is far from target)")]
    public float smoothTimeCurveDistanceThreshold = 5f;
    
    [Tooltip("How fast the camera rotates")]
    [Range(0.1f, 20f)]
    public float rotationSpeed = 5f;
    
    [Tooltip("Enable predictive look-ahead based on target velocity")]
    public bool usePrediction = false;
    
    [Tooltip("How far ahead to predict (seconds)")]
    [Range(0f, 2f)]
    public float predictionTime = 0.5f;
    
    [Header("Zoom")]
    [Tooltip("Minimum orthographic size / FOV")]
    public float minZoom = 5f;
    
    [Tooltip("Maximum orthographic size / FOV")]
    public float maxZoom = 20f;
    
    [Tooltip("Enable dynamic zoom based on target spread")]
    public bool dynamicZoom = true;
    
    [Tooltip("Zoom smoothing")]
    [Range(0.01f, 1f)]
    public float zoomDamping = 0.1f;
    
    [Header("Dynamic Offset")]
    [Tooltip("Multiplier for X offset based on target position")]
    [Range(0f, 1f)]
    public float targetOffsetXMultiplier = 0.3f;
    
    [Tooltip("Multiplier for Y offset based on target position")]
    [Range(0f, 1f)]
    public float targetOffsetYMultiplier = 0.2f;
    
    [Header("Orbit (for Victory/Replay)")]
    [Tooltip("Enable orbital movement around target")]
    public bool enableOrbit = false;
    
    [Tooltip("Orbit speed in degrees per second")]
    public float orbitSpeed = 30f;
    
    [Tooltip("Orbit radius")]
    public float orbitRadius = 10f;
    
    [Tooltip("Orbit height")]
    public float orbitHeight = 5f;
    
    [Tooltip("Enable vertical bobbing during orbit")]
    public bool orbitBobbing = false;
    
    [Tooltip("Bobbing amplitude")]
    public float bobAmplitude = 1f;
    
    [Tooltip("Bobbing frequency")]
    public float bobFrequency = 0.5f;
    
    [Header("Effects")]
    [Tooltip("Far clipping plane for this state")]
    public float farClipPlane = 200f;
    
    [Tooltip("Enable depth of field effect")]
    public bool enableDOF = false;
    
    [Tooltip("DOF focus distance")]
    public float dofFocusDistance = 10f;
    
    [Header("Boundaries")]
    [Tooltip("Clamp camera within these bounds")]
    public bool useBounds = false;
    
    [Tooltip("Minimum position bounds")]
    public Vector3 minBounds = new Vector3(-50f, 0f, -50f);
    
    [Tooltip("Maximum position bounds")]
    public Vector3 maxBounds = new Vector3(50f, 30f, 50f);
}

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }
    [Header("Targets")]
    public List<BeyMovement> targets = new List<BeyMovement>();

    [Header("Follow")]
    public Vector3 offset = new Vector3(0f, 5f, -10f);
    public float smoothTime = 0.25f;
    public float targetOffsetXMultiplier = 0.5f;
    public float targetOffsetYMultiplier = 0.5f;
    public float rotationSmoothSpeed = 5f; // tweak to make rotation faster/slower

    [Header("Zoom")]
    public float minZoom = 5f;
    public float maxZoom = 15f;
    public float zoomDamping = 0.1f;
    public float minTargetDistance = 2f;
    public float maxTargetDistance = 20f;

    [Header("Shake")]
    public float defaultShakeDuration = 0.4f;
    public float defaultShakeMagnitude = 0.6f;
    public float defaultShakeRotation = 5f;

    [Header("Far Clipping Plane")]
    public float focusedFarClippingPlane = 200f;
    public float farClippingPlaneSmoothSpeed = 0.1f;

    Vector3 velocity = Vector3.zero;
    float currentZoom;
    float initialZoom;
    float initialFarClippingPlane;
    float currentFarClippingPlane;
    Camera mainCamera;
    Coroutine shakeCoroutine;
    Vector3 initialPosition = Vector3.zero;
    BeyMovement targetToRemove = null;
    float timeBeforeRemoval = 0.2f;
    float removalTimer = 0f;

    // void Awake()
    // {
    //     Instance = this;
    //     mainCamera = GetComponent<Camera>();
    //     currentZoom = mainCamera.orthographicSize;
    //     initialZoom = mainCamera.orthographicSize;
    //     initialFarClippingPlane = mainCamera.farClipPlane;
    //     currentFarClippingPlane = initialFarClippingPlane;
    // }
    // void Start()
    // {
    //     initialPosition = transform.position;
    // }

    // void FindTargets()
    // {
    //     targets = FindObjectsByType<BeyMovement>(FindObjectsSortMode.None).ToList();
    // }
    // bool isRemovingTarget = false;
    // IEnumerator RemoveInvalidTargetsDelayed(float delay)
    // {
    //     isRemovingTarget = true;
    //     yield return new WaitForSeconds(delay);
        
    //     // Find first invalid target to focus on
    //     BeyMovement invalidTarget = targets.FirstOrDefault(t => t == null || t.CurrentState != BeyState.Spinning);
    //     if (invalidTarget != null)
    //     {
    //         targetToRemove = invalidTarget;
    //         removalTimer = timeBeforeRemoval;
    //     }
    //     else
    //     {
    //         targets.RemoveAll(t => t == null || t.CurrentState != BeyState.Spinning);
    //         isRemovingTarget = false;
    //     }
    // }
    // void LateUpdate()
    // {

    //     if (targets.Any(t => t == null || t.CurrentState != BeyState.Spinning))
    //     {
    //         if (!isRemovingTarget)
    //         {
    //             StartCoroutine(RemoveInvalidTargetsDelayed(0.5f));
    //         }
    //     }

    //     // Handle focusing on target being removed
    //     if (targetToRemove != null)
    //     {
    //         removalTimer -= Time.deltaTime;
    //         if (removalTimer <= 0f)
    //         {
    //             targets.Remove(targetToRemove);
    //             targetToRemove = null;
    //             isRemovingTarget = false;
    //         }
    //         else
    //         {
    //             // Focus on the target being removed
    //             Vector3 focusPosition = targetToRemove.transform.position;
    //             Vector3 dynamicOffset = offset;
                
    //             Vector3 desiredPosition = focusPosition + dynamicOffset;
    //             transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
                
    //             UpdateDynamicZoom();
    //             UpdateFarClippingPlane(true);
    //             LookAtTargets(focusPosition);
    //             return;
    //         }
    //     }

    //     if (targets == null || targets.Count == 0)
    //     {
    //         if( GameManager.Instance.CurrentState != GameManager.GameStates.InGame)
    //         {
    //             // During non-playing states, keep camera at initial position and zoom
    //             transform.position = Vector3.SmoothDamp(transform.position, initialPosition, ref velocity, smoothTime);
    //             currentZoom = Mathf.Lerp(currentZoom, initialZoom, 0.2f);
    //             mainCamera.orthographicSize = currentZoom;
    //             transform.rotation = Quaternion.Euler(0f, 0f, 0f);
    //             UpdateFarClippingPlane(false);
    //             return;
    //         }
    //         transform.position = Vector3.SmoothDamp(transform.position, Vector3.up * 10f, ref velocity, smoothTime);
    //         UpdateFarClippingPlane(false);
    //         return;
    //     }

    //     if (targets.Count == 0) {
    //         UpdateFarClippingPlane(false);
    //         return;
    //     }

    //     Vector3 centerPoint = GetCenterPoint();
        
    //     // Calculate dynamic offset based on center point position
    //     Vector3 dynamicOffset2 = offset;
    //     dynamicOffset2.x -= centerPoint.x * targetOffsetXMultiplier;
    //     dynamicOffset2.y -= centerPoint.y * targetOffsetYMultiplier;
        
    //     Vector3 desiredPosition2 = centerPoint + dynamicOffset2;
    //     transform.position = Vector3.SmoothDamp(transform.position, desiredPosition2, ref velocity, smoothTime);
        
    //     UpdateDynamicZoom();
    //     UpdateFarClippingPlane(true);
    //     // Look at center point and rotate based on target positions
    //     LookAtTargets(centerPoint);
    // }

    // void UpdateDynamicZoom()
    // {
    //     float targetDistance = GetTargetsSpread();
    //     float desiredZoom = Mathf.Lerp(minZoom, maxZoom, 
    //         Mathf.InverseLerp(minTargetDistance, maxTargetDistance, targetDistance));
        
    //     currentZoom = Mathf.Lerp(currentZoom, desiredZoom, zoomDamping);
    //     mainCamera.orthographicSize = currentZoom;
    // }

    // void UpdateFarClippingPlane(bool hasTargets)
    // {
    //     float targetFarClippingPlane = hasTargets ? focusedFarClippingPlane : initialFarClippingPlane;
    //     currentFarClippingPlane = Mathf.Lerp(currentFarClippingPlane, targetFarClippingPlane, farClippingPlaneSmoothSpeed);
    //     mainCamera.farClipPlane = currentFarClippingPlane;
    // }

    // void LookAtTargets(Vector3 centerPoint)
    // {
    //     // Calculate direction from camera to center point
    //     Vector3 directionToCenter = (centerPoint - transform.position).normalized;
        
    //     // Create rotation that looks at center point
    //     // Smoothly rotate to look at center
    //     Quaternion targetRotation = Quaternion.LookRotation(directionToCenter, Vector3.up);
    //     transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSmoothSpeed * Time.deltaTime);

    //     // If you want to lock pitch/yaw and only rotate around Z (2D style), uncomment:
    //     // Vector3 e = transform.rotation.eulerAngles;
    //     // transform.rotation = Quaternion.Euler(0f, 0f, e.z);
    // }

    // float GetTargetsSpread()
    // {
    //     if (targets.Count <= 1) return minTargetDistance;

    //     var bounds = new Bounds(targets[0].transform.position, Vector3.zero);
    //     for (int i = 1; i < targets.Count; i++)
    //         bounds.Encapsulate(targets[i].transform.position);

    //     return bounds.size.magnitude;
    // }

    // public void StartFollow()
    // {
    //     FindTargets();
    // }

    // Vector3 GetCenterPoint()
    // {
    //     if (targets.Count == 1)
    //         return targets[0].transform.position;

    //     var bounds = new Bounds(targets[0].transform.position, Vector3.zero);
    //     for (int i = 1; i < targets.Count; i++)
    //         bounds.Encapsulate(targets[i].transform.position);

    //     return bounds.center;
    // }

    // public void AddTarget(BeyMovement t)
    // {
    //     if (t == null) return;
    //     if (!targets.Contains(t)) targets.Add(t);
    // }

    // public void RemoveTarget(BeyMovement t)
    // {
    //     if (t == null) return;
    //     targets.Remove(t);
    // }

    // public void ClearTargets()
    // {
    //     targets.Clear();
    // }

    // public void Shake(float duration, float magnitude, float rotation = 0f)
    // {
    //     if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
    //     shakeCoroutine = StartCoroutine(ShakeCoroutine(duration, magnitude, rotation));
    // }

    // public void ShakeImpact()
    // {
    //     Shake(defaultShakeDuration, defaultShakeMagnitude, defaultShakeRotation);
    // }

    // IEnumerator ShakeCoroutine(float duration, float magnitude, float rotation)
    // {
    //     float elapsed = 0f;
    //     Vector3 originalPos = transform.localPosition;
    //     Quaternion originalRot = transform.localRotation;
    //     Vector3 shakeVelocity = Vector3.zero;
    //     float rotationVelocityZ = 0f;

    //     while (elapsed < duration)
    //     {
    //         float damper = 1f - Mathf.Clamp01(elapsed / duration);
    //         float x = (Mathf.PerlinNoise(Time.time * 20f, 0f) - 0.5f) * 2f;
    //         float y = (Mathf.PerlinNoise(0f, Time.time * 20f) - 0.5f) * 2f;
    //         float z = (Mathf.PerlinNoise(Time.time * 20f, Time.time * 20f) - 0.5f) * 2f;
            
    //         Vector3 targetShakeOffset = new Vector3(x, y, 0f) * magnitude * damper;
    //         float targetRotation = z * rotation * damper;

    //         // Smooth damping for position and rotation
    //         Vector3 smoothedShake = Vector3.SmoothDamp(transform.localPosition - originalPos, targetShakeOffset, ref shakeVelocity, 0.05f);
    //         float smoothedRotation = Mathf.SmoothDamp(0f, targetRotation, ref rotationVelocityZ, 0.05f);

    //         transform.localPosition = originalPos + smoothedShake;
    //         transform.localRotation = originalRot * Quaternion.Euler(0f, 0f, smoothedRotation);
            
    //         elapsed += Time.unscaledDeltaTime;
    //         yield return null;
    //     }

    //     transform.localPosition = originalPos;
    //     transform.localRotation = originalRot;
    //     shakeCoroutine = null;
    // }

    // public void FreezeFrame(float duration, float timeScale = 0f)
    // {
    //     StartCoroutine(FreezeCoroutine(duration, timeScale));
    // }

    // IEnumerator FreezeCoroutine(float duration, float timeScale)
    // {
    //     float storedTimeScale = Time.timeScale;
    //     Time.timeScale = timeScale;
    //     yield return new WaitForSecondsRealtime(duration);
    //     Time.timeScale = storedTimeScale;
    // }
}
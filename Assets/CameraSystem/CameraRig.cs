using UnityEngine;

/// <summary>
/// Represents a secondary camera rig for render textures or picture-in-picture
/// </summary>
[System.Serializable]
public class CameraRig
{
    [Header("Identification")]
    public string rigName = "Secondary Camera";
    public int rigId = 0;
    
    [Header("Camera Reference")]
    public Camera camera;
    public RenderTexture renderTexture;
    
    [Header("Behavior")]
    [Tooltip("Which state this rig follows")]
    public CameraState followState = CameraState.InGame;
    
    [Tooltip("Specific target to follow (null = follow main camera targets)")]
    public Transform specificTarget;
    
    [Tooltip("Use independent settings or mirror main camera")]
    public bool independentSettings = false;
    
    [Header("Position Settings (if independent)")]
    public Vector3 offset = new Vector3(0f, 5f, -10f);
    public float smoothTime = 0.3f;
    public bool lookAtTarget = true;
    
    [Header("Fixed Angle Mode")]
    public bool useFixedAngle = false;
    public Vector3 fixedPosition = new Vector3(0f, 20f, 0f);
    public Vector3 fixedRotation = new Vector3(90f, 0f, 0f);
    
    [Header("Activation")]
    public bool isActive = true;
    public CameraState[] activeInStates = new CameraState[] { CameraState.InGame };
    
    // Runtime
    [HideInInspector] public Vector3 velocity;
    [HideInInspector] public float currentZoom;
    
    /// <summary>
    /// Checks if this rig should be active in the given state
    /// </summary>
    public bool ShouldBeActiveInState(CameraState state)
    {
        if (!isActive || camera == null) return false;
        
        foreach (var s in activeInStates)
        {
            if (s == state) return true;
        }
        return false;
    }
    
    /// <summary>
    /// Updates the camera rig position
    /// </summary>
    public void UpdateRig(Vector3 targetPosition, Quaternion targetRotation, float zoom)
    {
        if (camera == null) return;
        
        if (useFixedAngle)
        {
            camera.transform.position = fixedPosition;
            camera.transform.rotation = Quaternion.Euler(fixedRotation);
        }
        else if (independentSettings && specificTarget != null)
        {
            Vector3 desiredPos = specificTarget.position + offset;
            camera.transform.position = Vector3.SmoothDamp(
                camera.transform.position, desiredPos, ref velocity, smoothTime);
            
            if (lookAtTarget)
            {
                Quaternion targetRot = Quaternion.LookRotation(
                    specificTarget.position - camera.transform.position);
                camera.transform.rotation = Quaternion.Slerp(
                    camera.transform.rotation, targetRot, Time.deltaTime * 5f);
            }
        }
        else
        {
            // Mirror main camera with offset
            camera.transform.position = Vector3.SmoothDamp(
                camera.transform.position, targetPosition + offset, ref velocity, smoothTime);
            camera.transform.rotation = targetRotation;
        }
        
        if (camera.orthographic)
        {
            currentZoom = Mathf.Lerp(currentZoom, zoom, 0.1f);
            camera.orthographicSize = currentZoom;
        }
    }
    
    /// <summary>
    /// Sets up the render texture
    /// </summary>
    public void SetupRenderTexture(int width, int height)
    {
        if (camera == null) return;
        
        if (renderTexture != null)
        {
            renderTexture.Release();
        }
        
        renderTexture = new RenderTexture(width, height, 24);
        renderTexture.name = $"{rigName}_RT";
        camera.targetTexture = renderTexture;
    }
    
    /// <summary>
    /// Releases the render texture
    /// </summary>
    public void ReleaseRenderTexture()
    {
        if (renderTexture != null)
        {
            camera.targetTexture = null;
            renderTexture.Release();
            Object.Destroy(renderTexture);
            renderTexture = null;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Helper component to display a secondary camera's render texture on a UI RawImage
/// Great for mini-maps, picture-in-picture, or replay monitors
/// </summary>
[RequireComponent(typeof(RawImage))]
public class CameraRenderTextureDisplay : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private string rigName = "Secondary Camera";
    [SerializeField] private int textureWidth = 512;
    [SerializeField] private int textureHeight = 512;
    [SerializeField] private bool autoConnect = true;
    
    [Header("Display Settings")]
    [SerializeField] private bool showOnlyInStates;
    [SerializeField] private CameraState[] visibleInStates = new CameraState[] { CameraState.InGame, CameraState.Replay };
    
    private RawImage rawImage;
    private RenderTexture connectedTexture;
    
    void Awake()
    {
        rawImage = GetComponent<RawImage>();
    }
    
    void Start()
    {
        if (autoConnect)
        {
            ConnectToRig();
        }
    }
    
    void Update()
    {
        if (showOnlyInStates && AdvancedCameraController.Instance != null)
        {
            bool shouldShow = false;
            var currentState = AdvancedCameraController.Instance.CurrentState;
            
            foreach (var state in visibleInStates)
            {
                if (state == currentState)
                {
                    shouldShow = true;
                    break;
                }
            }
            
            rawImage.enabled = shouldShow;
        }
    }
    
    /// <summary>
    /// Connects to the camera rig's render texture
    /// </summary>
    public void ConnectToRig()
    {
        if (AdvancedCameraController.Instance == null)
        {
            Debug.LogWarning("CameraRenderTextureDisplay: AdvancedCameraController not found!");
            return;
        }
        
        connectedTexture = AdvancedCameraController.Instance.GetSecondaryRenderTexture(rigName);
        
        if (connectedTexture != null)
        {
            rawImage.texture = connectedTexture;
        }
        else
        {
            Debug.LogWarning($"CameraRenderTextureDisplay: Rig '{rigName}' not found!");
        }
    }
    
    /// <summary>
    /// Creates and assigns a new render texture
    /// </summary>
    public void CreateRenderTexture()
    {
        if (connectedTexture != null)
        {
            connectedTexture.Release();
        }
        
        connectedTexture = new RenderTexture(textureWidth, textureHeight, 24);
        connectedTexture.name = $"{rigName}_Display_RT";
        rawImage.texture = connectedTexture;
    }
    
    /// <summary>
    /// Gets the connected render texture
    /// </summary>
    public RenderTexture GetRenderTexture() => connectedTexture;
    
    void OnDestroy()
    {
        // Don't destroy the texture here as it's managed by the CameraRig
        rawImage.texture = null;
    }
}

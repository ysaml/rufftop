using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Creates a dynamic split-screen effect for close combat or multiple bey tracking
/// Smoothly blends between full view and split view based on bey positions
/// </summary>
public class DynamicSplitScreen : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AdvancedCameraController mainController;
    [SerializeField] private Camera splitCameraA;
    [SerializeField] private Camera splitCameraB;
    
    [Header("Split Settings")]
    [SerializeField] private float splitThreshold = 15f; // Distance to trigger split
    [SerializeField] private float blendSpeed = 3f;
    [SerializeField] private float splitMargin = 0.02f; // Gap between split views
    
    [Header("Split Style")]
    [SerializeField] private SplitStyle style = SplitStyle.Vertical;
    [SerializeField] private bool dynamicOrientation = true; // Auto-choose based on positions
    
    [Header("UI")]
    [SerializeField] private RawImage dividerLine;
    [SerializeField] private float dividerWidth = 4f;
    
    public enum SplitStyle
    {
        Vertical,   // Left/Right
        Horizontal, // Top/Bottom
        Diagonal    // Corner split
    }
    
    private float currentSplitAmount = 0f;
    private bool isSplit = false;
    private Transform targetA;
    private Transform targetB;
    
    void Start()
    {
        if (mainController == null)
            mainController = AdvancedCameraController.Instance;
        
        // Initialize split cameras
        SetupSplitCameras();
    }
    
    void SetupSplitCameras()
    {
        if (splitCameraA != null)
        {
            splitCameraA.enabled = false;
            splitCameraA.rect = new Rect(0f, 0f, 0.5f - splitMargin, 1f);
        }
        
        if (splitCameraB != null)
        {
            splitCameraB.enabled = false;
            splitCameraB.rect = new Rect(0.5f + splitMargin, 0f, 0.5f - splitMargin, 1f);
        }
        
        // Hide divider initially
        if (dividerLine != null)
        {
            dividerLine.gameObject.SetActive(false);
        }
    }
    
    void LateUpdate()
    {
        if (mainController == null || mainController.Targets.Count < 2) 
        {
            DisableSplit();
            return;
        }
        
        // Get primary targets
        targetA = mainController.Targets[0]?.transform;
        targetB = mainController.Targets[1]?.transform;
        
        if (targetA == null || targetB == null)
        {
            DisableSplit();
            return;
        }
        
        // Calculate distance
        float distance = Vector3.Distance(targetA.position, targetB.position);
        
        // Determine if split is needed
        bool shouldSplit = distance > splitThreshold;
        
        // Smooth blend
        float targetAmount = shouldSplit ? 1f : 0f;
        currentSplitAmount = Mathf.Lerp(currentSplitAmount, targetAmount, Time.deltaTime * blendSpeed);
        
        // Apply split
        if (currentSplitAmount > 0.01f)
        {
            EnableSplit();
            UpdateSplitCameras();
        }
        else
        {
            DisableSplit();
        }
    }
    
    void EnableSplit()
    {
        if (isSplit) return;
        
        isSplit = true;
        
        if (splitCameraA != null) splitCameraA.enabled = true;
        if (splitCameraB != null) splitCameraB.enabled = true;
        
        if (dividerLine != null)
        {
            dividerLine.gameObject.SetActive(true);
        }
        
        // Reduce main camera view or disable
        if (mainController != null)
        {
            mainController.MainCamera.enabled = false;
        }
    }
    
    void DisableSplit()
    {
        if (!isSplit) return;
        
        isSplit = false;
        
        if (splitCameraA != null) splitCameraA.enabled = false;
        if (splitCameraB != null) splitCameraB.enabled = false;
        
        if (dividerLine != null)
        {
            dividerLine.gameObject.SetActive(false);
        }
        
        // Restore main camera
        if (mainController != null)
        {
            mainController.MainCamera.enabled = true;
        }
    }
    
    void UpdateSplitCameras()
    {
        // Determine split orientation
        SplitStyle currentStyle = style;
        if (dynamicOrientation)
        {
            Vector3 delta = targetB.position - targetA.position;
            currentStyle = Mathf.Abs(delta.x) > Mathf.Abs(delta.z) 
                ? SplitStyle.Vertical 
                : SplitStyle.Horizontal;
        }
        
        // Apply viewport rects based on style and blend amount
        UpdateViewportRects(currentStyle);
        
        // Update camera positions
        UpdateCameraPositions();
        
        // Update divider
        UpdateDivider(currentStyle);
    }
    
    void UpdateViewportRects(SplitStyle splitStyle)
    {
        float split = currentSplitAmount;
        float halfSplit = split * 0.5f;
        float margin = splitMargin * split;
        
        switch (splitStyle)
        {
            case SplitStyle.Vertical:
                if (splitCameraA != null)
                    splitCameraA.rect = new Rect(0f, 0f, 0.5f - margin, 1f);
                if (splitCameraB != null)
                    splitCameraB.rect = new Rect(0.5f + margin, 0f, 0.5f - margin, 1f);
                break;
                
            case SplitStyle.Horizontal:
                if (splitCameraA != null)
                    splitCameraA.rect = new Rect(0f, 0.5f + margin, 1f, 0.5f - margin);
                if (splitCameraB != null)
                    splitCameraB.rect = new Rect(0f, 0f, 1f, 0.5f - margin);
                break;
                
            case SplitStyle.Diagonal:
                // More complex diagonal split
                if (splitCameraA != null)
                    splitCameraA.rect = new Rect(0f, 0f, 0.5f - margin, 1f);
                if (splitCameraB != null)
                    splitCameraB.rect = new Rect(0.5f + margin, 0f, 0.5f - margin, 1f);
                break;
        }
    }
    
    void UpdateCameraPositions()
    {
        Vector3 offset = mainController != null 
            ? new Vector3(0f, 10f, -15f) // Use controller's offset if available
            : new Vector3(0f, 10f, -15f);
        
        // Camera A follows target A
        if (splitCameraA != null && targetA != null)
        {
            Vector3 targetPos = targetA.position + offset;
            splitCameraA.transform.position = Vector3.Lerp(
                splitCameraA.transform.position, targetPos, Time.deltaTime * 5f);
            
            Quaternion targetRot = Quaternion.LookRotation(
                targetA.position - splitCameraA.transform.position);
            splitCameraA.transform.rotation = Quaternion.Slerp(
                splitCameraA.transform.rotation, targetRot, Time.deltaTime * 5f);
        }
        
        // Camera B follows target B
        if (splitCameraB != null && targetB != null)
        {
            Vector3 targetPos = targetB.position + offset;
            splitCameraB.transform.position = Vector3.Lerp(
                splitCameraB.transform.position, targetPos, Time.deltaTime * 5f);
            
            Quaternion targetRot = Quaternion.LookRotation(
                targetB.position - splitCameraB.transform.position);
            splitCameraB.transform.rotation = Quaternion.Slerp(
                splitCameraB.transform.rotation, targetRot, Time.deltaTime * 5f);
        }
    }
    
    void UpdateDivider(SplitStyle splitStyle)
    {
        if (dividerLine == null) return;
        
        RectTransform rt = dividerLine.rectTransform;
        
        switch (splitStyle)
        {
            case SplitStyle.Vertical:
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(dividerWidth, 0f);
                break;
                
            case SplitStyle.Horizontal:
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.sizeDelta = new Vector2(0f, dividerWidth);
                break;
        }
        
        // Fade divider with split amount
        Color c = dividerLine.color;
        c.a = currentSplitAmount;
        dividerLine.color = c;
    }
    
    /// <summary>
    /// Forces split screen on
    /// </summary>
    public void ForceSplit()
    {
        currentSplitAmount = 1f;
        EnableSplit();
    }
    
    /// <summary>
    /// Forces split screen off
    /// </summary>
    public void ForceUnify()
    {
        currentSplitAmount = 0f;
        DisableSplit();
    }
    
    /// <summary>
    /// Sets the split threshold
    /// </summary>
    public void SetSplitThreshold(float threshold)
    {
        splitThreshold = Mathf.Max(1f, threshold);
    }
}

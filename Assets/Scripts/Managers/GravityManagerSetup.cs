using UnityEngine;

/// <summary>
/// Helper script to automatically set up GravityManager in your scene.
/// Add this to an empty GameObject in your scene or create it via the menu.
/// </summary>
public class GravityManagerSetup : MonoBehaviour
{
    [Header("Setup Options")]
    [SerializeField] private bool createOnStart = true;
    [SerializeField] private Vector3 gravityDirection = Vector3.down;
    [SerializeField] private float gravityStrength = 9.81f;
    
    void Start()
    {
        if (createOnStart && GravityManager.Instance == null)
        {
            SetupGravityManager();
        }
    }
    
    [ContextMenu("Setup Gravity Manager")]
    public void SetupGravityManager()
    {
        // Check if GravityManager already exists
        if (GravityManager.Instance != null)
        {
            Debug.Log("GravityManager already exists in the scene.");
            return;
        }
        
        // Create new GameObject with GravityManager
        GameObject gravityManagerGO = new GameObject("GravityManager");
        GravityManager gravityManager = gravityManagerGO.AddComponent<GravityManager>();
        
        // Configure the gravity manager
        gravityManager.SetGravityDirection(gravityDirection);
        gravityManager.SetGravityStrength(gravityStrength);
        gravityManager.SetUseCustomGravity(true);
        
        Debug.Log($"Created GravityManager with direction: {gravityDirection}, strength: {gravityStrength}");
        
        // Destroy this setup script if it was only meant to create the manager
        if (createOnStart)
        {
            Destroy(this);
        }
    }
}
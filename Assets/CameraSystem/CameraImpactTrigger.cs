using UnityEngine;

/// <summary>
/// Tracks impacts and triggers camera effects automatically
/// Attach to Beys or arena to auto-trigger camera shakes on collisions
/// </summary>
public class CameraImpactTrigger : MonoBehaviour
{
    [Header("Impact Detection")]
    [SerializeField] private float minImpactVelocity = 5f;
    [SerializeField] private float heavyImpactVelocity = 15f;
    [SerializeField] private float explosiveImpactVelocity = 25f;
    
    [Header("Shake Settings")]
    [SerializeField] private bool enableShake = true;
    [SerializeField] private bool scaleWithVelocity = true;
    
    [Header("Cinematic Settings")]
    [SerializeField] private bool enableImpactCinematic = false;
    [SerializeField] private float cinematicThreshold = 20f;
    [SerializeField] private float cinematicDuration = 0.3f;
    
    [Header("Freeze Frame")]
    [SerializeField] private bool enableFreezeFrame = true;
    [SerializeField] private float freezeThreshold = 15f;
    [SerializeField] private float freezeDuration = 0.05f;
    
    [Header("Cooldown")]
    [SerializeField] private float cooldown = 0.1f;
    
    private float lastImpactTime;
    private AdvancedCameraController cameraController;
    
    void Start()
    {
        cameraController = AdvancedCameraController.Instance;
    }
    
    void OnCollisionEnter(Collision collision)
    {
        if (Time.time - lastImpactTime < cooldown) return;
        
        float impactVelocity = collision.relativeVelocity.magnitude;
        
        if (impactVelocity < minImpactVelocity) return;
        
        lastImpactTime = Time.time;
        Vector3 impactDirection = collision.relativeVelocity.normalized;
        
        // Determine shake profile
        ShakeProfile profile;
        if (impactVelocity >= explosiveImpactVelocity)
            profile = ShakeProfile.Explosive;
        else if (impactVelocity >= heavyImpactVelocity)
            profile = ShakeProfile.Heavy;
        else
            profile = ShakeProfile.Medium;
        
        // Trigger shake
        if (enableShake && cameraController != null)
        {
            cameraController.Shake(profile, impactDirection);
        }
        
        // Trigger freeze frame
        if (enableFreezeFrame && impactVelocity >= freezeThreshold && cameraController != null)
        {
            cameraController.FreezeFrame(freezeDuration);
        }
        
        // Trigger cinematic
        // if (enableImpactCinematic && impactVelocity >= cinematicThreshold && cameraController != null)
        // {
        //     cameraController.TriggerImpactCinematic(collision.GetContact(0).point != Vector3.zero 
        //         ? CreateTempTarget(collision.GetContact(0).point) 
        //         : transform, cinematicDuration);
        // }
    }
    
    private Transform CreateTempTarget(Vector3 position)
    {
        var go = new GameObject("TempImpactTarget");
        go.transform.position = position;
        Destroy(go, 1f);
        return go.transform;
    }
}

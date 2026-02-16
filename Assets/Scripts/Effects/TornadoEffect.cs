using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TornadoEffect : MonoBehaviour
{
    [Header("Beyblade Spin")]
    public float radius = 10f;
    public float spinSpeed = 20f;
    public float pullForce = 12f;
    public AnimationCurve distanceFalloff = AnimationCurve.EaseInOut(0, 1, 1, 0); // Strong at center, weak at edges

    [Header("Oscillation")]
    public float oscillationSpeed = 2f;
    public float minForceMultiplier = 0.3f; // Weakest point (30% strength)
    public float maxForceMultiplier = 1f;   // Strongest point (100% strength)

    [Header("Bursts")]
    public bool enableBursts = true;
    public float minBurstInterval = 2f;
    public float maxBurstInterval = 6f;
    public float burstImpulse = 8f;

    [Header("Filter")]
    public LayerMask affectedLayers = ~0;

    List<Rigidbody> trackedRbs = new List<Rigidbody>();
    Collider _collider;
    Coroutine burstCoroutine;
    
    // Cached values for performance
    Vector3 centerPos;
    float nextBurstTime = 0f;
    const float DISTANCE_THRESHOLD = 0.1f;
    const float SPIN_NORMALIZATION = 10f;

    void Awake()
    {
        _collider = GetComponent<Collider>();
        if (_collider != null) _collider.isTrigger = true;
    }

    void Start()
    {
        if (enableBursts)
            nextBurstTime = Time.time + Random.Range(minBurstInterval, maxBurstInterval);
    }

    void FixedUpdate()
    {
        centerPos = transform.position;
        
        // Early exit if no targets
        if (trackedRbs.Count == 0)
        {
            ScanForTargets();
            return;
        }

        // Calculate oscillation multiplier once per frame
        float oscillation = Mathf.Sin(Time.time * oscillationSpeed);
        float forceMultiplier = Mathf.Lerp(minForceMultiplier, maxForceMultiplier, oscillation * 0.5f + 0.5f);
        
        // Handle bursts with time-based logic (no coroutine)
        if (enableBursts && Time.time >= nextBurstTime)
        {
            ApplyBurst();
            nextBurstTime = Time.time + Random.Range(minBurstInterval, maxBurstInterval);
        }

        // Apply forces to all tracked rigidbodies
        for (int i = trackedRbs.Count - 1; i >= 0; i--)
        {
            Rigidbody rb = trackedRbs[i];
            
            // Check for null and remove if invalid
            if (rb == null || rb.isKinematic)
            {
                trackedRbs.RemoveAt(i);
                continue;
            }

            Vector3 toCenter = centerPos - rb.position;
            toCenter.y = 0; // Only horizontal displacement

            float distSqr = toCenter.sqrMagnitude;
            
            // Skip if too close to center
            if (distSqr < DISTANCE_THRESHOLD * DISTANCE_THRESHOLD)
                continue;

            float dist = Mathf.Sqrt(distSqr);
            Vector3 normalizedDir = toCenter / dist;
            
            // Calculate distance falloff (stronger at center, weaker at edges)
            float normalizedDistance = Mathf.Clamp01(dist / radius);
            float distanceFalloffMultiplier = distanceFalloff.Evaluate(normalizedDistance);
            
            // Calculate spin influence more efficiently
            float spinMagnitude = rb.angularVelocity.magnitude;
            float spinInfluence = Mathf.Clamp01(spinMagnitude / SPIN_NORMALIZATION);
            float spinBlend = 0.5f + spinInfluence * 0.5f;

            // Pull toward center
            float adjustedPullForce = pullForce * forceMultiplier * spinBlend * distanceFalloffMultiplier;
            rb.AddForce(normalizedDir * adjustedPullForce, ForceMode.Acceleration);

            // Circular motion - tangent force
            Vector3 tangent = new Vector3(-toCenter.z, 0, toCenter.x) / dist;
            float adjustedSpinSpeed = spinSpeed * forceMultiplier * spinBlend * distanceFalloffMultiplier;
            rb.AddForce(tangent * adjustedSpinSpeed, ForceMode.Acceleration);
        }
    }

    void ApplyBurst()
    {
        if (trackedRbs.Count == 0) return;

        float burstAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        Vector3 burstDir = new Vector3(Mathf.Cos(burstAngle), 0, Mathf.Sin(burstAngle));

        for (int i = 0; i < trackedRbs.Count; i++)
        {
            Rigidbody rb = trackedRbs[i];
            if (rb != null && !rb.isKinematic)
                rb.AddForce(burstDir * burstImpulse, ForceMode.Impulse);
        }
    }

    void ScanForTargets()
    {
        trackedRbs.Clear();
        Collider[] hits = Physics.OverlapSphere(transform.position, radius, affectedLayers);
        
        foreach (var c in hits)
        {
            Rigidbody rb = c.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
                trackedRbs.Add(rb);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}

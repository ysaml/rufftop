using UnityEngine;

public class wobble : MonoBehaviour
{
    [Header("Wobble (degrees)")]
    public Vector3 wobbleAmplitude = new Vector3(5f, 3f, 2f);
    public Vector3 wobbleFrequency = new Vector3(1f, 1.2f, 0.8f);

    [Header("Constant Rotation")]
    public bool enableConstantRotation = false;
    [Tooltip("Rotation speed in degrees per second for each axis")]
    public Vector3 rotationSpeed = new Vector3(0f, 90f, 0f);

    [Tooltip("If true the rotation is applied in local space, otherwise world space.")]
    public bool useLocalRotation = true;

    Vector3 initialRotation;
    float startTime;
    float t;
    void Start()
    {
        startTime = Time.time;
        initialRotation = useLocalRotation ? transform.localEulerAngles : transform.eulerAngles;
    }

    void Update()
    {
        t = Time.time - startTime;
        Vector3 oscillation = new Vector3(
            Mathf.Sin(t * wobbleFrequency.x * Mathf.PI * 2f) * wobbleAmplitude.x,
            Mathf.Sin((t + 0.3f) * wobbleFrequency.y * Mathf.PI * 2f) * wobbleAmplitude.y,
            Mathf.Sin((t + 0.6f) * wobbleFrequency.z * Mathf.PI * 2f) * wobbleAmplitude.z
        );
        
        Vector3 constantRotation = Vector3.zero;
        if (enableConstantRotation)
        {
            constantRotation = rotationSpeed * t;
        }
        
        Vector3 targetRotation = initialRotation + oscillation + constantRotation;
        
        if (useLocalRotation)
            transform.localEulerAngles = targetRotation;
        else
            transform.eulerAngles = targetRotation;
    }
}

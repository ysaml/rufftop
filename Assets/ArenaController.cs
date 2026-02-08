using UnityEngine;

public class ArenaController : MonoBehaviour
{
    public static ArenaController Instance;
    [Header("Shrink Settings")]
    [SerializeField] private float shrinkDuration = 60f;
    [SerializeField] private float minScale = 0.2f;
    [SerializeField] private bool startShrinkingOnStart = true;
    [Header("Shake Settings")]
    [SerializeField] private float shakeInterval = 0.5f; // How often to shake during shrinking
    [SerializeField] private float shakeAmount = 0.3f; // Intensity of the shake
    [SerializeField] private WaveMesh waveMesh; // Reference to the WaveMesh for noise adjustments

    private Vector3 initialScale;
    private float elapsedTime = 0f;
    private float shakeTimer = 0f;
    private bool isShrinking = false;
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    void Start()
    {
        initialScale = transform.localScale;
    }

    void Update()
    {
        if (isShrinking && elapsedTime < shrinkDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / shrinkDuration);
            float currentScale = Mathf.Lerp(1f, minScale, t);
            transform.localScale = new Vector3(initialScale.x * currentScale, initialScale.y, initialScale.z * currentScale);
            
            // Handle shaking during shrink
            shakeTimer += Time.deltaTime;
            if (shakeTimer >= shakeInterval)
            {
                // Increase shake intensity as arena gets smaller
                float shakeIntensity = Mathf.Lerp(shakeAmount * 0.5f, shakeAmount, t);
                transform.localPosition = initialScale * 0.5f + Random.insideUnitSphere * shakeIntensity;
                shakeTimer = 0f;
            }
        }
    }

    public void StartShrinking(float duration = -1f)
    {
        if (duration > 0f)
        {
            shrinkDuration = duration;
        }
        waveMesh.UpdateNoiseSpeed(2f); // Increase wave speed for more intense shaking
        elapsedTime = 0f;
        isShrinking = true;
        InGameLogger.Instance.Log("#shake#Arena is shrinking!#/shake#");
    }

    public void ResetArena()
    {
        waveMesh.UpdateNoiseSpeed(0.8f); // Increase wave speed for more intense shaking
        transform.localScale = initialScale;
        elapsedTime = 0f;
        shakeTimer = 0f;
        isShrinking = false;
    }
}

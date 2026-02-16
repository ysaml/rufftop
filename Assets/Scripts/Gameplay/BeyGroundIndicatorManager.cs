using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Centralized manager for all Beyblade ground indicators.
/// Uses object pooling for efficient indicator management.
/// Beyblades automatically register/unregister themselves.
/// </summary>
public class BeyGroundIndicatorManager : MonoBehaviour
{
    [Header("Indicator Prefab")]
    [SerializeField] private GameObject indicatorPrefab;
    
    [Header("Indicator Settings")]
    [SerializeField] private float maxHeight = 10f;
    [SerializeField] private float minScale = 0.5f;
    [SerializeField] private float maxScale = 1.5f;
    [SerializeField] private Color groundColor = new Color(0, 0, 0, 0.5f);
    [SerializeField] private Color airColor = new Color(1, 0, 0, 0.7f);
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Vector3 positionOffset = Vector3.zero;
    
    [Header("Performance Settings")]
    [SerializeField] private int initialPoolSize = 8;
    [SerializeField] private float updateInterval = 0.05f; // 20 updates per second
    [SerializeField] private bool useCheapHeightCheck = true;
    [SerializeField] private int maxUpdatesPerFrame = 4; // Spread updates across frames
    
    [Header("Optional: Height Line")]
    [SerializeField] private bool showHeightLine = true;
    [SerializeField] private Color lineColor = new Color(1, 1, 0, 0.5f);
    
    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false;
    
    // Singleton
    public static BeyGroundIndicatorManager instance;
    
    // Object pool
    private ObjectPool<Transform> indicatorPool;
    
    // Registered Beyblades and their indicators
    private Dictionary<BeyMovement, IndicatorData> registeredBeys = new Dictionary<BeyMovement, IndicatorData>();
    private List<BeyMovement> updateQueue = new List<BeyMovement>();
    private int currentUpdateIndex = 0;
    
    // Shared materials
    private Material sharedIndicatorMaterial;
    private Material sharedLineMaterial;
    
    // Pre-calculated values
    private float invMaxHeight;
    private Color colorDifference;
    private float scaleDifference;
    
    // Indicator data for each Bey
    private class IndicatorData
    {
        public Transform indicator;
        public Renderer indicatorRenderer;
        public LineRenderer heightLine;
        public Vector3 lastGroundPos;
        public float lastHeight;
        public float lastScale;
        public Color lastColor;
        public float updateTimer;
        
        public IndicatorData()
        {
            updateTimer = Random.Range(0f, 0.1f); // Stagger initial updates
        }
    }
    
    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        
        // Pre-calculate constants
        invMaxHeight = 1f / maxHeight;
        colorDifference = airColor - groundColor;
        scaleDifference = minScale - maxScale;
        
        InitializePool();
        CreateSharedMaterials();
    }
    
    void InitializePool()
    {
        // Create default indicator prefab if none provided
        if (indicatorPrefab == null)
        {
            indicatorPrefab = CreateDefaultIndicatorPrefab();
        }
        
        // Initialize object pool
        Transform poolParent = new GameObject("IndicatorPool").transform;
        poolParent.SetParent(transform);
        
        indicatorPool = new ObjectPool<Transform>(
            indicatorPrefab,
            initialPoolSize,
            poolParent,
            onGet: OnIndicatorGet,
            onReturn: OnIndicatorReturn
        );
    }
    
    GameObject CreateDefaultIndicatorPrefab()
    {
        GameObject prefab = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        prefab.name = "DefaultGroundIndicator";
        prefab.transform.localScale = new Vector3(1f, 0.01f, 1f);
        prefab.transform.rotation = Quaternion.Euler(90, 0, 0);
        
        // Remove collider
        Destroy(prefab.GetComponent<Collider>());
        
        prefab.SetActive(false);
        return prefab;
    }
    
    void CreateSharedMaterials()
    {
        if (sharedIndicatorMaterial == null)
        {
            sharedIndicatorMaterial = new Material(Shader.Find("Unlit/Color"));
            sharedIndicatorMaterial.color = groundColor;
        }
        
        if (showHeightLine && sharedLineMaterial == null)
        {
            sharedLineMaterial = new Material(Shader.Find("Unlit/Color"));
        }
    }
    
    void OnIndicatorGet(Transform indicator)
    {
        indicator.gameObject.SetActive(true);
    }
    
    void OnIndicatorReturn(Transform indicator)
    {
        indicator.gameObject.SetActive(false);
    }
    
    /// <summary>
    /// Register a Beyblade to get a ground indicator
    /// </summary>
    public void RegisterBey(BeyMovement bey)
    {
        if (bey == null || registeredBeys.ContainsKey(bey))
            return;
        
        // Get indicator from pool
        Transform indicator = indicatorPool.Get();
        
        // Setup indicator data
        IndicatorData data = new IndicatorData
        {
            indicator = indicator,
            lastGroundPos = bey.transform.position,
            lastColor = groundColor,
            lastScale = maxScale
        };
        
        // Get/setup renderer
        data.indicatorRenderer = indicator.GetComponent<Renderer>();
        if (data.indicatorRenderer != null)
        {
            data.indicatorRenderer.sharedMaterial = sharedIndicatorMaterial;
        }
        
        // Setup height line if enabled
        if (showHeightLine)
        {
            data.heightLine = indicator.GetComponentInChildren<LineRenderer>();
            if (data.heightLine == null)
            {
                GameObject lineObj = new GameObject("HeightLine");
                lineObj.transform.SetParent(indicator);
                data.heightLine = lineObj.AddComponent<LineRenderer>();
                SetupHeightLine(data.heightLine);
            }
        }
        
        // Set initial position
        indicator.position = bey.transform.position;
        indicator.localScale = new Vector3(maxScale, indicator.localScale.y, maxScale);
        
        registeredBeys[bey] = data;
        updateQueue.Add(bey);
        
        if (showDebugInfo)
            Debug.Log($"Registered Bey: {bey.name} | Active Indicators: {indicatorPool.GetActiveCount()}");
    }
    
    /// <summary>
    /// Unregister a Beyblade and return its indicator to pool
    /// </summary>
    public void UnregisterBey(BeyMovement bey)
    {
        if (bey == null || !registeredBeys.ContainsKey(bey))
            return;
        
        IndicatorData data = registeredBeys[bey];
        
        // Return indicator to pool
        if (data.indicator != null)
        {
            indicatorPool.Return(data.indicator);
        }
        
        registeredBeys.Remove(bey);
        updateQueue.Remove(bey);
        
        if (showDebugInfo)
            Debug.Log($"Unregistered Bey: {bey.name} | Active Indicators: {indicatorPool.GetActiveCount()}");
    }
    
    void SetupHeightLine(LineRenderer line)
    {
        line.startWidth = 0.05f;
        line.endWidth = 0.05f;
        line.sharedMaterial = sharedLineMaterial;
        line.startColor = lineColor;
        line.endColor = new Color(lineColor.r, lineColor.g, lineColor.b, 0.1f);
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.enabled = false;
    }
    
    void Update()
    {
        if (updateQueue.Count == 0)
            return;
        
        // Update only a subset of indicators per frame for better performance
        int updatesThisFrame = Mathf.Min(maxUpdatesPerFrame, updateQueue.Count);
        
        for (int i = 0; i < updatesThisFrame; i++)
        {
            currentUpdateIndex = (currentUpdateIndex + 1) % updateQueue.Count;
            BeyMovement bey = updateQueue[currentUpdateIndex];
            
            if (bey != null && registeredBeys.ContainsKey(bey))
            {
                UpdateIndicator(bey, registeredBeys[bey]);
            }
        }
    }
    
    void UpdateIndicator(BeyMovement bey, IndicatorData data)
    {
        if (data.indicator == null)
            return;
        
        Vector3 beyPos = bey.transform.position;
        
        // Throttle full updates
        data.updateTimer += Time.deltaTime;
        
        if (data.updateTimer < updateInterval)
        {
            // Lightweight update - just smooth position
            float t = data.updateTimer / updateInterval;
            data.lastGroundPos.x = beyPos.x + positionOffset.x;
            data.lastGroundPos.z = beyPos.z + positionOffset.z;
            data.indicator.position = Vector3.Lerp(data.indicator.position, data.lastGroundPos, t);
            return;
        }
        
        data.updateTimer = 0f;
        
        // Full update
        Vector3 groundPos = CalculateGroundPosition(beyPos + positionOffset);
        data.lastGroundPos = groundPos;
        data.indicator.position = groundPos;
        
        // Calculate height
        float height = Mathf.Max(0, beyPos.y - groundPos.y);
        data.lastHeight = height;
        float heightPercent = Mathf.Clamp01(height * invMaxHeight);
        
        // Update scale
        float newScale = maxScale + scaleDifference * heightPercent;
        if (Mathf.Abs(newScale - data.lastScale) > 0.01f)
        {
            data.lastScale = newScale;
            data.indicator.localScale = new Vector3(newScale, data.indicator.localScale.y, newScale);
        }
        
        // Update color
        Color newColor = groundColor + colorDifference * heightPercent;
        if (Vector4.Distance(newColor, data.lastColor) > 0.05f)
        {
            data.lastColor = newColor;
            if (data.indicatorRenderer != null)
            {
                data.indicatorRenderer.sharedMaterial.color = newColor;
            }
        }
        
        // Update height line
        if (showHeightLine && data.heightLine != null)
        {
            UpdateHeightLine(data.heightLine, beyPos, groundPos, height, heightPercent);
        }
    }
    
    Vector3 CalculateGroundPosition(Vector3 beyPos)
    {
        Vector3 groundPos = beyPos;
        
        if (useCheapHeightCheck && beyPos.y < 1f)
        {
            groundPos.y = 0.05f;
        }
        else
        {
            RaycastHit hit;
            if (Physics.Raycast(beyPos, Vector3.down, out hit, maxHeight, groundLayer))
            {
                groundPos = hit.point;
                groundPos.y += 0.05f;
            }
            else
            {
                groundPos.y = 0.05f;
            }
        }
        
        return groundPos;
    }
    
    void UpdateHeightLine(LineRenderer line, Vector3 beyPos, Vector3 groundPos, float height, float heightPercent)
    {
        if (height > 0.1f)
        {
            if (!line.enabled)
                line.enabled = true;
            
            line.SetPosition(0, beyPos);
            line.SetPosition(1, groundPos);
            
            Color lineStartColor = lineColor;
            lineStartColor.a = Mathf.Lerp(0.1f, 0.7f, heightPercent);
            line.startColor = lineStartColor;
        }
        else if (line.enabled)
        {
            line.enabled = false;
        }
    }
    
    void OnDestroy()
    {
        // Clean up
        if (indicatorPool != null)
        {
            indicatorPool.Clear();
        }
        
        if (sharedIndicatorMaterial != null)
        {
            Destroy(sharedIndicatorMaterial);
        }
        
        if (sharedLineMaterial != null)
        {
            Destroy(sharedLineMaterial);
        }
        
        registeredBeys.Clear();
        updateQueue.Clear();
        
        if (instance == this)
            instance = null;
    }
    
    #if UNITY_EDITOR
    void OnValidate()
    {
        invMaxHeight = maxHeight > 0 ? 1f / maxHeight : 1f;
        colorDifference = airColor - groundColor;
        scaleDifference = minScale - maxScale;
    }
    
    void OnDrawGizmos()
    {
        if (!showDebugInfo)
            return;
        
        // Draw debug info
        UnityEditor.Handles.Label(transform.position, 
            $"Ground Indicators\n" +
            $"Active: {(indicatorPool != null ? indicatorPool.GetActiveCount() : 0)}\n" +
            $"Total: {(indicatorPool != null ? indicatorPool.GetTotalCount() : 0)}\n" +
            $"Registered Beys: {registeredBeys.Count}");
    }
    #endif
}
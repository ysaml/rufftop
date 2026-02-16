using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WaveMesh : MonoBehaviour
{
    [Header("Mesh Settings")]
    [SerializeField, Range(10, 200)] private int verticesX = 50;
    [SerializeField, Range(10, 200)] private int verticesZ = 50;
    [SerializeField, Range(1f, 20f)] private float meshWidth = 10f;
    [SerializeField, Range(1f, 20f)] private float meshHeight = 10f;
    
    [Header("Wave Settings")]
    [SerializeField, Range(0.1f, 5f)] private float waveAmplitude = 1f;
    [SerializeField, Range(0.1f, 10f)] private float waveFrequency = 1f;
    [SerializeField, Range(0.1f, 5f)] private float waveSpeed = 1f;
    [SerializeField] private Vector2 waveDirection = new Vector2(1f, 0f);
    
    [Header("Additional Wave Layers")]
    [SerializeField] private bool useSecondWave = true;
    [SerializeField, Range(0.1f, 3f)] private float secondWaveAmplitude = 0.5f;
    [SerializeField, Range(0.1f, 8f)] private float secondWaveFrequency = 2f;
    [SerializeField, Range(0.1f, 4f)] private float secondWaveSpeed = 1.5f;
    [SerializeField] private Vector2 secondWaveDirection = new Vector2(0f, 1f);
    
    [Header("Noise Settings")]
    [SerializeField] private bool useNoise = false;
    [SerializeField, Range(0.1f, 2f)] private float noiseAmplitude = 0.2f;
    [SerializeField, Range(0.1f, 5f)] private float noiseScale = 1f;
    [SerializeField, Range(0.1f, 3f)] private float noiseSpeed = 0.5f;
    
    [Header("Performance Settings")]
    [SerializeField, Range(30f, 120f)] private float targetFPS = 60f;
    [SerializeField, Range(1, 10)] private int normalUpdateFrequency = 3;
    [SerializeField] private bool enableLOD = true;
    [SerializeField, Range(5f, 50f)] private float lodDistance = 20f;
    
    public void UpdateNoiseSpeed(float newSpeed)
    {
        noiseSpeed = newSpeed;
    }
    private Mesh mesh;
    private Vector3[] originalVertices;
    private Vector3[] vertices;
    private MeshFilter meshFilter;
    private float updateTimer;
    private float updateInterval;
    private int frameCount;
    private Camera mainCamera;
    
    void Start()
    {
        meshFilter = GetComponent<MeshFilter>();
        mainCamera = Camera.main;
        updateInterval = 1f / targetFPS;
        GenerateMesh();
    }
    
    void Update()
    {
        // Frame rate limiting
        updateTimer += Time.deltaTime;
        if (updateTimer >= updateInterval)
        {
            updateTimer = 0f;
            
            // LOD check
            if (enableLOD && mainCamera != null)
            {
                float distanceToCamera = Vector3.Distance(transform.position, mainCamera.transform.position);
                if (distanceToCamera > lodDistance)
                {
                    // Skip update if too far away
                    return;
                }
            }
            
            UpdateWave();
        }
    }
    
    void GenerateMesh()
    {
        mesh = new Mesh();
        mesh.name = "Wave Mesh";
        
        // Create vertices
        vertices = new Vector3[verticesX * verticesZ];
        originalVertices = new Vector3[verticesX * verticesZ];
        Vector2[] uv = new Vector2[vertices.Length];
        
        for (int z = 0; z < verticesZ; z++)
        {
            for (int x = 0; x < verticesX; x++)
            {
                int index = z * verticesX + x;
                
                float xPos = (x / (float)(verticesX - 1) - 0.5f) * meshWidth;
                float zPos = (z / (float)(verticesZ - 1) - 0.5f) * meshHeight;
                
                vertices[index] = new Vector3(xPos, 0f, zPos);
                originalVertices[index] = vertices[index];
                uv[index] = new Vector2(x / (float)(verticesX - 1), z / (float)(verticesZ - 1));
            }
        }
        
        // Create triangles
        int[] triangles = new int[(verticesX - 1) * (verticesZ - 1) * 6];
        int triangleIndex = 0;
        
        for (int z = 0; z < verticesZ - 1; z++)
        {
            for (int x = 0; x < verticesX - 1; x++)
            {
                int bottomLeft = z * verticesX + x;
                int bottomRight = bottomLeft + 1;
                int topLeft = bottomLeft + verticesX;
                int topRight = topLeft + 1;
                
                // First triangle
                triangles[triangleIndex] = bottomLeft;
                triangles[triangleIndex + 1] = topLeft;
                triangles[triangleIndex + 2] = bottomRight;
                
                // Second triangle
                triangles[triangleIndex + 3] = bottomRight;
                triangles[triangleIndex + 4] = topLeft;
                triangles[triangleIndex + 5] = topRight;
                
                triangleIndex += 6;
            }
        }
        
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;
        mesh.RecalculateNormals();
        
        meshFilter.mesh = mesh;
    }
    
    void UpdateWave()
    {
        if (mesh == null) return;
        
        float time = Time.time;
        
        // Pre-calculate common values
        Vector2 normalizedWaveDir = waveDirection.normalized;
        Vector2 normalizedSecondWaveDir = secondWaveDirection.normalized;
        float timeWaveSpeed = time * waveSpeed;
        float timeSecondWaveSpeed = time * secondWaveSpeed;
        float timeNoiseSpeed = time * noiseSpeed;
        
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 originalPos = originalVertices[i];
            float heightOffset = 0f;
            
            // Primary wave - Z position drives the wave pattern
            float waveValue = originalPos.x * normalizedWaveDir.x + originalPos.z * normalizedWaveDir.y;
            heightOffset += Mathf.Sin((waveValue * waveFrequency) + timeWaveSpeed) * waveAmplitude;
            
            // Secondary wave
            if (useSecondWave)
            {
                float secondWaveValue = originalPos.x * normalizedSecondWaveDir.x + originalPos.z * normalizedSecondWaveDir.y;
                heightOffset += Mathf.Sin((secondWaveValue * secondWaveFrequency) + timeSecondWaveSpeed) * secondWaveAmplitude;
            }
            
            // Noise
            if (useNoise)
            {
                float noiseValue = Mathf.PerlinNoise(
                    (originalPos.x * noiseScale) + timeNoiseSpeed,
                    (originalPos.z * noiseScale) + timeNoiseSpeed
                );
                heightOffset += (noiseValue - 0.5f) * 2f * noiseAmplitude;
            }
            
            // Only modify the height (Y), keep X and Z positions fixed
            // Reuse existing vertex and just modify Y component to avoid allocation
            vertices[i].x = originalPos.x;
            vertices[i].y = originalPos.y + heightOffset;
            vertices[i].z = originalPos.z;
        }
        
        mesh.vertices = vertices;
        
        // Only recalculate normals every few frames
        frameCount++;
        if (frameCount >= normalUpdateFrequency)
        {
            mesh.RecalculateNormals();
            frameCount = 0;
        }
    }
    
    void OnValidate()
    {
        // Update performance settings
        updateInterval = 1f / targetFPS;
        
        // Regenerate mesh when values change in editor
        if (Application.isPlaying && meshFilter != null)
        {
            GenerateMesh();
        }
    }
}

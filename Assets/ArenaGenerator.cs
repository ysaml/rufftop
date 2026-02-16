using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class ArenaGenerator : MonoBehaviour
{
    #region Enums
    [System.Serializable]
    public enum ArenaType
    {
        Flat,
        Bowl,
        Bumpy,
        Waves,
        Crater,
        Hills,
        Spiral,
        Tilted,
        Slopes,
        Diamond
    }

    [System.Serializable]
    public enum WeatherType
    {
        Clear,
        Rain,
        Snow,
        Fog,
        Storm,
        Dust
    }
    #endregion

    #region Serialized Fields
    [Header("Arena Generation")]
    [SerializeField] private ArenaType arenaType = ArenaType.Flat;
    [SerializeField] private int meshResolution = 50; // Grid size for mesh generation
    [SerializeField] private float arenaScale = 10f;
    [SerializeField] private float heightVariation = 2f; // How much the terrain varies in height
    
    [Header("Perlin Noise Settings")]
    [SerializeField] private float noiseScale = 1f; // Frequency of noise (smaller = larger features)
    [SerializeField] private float noiseOffset = 0f; // Offset for noise sampling
    [SerializeField] private int noiseOctaves = 4; // Number of noise layers (more = more detail)
    [SerializeField] private float noisePersistence = 0.5f; // How much each octave contributes (0-1)
    [SerializeField] private float noiseLacunarity = 2f; // Frequency multiplier per octave
    [SerializeField] private AnimationCurve noiseInfluenceCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // Control noise over radius
    [SerializeField] private bool useRidgedNoise = false; // Use absolute value for ridge-like terrain
    
    [Header("Arena Mesh")]
    [SerializeField] private MeshFilter meshFilter;
    [SerializeField] private MeshCollider meshCollider;
    
    [Header("Barricade Settings")]
    [SerializeField] private bool addBarricades = true;
    [SerializeField] private int barricadeCount = 4;
    [SerializeField] private GameObject barricadePrefab;
    [SerializeField] private float barricadeHeight = 2f;
    [SerializeField] private float barricadeThickness = 0.5f;
    
    [Header("Weather System")]
    [SerializeField] private WeatherType currentWeather = WeatherType.Clear;
    [SerializeField] private GameObject rainPrefab;
    [SerializeField] private GameObject snowPrefab;
    [SerializeField] private GameObject fogPrefab;
    [SerializeField] private GameObject stormPrefab;
    [SerializeField] private GameObject dustPrefab;
    
    [Header("Arena Cycling")]
    [SerializeField] private bool enableArenaCycling = true;
    [SerializeField] private int maxStoredArenas = 5;
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int baseSeed = 12345;
    
    [Header("Morph Animation")]
    [SerializeField] private bool enableWarpAnimation = true;
    [SerializeField] private float warpDuration = 1.5f;
    [SerializeField] private float warpIntensity = 0.8f;
    #endregion

    #region Private Fields
    private Mesh generatedMesh;
    private List<GameObject> barricades = new List<GameObject>();
    private Dictionary<WeatherType, GameObject> weatherObjects = new Dictionary<WeatherType, GameObject>();
    
    private List<ArenaPreset> arenaPresets = new List<ArenaPreset>();
    private int currentPresetIndex = 0;
    
    private int currentSeed = 0;
    private Coroutine warpCoroutine;
    #endregion

    #region Arena Preset Class
    [System.Serializable]
    private class ArenaPreset
    {
        public ArenaType type;
        public float heightVariation;
        public int meshResolution;
        public float arenaScale;
        public bool hasBarricades;
        public int barricadeCount;
        public Mesh meshData;
        public int seed;
    }
    #endregion

    #region Properties
    public ArenaType CurrentArenaType => arenaType;
    public WeatherType CurrentWeather => currentWeather;
    public int CurrentPresetIndex => currentPresetIndex;
    public int TotalPresets => arenaPresets.Count;
    public float CurrentArenaScale => arenaScale;
    #endregion

    #region Unity Lifecycle
    void Start()
    {
        Initialize();
    }

    void OnDestroy()
    {
        if (generatedMesh != null)
        {
            DestroyImmediate(generatedMesh);
        }
    }
    #endregion

    #region Initialization
    private void Initialize()
    {
        // Validate components
        if (meshFilter == null)
        {
            meshFilter = GetComponent<MeshFilter>();
            if (meshFilter == null)
                meshFilter = gameObject.AddComponent<MeshFilter>();
        }

        if (meshCollider == null)
        {
            meshCollider = GetComponent<MeshCollider>();
            if (meshCollider == null)
                meshCollider = gameObject.AddComponent<MeshCollider>();
        }

        // Create initial weather objects pool
        InitializeWeatherSystem();

        // Generate initial arena
         GenerateAndStoreRandomArenas(5); // Generate some random presets at start
    }

    private void InitializeWeatherSystem()
    {
        // Create placeholder objects for weather types if prefabs are not assigned
        GameObject weatherParent = new GameObject("WeatherEffects");
        weatherParent.transform.SetParent(transform);
        weatherParent.transform.localPosition = Vector3.zero;

        if (rainPrefab == null)
            rainPrefab = CreateWeatherPlaceholder("Rain", weatherParent.transform);
        if (snowPrefab == null)
            snowPrefab = CreateWeatherPlaceholder("Snow", weatherParent.transform);
        if (fogPrefab == null)
            fogPrefab = CreateWeatherPlaceholder("Fog", weatherParent.transform);
        if (stormPrefab == null)
            stormPrefab = CreateWeatherPlaceholder("Storm", weatherParent.transform);
        if (dustPrefab == null)
            dustPrefab = CreateWeatherPlaceholder("Dust", weatherParent.transform);
    }

    private GameObject CreateWeatherPlaceholder(string name, Transform parent)
    {
        GameObject placeholder = new GameObject(name);
        placeholder.transform.SetParent(parent);
        placeholder.transform.localPosition = Vector3.zero;
        placeholder.SetActive(false);
        return placeholder;
    }
    #endregion

    #region Arena Generation
    /// <summary>
    /// Generate a new arena with current settings
    /// </summary>
    public void GenerateArena()
    {
        // Generate seed
        currentSeed = useRandomSeed ? Random.Range(0, 99999) : baseSeed;
        Random.InitState(currentSeed);

        // Generate mesh based on arena type
        GenerateMesh();

        // Setup collider
        UpdateMeshCollider();

        // Setup barricades
        if (addBarricades)
        {
            SpawnBarricades();
        }
        else
        {
            ClearBarricades();
        }

        Debug.Log($"Generated {arenaType} arena with seed {currentSeed}");
    }

    /// <summary>
    /// Generate mesh based on selected arena type
    /// </summary>
    private void GenerateMesh()
    {
        Vector3[] vertices = new Vector3[(meshResolution + 1) * (meshResolution + 1)];
        
        // Generate vertices
        for (int z = 0; z <= meshResolution; z++)
        {
            for (int x = 0; x <= meshResolution; x++)
            {
                float uvX = (float)x / meshResolution;
                float uvY = (float)z / meshResolution;

                // Center around origin
                float posX = (uvX - 0.5f) * arenaScale;
                float posZ = (uvY - 0.5f) * arenaScale;

                // Calculate height based on arena type
                float height = CalculateTerrainHeight(posX, posZ, uvX, uvY);

                int index = z * (meshResolution + 1) + x;
                vertices[index] = new Vector3(posX, height, posZ);
            }
        }

        // Generate triangles
        int[] triangles = new int[meshResolution * meshResolution * 6];
        int triIndex = 0;

        for (int z = 0; z < meshResolution; z++)
        {
            for (int x = 0; x < meshResolution; x++)
            {
                int v0 = z * (meshResolution + 1) + x;
                int v1 = v0 + 1;
                int v2 = v0 + (meshResolution + 1);
                int v3 = v2 + 1;

                // First triangle
                triangles[triIndex++] = v0;
                triangles[triIndex++] = v2;
                triangles[triIndex++] = v1;

                // Second triangle
                triangles[triIndex++] = v1;
                triangles[triIndex++] = v2;
                triangles[triIndex++] = v3;
            }
        }

        // Create or update mesh
        if (generatedMesh == null)
        {
            generatedMesh = new Mesh();
            generatedMesh.name = "ProceduralArenaMesh";
        }
        else
        {
            generatedMesh.Clear();
        }

        generatedMesh.vertices = vertices;
        generatedMesh.triangles = triangles;
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();

        meshFilter.mesh = generatedMesh;
    }

    /// <summary>
    /// Calculate height at given position based on arena type
    /// </summary>
    private float CalculateTerrainHeight(float x, float z, float uvX, float uvY)
    {
        float distance = Mathf.Sqrt(x * x + z * z);
        float maxDistance = arenaScale * 0.5f;
        float normalizedDistance = distance / maxDistance;

        // Clamp normalized distance for safety
        normalizedDistance = Mathf.Clamp01(normalizedDistance);

        float height = 0f;

        switch (arenaType)
        {
            case ArenaType.Flat:
                height = 0f;
                break;

            case ArenaType.Bowl:
                height = Mathf.Max(0, normalizedDistance * normalizedDistance * heightVariation);
                break;

            case ArenaType.Bumpy:
                height = GenerateFractalBrownianMotion(x, z) * heightVariation;
                break;

            case ArenaType.Waves:
                float waveHeight = Mathf.Sin(x * 0.2f) * Mathf.Cos(z * 0.2f) * heightVariation;
                float waveNoise = GenerateFractalBrownianMotion(x * 0.2f, z * 0.2f) * 0.2f;
                height = waveHeight + waveNoise * heightVariation;
                break;

            case ArenaType.Crater:
                height = Mathf.Max(0, (1f - normalizedDistance * normalizedDistance) * heightVariation);
                break;

            case ArenaType.Hills:
                float hill1 = Mathf.Sin(uvX * Mathf.PI) * Mathf.Cos(uvY * Mathf.PI) * heightVariation;
                float hill2 = GenerateFractalBrownianMotion(uvX * 5f, uvY * 5f) * heightVariation * 0.5f;
                height = hill1 + hill2;
                break;

            case ArenaType.Spiral:
                float angle = Mathf.Atan2(z, x);
                float spiralHeight = (angle / Mathf.PI) * heightVariation;
                float spiralNoise = GenerateFractalBrownianMotion(x * 0.2f, z * 0.2f) * heightVariation * 0.3f;
                height = spiralHeight + normalizedDistance * heightVariation * 0.5f + spiralNoise;
                break;

            case ArenaType.Tilted:
                float tilt = (uvX - 0.5f) * heightVariation + (uvY - 0.5f) * heightVariation * 0.5f;
                float tiltNoise = GenerateFractalBrownianMotion(x, z) * heightVariation * 0.2f;
                height = tilt + tiltNoise;
                break;

            case ArenaType.Slopes:
                float slope1 = uvX * heightVariation;
                float slope2 = Mathf.Sin(uvY * Mathf.PI * 2f) * heightVariation * 0.5f;
                float slopeNoise = GenerateFractalBrownianMotion(x * 0.3f, z * 0.3f) * heightVariation * 0.3f;
                height = slope1 + slope2 + slopeNoise;
                break;

            case ArenaType.Diamond:
                float diamondHeight = (1f - Mathf.Abs(uvX - 0.5f) - Mathf.Abs(uvY - 0.5f)) * heightVariation;
                float diamondNoise = GenerateFractalBrownianMotion(x, z) * heightVariation * 0.2f;
                height = Mathf.Max(0, diamondHeight + diamondNoise);
                break;

            default:
                height = 0f;
                break;
        }

        // Apply noise influence curve based on distance from center
        float noiseInfluence = noiseInfluenceCurve.Evaluate(normalizedDistance);
        height *= noiseInfluence;

        return height;
    }

    /// <summary>
    /// Generate Fractal Brownian Motion (fBm) using Perlin noise
    /// Creates sophisticated multi-octave noise for terrain detail
    /// </summary>
    private float GenerateFractalBrownianMotion(float x, float z)
    {
        float amplitude = 1f;
        float frequency = 1f;
        float maxAmplitude = 0f;
        float value = 0f;

        // Apply noise offset
        x += noiseOffset;
        z += noiseOffset;

        // Multiple octaves for detail
        for (int i = 0; i < noiseOctaves; i++)
        {
            // Sample Perlin noise at this octave
            float sampleX = (x * frequency) / noiseScale;
            float sampleZ = (z * frequency) / noiseScale;

            float perlinValue = Mathf.PerlinNoise(sampleX, sampleZ);

            // Apply ridged noise if enabled (creates craggy terrain)
            if (useRidgedNoise)
            {
                perlinValue = 1f - Mathf.Abs(2f * perlinValue - 1f);
            }

            // Remap from [0, 1] to [-1, 1]
            perlinValue = (perlinValue * 2f) - 1f;

            // Add to final value
            value += perlinValue * amplitude;

            // Update for next octave
            maxAmplitude += amplitude;
            amplitude *= noisePersistence;
            frequency *= noiseLacunarity;
        }

        // Normalize by max amplitude
        if (maxAmplitude > 0f)
        {
            value /= maxAmplitude;
        }

        return value;
    }

    /// <summary>
    /// Update mesh collider to match mesh
    /// </summary>
    private void UpdateMeshCollider()
    {
        meshCollider.convex = false;
        meshCollider.sharedMesh = null;
        meshCollider.sharedMesh = generatedMesh;
    }
    #endregion

    #region Barricade System
    /// <summary>
    /// Spawn barricades around the arena
    /// </summary>
    private void SpawnBarricades()
    {
        ClearBarricades();

        if (barricadePrefab == null)
        {
            // Create a simple cube barricade if prefab not assigned
            barricadePrefab = CreateBarricadePrefab();
        }

        float angleStep = 360f / barricadeCount;

        for (int i = 0; i < barricadeCount; i++)
        {
            float angle = i * angleStep;
            float rad = Mathf.Deg2Rad * angle;

            // Position barricades around the arena edge
            float posX = Mathf.Cos(rad) * (arenaScale * 0.45f);
            float posZ = Mathf.Sin(rad) * (arenaScale * 0.45f);
            Vector3 position = new Vector3(posX, barricadeHeight * 0.5f, posZ);

            // Instantiate barricade
            GameObject barricade = Instantiate(barricadePrefab, position, Quaternion.identity, transform);
            barricade.name = $"Barricade_{i}";
            
            // Scale barricade
            barricade.transform.localScale = new Vector3(barricadeThickness, barricadeHeight, barricadeThickness * 2f);
            
            barricades.Add(barricade);
        }
    }

    /// <summary>
    /// Create a simple barricade prefab
    /// </summary>
    private GameObject CreateBarricadePrefab()
    {
        GameObject barricade = new GameObject("BarricadePrefab");
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        
        // Reparent mesh and remove collider from primitive
        cube.transform.SetParent(barricade.transform);
        cube.name = "Mesh";
        DestroyImmediate(cube.GetComponent<Collider>());

        // Add collider to parent
        barricade.AddComponent<BoxCollider>();

        return barricade;
    }

    /// <summary>
    /// Clear all barricades
    /// </summary>
    private void ClearBarricades()
    {
        foreach (var barricade in barricades)
        {
            DestroyImmediate(barricade);
        }
        barricades.Clear();
    }
    #endregion

    #region Weather System
    /// <summary>
    /// Set weather type and spawn/show corresponding effect
    /// </summary>
    public void SetWeather(WeatherType weather)
    {
        currentWeather = weather;

        // Disable all weather effects
        DisallWeatherEffects();

        // Enable selected weather
        GameObject weatherObject = GetWeatherObject(weather);
        if (weatherObject != null)
        {
            weatherObject.SetActive(true);
            Debug.Log($"Weather set to: {weather}");
        }
    }

    /// <summary>
    /// Disable all weather effects
    /// </summary>
    private void DisallWeatherEffects()
    {
        foreach (var weather in weatherObjects.Values)
        {
            if (weather != null)
                weather.SetActive(false);
        }
    }

    /// <summary>
    /// Get or create weather object for given type
    /// </summary>
    private GameObject GetWeatherObject(WeatherType weather)
    {
        if (weatherObjects.ContainsKey(weather) && weatherObjects[weather] != null)
        {
            return weatherObjects[weather];
        }

        GameObject weatherObject = null;

        switch (weather)
        {
            case WeatherType.Rain:
                weatherObject = rainPrefab;
                break;
            case WeatherType.Snow:
                weatherObject = snowPrefab;
                break;
            case WeatherType.Fog:
                weatherObject = fogPrefab;
                break;
            case WeatherType.Storm:
                weatherObject = stormPrefab;
                break;
            case WeatherType.Dust:
                weatherObject = dustPrefab;
                break;
        }

        if (weatherObject != null)
        {
            weatherObjects[weather] = weatherObject;
        }

        return weatherObject;
    }

    /// <summary>
    /// Toggle weather effect on/off
    /// </summary>
    public void ToggleWeather(WeatherType weather, bool enabled)
    {
        GameObject weatherObject = GetWeatherObject(weather);
        if (weatherObject != null)
        {
            weatherObject.SetActive(enabled);
        }
    }

    /// <summary>
    /// Check if specific weather is currently active
    /// </summary>
    public bool IsWeatherActive(WeatherType weather)
    {
        GameObject weatherObject = GetWeatherObject(weather);
        return weatherObject != null && weatherObject.activeSelf;
    }
    #endregion

    #region Arena Cycling & Presets
    /// <summary>
    /// Store current arena as a preset
    /// </summary>
    public void StoreCurrentArenaAsPreset()
    {
        if (arenaPresets.Count >= maxStoredArenas)
        {
            Debug.LogWarning($"Maximum stored arenas ({maxStoredArenas}) reached. Cannot store more presets.");
            return;
        }

        ArenaPreset preset = new ArenaPreset
        {
            type = arenaType,
            heightVariation = heightVariation,
            meshResolution = meshResolution,
            arenaScale = arenaScale,
            hasBarricades = addBarricades,
            barricadeCount = barricadeCount,
            meshData = Instantiate(generatedMesh),
            seed = currentSeed
        };

        arenaPresets.Add(preset);
        Debug.Log($"Arena preset stored! ({arenaPresets.Count}/{maxStoredArenas})");
    }

    /// <summary>
    /// Load arena from stored preset
    /// </summary>
    public void LoadPreset(int presetIndex)
    {
        if (presetIndex < 0 || presetIndex >= arenaPresets.Count)
        {
            Debug.LogWarning($"Invalid preset index: {presetIndex}");
            return;
        }

        ArenaPreset preset = arenaPresets[presetIndex];
        currentPresetIndex = presetIndex;

        // Apply preset settings
        arenaType = preset.type;
        heightVariation = preset.heightVariation;
        meshResolution = preset.meshResolution;
        arenaScale = preset.arenaScale;
        // addBarricades = preset.hasBarricades;
        barricadeCount = preset.barricadeCount;
        currentSeed = preset.seed;

        // Load mesh
        if (preset.meshData != null)
        {
            generatedMesh = Instantiate(preset.meshData);
            meshFilter.mesh = generatedMesh;
            UpdateMeshCollider();
        }

        // Spawn barricades
        if (addBarricades)
        {
            SpawnBarricades();
        }
        else
        {
            ClearBarricades();
        }

        Debug.Log($"Loaded preset {presetIndex}: {preset.type}");
    }

    /// <summary>
    /// Cycle to next preset
    /// </summary>
    [ContextMenu("Cycle Next Preset")]
    public void CycleNextPreset()
    {
        if (arenaPresets.Count == 0)
        {
            Debug.LogWarning("No presets stored!");
            return;
        }

        currentPresetIndex = (currentPresetIndex + 1) % arenaPresets.Count;
        
        if (enableWarpAnimation)
        {
            if (warpCoroutine != null)
                StopCoroutine(warpCoroutine);
            warpCoroutine = StartCoroutine(MorphToPreset(currentPresetIndex));
        }
        else
        {
            LoadPreset(currentPresetIndex);
        }
    }

    /// <summary>
    /// Cycle to previous preset
    /// </summary>
    [ContextMenu("Cycle Previous Preset")]
    public void CyclePreviousPreset()
    {
        if (arenaPresets.Count == 0)
        {
            Debug.LogWarning("No presets stored!");
            return;
        }

        currentPresetIndex = (currentPresetIndex - 1 + arenaPresets.Count) % arenaPresets.Count;
        
        if (enableWarpAnimation)
        {
            if (warpCoroutine != null)
                StopCoroutine(warpCoroutine);
            warpCoroutine = StartCoroutine(MorphToPreset(currentPresetIndex));
        }
        else
        {
            LoadPreset(currentPresetIndex);
        }
    }

    /// <summary>
    /// Generate and store multiple random arenas
    /// </summary>
    public void GenerateAndStoreRandomArenas(int count)
    {
        // Get all arena types
        ArenaType[] allArenaTypes = System.Enum.GetValues(typeof(ArenaType)) as ArenaType[];
        count = Mathf.Min(count, maxStoredArenas, allArenaTypes.Length);

        // Create a list and shuffle it to avoid repeats
        List<ArenaType> availableTypes = new(allArenaTypes);
        ShuffleList(availableTypes);

        for (int i = 0; i < count; i++)
        {
            // Pick from available types
            arenaType = availableTypes[i];
            heightVariation = Random.Range(0.5f, 5f);
            barricadeCount = Random.Range(2, 8);

            GenerateArena();
            StoreCurrentArenaAsPreset();
        }

        if (arenaPresets.Count > 0)
        {
            LoadPreset(0);
        }
    }

    /// <summary>
    /// Fisher-Yates shuffle for randomizing list order
    /// </summary>
    private void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            // Swap
            T temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    /// <summary>
    /// Clear all stored presets
    /// </summary>
    public void ClearAllPresets()
    {
        arenaPresets.Clear();
        currentPresetIndex = 0;
        Debug.Log("All arena presets cleared!");
    }

    /// <summary>
    /// Get information about stored presets
    /// </summary>
    public string GetPresetsInfo()
    {
        string info = $"Stored Arenas: {arenaPresets.Count}/{maxStoredArenas}\n";
        for (int i = 0; i < arenaPresets.Count; i++)
        {
            info += $"[{i}] {arenaPresets[i].type} (Seed: {arenaPresets[i].seed})\n";
        }
        return info;
    }
    #endregion

    #region Public Settings Methods
    /// <summary>
    /// Change arena type
    /// </summary>
    public void SetArenaType(ArenaType type)
    {
        arenaType = type;
        GenerateArena();
    }

    /// <summary>
    /// Change mesh resolution
    /// </summary>
    public void SetMeshResolution(int resolution)
    {
        meshResolution = Mathf.Clamp(resolution, 10, 100);
        GenerateArena();
    }

    /// <summary>
    /// Change arena scale
    /// </summary>
    public void SetArenaScale(float scale)
    {
        arenaScale = Mathf.Clamp(scale, 5f, 50f);
        GenerateArena();
    }

    /// <summary>
    /// Change height variation
    /// </summary>
    public void SetHeightVariation(float variation)
    {
        heightVariation = Mathf.Clamp(variation, 0f, 10f);
        GenerateArena();
    }

    /// <summary>
    /// Toggle barricades on/off
    /// </summary>
    public void SetBarricades(bool enabled)
    {
        addBarricades = enabled;
        if (enabled)
        {
            SpawnBarricades();
        }
        else
        {
            ClearBarricades();
        }
    }

    /// <summary>
    /// Set number of barricades
    /// </summary>
    public void SetBarricadeCount(int count)
    {
        barricadeCount = Mathf.Clamp(count, 0, 12);
        if (addBarricades)
        {
            SpawnBarricades();
        }
    }

    #endregion

    #region Noise Settings
    /// <summary>
    /// Set Perlin noise scale (frequency)
    /// </summary>
    public void SetNoiseScale(float scale)
    {
        noiseScale = Mathf.Clamp(scale, 0.1f, 10f);
        GenerateArena();
    }

    /// <summary>
    /// Set noise offset for different variations
    /// </summary>
    public void SetNoiseOffset(float offset)
    {
        noiseOffset = offset;
        GenerateArena();
    }

    /// <summary>
    /// Set number of noise octaves for terrain detail
    /// More octaves = more detailed terrain
    /// </summary>
    public void SetNoiseOctaves(int octaves)
    {
        noiseOctaves = Mathf.Clamp(octaves, 1, 8);
        GenerateArena();
    }

    /// <summary>
    /// Set noise persistence (amplitude falloff per octave)
    /// Higher = more influence from higher frequency details
    /// </summary>
    public void SetNoisePersistence(float persistence)
    {
        noisePersistence = Mathf.Clamp01(persistence);
        GenerateArena();
    }

    /// <summary>
    /// Set noise lacunarity (frequency multiplier per octave)
    /// Higher = more dramatic frequency changes
    /// </summary>
    public void SetNoiseLacunarity(float lacunarity)
    {
        noiseLacunarity = Mathf.Clamp(lacunarity, 1.5f, 4f);
        GenerateArena();
    }

    /// <summary>
    /// Toggle ridged noise for craggy/mountainous terrain
    /// </summary>
    public void SetRidgedNoise(bool enabled)
    {
        useRidgedNoise = enabled;
        GenerateArena();
    }

    /// <summary>
    /// Get current noise settings as string
    /// </summary>
    public string GetNoiseSettingsInfo()
    {
        return $"Noise Settings:\n" +
               $"Scale: {noiseScale:F2}\n" +
               $"Octaves: {noiseOctaves}\n" +
               $"Persistence: {noisePersistence:F2}\n" +
               $"Lacunarity: {noiseLacunarity:F2}\n" +
               $"Offset: {noiseOffset:F2}\n" +
               $"Ridged: {useRidgedNoise}";
    }
    #endregion

    #region Morph Animation
    /// <summary>
    /// Smoothly morph from current arena to next arena with elastic visual effects
    /// </summary>
    private IEnumerator MorphToPreset(int presetIndex)
    {
        // Store original mesh vertices
        Vector3[] originalVertices = generatedMesh.vertices.Clone() as Vector3[];
        Vector3 originalScale = meshFilter.transform.localScale;
        
        // Get the target preset
        ArenaPreset targetPreset = arenaPresets[presetIndex];
        
        // Generate target mesh vertices
        Vector3[] targetVertices = GenerateTargetMeshVertices(targetPreset);
        
        float elapsed = 0f;
        
        while (elapsed < warpDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / warpDuration);
            
            // Smooth easing in and out
            float easeProgress = EaseInOutQuad(progress);
            
            // Morph vertices between old and new with smooth interpolation
            Vector3[] morphedVertices = new Vector3[originalVertices.Length];
            for (int i = 0; i < originalVertices.Length; i++)
            {
                morphedVertices[i] = Vector3.Lerp(originalVertices[i], targetVertices[i], easeProgress);
            }
            
            generatedMesh.vertices = morphedVertices;
            generatedMesh.RecalculateNormals();
            
            meshFilter.transform.Rotate(0f, 360f * Time.deltaTime * warpIntensity, 0f); // Add some rotation for extra effect
            
            yield return null;
        }
        
        // Reset transform cleanly
        meshFilter.transform.localScale = Vector3.one;
        
        // Load the actual preset
        LoadPreset(presetIndex);
        
        warpCoroutine = null;
    }
    
    /// <summary>
    /// Quad easing in and out - smooth acceleration and deceleration
    /// </summary>
    private float EaseInOutQuad(float t)
    {
        return t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t;
    }
    
    /// <summary>
    /// Generate target mesh vertices based on preset settings
    /// </summary>
    private Vector3[] GenerateTargetMeshVertices(ArenaPreset preset)
    {
        Vector3[] vertices = new Vector3[(meshResolution + 1) * (meshResolution + 1)];
        
        // Temporarily swap settings to generate new mesh
        ArenaType originalType = arenaType;
        float originalHeightVar = heightVariation;
        float originalScale = arenaScale;
        
        arenaType = preset.type;
        heightVariation = preset.heightVariation;
        arenaScale = preset.arenaScale;
        
        // Generate vertices
        for (int z = 0; z <= meshResolution; z++)
        {
            for (int x = 0; x <= meshResolution; x++)
            {
                float uvX = (float)x / meshResolution;
                float uvY = (float)z / meshResolution;
                
                float posX = (uvX - 0.5f) * arenaScale;
                float posZ = (uvY - 0.5f) * arenaScale;
                
                float height = CalculateTerrainHeight(posX, posZ, uvX, uvY);
                
                int index = z * (meshResolution + 1) + x;
                vertices[index] = new Vector3(posX, height, posZ);
            }
        }
        
        // Restore original settings
        arenaType = originalType;
        heightVariation = originalHeightVar;
        arenaScale = originalScale;
        
        return vertices;
    }
    
    /// <summary>
    /// Set warp animation duration
    /// </summary>
    public void SetWarpDuration(float duration)
    {
        warpDuration = Mathf.Clamp(duration, 0.2f, 3f);
    }

    /// <summary>
    /// Set warp animation intensity
    /// </summary>
    public void SetWarpIntensity(float intensity)
    {
        warpIntensity = Mathf.Clamp01(intensity);
    }

    /// <summary>
    /// Enable/disable warp animation
    /// </summary>
    public void SetWarpAnimationEnabled(bool enabled)
    {
        enableWarpAnimation = enabled;
    }
    #endregion
}


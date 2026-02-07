using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Central database for all available materials.
/// Singleton ScriptableObject that manages material lookups and random selection.
/// Create via Assets > Create > Bey > Material Database
/// </summary>
[CreateAssetMenu(fileName = "MaterialDatabase", menuName = "Bey/Material Database", order = 1)]
public class MaterialDatabase : ScriptableObject
{
    #region Singleton
    private static MaterialDatabase _instance;
    
    public static MaterialDatabase Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<MaterialDatabase>("MaterialDatabase");
                if (_instance == null)
                {
                    Debug.LogError("MaterialDatabase not found in Resources folder! Create one at Resources/MaterialDatabase.asset");
                }
                else
                {
                    _instance.Initialize();
                }
            }
            return _instance;
        }
    }
    #endregion

    #region Serialized Fields
    [Header("Materials")]
    [Tooltip("All available materials in the game")]
    [SerializeField] private List<MaterialData> materials = new List<MaterialData>();
    
    [Header("Default Material")]
    [Tooltip("Fallback material when none is specified")]
    [SerializeField] private MaterialData defaultMaterial;
    #endregion

    #region Private Fields
    private Dictionary<string, MaterialData> materialLookup;
    private float[] cachedChances;
    private float totalChance;
    private bool isInitialized;
    #endregion

    #region Public Properties
    public IReadOnlyList<MaterialData> AllMaterials => materials;
    public MaterialData DefaultMaterial => defaultMaterial;
    public int Count => materials.Count;
    #endregion

    #region Initialization
    public void Initialize()
    {
        if (isInitialized) return;
        
        BuildLookup();
        CacheChances();
        isInitialized = true;
    }

    private void BuildLookup()
    {
        materialLookup = new Dictionary<string, MaterialData>(materials.Count);
        
        foreach (var material in materials)
        {
            if (material == null) continue;
            
            string id = material.MaterialId;
            if (!materialLookup.ContainsKey(id))
            {
                materialLookup[id] = material;
            }
            else
            {
                Debug.LogWarning($"Duplicate material ID found: {id}. Skipping.");
            }
        }
    }

    private void CacheChances()
    {
        cachedChances = new float[materials.Count];
        totalChance = 0f;
        
        for (int i = 0; i < materials.Count; i++)
        {
            if (materials[i] != null)
            {
                cachedChances[i] = materials[i].DropChance;
                totalChance += cachedChances[i];
            }
        }
    }
    #endregion

    #region Public API
    /// <summary>
    /// Get material by ID.
    /// </summary>
    public MaterialData GetMaterial(string materialId)
    {
        if (!isInitialized) Initialize();
        
        if (string.IsNullOrEmpty(materialId))
            return defaultMaterial;
        
        if (materialLookup.TryGetValue(materialId, out var material))
            return material;
        
        Debug.LogWarning($"Material not found: {materialId}. Returning default.");
        return defaultMaterial;
    }

    /// <summary>
    /// Get material by index.
    /// </summary>
    public MaterialData GetMaterialAt(int index)
    {
        if (index < 0 || index >= materials.Count)
            return defaultMaterial;
        
        return materials[index] ?? defaultMaterial;
    }

    /// <summary>
    /// Get a random material based on drop chances.
    /// </summary>
    public MaterialData GetRandomMaterial()
    {
        if (!isInitialized) Initialize();
        
        if (materials.Count == 0)
            return defaultMaterial;
        
        float roll = Random.Range(0f, totalChance);
        float cumulative = 0f;
        
        for (int i = 0; i < materials.Count; i++)
        {
            cumulative += cachedChances[i];
            if (roll <= cumulative)
                return materials[i];
        }
        
        return materials[materials.Count - 1];
    }

    /// <summary>
    /// Get a random material excluding certain materials.
    /// </summary>
    public MaterialData GetRandomMaterialExcluding(params MaterialData[] exclude)
    {
        if (!isInitialized) Initialize();
        
        var excludeSet = new HashSet<MaterialData>(exclude);
        var validMaterials = new List<MaterialData>();
        var validChances = new List<float>();
        float validTotal = 0f;
        
        for (int i = 0; i < materials.Count; i++)
        {
            if (materials[i] != null && !excludeSet.Contains(materials[i]))
            {
                validMaterials.Add(materials[i]);
                validChances.Add(cachedChances[i]);
                validTotal += cachedChances[i];
            }
        }
        
        if (validMaterials.Count == 0)
            return defaultMaterial;
        
        float roll = Random.Range(0f, validTotal);
        float cumulative = 0f;
        
        for (int i = 0; i < validMaterials.Count; i++)
        {
            cumulative += validChances[i];
            if (roll <= cumulative)
                return validMaterials[i];
        }
        
        return validMaterials[validMaterials.Count - 1];
    }

    /// <summary>
    /// Get all materials with a specific special effect.
    /// </summary>
    public List<MaterialData> GetMaterialsWithEffect(SpecialEffect effect)
    {
        var result = new List<MaterialData>();
        
        foreach (var material in materials)
        {
            if (material != null && material.SpecialEffect == effect)
                result.Add(material);
        }
        
        return result;
    }

    /// <summary>
    /// Get all materials within a weight tier.
    /// </summary>
    public List<MaterialData> GetMaterialsByWeight(WeightTier tier)
    {
        var result = new List<MaterialData>();
        
        foreach (var material in materials)
        {
            if (material != null && material.WeightTier == tier)
                result.Add(material);
        }
        
        return result;
    }

    /// <summary>
    /// Check if a material ID exists.
    /// </summary>
    public bool HasMaterial(string materialId)
    {
        if (!isInitialized) Initialize();
        return materialLookup.ContainsKey(materialId);
    }

    /// <summary>
    /// Get index of a material.
    /// </summary>
    public int IndexOf(MaterialData material)
    {
        return materials.IndexOf(material);
    }
    #endregion

    #region Editor
    private void OnValidate()
    {
        isInitialized = false;
    }

    /// <summary>
    /// Force rebuild of internal caches (call after modifying materials list).
    /// </summary>
    public void RebuildCaches()
    {
        isInitialized = false;
        Initialize();
    }
    #endregion
}

using UnityEngine;
using System.Collections.Generic;
using TMPro;


[System.Serializable]
public struct ChanceOption
{
    [Range(0f, 100f)] public float chance;
}

[System.Serializable]
public class StatDistribution
{
    public enum CurveType { Linear, Exponential, Bell, Uniform, Custom }
    
    [Tooltip("Type of distribution curve for stat generation")]
    public CurveType curveType = CurveType.Exponential;
    
    [Tooltip("Custom curve for fine-tuned control (only used when curveType is Custom)")]
    public AnimationCurve customCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    
    [Tooltip("Bias towards lower (>1) or higher (<1) values")]
    [Range(0.1f, 5f)] public float bias = 2f;
    
    [Tooltip("Standard deviation for bell curve distribution")]
    [Range(0.1f, 0.5f)] public float bellWidth = 0.25f;
    
    [Tooltip("Center point for bell curve (0-1 normalized)")]
    [Range(0f, 1f)] public float bellCenter = 0.5f;

    public float Sample()
    {
        float t = Random.value;
        return curveType switch
        {
            CurveType.Linear => t,
            CurveType.Exponential => Mathf.Pow(t, bias),
            CurveType.Bell => SampleBellCurve(),
            CurveType.Uniform => t,
            CurveType.Custom => customCurve.Evaluate(t),
            _ => t
        };
    }

    private float SampleBellCurve()
    {
        // Box-Muller transform for Gaussian distribution
        float u1 = 1f - Random.value;
        float u2 = 1f - Random.value;
        float normal = Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Sin(2f * Mathf.PI * u2);
        float result = bellCenter + normal * bellWidth;
        return Mathf.Clamp01(result);
    }
}



[System.Serializable]
public class PartStatRanges
{
    public Vector2 spinRange = new Vector2(5, 50);
    public Vector2 resistRange = new Vector2(5, 50);
    
    [Tooltip("Override distribution for this part type")]
    public bool useCustomDistribution = false;
    public StatDistribution customDistribution = new StatDistribution();
}

public class PartsManager : MonoBehaviour
{
    public static PartsManager Instance { get; private set; }
    
    [Header("Materials")]
    [Tooltip("Reference to the MaterialDatabase ScriptableObject. If null, will use MaterialDatabase.Instance")]
    [SerializeField] private MaterialDatabase materialDatabase;
    
    [Header("Legacy Materials (Deprecated)")]
    [Tooltip("Legacy material list - Use MaterialDatabase instead")]
    [SerializeField] private List<MaterialProperties> legacyMaterialProperties;

    [Header("Part Prefabs")]
    public GameObject[] crownPrefabs;
    public GameObject[] linkPrefabs;
    public GameObject[] driverPrefabs;
    
    [Header("Bling Prefabs")]
    public GameObject[] commonBling;
    public GameObject[] epicBling;
    public GameObject[] legendaryBling;
    
    [Header("Runtime Collections")]
    public List<Crown> crowns;
    public List<Link> links;
    public List<Driver> drivers;
    public List<Bling> blings;
    
    [SerializeField] private int beyLayerMask;

    [Header("=== STAT GENERATION SYSTEM ===")]
    [Tooltip("Global distribution settings for all stat generation")]
    [SerializeField] private StatDistribution globalDistribution = new StatDistribution();
    
    [Header("Part-Specific Ranges")]
    [SerializeField] private PartStatRanges crownStats = new PartStatRanges();
    [SerializeField] private PartStatRanges linkStats = new PartStatRanges();
    [SerializeField] private PartStatRanges driverStats = new PartStatRanges();
    [SerializeField] private PartStatRanges blingStats = new PartStatRanges { spinRange = new Vector2(2, 25), resistRange = new Vector2(2, 25) };

    [Header("Stat Constraints")]
    [SerializeField, Range(1, 10)] private int statIncrement = 5;
    [SerializeField] private float maxStatValue = 50;
    [SerializeField, Tooltip("Minimum difference between spin and resistance stats")]
    [Range(0, 20)] private int minStatDifference = 5;



    [System.Serializable]
    public struct BlingRarity
    {
        public string name;
        public float costMultiplier;
        [Range(0f, 100f)] public float chance;
        public Color displayColor;
        [Tooltip("Stat bonus multiplier for this rarity")]
        [Range(1f, 3f)] public float statBonus;
    }

    [Header("=== BLING RARITY SYSTEM ===")]
    [SerializeField] private BlingRarity commonBlingRarity = new BlingRarity 
    { 
        name = "common", costMultiplier = 1f, chance = 60f, 
        displayColor = Color.gray, statBonus = 1f 
    };
    [SerializeField] private BlingRarity epicBlingRarity = new BlingRarity 
    { 
        name = "epic", costMultiplier = 2.5f, chance = 30f, 
        displayColor = new Color(0.6f, 0.2f, 0.8f), statBonus = 1.5f 
    };
    [SerializeField] private BlingRarity legendaryBlingRarity = new BlingRarity 
    { 
        name = "legendary", costMultiplier = 5f, chance = 10f, 
        displayColor = new Color(1f, 0.84f, 0f), statBonus = 2f 
    };
    
    [Header("=== COST CALCULATION ===")]
    [SerializeField] private float baseBlingCost = 100f;
    [SerializeField] private float baseCrownCost = 300f;
    [SerializeField] private float baseLinkCost = 250f;
    [SerializeField] private float baseDriverCost = 200f;
    
    [Tooltip("How much each stat point affects cost")]
    [SerializeField, Range(0.01f, 2f)] private float costPerStatPoint = 0.05f;
    
    [Tooltip("Additional randomness in cost calculation (±%)")]
    [SerializeField, Range(0f, 30f)] private float costVariance = 10f;

    [Header("=== RARITY SYSTEM ===")]
    [Tooltip("Stat total thresholds for rarity assignment. Each threshold determines the minimum stat total for that rarity.")]
    [SerializeField, Range(1, 30)] private int commonThreshold = 5;      // Common: 5+ total
    [SerializeField, Range(10, 40)] private int uncommonThreshold = 15;  // Uncommon: 15+ total
    [SerializeField, Range(20, 60)] private int rareThreshold = 30;      // Rare: 30+ total
    [SerializeField, Range(30, 80)] private int epicThreshold = 50;      // Epic: 50+ total
    [SerializeField, Range(50, 100)] private int legendaryThreshold = 75; // Legendary: 75+ total
    
    [Tooltip("Bonus rarity level for lucky rolls")]
    [SerializeField, Range(0, 4)] private int luckyRarityBoost = 1;

    [Header("=== RANDOMNESS SETTINGS ===")]
    [Tooltip("Seed for reproducible results (0 = random each time)")]
    [SerializeField] private int randomSeed = 0;
    
    [Tooltip("Add slight random perturbation to final stats")]
    [SerializeField, Range(0f, 20f)] private float statNoise = 5f;
    
    [Tooltip("Lucky roll chance - parts get bonus stats")]
    [SerializeField, Range(0f, 10f)] private float luckyRollChance = 2f;
    
    [Tooltip("Lucky roll stat bonus multiplier")]
    [SerializeField, Range(1.1f, 2f)] private float luckyRollBonus = 1.3f;

    // Cache for material chances
    private ChanceOption[] cachedMaterialChances;


    #region Core Sampling Methods
    
    private StatDistribution GetDistributionFor(PartStatRanges partStats)
    {
        return partStats.useCustomDistribution ? partStats.customDistribution : globalDistribution;
    }

    private int SampleFromRange(Vector2 range, StatDistribution distribution)
    {
        int minVal = Mathf.FloorToInt(Mathf.Min(range.x, range.y));
        int maxVal = Mathf.FloorToInt(Mathf.Max(range.x, range.y));
        
        int minSteps = Mathf.FloorToInt((float)minVal / statIncrement);
        int maxSteps = Mathf.FloorToInt((float)maxVal / statIncrement);
        
        float t = distribution.Sample();
        int step = Mathf.RoundToInt(Mathf.Lerp(minSteps, maxSteps, t));
        
        return step * statIncrement;
    }

    private int SampleFromRangeExcluding(Vector2 range, StatDistribution distribution, int excludeValue, int minDiff)
    {
        int minVal = Mathf.FloorToInt(Mathf.Min(range.x, range.y));
        int maxVal = Mathf.FloorToInt(Mathf.Max(range.x, range.y));
        
        int minSteps = Mathf.FloorToInt((float)minVal / statIncrement);
        int maxSteps = Mathf.FloorToInt((float)maxVal / statIncrement);
        int totalSteps = maxSteps - minSteps + 1;
        
        if (totalSteps <= 1)
        {
            int baseVal = minSteps * statIncrement;
            int diff = Mathf.Abs(baseVal - excludeValue);
            if (diff < minDiff)
                return Mathf.FloorToInt(Mathf.Min(baseVal + minDiff, maxStatValue));
            return baseVal;
        }
        
        int excludeStep = excludeValue / statIncrement;
        int minDiffSteps = Mathf.CeilToInt((float)minDiff / statIncrement);
        
        // Try sampling with distribution, ensuring minimum difference
        for (int attempt = 0; attempt < 5; attempt++)
        {
            float t = distribution.Sample();
            int step = Mathf.RoundToInt(Mathf.Lerp(minSteps, maxSteps, t));
            
            if (Mathf.Abs(step - excludeStep) >= minDiffSteps)
                return step * statIncrement;
        }
        
        // Fallback: offset from excluded value
        int offset = minDiffSteps * (Random.value > 0.5f ? 1 : -1);
        int fallbackStep = Mathf.Clamp(excludeStep + offset, minSteps, maxSteps);
        
        if (Mathf.Abs(fallbackStep - excludeStep) < minDiffSteps)
            fallbackStep = excludeStep > (minSteps + maxSteps) / 2 
                ? excludeStep - minDiffSteps 
                : excludeStep + minDiffSteps;
        
        return Mathf.Max(1, Mathf.Clamp(fallbackStep * statIncrement, minVal, (int)maxStatValue));
    }

    private int RoundToIncrement(float value)
    {
        return Mathf.RoundToInt(value / statIncrement) * statIncrement;
    }

    private int ApplyNoise(int value)
    {
        if (statNoise <= 0) return value;
        
        float noise = Random.Range(-statNoise, statNoise);
        return RoundToIncrement(Mathf.Clamp(value + noise, 1, maxStatValue));
    }

    private bool IsLuckyRoll()
    {
        return Random.value * 100f < luckyRollChance;
    }

    private Rarity DetermineRarityFromStats(int spin, int resistance, bool isLucky, MaterialData materialData = null)
    {
        int statTotal = spin + resistance;
        
        // Determine base rarity from stat total
        Rarity baseRarity = statTotal >= legendaryThreshold ? Rarity.Legendary :
                           statTotal >= epicThreshold ? Rarity.Epic :
                           statTotal >= rareThreshold ? Rarity.Rare :
                           statTotal >= uncommonThreshold ? Rarity.Uncommon :
                           Rarity.Common;
        
        // Factor in material rarity (lower spawn chance = higher rarity boost)
        if (materialData != null)
        {
            float materialChance = materialData.DropChance;
            int materialRarityBoost = 0;
            
            // Convert material spawn chance to rarity boost (lower chance = higher boost)
            if (materialChance <= 5f) // Very rare materials (≤5%)
                materialRarityBoost = 2;
            else if (materialChance <= 15f) // Rare materials (≤15%)
                materialRarityBoost = 1;
            else if (materialChance <= 35f) // Uncommon materials (≤35%)
                materialRarityBoost = 0;
            else // Common materials (>35%)
                materialRarityBoost = -1; // Actually lower rarity for very common materials
            
            // Apply material rarity boost
            if (materialRarityBoost != 0)
            {
                int rarityValue = (int)baseRarity + materialRarityBoost;
                baseRarity = (Rarity)Mathf.Clamp(rarityValue, 0, 4); // Clamp to valid rarity range
            }
        }
        
        // Apply lucky bonus if applicable
        if (isLucky && luckyRarityBoost > 0)
        {
            int rarityValue = (int)baseRarity + luckyRarityBoost;
            baseRarity = (Rarity)Mathf.Clamp(rarityValue, 0, 4); // Clamp to valid rarity range
        }
        
        return baseRarity;
    }

    #endregion



    #region Cost Calculation

    /// <summary>
    /// Calculate part cost based on stats and material.
    /// </summary>
    private int CalculateCost(int spin, int resistance, float baseCost, MaterialData material)
    {
        float statTotal = spin + resistance;
        float statMultiplier = 1f + (statTotal * costPerStatPoint);
        
        int materialCost = material != null ? material.AdditionalCost : 0;
        float baseFinalCost = (baseCost * statMultiplier) + materialCost;
        
        // Apply variance
        if (costVariance > 0)
        {
            baseFinalCost *= 1f + Random.Range(-costVariance, costVariance) / 100f;
        }
        
        return Mathf.Max(1, Mathf.FloorToInt(baseFinalCost));
    }

    /// <summary>
    /// Legacy cost calculation for backwards compatibility.
    /// </summary>
    private int CalculateCostLegacy(int spin, int resistance, float baseCost, MaterialProperties material)
    {
        float statTotal = spin + resistance;
        float statMultiplier = 1f + (statTotal * costPerStatPoint);
        
        float baseFinalCost = (baseCost * statMultiplier) + material.additionalCost;
        
        if (costVariance > 0)
        {
            baseFinalCost *= 1f + Random.Range(-costVariance, costVariance) / 100f;
        }
        
        return Mathf.Max(1, Mathf.FloorToInt(baseFinalCost));
    }

    #endregion

    #region Material System

    /// <summary>
    /// Get the active MaterialDatabase (serialized reference or singleton).
    /// </summary>
    private MaterialDatabase GetMaterialDatabase()
    {
        if (materialDatabase != null)
            return materialDatabase;
        
        return MaterialDatabase.Instance;
    }

    /// <summary>
    /// Get a random MaterialData from the database.
    /// </summary>
    private MaterialData GetRandomMaterial()
    {
        var db = GetMaterialDatabase();
        
        if (db != null)
            return db.GetRandomMaterial();
        
        // Fallback to legacy system if no database available
        return GetRandomMaterialLegacy();
    }

    /// <summary>
    /// Legacy fallback for when MaterialDatabase is not available.
    /// </summary>
    private MaterialData GetRandomMaterialLegacy()
    {
        if (legacyMaterialProperties == null || legacyMaterialProperties.Count == 0)
            return null;

        if (cachedMaterialChances == null || cachedMaterialChances.Length != legacyMaterialProperties.Count)
        {
            cachedMaterialChances = new ChanceOption[legacyMaterialProperties.Count];
            for (int i = 0; i < legacyMaterialProperties.Count; i++)
                cachedMaterialChances[i] = legacyMaterialProperties[i].chance;
        }

        int index = PickByChance(cachedMaterialChances);
        
        // Return null - caller should use legacy materialProperties directly
        Debug.LogWarning("PartsManager: Using legacy material system. Consider setting up MaterialDatabase.");
        return null;
    }

    /// <summary>
    /// Apply material to all renderers on a part.
    /// </summary>
    private void ApplyMaterialToRenderers(Transform root, Material material)
    {
        if (material == null) return;
        
        var renderers = root.GetComponentsInChildren<Renderer>(includeInactive: false);
        
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sharedMaterials = new Material[] { material };
            renderers[i].gameObject.layer = beyLayerMask;
        }
    }

    /// <summary>
    /// Apply MaterialData to a part (sets material and renders).
    /// </summary>
    private void ApplyMaterialToPart(Part part, MaterialData materialData)
    {
        if (materialData == null) return;
        
        part.Material = materialData;
        
        if (materialData.RenderMaterial != null)
            ApplyMaterialToRenderers(part.transform, materialData.RenderMaterial);
    }

    #endregion

    #region Attribute Assignment

    private void AssignStats(Part part, PartStatRanges ranges, float baseCost)
    {
        var distribution = GetDistributionFor(ranges);
        bool isLucky = IsLuckyRoll();
        
        // Generate base stats
        int baseSpin = SampleFromRange(ranges.spinRange, distribution);
        int baseResist = SampleFromRangeExcluding(ranges.resistRange, distribution, baseSpin, minStatDifference);
        
        int finalSpin = baseSpin;
        int finalResist = baseResist;
        
        // Apply lucky bonus
        if (isLucky)
        {
            finalSpin = RoundToIncrement(finalSpin * luckyRollBonus);
            finalResist = RoundToIncrement(finalResist * luckyRollBonus);
        }
        
        // Apply noise and clamp (minimum value of 1)
        finalSpin = Mathf.Clamp(ApplyNoise(finalSpin), 2, (int)maxStatValue);
        finalResist = Mathf.Clamp(ApplyNoise(finalResist), 2, (int)maxStatValue);
        
        // Apply material using new MaterialData system
        MaterialData materialData = GetRandomMaterial();
        ApplyMaterialToPart(part, materialData);
        
        // Determine rarity based on stats and material
        Rarity partRarity = DetermineRarityFromStats(finalSpin, finalResist, isLucky, materialData);
        
        // Assign to part
        part.spin = finalSpin;
        part.resistance = finalResist;
        part.rarity = partRarity;
        part.SetIsLucky(isLucky);
        part.SetLuckBonus(isLucky ? finalSpin + finalResist : 1f);
        
        // Calculate cost using MaterialData
        part.SetCost(CalculateCost(finalSpin, finalResist, baseCost, materialData));
    }

    private void AssignAttributesTo(Crown comp)
    {
        AssignStats(comp, crownStats, baseCrownCost);
    }

    private void AssignAttributesTo(Link comp)
    {
        AssignStats(comp, linkStats, baseLinkCost);
    }

    private void AssignAttributesTo(Driver comp)
    {
        AssignStats(comp, driverStats, baseDriverCost);
    }

    private void AssignAttributesTo(Bling comp, BlingRarity rarity)
    {
        var distribution = GetDistributionFor(blingStats);
        bool isLucky = IsLuckyRoll();
        
        int baseSpin = SampleFromRange(blingStats.spinRange, distribution);
        int baseResist = SampleFromRangeExcluding(blingStats.resistRange, distribution, baseSpin, minStatDifference);
        
        // Apply rarity bonus
        float spinMult = rarity.statBonus;
        float resistMult = rarity.statBonus;
        
        int finalSpin = RoundToIncrement(baseSpin * spinMult);
        int finalResist = RoundToIncrement(baseResist * resistMult);
        
        if (isLucky)
        {
            finalSpin = RoundToIncrement(finalSpin * luckyRollBonus);
            finalResist = RoundToIncrement(finalResist * luckyRollBonus);
        }
        
        finalSpin = Mathf.Clamp(ApplyNoise(finalSpin), 1, (int)maxStatValue);
        finalResist = Mathf.Clamp(ApplyNoise(finalResist), 1, (int)maxStatValue);
        
        // Apply material using new MaterialData system
        MaterialData materialData = GetRandomMaterial();
        ApplyMaterialToPart(comp, materialData);
        
        // Determine rarity based on stats and material
        Rarity partRarity = DetermineRarityFromStats(finalSpin, finalResist, isLucky, materialData);
        
        comp.spin = finalSpin;
        comp.resistance = finalResist;
        comp.SetIsLucky(isLucky);
        comp.SetLuckBonus(isLucky ? finalSpin + finalResist : 1f);   
        comp.rarity = partRarity;
        
        comp.SetCost(Mathf.FloorToInt(baseBlingCost * rarity.costMultiplier));
    }

    /// <summary>
    /// Assigns low but workable stats to a part (for budget options).
    /// Uses reduced stat ranges while maintaining playability.
    /// </summary>
    private void AssignBudgetStats(Part part, PartStatRanges ranges, float baseCost)
    {
        var distribution = GetDistributionFor(ranges);
        
        // Use lower 30% of stat ranges for budget parts
        float spinMin = ranges.spinRange.x;
        float spinMax = spinMin + (ranges.spinRange.y - spinMin) * 0.3f;
        Vector2 budgetSpinRange = new Vector2(spinMin, spinMax);
        
        float resistMin = ranges.resistRange.x;
        float resistMax = resistMin + (ranges.resistRange.y - resistMin) * 0.3f;
        Vector2 budgetResistRange = new Vector2(resistMin, resistMax);
        
        // Generate stats
        int baseSpin = SampleFromRange(budgetSpinRange, distribution);
        int baseResist = SampleFromRangeExcluding(budgetResistRange, distribution, baseSpin, minStatDifference);
        
        int finalSpin = Mathf.Clamp(ApplyNoise(baseSpin), 2, (int)maxStatValue);
        int finalResist = Mathf.Clamp(ApplyNoise(baseResist), 2, (int)maxStatValue);
        
        // Apply material
        MaterialData materialData = GetRandomMaterial();
        ApplyMaterialToPart(part, materialData);
        
        // Determine rarity (will likely be Common/Uncommon due to low stats)
        Rarity partRarity = DetermineRarityFromStats(finalSpin, finalResist, false, materialData);
        
        // Assign to part
        part.spin = finalSpin;
        part.resistance = finalResist;
        part.rarity = partRarity;
        part.SetIsLucky(false);
        part.SetLuckBonus(1f);
        
        // Calculate cost using MaterialData
        part.SetCost(CalculateCost(finalSpin, finalResist, baseCost, materialData));
    }

    #endregion

    #region Lifecycle

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        if (randomSeed != 0)
            Random.InitState(randomSeed);
    }

    #endregion

    #region Utility Methods

    private static int PickByChance(ChanceOption[] options)
    {
        if (options == null || options.Length == 0) return 0;

        float r = Random.value * 100f;
        float cumulative = 0f;

        for (int i = 0; i < options.Length; i++)
        {
            cumulative += Mathf.Max(0f, options[i].chance);
            if (r <= cumulative) return i;
        }

        return options.Length - 1;
    }

    private T[] GetRandomParts<T>(GameObject[] prefabs, List<T> collection, int howMany, System.Action<T> assignAttributes) where T : Part
    {
        if (prefabs == null || prefabs.Length == 0 || howMany <= 0)
            return new T[0];

        howMany = Mathf.Clamp(howMany, 0, prefabs.Length);

        int[] availableIndices = new int[prefabs.Length];
        for (int i = 0; i < prefabs.Length; i++)
            availableIndices[i] = i;

        T[] result = new T[howMany];
        
        for (int i = 0; i < howMany; i++)
        {
            int randomSlot = Random.Range(i, prefabs.Length);
            int selectedIdx = availableIndices[randomSlot];
            availableIndices[randomSlot] = availableIndices[i];
            
            var prefab = prefabs[selectedIdx];
            var instance = Instantiate(prefab);
            var comp = instance.AddComponent<T>();
            assignAttributes(comp);
            result[i] = comp;
        }

        collection ??= new List<T>();
        collection.AddRange(result);
        
        // Ensure there's always a budget option (lowest cost with workable stats)
        EnsureBudgetOption(result, prefabs);
        
        return result;
    }

    /// <summary>
    /// Ensures there's always a budget part option with low but workable stats.
    /// If no part exists that is significantly cheaper, replaces the last part with a budget version.
    /// </summary>
    private void EnsureBudgetOption<T>(T[] parts, GameObject[] prefabs) where T : Part
    {
        if (parts == null || parts.Length < 2 || prefabs == null || prefabs.Length == 0)
            return;

        // Find the minimum cost among generated parts
        int minCost = int.MaxValue;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] != null)
            {
                minCost = Mathf.Min(minCost, parts[i].GetCost());
            }
        }

        // Check if there's already a part that is 30+ below the maximum cost
        int maxCost = int.MinValue;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] != null)
            {
                maxCost = Mathf.Max(maxCost, parts[i].GetCost());
            }
        }

        bool hasBudgetOption = false;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] != null && parts[i].GetCost() <= maxCost - 30)
            {
                hasBudgetOption = true;
                break;
            }
        }

        // If no budget option exists, replace the last part with a budget version
        if (!hasBudgetOption && parts.Length > 0)
        {
            int lastIndex = parts.Length - 1;
            
            // Destroy old part
            if (parts[lastIndex] != null)
                Destroy(parts[lastIndex].gameObject);

            // Create budget part with low but workable stats
            int randomPrefabIdx = Random.Range(0, prefabs.Length);
            var budgetPrefab = prefabs[randomPrefabIdx];
            var budgetInstance = Instantiate(budgetPrefab);
            var budgetPart = budgetInstance.AddComponent<T>();
            
            // Assign budget stats based on part type
            if (budgetPart is Crown)
                AssignBudgetStats(budgetPart, crownStats, baseCrownCost);
            else if (budgetPart is Link)
                AssignBudgetStats(budgetPart, linkStats, baseLinkCost);
            else if (budgetPart is Driver)
                AssignBudgetStats(budgetPart, driverStats, baseDriverCost);
            
            parts[lastIndex] = budgetPart;
        }
    }

    #endregion

    #region Public API

    public Crown[] GetRandomCrownPossibleParts(int howMany)
    {
        return GetRandomParts(crownPrefabs, crowns, howMany, AssignAttributesTo);
    }

    public Link[] GetRandomLinkPossibleParts(int howMany)
    {
        return GetRandomParts(linkPrefabs, links, howMany, AssignAttributesTo);
    }

    public Driver[] GetRandomDriverPossibleParts(int howMany)
    {
        return GetRandomParts(driverPrefabs, drivers, howMany, AssignAttributesTo);
    }

    public Bling[] GetRandomBlingParts(int howMany)
    {
        if (howMany <= 0)
            return new Bling[0];

        var rarityOptions = new ChanceOption[]
        {
            new ChanceOption { chance = commonBlingRarity.chance },
            new ChanceOption { chance = epicBlingRarity.chance },
            new ChanceOption { chance = legendaryBlingRarity.chance }
        };

        BlingRarity[] rarities = { commonBlingRarity, epicBlingRarity, legendaryBlingRarity };
        GameObject[][] pools = { commonBling, epicBling, legendaryBling };

        Bling[] result = new Bling[howMany];

        for (int i = 0; i < howMany; i++)
        {
            int rarityIndex = PickByChance(rarityOptions);
            GameObject[] blingPool = pools[rarityIndex];
            BlingRarity rarity = rarities[rarityIndex];

            if (blingPool == null || blingPool.Length == 0) continue;

            int[] availableIndices = new int[blingPool.Length];
            for (int j = 0; j < blingPool.Length; j++)
                availableIndices[j] = j;

            int randomSlot = Random.Range(0, blingPool.Length);
            int selectedIdx = availableIndices[randomSlot];

            var prefab = blingPool[selectedIdx];
            var instance = Instantiate(prefab);
            var comp = instance.AddComponent<Bling>();

            AssignAttributesTo(comp, rarity);
            result[i] = comp;
        }

        if (blings == null) blings = new List<Bling>();
        blings.AddRange(result);
        
        // Ensure there's always a budget bling option
        EnsureBudgetBlingOption(result, commonBling);
        
        return result;
    }

    /// <summary>
    /// Ensures there's always a budget bling option with low but workable stats.
    /// If no bling exists that is significantly cheaper, replaces the last bling with a budget version.
    /// </summary>
    private void EnsureBudgetBlingOption(Bling[] blings, GameObject[] commonBlingPool)
    {
        if (blings == null || blings.Length < 2 || commonBlingPool == null || commonBlingPool.Length == 0)
            return;

        // Find min and max costs
        int minCost = int.MaxValue;
        int maxCost = int.MinValue;
        for (int i = 0; i < blings.Length; i++)
        {
            if (blings[i] != null)
            {
                int cost = blings[i].GetCost();
                minCost = Mathf.Min(minCost, cost);
                maxCost = Mathf.Max(maxCost, cost);
            }
        }

        // Check if there's already a bling that is 30+ below the maximum cost
        bool hasBudgetOption = false;
        for (int i = 0; i < blings.Length; i++)
        {
            if (blings[i] != null && blings[i].GetCost() <= maxCost - 30)
            {
                hasBudgetOption = true;
                break;
            }
        }

        // If no budget option exists, replace the last bling with a budget version
        if (!hasBudgetOption && blings.Length > 0)
        {
            int lastIndex = blings.Length - 1;
            
            // Destroy old bling
            if (blings[lastIndex] != null)
                Destroy(blings[lastIndex].gameObject);

            // Create budget bling using common rarity
            var budgetPrefab = commonBlingPool[Random.Range(0, commonBlingPool.Length)];
            var budgetInstance = Instantiate(budgetPrefab);
            var budgetBling = budgetInstance.AddComponent<Bling>();

            AssignBudgetBlingStats(budgetBling, commonBlingRarity);
            blings[lastIndex] = budgetBling;
        }
    }

    /// <summary>
    /// Assigns low but workable stats to a bling (for budget options).
    /// </summary>
    private void AssignBudgetBlingStats(Bling bling, BlingRarity rarity)
    {
        var distribution = GetDistributionFor(blingStats);
        
        // Use lower 30% of stat ranges for budget blings
        float spinMin = blingStats.spinRange.x;
        float spinMax = spinMin + (blingStats.spinRange.y - spinMin) * 0.3f;
        Vector2 budgetSpinRange = new Vector2(spinMin, spinMax);
        
        float resistMin = blingStats.resistRange.x;
        float resistMax = resistMin + (blingStats.resistRange.y - resistMin) * 0.3f;
        Vector2 budgetResistRange = new Vector2(resistMin, resistMax);
        
        // Generate stats
        int baseSpin = SampleFromRange(budgetSpinRange, distribution);
        int baseResist = SampleFromRangeExcluding(budgetResistRange, distribution, baseSpin, minStatDifference);
        
        int finalSpin = Mathf.Clamp(ApplyNoise(baseSpin), 1, (int)maxStatValue);
        int finalResist = Mathf.Clamp(ApplyNoise(baseResist), 1, (int)maxStatValue);
        
        // Apply material
        MaterialData materialData = GetRandomMaterial();
        ApplyMaterialToPart(bling, materialData);
        
        // Determine rarity
        Rarity blingRarity = DetermineRarityFromStats(finalSpin, finalResist, false, materialData);
        
        bling.spin = finalSpin;
        bling.resistance = finalResist;
        bling.SetIsLucky(false);
        bling.SetLuckBonus(1f);
        bling.rarity = blingRarity;
        
        // Set cost using common rarity multiplier
        bling.SetCost(Mathf.FloorToInt(baseBlingCost * rarity.costMultiplier));
    }

    /// <summary>
    /// Preview stat distribution without creating parts (for editor testing)
    /// </summary>
    public (int spin, int resistance,  bool isLucky) PreviewStatGeneration(PartStatRanges ranges)
    {
        var distribution = GetDistributionFor(ranges);
        bool isLucky = IsLuckyRoll();
        
        int baseSpin = SampleFromRange(ranges.spinRange, distribution);
        int baseResist = SampleFromRangeExcluding(ranges.resistRange, distribution, baseSpin, minStatDifference);
        
        
        int finalSpin = RoundToIncrement(baseSpin);
        int finalResist = RoundToIncrement(baseResist);
        
        if (isLucky)
        {
            finalSpin = RoundToIncrement(finalSpin * luckyRollBonus);
            finalResist = RoundToIncrement(finalResist * luckyRollBonus);
        }
        
        return (
            Mathf.Clamp(ApplyNoise(finalSpin), 1, (int)maxStatValue),
            Mathf.Clamp(ApplyNoise(finalResist), 1, (int)maxStatValue),
            isLucky
        );
    }

    /// <summary>
    /// Get current stat ranges for editor display
    /// </summary>
    public PartStatRanges GetCrownStats() => crownStats;
    public PartStatRanges GetLinkStats() => linkStats;
    public PartStatRanges GetDriverStats() => driverStats;
    public PartStatRanges GetBlingStats() => blingStats;

    #endregion

    #region Material Public API

    /// <summary>
    /// Get a random material from the database.
    /// </summary>
    public MaterialData GetRandomMaterialData()
    {
        return GetRandomMaterial();
    }

    /// <summary>
    /// Get a specific material by ID.
    /// </summary>
    public MaterialData GetMaterialById(string materialId)
    {
        var db = GetMaterialDatabase();
        return db?.GetMaterial(materialId);
    }

    /// <summary>
    /// Get all available materials.
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<MaterialData> GetAllMaterials()
    {
        var db = GetMaterialDatabase();
        return db?.AllMaterials;
    }

    /// <summary>
    /// Apply a specific material to a part.
    /// </summary>
    public void SetPartMaterial(Part part, MaterialData material)
    {
        if (part == null || material == null) return;
        ApplyMaterialToPart(part, material);
    }

    /// <summary>
    /// Apply a specific material by ID to a part.
    /// </summary>
    public void SetPartMaterialById(Part part, string materialId)
    {
        var material = GetMaterialById(materialId);
        if (material != null)
            SetPartMaterial(part, material);
    }

    #endregion
}
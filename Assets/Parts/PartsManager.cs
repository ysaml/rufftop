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
public class ArchetypeConfig
{
    [Tooltip("Name for identification")]
    public string name = "Balanced";
    
    [Tooltip("Chance weight for this archetype")]
    [Range(0f, 100f)] public float weight = 25f;
    
    [Tooltip("Multiplier applied to primary stat")]
    [Range(0.5f, 5f)] public float primaryMultiplier = 1.2f;
    
    [Tooltip("Multiplier applied to secondary stat")]
    [Range(0.5f, 5f)] public float secondaryMultiplier = 1.2f;
    
    [Tooltip("Which stat is primary for this archetype")]
    public bool spinIsPrimary = true;
    
    [Tooltip("Random variance applied to multipliers (±%)")]
    [Range(0f, 50f)] public float multiplierVariance = 10f;

    public float GetPrimaryMultiplier()
    {
        float variance = Random.Range(-multiplierVariance, multiplierVariance) / 100f;
        return primaryMultiplier * (1f + variance);
    }

    public float GetSecondaryMultiplier()
    {
        float variance = Random.Range(-multiplierVariance, multiplierVariance) / 100f;
        return secondaryMultiplier * (1f + variance);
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
    [SerializeField] private List<MaterialProperties> materialProperties;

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

    [Header("=== ARCHETYPE SYSTEM ===")]
    [Tooltip("Define custom archetypes with weighted chances")]
    [SerializeField] private List<ArchetypeConfig> archetypes = new List<ArchetypeConfig>
    {
        new ArchetypeConfig { name = "Balanced", weight = 25f, primaryMultiplier = 1.2f, secondaryMultiplier = 1.2f, spinIsPrimary = true },
        new ArchetypeConfig { name = "Spin Master", weight = 25f, primaryMultiplier = 2f, secondaryMultiplier = 1f, spinIsPrimary = true },
        new ArchetypeConfig { name = "Tank", weight = 25f, primaryMultiplier = 1f, secondaryMultiplier = 2f, spinIsPrimary = false },
        new ArchetypeConfig { name = "Glass Cannon", weight = 15f, primaryMultiplier = 2.5f, secondaryMultiplier = 0.7f, spinIsPrimary = true },
        new ArchetypeConfig { name = "Juggernaut", weight = 10f, primaryMultiplier = 0.8f, secondaryMultiplier = 2.5f, spinIsPrimary = false }
    };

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
    [SerializeField, Range(0.01f, 0.2f)] private float costPerStatPoint = 0.05f;
    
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
    private float[] cachedArchetypeWeights;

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

    private Rarity DetermineRarityFromStats(int spin, int resistance, bool isLucky)
    {
        int statTotal = spin + resistance;
        
        // Determine base rarity from stat total
        Rarity baseRarity = statTotal >= legendaryThreshold ? Rarity.Legendary :
                           statTotal >= epicThreshold ? Rarity.Epic :
                           statTotal >= rareThreshold ? Rarity.Rare :
                           statTotal >= uncommonThreshold ? Rarity.Uncommon :
                           Rarity.Common;
        
        // Apply lucky bonus if applicable
        if (isLucky && luckyRarityBoost > 0)
        {
            int rarityValue = (int)baseRarity + luckyRarityBoost;
            baseRarity = (Rarity)Mathf.Clamp(rarityValue, 0, 4); // Clamp to valid rarity range
        }
        
        return baseRarity;
    }

    #endregion

    #region Archetype System

    private void CacheArchetypeWeights()
    {
        if (archetypes == null || archetypes.Count == 0) return;
        
        cachedArchetypeWeights = new float[archetypes.Count];
        for (int i = 0; i < archetypes.Count; i++)
            cachedArchetypeWeights[i] = archetypes[i].weight;
    }

    private ArchetypeConfig GetRandomArchetype()
    {
        if (archetypes == null || archetypes.Count == 0)
            return new ArchetypeConfig();
        
        if (cachedArchetypeWeights == null || cachedArchetypeWeights.Length != archetypes.Count)
            CacheArchetypeWeights();
        
        float total = 0f;
        foreach (var w in cachedArchetypeWeights) total += w;
        
        float r = Random.value * total;
        float cumulative = 0f;
        
        for (int i = 0; i < archetypes.Count; i++)
        {
            cumulative += cachedArchetypeWeights[i];
            if (r <= cumulative) return archetypes[i];
        }
        
        return archetypes[archetypes.Count - 1];
    }

    #endregion

    #region Cost Calculation

    private int CalculateCost(int spin, int resistance, float baseCost, MaterialProperties material)
    {
        float statTotal = spin + resistance;
        float statMultiplier = 1f + (statTotal * costPerStatPoint);
        
        float baseFinalCost = (baseCost * statMultiplier) + material.additionalCost;
        
        // Apply variance
        if (costVariance > 0)
        {
            baseFinalCost *= 1f + Random.Range(-costVariance, costVariance) / 100f;
        }
        
        return Mathf.Max(1, Mathf.FloorToInt(baseFinalCost));
    }

    #endregion

    #region Material System

    private MaterialProperties GetRandomMaterial()
    {
        if (materialProperties == null || materialProperties.Count == 0)
            return new MaterialProperties { materialType = MaterialType.none, chance = new ChanceOption() };

        if (cachedMaterialChances == null || cachedMaterialChances.Length != materialProperties.Count)
        {
            cachedMaterialChances = new ChanceOption[materialProperties.Count];
            for (int i = 0; i < materialProperties.Count; i++)
                cachedMaterialChances[i] = materialProperties[i].chance;
        }

        int index = PickByChance(cachedMaterialChances);
        return materialProperties[index];
    }

    private void ApplyMaterialToRenderers(Transform root, Material material)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(includeInactive: false);
        
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sharedMaterial = material;
            renderers[i].gameObject.layer = beyLayerMask;
        }
    }

    #endregion

    #region Attribute Assignment

    private void AssignStats(Part part, PartStatRanges ranges, float baseCost)
    {
        var distribution = GetDistributionFor(ranges);
        var archetype = GetRandomArchetype();
        bool isLucky = IsLuckyRoll();
        
        // Generate base stats
        int baseSpin = SampleFromRange(ranges.spinRange, distribution);
        int baseResist = SampleFromRangeExcluding(ranges.resistRange, distribution, baseSpin, minStatDifference);
        
        // Apply archetype multipliers
        float spinMult = archetype.spinIsPrimary ? archetype.GetPrimaryMultiplier() : archetype.GetSecondaryMultiplier();
        float resistMult = archetype.spinIsPrimary ? archetype.GetSecondaryMultiplier() : archetype.GetPrimaryMultiplier();
        
        int finalSpin = RoundToIncrement(baseSpin * spinMult);
        int finalResist = RoundToIncrement(baseResist * resistMult);
        
        // Apply lucky bonus
        if (isLucky)
        {
            finalSpin = RoundToIncrement(finalSpin * luckyRollBonus);
            finalResist = RoundToIncrement(finalResist * luckyRollBonus);
        }
        
        // Apply noise and clamp (minimum value of 1)
        finalSpin = Mathf.Clamp(ApplyNoise(finalSpin), 5, (int)maxStatValue);
        finalResist = Mathf.Clamp(ApplyNoise(finalResist), 5, (int)maxStatValue);
        
        // Determine rarity based on stats
        Rarity partRarity = DetermineRarityFromStats(finalSpin, finalResist, isLucky);
        
        // Assign to part
        part.spin = finalSpin;
        part.resistance = finalResist;
        part.rarity = partRarity;
        part.SetIsLucky(isLucky);
        part.SetLuckBonus(isLucky ? finalSpin + finalResist : 1f);
        part.materialProperties = GetRandomMaterial();
        
        if (part.materialProperties.material != null)
            ApplyMaterialToRenderers(part.transform, part.materialProperties.material);
        
        part.SetCost(CalculateCost(finalSpin, finalResist, baseCost, part.materialProperties));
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
        var archetype = GetRandomArchetype();
        bool isLucky = IsLuckyRoll();
        
        int baseSpin = SampleFromRange(blingStats.spinRange, distribution);
        int baseResist = SampleFromRangeExcluding(blingStats.resistRange, distribution, baseSpin, minStatDifference);
        
        float spinMult = archetype.spinIsPrimary ? archetype.GetPrimaryMultiplier() : archetype.GetSecondaryMultiplier();
        float resistMult = archetype.spinIsPrimary ? archetype.GetSecondaryMultiplier() : archetype.GetPrimaryMultiplier();
        
        // Apply rarity bonus
        spinMult *= rarity.statBonus;
        resistMult *= rarity.statBonus;
        
        int finalSpin = RoundToIncrement(baseSpin * spinMult);
        int finalResist = RoundToIncrement(baseResist * resistMult);
        
        if (isLucky)
        {
            finalSpin = RoundToIncrement(finalSpin * luckyRollBonus);
            finalResist = RoundToIncrement(finalResist * luckyRollBonus);
        }
        
        finalSpin = Mathf.Clamp(ApplyNoise(finalSpin), 1, (int)maxStatValue);
        finalResist = Mathf.Clamp(ApplyNoise(finalResist), 1, (int)maxStatValue);
        
        // Determine rarity based on stats
        Rarity partRarity = DetermineRarityFromStats(finalSpin, finalResist, isLucky);
        
        comp.spin = finalSpin;
        comp.resistance = finalResist;
        comp.SetIsLucky(isLucky);
        comp.SetLuckBonus(isLucky ? finalSpin + finalResist : 1f);   
        comp.rarity = partRarity; // Use inherited Rarity field
        comp.materialProperties = GetRandomMaterial();
        
        comp.SetCost(Mathf.FloorToInt(baseBlingCost * rarity.costMultiplier));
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

        if (collection == null)
            collection = new List<T>();
        collection.AddRange(result);
        
        return result;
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
        return result;
    }

    /// <summary>
    /// Preview stat distribution without creating parts (for editor testing)
    /// </summary>
    public (int spin, int resistance, string archetype, bool isLucky) PreviewStatGeneration(PartStatRanges ranges)
    {
        var distribution = GetDistributionFor(ranges);
        var archetype = GetRandomArchetype();
        bool isLucky = IsLuckyRoll();
        
        int baseSpin = SampleFromRange(ranges.spinRange, distribution);
        int baseResist = SampleFromRangeExcluding(ranges.resistRange, distribution, baseSpin, minStatDifference);
        
        float spinMult = archetype.spinIsPrimary ? archetype.GetPrimaryMultiplier() : archetype.GetSecondaryMultiplier();
        float resistMult = archetype.spinIsPrimary ? archetype.GetSecondaryMultiplier() : archetype.GetPrimaryMultiplier();
        
        int finalSpin = RoundToIncrement(baseSpin * spinMult);
        int finalResist = RoundToIncrement(baseResist * resistMult);
        
        if (isLucky)
        {
            finalSpin = RoundToIncrement(finalSpin * luckyRollBonus);
            finalResist = RoundToIncrement(finalResist * luckyRollBonus);
        }
        
        return (
            Mathf.Clamp(ApplyNoise(finalSpin), 1, (int)maxStatValue),
            Mathf.Clamp(ApplyNoise(finalResist), 1, (int)maxStatValue),
            archetype.name,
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
}
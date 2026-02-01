using UnityEngine;
using System.Collections.Generic;
using TMPro;


[System.Serializable]
public struct ChanceOption
{
    [Range(0f, 100f)] public float chance;
}

public class PartsManager : MonoBehaviour
{
    public static PartsManager Instance { get; private set; }
    
    [Header("Materials")]
    [SerializeField] private List<MaterialProperties> materialProperties;

    public GameObject[] crownPrefabs;
    public GameObject[] linkPrefabs;
    public GameObject[] driverPrefabs;
    public GameObject[] commonBling;
    public GameObject[] epicBling;
    public GameObject[] legendaryBling;
    public List<Crown> crowns;
    public List<Link> links;
    public List<Driver> drivers;
    public List<Bling> blings;
    [SerializeField] private int beyLayerMask;

    [SerializeField, Range(1f, 10f)] private float rarityBias = 3f;

    [Header("Archetype Multipliers")]
    [SerializeField] private float balancedMultiplier = 1.2f;
    [SerializeField] private float spinMultiplier = 2f;
    [SerializeField] private float resistanceMultiplier = 2f;

    [SerializeField] private Vector2 crownSpinRange;
    [SerializeField] private Vector2 crownResistRange;

    [SerializeField] private Vector2 linkSpinRange;
    [SerializeField] private Vector2 linkResistRange;

    [SerializeField] private Vector2 driverSpinRange;
    [SerializeField] private Vector2 driverResistRange;

    [SerializeField] private int statIncrement = 5;
    [SerializeField] private float maxStatValue = 50;

    [System.Serializable]
    public struct BlingRarity
    {
        public float costMultiplier;
        [Range(0f, 100f)] public float chance;
    }

    [SerializeField] private BlingRarity commonBlingRarity = new BlingRarity { costMultiplier = 1f, chance = 60f };
    [SerializeField] private BlingRarity epicBlingRarity = new BlingRarity { costMultiplier = 2.5f, chance = 30f };
    [SerializeField] private BlingRarity legendaryBlingRarity = new BlingRarity { costMultiplier = 5f, chance = 10f };
    [Header("Part Costs")]
    [SerializeField] private float baseBlingCost = 100f;
    [SerializeField] private float baseCrownCost = 300f;
    [SerializeField] private float baseLinkCost = 250f;
    [SerializeField] private float baseDriverCost = 200f;

    // Cache for material chances
    private ChanceOption[] cachedMaterialChances;

    private int SampleBiasedRange(Vector2 range)
    {
        int minVal = Mathf.FloorToInt(Mathf.Min(range.x, range.y));
        int maxVal = Mathf.FloorToInt(Mathf.Max(range.x, range.y));
        
        // Convert to increment steps
        int minSteps = Mathf.FloorToInt(minVal / statIncrement);
        int maxSteps = Mathf.FloorToInt(maxVal / statIncrement);
        
        // Pick random step with bias
        int randomStep = Mathf.FloorToInt(Mathf.Lerp(minSteps, maxSteps, Mathf.Pow(Random.value, rarityBias)));
        
        // Convert back to actual value
        return randomStep * statIncrement;
    }

    private int RoundToIncrement(float value)
    {
        return Mathf.RoundToInt(value / statIncrement) * statIncrement;
    }

    private float ClampToMax(float value)
    {
        return Mathf.Min(value, maxStatValue);
    }

    private int CalculateCostFromStats(int spin, int resistance, float baseCost, MaterialProperties material)
    {
        // Cost scales with combined stats
        float statTotal = spin + resistance + material.weight;
        float costMultiplier = 1f + (statTotal / 2f); // Every 100 stats adds 1x multiplier
        return Mathf.FloorToInt((baseCost * costMultiplier) + material.additionalCost);
    }

    private enum ArchetypeType { Balanced, Spin, Resistance }

    private ArchetypeType GetRandomArchetype()
    {
        int rand = Random.Range(0, 4);
        return (ArchetypeType)rand;
    }

    // Get a random material based on chance probabilities
    private MaterialProperties GetRandomMaterial()
    {
        if (materialProperties == null || materialProperties.Count == 0)
            return new MaterialProperties { materialType = MaterialType.none, chance = new ChanceOption() };

        // Use cached chances if available
        if (cachedMaterialChances == null || cachedMaterialChances.Length != materialProperties.Count)
        {
            cachedMaterialChances = new ChanceOption[materialProperties.Count];
            for (int i = 0; i < materialProperties.Count; i++)
            {
                cachedMaterialChances[i] = materialProperties[i].chance ;
            }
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

    private void AssignAttributesTo(Crown comp)
    {
        ArchetypeType archetype = GetRandomArchetype();
        
        comp.spin = SampleBiasedRange(crownSpinRange);
        comp.resistance = SampleBiasedRange(crownResistRange);

        comp.materialProperties = GetRandomMaterial();
        ApplyMaterialToRenderers(comp.transform, comp.materialProperties.material);

        switch (archetype)
        {
            case ArchetypeType.Balanced:
                comp.spin = ClampToMax(RoundToIncrement(comp.spin * balancedMultiplier));
                comp.resistance = ClampToMax(RoundToIncrement(comp.resistance * balancedMultiplier));
                break;
            case ArchetypeType.Spin:
                comp.spin = ClampToMax(RoundToIncrement(comp.spin * spinMultiplier));
                comp.resistance = ClampToMax(comp.resistance);
                break;
            case ArchetypeType.Resistance:
                comp.spin = ClampToMax(comp.spin);
                comp.resistance = ClampToMax(RoundToIncrement(comp.resistance * resistanceMultiplier));
                break;
        }

        comp.SetCost(CalculateCostFromStats((int)comp.spin, (int)comp.resistance, baseCrownCost, comp.materialProperties));
    }

    private void AssignAttributesTo(Link comp)
    {
        ArchetypeType archetype = GetRandomArchetype();
        
        comp.spin = SampleBiasedRange(linkSpinRange);
        comp.resistance = SampleBiasedRange(linkResistRange);

        comp.materialProperties = GetRandomMaterial();
        ApplyMaterialToRenderers(comp.transform, comp.materialProperties.material);

        switch (archetype)
        {
            case ArchetypeType.Balanced:
                comp.spin = ClampToMax(RoundToIncrement(comp.spin * balancedMultiplier));
                comp.resistance = ClampToMax(RoundToIncrement(comp.resistance * balancedMultiplier));
                break;
            case ArchetypeType.Spin:
                comp.spin = ClampToMax(RoundToIncrement(comp.spin * spinMultiplier));
                comp.resistance = ClampToMax(comp.resistance);
                break;
            case ArchetypeType.Resistance:
                comp.spin = ClampToMax(comp.spin);
                comp.resistance = ClampToMax(RoundToIncrement(comp.resistance * resistanceMultiplier));
                break;
        }

        comp.SetCost(CalculateCostFromStats((int)comp.spin, (int)comp.resistance, baseLinkCost, comp.materialProperties));
    }

    private void AssignAttributesTo(Driver comp)
    {
        ArchetypeType archetype = GetRandomArchetype();
        
        comp.spin = SampleBiasedRange(driverSpinRange);
        comp.resistance = SampleBiasedRange(driverResistRange);

        comp.materialProperties = GetRandomMaterial();
        ApplyMaterialToRenderers(comp.transform, comp.materialProperties.material);

        switch (archetype)
        {
            case ArchetypeType.Balanced:
                comp.spin = ClampToMax(RoundToIncrement(comp.spin * balancedMultiplier));
                comp.resistance = ClampToMax(RoundToIncrement(comp.resistance * balancedMultiplier));
                break;
            case ArchetypeType.Spin:
                comp.spin = ClampToMax(RoundToIncrement(comp.spin * spinMultiplier));
                comp.resistance = ClampToMax(comp.resistance);
                break;
            case ArchetypeType.Resistance:
                comp.spin = ClampToMax(comp.spin);
                comp.resistance = ClampToMax(RoundToIncrement(comp.resistance * resistanceMultiplier));
                break;
        }

        comp.SetCost(CalculateCostFromStats((int)comp.spin, (int)comp.resistance, baseDriverCost, comp.materialProperties));
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // picks index based on the chance field of ChanceOption array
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

    public Crown[] GetRandomCrownPossibleParts(int howMany)
    {
        if (crownPrefabs == null || crownPrefabs.Length == 0 || howMany <= 0)
            return new Crown[0];

        howMany = Mathf.Clamp(howMany, 0, crownPrefabs.Length);

        // Reuse array indices instead of creating new list each time
        int[] availableIndices = new int[crownPrefabs.Length];
        for (int i = 0; i < crownPrefabs.Length; i++)
            availableIndices[i] = i;

        Crown[] result = new Crown[howMany];
        
        for (int i = 0; i < howMany; i++)
        {
            // Pick random index from available
            int randomSlot = Random.Range(i, crownPrefabs.Length);
            int selectedIdx = availableIndices[randomSlot];
            availableIndices[randomSlot] = availableIndices[i];
            
            var prefab = crownPrefabs[selectedIdx];
            var instance = Instantiate(prefab);
            var comp = instance.AddComponent<Crown>();
            AssignAttributesTo(comp);
            result[i] = comp;
        }

        if (crowns == null) crowns = new List<Crown>();
        crowns.AddRange(result);
        return result;
    }

    public Link[] GetRandomLinkPossibleParts(int howMany)
    {
        if (linkPrefabs == null || linkPrefabs.Length == 0 || howMany <= 0)
            return new Link[0];

        howMany = Mathf.Clamp(howMany, 0, linkPrefabs.Length);

        int[] availableIndices = new int[linkPrefabs.Length];
        for (int i = 0; i < linkPrefabs.Length; i++)
            availableIndices[i] = i;

        Link[] result = new Link[howMany];

        for (int i = 0; i < howMany; i++)
        {
            int randomSlot = Random.Range(i, linkPrefabs.Length);
            int selectedIdx = availableIndices[randomSlot];
            availableIndices[randomSlot] = availableIndices[i];

            var prefab = linkPrefabs[selectedIdx];
            var instance = Instantiate(prefab);
            var comp = instance.AddComponent<Link>();
            AssignAttributesTo(comp);
            result[i] = comp;
        }
        if (links == null) links = new List<Link>();
        links.AddRange(result);
        return result;
    }

    public Driver[] GetRandomDriverPossibleParts(int howMany)
    {
        if (driverPrefabs == null || driverPrefabs.Length == 0 || howMany <= 0)
            return new Driver[0];

        howMany = Mathf.Clamp(howMany, 0, driverPrefabs.Length);

        int[] availableIndices = new int[driverPrefabs.Length];
        for (int i = 0; i < driverPrefabs.Length; i++)
            availableIndices[i] = i;

        Driver[] result = new Driver[howMany];

        for (int i = 0; i < howMany; i++)
        {
            int randomSlot = Random.Range(i, driverPrefabs.Length);
            int selectedIdx = availableIndices[randomSlot];
            availableIndices[randomSlot] = availableIndices[i];

            var prefab = driverPrefabs[selectedIdx];
            var instance = Instantiate(prefab);
            var comp = instance.AddComponent<Driver>();
            AssignAttributesTo(comp);
            result[i] = comp;
        }
        if (drivers == null) drivers = new List<Driver>();
        drivers.AddRange(result);
        return result;
    }   

    public Bling[] GetRandomBlingParts(int howMany)
    {
        if (howMany <= 0)
            return new Bling[0];

        var result = new Bling[howMany];
        var rarityOptions = new ChanceOption[]
        {
            new ChanceOption { chance = commonBlingRarity.chance },
            new ChanceOption { chance = epicBlingRarity.chance },
            new ChanceOption { chance = legendaryBlingRarity.chance }
        };

        for (int i = 0; i < howMany; i++)
        {
            int rarityIndex = PickByChance(rarityOptions);
            GameObject[] blingPool = rarityIndex switch
            {
                1 => epicBling,
                2 => legendaryBling,
                _ => commonBling
            };

            if (blingPool == null || blingPool.Length == 0) continue;

            int idx = Random.Range(0, blingPool.Length);
            var prefab = blingPool[idx];
            var instance = Instantiate(prefab);
            var comp = instance.AddComponent<Bling>();

            float costMultiplier = rarityIndex switch
            {
                1 => epicBlingRarity.costMultiplier,
                2 => legendaryBlingRarity.costMultiplier,
                _ => commonBlingRarity.costMultiplier
            };
            comp.SetCost(Mathf.FloorToInt(baseBlingCost * costMultiplier));
            comp.rarity = rarityIndex switch
            {
                1 => "epic",
                2 => "legendary",
                _ => "common"
            };

            comp.materialProperties = GetRandomMaterial();

            result[i] = comp;
        }

        if (blings == null) blings = new List<Bling>();
        blings.AddRange(result);
        return result;
    }
}
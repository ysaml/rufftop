using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// System for displaying visual chips/badges representing part properties.
/// Uses ScriptableObject-based MaterialData for flexible material display.
/// </summary>
public class ChipDisplaySystem : MonoBehaviour
{
    #region Serialized Fields
    [System.Serializable]
    public class MaterialChipMapping
    {
        [Tooltip("The material this chip represents")]
        public MaterialData material;
        
        [Tooltip("Chip GameObject to toggle")]
        public GameObject chipObject;
    }
    
    [System.Serializable]
    public class StatChipMapping
    {
        public StatTier tier;
        public GameObject chipObject;
    }
    
    [System.Serializable]
    public class WeightChipMapping
    {
        public WeightTier tier;
        public GameObject chipObject;
    }
    
    [System.Serializable]
    public class RarityChipMapping
    {
        public Rarity rarity;
        public GameObject chipObject;
    }
    
    [System.Serializable]
    public class EffectChipMapping
    {
        public SpecialEffect effect;
        public GameObject chipObject;
    }
    
    [Header("Material Chips")]
    [Tooltip("Map MaterialData ScriptableObjects to chip GameObjects")]
    [SerializeField] private List<MaterialChipMapping> materialChips = new List<MaterialChipMapping>();
    
    [Header("Property Chips")]
    [SerializeField] private GameObject luckyChip;
    [SerializeField] private GameObject brokenChip;
    [SerializeField] private GameObject fragileChip;
    
    [Header("Resistance Chips")]
    [SerializeField] private List<StatChipMapping> resistanceChips = new List<StatChipMapping>();
    
    [Header("Spin Chips")]
    [SerializeField] private List<StatChipMapping> spinChips = new List<StatChipMapping>();
    
    [Header("Weight Chips")]
    [SerializeField] private List<WeightChipMapping> weightChips = new List<WeightChipMapping>();
    
    [Header("Rarity Chips")]
    [SerializeField] private List<RarityChipMapping> rarityChips = new List<RarityChipMapping>();
    
    [Header("Special Effect Chips")]
    [SerializeField] private List<EffectChipMapping> effectChips = new List<EffectChipMapping>();
    #endregion

    #region Private Fields
    private Dictionary<MaterialData, GameObject> materialLookup;
    private Dictionary<StatTier, GameObject> resistanceLookup;
    private Dictionary<StatTier, GameObject> spinLookup;
    private Dictionary<WeightTier, GameObject> weightLookup;
    private Dictionary<Rarity, GameObject> rarityLookup;
    private Dictionary<SpecialEffect, GameObject> effectLookup;
    
    private HashSet<GameObject> activeChips = new HashSet<GameObject>();
    private bool isInitialized;
    #endregion

    #region Initialization
    void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (isInitialized) return;
        
        BuildLookups();
        HideAllChips();
        isInitialized = true;
    }

    private void BuildLookups()
    {
        // Material lookup
        materialLookup = new Dictionary<MaterialData, GameObject>();
        foreach (var mapping in materialChips)
        {
            if (mapping.material != null && mapping.chipObject != null)
                materialLookup[mapping.material] = mapping.chipObject;
        }
        
        // Resistance lookup
        resistanceLookup = new Dictionary<StatTier, GameObject>();
        foreach (var mapping in resistanceChips)
        {
            if (mapping.chipObject != null)
                resistanceLookup[mapping.tier] = mapping.chipObject;
        }
        
        // Spin lookup
        spinLookup = new Dictionary<StatTier, GameObject>();
        foreach (var mapping in spinChips)
        {
            if (mapping.chipObject != null)
                spinLookup[mapping.tier] = mapping.chipObject;
        }
        
        // Weight lookup
        weightLookup = new Dictionary<WeightTier, GameObject>();
        foreach (var mapping in weightChips)
        {
            if (mapping.chipObject != null)
                weightLookup[mapping.tier] = mapping.chipObject;
        }
        
        // Rarity lookup
        rarityLookup = new Dictionary<Rarity, GameObject>();
        foreach (var mapping in rarityChips)
        {
            if (mapping.chipObject != null)
                rarityLookup[mapping.rarity] = mapping.chipObject;
        }
        
        // Effect lookup
        effectLookup = new Dictionary<SpecialEffect, GameObject>();
        foreach (var mapping in effectChips)
        {
            if (mapping.chipObject != null)
                effectLookup[mapping.effect] = mapping.chipObject;
        }
    }
    #endregion

    #region Public API
    /// <summary>
    /// Display all relevant chips for a part based on its properties.
    /// </summary>
    public void DisplayChipsForPart(Part part)
    {
        if (!isInitialized) Initialize();
        
        if (part == null)
        {
            HideAllChips();
            return;
        }

        HideAllChips();

        // Material chip
        ShowMaterialChip(part.Material);
        
        // Property chips
        if (part.IsLucky)
            ShowChip(luckyChip);
        
        if (part.IsBroken)
            ShowChip(brokenChip);
        
        if (part.IsFragile())
            ShowChip(fragileChip);
        
        // Stat chips using new tier system
        ShowResistanceChip(part.GetResistanceTier());
        ShowSpinChip(part.GetSpinTier());
        ShowWeightChip(part.GetWeightTier());
        
        // Rarity chip
        ShowRarityChip(part.rarity);
        
        // Special effect chip
        ShowEffectChip(part.GetSpecialEffect());
    }

    /// <summary>
    /// Display chips for a specific MaterialData.
    /// </summary>
    public void DisplayChipsForMaterial(MaterialData material)
    {
        if (!isInitialized) Initialize();
        
        if (material == null)
        {
            HideAllChips();
            return;
        }

        HideAllChips();

        ShowMaterialChip(material);
        ShowResistanceChip(material.ResistanceTier);
        ShowSpinChip(material.SpinTier);
        ShowWeightChip(material.WeightTier);
        ShowEffectChip(material.SpecialEffect);
        
        if (material.IsFragile)
            ShowChip(fragileChip);
    }

    /// <summary>
    /// Show a specific chip GameObject.
    /// </summary>
    public void ShowChip(GameObject chip)
    {
        if (chip == null) return;
        
        chip.SetActive(true);
        activeChips.Add(chip);
    }

    /// <summary>
    /// Hide a specific chip GameObject.
    /// </summary>
    public void HideChip(GameObject chip)
    {
        if (chip == null) return;
        
        chip.SetActive(false);
        activeChips.Remove(chip);
    }

    /// <summary>
    /// Hide all chips.
    /// </summary>
    public void HideAllChips()
    {
        // Hide material chips
        foreach (var mapping in materialChips)
        {
            if (mapping.chipObject != null)
                mapping.chipObject.SetActive(false);
        }
        
        // Hide property chips
        if (luckyChip != null) luckyChip.SetActive(false);
        if (brokenChip != null) brokenChip.SetActive(false);
        if (fragileChip != null) fragileChip.SetActive(false);
        
        // Hide stat chips
        foreach (var mapping in resistanceChips)
        {
            if (mapping.chipObject != null)
                mapping.chipObject.SetActive(false);
        }
        
        foreach (var mapping in spinChips)
        {
            if (mapping.chipObject != null)
                mapping.chipObject.SetActive(false);
        }
        
        foreach (var mapping in weightChips)
        {
            if (mapping.chipObject != null)
                mapping.chipObject.SetActive(false);
        }
        
        // Hide rarity chips
        foreach (var mapping in rarityChips)
        {
            if (mapping.chipObject != null)
                mapping.chipObject.SetActive(false);
        }
        
        // Hide effect chips
        foreach (var mapping in effectChips)
        {
            if (mapping.chipObject != null)
                mapping.chipObject.SetActive(false);
        }
        
        activeChips.Clear();
    }

    /// <summary>
    /// Check if any chips are currently active.
    /// </summary>
    public bool HasActiveChips()
    {
        return activeChips.Count > 0;
    }

    /// <summary>
    /// Get count of active chips.
    /// </summary>
    public int GetActiveChipCount()
    {
        return activeChips.Count;
    }
    #endregion

    #region Chip Show Methods
    public void ShowMaterialChip(MaterialData material)
    {
        if (material == null) return;
        
        if (materialLookup.TryGetValue(material, out var chip))
            ShowChip(chip);
    }

    public void ShowResistanceChip(StatTier tier)
    {
        if (resistanceLookup.TryGetValue(tier, out var chip))
            ShowChip(chip);
    }

    public void ShowSpinChip(StatTier tier)
    {
        if (spinLookup.TryGetValue(tier, out var chip))
            ShowChip(chip);
    }

    public void ShowWeightChip(WeightTier tier)
    {
        if (weightLookup.TryGetValue(tier, out var chip))
            ShowChip(chip);
    }

    public void ShowRarityChip(Rarity rarity)
    {
        if (rarityLookup.TryGetValue(rarity, out var chip))
            ShowChip(chip);
    }

    public void ShowEffectChip(SpecialEffect effect)
    {
        if (effect == SpecialEffect.None) return;
        
        if (effectLookup.TryGetValue(effect, out var chip))
            ShowChip(chip);
    }

    public void ShowLucky(bool show)
    {
        if (show)
            ShowChip(luckyChip);
        else
            HideChip(luckyChip);
    }

    public void ShowBroken(bool show)
    {
        if (show)
            ShowChip(brokenChip);
        else
            HideChip(brokenChip);
    }

    public void ShowFragile(bool show)
    {
        if (show)
            ShowChip(fragileChip);
        else
            HideChip(fragileChip);
    }
    #endregion

    #region Legacy Support
    /// <summary>
    /// Legacy method for backwards compatibility with MaterialType enum.
    /// Prefer using MaterialData directly.
    /// </summary>
    public void ShowMaterialChipLegacy(MaterialType materialType)
    {
        // Try to find matching MaterialData in database
        if (MaterialDatabase.Instance == null) return;
        
        string targetId = materialType.ToString().ToLower();
        var material = MaterialDatabase.Instance.GetMaterial(targetId);
        
        if (material != null)
            ShowMaterialChip(material);
    }
    #endregion

    #region Editor
    private void OnValidate()
    {
        isInitialized = false;
    }
    #endregion
}

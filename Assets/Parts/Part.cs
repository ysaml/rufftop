using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Base class for all Bey parts (Crown, Link, Driver, Bling).
/// Uses ScriptableObject-based MaterialData for flexible material system.
/// </summary>
public class Part : MonoBehaviour
{
    #region Serialized Fields
    [Header("Part Stats")]
    public Rarity rarity;
    
    [Tooltip("Base resistance value before material modifiers")]
    public float resistance;
    
    [Tooltip("Base spin value before material modifiers")]
    public float spin;
    
    [Header("Material")]
    [Tooltip("Material data for this part (ScriptableObject)")]
    [SerializeField] private MaterialData materialData;
    
    [Tooltip("Legacy material properties (for backwards compatibility)")]
    [SerializeField] private MaterialPropertiesLegacy legacyMaterialProperties;
    #endregion

    #region Private Fields
    private int cost;
    private bool isBought;
    private bool isBroken;
    private bool isLucky;
    private float luckBonus;
    
    [SerializeField] private List<MonoBehaviour> stickers = new List<MonoBehaviour>();
    private HashSet<MonoBehaviour> stickerSet = new HashSet<MonoBehaviour>();
    #endregion

    #region Public Properties
    public bool IsBroken => isBroken;
    public bool IsLucky => isLucky;
    public float LuckBonus => luckBonus;
    
    /// <summary>
    /// Get the material data for this part.
    /// Falls back to database default if not set.
    /// </summary>
    public MaterialData Material
    {
        get => (materialData != null && !IsBroken) ? materialData : MaterialDatabase.Instance.DefaultMaterial;
        set => materialData = value;
    }
    
    /// <summary>
    /// Legacy property for backwards compatibility.
    /// Maps to new MaterialData system.
    /// </summary>
    public MaterialProperties materialProperties
    {
        get => ConvertToLegacy(Material);
        set => ApplyFromLegacy(value);
    }
    #endregion

    #region State Methods
    public void Break() => isBroken = true;
    public void Repair() => isBroken = false;
    
    public void SetIsLucky(bool lucky) => isLucky = lucky;
    public void SetLuckBonus(float bonus) => luckBonus = bonus;
    
    public void SetBought(bool bought) => isBought = bought;
    #endregion

    #region Sticker Management
    public List<MonoBehaviour> GetStickers() => stickers;
    
    public void AddSticker(MonoBehaviour sticker)
    {
        if (sticker != null && stickerSet.Add(sticker))
        {
            stickers.Add(sticker);
        }
    }
    
    public void RemoveSticker(MonoBehaviour sticker)
    {
        if (stickerSet.Remove(sticker))
        {
            stickers.Remove(sticker);
        }
    }
    #endregion

    #region Cost Methods
    public int GetCost()
    {
        if (isBought) return 0;
        
        int materialCost = materialData != null ? materialData.AdditionalCost : 0;
        return cost + materialCost;
    }

    public int SetCost(int newCost)
    {
        cost = newCost;
        return cost;
    }
    
    public int GetBaseCost() => cost;
    #endregion

    #region Stat Methods
    /// <summary>
    /// Get weight including material contribution.
    /// </summary>
    public float GetWeight()
    {
        if (materialData != null)
            return materialData.BaseWeight;
        
        return legacyMaterialProperties.weight;
    }

    /// <summary>
    /// Get resistance with material multiplier applied.
    /// </summary>
    public float GetResistance()
    {
        if (materialData != null)
            return materialData.ApplyResistance(resistance);
        
        return resistance;
    }

    /// <summary>
    /// Get spin with material multiplier applied.
    /// </summary>
    public float GetSpin()
    {
        if (materialData != null)
            return materialData.ApplySpin(spin);
        
        return spin;
    }
    
    /// <summary>
    /// Get stat tier for resistance (for chip display).
    /// </summary>
    public StatTier GetResistanceTier()
    {
        if (materialData != null)
            return materialData.ResistanceTier;
        
        // Fallback calculation
        float mult = GetLegacyResistanceMultiplier();
        if (mult > 1.1f) return StatTier.High;
        if (mult < 0.9f) return StatTier.Low;
        return StatTier.Medium;
    }
    
    /// <summary>
    /// Get stat tier for spin (for chip display).
    /// </summary>
    public StatTier GetSpinTier()
    {
        if (materialData != null)
            return materialData.SpinTier;
        
        // Fallback calculation
        float mult = GetLegacySpinMultiplier();
        if (mult > 1.2f) return StatTier.High;
        if (mult < 0.9f) return StatTier.Low;
        return StatTier.Medium;
    }
    
    /// <summary>
    /// Get weight tier (for chip display).
    /// </summary>
    public WeightTier GetWeightTier()
    {
        if (materialData != null)
            return materialData.WeightTier;
        
        // Fallback calculation
        float weight = GetWeight();
        if (weight >= 15f) return WeightTier.Heavy;
        if (weight <= 8f) return WeightTier.Light;
        return WeightTier.Medium;
    }
    #endregion

    #region Material Description
    /// <summary>
    /// Get material summary string.
    /// </summary>
    public string GetMaterialDescription()
    {
        if (materialData != null)
            return materialData.GetSummary();
        
        return GetLegacyMaterialDescription();
    }

    /// <summary>
    /// Get formatted description with colored keywords.
    /// </summary>
    public string GetFormattedMaterialDescription()
    {
        if (materialData != null)
            return materialData.GetFormattedDescription();
        
        return GetLegacyMaterialDescription();
    }
    
    /// <summary>
    /// Get material display name.
    /// </summary>
    public string GetMaterialName()
    {
        if (materialData != null)
            return materialData.DisplayName;
        
        return legacyMaterialProperties.materialType.ToString();
    }
    
    /// <summary>
    /// Get material icon.
    /// </summary>
    public Sprite GetMaterialIcon()
    {
        return materialData?.Icon;
    }
    
    /// <summary>
    /// Get material primary color.
    /// </summary>
    public Color GetMaterialColor()
    {
        return materialData?.PrimaryColor ?? Color.white;
    }
    #endregion

    #region Special Effects
    /// <summary>
    /// Get special effect from material.
    /// </summary>
    public SpecialEffect GetSpecialEffect()
    {
        return materialData?.SpecialEffect ?? SpecialEffect.None;
    }
    
    /// <summary>
    /// Get critical hit chance from material.
    /// </summary>
    public float GetCriticalChance()
    {
        return materialData?.CriticalChance ?? 0f;
    }
    
    /// <summary>
    /// Check if material is fragile.
    /// </summary>
    public bool IsFragile()
    {
        return materialData?.IsFragile ?? false;
    }
    
    /// <summary>
    /// Get coin bonus from material.
    /// </summary>
    public int GetMaterialCoinBonus()
    {
        return materialData?.FlatCoinBonus ?? legacyMaterialProperties.flatCoinBonus;
    }
    #endregion

    #region Legacy Compatibility
    private float GetLegacyResistanceMultiplier()
    {
        return legacyMaterialProperties.materialType switch
        {
            MaterialType.steel => 1.3f,
            MaterialType.plastic => 0.6f,
            MaterialType.gold => 1.0f,
            MaterialType.holo => 0.95f,
            MaterialType.glass => 0.2f,
            _ => 1.0f
        };
    }

    private float GetLegacySpinMultiplier()
    {
        return legacyMaterialProperties.materialType switch
        {
            MaterialType.plastic => 1.2f,
            MaterialType.steel => 0.5f,
            MaterialType.gold => 1.0f,
            MaterialType.holo => 1.5f,
            MaterialType.glass => 1.5f,
            _ => 1.0f
        };
    }

    private string GetLegacyMaterialDescription()
    {
        float resistanceMult = GetLegacyResistanceMultiplier();
        float spinMult = GetLegacySpinMultiplier();
        
        string resistanceDesc = resistanceMult > 1.1f ? "High resistance" : 
                                resistanceMult > 0.9f ? "Balanced resistance" : "Low resistance";
        
        string spinDesc = spinMult > 1.2f ? "High spin" : 
                          spinMult > 0.9f ? "Balanced spin" : "Low spin";
        
        return legacyMaterialProperties.materialType == MaterialType.none 
            ? "No special properties." 
            : $"{resistanceDesc}, {spinDesc}";
    }

    private MaterialProperties ConvertToLegacy(MaterialData data)
    {
        if (data == null)
        {
            return new MaterialProperties
            {
                materialType = legacyMaterialProperties.materialType,
                material = legacyMaterialProperties.material,
                additionalCost = legacyMaterialProperties.additionalCost,
                flatCoinBonus = legacyMaterialProperties.flatCoinBonus,
                isLucky = legacyMaterialProperties.isLucky,
                weight = legacyMaterialProperties.weight,
                chance = legacyMaterialProperties.chance
            };
        }
        
        return new MaterialProperties
        {
            materialType = MaterialType.none,
            material = data.RenderMaterial,
            additionalCost = data.AdditionalCost,
            flatCoinBonus = data.FlatCoinBonus,
            isLucky = data.CanBeLucky,
            weight = data.BaseWeight,
            chance = new ChanceOption { chance = data.DropChance }
        };
    }

    private void ApplyFromLegacy(MaterialProperties props)
    {
        legacyMaterialProperties = new MaterialPropertiesLegacy
        {
            materialType = props.materialType,
            material = props.material,
            additionalCost = props.additionalCost,
            flatCoinBonus = props.flatCoinBonus,
            isLucky = props.isLucky,
            weight = props.weight,
            chance = props.chance
        };
    }
    #endregion
}

#region Part Subclasses
public class Crown : Part
{
    [Header("Crown Stats")]
    public float attack;
    public float stamina;
}

public class Link : Part
{
    [Header("Link Stats")]
    public float agility;
    public float strength;
}

public class Driver : Part
{
    [Header("Driver Stats")]
    public float speed;
    public float control;
}

public class Bling : Part
{
}
#endregion

#region Legacy Structs (Backwards Compatibility)
/// <summary>
/// Legacy material properties struct. Use MaterialData ScriptableObject instead.
/// Kept for backwards compatibility with existing prefabs.
/// </summary>
[System.Serializable]
public struct MaterialProperties
{
    public MaterialType materialType;
    public Material material;
    public int additionalCost;
    public int flatCoinBonus;
    public bool isLucky;
    public float weight;
    public ChanceOption chance;
}

[System.Serializable]
public struct MaterialPropertiesLegacy
{
    public MaterialType materialType;
    public Material material;
    public int additionalCost;
    public int flatCoinBonus;
    public bool isLucky;
    public float weight;
    public ChanceOption chance;
}

/// <summary>
/// Legacy material type enum. Use MaterialData ScriptableObject instead.
/// Kept for backwards compatibility.
/// </summary>
public enum MaterialType
{
    none,
    plastic,
    steel,
    gold,
    holo,
    glass
}

/// <summary>
/// Legacy keyword color struct. Use KeywordColorPair instead.
/// </summary>
[System.Serializable]
public struct KeywordColor
{
    public string keyword;
    public Color color;

    public KeywordColor(string keyword, Color color)
    {
        this.keyword = keyword;
        this.color = color;
    }
}

/// <summary>
/// Legacy material description data. Use MaterialData.GetFormattedDescription() instead.
/// </summary>
[System.Serializable]
public struct MaterialDescriptionData
{
    public string details;
    public KeywordColor[] keywords;

    public MaterialDescriptionData(string details, KeywordColor[] keywords)
    {
        this.details = details;
        this.keywords = keywords ?? new KeywordColor[0];
    }

    public string GetFormattedText()
    {
        string result = details;
        
        foreach (var kw in keywords)
        {
            if (string.IsNullOrEmpty(kw.keyword)) continue;
            
            string colorHex = ColorUtility.ToHtmlStringRGB(kw.color);
            string coloredKeyword = $"<color=#{colorHex}>{kw.keyword}</color>";
            result = result.Replace(kw.keyword, coloredKeyword);
        }
        
        return result;
    }

    public bool HasKeyword(string keyword)
    {
        foreach (var kw in keywords)
        {
            if (kw.keyword == keyword) return true;
        }
        return false;
    }

    public Color GetKeywordColor(string keyword)
    {
        foreach (var kw in keywords)
        {
            if (kw.keyword == keyword) return kw.color;
        }
        return Color.white;
    }
}
#endregion

using UnityEngine;

/// <summary>
/// ScriptableObject that defines a material type with all its properties.
/// Create instances via Assets > Create > Bey > Material Data
/// </summary>
[CreateAssetMenu(fileName = "New Material", menuName = "Bey/Material Data", order = 0)]
public class MaterialData : ScriptableObject
{
    #region Basic Info
    [Header("Basic Info")]
    [Tooltip("Unique identifier for this material")]
    [SerializeField] private string materialId;
    
    [Tooltip("Display name shown in UI")]
    [SerializeField] private string displayName;
    
    [Tooltip("Icon representing this material")]
    [SerializeField] private Sprite icon;
    
    [Tooltip("Primary color associated with this material")]
    [SerializeField] private Color primaryColor = Color.white;
    
    [Tooltip("Visual material for 3D rendering")]
    [SerializeField] private Material renderMaterial;
    #endregion

    #region Stats & Multipliers
    [Header("Stats & Multipliers")]
    [Tooltip("Base weight contribution of this material")]
    [SerializeField] private float baseWeight = 10f;
    
    [Tooltip("Resistance multiplier (1.0 = neutral)")]
    [Range(0.1f, 2f)]
    [SerializeField] private float resistanceMultiplier = 1f;
    
    [Tooltip("Spin multiplier (1.0 = neutral)")]
    [Range(0.1f, 2f)]
    [SerializeField] private float spinMultiplier = 1f;
    
    [Tooltip("Resistance tier for chip display")]
    [SerializeField] private StatTier resistanceTier = StatTier.Medium;
    
    [Tooltip("Spin tier for chip display")]
    [SerializeField] private StatTier spinTier = StatTier.Medium;
    
    [Tooltip("Weight tier for chip display")]
    [SerializeField] private WeightTier weightTier = WeightTier.Medium;
    #endregion

    #region Cost & Economy
    [Header("Cost & Economy")]
    [Tooltip("Additional cost when using this material")]
    [SerializeField] private int additionalCost = 0;
    
    [Tooltip("Flat coin bonus earned after battles")]
    [SerializeField] private int flatCoinBonus = 0;
    
    [Tooltip("Coin bonus multiplier (1.0 = no bonus)")]
    [Range(0.5f, 3f)]
    [SerializeField] private float coinBonusMultiplier = 1f;
    #endregion

    #region Special Properties
    [Header("Special Properties")]
    [Tooltip("Can this material have lucky bonus?")]
    [SerializeField] private bool canBeLucky = false;
    
    [Tooltip("Critical hit chance (0-1)")]
    [Range(0f, 1f)]
    [SerializeField] private float criticalChance = 0f;
    [Tooltip("Critical hit chance (0-1)")]
    [Range(0f, 1f)]
    [SerializeField] private float glanceChance = 0f;
    
    [Tooltip("Is this material fragile (breaks easier)?")]
    [SerializeField] private bool isFragile = false;
    
    [Tooltip("Special effect type this material has")]
    [SerializeField] private SpecialEffect specialEffect = SpecialEffect.None;
    #endregion

    #region Drop Rate
    [Header("Drop Rate")]
    [Tooltip("Chance to get this material when generating parts (0-100)")]
    [Range(0f, 100f)]
    [SerializeField] private float dropChance = 10f;
    #endregion

    #region Description & UI
    [Header("Description & UI")]
    [Tooltip("Short description for tooltips")]
    [TextArea(2, 3)]
    [SerializeField] private string shortDescription;
    
    [Tooltip("Detailed description for info panels")]
    [TextArea(3, 5)]
    [SerializeField] private string detailedDescription;
    
    [Tooltip("Keywords with colors for rich text display")]
    [SerializeField] private KeywordColorPair[] highlightKeywords;
    
    [Tooltip("Chip prefab or reference for chip display system")]
    [SerializeField] private GameObject chipPrefab;
    #endregion

    #region Public Properties
    public string MaterialId => string.IsNullOrEmpty(materialId) ? name : materialId;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public Sprite Icon => icon;
    public Color PrimaryColor => primaryColor;
    public Material RenderMaterial => renderMaterial;
    
    public float BaseWeight => baseWeight;
    public float ResistanceMultiplier => resistanceMultiplier;
    public float SpinMultiplier => spinMultiplier;
    public StatTier ResistanceTier => resistanceTier;
    public StatTier SpinTier => spinTier;
    public WeightTier WeightTier => weightTier;
    
    public int AdditionalCost => additionalCost;
    public int FlatCoinBonus => flatCoinBonus;
    public float CoinBonusMultiplier => coinBonusMultiplier;

    
    public bool CanBeLucky => canBeLucky;
    public float CriticalChance => criticalChance;
    public float GlanceChance => glanceChance;
    public bool IsFragile => isFragile;
    public SpecialEffect SpecialEffect => specialEffect;
    
    public float DropChance => dropChance;
    
    public string ShortDescription => shortDescription;
    public string DetailedDescription => detailedDescription;
    public KeywordColorPair[] HighlightKeywords => highlightKeywords;
    public GameObject ChipPrefab => chipPrefab;
    #endregion
    public void SetAdditionalCost(int cost) => additionalCost = cost;
    public void SetFlatCoinBonus(int bonus) => flatCoinBonus = bonus;
    public void SetSpinMultiplier(float multiplier) => spinMultiplier = multiplier;
    public void SetCoinBonusMultiplier(float multiplier) => coinBonusMultiplier = multiplier;
    public void SetResistanceMultiplier(float multiplier) => resistanceMultiplier = multiplier;
    public void SetCriticalChance(float chance) => criticalChance = chance;
    public void SetGlanceChance(float chance) => glanceChance = chance;
    public void SetCanBeLucky(bool value) => canBeLucky = value;
    public void SetIsFragile(bool value) => isFragile = value;
    public void SetSpecialEffect(SpecialEffect effect) => specialEffect = effect;

    #region Public Methods
    /// <summary>
    /// Get formatted description with colored keywords.
    /// </summary>
    public string GetFormattedDescription()
    {
        string result = detailedDescription;
        
        if (highlightKeywords == null) return result;
        
        foreach (var kw in highlightKeywords)
        {
            if (string.IsNullOrEmpty(kw.keyword)) continue;
            
            string colorHex = ColorUtility.ToHtmlStringRGB(kw.color);
            string coloredKeyword = $"<color=#{colorHex}>{kw.keyword}</color>";
            result = result.Replace(kw.keyword, coloredKeyword);
        }
        
        return result;
    }

    /// <summary>
    /// Get a summary string for quick display.
    /// </summary>
    public string GetSummary()
    {
        string resistance = resistanceTier switch
        {
            StatTier.High => "High resistance",
            StatTier.Low => "Low resistance",
            _ => "Balanced resistance"
        };
        
        string spin = spinTier switch
        {
            StatTier.High => "High spin",
            StatTier.Low => "Low spin",
            _ => "Balanced spin"
        };
        
        return $"{resistance}, {spin}";
    }

    /// <summary>
    /// Calculate effective weight with any modifiers.
    /// </summary>
    public float CalculateWeight(float basePartWeight)
    {
        return basePartWeight + baseWeight;
    }

    /// <summary>
    /// Apply resistance multiplier to base resistance.
    /// </summary>
    public float ApplyResistance(float baseResistance)
    {
        return baseResistance * resistanceMultiplier;
    }

    /// <summary>
    /// Apply spin multiplier to base spin.
    /// </summary>
    public float ApplySpin(float baseSpin)
    {
        return baseSpin * spinMultiplier;
    }
    #endregion

    #region Validation
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(materialId))
            materialId = name.ToLower().Replace(" ", "_");
    }
    #endregion
}

// Enums (StatTier, WeightTier, SpecialEffect) and KeywordColorPair 
// are now defined in MaterialTypes.cs for proper compilation order

using UnityEngine;

/// <summary>
/// Core enums and structs for the Material System.
/// This file should compile before other material-related scripts.
/// </summary>
/// 
#region Stat Enums
public enum StatTier
{   
    None,
    Low,
    Medium,
    High
}

public enum WeightTier
{
    Light,
    Medium,
    Heavy,
    UltraHeavy
}
#endregion

#region Special Effects
public enum SpecialEffect
{
    None,
    CoinBonus,      // Gold - extra coins
    CriticalHit,    // Holo - chance for crits
    SpeedBoost,     // Plastic - faster movement
    DefenseBoost,   // Steel - more defense
    GlanceHit,
}
#endregion

#region Keyword Color Pair
/// <summary>
/// Keyword with associated color for UI rendering.
/// </summary>
[System.Serializable]
public struct KeywordColorPair
{
    [Tooltip("The keyword to highlight")]
    public string keyword;
    
    [Tooltip("Color for this keyword")]
    public Color color;
    
    public KeywordColorPair(string keyword, Color color)
    {
        this.keyword = keyword;
        this.color = color;
    }
}
#endregion

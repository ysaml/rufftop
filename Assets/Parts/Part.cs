using UnityEngine;
using System.Collections.Generic;

public class Part : MonoBehaviour
{
    public float resistance;
    public float spin;
    public MaterialProperties materialProperties;

    private int cost;
    private bool isBought;
    private bool isBroken;
    private bool isLucky;
    
    public bool IsBroken => isBroken;
    public bool IsLucky => isLucky;
    
    public void Break() => isBroken = true;
    
    public void SetIsLucky(bool lucky) => isLucky = lucky;
    
    [SerializeField] private List<MonoBehaviour> stickers = new List<MonoBehaviour>();
    [SerializeField] private HashSet<MonoBehaviour> stickerSet = new HashSet<MonoBehaviour>(); // For O(1) lookup
    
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
    
    public void SetBought(bool bought) => isBought = bought;

    public int GetCost() => isBought ? 0 : cost;

    public int SetCost(int newCost)
    {
        cost = newCost;
        return cost;
    }

    public float GetWeight() => materialProperties.weight;

    /// <summary>
    /// Calculates resistance based on material type.
    /// Different materials provide different resistance multipliers.
    /// </summary>
    public float GetResistance() => Mathf.FloorToInt(resistance * GetMaterialResistanceMultiplier(materialProperties.materialType));

    /// <summary>
    /// Calculates spin based on material type.
    /// Different materials provide different spin multipliers.
    /// </summary>
    public float GetSpin() => Mathf.FloorToInt(spin * GetMaterialSpinMultiplier(materialProperties.materialType));

    /// <summary>
    /// Returns the resistance multiplier for the given material type.
    /// </summary>
    private float GetMaterialResistanceMultiplier(MaterialType materialType) => materialType switch
    {
        MaterialType.steel => 1.3f,      // Heavy and durable - excellent resistance
        MaterialType.plastic => 0.6f,    // Lightweight and bouncy - reduced resistance
        MaterialType.gold => 1.0f,       // Neutral - balanced stats
        MaterialType.chrome => 1.15f,    // Reinforced coating - increased resistance
        MaterialType.foil => 0.9f,       // Reflective but thin - slightly reduced
        MaterialType.holo => 0.95f,      // Holographic coating - minimal impact
        MaterialType.glass => 0.2f,      // Fragile - very low resistance
        _ => 1.0f                        // Default multiplier for 'none'
    };

    /// <summary>
    /// Returns the spin multiplier for the given material type.
    /// </summary>
    private float GetMaterialSpinMultiplier(MaterialType materialType) => materialType switch
    {
        MaterialType.plastic => 1.2f,   // Lightweight bouncy - excellent spin
        MaterialType.steel => 0.5f,     // Heavy - reduced spin
        MaterialType.gold => 1.0f,       // Neutral - balanced stats
        MaterialType.chrome => 1f,    // Smooth coating - slightly increased spin
        MaterialType.foil => 1.2f,       // Reflective surface - increased spin
        MaterialType.holo => 1.5f,      // Holographic properties - good spin
        MaterialType.glass => 1.5f,     // Smooth and lightweight - excellent spin
        _ => 1.0f                        // Default multiplier for 'none'
    };

    
    public string GetMaterialDescription()
    {
        float resistanceMult = GetMaterialResistanceMultiplier(materialProperties.materialType);
        float spinMult = GetMaterialSpinMultiplier(materialProperties.materialType);
        
        string resistanceDesc = resistanceMult > 1.1f ? "High resistance" : 
                                resistanceMult > 0.9f ? "Balanced resistance" : "Low resistance";
        
        string spinDesc = spinMult > 1.2f ? "High spin" : 
                          spinMult > 0.9f ? "Balanced spin" : "Low spin";
        
        return materialProperties.materialType switch
        {
            MaterialType.none => "No special properties.",
            _ => $"{resistanceDesc}, {spinDesc}"
        };
    }

    /// <summary>
    /// Get formatted material description with additional details.
    /// </summary>
    public string GetFormattedMaterialDescription()
    {
        var materialDesc = GetMaterialDescriptionData(materialProperties.materialType);
        return $"{GetMaterialDescription()}\n<i>{materialDesc.details}</i>";
    }

    /// <summary>
    /// Get material description data for UI rendering with colors.
    /// </summary>
    public MaterialDescriptionData GetMaterialDescriptionData(MaterialType materialType)
    {
        return materialType switch
        {
            MaterialType.plastic => new MaterialDescriptionData(
                "Lightweight bouncy budget option.",
                new KeywordColor[] {
                    new KeywordColor("Lightweight", new Color(0.2f, 0.8f, 1f)),     // Cyan
                    new KeywordColor("Speed", new Color(0.2f, 0.8f, 1f))
                }
            ),
            MaterialType.steel => new MaterialDescriptionData(
                "Heavy-duty defense champion.",
                new KeywordColor[] {
                    new KeywordColor("Defense", new Color(0.8f, 0.2f, 0.2f)),       // Red
                    new KeywordColor("Heavy", new Color(0.8f, 0.2f, 0.2f))
                }
            ),
            MaterialType.gold => new MaterialDescriptionData(
                "Generates wealth after battles.",
                new KeywordColor[] {
                    new KeywordColor("Coins", new Color(1f, 0.84f, 0f)),            // Gold
                    new KeywordColor("Wealth", new Color(1f, 0.84f, 0f))
                }
            ),
            MaterialType.chrome => new MaterialDescriptionData(
                "Reflective surface causes critical hits.",
                new KeywordColor[] {
                    new KeywordColor("Critical", new Color(1f, 0.2f, 0.8f)),        // Magenta
                    new KeywordColor("Sharp", new Color(1f, 0.2f, 0.8f))
                }
            ),
            MaterialType.foil => new MaterialDescriptionData(
                "Reflects damage back to attacker.",
                new KeywordColor[] {
                    new KeywordColor("Reflect", new Color(0.8f, 0.8f, 0.2f)),       // Yellow
                    new KeywordColor("Defense", new Color(0.8f, 0.2f, 0.2f))
                }
            ),
            MaterialType.holo => new MaterialDescriptionData(
                "Creates a decoy that confuses enemies.",
                new KeywordColor[] {
                    new KeywordColor("Decoy", new Color(0.6f, 0.2f, 0.8f)),         // Purple
                    new KeywordColor("Trickster", new Color(0.6f, 0.2f, 0.8f))
                }
            ),
            MaterialType.glass => new MaterialDescriptionData(
                "Fragile but incredibly nimble.",
                new KeywordColor[] {
                    new KeywordColor("Fragile", new Color(1f, 0.4f, 0.4f)),         // Light Red
                    new KeywordColor("Speed", new Color(0.2f, 0.8f, 1f))
                }
            ),
            MaterialType.none => new MaterialDescriptionData(
                "No special properties or effects.",
                new KeywordColor[] { }
            ),
            _ => new MaterialDescriptionData("Unknown material.", new KeywordColor[] { })
        };
    }
}

public class Crown: Part
{
    public float attack;
    public float stamina;
}

public class Link: Part
{
    public float agility;
    public float strength;
}

public class Driver: Part
{
    public float speed;
    public float control;
}
public class Bling: Part
{
    public string rarity;
}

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

    public enum MaterialType
    {
        none,
        plastic, // lightweight bouncy cheap
        steel, // heavy and durable
        gold, // gives additional 3 gold after battle
        chrome, // every hit has a 20% chance to critical
        foil, // chance to reflect damage back to the attacker
        holo, // creates a decoy on hit
        glass
    }

    /// <summary>
    /// Keyword with associated color for UI rendering.
    /// Use keyword = "Lightweight" color = Color(0.2f, 0.8f, 1f) for cyan highlights.
    /// </summary>
    [System.Serializable]
    public struct KeywordColor
    {
        [Tooltip("The keyword to highlight in descriptions")] 
        public string keyword;
        [Tooltip("Color to display this keyword in UI")]
        public Color color;

        public KeywordColor(string keyword, Color color)
        {
            this.keyword = keyword;
            this.color = color;
        }
    }

    /// <summary>
    /// Material description data with keywords for colored UI rendering.
    /// </summary>
    [System.Serializable]
    public struct MaterialDescriptionData
    {
        [Tooltip("Detailed description of the material")]
        public string details;
        [Tooltip("Keywords with associated colors for highlighting")]
        public KeywordColor[] keywords;

        public MaterialDescriptionData(string details, KeywordColor[] keywords)
        {
            this.details = details;
            this.keywords = keywords ?? new KeywordColor[0];
        }

        /// <summary>
        /// Get HTML-formatted description with colored keywords.
        /// </summary>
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

        /// <summary>
        /// Check if a keyword exists in this material description.
        /// </summary>
        public bool HasKeyword(string keyword)
        {
            foreach (var kw in keywords)
            {
                if (kw.keyword == keyword) return true;
            }
            return false;
        }

        /// <summary>
        /// Get color for a specific keyword.
        /// </summary>
        public Color GetKeywordColor(string keyword)
        {
            foreach (var kw in keywords)
            {
                if (kw.keyword == keyword) return kw.color;
            }
            return Color.white;
        }
    }

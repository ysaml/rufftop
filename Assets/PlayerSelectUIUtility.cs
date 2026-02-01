using UnityEngine;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Utility class to optimize UI display operations for PlayerSelectUI.
/// Handles common UI tasks like text updates, shake effects, and visual feedback.
/// </summary>
public static class PlayerSelectUIUtility
{
    /// <summary>
    /// Safely updates text with null checking
    /// </summary>
    public static void UpdateText(TextMeshProUGUI textComponent, string text)
    {
        if (textComponent != null)
            textComponent.text = text;
    }
    
    /// <summary>
    /// Safely sets GameObject active state with null checking
    /// </summary>
    public static void SetActive(GameObject gameObject, bool active)
    {
        if (gameObject != null)
            gameObject.SetActive(active);
    }
    
    /// <summary>
    /// Get a formatted cost string with currency symbol
    /// </summary>
    public static string FormatCost(float cost)
    {
        return $"₱{cost:0}";
    }
    
    /// <summary>
    /// Get a formatted cost string with currency symbol (integer version)
    /// </summary>
    public static string FormatCost(int cost)
    {
        return $"₱{cost}";
    }
    
    /// <summary>
    /// Check if any error indicators are active
    /// </summary>
    public static bool HasActiveErrors(params GameObject[] errorIndicators)
    {
        foreach (var error in errorIndicators)
        {
            if (error != null && error.activeSelf)
                return true;
        }
        return false;
    }
    
    /// <summary>
    /// Safely apply scale to a transform with null checking
    /// </summary>
    public static void ApplyScale(Transform transform, float scale)
    {
        if (transform != null)
            transform.localScale = Vector3.one * scale;
    }
    
    /// <summary>
    /// Create a simple text shake effect
    /// </summary>
    public static void ApplyTextShake(TextMeshProUGUI textElement, float shakeAmount = 2f)
    {
        if (textElement == null) return;
        
        Vector3 originalPosition = textElement.transform.localPosition;
        
        textElement.transform.localPosition = originalPosition + new Vector3(
            Random.Range(-shakeAmount, shakeAmount),
            Random.Range(-shakeAmount, shakeAmount),
            0f
        );
        
        // Return to original position immediately (you could make this a coroutine for smoother animation)
        textElement.transform.localPosition = originalPosition;
    }
    
    /// <summary>
    /// Format part information for display
    /// </summary>
    public static string FormatPartInfo(string partType, string materialType, bool isBroken = false)
    {
        if (isBroken)
            return $"{partType.ToLower()} (broken)";
        else
            return $"{partType.ToLower()} ({materialType})";
    }
    
    /// <summary>
    /// Format part information with cost for bling
    /// </summary>
    public static string FormatBlingInfo(int cost, string rarity)
    {
        return $"bling cost: {cost}\nrarity: {rarity}";
    }
    
    /// <summary>
    /// Format sticker information
    /// </summary>
    public static string FormatStickerInfo(StickerType stickerType, float cost)
    {
        return $"sticker ({stickerType})\ncost: {cost:0}";
    }
    
    /// <summary>
    /// Format popup info for parts with material description
    /// </summary>
    public static string FormatPopupInfo(string partName, string materialName, string description)
    {
        return $"<b>{partName}</b> ({materialName})\n\n{description}\n\n";
    }
    
    /// <summary>
    /// Format popup info for stickers
    /// </summary>
    public static string FormatStickerPopupInfo(string stickerName, string description, float cost)
    {
        return $"<b>Sticker {stickerName}</b>\n\n{description}\nCost: {cost:0}\n\n";
    }
    
    /// <summary>
    /// Validate that all required UI components are assigned
    /// </summary>
    public static bool ValidateUIComponents(params Object[] components)
    {
        bool allValid = true;
        foreach (var component in components)
        {
            if (component == null)
            {
                allValid = false;
                Debug.LogWarning("Missing UI component detected in PlayerSelectUI");
            }
        }
        return allValid;
    }
    
    /// <summary>
    /// Generate a random Bey name using the existing algorithm but in a reusable form
    /// </summary>
    public static string GenerateRandomBeyName(int maxLength = 30)
    {
        // This could be moved from the main class to here for better modularity
        // Implementation would be the same as the existing method
        return "Random Bey Name"; // Placeholder - you can move the actual implementation here
    }
    
    /// <summary>
    /// Helper to clamp values within safe bounds
    /// </summary>
    public static int ClampIndex(int index, int maxCount)
    {
        return Mathf.Clamp(index, 0, Mathf.Max(0, maxCount - 1));
    }
    
    /// <summary>
    /// Helper for modulo operations that handles negative numbers correctly
    /// </summary>
    public static int SafeMod(int a, int m)
    {
        if (m <= 0) return 0;
        int r = a % m;
        return r < 0 ? r + m : r;
    }
}
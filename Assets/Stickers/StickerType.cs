using UnityEngine;

/// <summary>
/// Global Enum for all available stickers
/// Use this instead of string IDs for type-safe sticker identification
/// </summary>
public enum StickerType
{
    Bubblegum,
    Reactor,
    Inferno,
    ShieldBoost,
    Shell
}

/// <summary>
/// Extension methods for StickerType enum
/// </summary>
public static class StickerTypeExtensions
{
    /// <summary>
    /// Converts StickerType enum to string representation
    /// </summary>
    public static string ToStickerID(this StickerType type)
    {
        return type.ToString();
    }

    /// <summary>
    /// Converts string to StickerType enum safely
    /// </summary>
    public static bool TryParseStickerType(string value, out StickerType result)
    {
        return System.Enum.TryParse(value, out result);
    }
}

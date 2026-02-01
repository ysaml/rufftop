using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Helper class for applying stickers to Beys
/// Simplifies the interface for Bey initialization code
/// </summary>
public static class StickerApplier
{
    /// <summary>
    /// Applies a single sticker to a Bey
    /// Usage: StickerApplier.ApplySticker(bey, StickerType.Bubblegum);
    /// </summary>
    public static Sticker ApplySticker(BeyMovement bey, StickerType stickerType)
    {
        if (StickerSystemManager.Instance == null)
        {
            Debug.LogError("StickerSystemManager not found in scene!");
            return null;
        }

        return StickerSystemManager.Instance.ApplyStickerByType(stickerType, bey);
    }

    /// <summary>
    /// Applies multiple stickers to a Bey
    /// Usage: StickerApplier.ApplyStickers(bey, new List<StickerType> { StickerType.Bubblegum, StickerType.Reactor });
    /// </summary>
    public static List<Sticker> ApplyStickers(BeyMovement bey, List<StickerType> stickerTypes)
    {
        if (StickerSystemManager.Instance == null)
        {
            Debug.LogError("StickerSystemManager not found in scene!");
            return new List<Sticker>();
        }

        return StickerSystemManager.Instance.ApplyStickersByTypes(stickerTypes, bey);
    }

    /// <summary>
    /// Applies a sticker by string ID (for backwards compatibility)
    /// </summary>
    public static Sticker ApplyStickerByID(BeyMovement bey, string stickerID)
    {
        if (StickerSystemManager.Instance == null)
        {
            Debug.LogError("StickerSystemManager not found in scene!");
            return null;
        }

        if (StickerTypeExtensions.TryParseStickerType(stickerID, out StickerType type))
        {
            return StickerSystemManager.Instance.ApplyStickerByType(type, bey);
        }
        
        Debug.LogError($"Invalid sticker ID: {stickerID}");
        return null;
    }

    /// <summary>
    /// Applies multiple stickers by string IDs (for backwards compatibility)
    /// </summary>
    public static List<Sticker> ApplyStickersByIDs(BeyMovement bey, List<string> stickerIDs)
    {
        List<StickerType> types = new List<StickerType>();
        foreach (string id in stickerIDs)
        {
            if (StickerTypeExtensions.TryParseStickerType(id, out StickerType type))
            {
                types.Add(type);
            }
        }
        return ApplyStickers(bey, types);
    }

    /// <summary>
    /// Applies stickers based on a Part's configuration
    /// Usage: StickerApplier.ApplyStickerFromPart(crownPart, bey);
    /// </summary>
    public static List<Sticker> ApplyStickerFromPart(Part part, BeyMovement bey)
    {
        if (StickerSystemManager.Instance == null)
        {
            Debug.LogError("StickerSystemManager not found in scene!");
            return new List<Sticker>();
        }

        return StickerSystemManager.Instance.ApplyStickersFromPart(part, bey);
    }

    /// <summary>
    /// Removes a sticker from a Bey by type
    /// Usage: StickerApplier.RemoveSticker(bey, StickerType.Bubblegum);
    /// </summary>
    public static bool RemoveSticker(BeyMovement bey, StickerType stickerType)
    {
        BeyLocalStickerManager localManager = bey.GetComponent<BeyLocalStickerManager>();
        if (localManager == null)
        {
            Debug.LogWarning($"No local sticker manager found on Bey: {bey.getBeyName}");
            return false;
        }

        return localManager.RemoveStickerByType(stickerType);
    }

    /// <summary>
    /// Removes a sticker from a Bey by string ID (backwards compatibility)
    /// </summary>
    public static bool RemoveStickerByID(BeyMovement bey, string stickerID)
    {
        if (StickerTypeExtensions.TryParseStickerType(stickerID, out StickerType type))
        {
            return RemoveSticker(bey, type);
        }
        return false;
    }

    /// <summary>
    /// Gets a sticker from a Bey by type
    /// Usage: Sticker sticker = StickerApplier.GetSticker(bey, StickerType.Bubblegum);
    /// </summary>
    public static Sticker GetSticker(BeyMovement bey, StickerType stickerType)
    {
        BeyLocalStickerManager localManager = bey.GetComponent<BeyLocalStickerManager>();
        if (localManager == null)
            return null;

        return localManager.GetStickerByType(stickerType);
    }

    /// <summary>
    /// Gets a sticker from a Bey by string ID (backwards compatibility)
    /// </summary>
    public static Sticker GetStickerByID(BeyMovement bey, string stickerID)
    {
        if (StickerTypeExtensions.TryParseStickerType(stickerID, out StickerType type))
        {
            return GetSticker(bey, type);
        }
        return null;
    }

    /// <summary>
    /// Checks if a Bey has a specific sticker by type
    /// Usage: bool has = StickerApplier.HasSticker(bey, StickerType.Reactor);
    /// </summary>
    public static bool HasSticker(BeyMovement bey, StickerType stickerType)
    {
        BeyLocalStickerManager localManager = bey.GetComponent<BeyLocalStickerManager>();
        if (localManager == null)
            return false;

        return localManager.HasStickerOfType(stickerType);
    }

    /// <summary>
    /// Checks if a Bey has a specific sticker by string ID (backwards compatibility)
    /// </summary>
    public static bool HasStickerByID(BeyMovement bey, string stickerID)
    {
        if (StickerTypeExtensions.TryParseStickerType(stickerID, out StickerType type))
        {
            return HasSticker(bey, type);
        }
        return false;
    }

    /// <summary>
    /// Gets all stickers on a Bey
    /// </summary>
    public static IReadOnlyDictionary<string, Sticker> GetAllStickers(BeyMovement bey)
    {
        BeyLocalStickerManager localManager = bey.GetComponent<BeyLocalStickerManager>();
        if (localManager == null)
            return new Dictionary<string, Sticker>();

        return localManager.GetAllStickers();
    }
}

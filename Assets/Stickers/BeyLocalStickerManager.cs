using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Per-Bey Sticker Manager
/// Handles updating and managing stickers for an individual Bey
/// </summary>
public class BeyLocalStickerManager : MonoBehaviour
{
    [SerializeField] private bool debugMode = false;

    private BeyMovement ownerBey;
    private Dictionary<string, Sticker> appliedStickers = new Dictionary<string, Sticker>();
    private List<ActiveSticker> activeStickers = new List<ActiveSticker>();
    private List<PassiveSticker> passiveStickers = new List<PassiveSticker>();

    private void Awake()
    {
        ownerBey = GetComponent<BeyMovement>();
        if (ownerBey == null)
        {
            LogWarning("BeyLocalStickerManager must be on the same GameObject as BeyMovement!");
        }
    }

    private void Update()
    {
        if (ownerBey == null || ownerBey.CurrentState != BeyState.Spinning)
            return;

        // Update all active stickers
        foreach (var activeSticker in activeStickers)
        {
            activeSticker.OnUpdate();
        }

        // Update and check all passive stickers
        // foreach (var passiveSticker in passiveStickers)
        // {
        //     passiveSticker.OnUpdate();
        //     passiveSticker.CheckAndTrigger();
        // }
    }

    /// <summary>
    /// Registers a sticker with this manager
    /// </summary>
    public void RegisterSticker(Sticker sticker)
    {
        if (sticker == null)
        {
            LogWarning("Cannot register null sticker");
            return;
        }

        string stickerID = sticker.GetStickerID();

        // Remove existing sticker with same ID if present
        if (appliedStickers.ContainsKey(stickerID))
        {
            RemoveSticker(stickerID);
        }

        // Apply the sticker
        sticker.OnApplied(ownerBey);
        appliedStickers.Add(stickerID, sticker);

        // Categorize by type
        if (sticker.IsActive())
        {
            ActiveSticker activeStickerComponent = sticker as ActiveSticker;
            if (activeStickerComponent != null)
                activeStickers.Add(activeStickerComponent);
        }
        else
        {
            PassiveSticker passiveStickerComponent = sticker as PassiveSticker;
            if (passiveStickerComponent != null)
                passiveStickers.Add(passiveStickerComponent);
        }

        Log($"Sticker '{stickerID}' registered on {ownerBey.getBeyName}");
    }

    /// <summary>
    /// Removes a sticker by its ID
    /// </summary>
    public bool RemoveSticker(string stickerID)
    {
        if (!appliedStickers.TryGetValue(stickerID, out Sticker sticker))
        {
            LogWarning($"Sticker '{stickerID}' not found");
            return false;
        }

        sticker.OnRemoved();
        appliedStickers.Remove(stickerID);

        // Remove from lists
        if (sticker.IsActive())
        {
            activeStickers.Remove(sticker as ActiveSticker);
        }
        else
        {
            passiveStickers.Remove(sticker as PassiveSticker);
        }

        Log($"Sticker '{stickerID}' removed from {ownerBey.getBeyName}");
        return true;
    }

    /// <summary>
    /// Activates all active stickers (called on Dash)
    /// </summary>
    public void ActivateAllActiveStickers()
    {
        int count = 0;
        foreach (var activeStickerComponent in activeStickers)
        {
            if (activeStickerComponent.CanActivate())
            {
                activeStickerComponent.TriggerAbility();
                count++;
            }
        }
        
        if (count > 0)
            Log($"Activated {count} active sticker(s)");
    }

    /// <summary>
    /// Removes a sticker by its type
    /// </summary>
    public bool RemoveStickerByType(StickerType stickerType)
    {
        return RemoveSticker(stickerType.ToStickerID());
    }

    /// <summary>
    /// Gets a specific sticker by ID
    /// </summary>
    public Sticker GetSticker(string stickerID)
    {
        appliedStickers.TryGetValue(stickerID, out Sticker sticker);
        return sticker;
    }

    /// <summary>
    /// Gets a specific sticker by type
    /// </summary>
    public Sticker GetStickerByType(StickerType stickerType)
    {
        return GetSticker(stickerType.ToStickerID());
    }

    /// <summary>
    /// Returns true if a sticker with the given ID is applied
    /// </summary>
    public bool HasSticker(string stickerID)
    {
        return appliedStickers.ContainsKey(stickerID);
    }

    /// <summary>
    /// Returns true if a sticker with the given type is applied
    /// </summary>
    public bool HasStickerOfType(StickerType stickerType)
    {
        return HasSticker(stickerType.ToStickerID());
    }

    /// <summary>
    /// Gets all applied stickers
    /// </summary>
    public IReadOnlyDictionary<string, Sticker> GetAllStickers() => appliedStickers;

    /// <summary>
    /// Gets all active stickers
    /// </summary>
    public IReadOnlyList<ActiveSticker> GetActiveStickers() => activeStickers;

    /// <summary>
    /// Gets all passive stickers
    /// </summary>
    public IReadOnlyList<PassiveSticker> GetPassiveStickers() => passiveStickers;

    private void Log(string message)
    {
        if (debugMode)
            Debug.Log($"[BeyLocalStickerManager] {message}");
    }

    private void LogWarning(string message)
    {
        if (debugMode)
            Debug.LogWarning($"[BeyLocalStickerManager] {message}");
    }
}

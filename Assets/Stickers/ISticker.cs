using UnityEngine;

/// <summary>
/// Interface for all sticker abilities. A sticker can be active or passive.
/// </summary>
public interface ISticker
{
    /// <summary>
    /// Unique identifier for this sticker type
    /// </summary>
    string GetStickerID();

    /// <summary>
    /// Called when the sticker is applied to a Bey
    /// </summary>
    void OnApplied(BeyMovement beyMovement);

    /// <summary>
    /// Called when the sticker is removed from a Bey
    /// </summary>
    void OnRemoved();

    /// <summary>
    /// Returns true if this is an active sticker, false if passive
    /// </summary>
    bool IsActive();

    /// <summary>
    /// Optional update method called every frame for passive stickers
    /// </summary>
    void UpdatePassive();

    /// <summary>
    /// Optional method to check if passive conditions are met
    /// </summary>
    bool CanTriggerPassive();
}

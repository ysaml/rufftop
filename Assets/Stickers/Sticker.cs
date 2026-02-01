using UnityEngine;

/// <summary>
/// Base class for all sticker abilities. Handles common functionality for active and passive abilities.
/// </summary>
public abstract class Sticker : MonoBehaviour, ISticker
{
    [SerializeField] protected string stickerID = "DefaultSticker";
    [SerializeField] protected StickerType stickerType;
    [SerializeField] protected bool debugMode = false;

    protected BeyMovement ownerBey;
    protected bool isApplied = false;

    public virtual string GetStickerID() => stickerID;
    public virtual StickerType GetStickerType() => stickerType;
    public bool IsApplied => isApplied;
    public BeyMovement GetOwnerBey => ownerBey;

    public virtual void OnApplied(BeyMovement beyMovement)
    {
        ownerBey = beyMovement;
        isApplied = true;
        
        if (debugMode)
            Debug.Log($"[Sticker] {stickerID} applied to {beyMovement.getBeyName}");
    }

    public virtual void OnRemoved()
    {
        isApplied = false;
        ownerBey = null;
        
        if (debugMode)
            Debug.Log($"[Sticker] {stickerID} removed");
    }

    public abstract bool IsActive();

    public virtual void UpdatePassive()
    {
        // Override in derived classes
    }

    public virtual bool CanTriggerPassive()
    {
        // Override in derived classes
        return false;
    }

    protected void Log(string message)
    {
        if (debugMode)
            Debug.Log($"[{stickerID}] {message}");
    }

    protected void LogWarning(string message)
    {
        if (debugMode)
            Debug.LogWarning($"[{stickerID}] {message}");
    }
}

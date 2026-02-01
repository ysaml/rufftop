using UnityEngine;

/// <summary>
/// Example script showing how to apply stickers to a Bey at runtime.
/// Attach this to your Bey GameObject or call the ApplySticker methods manually.
/// </summary>
public class StickerSetup : MonoBehaviour
{
    [SerializeField] private BeyMovement beyMovement;
    [SerializeField] private bool autoApplyStickersOnStart = true;

    private void Start()
    {
        if (autoApplyStickersOnStart)
        {
            StickerApplier.ApplySticker(beyMovement, StickerType.Bubblegum);
        }
    }
}

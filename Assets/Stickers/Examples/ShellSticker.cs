using UnityEngine;

/// <summary>
/// ShellSticker Passive Sticker
/// Initial Hit will be reduced.
/// Triggers as an always-on passive ability.
/// </summary>
public class ShellSticker : OnHitSticker
{
    [SerializeField] private float damageReducePercent = 0.5f;  // 50% damage reduction
    [SerializeField] private bool isAlwaysActive = true;  
    [SerializeField] private GameObject shellEffectObject;

    public override void OnStart()
    {
        base.OnStart();
        stickerID = "Shell";
        stickerType = StickerType.Shell;
    }
    public void DecreaseDamage(BeyMovement bey)
    {
        bey.CurrentDamageAmount *= damageReducePercent; // Reduce damage by 50%
    }

    public override void Trigger(BeyMovement beyMovement)
    {
        DecreaseDamage(beyMovement);
        shellEffectObject.SetActive(true);
        Invoke(nameof(RemoveShellEffect), 1.0f); // Remove effect after 1 second
    }

    public void RemoveShellEffect()
    {
        shellEffectObject.SetActive(false);
    }

    public override bool CanTriggerPassive()
    {
        return isAlwaysActive;
    }
}

using UnityEngine;

/// <summary>
/// Shield Boost Passive Sticker
/// Automatically regenerates shield faster than normal.
/// Triggers as an always-on passive ability.
/// </summary>
public class ShieldBoostSticker : PassiveSticker
{
    [Header("Regeneration Settings")]
    [SerializeField] private float regenSpeedMultiplier = 1.5f;  // 1.5x normal regen
    [SerializeField] private bool isAlwaysActive = true;  // Always boost regen

    private float originalRegenRate = 0f;

    public override void OnStart()
    {
        base.OnStart();
        stickerID = "ShieldBoost";
        stickerType = StickerType.ShieldBoost;
        triggerCooldown = 0.5f;  // Check every 0.5 seconds
    }

    public override void OnApplied(BeyMovement beyMovement)
    {
        base.OnApplied(beyMovement);
        Log("Shield regeneration boosted!");
    }

    public override bool CanTriggerPassive()
    {
        // For always-on passives, just check if owner exists
        return isAlwaysActive && ownerBey != null;
    }

    public override void UpdatePassive()
    {
        // Continuous effect: shield is already regenerating at normal rate
        // This is handled by BeyMovement's UpdateShieldRegeneration
        // We could override that or apply a multiplier here if needed
    }

    public override void Trigger(BeyMovement beyMovement)
    {
        // Apply shield boost effect
        if (ownerBey == null)
            return;

        // You could apply a temporary shield boost here
        // Or trigger a visual/sound effect
        Log("Shield boost active!");
    }
}

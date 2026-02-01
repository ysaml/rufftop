using UnityEngine;

/// <summary>
/// Base class for active stickers that trigger on player input (like Dash or Shield).
/// Inherit from this class to create custom active abilities.
/// </summary>
public abstract class ActiveSticker : Sticker
{
    [SerializeField] protected float activeCooldown = 0f;
    protected float cooldownTimer = 0f;

    public override bool IsActive() => true;
    void Start()
    {
        OnStart();
    }
    public virtual void OnStart(){
        
    }
    public virtual void OnUpdate()
    {
        if (cooldownTimer > 0)
            cooldownTimer -= Time.deltaTime;
    }

    /// <summary>
    /// Called when the activation condition is met (e.g., Dash pressed)
    /// Override this to implement the ability logic
    /// </summary>
    public abstract void Activate();

    /// <summary>
    /// Returns true if the ability can be activated (cooldown check)
    /// </summary>
    public virtual bool CanActivate()
    {
        return cooldownTimer <= 0f && isApplied;
    }

    /// <summary>
    /// Triggers the ability and starts cooldown
    /// </summary>
    public void TriggerAbility()
    {
        if (!CanActivate())
            return;

        Activate();
        cooldownTimer = activeCooldown;
        Log($"Ability triggered, cooldown: {activeCooldown}s");
    }

    public float GetCooldownRemaining() => Mathf.Max(0, cooldownTimer);
    public float GetCooldownPercent() => activeCooldown > 0 ? GetCooldownRemaining() / activeCooldown : 0f;
}

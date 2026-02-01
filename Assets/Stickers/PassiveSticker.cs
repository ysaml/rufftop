using UnityEngine;
using System;

/// <summary>
/// Base class for passive stickers that trigger automatically based on conditions.
/// Inherit from this class to create custom passive abilities.
/// </summary>
public abstract class PassiveSticker : Sticker
{
    [SerializeField] protected float triggerCooldown = 0f;
    protected float cooldownTimer = 0f;

    public override bool IsActive() => false;

    protected virtual void OnEnable()
    {
        SubscribeToEvents();
    }

    protected virtual void OnDisable()
    {
        UnsubscribeFromEvents();
    }

    /// <summary>
    /// Subscribe to relevant events (override in derived classes)
    /// </summary>
    protected virtual void SubscribeToEvents() { }

    /// <summary>
    /// Unsubscribe from events (override in derived classes)
    /// </summary>
    protected virtual void UnsubscribeFromEvents() { }

    void Start()
    {
        OnStart();
    }

    public virtual void OnStart() { }

    // Keep Update for cooldown management only
    void Update()
    {
        if (cooldownTimer > 0)
            cooldownTimer -= Time.deltaTime;
    }

    public abstract void Trigger(BeyMovement beyMovement);

    public override abstract bool CanTriggerPassive();

    /// <summary>
    /// Called by events when something relevant happens
    /// </summary>
    protected void TryTrigger(BeyMovement beyMovement)
    {
        if (cooldownTimer > 0 || !isApplied)
            return;

        if (CanTriggerPassive())
        {
            Trigger(beyMovement);
            cooldownTimer = triggerCooldown;
            Log($"Passive triggered, cooldown: {triggerCooldown}s");
        }
    }

    public float GetCooldownRemaining() => Mathf.Max(0, cooldownTimer);
    public float GetCooldownPercent() => triggerCooldown > 0 ? GetCooldownRemaining() / triggerCooldown : 0f;
}

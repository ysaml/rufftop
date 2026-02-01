

public class OnHitSticker : PassiveSticker
{
    protected override void SubscribeToEvents()
    {
        GetOwnerBey.onTakeDamage.AddListener(TryTrigger);
    }

    protected override void UnsubscribeFromEvents()
    {
        GetOwnerBey.onTakeDamage.RemoveListener(TryTrigger);
    }
    public override void Trigger(BeyMovement beyMovement) { /* boost on hit */ }

    public override bool CanTriggerPassive()
    {
        return true;
    }
}
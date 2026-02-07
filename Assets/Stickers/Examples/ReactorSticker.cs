using UnityEngine;
using System.Collections;

/// <summary>
/// Reactor Passive Sticker
/// Triggers automatically when shield is below 50%.
/// Creates a mini explosion that repels other Beys away.
/// </summary>
public class ReactorSticker : PassiveSticker
{
    [Header("Trigger Settings")]
    [SerializeField] private float shieldThreshold = 0.5f; // Trigger when shield < 50%

    [Header("Explosion Settings")]
    [SerializeField] private float explosionRadius = 3f;
    [SerializeField] private float explosionForce = 10f;
    [SerializeField] private float explosionDuration = 0.5f;

    [Header("VFX")]
    [SerializeField] private ParticleSystem explosionEffect;
    [SerializeField] private float vfxScale = 1f;

    [Header("Sound")]
    [SerializeField] private bool playSound = true;

    private bool triggeredThisFrame = false;

    public override void OnStart()
    {
        base.OnStart();
        stickerID = "Reactor";
        stickerType = StickerType.Reactor;
        triggerCooldown = 2f; // 2 second cooldown between triggers
    }

    public override bool CanTriggerPassive()
    {
        if (ownerBey == null)
            return false;

        float maxShield = 100f; // Assuming max shield is 100
        float shieldPercent = ownerBey.GetShieldBar / maxShield;

        return shieldPercent < shieldThreshold;
    }

    public override void Trigger(BeyMovement beyMovement)
    {
        if (ownerBey == null)
            return;

        Log($"Reactor triggered! Shield at {ownerBey.GetShieldBar}%");
        CreateExplosion();
    }

    private void CreateExplosion()
    {
        Vector3 explosionCenter = ownerBey.transform.position;

        // Emit VFX
        if (explosionEffect != null)
        {
            explosionEffect.transform.position = explosionCenter;
            explosionEffect.Emit(30);
        }

        // Play sound
        if (playSound)
        {
            SmallHedge.SoundManager.SoundManager.PlaySound(SmallHedge.SoundManager.SoundType.BeyDash, null, 0.5f);
        }

        // Apply repulsion to nearby Beys
        Collider[] nearbyColliders = Physics.OverlapSphere(explosionCenter, explosionRadius);
        foreach (Collider collider in nearbyColliders)
        {
            BeyMovement targetBey = collider.GetComponent<BeyMovement>();
            if (targetBey != null && targetBey != ownerBey)
            {
                ApplyRepulsion(targetBey, explosionCenter);
            }
        }
    }

    private void ApplyRepulsion(BeyMovement targetBey, Vector3 explosionCenter)
    {
        Rigidbody targetRb = targetBey.GetRigidbody;
        if (targetRb == null)
            return;

        Vector3 repulsionDirection = (targetBey.transform.position - explosionCenter).normalized;
        
        // Apply force away from explosion
        targetRb.AddForce(repulsionDirection * explosionForce, ForceMode.Impulse);

        Log($"Repelled {targetBey.getBeyName}");
    }
}

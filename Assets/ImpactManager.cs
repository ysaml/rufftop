using System.Collections;
using System.Collections.Generic;
using SmallHedge.SoundManager;
using UnityEngine;

public class ImpactManager : MonoBehaviour
{
    public static ImpactManager Instance;

    [Header("Impact Settings")]
    [SerializeField] float baseImpactForce = 10f;
    [SerializeField] float spinInfluence = 0.5f;
    [SerializeField] float massInfluence = 0.3f;
    [SerializeField] float resistanceReduction = 0.2f;
    [SerializeField] float verticalBoostFactor = 0.15f;
    [SerializeField] float minimumForce = 1f;
    [SerializeField] float maximumForce = 50f;
    [SerializeField] float forceMultiplier = 1f;
    [SerializeField] float damageMultiplier = 1f;

    // [Header("Sound Pitch")]
    // [SerializeField] float impactPitchIncrease = 0.1f;
    // [SerializeField] float minPitch = 1f;
    // [SerializeField] float maxPitch = 2f;
    // [SerializeField] float pitchResetThreshold = 2f;

    [Header("Cooldown")]
    [SerializeField] float impactCooldownDuration = 0.2f;

    private bool hasImpact = false;
    // private float currentPitch = 1f;
    // private float lastPitchResetTime = 0f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void CreateImpact(Vector3 position, List<BeyMovement> beyMovements)
    {
        if (hasImpact) return;
        if (beyMovements.Count != 2)
        {
            Debug.LogWarning("ImpactManager expects exactly 2 BeyMovements for collision.");
            return;
        }

        hasImpact = true;

        BeyMovement bey1 = beyMovements[0];
        BeyMovement bey2 = beyMovements[1];

        Rigidbody rb1 = bey1.GetComponent<Rigidbody>();
        Rigidbody rb2 = bey2.GetComponent<Rigidbody>();

        if (rb1 == null || rb2 == null)
        {
            Debug.LogError("One or both Beys are missing Rigidbody components.");
            hasImpact = false;
            return;
        }

        // Calculate impact direction from bey1 to bey2
        Vector3 impactDirection = (rb2.position - rb1.position).normalized;

        // Calculate forces for each bey
        float force1ToBey2 = CalculateImpactForce(bey1, bey2);
        float force2ToBey1 = CalculateImpactForce(bey2, bey1);

        // Apply forces (opposite directions)
        rb1.linearVelocity += force2ToBey1 * Time.fixedDeltaTime * -impactDirection;
        rb2.linearVelocity += force1ToBey2 * Time.fixedDeltaTime * impactDirection;

        // Add vertical boost based on current downward velocity
        float verticalBoost1 = CalculateVerticalBoost(rb1);
        float verticalBoost2 = CalculateVerticalBoost(rb2);

        rb1.linearVelocity += Vector3.up * verticalBoost1;
        rb2.linearVelocity += Vector3.up * verticalBoost2;

        // Transfer spin based on collision
        float spinTransfer1 = bey1.getCurrentSpin * bey1.getSpinTransferRatio;
        float spinTransfer2 = bey2.getCurrentSpin * bey2.getSpinTransferRatio;

        bey1.AddSpin(spinTransfer1);
        bey2.AddSpin(spinTransfer2);

        // Effects and audio
        CameraController.Instance.FreezeFrame(0.1f);
        CameraController.Instance.Shake(0.2f, 5f);
        ParticleEffectManager.Instance.PlayEffect(position, ParticleEffectType.Impact);
        
        // Update pitch based on consecutive impacts
        // UpdateImpactPitch();
        SoundManager.PlaySound(SoundType.BeyHit, null, 0.7f);
        StartCoroutine(ImpactCooldown());
    }

    private float CalculateImpactForce(BeyMovement attacker, BeyMovement defender)
    {
        // Base impact force
        float force = baseImpactForce;

        // Velocity contribution
        force += attacker.GetRigidbody.linearVelocity.magnitude * 2f;

        // Weight decreases force - heavier attacker = less force
        float weightFactor = 1f / (1f + attacker.getWeight * massInfluence);
        force *= weightFactor;

        // Spin adds to force - higher spin = more force
        float spinBonus = attacker.getCurrentSpin * spinInfluence;
        force += spinBonus;

        // Clamp force between min and max
        force = Mathf.Clamp(force * forceMultiplier, minimumForce, maximumForce);

        // Calculate damage: force + spin bonus (spin adds to both force AND damage)
        
        // Resistance decreases damage taken - higher defender resistance = less damage
        float resist = Mathf.Max(0f, 51f - (defender.getCurrentResistance * resistanceReduction));
        float finalDamage = force * resist * damageMultiplier;

        // Apply damage
        float remainingShield = defender.TakeDamage(finalDamage);
        if (remainingShield < 0f)
        {
            // CameraController.Instance.Shake(0.3f, 10f, 0f);
            SoundManager.PlaySound(SoundType.BeyShieldBreak, null, 0.7f);
        }
        return force;
    }

    private float CalculateVerticalBoost(Rigidbody rb)
    {
        // If moving downward, add vertical boost to launch upward
        if (rb.linearVelocity.y < 0)
        {
            return Mathf.Abs(rb.linearVelocity.y) * verticalBoostFactor;
        }
        return 0f;
    }

    IEnumerator ImpactCooldown()
    {
        yield return new WaitForSeconds(impactCooldownDuration);
        hasImpact = false;
    }

    // private void UpdateImpactPitch()
    // {
    //     // Check if pitch reset threshold has been exceeded
    //     if (Time.time - lastPitchResetTime > pitchResetThreshold)
    //     {
    //         // Reset pitch to minPitch and start fresh
    //         currentPitch = minPitch;
    //         lastPitchResetTime = Time.time;
    //     }
    //     else
    //     {
    //         // Increase pitch with each consecutive impact
    //         currentPitch += impactPitchIncrease;
    //     }
    //     // Clamp pitch to max value
    //     currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);
    // }
}

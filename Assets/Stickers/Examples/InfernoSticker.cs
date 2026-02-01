using UnityEngine;
using System.Collections;

/// <summary>
/// Inferno Active Sticker
/// When activated (Dash), leaves a trail of fire that damages enemies who touch it.
/// </summary>
public class InfernoSticker : ActiveSticker
{
    [Header("Fire Trail Settings")]
    [SerializeField] private float trailDuration = 2f;
    [SerializeField] private float trailWidth = 1f;
    [SerializeField] private float damagePerTick = 5f;
    [SerializeField] private float tickInterval = 0.2f;
    [SerializeField] private int trailPoints = 10;

    [Header("VFX")]
    [SerializeField] private ParticleSystem fireEffect;
    [SerializeField] private Material fireMaterial;

    private LineRenderer trailRenderer;
    private Coroutine trailCoroutine;

    public override void OnStart()
    {
        base.OnStart();
        stickerID = "Inferno";
        stickerType = StickerType.Inferno;
        activeCooldown = 3.5f;
    }

    public override void OnApplied(BeyMovement beyMovement)
    {
        base.OnApplied(beyMovement);
        
        // Setup trail renderer
        if (trailRenderer == null)
        {
            trailRenderer = gameObject.AddComponent<LineRenderer>();
            trailRenderer.startWidth = trailWidth;
            trailRenderer.endWidth = trailWidth;
            trailRenderer.material = fireMaterial ?? new Material(Shader.Find("Standard"));
            trailRenderer.positionCount = 0;
        }
    }

    public override void Activate()
    {
        if (ownerBey == null)
            return;

        Log("Inferno trail ignited!");

        // Start fire trail
        if (trailCoroutine != null)
            StopCoroutine(trailCoroutine);
        
        trailCoroutine = StartCoroutine(CreateFireTrail());

        // Emit VFX
        if (fireEffect != null)
        {
            fireEffect.Emit(15);
        }
    }

    private IEnumerator CreateFireTrail()
    {
        Vector3[] positions = new Vector3[trailPoints];
        float elapsed = 0f;

        // Initialize positions with current position
        for (int i = 0; i < trailPoints; i++)
        {
            positions[i] = ownerBey.transform.position;
        }

        trailRenderer.positionCount = trailPoints;

        while (elapsed < trailDuration)
        {
            elapsed += Time.deltaTime;

            // Shift positions and add new one
            for (int i = trailPoints - 1; i > 0; i--)
            {
                positions[i] = positions[i - 1];
            }
            positions[0] = ownerBey.transform.position;

            trailRenderer.SetPositions(positions);

            // Apply damage to nearby Beys
            CheckFireDamage();

            yield return new WaitForSeconds(tickInterval);
        }

        // Fade out trail
        trailRenderer.positionCount = 0;
    }

    private void CheckFireDamage()
    {
        Collider[] nearbyColliders = Physics.OverlapSphere(ownerBey.transform.position, 2f);
        
        foreach (Collider collider in nearbyColliders)
        {
            BeyMovement targetBey = collider.GetComponent<BeyMovement>();
            if (targetBey != null && targetBey != ownerBey)
            {
                targetBey.TakeDamage(damagePerTick);
                Log($"Burned {targetBey.getBeyName}");
            }
        }
    }

    public override void OnRemoved()
    {
        base.OnRemoved();
        
        if (trailCoroutine != null)
            StopCoroutine(trailCoroutine);
        
        if (trailRenderer != null)
        {
            trailRenderer.positionCount = 0;
        }
    }
}

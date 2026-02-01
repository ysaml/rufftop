using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Bubblegum Active Sticker
/// When activated (Dash), creates a bubble effect at the Bey's position
/// that slows down any Bey that collides with it.
/// </summary>
public class BubblegumSticker : ActiveSticker
{
    [Header("Bubble Settings")]
    [SerializeField] private GameObject bubblePrefab;
    [SerializeField] private float bubbleLifetime = 3f;
    [SerializeField] private float slowdownAmount = 0.5f; // Multiply current spin by this
    [SerializeField] private float slowdownDuration = 2f;
    [SerializeField] private int poolSize = 2;

    [Header("VFX")]
    [SerializeField] private ParticleSystem bubbleEffect;
    [SerializeField] private float vfxScale = 1f;

    private List<BeyMovement> affectedBeys = new List<BeyMovement>();
    private ObjectPool<BubbleTrigger> bubblePool;

    public override void OnStart()
    {
        stickerID = "Bubblegum";
        stickerType = StickerType.Bubblegum;
        activeCooldown = 4f; // 4 second cooldown

        // Initialize the bubble trigger pool
        if (bubblePrefab != null)
        {
            bubblePool = new ObjectPool<BubbleTrigger>(bubblePrefab, poolSize, null, OnBubbleGet, OnBubbleReturn);
        }
        else
        {
            Log("Error: bubblePrefab not assigned in inspector!");
        }
        base.OnStart();
    }

    public override void Activate()
    {
        if (ownerBey == null)
            return;

        Log("Bubblegum bubble created!");

        // Create bubble at Bey's position
        Vector3 bubblePosition = ownerBey.transform.position;
        CreateBubble(bubblePosition);

        // Emit VFX if available
        if (bubbleEffect != null)
        {
            bubbleEffect.transform.position = bubblePosition;
            bubbleEffect.Emit(20);
        }
    }

    private void CreateBubble(Vector3 position)
    {
        // Create bubble instance from pool
        BubbleTrigger trigger = bubblePool.Get();
        trigger.Initialize(this, slowdownAmount, slowdownDuration, bubbleLifetime);
        trigger.transform.position = position;
        trigger.gameObject.SetActive(true);

        SquishSquashPresets.Bounce(trigger.transform, 1f);
        
        // Return bubble to pool after lifetime instead of destroying
        StartCoroutine(ReturnBubbleAfterLifetime(trigger));
    }

    private System.Collections.IEnumerator ReturnBubbleAfterLifetime(BubbleTrigger trigger)
    {
        yield return new WaitForSeconds(bubbleLifetime);
        SquishSquashPresets.ScaleDown(trigger.transform, 0f, 0.2f).OnComplete(() =>
        {
            bubblePool.Return(trigger);
        });
    }

    private void OnBubbleGet(BubbleTrigger bubble)
    {
        // Called when a bubble is retrieved from the pool
    }

    private void OnBubbleReturn(BubbleTrigger bubble)
    {
        // Called when a bubble is returned to the pool
        bubble.gameObject.SetActive(false);
    }

    /// <summary>
    /// Called by BubbleTrigger when a Bey enters the bubble
    /// </summary>
    public void ApplySlowdown(BeyMovement targetBey)
    {
        if (targetBey == ownerBey)
            return; // Don't affect self

        if (affectedBeys.Contains(targetBey))
            return; // Already affected

        affectedBeys.Add(targetBey);
        
        // Apply slowdown to spin/angular velocity only (preserves movement direction)
        targetBey.GetRigidbody.angularVelocity *= slowdownAmount;

        // Remove from affected list after slowdown duration
        StartCoroutine(RemoveAfterDuration(targetBey));
    }

    private System.Collections.IEnumerator RemoveAfterDuration(BeyMovement targetBey)
    {
        yield return new WaitForSeconds(slowdownDuration);
        affectedBeys.Remove(targetBey);
    }
}

/// <summary>
/// Helper component for bubble collision detection
/// </summary>
public class BubbleTrigger : MonoBehaviour
{
    private BubblegumSticker parentBubble;
    private float slowdownAmount;
    private float slowdownDuration;
    private float bubbleLifetime;
    private HashSet<BeyMovement> hitBeys = new HashSet<BeyMovement>();

    public void Initialize(BubblegumSticker parent, float slowdown, float duration, float lifetime)
    {
        parentBubble = parent;
        slowdownAmount = slowdown;
        slowdownDuration = duration;
        bubbleLifetime = lifetime;
        hitBeys.Clear(); // Clear previous hits when reusing from pool
    }

    public void OnPoolReturn()
    {
        // Called when bubble is returned to pool
        hitBeys.Clear();
    }

    private void OnTriggerEnter(Collider collision)
    {
        BeyMovement beyMovement = collision.GetComponent<BeyMovement>();
        if (beyMovement != null && !hitBeys.Contains(beyMovement))
        {
            hitBeys.Add(beyMovement);
            parentBubble.ApplySlowdown(beyMovement);
        }
    }
}

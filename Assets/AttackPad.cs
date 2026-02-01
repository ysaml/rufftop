using UnityEngine;

public class AttackPad : MonoBehaviour
{
    // force applied toward this object's center when something enters the trigger
    public float forceAmount = 10f;
    public ForceMode forceMode = ForceMode.Impulse;
    public LayerMask affectedLayers = ~0;
    public GameObject padObject;
    // apply force toward pad center when a Rigidbody enters the trigger
    void OnTriggerEnter(Collider other)
    {
        if (((1 << other.gameObject.layer) & affectedLayers) == 0) return;

        BeyMovement beyMovement = other.GetComponent<BeyMovement>();
        if (beyMovement != null)
            beyMovement.AddSpin(forceAmount * 10f);
        
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null) return;

        Vector3 directionToCenter = transform.position - rb.position;

        Vector3 force = directionToCenter.normalized * forceAmount;
        rb.AddForce(force, forceMode);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (((1 << collision.gameObject.layer) & affectedLayers) == 0) return;

        BeyMovement beyMovement = collision.gameObject.GetComponent<BeyMovement>();
        if (beyMovement != null)
            beyMovement.AddSpin(forceAmount * 10f);
        
        Rigidbody rb = collision.rigidbody;
        if (rb == null) return;
        
        Vector3 directionToCenter = Vector3.zero - rb.position;

        Vector3 force = directionToCenter.normalized * forceAmount;
        rb.AddForce(force, forceMode);
        if (padObject != null)
        {
            // create a GoTween with a short duration and add it
            GoTween tween = new GoTween(padObject.transform, 0.15f, new GoTweenConfig().scale(new Vector3(1.5f, 0.5f, 1.5f)).setEaseType(GoEaseType.Punch));
            tween.setOnCompleteHandler((completedTween) =>
            {
                // reset the scale back to original
                var resetTween = new GoTween(padObject.transform, 0.15f, new GoTweenConfig().scale(Vector3.one).setEaseType(GoEaseType.Punch));
                Go.addTween(resetTween);
            });
            Go.addTween(tween);
        }
    }
}

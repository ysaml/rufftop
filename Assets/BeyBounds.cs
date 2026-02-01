using SmallHedge.SoundManager;
using UnityEngine;

public class BeyBounds : MonoBehaviour
{
    void OnTriggerEnter(Collider collision)
    {
        // Check if the colliding object has a beyMovement component
        BeyMovement beyMov = collision.GetComponent<BeyMovement>();
        
        if (beyMov != null && GameManager.Instance.CurrentState == GameManager.GameStates.InGame)
        {
            // Call the Die function
            beyMov.Die();
            SoundManager.PlaySound(SoundType.BeyFall, null, 0.7f);
            beyMov.SetState(BeyState.Fallen);
        }
    }
}
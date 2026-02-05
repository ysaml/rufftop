using SmallHedge.SoundManager;
using UnityEngine;

public class BeyBounds : MonoBehaviour
{
    void OnTriggerEnter(Collider collision)
    {
        // Check if the colliding object has a beyMovement component
        BeyMovement beyMov = collision.GetComponent<BeyMovement>();
        
        if (beyMov != null && beyMov.GetState() != BeyState.Fallen && GameManager.Instance.CurrentState == GameManager.GameStates.InGame)
        {
            beyMov.Die();
            SoundManager.PlaySound(SoundType.BeyFall, null, 0.7f);
            InGameLogger.Instance.LogError($"{beyMov.getBeyName} has <shake>fallen!</shake>");
            beyMov.SetState(BeyState.Fallen);
        }
    }
}
using SmallHedge.SoundManager;
using UnityEngine;

public class Dampener : MonoBehaviour
{

    void OnTriggerEnter(Collider collision)
    {
        BeyMovement bey = collision.GetComponent<BeyMovement>();

        if (bey != null && GameManager.Instance.CurrentState == GameManager.GameStates.InGame && bey.GetState() != BeyState.Fallen)
        {
            bey.Die();
            SoundManager.PlaySound(SoundType.BeyFarDeath, null, 1f);
            // add message that the bey is far away
            ToastManager.ShowToast($"{bey.getBeyName} is now in heaven!", ToastType.Error, 5f, ToastPosition.TopLeft);
            bey.SetState(BeyState.Fallen);
        }
    }
}

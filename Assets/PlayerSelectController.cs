using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerSelectController : MonoBehaviour
{
    [SerializeField] PlayerSelectUI playerInput;
    [SerializeField] BeyMovement playerBey;


    public void SetUI(PlayerSelectUI newUI)
    {
        playerInput = newUI;
        playerBey = newUI.GetMainBey();
    }

    public void OnMove(InputValue input)
    {
        if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect) {
            playerBey.OnMove(input);
            return;
        }
        playerInput.OnMove(input);
    }

    public void OnSelect(InputValue input)
    {
        if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect)
        {
            playerBey.Dash();
            return;
        }
        playerInput.OnSelect(input);
    }

    public void OnCancel(InputValue input)
    {
        if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect)
        {
            playerBey.Shield();
            return;
        }
        playerInput.OnCancel(input);
    }

    public PlayerSelectUI GetCurrentUI()
    {
        return playerInput;
    }
}

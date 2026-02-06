using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Interactions;

public class PlayerSelectController : MonoBehaviour
{
    [SerializeField] PlayerSelectUI playerInput;
    [SerializeField] BeyMovement playerBey;

    private PlayerInput playerInputComponent;
    private InputAction cancelAction;

    void Awake()
    {
        playerInputComponent = GetComponent<PlayerInput>();
        if (playerInputComponent != null)
        {
            cancelAction = playerInputComponent.actions["Cancel"];
        }
    }

    void OnEnable()
    {
        if (cancelAction != null)
        {
            cancelAction.started += OnCancelStarted;
            cancelAction.canceled += OnCancelReleased;
        }
    }

    void OnDisable()
    {
        if (cancelAction != null)
        {
            cancelAction.started -= OnCancelStarted;
            cancelAction.canceled -= OnCancelReleased;
        }
    }

    public void SetUI(PlayerSelectUI newUI)
    {
        playerInput = newUI;
        playerBey = newUI.GetMainBey();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect) {
                playerBey.OnMove(context);
            }else if(GameManager.Instance.CurrentState == GameManager.GameStates.PlayerSelect)
            {
                playerInput.OnMove(context); 
            }
        }
    }

    public void OnSelect(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect)
            {
                playerBey.Dash();
            }else if(GameManager.Instance.CurrentState == GameManager.GameStates.PlayerSelect)
            {
                playerInput.OnSelect();
            }
        }
    }

    // This handles the "performed" phase from PlayerInput events (used for in-game Shield)
    public void OnCancel(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect)
            {
                playerBey.Shield();
            }
            // PlayerSelect cancel is handled by OnCancelStarted/OnCancelReleased
        }
    }

    // Forward started phase to PlayerSelectUI for hold detection
    private void OnCancelStarted(InputAction.CallbackContext context)
    {
        if (GameManager.Instance.CurrentState == GameManager.GameStates.PlayerSelect)
        {
            playerInput.OnCancelStarted();
        }
    }

    // Forward canceled phase to PlayerSelectUI for hold detection
    private void OnCancelReleased(InputAction.CallbackContext context)
    {
        if (GameManager.Instance.CurrentState == GameManager.GameStates.PlayerSelect)
        {
            playerInput.OnCancelReleased(context.duration);
        }
    }

    public PlayerSelectUI GetCurrentUI()
    {
        return playerInput;
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Bridges PlayerInput events to MainMenuSelectUI for main menu navigation.
/// This component should be on the player prefab or added dynamically.
/// </summary>
public class MainMenuPlayerController : MonoBehaviour
{
    private MainMenuSelectUI targetUI;
    private PlayerInput playerInput;

    private InputAction moveAction;
    private InputAction selectAction;
    private InputAction cancelAction;
    void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        if (playerInput == null)
        {
            Debug.LogError("MainMenuPlayerController: PlayerInput component not found!");
        }
        moveAction = playerInput.actions["Move"];
        selectAction = playerInput.actions["Select"];
        cancelAction = playerInput.actions["Cancel"];
    }

    void OnEnable()
    {
        moveAction.performed += OnMove;
        selectAction.performed += OnSelect;
        cancelAction.performed += OnCancel;
        cancelAction.started += OnCancel;
        cancelAction.canceled += OnCancel;
    }
    void OnDisable()
    {
        moveAction.performed -= OnMove;
        selectAction.performed -= OnSelect;
        cancelAction.performed -= OnCancel;
        cancelAction.started -= OnCancel;
        cancelAction.canceled -= OnCancel;
    }
    public void SetUI(MainMenuSelectUI ui)
    {
        targetUI = ui;
        
        if (targetUI != null)
        {
        }
        else
        {
            Debug.Log($"MainMenuPlayerController: Player {playerInput?.playerIndex} unlinked from MainMenuSelectUI");
        }
    }

    public MainMenuSelectUI GetUI() => targetUI;

    #region Input Callbacks
    public void OnMove(InputAction.CallbackContext context)
    {
        if (targetUI != null && targetUI.gameObject.activeInHierarchy)
        {
            targetUI.OnMove(context);
        }
    }

    public void OnSelect(InputAction.CallbackContext context)
    {
        if (targetUI != null && targetUI.gameObject.activeInHierarchy)
        {
            Debug.Log($"MainMenuPlayerController: Player {playerInput.playerIndex} performed Select");
            targetUI.OnSelect(context);
        }
    }

    public void OnCancel(InputAction.CallbackContext context)
    {
        if (targetUI != null && targetUI.gameObject.activeInHierarchy)
        {
            Debug.Log($"MainMenuPlayerController: Player {playerInput.playerIndex} performed Cancel");
            targetUI.OnCancel(context);
        }
    }
    #endregion
}

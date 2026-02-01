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

    void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        if (playerInput == null)
        {
            Debug.LogError("MainMenuPlayerController: PlayerInput component not found!");
        }
    }

    public void SetUI(MainMenuSelectUI ui)
    {
        targetUI = ui;
        
        if (targetUI != null)
        {
            Debug.Log($"MainMenuPlayerController: Player {playerInput?.playerIndex} linked to MainMenuSelectUI");
        }
        else
        {
            Debug.Log($"MainMenuPlayerController: Player {playerInput?.playerIndex} unlinked from MainMenuSelectUI");
        }
    }

    public MainMenuSelectUI GetUI() => targetUI;

    #region Input Callbacks
    public void OnMove(InputValue input)
    {
        if (targetUI != null && targetUI.gameObject.activeInHierarchy)
        {
            targetUI.OnMove(input);
        }
    }

    public void OnSelect(InputValue input)
    {
        if (targetUI != null && targetUI.gameObject.activeInHierarchy)
        {
            targetUI.OnSelect(input);
        }
    }

    public void OnCancel(InputValue input)
    {
        if (targetUI != null && targetUI.gameObject.activeInHierarchy)
        {
            targetUI.OnCancel(input);
        }
    }
    #endregion
}

using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles input for spectator/free camera mode
/// Works with Unity's new Input System
/// </summary>
public class SpectatorCameraInput : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AdvancedCameraController cameraController;
    
    [Header("Input Settings")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference lookAction;
    [SerializeField] private InputActionReference toggleSpectatorAction;
    [SerializeField] private InputActionReference speedBoostAction;
    
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float boostMultiplier = 2.5f;
    [SerializeField] private float lookSensitivity = 2f;
    
    [Header("Keyboard Fallback")]
    [SerializeField] private bool useKeyboardFallback = true;
    [SerializeField] private KeyCode toggleKey = KeyCode.F1;
    [SerializeField] private KeyCode boostKey = KeyCode.LeftShift;
    
    private bool isSpectatorActive = false;
    private Vector2 moveInput;
    private Vector2 lookInput;
    private bool isBoosting;
    
    void Start()
    {
        if (cameraController == null)
            cameraController = AdvancedCameraController.Instance;
        
        SetupInputActions();
    }
    
    void SetupInputActions()
    {
        if (moveAction != null && moveAction.action != null)
        {
            moveAction.action.Enable();
            moveAction.action.performed += ctx => moveInput = ctx.ReadValue<Vector2>();
            moveAction.action.canceled += ctx => moveInput = Vector2.zero;
        }
        
        if (lookAction != null && lookAction.action != null)
        {
            lookAction.action.Enable();
            lookAction.action.performed += ctx => lookInput = ctx.ReadValue<Vector2>();
            lookAction.action.canceled += ctx => lookInput = Vector2.zero;
        }
        
        if (toggleSpectatorAction != null && toggleSpectatorAction.action != null)
        {
            toggleSpectatorAction.action.Enable();
            toggleSpectatorAction.action.performed += ctx => ToggleSpectatorMode();
        }
        
        if (speedBoostAction != null && speedBoostAction.action != null)
        {
            speedBoostAction.action.Enable();
            speedBoostAction.action.performed += ctx => isBoosting = true;
            speedBoostAction.action.canceled += ctx => isBoosting = false;
        }
    }
    
    void Update()
    {
        if (useKeyboardFallback)
        {
            HandleKeyboardFallback();
        }
        
        if (isSpectatorActive && cameraController != null)
        {
            UpdateSpectatorCamera();
        }
    }
    
    void HandleKeyboardFallback()
    {
        // Toggle
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleSpectatorMode();
        }
        
        // Boost
        isBoosting = Input.GetKey(boostKey);
        
        // Movement (WASD + QE for up/down)
        if (isSpectatorActive)
        {
            moveInput = Vector2.zero;
            if (Input.GetKey(KeyCode.W)) moveInput.y += 1f;
            if (Input.GetKey(KeyCode.S)) moveInput.y -= 1f;
            if (Input.GetKey(KeyCode.A)) moveInput.x -= 1f;
            if (Input.GetKey(KeyCode.D)) moveInput.x += 1f;
            
            // Mouse look when right-clicked
            if (Input.GetMouseButton(1))
            {
                lookInput = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
            }
            else
            {
                lookInput = Vector2.zero;
            }
        }
    }
    
    void UpdateSpectatorCamera()
    {
        float speed = moveSpeed * (isBoosting ? boostMultiplier : 1f);
        
        // Calculate movement
        Vector3 movement = new Vector3(moveInput.x, 0f, moveInput.y) * speed;
        
        // Add vertical movement with Q/E
        if (Input.GetKey(KeyCode.E)) movement.y += speed;
        if (Input.GetKey(KeyCode.Q)) movement.y -= speed;
        
        // Apply look sensitivity
        Vector2 look = lookInput * lookSensitivity;
        
        cameraController.UpdateSpectatorInput(movement, look);
    }
    
    public void ToggleSpectatorMode()
    {
        if (cameraController == null) return;
        
        isSpectatorActive = !isSpectatorActive;
        
        if (isSpectatorActive)
        {
            cameraController.EnterSpectatorMode();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            cameraController.ExitSpectatorMode();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
    
    public void EnterSpectatorMode()
    {
        isSpectatorActive = true;
        cameraController?.EnterSpectatorMode();
    }
    
    public void ExitSpectatorMode()
    {
        isSpectatorActive = false;
        cameraController?.ExitSpectatorMode();
    }
    
    void OnDisable()
    {
        if (moveAction?.action != null) moveAction.action.Disable();
        if (lookAction?.action != null) lookAction.action.Disable();
        if (toggleSpectatorAction?.action != null) toggleSpectatorAction.action.Disable();
        if (speedBoostAction?.action != null) speedBoostAction.action.Disable();
    }
}

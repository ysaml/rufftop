// ToastBox.cs - Toast UI component for display configuration
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Component that manages individual toast UI elements.
/// Attach this to a toast prefab for better control and robustness.
/// </summary>
public class ToastBox : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textComponent;
    [SerializeField] private Image backgroundComponent;
    [SerializeField] private Vector2 boxSize = new Vector2(360, 60);
    [SerializeField] private bool debugLogging = false;

    private bool _isInitialized = false;

    private void OnEnable()
    {
        if (!_isInitialized)
        {
            Initialize();
        }
    }

    private void Start()
    {
        if (!_isInitialized)
        {
            Initialize();
        }
    }

    private void Initialize()
    {
        if (_isInitialized)
            return;

        try
        {
            // Find text component if not assigned
            if (textComponent == null)
            {
                var textTransform = transform.Find("Text");
                if (textTransform != null)
                {
                    textComponent = textTransform.GetComponent<TextMeshProUGUI>();
                }
            }

            // Find background component if not assigned
            if (backgroundComponent == null)
            {
                var bgTransform = transform.Find("BG");
                if (bgTransform != null)
                {
                    backgroundComponent = bgTransform.GetComponent<Image>();
                }
            }

            // Validate components
            if (textComponent == null)
                Debug.LogWarning("[ToastBox] TextMeshProUGUI component not found on 'Text' child", gameObject);
            if (backgroundComponent == null)
                Debug.LogWarning("[ToastBox] Image component not found on 'BG' child", gameObject);

            _isInitialized = true;

            if (debugLogging)
                Debug.Log("[ToastBox] Initialization complete");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastBox] Initialization failed: {ex.Message}\n{ex.StackTrace}");
        }
    }

    /// <summary>
    /// Set the message text for this toast.
    /// </summary>
    public void SetMessage(string message)
    {
        try
        {
            if (!_isInitialized)
                Initialize();

            if (textComponent != null)
            {
                textComponent.text = string.IsNullOrEmpty(message) ? "" : message;
            }
            else
            {
                Debug.LogWarning("[ToastBox] TextMeshProUGUI component is null, cannot set message", gameObject);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastBox] SetMessage() error: {ex.Message}", gameObject);
        }
    }

    /// <summary>
    /// Set the toast type/style based on the ToastType enum.
    /// </summary>
    public void SetType(ToastType type)
    {
        try
        {
            if (!_isInitialized)
                Initialize();

            if (backgroundComponent != null)
            {
                backgroundComponent.color = GetColorForType(type);
            }
            else
            {
                Debug.LogWarning("[ToastBox] Image component is null, cannot set type color", gameObject);
            }

            if (debugLogging)
                Debug.Log($"[ToastBox] Set type to: {type}", gameObject);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastBox] SetType() error: {ex.Message}", gameObject);
        }
    }

    /// <summary>
    /// Get the configured size of this toast box.
    /// </summary>
    public Vector2 GetSize()
    {
        return boxSize;
    }

    /// <summary>
    /// Set a custom size for this toast box.
    /// </summary>
    public void SetSize(Vector2 newSize)
    {
        try
        {
            boxSize = newSize;
            var rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.sizeDelta = newSize;
            }

            if (debugLogging)
                Debug.Log($"[ToastBox] Size set to: {newSize}", gameObject);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastBox] SetSize() error: {ex.Message}", gameObject);
        }
    }

    /// <summary>
    /// Get the text component for direct manipulation if needed.
    /// </summary>
    public TextMeshProUGUI GetTextComponent()
    {
        if (!_isInitialized)
            Initialize();
        return textComponent;
    }

    /// <summary>
    /// Get the background image component for direct manipulation if needed.
    /// </summary>
    public Image GetBackgroundComponent()
    {
        if (!_isInitialized)
            Initialize();
        return backgroundComponent;
    }

    private Color GetColorForType(ToastType type)
    {
        return type switch
        {
            ToastType.Success => new Color(0.20f, 0.72f, 0.33f),     // Green
            ToastType.Warning => new Color(0.95f, 0.74f, 0.18f),     // Yellow
            ToastType.Error => new Color(0.86f, 0.24f, 0.21f),       // Red
            ToastType.Info => new Color(0.12f, 0.46f, 0.82f),        // Blue
            _ => new Color(0.12f, 0.46f, 0.82f)                      // Default: Blue
        };
    }

    private void OnValidate()
    {
        // Validate size in editor
        if (boxSize.x < 10f || boxSize.y < 10f)
        {
            boxSize = new Vector2(Mathf.Max(10f, boxSize.x), Mathf.Max(10f, boxSize.y));
        }
    }
}
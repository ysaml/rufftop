using UnityEngine;
using TMPro;
using System.Collections;
using System.Text;

/// <summary>
/// ScrollingTextController provides a sophisticated, seamless text scrolling system
/// with customizable styling, borders, and type-based configurations.
/// </summary>
public class ScrollingTextController : MonoBehaviour
{
    #region Enums

    /// <summary>
    /// Predefined text types with associated styling
    /// </summary>
    public enum TextType
    {
        Info,
        Warning,
        Error,
        Winner,
        Tips,
        Success,
        Custom
    }

    /// <summary>
    /// Border styles for visual distinction
    /// </summary>
    public enum BorderStyle
    {
        None,
        Simple,
        Rounded,
        Glowing
    }

    /// <summary>
    /// Scrolling animation modes
    /// </summary>
    public enum ScrollMode
    {
        Seamless,
        TypeWriter,
        Fade
    }

    #endregion

    #region Classes

    /// <summary>
    /// Configuration options for scrolling text behavior
    /// </summary>
    [System.Serializable]
    public class ScrollOptions
    {
        [Header("Scrolling Behavior")]
        [Range(0.5f, 10f)]
        public float scrollSpeed = 2f;

        [Range(0f, 5f)]
        public float pauseDuration = 1f;

        public bool seamlessLoop = true;
        public bool autoHide = false;

        [Range(0.1f, 5f)]
        public float autoHideDuration = 3f;
    }

    /// <summary>
    /// Visual styling configuration for different text types
    /// </summary>
    [System.Serializable]
    public class TextStyle
    {
        [Header("Colors")]
        public Color textColor = Color.white;
        public Color backgroundColor = Color.clear;

        [Header("Border")]
        public BorderStyle borderStyle = BorderStyle.Simple;

        [Range(0f, 1f)]
        public float borderWidth = 0.1f;
        public Color borderColor = Color.white;

        [Header("Font")]
        [Range(8, 80)]
        public int fontSize = 32;

        public FontStyles fontStyle = FontStyles.Normal;
    }

    #endregion

    #region Inspector Fields

    [Header("Components")]
    [SerializeField] private TextMeshProUGUI displayText;
    [SerializeField] private UnityEngine.UI.Image backgroundImage; // Optional background image

    [Header("Configuration")]
    [SerializeField] private ScrollOptions scrollOptions = new ScrollOptions();

    [Header("Text Type Styles")]
    [SerializeField] private TextStyle infoStyle = new TextStyle();
    [SerializeField] private TextStyle warningStyle = new TextStyle();
    [SerializeField] private TextStyle errorStyle = new TextStyle();
    [SerializeField] private TextStyle winnerStyle = new TextStyle();
    [SerializeField] private TextStyle tipsStyle = new TextStyle();
    [SerializeField] private TextStyle successStyle = new TextStyle();
    [SerializeField] private TextStyle customStyle = new TextStyle();

    #endregion

    #region Private Fields

    private string fullText = "";
    private string displayContent = "";
    private Coroutine scrollCoroutine;
    private Coroutine autoHideCoroutine;
    private TextType currentType = TextType.Info;
    private bool isScrolling = false;
    private char[] scrambleChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%^&*()".ToCharArray();
    private StringBuilder stringBuilder = new StringBuilder(256);

    #endregion

    #region Lifecycle

    private void Start()
    {
        ValidateComponents();
        InitializeTypeStyles();
    }

    private void OnDestroy()
    {
        StopAllScrolling();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Sets text with default Info type and begins scrolling
    /// </summary>
    public void SetText(string text)
    {
        SetText(text, TextType.Info);
    }

    /// <summary>
    /// Sets text with specified type and begins scrolling
    /// </summary>
    public void SetText(string text, TextType type)
    {
        SetText(text, type, scrollOptions);
    }

    /// <summary>
    /// Sets text with custom scroll options
    /// </summary>
    public void SetText(string text, TextType type, ScrollOptions options)
    {
        if (string.IsNullOrEmpty(text))
        {
            Debug.LogWarning("ScrollingTextController: Attempted to set empty text");
            return;
        }

        StopAllScrolling();

        fullText = text;
        currentType = type;
        scrollOptions = options ?? scrollOptions;

        ApplyTypeStyle(type);
        StartScrolling();
    }

    /// <summary>
    /// Clears the displayed text immediately
    /// </summary>
    public void Clear()
    {
        StopAllScrolling();
        fullText = "";
        displayContent = "";
        if (displayText != null)
            displayText.text = "";
        isScrolling = false;
    }

    /// <summary>
    /// Stops scrolling without clearing the text
    /// </summary>
    public void Pause()
    {
        StopAllScrolling();
        isScrolling = false;
    }

    /// <summary>
    /// Resumes scrolling from current position
    /// </summary>
    public void Resume()
    {
        if (!isScrolling && !string.IsNullOrEmpty(fullText))
        {
            StartScrolling();
        }
    }

    /// <summary>
    /// Checks if text is currently scrolling
    /// </summary>
    public bool IsScrolling => isScrolling;

    /// <summary>
    /// Gets the current displayed text
    /// </summary>
    public string GetDisplayedText => displayContent;

    /// <summary>
    /// Gets the full text being scrolled
    /// </summary>
    public string GetFullText => fullText;

    #endregion

    #region Private Methods

    private void ValidateComponents()
    {
        if (displayText == null)
        {
            displayText = GetComponent<TextMeshProUGUI>();
            if (displayText == null)
            {
                Debug.LogError("ScrollingTextController: No TextMeshProUGUI component found!");
            }
        }
    }

    private void InitializeTypeStyles()
    {
        // Set default styles for each type
        infoStyle.textColor = Color.white;
        infoStyle.fontSize = 32;
        infoStyle.backgroundColor = Color.clear;

        warningStyle.textColor = Color.yellow;
        warningStyle.borderColor = Color.yellow;
        warningStyle.fontSize = 32;
        warningStyle.backgroundColor = new Color(1f, 1f, 0f, 0.1f);

        errorStyle.textColor = Color.red;
        errorStyle.borderColor = Color.red;
        errorStyle.fontSize = 36;
        errorStyle.fontStyle = FontStyles.Bold;
        errorStyle.backgroundColor = new Color(1f, 0f, 0f, 0.1f);

        winnerStyle.textColor = new Color(0, 1, 0.2f);
        winnerStyle.borderColor = Color.green;
        winnerStyle.borderStyle = BorderStyle.Glowing;
        winnerStyle.borderWidth = 0.15f;
        winnerStyle.fontSize = 40;
        winnerStyle.fontStyle = FontStyles.Bold;
        winnerStyle.backgroundColor = new Color(0f, 1f, 0f, 0.1f);

        tipsStyle.textColor = new Color(0.5f, 0.8f, 1f);
        tipsStyle.fontSize = 28;
        tipsStyle.backgroundColor = new Color(0.5f, 0.8f, 1f, 0.1f);

        successStyle.textColor = Color.green;
        successStyle.borderStyle = BorderStyle.Rounded;
        successStyle.fontSize = 32;
        successStyle.backgroundColor = new Color(0f, 1f, 0f, 0.1f);

        customStyle.textColor = Color.white;
        customStyle.fontSize = 32;
        customStyle.backgroundColor = Color.clear;
    }

    private void ApplyTypeStyle(TextType type)
    {
        TextStyle style = GetStyleForType(type);

        if (displayText != null)
        {
            displayText.color = style.textColor;
            displayText.fontSize = style.fontSize;
            displayText.fontStyle = style.fontStyle;
        }

        ApplyBorderStyle(style);
        ApplyBackgroundStyle(style);
    }

    private TextStyle GetStyleForType(TextType type)
    {
        return type switch
        {
            TextType.Info => infoStyle,
            TextType.Warning => warningStyle,
            TextType.Error => errorStyle,
            TextType.Winner => winnerStyle,
            TextType.Tips => tipsStyle,
            TextType.Success => successStyle,
            TextType.Custom => customStyle,
            _ => infoStyle
        };
    }

    private void ApplyBorderStyle(TextStyle style)
    {
        if (displayText == null)
            return;

        displayText.outlineWidth = 0f;

        switch (style.borderStyle)
        {
            case BorderStyle.None:
                displayText.outlineWidth = 0f;
                break;

            case BorderStyle.Simple:
                displayText.outlineWidth = style.borderWidth;
                displayText.outlineColor = style.borderColor;
                break;

            case BorderStyle.Rounded:
                displayText.outlineWidth = style.borderWidth * 0.5f;
                displayText.outlineColor = style.borderColor;
                break;

            case BorderStyle.Glowing:
                displayText.outlineWidth = style.borderWidth * 1.5f;
                displayText.outlineColor = style.borderColor;
                break;
        }
    }

    private void ApplyBackgroundStyle(TextStyle style)
    {
        if (backgroundImage != null && style.backgroundColor != Color.clear)
        {
            backgroundImage.color = style.backgroundColor;
            backgroundImage.gameObject.SetActive(true);
        }
        else if (backgroundImage != null)
        {
            backgroundImage.gameObject.SetActive(false);
        }
    }

    private void StartScrolling()
    {
        if (displayText == null)
        {
            Debug.LogError("ScrollingTextController: Display text component not assigned");
            return;
        }

        isScrolling = true;
        scrollCoroutine = StartCoroutine(ScrollTextCoroutine());

        if (scrollOptions.autoHide)
        {
            autoHideCoroutine = StartCoroutine(AutoHideCoroutine());
        }
    }

    private IEnumerator ScrollTextCoroutine()
    {
        while (isScrolling && !string.IsNullOrEmpty(fullText))
        {
            yield return StartCoroutine(SimpleScrollCoroutine());

            if (!scrollOptions.seamlessLoop)
                break;

            // Pause between loops
            yield return new WaitForSeconds(scrollOptions.pauseDuration);
        }
    }

    private IEnumerator SimpleScrollCoroutine()
    {
        // Set the full text
        displayText.text = fullText;
        
        // Get the RectTransform boundaries
        RectTransform textRect = displayText.rectTransform;
        float containerWidth = textRect.rect.width;
        float textWidth = displayText.preferredWidth;
        
        // Calculate start and end positions
        float startX = containerWidth; // Start from right edge
        float endX = -textWidth; // End when text fully exits left
        
        // Calculate scroll distance and duration
        float scrollDistance = startX - endX;
        float scrollDuration = scrollDistance / (scrollOptions.scrollSpeed * 100f);
        
        float elapsedTime = 0f;
        Vector3 originalPosition = textRect.localPosition;
        
        while (elapsedTime < scrollDuration && isScrolling)
        {
            float progress = elapsedTime / scrollDuration;
            float currentX = Mathf.Lerp(startX, endX, progress);
            
            textRect.localPosition = new Vector3(currentX, originalPosition.y, originalPosition.z);
            
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        
        // Reset position
        textRect.localPosition = originalPosition;
    }

    private IEnumerator AutoHideCoroutine()
    {
        yield return new WaitForSeconds(scrollOptions.autoHideDuration);
        if (isScrolling)
        {
            Clear();
        }
    }

    private void StopAllScrolling()
    {
        isScrolling = false;

        if (scrollCoroutine != null)
        {
            StopCoroutine(scrollCoroutine);
            scrollCoroutine = null;
        }

        if (autoHideCoroutine != null)
        {
            StopCoroutine(autoHideCoroutine);
            autoHideCoroutine = null;
        }
    }

    #endregion
}

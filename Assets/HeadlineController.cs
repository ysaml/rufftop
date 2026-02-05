using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System;

public class HeadlineController : MonoBehaviour
{
    #region Enums
    [System.Serializable]
    public enum TextEffect
    {
        None,
        Shake,
        BobUpDown,
        Pulse,
        Rainbow
    }

    [System.Serializable]
    public enum BackgroundEffect
    {
        None,
        Shake,
        Flash,
        ColorPulse
    }

    [System.Serializable]
    public enum DisplayStyle
    {
        Single,        // Show entire text at once
        Sequential,    // Show text parts sequentially
        Typewriter     // Typewriter effect
    }
    #endregion

    #region Serialized Fields
    [Header("Text Components")]
    [SerializeField] private TextMeshProUGUI headlineText;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image backgroundImage;
    
    [Header("Display Settings")]
    [SerializeField] private DisplayStyle displayStyle = DisplayStyle.Sequential;
    [SerializeField] private int maxCharactersPerLine = 50;
    [SerializeField] private float displayDuration = 2f;
    [SerializeField] private float fadeInDuration = 0.5f;
    [SerializeField] private float fadeOutDuration = 0.5f;
    [SerializeField] private float sequentialDelay = 0.3f;
    
    [Header("Text Effects")]
    [SerializeField] private TextEffect textEffect = TextEffect.None;
    [SerializeField] private float textEffectIntensity = 1f;
    [SerializeField] private float textEffectSpeed = 2f;
    
    [Header("Background Effects")]
    [SerializeField] private BackgroundEffect backgroundEffect = BackgroundEffect.None;
    [SerializeField] private float backgroundEffectIntensity = 1f;
    [SerializeField] private Color[] backgroundFlashColors = { Color.white, Color.yellow, Color.cyan };
    
    [Header("Winner Display Settings")]
    [SerializeField] private Color winnerTextColor = Color.gold;
    [SerializeField] private Color tipTextColor = Color.white;
    [SerializeField] private float winnerScaleMultiplier = 1.2f;
    
    [Header("Cycling Options")]
    [SerializeField] private bool enableInfiniteCycle = false;
    [SerializeField] private float cycleRestDuration = 1f;
    
    [Header("Alert System")]
    [SerializeField] private bool alertsCanInterrupt = true;
    [SerializeField] private Color alertTextColor = Color.red;
    [SerializeField] private float alertScaleMultiplier = 1.3f;
    [SerializeField] private TextEffect defaultAlertTextEffect = TextEffect.Shake;
    [SerializeField] private BackgroundEffect defaultAlertBackgroundEffect = BackgroundEffect.Flash;
    
    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip winnerSound;
    [SerializeField] private AudioClip tipSound;
    [SerializeField] private AudioClip typewriterSound;
    #endregion

    #region Private Fields
    private Vector3 originalTextPosition;
    private Vector3 originalBackgroundPosition;
    private Vector3 originalTextScale;
    private Color originalBackgroundColor;
    private Color originalTextColor;
    
    private Coroutine displayCoroutine;
    private Coroutine textEffectCoroutine;
    private Coroutine backgroundEffectCoroutine;
    
    private bool isDisplaying = false;
    private bool isInfiniteCycling = false;
    private bool isShowingAlert = false;
    private List<string> currentTextSequence = new List<string>();
    private int currentSequenceIndex = 0;
    
    // Main cycle state storage for resuming after alerts
    private List<string> storedMainSequence = new List<string>();
    private int storedSequenceIndex = 0;
    private TextEffect storedTextEffect;
    private BackgroundEffect storedBackgroundEffect;
    private Color storedTextColor;
    private float storedScaleMultiplier;
    private bool wasInfiniteCycling = false;
    
    // Effect tracking
    private float shakeTimer = 0f;
    private float bobTimer = 0f;
    private float pulseTimer = 0f;
    private float rainbowTimer = 0f;
    private float backgroundEffectTimer = 0f;
    #endregion

    #region Properties
    public bool IsDisplaying => isDisplaying;
    public bool IsInfiniteCycling => isInfiniteCycling;
    public bool IsShowingAlert => isShowingAlert;
    public float TotalDisplayTime => 
        (fadeInDuration + displayDuration + fadeOutDuration) * 
        (displayStyle == DisplayStyle.Sequential ? currentTextSequence.Count : 1);
    #endregion

    #region Unity Lifecycle
    void Start()
    {
        Initialize();
    }

    void Update()
    {
        UpdateEffects();
    }

    void OnDestroy()
    {
        StopAllEffects();
    }
    #endregion

    #region Initialization
    private void Initialize()
    {
        // Store original values
        if (headlineText != null)
        {
            originalTextPosition = headlineText.transform.localPosition;
            originalTextScale = headlineText.transform.localScale;
            originalTextColor = headlineText.color;
        }

        if (backgroundImage != null)
        {
            originalBackgroundPosition = backgroundImage.transform.localPosition;
            originalBackgroundColor = backgroundImage.color;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        // Validate components
        if (headlineText == null)
        {
            Debug.LogWarning("HeadlineController: headlineText is not assigned!");
        }

        if (canvasGroup == null)
        {
            Debug.LogWarning("HeadlineController: canvasGroup is not assigned!");
        }
    }
    #endregion

    #region Public API
    /// <summary>
    /// Display a winner announcement with special effects
    /// </summary>
    public void ShowWinner(string winnerName, Action onComplete = null)
    {
        string winnerText = $"{winnerName}";
        ShowText(winnerText, TextEffect.Pulse, BackgroundEffect.Flash, winnerTextColor, winnerScaleMultiplier, onComplete);
        
        PlaySound(winnerSound);
    }

    /// <summary>
    /// Display a general tip or information
    /// </summary>
    public void ShowTip(string tipText, Action onComplete = null)
    {
        ShowText(tipText, TextEffect.BobUpDown, BackgroundEffect.None, tipTextColor, 1f, onComplete);
        
        PlaySound(tipSound);
    }

    /// <summary>
    /// Display custom text with specified effects
    /// </summary>
    public void ShowText(string text, TextEffect textFx = TextEffect.None, 
                        BackgroundEffect bgFx = BackgroundEffect.None, 
                        Color? textColor = null, float scaleMultiplier = 1f, 
                        Action onComplete = null)
    {
        if (string.IsNullOrEmpty(text))
        {
            Debug.LogWarning("HeadlineController: Attempted to show empty text");
            onComplete?.Invoke();
            return;
        }

        // Stop any ongoing display
        StopDisplay();

        // Setup for display
        textEffect = textFx;
        backgroundEffect = bgFx;
        
        if (textColor.HasValue && headlineText != null)
        {
            headlineText.color = textColor.Value;
        }

        if (headlineText != null)
        {
            headlineText.transform.localScale = originalTextScale * scaleMultiplier;
        }

        // Process text and start display
        currentTextSequence = ProcessText(text);
        displayCoroutine = StartCoroutine(DisplaySequence(onComplete));
    }

    /// <summary>
    /// Show text with typewriter effect
    /// </summary>
    public void ShowTextTypewriter(string text, float charactersPerSecond = 20f, Action onComplete = null)
    {
        if (string.IsNullOrEmpty(text)) 
        {
            onComplete?.Invoke();
            return;
        }

        StopDisplay();
        displayCoroutine = StartCoroutine(TypewriterEffect(text, charactersPerSecond, onComplete));
    }

    /// <summary>
    /// Immediately hide the current display
    /// </summary>
    public void Hide()
    {
        StopDisplay();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }
        ResetToOriginal();
    }

    /// <summary>
    /// Set display style for future text displays
    /// </summary>
    public void SetDisplayStyle(DisplayStyle style)
    {
        displayStyle = style;
    }

    /// <summary>
    /// Set timing parameters
    /// </summary>
    public void SetTiming(float fadeIn, float display, float fadeOut, float seqDelay = 0.3f)
    {
        fadeInDuration = Mathf.Max(0.1f, fadeIn);
        displayDuration = Mathf.Max(0.5f, display);
        fadeOutDuration = Mathf.Max(0.1f, fadeOut);
        sequentialDelay = Mathf.Max(0f, seqDelay);
    }

    /// <summary>
    /// Check if controller is currently displaying text
    /// </summary>
    public bool IsBusy()
    {
        return isDisplaying;
    }
    
    /// <summary>
    /// Start infinite cycling of the current text sequence
    /// </summary>
    public void StartInfiniteCycle()
    {
        enableInfiniteCycle = true;
        if (isDisplaying && !isInfiniteCycling)
        {
            // Restart current display with cycling enabled
            var tempSequence = new List<string>(currentTextSequence);
            StopDisplay();
            currentTextSequence = tempSequence;
            displayCoroutine = StartCoroutine(DisplaySequence(null));
        }
    }
    
    /// <summary>
    /// Stop infinite cycling (current sequence will finish normally)
    /// </summary>
    public void StopInfiniteCycle()
    {
        enableInfiniteCycle = false;
        isInfiniteCycling = false;
    }
    
    /// <summary>
    /// Show text with infinite cycling option
    /// </summary>
    public void ShowTextInfiniteCycle(string text, TextEffect textFx = TextEffect.None, 
                                    BackgroundEffect bgFx = BackgroundEffect.None, 
                                    Color? textColor = null, float scaleMultiplier = 1f)
    {
        enableInfiniteCycle = true;
        ShowText(text, textFx, bgFx, textColor, scaleMultiplier, null);
    }
    
    /// <summary>
    /// Set the rest duration between cycles
    /// </summary>
    public void SetCycleRestDuration(float duration)
    {
        cycleRestDuration = Mathf.Max(0f, duration);
    }
    
    /// <summary>
    /// Show an alert that interrupts the current cycle and resumes afterward
    /// </summary>
    public void ShowAlert(string alertText, float alertDuration = 3f, Action onComplete = null)
    {
        ShowAlert(alertText, defaultAlertTextEffect, defaultAlertBackgroundEffect, 
                 alertTextColor, alertScaleMultiplier, alertDuration, onComplete);
    }
    
    /// <summary>
    /// Show an alert with custom effects that interrupts the current cycle
    /// </summary>
    public void ShowAlert(string alertText, TextEffect textFx, BackgroundEffect bgFx, 
                         Color? textColor = null, float scaleMultiplier = 1.3f, 
                         float alertDuration = 3f, Action onComplete = null)
    {
        if (string.IsNullOrEmpty(alertText) || !alertsCanInterrupt)
        {
            onComplete?.Invoke();
            return;
        }
        
        // Store current state if we're interrupting a cycle
        StoreCurrentCycleState();
        
        // Stop current display
        StopDisplay();
        
        // Show alert
        isShowingAlert = true;
        textEffect = textFx;
        backgroundEffect = bgFx;
        
        if (textColor.HasValue && headlineText != null)
        {
            headlineText.color = textColor.Value;
        }
        
        if (headlineText != null)
        {
            headlineText.transform.localScale = originalTextScale * scaleMultiplier;
        }
        
        // Process alert text and start display
        currentTextSequence = ProcessText(alertText);
        displayCoroutine = StartCoroutine(DisplayAlert(alertDuration, onComplete));
    }
    
    /// <summary>
    /// Enable or disable alert interruptions
    /// </summary>
    public void SetAlertInterruptEnabled(bool enabled)
    {
        alertsCanInterrupt = enabled;
    }
    
    /// <summary>
    /// Check if there's a stored main cycle that can be resumed
    /// </summary>
    public bool CanResumeMainCycle()
    {
        return storedMainSequence.Count > 0;
    }
    
    /// <summary>
    /// Manually resume the stored main cycle
    /// </summary>
    public void ResumeMainCycle()
    {
        if (CanResumeMainCycle() && !isDisplaying)
        {
            RestoreAndResumeMainCycle();
        }
    }
    #endregion
    
    #region Alert System
    private void StoreCurrentCycleState()
    {
        if (isDisplaying && !isShowingAlert)
        {
            // Store the current sequence and state
            storedMainSequence = new List<string>(currentTextSequence);
            storedSequenceIndex = currentSequenceIndex;
            storedTextEffect = textEffect;
            storedBackgroundEffect = backgroundEffect;
            storedTextColor = headlineText != null ? headlineText.color : originalTextColor;
            storedScaleMultiplier = headlineText != null ? 
                headlineText.transform.localScale.x / originalTextScale.x : 1f;
            wasInfiniteCycling = isInfiniteCycling;
        }
    }
    
    private void RestoreAndResumeMainCycle()
    {
        if (storedMainSequence.Count == 0) return;
        
        // Restore previous state
        currentTextSequence = new List<string>(storedMainSequence);
        currentSequenceIndex = storedSequenceIndex;
        textEffect = storedTextEffect;
        backgroundEffect = storedBackgroundEffect;
        
        if (headlineText != null)
        {
            headlineText.color = storedTextColor;
            headlineText.transform.localScale = originalTextScale * storedScaleMultiplier;
        }
        
        // Resume infinite cycling if it was active
        enableInfiniteCycle = wasInfiniteCycling;
        isInfiniteCycling = wasInfiniteCycling;
        
        // Clear stored state
        ClearStoredCycleState();
        
        // Resume display
        displayCoroutine = StartCoroutine(DisplaySequence(null));
    }
    
    private void ClearStoredCycleState()
    {
        storedMainSequence.Clear();
        storedSequenceIndex = 0;
        wasInfiniteCycling = false;
    }
    
    private IEnumerator DisplayAlert(float alertDuration, Action onComplete)
    {
        isDisplaying = true;
        
        // Start background effects
        StartBackgroundEffect();
        
        // Display alert (single display mode for urgency)
        string fullAlertText = string.Join(" ", currentTextSequence);
        yield return StartCoroutine(DisplaySingleAlert(fullAlertText, alertDuration));
        
        StopAllEffects();
        ResetToOriginal();
        
        isDisplaying = false;
        isShowingAlert = false;
        
        onComplete?.Invoke();
        
        // Auto-resume main cycle if there was one stored
        if (CanResumeMainCycle())
        {
            yield return new WaitForSeconds(0.2f); // Brief pause before resuming
            RestoreAndResumeMainCycle();
        }
    }
    
    private IEnumerator DisplaySingleAlert(string alertText, float alertDuration)
    {
        if (headlineText != null)
        {
            headlineText.text = alertText;
        }
        
        // Start text effects
        StartTextEffect();
        
        // Fade in
        yield return StartCoroutine(FadeCanvasGroup(0f, 1f, fadeInDuration));
        
        // Display for specified alert duration
        yield return new WaitForSeconds(alertDuration);
        
        // Fade out
        yield return StartCoroutine(FadeCanvasGroup(1f, 0f, fadeOutDuration));
        
        StopTextEffect();
    }
    #endregion

    #region Text Processing
    private List<string> ProcessText(string inputText)
    {
        List<string> result = new List<string>();

        if (displayStyle == DisplayStyle.Single || inputText.Length <= maxCharactersPerLine)
        {
            result.Add(inputText);
            return result;
        }

        // Split long text into manageable chunks
        string[] sentences = inputText.Split(new char[] { '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);
        
        string currentChunk = "";
        foreach (string sentence in sentences)
        {
            string trimmed = sentence.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;

            // Add punctuation back
            if (!trimmed.EndsWith(".") && !trimmed.EndsWith("!") && !trimmed.EndsWith("?"))
            {
                trimmed += ".";
            }

            if (currentChunk.Length + trimmed.Length + 1 <= maxCharactersPerLine)
            {
                if (!string.IsNullOrEmpty(currentChunk))
                    currentChunk += " ";
                currentChunk += trimmed;
            }
            else
            {
                if (!string.IsNullOrEmpty(currentChunk))
                {
                    result.Add(currentChunk);
                }
                currentChunk = trimmed;
            }
        }

        if (!string.IsNullOrEmpty(currentChunk))
        {
            result.Add(currentChunk);
        }

        // If no sentences found, split by words
        if (result.Count == 0)
        {
            string[] words = inputText.Split(' ');
            currentChunk = "";
            
            foreach (string word in words)
            {
                if (currentChunk.Length + word.Length + 1 <= maxCharactersPerLine)
                {
                    if (!string.IsNullOrEmpty(currentChunk))
                        currentChunk += " ";
                    currentChunk += word;
                }
                else
                {
                    if (!string.IsNullOrEmpty(currentChunk))
                    {
                        result.Add(currentChunk);
                    }
                    currentChunk = word;
                }
            }

            if (!string.IsNullOrEmpty(currentChunk))
            {
                result.Add(currentChunk);
            }
        }

        return result.Count > 0 ? result : new List<string> { inputText };
    }
    #endregion

    #region Display Coroutines
    private IEnumerator DisplaySequence(Action onComplete)
    {
        isDisplaying = true;
        isInfiniteCycling = enableInfiniteCycle;
        currentSequenceIndex = 0;

        // Start background effects
        StartBackgroundEffect();

        do
        {
            if (displayStyle == DisplayStyle.Sequential && currentTextSequence.Count > 1)
            {
                // Sequential display
                for (int i = 0; i < currentTextSequence.Count; i++)
                {
                    currentSequenceIndex = i;
                    yield return StartCoroutine(DisplaySingleText(currentTextSequence[i]));
                    
                    if (i < currentTextSequence.Count - 1)
                    {
                        yield return new WaitForSeconds(sequentialDelay);
                    }
                    
                    // Check if cycling was stopped during display
                    if (!enableInfiniteCycle && isInfiniteCycling)
                    {
                        isInfiniteCycling = false;
                        break;
                    }
                }
            }
            else
            {
                // Single display (show all at once)
                string fullText = string.Join(" ", currentTextSequence);
                yield return StartCoroutine(DisplaySingleText(fullText));
            }
            
            // If infinite cycling is enabled, wait and continue
            if (enableInfiniteCycle && isInfiniteCycling)
            {
                yield return new WaitForSeconds(cycleRestDuration);
            }
            
        } while (enableInfiniteCycle && isInfiniteCycling);

        StopAllEffects();
        ResetToOriginal();
        isDisplaying = false;
        
        // Only reset cycling state if infinite cycle is disabled
        if (!enableInfiniteCycle)
        {
            isInfiniteCycling = false;
        }
        
        onComplete?.Invoke();
    }

    private IEnumerator DisplaySingleText(string text)
    {
        if (headlineText != null)
        {
            headlineText.text = text;
        }

        // Start text effects
        StartTextEffect();

        // Fade in
        yield return StartCoroutine(FadeCanvasGroup(0f, 1f, fadeInDuration));

        // Display duration
        yield return new WaitForSeconds(displayDuration);

        // Fade out
        yield return StartCoroutine(FadeCanvasGroup(1f, 0f, fadeOutDuration));

        StopTextEffect();
    }

    private IEnumerator TypewriterEffect(string text, float charactersPerSecond, Action onComplete)
    {
        isDisplaying = true;
        
        if (headlineText == null)
        {
            isDisplaying = false;
            onComplete?.Invoke();
            yield break;
        }

        // Start background effects
        StartBackgroundEffect();

        // Fade in canvas
        yield return StartCoroutine(FadeCanvasGroup(0f, 1f, fadeInDuration));

        // Typewriter effect
        headlineText.text = "";
        float delay = 1f / charactersPerSecond;
        
        for (int i = 0; i <= text.Length; i++)
        {
            headlineText.text = text.Substring(0, i);
            
            if (i < text.Length && typewriterSound != null && audioSource != null)
            {
                PlaySound(typewriterSound);
            }
            
            yield return new WaitForSeconds(delay);
        }

        // Hold for display duration
        yield return new WaitForSeconds(displayDuration);

        // Fade out
        yield return StartCoroutine(FadeCanvasGroup(1f, 0f, fadeOutDuration));

        StopAllEffects();
        ResetToOriginal();
        isDisplaying = false;
        onComplete?.Invoke();
    }

    private IEnumerator FadeCanvasGroup(float from, float to, float duration)
    {
        if (canvasGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            canvasGroup.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }
        canvasGroup.alpha = to;
    }
    #endregion

    #region Effects
    private void UpdateEffects()
    {
        if (!isDisplaying) return;

        // Update timers
        shakeTimer += Time.deltaTime * textEffectSpeed;
        bobTimer += Time.deltaTime * textEffectSpeed;
        pulseTimer += Time.deltaTime * textEffectSpeed;
        rainbowTimer += Time.deltaTime * textEffectSpeed;
        backgroundEffectTimer += Time.deltaTime * textEffectSpeed;
    }

    private void StartTextEffect()
    {
        StopTextEffect();
        if (textEffect != TextEffect.None)
        {
            textEffectCoroutine = StartCoroutine(TextEffectLoop());
        }
    }

    private void StopTextEffect()
    {
        if (textEffectCoroutine != null)
        {
            StopCoroutine(textEffectCoroutine);
            textEffectCoroutine = null;
        }
    }

    private void StartBackgroundEffect()
    {
        StopBackgroundEffect();
        if (backgroundEffect != BackgroundEffect.None)
        {
            backgroundEffectCoroutine = StartCoroutine(BackgroundEffectLoop());
        }
    }

    private void StopBackgroundEffect()
    {
        if (backgroundEffectCoroutine != null)
        {
            StopCoroutine(backgroundEffectCoroutine);
            backgroundEffectCoroutine = null;
        }
    }

    private IEnumerator TextEffectLoop()
    {
        while (isDisplaying && headlineText != null)
        {
            switch (textEffect)
            {
                case TextEffect.Shake:
                    ApplyTextShake();
                    break;
                case TextEffect.BobUpDown:
                    ApplyTextBob();
                    break;
                case TextEffect.Pulse:
                    ApplyTextPulse();
                    break;
                case TextEffect.Rainbow:
                    ApplyTextRainbow();
                    break;
            }
            yield return null;
        }
    }

    private IEnumerator BackgroundEffectLoop()
    {
        while (isDisplaying && backgroundImage != null)
        {
            switch (backgroundEffect)
            {
                case BackgroundEffect.Shake:
                    ApplyBackgroundShake();
                    break;
                case BackgroundEffect.Flash:
                    ApplyBackgroundFlash();
                    break;
                case BackgroundEffect.ColorPulse:
                    ApplyBackgroundColorPulse();
                    break;
            }
            yield return null;
        }
    }

    private void ApplyTextShake()
    {
        if (headlineText == null) return;
        
        Vector3 shakeOffset = new Vector3(
            Mathf.Sin(shakeTimer * 15f) * textEffectIntensity * 2f,
            Mathf.Sin(shakeTimer * 20f) * textEffectIntensity * 2f,
            0f
        );
        headlineText.transform.localPosition = originalTextPosition + shakeOffset;
    }

    private void ApplyTextBob()
    {
        if (headlineText == null) return;
        
        float bobOffset = Mathf.Sin(bobTimer * 3f) * textEffectIntensity * 10f;
        Vector3 newPos = originalTextPosition;
        newPos.y += bobOffset;
        headlineText.transform.localPosition = newPos;
    }

    private void ApplyTextPulse()
    {
        if (headlineText == null) return;
        
        float pulseScale = 1f + Mathf.Sin(pulseTimer * 4f) * textEffectIntensity * 0.1f;
        headlineText.transform.localScale = originalTextScale * pulseScale;
    }

    private void ApplyTextRainbow()
    {
        if (headlineText == null) return;
        
        Color rainbowColor = Color.HSVToRGB((rainbowTimer * 0.5f) % 1f, 1f, 1f);
        headlineText.color = Color.Lerp(originalTextColor, rainbowColor, textEffectIntensity);
    }

    private void ApplyBackgroundShake()
    {
        if (backgroundImage == null) return;
        
        Vector3 shakeOffset = new Vector3(
            Mathf.Sin(backgroundEffectTimer * 12f) * backgroundEffectIntensity * 3f,
            Mathf.Sin(backgroundEffectTimer * 18f) * backgroundEffectIntensity * 3f,
            0f
        );
        backgroundImage.transform.localPosition = originalBackgroundPosition + shakeOffset;
    }

    private void ApplyBackgroundFlash()
    {
        if (backgroundImage == null || backgroundFlashColors.Length == 0) return;
        
        int colorIndex = Mathf.FloorToInt(backgroundEffectTimer * 8f) % backgroundFlashColors.Length;
        Color flashColor = backgroundFlashColors[colorIndex];
        backgroundImage.color = Color.Lerp(originalBackgroundColor, flashColor, backgroundEffectIntensity);
    }

    private void ApplyBackgroundColorPulse()
    {
        if (backgroundImage == null) return;
        
        float pulse = (Mathf.Sin(backgroundEffectTimer * 3f) + 1f) * 0.5f;
        Color pulseColor = Color.Lerp(originalBackgroundColor, Color.white, pulse * backgroundEffectIntensity * 0.3f);
        backgroundImage.color = pulseColor;
    }

    private void StopAllEffects()
    {
        StopTextEffect();
        StopBackgroundEffect();
    }

    private void ResetToOriginal()
    {
        if (headlineText != null)
        {
            headlineText.transform.localPosition = originalTextPosition;
            headlineText.transform.localScale = originalTextScale;
            headlineText.color = originalTextColor;
        }

        if (backgroundImage != null)
        {
            backgroundImage.transform.localPosition = originalBackgroundPosition;
            backgroundImage.color = originalBackgroundColor;
        }
    }
    #endregion

    #region Audio
    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
    #endregion

    #region Utility
    private void StopDisplay()
    {
        if (displayCoroutine != null)
        {
            StopCoroutine(displayCoroutine);
            displayCoroutine = null;
        }
        StopAllEffects();
        isDisplaying = false;
        
        // Only reset cycling state if not showing an alert
        if (!isShowingAlert)
        {
            isInfiniteCycling = false;
            // Don't reset enableInfiniteCycle here - let it be controlled by public methods only
        }
        
        // Don't clear stored state when stopping for alerts
        if (!isShowingAlert)
        {
            ClearStoredCycleState();
        }
    }
    #endregion
}

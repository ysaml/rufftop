using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System;

/// <summary>
/// Controls headline text display in the main menu UI.
/// Handles fade in/out, text effects, background effects, alerts, and cycling.
/// Safe to enable/disable — all coroutines are cleaned up in OnDisable.
/// </summary>
public class HeadlineController : MonoBehaviour
{
    #region Enums
    public enum TextEffect   { None, Shake, BobUpDown, Pulse, Rainbow }
    public enum BgEffect     { None, Shake, Flash, ColorPulse }
    public enum DisplayStyle { Single, Sequential, Typewriter }
    #endregion

    #region Serialized Fields
    [Header("References")]
    [SerializeField] private TextMeshProUGUI headlineText;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image backgroundImage;

    [Header("Timing")]
    [SerializeField] private float fadeInDuration  = 0.5f;
    [SerializeField] private float displayDuration = 2f;
    [SerializeField] private float fadeOutDuration  = 0.5f;
    [SerializeField] private float sequentialDelay  = 0.3f;

    [Header("Display")]
    [SerializeField] private DisplayStyle displayStyle = DisplayStyle.Sequential;
    [SerializeField] private int maxCharsPerLine = 50;

    [Header("Text Effects")]
    [SerializeField] private TextEffect textEffect = TextEffect.None;
    [SerializeField] private float textFxIntensity = 1f;
    [SerializeField] private float textFxSpeed = 2f;

    [Header("Background Effects")]
    [SerializeField] private BgEffect bgEffect = BgEffect.None;
    [SerializeField] private float bgFxIntensity = 1f;
    [SerializeField] private Color[] bgFlashColors = { Color.white, Color.yellow, Color.cyan };

    [Header("Winner")]
    [SerializeField] private Color winnerColor = new Color(1f, 0.84f, 0f); // gold
    [SerializeField] private float winnerScale = 1.2f;

    [Header("Cycling")]
    [SerializeField] private bool cycleContinuously;
    [SerializeField] private float cycleRestDuration = 1f;

    [Header("Alerts")]
    [SerializeField] private bool alertsCanInterrupt = true;
    [SerializeField] private Color alertColor = Color.red;
    [SerializeField] private float alertScale = 1.3f;
    [SerializeField] private TextEffect alertTextFx = TextEffect.Shake;
    [SerializeField] private BgEffect alertBgFx = BgEffect.Flash;
    #endregion

    #region Runtime State
    // Cached originals
    private Vector3 origTextPos;
    private Vector3 origTextScale;
    private Color   origTextColor;
    private Vector3 origBgPos;
    private Color   origBgColor;
    private bool    initialized;

    // Coroutine handles
    private Coroutine displayRoutine;
    private Coroutine textFxRoutine;
    private Coroutine bgFxRoutine;

    // State flags
    private bool isDisplaying;
    private bool isCycling;
    private bool isAlert;

    // Current display data
    private List<string> textParts = new();
    private int partIndex;

    // Stored state for alert interruption
    private DisplayState storedState;

    // Effect timer (single shared timer, driven in Update)
    private float fxTime;
    #endregion

    #region Stored State Helper
    private struct DisplayState
    {
        public bool valid;
        public List<string> parts;
        public int index;
        public TextEffect textFx;
        public BgEffect bgFx;
        public Color textColor;
        public float scale;
        public bool wasCycling;
    }
    #endregion

    #region Properties
    public bool IsDisplaying => isDisplaying;
    public bool IsCycling    => isCycling;
    public bool IsAlert      => isAlert;
    #endregion

    #region Unity Lifecycle
    private void Start()
    {
        CacheOriginals();
    }

    private void OnEnable()
    {
        // Re-cache in case values changed while disabled
        if (initialized) return;
        CacheOriginals();
    }

    private void OnDisable()
    {
        // Kill everything — this object lives on a main menu panel that gets toggled
        StopAllCoroutines();
        ResetVisuals();
        isDisplaying = false;
        isCycling = false;
        isAlert = false;
        storedState.valid = false;
    }

    private void Update()
    {
        if (isDisplaying)
            fxTime += Time.deltaTime * textFxSpeed;
    }
    #endregion

    #region Initialization
    private void CacheOriginals()
    {
        if (headlineText != null)
        {
            origTextPos   = headlineText.transform.localPosition;
            origTextScale = headlineText.transform.localScale;
            origTextColor = headlineText.color;
        }
        if (backgroundImage != null)
        {
            origBgPos   = backgroundImage.transform.localPosition;
            origBgColor = backgroundImage.color;
        }
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        initialized = true;
    }
    #endregion

    #region Public API — Show Text

    /// <summary> Show a winner announcement with punch effects. </summary>
    public void ShowWinner(string name, Action onComplete = null)
    {
        Show(name, winnerColor, winnerScale, TextEffect.Pulse, BgEffect.Flash, onComplete);
    }

    /// <summary> Show text with full control over appearance. </summary>
    public void Show(string text, Color? color = null, float scale = 1f,
                     TextEffect tFx = TextEffect.None, BgEffect bFx = BgEffect.None,
                     Action onComplete = null)
    {
        if(text == headlineText.text && isDisplaying)
        {
            // Already showing this text, ignore
            onComplete?.Invoke();
            return;
        }
        if (string.IsNullOrEmpty(text)) { onComplete?.Invoke(); return; }

        Kill();
        cycleContinuously = false;
        PrepareDisplay(text, color, scale, tFx, bFx);
        displayRoutine = StartCoroutine(RunDisplay(onComplete));
    }

    /// <summary> Show text with typewriter reveal. </summary>
    public void ShowTypewriter(string text, float charsPerSec = 20f, Action onComplete = null)
    {
        if (string.IsNullOrEmpty(text)) { onComplete?.Invoke(); return; }

        Kill();
        PrepareDisplay(text, null, 1f, textEffect, bgEffect);
        displayRoutine = StartCoroutine(RunTypewriter(text, charsPerSec, onComplete));
    }

    /// <summary> Show text that cycles forever until stopped. </summary>
    public void ShowCycling(string text, Color? color = null, float scale = 1f,
                            TextEffect tFx = TextEffect.None, BgEffect bFx = BgEffect.None)
    {
        cycleContinuously = true;
        Show(text, color, scale, tFx, bFx);
    }
    #endregion

    #region Public API — Alerts

    /// <summary> Show alert with default alert styling. </summary>
    public void Alert(string text, float duration = 3f, Action onComplete = null)
    {
        Alert(text, alertColor, alertScale, alertTextFx, alertBgFx, duration, onComplete);
    }

    /// <summary> Show alert with custom styling. Interrupts current display and resumes after. </summary>
    public void Alert(string text, Color color, float scale, TextEffect tFx, BgEffect bFx,
                      float duration = 3f, Action onComplete = null)
    {
        if (string.IsNullOrEmpty(text) || !alertsCanInterrupt) { onComplete?.Invoke(); return; }

        // Store current state so we can resume
        SaveState();
        Kill();

        isAlert = true;
        PrepareDisplay(text, color, scale, tFx, bFx);
        displayRoutine = StartCoroutine(RunAlert(duration, onComplete));
    }
    #endregion

    #region Public API — Control

    /// <summary> Immediately hide and reset everything. </summary>
    public void Hide()
    {
        Kill();
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        ResetVisuals();
    }

    /// <summary> Stop cycling after current loop finishes. </summary>
    public void StopCycling()
    {
        cycleContinuously = false;
        isCycling = false;
    }

    public void SetDisplayStyle(DisplayStyle style) => displayStyle = style;

    public void SetTiming(float fadeIn, float display, float fadeOut, float seqDelay = 0.3f)
    {
        fadeInDuration  = Mathf.Max(0.05f, fadeIn);
        displayDuration = Mathf.Max(0.1f, display);
        fadeOutDuration = Mathf.Max(0.05f, fadeOut);
        sequentialDelay = Mathf.Max(0f, seqDelay);
    }

    public void SetCycleRest(float duration) => cycleRestDuration = Mathf.Max(0f, duration);
    public void SetAlertsEnabled(bool enabled) => alertsCanInterrupt = enabled;
    #endregion

    #region Display Coroutines

    private IEnumerator RunDisplay(Action onComplete)
    {
        isDisplaying = true;
        isCycling = cycleContinuously;
        partIndex = 0;

        StartBgFx();

        do
        {
            if (displayStyle == DisplayStyle.Sequential && textParts.Count > 1)
            {
                for (int i = 0; i < textParts.Count; i++)
                {
                    partIndex = i;
                    yield return ShowOnePart(textParts[i]);
                    if (i < textParts.Count - 1)
                        yield return new WaitForSeconds(sequentialDelay);
                }
            }
            else
            {
                yield return ShowOnePart(string.Join(" ", textParts));
            }

            if (isCycling && cycleContinuously)
                yield return new WaitForSeconds(cycleRestDuration);

        } while (cycleContinuously && isCycling);

        FinishDisplay();
        onComplete?.Invoke();
    }

    private IEnumerator ShowOnePart(string text)
    {
        SetText(text);
        StartTextFx();

        yield return Fade(0f, 1f, fadeInDuration);
        yield return new WaitForSeconds(displayDuration);
        yield return Fade(1f, 0f, fadeOutDuration);

        StopTextFx();
    }

    private IEnumerator RunTypewriter(string text, float charsPerSec, Action onComplete)
    {
        isDisplaying = true;
        StartBgFx();

        yield return Fade(0f, 1f, fadeInDuration);

        if (headlineText != null)
        {
            headlineText.text = "";
            float delay = 1f / Mathf.Max(1f, charsPerSec);
            for (int i = 1; i <= text.Length; i++)
            {
                headlineText.text = text[..i];
                yield return new WaitForSeconds(delay);
            }
        }

        yield return new WaitForSeconds(displayDuration);
        yield return Fade(1f, 0f, fadeOutDuration);

        FinishDisplay();
        onComplete?.Invoke();
    }

    private IEnumerator RunAlert(float duration, Action onComplete)
    {
        isDisplaying = true;
        StartBgFx();
        StartTextFx();

        SetText(string.Join(" ", textParts));

        yield return Fade(0f, 1f, fadeInDuration);
        yield return new WaitForSeconds(duration);
        yield return Fade(1f, 0f, fadeOutDuration);

        StopAllFx();
        ResetVisuals();
        isDisplaying = false;
        isAlert = false;

        onComplete?.Invoke();

        // Resume previous display if we interrupted one
        if (storedState.valid)
        {
            yield return new WaitForSeconds(0.15f);
            RestoreState();
        }
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (canvasGroup == null) yield break;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        canvasGroup.alpha = to;
    }
    #endregion

    #region Effects

    private void StartTextFx()
    {
        StopTextFx();
        if (textEffect != TextEffect.None)
            textFxRoutine = StartCoroutine(TextFxLoop());
    }

    private void StopTextFx()
    {
        if (textFxRoutine != null) { StopCoroutine(textFxRoutine); textFxRoutine = null; }
    }

    private void StartBgFx()
    {
        StopBgFx();
        if (bgEffect != BgEffect.None)
            bgFxRoutine = StartCoroutine(BgFxLoop());
    }

    private void StopBgFx()
    {
        if (bgFxRoutine != null) { StopCoroutine(bgFxRoutine); bgFxRoutine = null; }
    }

    private void StopAllFx()
    {
        StopTextFx();
        StopBgFx();
    }

    private IEnumerator TextFxLoop()
    {
        while (headlineText != null)
        {
            switch (textEffect)
            {
                case TextEffect.Shake:
                    var shake = new Vector3(
                        Mathf.Sin(fxTime * 15f) * textFxIntensity * 2f,
                        Mathf.Sin(fxTime * 20f) * textFxIntensity * 2f, 0f);
                    headlineText.transform.localPosition = origTextPos + shake;
                    break;

                case TextEffect.BobUpDown:
                    float bob = Mathf.Sin(fxTime * 3f) * textFxIntensity * 10f;
                    headlineText.transform.localPosition = origTextPos + Vector3.up * bob;
                    break;

                case TextEffect.Pulse:
                    float pulse = 1f + Mathf.Sin(fxTime * 4f) * textFxIntensity * 0.1f;
                    headlineText.transform.localScale = origTextScale * pulse;
                    break;

                case TextEffect.Rainbow:
                    Color rainbow = Color.HSVToRGB((fxTime * 0.5f) % 1f, 1f, 1f);
                    headlineText.color = Color.Lerp(origTextColor, rainbow, textFxIntensity);
                    break;
            }
            yield return null;
        }
    }

    private IEnumerator BgFxLoop()
    {
        while (backgroundImage != null)
        {
            switch (bgEffect)
            {
                case BgEffect.Shake:
                    var shake = new Vector3(
                        Mathf.Sin(fxTime * 12f) * bgFxIntensity * 3f,
                        Mathf.Sin(fxTime * 18f) * bgFxIntensity * 3f, 0f);
                    backgroundImage.transform.localPosition = origBgPos + shake;
                    break;

                case BgEffect.Flash:
                    if (bgFlashColors.Length > 0)
                    {
                        int idx = Mathf.FloorToInt(fxTime * 8f) % bgFlashColors.Length;
                        backgroundImage.color = Color.Lerp(origBgColor, bgFlashColors[idx], bgFxIntensity);
                    }
                    break;

                case BgEffect.ColorPulse:
                    float p = (Mathf.Sin(fxTime * 3f) + 1f) * 0.5f;
                    backgroundImage.color = Color.Lerp(origBgColor, Color.white, p * bgFxIntensity * 0.3f);
                    break;
            }
            yield return null;
        }
    }
    #endregion

    #region Internals

    private void PrepareDisplay(string text, Color? color, float scale, TextEffect tFx, BgEffect bFx)
    {
        fxTime = 0f;
        textEffect = tFx;
        bgEffect = bFx;

        if (headlineText != null)
        {
            headlineText.color = color ?? origTextColor;
            headlineText.transform.localScale = origTextScale * scale;
        }
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        textParts = SplitText(text);
        partIndex = 0;
    }

    private void SetText(string text)
    {
        if (headlineText != null)
            headlineText.text = text;
    }

    private void FinishDisplay()
    {
        StopAllFx();
        ResetVisuals();
        isDisplaying = false;
        isCycling = false;
    }

    /// <summary> Stop current display coroutine and all effects. </summary>
    private void Kill()
    {
        if (displayRoutine != null) { StopCoroutine(displayRoutine); displayRoutine = null; }
        StopAllFx();
        isDisplaying = false;

        if (!isAlert)
        {
            isCycling = false;
            storedState.valid = false;
        }
    }

    /// <summary> Stop every coroutine this component owns. </summary>
    private void StopAllCoroutines()
    {
        if (displayRoutine != null) { StopCoroutine(displayRoutine); displayRoutine = null; }
        if (textFxRoutine != null)  { StopCoroutine(textFxRoutine);  textFxRoutine = null; }
        if (bgFxRoutine != null)    { StopCoroutine(bgFxRoutine);    bgFxRoutine = null; }
    }

    private void ResetVisuals()
    {
        if (headlineText != null)
        {
            headlineText.transform.localPosition = origTextPos;
            headlineText.transform.localScale = origTextScale;
            headlineText.color = origTextColor;
        }
        if (backgroundImage != null)
        {
            backgroundImage.transform.localPosition = origBgPos;
            backgroundImage.color = origBgColor;
        }
    }
    #endregion

    #region Alert State Save / Restore

    private void SaveState()
    {
        if (!isDisplaying || isAlert) return;

        storedState = new DisplayState
        {
            valid = true,
            parts = new List<string>(textParts),
            index = partIndex,
            textFx = textEffect,
            bgFx = bgEffect,
            textColor = headlineText != null ? headlineText.color : origTextColor,
            scale = headlineText != null ? headlineText.transform.localScale.x / origTextScale.x : 1f,
            wasCycling = isCycling
        };
    }

    private void RestoreState()
    {
        if (!storedState.valid) return;

        textParts = storedState.parts;
        partIndex = storedState.index;
        textEffect = storedState.textFx;
        bgEffect = storedState.bgFx;
        cycleContinuously = storedState.wasCycling;

        if (headlineText != null)
        {
            headlineText.color = storedState.textColor;
            headlineText.transform.localScale = origTextScale * storedState.scale;
        }

        storedState.valid = false;
        displayRoutine = StartCoroutine(RunDisplay(null));
    }
    #endregion

    #region Text Splitting

    private List<string> SplitText(string input)
    {
        var result = new List<string>();

        if (displayStyle == DisplayStyle.Single || input.Length <= maxCharsPerLine)
        {
            result.Add(input);
            return result;
        }

        // Try splitting by sentence
        string[] sentences = input.Split(new[] { '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);
        string chunk = "";

        foreach (string raw in sentences)
        {
            string s = raw.Trim();
            if (string.IsNullOrEmpty(s)) continue;
            if (!s.EndsWith('.') && !s.EndsWith('!') && !s.EndsWith('?'))
                s += ".";

            if (chunk.Length + s.Length + 1 <= maxCharsPerLine)
            {
                chunk = string.IsNullOrEmpty(chunk) ? s : chunk + " " + s;
            }
            else
            {
                if (!string.IsNullOrEmpty(chunk)) result.Add(chunk);
                chunk = s;
            }
        }
        if (!string.IsNullOrEmpty(chunk)) result.Add(chunk);

        // Fallback: split by words
        if (result.Count == 0)
        {
            chunk = "";
            foreach (string word in input.Split(' '))
            {
                if (chunk.Length + word.Length + 1 <= maxCharsPerLine)
                {
                    chunk = string.IsNullOrEmpty(chunk) ? word : chunk + " " + word;
                }
                else
                {
                    if (!string.IsNullOrEmpty(chunk)) result.Add(chunk);
                    chunk = word;
                }
            }
            if (!string.IsNullOrEmpty(chunk)) result.Add(chunk);
        }

        return result.Count > 0 ? result : new List<string> { input };
    }
    #endregion
}

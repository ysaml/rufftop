using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;

/// <summary>
/// Manages cinematic game-start sequences: letterbox bars, animated countdown (with negative time),
/// and exposes lifecycle events. Integrates with AnimatedText for rich text effects.
/// 
/// Setup:
///   - Assign black bar RectTransforms (top/bottom), countdown AnimatedText, and CanvasGroups.
///   - Call StartSequence() to begin. Subscribe to events for external hooks.
///   - Call Skip() to force-end the countdown immediately.
///
/// Usage from GameManager:
///   InGameUIController.Instance.StartSequence();
///   InGameUIController.Instance.OnCountdownEnd += () => { /* game begins */ };
/// </summary>
public class InGameUIController : MonoBehaviour
{
    private static WaitForSecondsRealtime _waitForSecondsRealtime3 = new WaitForSecondsRealtime(3f);
    #region Singleton
    public static InGameUIController Instance { get; private set; }
    #endregion

    #region Events
    /// <summary>Fired when the cinematic sequence begins (bars start closing).</summary>
    public event Action OnSequenceStart;

    /// <summary>Fired when the countdown timer starts.</summary>
    public event Action OnCountdownStart;

    /// <summary>Fired once when the timer reaches zero.</summary>
    public event Action OnCountdownEnd;

    /// <summary>Fired when the full sequence completes (bars retracted, UI hidden).</summary>
    public event Action OnSequenceComplete;

    /// <summary>Fired every second with the current time in seconds (negative after zero).</summary>
    public event Action<float> OnCountdownTick;
    #endregion

    #region Serialized Fields
    [Header("Cinematic Bars")]
    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;
    [SerializeField] private CanvasGroup barsCanvasGroup;
    [SerializeField] private float barTargetHeight = 80f;
    [SerializeField] private float barAnimationDuration = 0.6f;

    [Header("Countdown Timer")]
    [SerializeField] private AnimatedText countdownDisplay;
    [SerializeField] private CanvasGroup countdownCanvasGroup;
    [SerializeField] private float countdownDuration = 120f;
    [SerializeField] private bool continueAfterZero = true;
    [SerializeField] private bool autoStopSequenceAtZero = false;

    [Header("Timer Effects")]
    [SerializeField] private AnimatedText.Effect normalEffect = AnimatedText.Effect.None;
    [SerializeField] private AnimatedText.Effect urgentEffect = AnimatedText.Effect.Pulse;
    [SerializeField] private AnimatedText.Effect overtimeEffect = AnimatedText.Effect.Shake;
    [SerializeField] private float urgentThreshold = 10f;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color urgentColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private Color overtimeColor = new Color(1f, 0.15f, 0.15f);

    [Header("Fade Settings")]
    [SerializeField] private float fadeInDuration = 0.3f;
    [SerializeField] private float fadeOutDuration = 0.5f;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip tickSound;
    [SerializeField] private AudioClip urgentTickSound;
    [SerializeField] private AudioClip timeUpSound;
    #endregion

    #region Private Fields
    private Coroutine sequenceCoroutine;
    private Coroutine timerCoroutine;
    private Coroutine stopCoroutine;
    private bool isStopping = false;
    private bool isRunning = false;
    private bool isSkipped = false;
    private bool isPaused = false;
    private bool hasReachedZero = false;
    private float currentTime = 0f;
    private float barOriginalTopHeight;
    private float barOriginalBottomHeight;
    private int lastDisplayedSecond = int.MaxValue;
    #endregion

    #region Properties
    /// <summary>True while any part of the sequence is active.</summary>
    public bool IsRunning => isRunning;

    /// <summary>True if the timer is paused.</summary>
    public bool IsPaused => isPaused;

    /// <summary>Current time remaining in seconds (negative = overtime).</summary>
    public float CurrentTime => currentTime;

    /// <summary>True once the timer has passed zero.</summary>
    public bool IsOvertime => hasReachedZero;

    /// <summary>Current time formatted as M:SS or -M:SS.</summary>
    public string FormattedTime => FormatTime(currentTime);
    #endregion

    #region Unity Lifecycle
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CacheOriginalBarSizes();
        HideImmediate();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        StopAllSequences();
    }
    #endregion

    #region Public API
    /// <summary>
    /// Start the full cinematic sequence: bars → timer → bars retract when stopped.
    /// </summary>
    public void StartSequence()
    {
        if (isRunning) StopAllSequences();
        sequenceCoroutine = StartCoroutine(FullSequenceRoutine());
    }

    /// <summary>
    /// Start the full sequence with a custom duration (overrides inspector value).
    /// </summary>
    public void StartSequence(float duration)
    {
        countdownDuration = Mathf.Max(0f, duration);
        StartSequence();
    }

    /// <summary>
    /// Start only the timer (no cinematic bars).
    /// </summary>
    public void StartTimerOnly()
    {
        if (isRunning) StopAllSequences();
        sequenceCoroutine = StartCoroutine(TimerOnlyRoutine());
    }

    /// <summary>
    /// Start only the timer with a custom duration.
    /// </summary>
    public void StartTimerOnly(float duration)
    {
        countdownDuration = Mathf.Max(0f, duration);
        StartTimerOnly();
    }

    /// <summary>
    /// Skip the sequence immediately. Fires OnCountdownEnd and OnSequenceComplete.
    /// </summary>
    public void Skip()
    {
        if (!isRunning) return;
        isSkipped = true;
    }

    /// <summary>
    /// Pause the timer.
    /// </summary>
    public void PauseTimer()
    {
        isPaused = true;
    }

    /// <summary>
    /// Resume the timer.
    /// </summary>
    public void ResumeTimer()
    {
        isPaused = false;
    }

    /// <summary>
    /// Stop the timer completely and end the sequence.
    /// </summary>
    public void StopTimer()
    {
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
            timerCoroutine = null;
        }
    }

    /// <summary>
    /// Add or remove time from the current timer.
    /// </summary>
    public void AddTime(float seconds)
    {
        currentTime += seconds;
        
        // If we added time back above zero, reset the overtime flag
        if (currentTime > 0f && hasReachedZero)
            hasReachedZero = false;
        
        UpdateTimerDisplay();
    }

    /// <summary>
    /// Set the timer to a specific value.
    /// </summary>
    public void SetTime(float seconds)
    {
        currentTime = seconds;
        hasReachedZero = currentTime <= 0f;
        UpdateTimerDisplay();
    }

    /// <summary>
    /// Show a custom animated message on the countdown display (e.g., round info).
    /// </summary>
    public void ShowMessage(string message, AnimatedText.Effect effect = AnimatedText.Effect.None, float duration = 2f)
    {
        if (countdownDisplay == null) return;
        StartCoroutine(ShowMessageRoutine(message, effect, duration));
    }

    /// <summary>
    /// Immediately hide all UI elements without animation.
    /// </summary>
    public void HideImmediate()
    {
        SetBarHeights(0f, 0f);
        if (barsCanvasGroup != null) barsCanvasGroup.alpha = 0f;
        if (countdownCanvasGroup != null) countdownCanvasGroup.alpha = 0f;
        if (countdownDisplay != null) countdownDisplay.Clear();
    }

    /// <summary>
    /// Show/hide the cinematic bars with animation (standalone, no timer).
    /// </summary>
    public void AnimateBars(bool show)
    {
        StartCoroutine(AnimateBarsRoutine(show));
    }

    /// <summary>
    /// Gracefully stop the entire sequence with animated fade-out and bar retraction.
    /// Fires OnCountdownEnd (if not yet fired) and OnSequenceComplete when done.
    /// </summary>
    public void StopSequence()
    {
        if (!isRunning || isStopping) return;
        if (stopCoroutine != null) StopCoroutine(stopCoroutine);
        stopCoroutine = StartCoroutine(StopSequenceRoutine());
    }

    /// <summary>
    /// Gracefully stop with a callback when the animated shutdown completes.
    /// </summary>
    public void StopSequence(Action onStopped)
    {
        if (!isRunning || isStopping)
        {
            onStopped?.Invoke();
            return;
        }
        if (stopCoroutine != null) StopCoroutine(stopCoroutine);
        stopCoroutine = StartCoroutine(StopSequenceRoutine(onStopped));
    }
    #endregion

    #region Stop Sequence
    private IEnumerator StopSequenceRoutine(Action onStopped = null)
    {
        isStopping = true;

        // Kill the running sequence and timer coroutines
        if (sequenceCoroutine != null)
        {
            StopCoroutine(sequenceCoroutine);
            sequenceCoroutine = null;
        }
        StopTimer();

        // Fire countdown end if it hasn't happened yet
        if (!hasReachedZero)
        {
            hasReachedZero = true;
            currentTime = 0f;
            OnCountdownEnd?.Invoke();
        }

        // Animated fade-out of countdown display and bars in parallel
        Coroutine fadeCountdown = null;
        Coroutine fadeBars = null;
        Coroutine retractBars = null;

        if (countdownCanvasGroup != null && countdownCanvasGroup.alpha > 0f)
            fadeCountdown = StartCoroutine(FadeCanvasGroup(countdownCanvasGroup, countdownCanvasGroup.alpha, 0f, fadeOutDuration));

        if (barsCanvasGroup != null && barsCanvasGroup.alpha > 0f)
            fadeBars = StartCoroutine(FadeCanvasGroup(barsCanvasGroup, barsCanvasGroup.alpha, 0f, fadeOutDuration));

        // Retract bars with tween
        retractBars = StartCoroutine(AnimateBarsRoutine(false));

        // Wait for all animations to finish
        if (fadeCountdown != null) yield return fadeCountdown;
        if (fadeBars != null) yield return fadeBars;
        if (retractBars != null) yield return retractBars;

        // Clear display
        if (countdownDisplay != null) countdownDisplay.Clear();

        // Finalize
        isStopping = false;
        stopCoroutine = null;
        CompleteSequence();
        onStopped?.Invoke();
    }
    #endregion

    #region Sequence Coroutines
    private IEnumerator FullSequenceRoutine()
    {
        isRunning = true;
        isSkipped = false;
        hasReachedZero = false;

        OnSequenceStart?.Invoke();
        Debug.Log("Cinematic sequence started");

        // Animate bars in
        yield return AnimateBarsRoutine(true);
        if (CheckSkip()) yield break;
        yield return _waitForSecondsRealtime3;
        // Run timer
        yield return TimerRoutine();
        if (CheckSkip()) yield break;

        // Brief hold then retract bars
        yield return new WaitForSecondsRealtime(0.3f);
        yield return AnimateBarsRoutine(false);

        CompleteSequence();
    }

    private IEnumerator TimerOnlyRoutine()
    {
        isRunning = true;
        isSkipped = false;
        hasReachedZero = false;

        // Fade in timer display
        if (countdownCanvasGroup != null)
            yield return FadeCanvasGroup(countdownCanvasGroup, 0f, 1f, fadeInDuration);

        yield return TimerRoutine();

        // Fade out
        if (countdownCanvasGroup != null)
            yield return FadeCanvasGroup(countdownCanvasGroup, 1f, 0f, fadeOutDuration);

        CompleteSequence();
    }

    private IEnumerator TimerRoutine()
    {
        currentTime = countdownDuration;
        lastDisplayedSecond = int.MaxValue;

        OnCountdownStart?.Invoke();
        InGameLogger.Instance?.Log($"Timer started: {FormatTime(currentTime)}");

        // Fade in
        if (countdownCanvasGroup != null)
            yield return FadeCanvasGroup(countdownCanvasGroup, 0f, 1f, fadeInDuration);

        UpdateTimerDisplay();

        // Tick every frame, update display each second
        while (true)
        {
            if (CheckSkip()) yield break;

            if (!isPaused)
            {
                currentTime -= Time.unscaledDeltaTime;

                // Detect zero crossing
                if (!hasReachedZero && currentTime <= 0f)
                {
                    hasReachedZero = true;
                    OnCountdownEnd?.Invoke();
                    PlaySound(timeUpSound);
                    InGameLogger.Instance?.LogWarning("Time's up!");
                    ArenaController.Instance.StartShrinking(30f);
                    if (!continueAfterZero || autoStopSequenceAtZero)
                    {
                        UpdateTimerDisplay();
                        yield break;
                    }
                }

                // Update display and fire tick each whole second change
                int displaySecond = Mathf.FloorToInt(Mathf.Abs(currentTime));
                bool isNeg = currentTime < 0f;
                int signedSecond = isNeg ? -displaySecond : displaySecond;

                if (signedSecond != lastDisplayedSecond)
                {
                    lastDisplayedSecond = signedSecond;
                    OnCountdownTick?.Invoke(currentTime);
                    UpdateTimerDisplay();

                    // Play tick sounds
                    if (!hasReachedZero && currentTime <= urgentThreshold && currentTime > 0f)
                        PlaySound(urgentTickSound ?? tickSound);
                    else if (!hasReachedZero)
                        PlaySound(tickSound);
                }
            }

            yield return null;
        }
    }

    private IEnumerator ShowMessageRoutine(string message, AnimatedText.Effect effect, float duration)
    {
        if (countdownCanvasGroup != null)
            yield return FadeCanvasGroup(countdownCanvasGroup, countdownCanvasGroup.alpha, 1f, fadeInDuration);

        if (countdownDisplay != null)
            countdownDisplay.SetText(message, effect);

        yield return new WaitForSecondsRealtime(duration);

        if (countdownCanvasGroup != null)
            yield return FadeCanvasGroup(countdownCanvasGroup, 1f, 0f, fadeOutDuration);

        if (countdownDisplay != null)
            countdownDisplay.Clear();
    }
    #endregion

    #region Timer Display
    private void UpdateTimerDisplay()
    {
        if (countdownDisplay == null) return;

        string formatted = FormatTime(currentTime);
        AnimatedText.Effect effect;
        Color color;

        if (hasReachedZero)
        {
            effect = overtimeEffect;
            color = overtimeColor;
        }
        else if (currentTime <= urgentThreshold)
        {
            effect = urgentEffect;
            color = urgentColor;
        }
        else
        {
            effect = normalEffect;
            color = normalColor;
        }

        var tmp = countdownDisplay.GetTextMesh();
        if (tmp != null) tmp.color = color;

        countdownDisplay.SetText(formatted, effect);
    }

    private static string FormatTime(float timeInSeconds)
    {
        bool negative = timeInSeconds < 0f;
        float abs = Mathf.Abs(timeInSeconds);

        int totalSeconds = Mathf.FloorToInt(abs);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        string prefix = negative ? "-" : "";
        return $"{prefix}{minutes}:{seconds:00}";
    }
    #endregion

    #region Bar Animation
    private IEnumerator AnimateBarsRoutine(bool show)
    {
        float targetTop = show ? barTargetHeight : 0f;
        float targetBottom = show ? barTargetHeight : 0f;

        float currentTop = topBar != null ? topBar.sizeDelta.y : 0f;
        float currentBottom = bottomBar != null ? bottomBar.sizeDelta.y : 0f;

        // Fade bars canvas group
        if (barsCanvasGroup != null)
        {
            float fromAlpha = show ? 0f : 1f;
            float toAlpha = show ? 1f : 0f;
            barsCanvasGroup.alpha = fromAlpha;
            StartCoroutine(FadeCanvasGroup(barsCanvasGroup, fromAlpha, toAlpha,
                show ? fadeInDuration : fadeOutDuration));
        }

        float elapsed = 0f;
        while (elapsed < barAnimationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / barAnimationDuration));

            SetBarHeights(
                Mathf.Lerp(currentTop, targetTop, t),
                Mathf.Lerp(currentBottom, targetBottom, t)
            );

            yield return null;
        }

        SetBarHeights(targetTop, targetBottom);
    }

    private void CacheOriginalBarSizes()
    {
        barOriginalTopHeight = topBar != null ? topBar.sizeDelta.y : 0f;
        barOriginalBottomHeight = bottomBar != null ? bottomBar.sizeDelta.y : 0f;
    }

    private void SetBarHeights(float topHeight, float bottomHeight)
    {
        if (topBar != null)
        {
            var size = topBar.sizeDelta;
            size.y = topHeight;
            topBar.sizeDelta = size;
        }

        if (bottomBar != null)
        {
            var size = bottomBar.sizeDelta;
            size.y = bottomHeight;
            bottomBar.sizeDelta = size;
        }
    }
    #endregion

    #region Fade Utility
    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration)
    {
        if (cg == null) yield break;

        float elapsed = 0f;
        cg.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        cg.alpha = to;
    }
    #endregion

    #region Skip & Cleanup
    private bool CheckSkip()
    {
        if (!isSkipped) return false;

        // Force-fire countdown end if it hasn't happened
        if (!hasReachedZero)
        {
            hasReachedZero = true;
            currentTime = 0f;
            OnCountdownEnd?.Invoke();
        }

        HideImmediate();
        CompleteSequence();
        return true;
    }

    private void CompleteSequence()
    {
        isRunning = false;
        isSkipped = false;
        isPaused = false;
        sequenceCoroutine = null;
        timerCoroutine = null;

        OnSequenceComplete?.Invoke();
    }

    private void StopAllSequences()
    {
        if (sequenceCoroutine != null)
        {
            StopCoroutine(sequenceCoroutine);
            sequenceCoroutine = null;
        }
        if (stopCoroutine != null)
        {
            StopCoroutine(stopCoroutine);
            stopCoroutine = null;
        }
        StopTimer();
        isRunning = false;
        isSkipped = false;
        isPaused = false;
        isStopping = false;
    }
    #endregion

    #region Audio
    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }
    #endregion
}

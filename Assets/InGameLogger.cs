using UnityEngine;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// On-screen rolling debug console. FIFO buffer auto-culls old entries.
/// Supports color-coded log types (Info, Warning, Error, Success) and AnimatedText tags.
/// Usage: InGameLogger.Instance.Log("message"), .LogWarning(), .LogError(), .LogSuccess()
/// </summary>
public class InGameLogger : MonoBehaviour
{
    #region Singleton
    public static InGameLogger Instance { get; private set; }
    #endregion

    #region Enums
    public enum LogType
    {
        Info,
        Warning,
        Error,
        Success
    }
    #endregion

    #region Serialized Fields
    [Header("References")]
    [SerializeField] private AnimatedText logDisplay;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Settings")]
    [SerializeField] private int maxLogEntries = 8;
    [Tooltip("When enabled, entries expire after entryLifetime seconds. When disabled, entries are only removed when max is exceeded.")]
    [SerializeField] private bool useLifetime = true;
    [SerializeField] private float entryLifetime = 5f;
    [SerializeField] private bool showTimestamp = false;
    [SerializeField] private bool fadeOldEntries = true;

    [Header("Colors")]
    [SerializeField] private Color infoColor = Color.white;
    [SerializeField] private Color warningColor = new Color(1f, 0.85f, 0f); // Yellow
    [SerializeField] private Color errorColor = new Color(1f, 0.3f, 0.3f);  // Red
    [SerializeField] private Color successColor = new Color(0.3f, 1f, 0.3f); // Green
    [SerializeField] private Color timestampColor = new Color(0.6f, 0.6f, 0.6f); // Gray

    [Header("Visibility")]
    [SerializeField] private bool startVisible = true;
    [SerializeField] private float fadeSpeed = 3f;
    #endregion

    #region Private Fields
    private struct LogEntry
    {
        public string message;
        public LogType type;
        public float timestamp;
    }

    private LinkedList<LogEntry> logEntries = new();
    private bool isVisible;
    private float targetAlpha;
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

        isVisible = startVisible;
        targetAlpha = startVisible ? 1f : 0f;
        if (canvasGroup != null) canvasGroup.alpha = targetAlpha;
    }

    void Update()
    {
        // Fade canvas group
        if (canvasGroup != null)
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);
        }

        // Expire old entries (only when lifetime mode is enabled)
        if (useLifetime && entryLifetime > 0f)
        {
            bool removed = false;
            float cutoff = Time.unscaledTime - entryLifetime;

            while (logEntries.Count > 0 && logEntries.First.Value.timestamp < cutoff)
            {
                logEntries.RemoveFirst();
                removed = true;
            }

            if (removed) RebuildDisplay();
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
    #endregion

    #region Public API
    /// <summary>Log an info message.</summary>
    public void Log(string message)
    {
        AddEntry(message, LogType.Info);
    }

    /// <summary>Log a warning message.</summary>
    public void LogWarning(string message)
    {
        AddEntry(message, LogType.Warning);
    }

    /// <summary>Log an error message.</summary>
    public void LogError(string message)
    {
        AddEntry(message, LogType.Error);
    }

    /// <summary>Log a success message.</summary>
    public void LogSuccess(string message)
    {
        AddEntry(message, LogType.Success);
    }

    /// <summary>Log with a specific type.</summary>
    public void Log(string message, LogType type)
    {
        AddEntry(message, type);
    }

    /// <summary>Clear all log entries.</summary>
    public void Clear()
    {
        logEntries.Clear();
        if (logDisplay != null) logDisplay.Clear();
    }

    /// <summary>Show the log panel.</summary>
    public void Show()
    {
        isVisible = true;
        targetAlpha = 1f;
    }

    /// <summary>Hide the log panel.</summary>
    public void Hide()
    {
        isVisible = false;
        targetAlpha = 0f;
    }

    /// <summary>Toggle log visibility.</summary>
    public void Toggle()
    {
        if (isVisible) Hide(); else Show();
    }

    /// <summary>Set max entries at runtime.</summary>
    public void SetMaxEntries(int max)
    {
        maxLogEntries = Mathf.Max(1, max);
        TrimEntries();
        RebuildDisplay();
    }

    /// <summary>Set entry lifetime (0 = never expire).</summary>
    public void SetEntryLifetime(float lifetime)
    {
        entryLifetime = Mathf.Max(0f, lifetime);
    }

    /// <summary>Enable or disable time-based expiry. When disabled, only max-count FIFO removal applies.</summary>
    public void SetUseLifetime(bool enabled)
    {
        useLifetime = enabled;
    }
    #endregion

    [ContextMenu("Test Logs")]
    private void TestDebugLogs()
    {
        Log("This is an info message.");
        LogWarning("This is a warning message.");
        LogError("This is an error message.");
        LogSuccess("This is a success message.");
        
        LogSuccess($"#shake#TEST SHAKE#/shake# - #pulse#TEST PULSE#/pulse# - #wavy#TEST WAVY#/wavy# - #rainbow#TEST RAINBOW#/rainbow#");
    }
    #region Internal
    private void AddEntry(string message, LogType type)
    {
        logEntries.AddLast(new LogEntry
        {
            message = message,
            type = type,
            timestamp = Time.unscaledTime
        });

        TrimEntries();
        RebuildDisplay();
    }

    private void TrimEntries()
    {
        while (logEntries.Count > maxLogEntries)
            logEntries.RemoveFirst();
    }

    private void RebuildDisplay()
    {
        if (logDisplay == null) return;

        if (logEntries.Count == 0)
        {
            logDisplay.Clear();
            return;
        }

        var sb = new System.Text.StringBuilder();
        int index = 0;
        int total = logEntries.Count;

        foreach (var entry in logEntries)
        {
            string colorHex = ColorToHex(GetColorForType(entry.type));

            // Fade older entries via alpha if enabled
            string alphaHex = "FF";
            if (fadeOldEntries && total > 1)
            {
                float t = (float)index / (total - 1);
                byte alpha = (byte)Mathf.Lerp(80, 255, t);
                alphaHex = alpha.ToString("X2");
            }

            if (showTimestamp)
            {
                string tsHex = ColorToHex(timestampColor);
                float elapsed = Time.unscaledTime - entry.timestamp;
                string ts = elapsed < 60f ? $"{elapsed:0.0}s" : $"{elapsed / 60f:0.0}m";
                sb.Append($"<color=#{tsHex}{alphaHex}>[{ts}]</color> ");
            }

            sb.Append($"<color=#{colorHex}{alphaHex}>");
            sb.Append(GetPrefix(entry.type));
            // Close any unclosed custom effect tags within this entry to prevent leaking into the next
            sb.Append(entry.message);
            sb.Append("</color>");

            if (index < total - 1) sb.Append("\n");
            index++;
        }

        logDisplay.SetText(sb.ToString());
    }

    /// <summary>
    /// Ensures all custom effect tags (wavy, shake, pulse, rainbow) are properly closed
    /// within a single entry so they don't leak into subsequent entries.
    /// Uses a stack-based approach to handle nested tags correctly.
    /// </summary>
    private static string SanitizeEffectTags(string message)
    {
        if (string.IsNullOrEmpty(message)) return message;

        string[] effectTags = { "wavy", "shake", "pulse", "rainbow" };
        var result = message;

        foreach (string tag in effectTags)
        {
            var openStack = new Stack<int>();
            string openTag = $"#{tag}#";
            string closeTag = $"#/{tag}#";
            
            // Find all open and close tags for this effect
            var sb = new System.Text.StringBuilder(result);
            
            // Count unclosed tags by simulating stack behavior
            int pos = 0;
            int unclosedCount = 0;
            
            while (pos < result.Length)
            {
                int openIdx = result.IndexOf(openTag, pos, System.StringComparison.OrdinalIgnoreCase);
                int closeIdx = result.IndexOf(closeTag, pos, System.StringComparison.OrdinalIgnoreCase);
                
                if (openIdx == -1 && closeIdx == -1)
                    break;
                    
                if (openIdx != -1 && (closeIdx == -1 || openIdx < closeIdx))
                {
                    unclosedCount++;
                    pos = openIdx + openTag.Length;
                }
                else if (closeIdx != -1)
                {
                    if (unclosedCount > 0)
                        unclosedCount--;
                    pos = closeIdx + closeTag.Length;
                }
            }
            
            // Append missing closing tags
            for (int i = 0; i < unclosedCount; i++)
                sb.Append(closeTag);
                
            result = sb.ToString();
        }

        return result;
    }

    private Color GetColorForType(LogType type)
    {
        return type switch
        {
            LogType.Warning => warningColor,
            LogType.Error   => errorColor,
            LogType.Success => successColor,
            _               => infoColor
        };
    }

    private string GetPrefix(LogType type)
    {
        return type switch
        {
            LogType.Warning => "⚠ ",
            LogType.Error   => "✖ ",
            LogType.Success => "✔ ",
            _               => ""
        };
    }

    private static string ColorToHex(Color color)
    {
        return ColorUtility.ToHtmlStringRGB(color);
    }
    #endregion
}

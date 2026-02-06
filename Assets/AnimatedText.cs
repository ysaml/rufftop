using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>
/// Animates TextMeshPro text using custom tags: #wavy#, #shake#, #pulse#, #rainbow#.
/// Attach to any GameObject with a TextMeshProUGUI component.
/// Set text via SetText() to parse tags and animate per-character vertex data.
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class AnimatedText : MonoBehaviour
{
    #region Enums & Structs
    [System.Flags]
    public enum Effect
    {
        None    = 0,
        Wavy    = 1 << 0,
        Shake   = 1 << 1,
        Pulse   = 1 << 2,
        Rainbow = 1 << 3
    }

    private struct EffectRange
    {
        public int startIndex;
        public int endIndex;
        public Effect effect;
    }
    #endregion

    #region Settings
    [Header("Wavy")]
    [SerializeField] private float wavyAmplitude = 4f;
    [SerializeField] private float wavyFrequency = 3f;
    [SerializeField] private float wavySpeed = 5f;

    [Header("Shake")]
    [SerializeField] private float shakeMagnitude = 2f;
    [SerializeField] private float shakeSpeed = 30f;

    [Header("Pulse")]
    [SerializeField] private float pulseMin = 0.8f;
    [SerializeField] private float pulseMax = 1.2f;
    [SerializeField] private float pulseSpeed = 4f;

    [Header("Rainbow")]
    [SerializeField] private float rainbowSpeed = 2f;
    [SerializeField] private float rainbowSpread = 0.1f;
    #endregion

    #region Private Fields
    private TextMeshProUGUI textMesh;
    private List<EffectRange> effectRanges = new();
    private Effect[] perCharEffects;
    private bool hasEffects = false;
    private bool isDirty = false;

    // Tag pattern: matches #wavy#, #/wavy#, #shake#, #/shake#, etc.
    private static readonly Regex TagPattern = new(
        @"#/?(?:wavy|shake|pulse|rainbow)#",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );
    #endregion

    #region Unity Lifecycle
    void Awake()
    {
        textMesh = GetComponent<TextMeshProUGUI>();
    }

    void LateUpdate()
    {
        if (!hasEffects || textMesh == null) return;

        textMesh.ForceMeshUpdate();
        TMP_TextInfo textInfo = textMesh.textInfo;

        if (textInfo == null || textInfo.characterCount == 0) return;

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            if (!charInfo.isVisible) continue;

            // Use charInfo.index (position in source string) rather than i (visible char sequence)
            // so effects align correctly even when TMP rich text tags (e.g. <color>) are present.
            Effect fx = GetEffectForChar(charInfo.index);
            if (fx == Effect.None) continue;

            int materialIndex = charInfo.materialReferenceIndex;
            int vertexIndex = charInfo.vertexIndex;

            Vector3[] vertices = textInfo.meshInfo[materialIndex].vertices;
            Color32[] colors = textInfo.meshInfo[materialIndex].colors32;

            // Calculate center of character for effect origin
            Vector3 center = (vertices[vertexIndex] + vertices[vertexIndex + 2]) * 0.5f;

            if ((fx & Effect.Wavy) != 0)
                ApplyWavy(vertices, vertexIndex, i);

            if ((fx & Effect.Shake) != 0)
                ApplyShake(vertices, vertexIndex);

            if ((fx & Effect.Pulse) != 0)
                ApplyPulse(vertices, vertexIndex, center);

            if ((fx & Effect.Rainbow) != 0)
                ApplyRainbow(colors, vertexIndex, i);
        }

        // Push modified data back to meshes
        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            textInfo.meshInfo[i].mesh.vertices = textInfo.meshInfo[i].vertices;
            textInfo.meshInfo[i].mesh.colors32 = textInfo.meshInfo[i].colors32;
            textMesh.UpdateGeometry(textInfo.meshInfo[i].mesh, i);
        }
    }
    #endregion

    #region Public API
    /// <summary>
    /// Parse custom tags and set cleaned text on the TMP component.
    /// </summary>
    public void SetText(string rawText)
    {
        if (textMesh == null) textMesh = GetComponent<TextMeshProUGUI>();
        
        string cleanedText = ParseTags(rawText);
        textMesh.text = cleanedText;
        isDirty = true;
    }

    /// <summary>
    /// Set text with a uniform effect applied to the entire string (no tags needed).
    /// </summary>
    public void SetText(string rawText, Effect uniformEffect)
    {
        if (textMesh == null) textMesh = GetComponent<TextMeshProUGUI>();

        string cleanedText = ParseTags(rawText);
        textMesh.text = cleanedText;

        // Apply uniform effect on top of any tag-based effects
        if (uniformEffect != Effect.None && perCharEffects != null)
        {
            for (int i = 0; i < perCharEffects.Length; i++)
                perCharEffects[i] |= uniformEffect;
        }

        hasEffects = true;
        isDirty = true;
    }

    /// <summary>
    /// Clear all text and effects.
    /// </summary>
    public void Clear()
    {
        if (textMesh != null) textMesh.text = "";
        effectRanges.Clear();
        perCharEffects = null;
        hasEffects = false;
    }

    /// <summary>
    /// Get the underlying TMP component.
    /// </summary>
    public TextMeshProUGUI GetTextMesh() => textMesh;
    
    /// <summary>
    /// Test nested tags functionality
    /// </summary>
    [ContextMenu("Test Nested Tags")]
    public void TestNestedTags()
    {
        SetText("#shake#This is #pulse#NESTED#/pulse# shaking text#/shake# and #wavy#wavy #rainbow#rainbow#/rainbow# text#/wavy#!");
    }
    
    /// <summary>
    /// Test overlapping tags functionality  
    /// </summary>
    [ContextMenu("Test Overlapping Tags")]
    public void TestOverlappingTags()
    {
        SetText("#shake#TEST SHAKE#/shake# - #pulse#TEST PULSE#/pulse# - #wavy#TEST WAVY#/wavy# - #rainbow#TEST RAINBOW#/rainbow#");
    }
    #endregion

    #region Tag Parsing
    private string ParseTags(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            Debug.LogWarning("AnimatedText: Received null or empty text");
            hasEffects = false;
            return "";
        }

        effectRanges.Clear();

        // Stack to track open tags - supports proper nesting
        var openTags = new Stack<(Effect effect, int startIndex, string tagName)>();
        var ranges = new List<EffectRange>();

        // Strip custom tags and record ranges
        string cleaned = "";
        int cleanIndex = 0;
        int lastEnd = 0;

        var matches = TagPattern.Matches(raw);

        foreach (Match match in matches)
        {
            // Append text before this tag
            string before = raw[lastEnd..match.Index];
            cleaned += before;
            cleanIndex += before.Length;
            lastEnd = match.Index + match.Length;

            string tagContent = match.Value;
            bool isClosing = tagContent.Contains("/");
            
            // Extract tag name (remove #, and / if present)
            string tagName = tagContent.Replace("#", "").Replace("/", "").ToLower();
            Effect effect = TagToEffect(tagName);
            
            Debug.Log($"AnimatedText: Processing tag '{tagContent}' -> '{tagName}' -> {effect}, isClosing: {isClosing}");

            if (!isClosing)
            {
                // Opening tag - push to stack
                openTags.Push((effect, cleanIndex, tagName));
                Debug.Log($"AnimatedText: Opened {effect} at index {cleanIndex}");
            }
            else
            {
                // Closing tag - find matching opening tag in stack
                var stackCopy = new Stack<(Effect effect, int startIndex, string tagName)>();
                bool foundMatch = false;
                
                // Search through stack for matching tag
                while (openTags.Count > 0)
                {
                    var openTag = openTags.Pop();
                    
                    if (openTag.tagName == tagName)
                    {
                        // Found matching opening tag
                        var range = new EffectRange
                        {
                            startIndex = openTag.startIndex,
                            endIndex = cleanIndex - 1,
                            effect = openTag.effect
                        };
                        ranges.Add(range);
                        Debug.Log($"AnimatedText: Closed {openTag.effect} from {openTag.startIndex} to {cleanIndex - 1}");
                        foundMatch = true;
                        break;
                    }
                    else
                    {
                        // Not the matching tag, save it for later
                        stackCopy.Push(openTag);
                    }
                }
                
                // Restore non-matching tags back to stack in correct order
                while (stackCopy.Count > 0)
                {
                    openTags.Push(stackCopy.Pop());
                }
                
                if (!foundMatch)
                {
                    Debug.LogWarning($"AnimatedText: Found closing tag '{tagContent}' without matching opening tag");
                }
            }
        }

        // Append remaining text
        cleaned += raw[lastEnd..];
        
        // Handle unclosed tags - auto-close them at end of text
        while (openTags.Count > 0)
        {
            var unclosedTag = openTags.Pop();
            var range = new EffectRange
            {
                startIndex = unclosedTag.startIndex,
                endIndex = cleaned.Length - 1,
                effect = unclosedTag.effect
            };
            ranges.Add(range);
            Debug.LogWarning($"AnimatedText: Auto-closed unclosed tag '{unclosedTag.tagName}' from {unclosedTag.startIndex} to end");
        }

        // Build per-character effect array with proper overlapping support
        perCharEffects = new Effect[cleaned.Length];
        
        // Sort ranges by start index to process them in order
        ranges.Sort((a, b) => a.startIndex.CompareTo(b.startIndex));
        
        foreach (var range in ranges)
        {
            for (int i = range.startIndex; i <= range.endIndex && i < perCharEffects.Length; i++)
            {
                // Use bitwise OR to combine multiple effects on the same character
                perCharEffects[i] |= range.effect;
            }
        }

        hasEffects = ranges.Count > 0;
        effectRanges = ranges;
        
        Debug.Log($"AnimatedText: Applied {ranges.Count} effect ranges to {cleaned.Length} characters");
        
        // Debug: Show per-character effects
        if (hasEffects && Debug.isDebugBuild)
        {
            for (int i = 0; i < Mathf.Min(perCharEffects.Length, 20); i++) // Limit debug output
            {
                if (perCharEffects[i] != Effect.None)
                {
                    Debug.Log($"AnimatedText: Char {i} ('{(i < cleaned.Length ? cleaned[i] : '?')}'): {perCharEffects[i]}");
                }
            }
        }

        return cleaned;
    }

    private Effect TagToEffect(string tagName)
    {
        return tagName switch
        {
            "wavy"    => Effect.Wavy,
            "shake"   => Effect.Shake,
            "pulse"   => Effect.Pulse,
            "rainbow" => Effect.Rainbow,
            _         => Effect.None
        };
    }

    private Effect GetEffectForChar(int charIndex)
    {
        if (perCharEffects == null || charIndex < 0 || charIndex >= perCharEffects.Length)
            return Effect.None;
        return perCharEffects[charIndex];
    }
    #endregion

    #region Vertex Effects
    private void ApplyWavy(Vector3[] verts, int vi, int charIndex)
    {
        float offset = Mathf.Sin(Time.time * wavySpeed + charIndex * wavyFrequency) * wavyAmplitude;
        Vector3 delta = new Vector3(0f, offset, 0f);
        verts[vi + 0] += delta;
        verts[vi + 1] += delta;
        verts[vi + 2] += delta;
        verts[vi + 3] += delta;
    }

    private void ApplyShake(Vector3[] verts, int vi)
    {
        // Use a high-frequency hash so each char shakes independently
        float seed = Time.time * shakeSpeed;
        Vector3 delta = new Vector3(
            (Mathf.PerlinNoise(seed + vi, 0f) - 0.5f) * 2f * shakeMagnitude,
            (Mathf.PerlinNoise(0f, seed + vi) - 0.5f) * 2f * shakeMagnitude,
            0f
        );
        verts[vi + 0] += delta;
        verts[vi + 1] += delta;
        verts[vi + 2] += delta;
        verts[vi + 3] += delta;
    }

    private void ApplyPulse(Vector3[] verts, int vi, Vector3 center)
    {
        float scale = Mathf.Lerp(pulseMin, pulseMax, (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f);
        for (int j = 0; j < 4; j++)
            verts[vi + j] = center + (verts[vi + j] - center) * scale;
    }

    private void ApplyRainbow(Color32[] colors, int vi, int charIndex)
    {
        float hue = Mathf.Repeat(Time.time * rainbowSpeed + charIndex * rainbowSpread, 1f);
        Color32 c = Color.HSVToRGB(hue, 1f, 1f);
        colors[vi + 0] = c;
        colors[vi + 1] = c;
        colors[vi + 2] = c;
        colors[vi + 3] = c;
    }
    #endregion
}

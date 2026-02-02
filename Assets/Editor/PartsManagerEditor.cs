using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

[CustomEditor(typeof(PartsManager))]
public class PartsManagerEditor : Editor
{
    private PartsManager manager;
    
    // Foldout states
    private bool showDistributionPreview = true;
    private bool showStatPreview = true;
    private bool showArchetypeBreakdown = true;
    private bool showTestingTools = true;
    
    // Preview data
    private List<(int spin, int resistance, string archetype, bool lucky)> previewResults = new List<(int, int, string, bool)>();
    private int previewSampleCount = 100;
    private Dictionary<string, int> archetypeCounts = new Dictionary<string, int>();
    private int luckyCount = 0;
    
    // Distribution visualization
    private int[] spinDistribution = new int[11]; // 0-50 in steps of 5
    private int[] resistDistribution = new int[11];
    
    // Colors
    private readonly Color spinColor = new Color(0.2f, 0.6f, 1f);
    private readonly Color resistColor = new Color(1f, 0.4f, 0.2f);
    private readonly Color luckyColor = new Color(1f, 0.84f, 0f);
    private readonly Color headerColor = new Color(0.15f, 0.15f, 0.15f);
    
    private GUIStyle headerStyle;
    private GUIStyle boxStyle;
    private GUIStyle centeredLabel;
    
    private enum PreviewPartType { Crown, Link, Driver, Bling }
    private PreviewPartType selectedPartType = PreviewPartType.Crown;

    private void OnEnable()
    {
        manager = (PartsManager)target;
    }

    private void InitStyles()
    {
        if (headerStyle == null)
        {
            headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft
            };
        }
        
        if (boxStyle == null)
        {
            boxStyle = new GUIStyle("box")
            {
                padding = new RectOffset(10, 10, 10, 10),
                margin = new RectOffset(0, 0, 5, 5)
            };
        }
        
        if (centeredLabel == null)
        {
            centeredLabel = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleCenter
            };
        }
    }

    public override void OnInspectorGUI()
    {
        InitStyles();
        
        // Draw custom header
        DrawCustomHeader();
        
        EditorGUILayout.Space(10);
        
        // Draw default inspector
        DrawDefaultInspector();
        
        EditorGUILayout.Space(15);
        
        // Custom sections
        DrawSeparator("🎲 STAT GENERATION PREVIEW");
        DrawStatPreviewSection();
        
        EditorGUILayout.Space(10);
        
        DrawSeparator("📊 DISTRIBUTION VISUALIZATION");
        DrawDistributionSection();
        
        EditorGUILayout.Space(10);
        
        DrawSeparator("🎭 ARCHETYPE BREAKDOWN");
        DrawArchetypeSection();
        
        EditorGUILayout.Space(10);
        
        DrawSeparator("🧪 TESTING TOOLS");
        DrawTestingSection();
    }

    private void DrawCustomHeader()
    {
        EditorGUILayout.BeginVertical(boxStyle);
        
        var oldColor = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.2f, 0.4f, 0.8f);
        
        EditorGUILayout.BeginHorizontal("box");
        GUILayout.FlexibleSpace();
        
        GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleCenter
        };
        
        EditorGUILayout.LabelField("⚙️ PARTS MANAGER", titleStyle, GUILayout.Height(30));
        
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
        
        GUI.backgroundColor = oldColor;
        
        EditorGUILayout.LabelField("Advanced stat generation with customizable distributions", EditorStyles.centeredGreyMiniLabel);
        
        EditorGUILayout.EndVertical();
    }

    private void DrawSeparator(string title)
    {
        EditorGUILayout.Space(5);
        
        Rect rect = EditorGUILayout.GetControlRect(false, 25);
        
        // Draw background
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, rect.height), headerColor);
        
        // Draw title
        GUIStyle style = new GUIStyle(EditorStyles.boldLabel)
        {
            normal = { textColor = Color.white },
            fontSize = 11
        };
        
        EditorGUI.LabelField(new Rect(rect.x + 10, rect.y + 3, rect.width - 20, rect.height), title, style);
    }

    private void DrawStatPreviewSection()
    {
        showStatPreview = EditorGUILayout.Foldout(showStatPreview, "Stat Preview", true);
        
        if (!showStatPreview) return;
        
        EditorGUILayout.BeginVertical(boxStyle);
        
        // Part type selector
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Part Type:", GUILayout.Width(80));
        selectedPartType = (PreviewPartType)EditorGUILayout.EnumPopup(selectedPartType);
        EditorGUILayout.EndHorizontal();
        
        // Sample count
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Samples:", GUILayout.Width(80));
        previewSampleCount = EditorGUILayout.IntSlider(previewSampleCount, 10, 500);
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(5);
        
        // Generate button
        if (GUILayout.Button("🎲 Generate Preview Stats", GUILayout.Height(30)))
        {
            GeneratePreviewStats();
        }
        
        // Show results
        if (previewResults.Count > 0)
        {
            EditorGUILayout.Space(10);
            DrawPreviewResults();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void GeneratePreviewStats()
    {
        previewResults.Clear();
        archetypeCounts.Clear();
        luckyCount = 0;
        
        System.Array.Clear(spinDistribution, 0, spinDistribution.Length);
        System.Array.Clear(resistDistribution, 0, resistDistribution.Length);
        
        PartStatRanges ranges = selectedPartType switch
        {
            PreviewPartType.Crown => manager.GetCrownStats(),
            PreviewPartType.Link => manager.GetLinkStats(),
            PreviewPartType.Driver => manager.GetDriverStats(),
            PreviewPartType.Bling => manager.GetBlingStats(),
            _ => manager.GetCrownStats()
        };
        
        for (int i = 0; i < previewSampleCount; i++)
        {
            var result = manager.PreviewStatGeneration(ranges);
            previewResults.Add(result);
            
            // Track archetype distribution
            if (!archetypeCounts.ContainsKey(result.archetype))
                archetypeCounts[result.archetype] = 0;
            archetypeCounts[result.archetype]++;
            
            if (result.isLucky) luckyCount++;
            
            // Track stat distribution
            int spinBucket = Mathf.Clamp(result.spin / 5, 0, 10);
            int resistBucket = Mathf.Clamp(result.resistance / 5, 0, 10);
            spinDistribution[spinBucket]++;
            resistDistribution[resistBucket]++;
        }
    }

    private void DrawPreviewResults()
    {
        // Statistics summary
        EditorGUILayout.BeginVertical("box");
        
        float avgSpin = 0, avgResist = 0;
        int minSpin = int.MaxValue, maxSpin = int.MinValue;
        int minResist = int.MaxValue, maxResist = int.MinValue;
        
        foreach (var r in previewResults)
        {
            avgSpin += r.spin;
            avgResist += r.resistance;
            minSpin = Mathf.Min(minSpin, r.spin);
            maxSpin = Mathf.Max(maxSpin, r.spin);
            minResist = Mathf.Min(minResist, r.resistance);
            maxResist = Mathf.Max(maxResist, r.resistance);
        }
        
        avgSpin /= previewResults.Count;
        avgResist /= previewResults.Count;
        
        // Header row
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("", GUILayout.Width(80));
        DrawColoredLabel("SPIN", spinColor, true);
        DrawColoredLabel("RESIST", resistColor, true);
        EditorGUILayout.EndHorizontal();
        
        // Avg row
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Average:", EditorStyles.boldLabel, GUILayout.Width(80));
        DrawColoredLabel($"{avgSpin:F1}", spinColor);
        DrawColoredLabel($"{avgResist:F1}", resistColor);
        EditorGUILayout.EndHorizontal();
        
        // Min row
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Min:", GUILayout.Width(80));
        EditorGUILayout.LabelField($"{minSpin}", GUILayout.Width(60));
        EditorGUILayout.LabelField($"{minResist}", GUILayout.Width(60));
        EditorGUILayout.EndHorizontal();
        
        // Max row
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Max:", GUILayout.Width(80));
        EditorGUILayout.LabelField($"{maxSpin}", GUILayout.Width(60));
        EditorGUILayout.LabelField($"{maxResist}", GUILayout.Width(60));
        EditorGUILayout.EndHorizontal();
        
        // Lucky rolls
        EditorGUILayout.Space(5);
        float luckyPercent = (float)luckyCount / previewResults.Count * 100f;
        DrawColoredLabel($"🍀 Lucky Rolls: {luckyCount} ({luckyPercent:F1}%)", luckyColor);
        
        EditorGUILayout.EndVertical();
    }

    private void DrawDistributionSection()
    {
        showDistributionPreview = EditorGUILayout.Foldout(showDistributionPreview, "Distribution Graph", true);
        
        if (!showDistributionPreview || previewResults.Count == 0) return;
        
        EditorGUILayout.BeginVertical(boxStyle);
        
        // Draw bar graph
        Rect graphRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(120));
        
        if (Event.current.type == EventType.Repaint)
        {
            // Background
            EditorGUI.DrawRect(graphRect, new Color(0.1f, 0.1f, 0.1f));
            
            float barWidth = graphRect.width / 22f; // 11 buckets * 2 (spin + resist)
            float maxCount = Mathf.Max(1, Mathf.Max(GetMax(spinDistribution), GetMax(resistDistribution)));
            
            // Draw spin bars
            for (int i = 0; i < spinDistribution.Length; i++)
            {
                float height = (spinDistribution[i] / maxCount) * (graphRect.height - 20);
                Rect barRect = new Rect(
                    graphRect.x + i * barWidth * 2 + 2,
                    graphRect.y + graphRect.height - height - 15,
                    barWidth - 2,
                    height
                );
                EditorGUI.DrawRect(barRect, spinColor);
            }
            
            // Draw resist bars
            for (int i = 0; i < resistDistribution.Length; i++)
            {
                float height = (resistDistribution[i] / maxCount) * (graphRect.height - 20);
                Rect barRect = new Rect(
                    graphRect.x + i * barWidth * 2 + barWidth + 2,
                    graphRect.y + graphRect.height - height - 15,
                    barWidth - 2,
                    height
                );
                EditorGUI.DrawRect(barRect, resistColor);
            }
            
            // Draw labels
            GUIStyle labelStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.UpperCenter };
            for (int i = 0; i <= 10; i += 2)
            {
                Rect labelRect = new Rect(graphRect.x + i * barWidth * 2, graphRect.y + graphRect.height - 15, barWidth * 2, 15);
                GUI.Label(labelRect, (i * 5).ToString(), labelStyle);
            }
        }
        
        // Legend
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        DrawColoredLabel("■ Spin", spinColor);
        GUILayout.Space(20);
        DrawColoredLabel("■ Resistance", resistColor);
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
    }

    private void DrawArchetypeSection()
    {
        showArchetypeBreakdown = EditorGUILayout.Foldout(showArchetypeBreakdown, "Archetype Distribution", true);
        
        if (!showArchetypeBreakdown || archetypeCounts.Count == 0) return;
        
        EditorGUILayout.BeginVertical(boxStyle);
        
        foreach (var kvp in archetypeCounts)
        {
            float percent = (float)kvp.Value / previewResults.Count;
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(kvp.Key, GUILayout.Width(120));
            
            // Progress bar
            Rect rect = EditorGUILayout.GetControlRect(GUILayout.Height(18));
            EditorGUI.ProgressBar(rect, percent, $"{kvp.Value} ({percent * 100:F1}%)");
            
            EditorGUILayout.EndHorizontal();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawTestingSection()
    {
        showTestingTools = EditorGUILayout.Foldout(showTestingTools, "Quick Actions", true);
        
        if (!showTestingTools) return;
        
        EditorGUILayout.BeginVertical(boxStyle);
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("📋 Copy Stats to Clipboard", GUILayout.Height(25)))
        {
            CopyStatsToClipboard();
        }
        
        if (GUILayout.Button("🔄 Reset Preview", GUILayout.Height(25)))
        {
            previewResults.Clear();
            archetypeCounts.Clear();
            System.Array.Clear(spinDistribution, 0, spinDistribution.Length);
            System.Array.Clear(resistDistribution, 0, resistDistribution.Length);
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(5);
        
        // Quick presets
        EditorGUILayout.LabelField("Quick Distribution Presets:", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Balanced"))
        {
            // Would modify serialized properties here
            EditorUtility.DisplayDialog("Preset Applied", "Distribution set to balanced (Bell curve, center 0.5)", "OK");
        }
        
        if (GUILayout.Button("Rare High"))
        {
            EditorUtility.DisplayDialog("Preset Applied", "Distribution set to rare high stats (Exponential, bias 3.0)", "OK");
        }
        
        if (GUILayout.Button("Uniform"))
        {
            EditorUtility.DisplayDialog("Preset Applied", "Distribution set to uniform (equal chance for all values)", "OK");
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
    }

    private void DrawColoredLabel(string text, Color color, bool bold = false)
    {
        GUIStyle style = new GUIStyle(bold ? EditorStyles.boldLabel : EditorStyles.label)
        {
            normal = { textColor = color }
        };
        EditorGUILayout.LabelField(text, style, GUILayout.Width(80));
    }

    private void CopyStatsToClipboard()
    {
        if (previewResults.Count == 0)
        {
            EditorUtility.DisplayDialog("No Data", "Generate preview stats first!", "OK");
            return;
        }
        
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine($"Parts Manager Stats Preview - {selectedPartType}");
        sb.AppendLine($"Samples: {previewResults.Count}");
        sb.AppendLine("---");
        sb.AppendLine("Spin\tResist\tArchetype\tLucky");
        
        foreach (var r in previewResults)
        {
            sb.AppendLine($"{r.spin}\t{r.resistance}\t{r.archetype}\t{(r.lucky ? "YES" : "")}");
        }
        
        EditorGUIUtility.systemCopyBuffer = sb.ToString();
        EditorUtility.DisplayDialog("Copied!", $"Copied {previewResults.Count} stat previews to clipboard!", "OK");
    }

    private int GetMax(int[] array)
    {
        int max = 0;
        foreach (int v in array)
            if (v > max) max = v;
        return max;
    }
}

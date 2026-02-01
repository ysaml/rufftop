using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Reflection;

#if UNITY_EDITOR
using UnityEditor;

/// <summary>
/// Editor utility to quickly create a Debug Panel UI in the scene
/// </summary>
public class DebugPanelCreator : EditorWindow
{
    [MenuItem("Tools/Create Debug Panel")]
    public static void CreateDebugPanel()
    {
        // Find or create Canvas
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // Create Debug Panel
        GameObject debugPanelObj = new GameObject("DebugPanel");
        debugPanelObj.transform.SetParent(canvas.transform, false);
        
        RectTransform panelRect = debugPanelObj.AddComponent<RectTransform>();
        Image panelImage = debugPanelObj.AddComponent<Image>();
        panelImage.color = new Color(0, 0, 0, 0.85f);
        
        // Set panel size and position (top-right corner)
        panelRect.anchorMin = new Vector2(1, 1);
        panelRect.anchorMax = new Vector2(1, 1);
        panelRect.pivot = new Vector2(1, 1);
        panelRect.sizeDelta = new Vector2(400, 600);
        panelRect.anchoredPosition = new Vector2(-10, -10);

        // Create Debug Info Text
        GameObject debugInfoObj = new GameObject("DebugInfoText");
        debugInfoObj.transform.SetParent(debugPanelObj.transform, false);
        
        RectTransform infoRect = debugInfoObj.AddComponent<RectTransform>();
        TextMeshProUGUI infoText = debugInfoObj.AddComponent<TextMeshProUGUI>();
        
        infoRect.anchorMin = new Vector2(0, 0);
        infoRect.anchorMax = new Vector2(1, 1);
        infoRect.sizeDelta = Vector2.zero;
        infoRect.offsetMin = new Vector2(10, 10);
        infoRect.offsetMax = new Vector2(-10, -10);
        
        infoText.fontSize = 14;
        infoText.color = Color.white;
        infoText.alignment = TextAlignmentOptions.TopLeft;
        infoText.text = "Debug Info";

        // Create Buttons Container
        GameObject buttonsContainerObj = new GameObject("ButtonsContainer");
        buttonsContainerObj.transform.SetParent(debugPanelObj.transform, false);
        
        RectTransform containerRect = buttonsContainerObj.AddComponent<RectTransform>();
        VerticalLayoutGroup layoutGroup = buttonsContainerObj.AddComponent<VerticalLayoutGroup>();
        
        containerRect.anchorMin = new Vector2(0, 0);
        containerRect.anchorMax = new Vector2(1, 0);
        containerRect.pivot = new Vector2(0.5f, 0);
        containerRect.sizeDelta = new Vector2(-20, 250);
        containerRect.anchoredPosition = new Vector2(0, 10);
        
        layoutGroup.padding = new RectOffset(10, 10, 10, 10);
        layoutGroup.spacing = 5;
        layoutGroup.childAlignment = TextAnchor.UpperCenter;
        layoutGroup.childControlWidth = true;
        layoutGroup.childControlHeight = false;
        layoutGroup.childForceExpandWidth = true;
        layoutGroup.childForceExpandHeight = false;

        // Create buttons
        Button startGameBtn = CreateButton(buttonsContainerObj.transform, "StartGameButton", "Start Game (F2)");
        Button resetArenaBtn = CreateButton(buttonsContainerObj.transform, "ResetArenaButton", "Reset Arena (F3)");
        Button skipCountdownBtn = CreateButton(buttonsContainerObj.transform, "SkipCountdownButton", "Skip Countdown");
        Button forceWinnerBtn = CreateButton(buttonsContainerObj.transform, "ForceWinnerButton", "Force Winner Check");
        Button toggleTimeScaleBtn = CreateButton(buttonsContainerObj.transform, "ToggleTimeScaleButton", "Toggle Time Scale (F4)");
        Button spawnAllBtn = CreateButton(buttonsContainerObj.transform, "SpawnAllPlayersButton", "Spawn All Players");
        Button clearAllBtn = CreateButton(buttonsContainerObj.transform, "ClearAllPlayersButton", "Clear All Players");

        // Create DebugSystemManager GameObject
        GameObject debugManagerObj = new GameObject("DebugSystemManager");
        
        // Use reflection to add the component (avoids Editor/Runtime script dependency issues)
        Type debugManagerType = Type.GetType("DebugSystemManager, Assembly-CSharp");
        if (debugManagerType == null)
        {
            Debug.LogError("DebugSystemManager class not found! Make sure DebugManager.cs exists and is compiled.");
            return;
        }
        
        Component debugManager = debugManagerObj.AddComponent(debugManagerType);

        // Use SerializedObject to set private fields
        SerializedObject so = new SerializedObject(debugManager);
        so.FindProperty("debugPanel").objectReferenceValue = debugPanelObj;
        so.FindProperty("debugInfoText").objectReferenceValue = infoText;
        so.FindProperty("startGameButton").objectReferenceValue = startGameBtn;
        so.FindProperty("resetArenaButton").objectReferenceValue = resetArenaBtn;
        so.FindProperty("skipCountdownButton").objectReferenceValue = skipCountdownBtn;
        so.FindProperty("forceWinnerButton").objectReferenceValue = forceWinnerBtn;
        so.FindProperty("toggleTimeScaleButton").objectReferenceValue = toggleTimeScaleBtn;
        so.FindProperty("spawnAllPlayersButton").objectReferenceValue = spawnAllBtn;
        so.FindProperty("clearAllPlayersButton").objectReferenceValue = clearAllBtn;
        so.FindProperty("enableDebugMode").boolValue = true;
        so.FindProperty("showDebugInfo").boolValue = true;
        so.ApplyModifiedProperties();

        // Hide the panel by default
        debugPanelObj.SetActive(false);

        Debug.Log("Debug Panel created successfully! Press F1 in Play Mode to toggle it.");
        Selection.activeGameObject = debugManagerObj;
    }

    private static Button CreateButton(Transform parent, string name, string text)
    {
        GameObject buttonObj = new GameObject(name);
        buttonObj.transform.SetParent(parent, false);
        
        RectTransform buttonRect = buttonObj.AddComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(0, 30);
        
        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.color = new Color(0.2f, 0.2f, 0.2f, 1f);
        
        Button button = buttonObj.AddComponent<Button>();
        
        // Create button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);
        
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        
        TextMeshProUGUI buttonText = textObj.AddComponent<TextMeshProUGUI>();
        buttonText.text = text;
        buttonText.fontSize = 14;
        buttonText.color = Color.white;
        buttonText.alignment = TextAlignmentOptions.Center;
        
        return button;
    }
}
#endif

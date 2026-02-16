using UnityEngine;
using System.Text;

/// <summary>
/// Simple on-screen debug overlay that can be toggled with a hotkey
/// Useful for quick debugging without UI setup
/// </summary>
public class DebugOverlay : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private KeyCode toggleKey = KeyCode.F12;
    [SerializeField] private bool showOnStart = false;
    [SerializeField] private int fontSize = 14;
    
    private bool isVisible = false;
    private GUIStyle style;
    private Rect windowRect = new Rect(10, 10, 400, 300);
    
    private void Start()
    {
        isVisible = showOnStart;
        
        // Setup GUI style
        style = new GUIStyle();
        style.fontSize = fontSize;
        style.normal.textColor = Color.white;
        style.padding = new RectOffset(10, 10, 10, 10);
        style.wordWrap = true;
    }
    
    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            isVisible = !isVisible;
        }
    }
    
    private void OnGUI()
    {
        if (!isVisible) return;
        
        // Draw semi-transparent background
        GUI.backgroundColor = new Color(0, 0, 0, 0.8f);
        windowRect = GUI.Window(0, windowRect, DrawDebugWindow, "Debug Overlay (F12)");
    }
    
    private void DrawDebugWindow(int windowID)
    {
        GUILayout.BeginVertical();
        
        // Display debug information
        StringBuilder info = new StringBuilder();
        
        if (GameManager.Instance != null)
        {
            info.AppendLine($"<b>Game State:</b> {GameManager.Instance.CurrentState}");
            info.AppendLine($"<b>Paused:</b> {GameManager.Instance.IsPaused}");
            info.AppendLine($"<b>Has Winner:</b> {GameManager.Instance.HasWinner}");
            info.AppendLine($"<b>Is Checking:</b> {GameManager.Instance.IsChecking}");
            info.AppendLine();
        }
        
        info.AppendLine($"<b>Time Scale:</b> {Time.timeScale:F2}x");
        info.AppendLine($"<b>FPS:</b> {(1f / Time.unscaledDeltaTime):F0}");
        info.AppendLine();
        
        var spawnManager = GameManager.Instance?.PlayerSpawnManager;
        if (spawnManager != null)
        {
            info.AppendLine($"<b>Active Players:</b> {spawnManager.GetCurrentPlayerCount}");
            
            var players = spawnManager.GetAllPlayerSelectUIs();
            if (players != null)
            {
                int readyCount = 0;
                int spinningCount = 0;
                
                foreach (var player in players)
                {
                    if (player != null)
                    {
                        if (player.IsReady()) readyCount++;
                        var bey = player.GetMainBey();
                        if (bey != null && bey.CurrentState == BeyState.Spinning)
                            spinningCount++;
                    }
                }
                
                info.AppendLine($"<b>Ready Players:</b> {readyCount}");
                info.AppendLine($"<b>Spinning Beys:</b> {spinningCount}");
            }
        }
        
        GUILayout.Label(info.ToString(), style);
        
        GUILayout.FlexibleSpace();
        
        // Quick action buttons
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Start Game", GUILayout.Height(30)))
        {
            DebugManager.Instance?.QuickStartGame();
        }
        if (GUILayout.Button("Reset", GUILayout.Height(30)))
        {
            DebugManager.Instance?.QuickResetArena();
        }
        GUILayout.EndHorizontal();
        
        GUILayout.EndVertical();
        
        // Make window draggable
        GUI.DragWindow();
    }
}

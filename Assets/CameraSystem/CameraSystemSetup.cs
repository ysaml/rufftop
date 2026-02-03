using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Quick setup wizard for the camera system
/// Helps configure all components with sensible defaults
/// </summary>
public class CameraSystemSetup : MonoBehaviour
{
    [Header("Quick Setup")]
    [SerializeField] private bool setupOnStart = false;
    
    [Header("Arena Settings")]
    [SerializeField] private Transform arenaCenter;
    [SerializeField] private float arenaRadius = 15f;
    
    [Header("Auto-Create Components")]
    [SerializeField] private bool createCinematicDirector = true;
    [SerializeField] private bool createGameManagerBridge = true;
    [SerializeField] private bool createImpactTriggers = true;
    [SerializeField] private bool createPostProcessing = false;
    
    void Start()
    {
        if (setupOnStart)
        {
            SetupCameraSystem();
        }
    }
    
    /// <summary>
    /// Sets up the entire camera system with default configuration
    /// </summary>
    [ContextMenu("Setup Camera System")]
    public void SetupCameraSystem()
    {
        // Get or create main camera controller
        var controller = FindFirstObjectByType<AdvancedCameraController>();
        if (controller == null)
        {
            var mainCam = Camera.main;
            if (mainCam != null)
            {
                controller = mainCam.gameObject.AddComponent<AdvancedCameraController>();
                Debug.Log("Added AdvancedCameraController to main camera");
            }
            else
            {
                Debug.LogError("No main camera found!");
                return;
            }
        }
        
        // Create cinematic director
        if (createCinematicDirector)
        {
            var director = FindFirstObjectByType<CinematicCameraDirector>();
            if (director == null)
            {
                var go = new GameObject("Cinematic Camera Director");
                director = go.AddComponent<CinematicCameraDirector>();
                Debug.Log("Created CinematicCameraDirector");
            }
        }
        
        // Create game manager bridge
        if (createGameManagerBridge)
        {
            var bridge = FindFirstObjectByType<CameraGameManagerBridge>();
            if (bridge == null)
            {
                var go = new GameObject("Camera GameManager Bridge");
                bridge = go.AddComponent<CameraGameManagerBridge>();
                Debug.Log("Created CameraGameManagerBridge");
            }
        }
        
        // Add impact triggers to beys
        if (createImpactTriggers)
        {
            var beys = FindObjectsByType<BeyMovement>(FindObjectsSortMode.None);
            foreach (var bey in beys)
            {
                if (bey.GetComponent<CameraImpactTrigger>() == null)
                {
                    bey.gameObject.AddComponent<CameraImpactTrigger>();
                    Debug.Log($"Added CameraImpactTrigger to {bey.name}");
                }
            }
        }
        
        // Create post processing handler
        if (createPostProcessing)
        {
            var pp = FindFirstObjectByType<CameraPostProcessing>();
            if (pp == null)
            {
                var go = new GameObject("Camera Post Processing");
                pp = go.AddComponent<CameraPostProcessing>();
                Debug.Log("Created CameraPostProcessing");
            }
        }
        
        Debug.Log("Camera System setup complete!");
    }
    
    /// <summary>
    /// Creates default camera presets
    /// </summary>
    [ContextMenu("Create Default Presets")]
    public void CreateDefaultPresets()
    {
#if UNITY_EDITOR
        // Create folder if needed
        if (!AssetDatabase.IsValidFolder("Assets/CameraSystem/Presets"))
        {
            AssetDatabase.CreateFolder("Assets/CameraSystem", "Presets");
        }
        
        // In-Game preset
        var inGame = ScriptableObject.CreateInstance<CameraPreset>();
        inGame.positionOffset = new Vector3(0f, 10f, -15f);
        inGame.smoothTime = 0.25f;
        inGame.rotationSpeed = 5f;
        inGame.minZoom = 5f;
        inGame.maxZoom = 20f;
        inGame.dynamicZoom = true;
        inGame.usePrediction = true;
        inGame.predictionTime = 0.3f;
        AssetDatabase.CreateAsset(inGame, "Assets/CameraSystem/Presets/InGame_Preset.asset");
        
        // Victory preset
        var victory = ScriptableObject.CreateInstance<CameraPreset>();
        victory.enableOrbit = true;
        victory.orbitSpeed = 25f;
        victory.orbitRadius = 8f;
        victory.orbitHeight = 4f;
        victory.lookAtTargets = true;
        victory.minZoom = 4f;
        victory.maxZoom = 8f;
        AssetDatabase.CreateAsset(victory, "Assets/CameraSystem/Presets/Victory_Preset.asset");
        
        // Replay preset
        var replay = ScriptableObject.CreateInstance<CameraPreset>();
        replay.enableOrbit = true;
        replay.orbitSpeed = 45f;
        replay.orbitRadius = 12f;
        replay.orbitHeight = 6f;
        replay.orbitBobbing = true;
        replay.bobAmplitude = 1.5f;
        replay.bobFrequency = 0.3f;
        AssetDatabase.CreateAsset(replay, "Assets/CameraSystem/Presets/Replay_Preset.asset");
        
        // Main Menu preset
        var mainMenu = ScriptableObject.CreateInstance<CameraPreset>();
        mainMenu.useFixedPosition = true;
        mainMenu.fixedPosition = new Vector3(0f, 5f, -15f);
        mainMenu.fixedRotation = new Vector3(15f, 0f, 0f);
        mainMenu.lookAtTargets = false;
        AssetDatabase.CreateAsset(mainMenu, "Assets/CameraSystem/Presets/MainMenu_Preset.asset");
        
        // Character Select preset
        var charSelect = ScriptableObject.CreateInstance<CameraPreset>();
        charSelect.useFixedPosition = true;
        charSelect.fixedPosition = new Vector3(0f, 8f, -12f);
        charSelect.fixedRotation = new Vector3(25f, 0f, 0f);
        charSelect.lookAtTargets = false;
        AssetDatabase.CreateAsset(charSelect, "Assets/CameraSystem/Presets/CharacterSelect_Preset.asset");
        
        // Shake presets
        var lightShake = ScriptableObject.CreateInstance<ShakePreset>();
        lightShake.duration = 0.15f;
        lightShake.positionMagnitude = 0.2f;
        lightShake.rotationMagnitude = 1f;
        lightShake.frequency = 30f;
        AssetDatabase.CreateAsset(lightShake, "Assets/CameraSystem/Presets/LightShake_Preset.asset");
        
        var mediumShake = ScriptableObject.CreateInstance<ShakePreset>();
        mediumShake.duration = 0.3f;
        mediumShake.positionMagnitude = 0.5f;
        mediumShake.rotationMagnitude = 3f;
        mediumShake.frequency = 25f;
        AssetDatabase.CreateAsset(mediumShake, "Assets/CameraSystem/Presets/MediumShake_Preset.asset");
        
        var heavyShake = ScriptableObject.CreateInstance<ShakePreset>();
        heavyShake.duration = 0.5f;
        heavyShake.positionMagnitude = 1f;
        heavyShake.rotationMagnitude = 8f;
        heavyShake.frequency = 20f;
        AssetDatabase.CreateAsset(heavyShake, "Assets/CameraSystem/Presets/HeavyShake_Preset.asset");
        
        var explosiveShake = ScriptableObject.CreateInstance<ShakePreset>();
        explosiveShake.duration = 0.8f;
        explosiveShake.positionMagnitude = 1.5f;
        explosiveShake.rotationMagnitude = 12f;
        explosiveShake.frequency = 35f;
        explosiveShake.chromaticAberration = true;
        explosiveShake.chromaticIntensity = 0.5f;
        AssetDatabase.CreateAsset(explosiveShake, "Assets/CameraSystem/Presets/ExplosiveShake_Preset.asset");
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log("Created default camera presets in Assets/CameraSystem/Presets/");
#else
        Debug.Log("Preset creation only available in Editor");
#endif
    }
    
    /// <summary>
    /// Creates a secondary camera rig for render textures
    /// </summary>
    [ContextMenu("Create Secondary Camera Rig")]
    public void CreateSecondaryCameraRig()
    {
        // Create camera object
        var rigGO = new GameObject("Secondary Camera Rig");
        rigGO.transform.SetParent(transform);
        
        // Add camera
        var cam = rigGO.AddComponent<Camera>();
        cam.orthographic = Camera.main?.orthographic ?? true;
        cam.orthographicSize = Camera.main?.orthographicSize ?? 10f;
        cam.depth = Camera.main != null ? Camera.main.depth - 1 : -1;
        cam.enabled = false;
        
        // Create render texture
        var rt = new RenderTexture(512, 512, 24);
        rt.name = "SecondaryCamera_RT";
        cam.targetTexture = rt;
        
        Debug.Log("Created secondary camera rig. Assign the RenderTexture to a RawImage for display.");
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(CameraSystemSetup))]
public class CameraSystemSetupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        var setup = (CameraSystemSetup)target;
        
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Setup Camera System", GUILayout.Height(30)))
        {
            setup.SetupCameraSystem();
        }
        
        if (GUILayout.Button("Create Default Presets", GUILayout.Height(25)))
        {
            setup.CreateDefaultPresets();
        }
        
        if (GUILayout.Button("Create Secondary Camera Rig", GUILayout.Height(25)))
        {
            setup.CreateSecondaryCameraRig();
        }
        
        EditorGUILayout.Space(5);
        EditorGUILayout.HelpBox(
            "1. Click 'Setup Camera System' to add all components\n" +
            "2. Click 'Create Default Presets' to generate ScriptableObjects\n" +
            "3. Assign presets to the AdvancedCameraController\n" +
            "4. Optionally add secondary cameras for UI render textures",
            MessageType.Info);
    }
}
#endif

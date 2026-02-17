using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using SmallHedge.SoundManager;
using UnityEngine.UI;
using UnityEngine.Audio;

public class MainMenuSelectUI : MonoBehaviour
{
    #region Serialized Fields
    [Header("UI Elements")]
    [SerializeField] private GameObject mainMenuUI;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private List<MenuOption> menuOptions = new List<MenuOption>();
    [SerializeField] private GameObject selectionIndicator;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private GameObject optionsHolder;

    [Header("Settings UI")]
    // [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TextMeshProUGUI masterVolumeText;
    [SerializeField] private TextMeshProUGUI musicVolumeText;
    [SerializeField] private TextMeshProUGUI sfxVolumeText;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    // [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Toggle vsyncToggle;
    [SerializeField] private AudioMixer audioMixer;
    
    [Header("Settings")]
    [SerializeField] private float inputDeadzone = 0.5f;
    [SerializeField] private float shakeDuration = 0.2f;
    [SerializeField] private float shakeMagnitude = 1.5f;
    [SerializeField] private Color selectedColor = Color.yellow;
    [SerializeField] private Color normalColor = Color.white;
    #endregion

    #region Menu Option Class
    [System.Serializable]
    public class MenuOption
    {
        public string optionName = "Option";
        public GameObject optionUI;
        public TextMeshProUGUI optionText;
        public MenuAction action;
        public bool enabled = true;
        public bool hasSubmenu = false;
        public List<MenuOption> submenuOptions = new();
    }

    public enum MenuAction
    {
        StartGame,
        SinglePlayer,
        LocalMultiplayer,
        OnlineMultiplayer,
        Settings,
        Graphics,
        Audio,
        Controls,
        Credits,
        Quit,
        Custom,
        Back,
        // Graphics settings
        Resolution,
        Quality,
        Fullscreen,
        VSync,
        // Audio settings
        MasterVolume,
        MusicVolume,
        SFXVolume,
        // Battle mode settings
        StockBattle,
        TimedBattle,
        StockValue,
        TimeValue,
        StartMatch
    }
    #endregion

    #region Private Fields
    private int currentSelection = 0;
    private Coroutine shakeCoroutine;
    private PlayerInput linkedPlayer;

    private bool isConnected = false;
    
    // Submenu system
    private Stack<List<MenuOption>> menuStack = new();
    private List<MenuOption> currentMenuOptions;
    private bool isInSubmenu = false;

    // Settings
    private Resolution[] availableResolutions;
    private int currentResolutionIndex = 0;
    private bool isInSettingsPanel = false;

    // Battle mode selection
    private System.Action pendingGameStartAction;
    private int pendingStockCount = 3;
    private int pendingTimeDuration = 120;
    private int currentSettingIndex = 0;
    private SettingsType currentSettingsType = SettingsType.None;
    
    // Settings navigation arrays
    private Component[] currentSettingsElements;
    private string[] currentSettingsLabels;

    // PlayerPrefs keys
    private const string MASTER_VOLUME_KEY = "MasterVolume";
    private const string MUSIC_VOLUME_KEY = "MusicVolume";
    private const string SFX_VOLUME_KEY = "SFXVolume";
    private const string RESOLUTION_KEY = "Resolution";
    private const string QUALITY_KEY = "Quality";
    private const string FULLSCREEN_KEY = "Fullscreen";
    private const string VSYNC_KEY = "VSync";

    private enum SettingsType
    {
        None,
        Graphics,
        Audio,
        Controls
    }
    #endregion

    #region Properties
    public bool IsLinked => linkedPlayer != null;
    public PlayerInput LinkedPlayer => linkedPlayer;
    
    #endregion

    #region Unity Lifecycle
    void Start()
    {
        InitializeSubmenus();
        currentMenuOptions = menuOptions;
        InitializeSettings();
        LoadSettings();
        UpdateMenuDisplay();
    }

    void OnEnable()
    {
        if (mainMenuUI != null)
            mainMenuUI.SetActive(true);
    }

    void OnDisable()
    {
        if (mainMenuUI != null)
            mainMenuUI.SetActive(false);
    }
    #endregion

    #region Settings Initialization
    private void InitializeSettings()
    {
        // Initialize resolution dropdown with predefined 16:9 resolutions
        if (resolutionDropdown != null)
        {
            // Define 3 common 16:9 resolutions
            availableResolutions = new Resolution[]
            {
                new(){ width = 1920, height = 1080, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } },
                new(){ width = 1600, height = 900, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } },
                new() { width = 1280, height = 720, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } }
            };
            
            resolutionDropdown.ClearOptions();
            
            List<string> options = new List<string>();
            currentResolutionIndex = 0;
            
            for (int i = 0; i < availableResolutions.Length; i++)
            {
                string option = $"{availableResolutions[i].width} x {availableResolutions[i].height}";
                options.Add(option);
                
                // Set default to 1920x1080 if current resolution matches, otherwise keep first option
                if (availableResolutions[i].width == Screen.currentResolution.width &&
                    availableResolutions[i].height == Screen.currentResolution.height)
                {
                    currentResolutionIndex = i;
                }
            }
            
            resolutionDropdown.AddOptions(options);
            resolutionDropdown.value = currentResolutionIndex;
            resolutionDropdown.RefreshShownValue();
            resolutionDropdown.onValueChanged.AddListener(SetResolution);
        }
        
        // Initialize quality dropdown
        // if (qualityDropdown != null)
        // {
        //     qualityDropdown.ClearOptions();
        //     qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
        //     qualityDropdown.value = QualitySettings.GetQualityLevel();
        //     qualityDropdown.RefreshShownValue();
        //     qualityDropdown.onValueChanged.AddListener(SetQuality);
        // }
        
        // Initialize fullscreen toggle
        if (fullscreenToggle != null)
        {
            fullscreenToggle.isOn = Screen.fullScreen;
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }
        
        // Initialize vsync toggle
        if (vsyncToggle != null)
        {
            vsyncToggle.isOn = QualitySettings.vSyncCount > 0;
            vsyncToggle.onValueChanged.AddListener(SetVSync);
        }
        
        // Initialize volume sliders
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.minValue = 0.0001f;
            masterVolumeSlider.maxValue = 1f;
            masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        }
        
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.minValue = 0.0001f;
            musicVolumeSlider.maxValue = 1f;
            musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        }
        
        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.minValue = 0.0001f;
            sfxVolumeSlider.maxValue = 1f;
            sfxVolumeSlider.onValueChanged.AddListener(SetSFXVolume);
        }
        
    }

    private void LoadSettings()
    {
        // Load audio settings
        float masterVolume = PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1f);
        float musicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1f);
        float sfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
        
        if (masterVolumeSlider != null) masterVolumeSlider.value = masterVolume;
        if (musicVolumeSlider != null) musicVolumeSlider.value = musicVolume;
        if (sfxVolumeSlider != null) sfxVolumeSlider.value = sfxVolume;
        
        SetMasterVolume(masterVolume);
        SetMusicVolume(musicVolume);
        SetSFXVolume(sfxVolume);
        
        // Load graphics settings
        int savedResolution = PlayerPrefs.GetInt(RESOLUTION_KEY, currentResolutionIndex);
        int savedQuality = PlayerPrefs.GetInt(QUALITY_KEY, QualitySettings.GetQualityLevel());
        bool savedFullscreen = PlayerPrefs.GetInt(FULLSCREEN_KEY, Screen.fullScreen ? 1 : 0) == 1;
        bool savedVSync = PlayerPrefs.GetInt(VSYNC_KEY, QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
        
        if (resolutionDropdown != null && savedResolution < availableResolutions.Length)
        {
            resolutionDropdown.value = savedResolution;
            SetResolution(savedResolution);
        }
        
        // if (qualityDropdown != null)
        // {
        //     qualityDropdown.value = savedQuality;
        //     SetQuality(savedQuality);
        // }
        
        if (fullscreenToggle != null)
        {
            fullscreenToggle.isOn = savedFullscreen;
            SetFullscreen(savedFullscreen);
        }
        
        if (vsyncToggle != null)
        {
            vsyncToggle.isOn = savedVSync;
            SetVSync(savedVSync);
        }
    }

    private void SaveSettings()
    {
        // Save audio settings
        if (masterVolumeSlider != null) PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, masterVolumeSlider.value);
        if (musicVolumeSlider != null) PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, musicVolumeSlider.value);
        if (sfxVolumeSlider != null) PlayerPrefs.SetFloat(SFX_VOLUME_KEY, sfxVolumeSlider.value);
        
        // Save graphics settings
        if (resolutionDropdown != null) PlayerPrefs.SetInt(RESOLUTION_KEY, resolutionDropdown.value);
        // if (qualityDropdown != null) PlayerPrefs.SetInt(QUALITY_KEY, qualityDropdown.value);
        if (fullscreenToggle != null) PlayerPrefs.SetInt(FULLSCREEN_KEY, fullscreenToggle.isOn ? 1 : 0);
        if (vsyncToggle != null) PlayerPrefs.SetInt(VSYNC_KEY, vsyncToggle.isOn ? 1 : 0);
        
        PlayerPrefs.Save();
    }
    #endregion

    #region Audio Settings
    public void SetMasterVolume(float volume)
    {
        if (audioMixer != null)
        {
            // Convert linear to logarithmic scale for more natural volume control
            float dB = volume > 0.0001f ? Mathf.Log10(volume) * 20f : -80f;
            audioMixer.SetFloat("Master", dB);
        }
        
        if (masterVolumeText != null)
        {
            masterVolumeText.text = $"master";
        }
        
        PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, volume);
    }

    public void SetMusicVolume(float volume)
    {
        if (audioMixer != null)
        {
            float dB = volume > 0.0001f ? Mathf.Log10(volume) * 20f : -80f;
            audioMixer.SetFloat("Music", dB);
        }
        
        if (musicVolumeText != null)
        {
            musicVolumeText.text = $"music";
        }
        
        PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, volume);
    }

    public void SetSFXVolume(float volume)
    {
        if (audioMixer != null)
        {
            float dB = volume > 0.0001f ? Mathf.Log10(volume) * 20f : -80f;
            audioMixer.SetFloat("SFX", dB);
        }
        
        if (sfxVolumeText != null)
        {
            sfxVolumeText.text = $"sfx";
        }
        
        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, volume);
    }
    #endregion

    #region Graphics Settings
    public void SetResolution(int resolutionIndex)
    {
        if (availableResolutions == null || resolutionIndex >= availableResolutions.Length) return;
        
        Resolution resolution = availableResolutions[resolutionIndex];
        Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);
        currentResolutionIndex = resolutionIndex;
        
        PlayerPrefs.SetInt(RESOLUTION_KEY, resolutionIndex);
    }

    public void SetQuality(int qualityIndex)
    {
        QualitySettings.SetQualityLevel(qualityIndex);
        PlayerPrefs.SetInt(QUALITY_KEY, qualityIndex);
    }

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
        if(!isFullscreen)
        {
            Screen.fullScreenMode = FullScreenMode.Windowed;
            Screen.SetResolution(1024, 576, false);
        }
        PlayerPrefs.SetInt(FULLSCREEN_KEY, isFullscreen ? 1 : 0);
    }

    public void SetVSync(bool enabled)
    {
        QualitySettings.vSyncCount = enabled ? 1 : 0;
        PlayerPrefs.SetInt(VSYNC_KEY, enabled ? 1 : 0);
    }
    #endregion
    #region Player Linking
    public void LinkPlayer(PlayerInput player)
    {
        if (linkedPlayer != null && linkedPlayer != player)
        {
            Debug.LogWarning("MainMenuSelectUI: Replacing existing player link");
            UnlinkPlayer();
        }

        linkedPlayer = player;
        
        // Visual feedback
        if (backgroundImage != null)
        {
            StartCoroutine(FlashBackground());
        }

        if(!isConnected)
        {
            optionsHolder.SetActive(true);
            isConnected = true;
        }
    }

    public void UnlinkPlayer()
    {
        if (linkedPlayer != null)
        {
            // Debug.Log($"MainMenuSelectUI: Player {linkedPlayer.playerIndex} unlinked from main menu");
            linkedPlayer = null;
        }
    }

    public bool IsLinkedToPlayer(PlayerInput player)
    {
        return linkedPlayer == player;
    }
    #endregion

    #region Input Handling
    public void OnMove(InputAction.CallbackContext context)
    {
        if (!IsLinked || !isConnected) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameStates.MainMenu) return;

        // Only process move input on relevant phases to avoid reacting on every callback phase.
        if (!context.performed && !context.canceled) return;

        Vector2 v = context.ReadValue<Vector2>();

        MoveCursor(v);
    }

    private void MoveCursor(Vector2 v)
    {
        var enabledOptions = GetEnabledOptions();
        if (enabledOptions.Count == 0) return;
        // Handle vertical navigation (menu selection)
        if (Mathf.Abs(v.y) > inputDeadzone)
        {
            int direction = Mathf.RoundToInt(-v.y); // Negative because up is positive in Unity's input
            currentSelection = Mod(currentSelection + direction, enabledOptions.Count);
            UpdateMenuDisplay();
            SoundManager.PlaySound(SoundType.UIMove, null, 0.5f);
        }
        // Handle horizontal navigation (modify settings values)
        else if (Mathf.Abs(v.x) > inputDeadzone)
        {
            var selectedOption = enabledOptions[currentSelection];
            if (ModifySettingValue(selectedOption, v.x))
            {
                UpdateCurrentOptionText(selectedOption);
                UpdateMenuDisplay();
                SoundManager.PlaySound(SoundType.UIMove, null, 0.3f);
            }
        }
    }
    
    private bool ModifySettingValue(MenuOption option, float direction)
    {
        switch (option.action)
        {
            case MenuAction.Resolution:
                if (resolutionDropdown != null)
                {
                    int newValue = resolutionDropdown.value + (int)Mathf.Sign(direction);
                    resolutionDropdown.value = Mod(newValue, resolutionDropdown.options.Count);
                    return true;
                }
                break;
                
            // case MenuAction.Quality:
            //     if (qualityDropdown != null)
            //     {
            //         int newValue = qualityDropdown.value + (int)Mathf.Sign(direction);
            //         qualityDropdown.value = Mod(newValue, qualityDropdown.options.Count);
            //         return true;
            //     }
            //     break;
                
            case MenuAction.Fullscreen:
                if (fullscreenToggle != null)
                {
                    fullscreenToggle.isOn = !fullscreenToggle.isOn;
                    return true;
                }
                break;
                
            case MenuAction.VSync:
                if (vsyncToggle != null)
                {
                    vsyncToggle.isOn = !vsyncToggle.isOn;
                    return true;
                }
                break;
                
            case MenuAction.MasterVolume:
                if (masterVolumeSlider != null)
                {
                    float step = 0.05f * Mathf.Sign(direction);
                    masterVolumeSlider.value = Mathf.Clamp01(masterVolumeSlider.value + step);
                    return true;
                }
                break;
                
            case MenuAction.MusicVolume:
                if (musicVolumeSlider != null)
                {
                    float step = 0.05f * Mathf.Sign(direction);
                    musicVolumeSlider.value = Mathf.Clamp01(musicVolumeSlider.value + step);
                    return true;
                }
                break;
                
            case MenuAction.SFXVolume:
                if (sfxVolumeSlider != null)
                {
                    float step = 0.05f * Mathf.Sign(direction);
                    sfxVolumeSlider.value = Mathf.Clamp01(sfxVolumeSlider.value + step);
                    return true;
                }
                break;
                
            case MenuAction.StockValue:
                pendingStockCount += (int)Mathf.Sign(direction);
                pendingStockCount = Mathf.Clamp(pendingStockCount, 1, 10);
                return true;
                
            case MenuAction.TimeValue:
                pendingTimeDuration += (int)(Mathf.Sign(direction) * 30);
                pendingTimeDuration = Mathf.Clamp(pendingTimeDuration, 30, 300);
                return true;
        }
        return false;
    }
    
    private void UpdateCurrentOptionText(MenuOption option)
    {
        switch (option.action)
        {
            case MenuAction.Resolution:
                option.optionName = GetResolutionDisplayText();
                break;
            case MenuAction.Quality:
                option.optionName = GetQualityDisplayText();
                break;
            case MenuAction.Fullscreen:
                option.optionName = GetFullscreenDisplayText();
                break;
            case MenuAction.VSync:
                option.optionName = GetVSyncDisplayText();
                break;
            case MenuAction.MasterVolume:
                option.optionName = GetMasterVolumeDisplayText();
                break;
            case MenuAction.MusicVolume:
                option.optionName = GetMusicVolumeDisplayText();
                break;
            case MenuAction.SFXVolume:
                option.optionName = GetSFXVolumeDisplayText();
                break;
            case MenuAction.StockValue:
                option.optionName = GetStockValueDisplayText();
                break;
            case MenuAction.TimeValue:
                option.optionName = GetTimeValueDisplayText();
                break;
        }
    }

    public void OnSelect(InputAction.CallbackContext context)
    {
        if (!IsLinked || !isConnected) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameStates.MainMenu) return;

        var enabledOptions = GetEnabledOptions();
        if (currentSelection < 0 || currentSelection >= enabledOptions.Count) return;

        // Only process move input on relevant phases to avoid reacting on every callback phase.
        if (!context.performed && !context.canceled) return;

        var selectedOption = enabledOptions[currentSelection];
        
        // For toggle settings, toggle on select
        if (selectedOption.action == MenuAction.Fullscreen)
        {
            if (fullscreenToggle != null)
            {
                fullscreenToggle.isOn = !fullscreenToggle.isOn;
                SoundManager.PlaySound(SoundType.UISelect, null, 1f);
                return;
            }
        }
        else if (selectedOption.action == MenuAction.VSync)
        {
            if (vsyncToggle != null)
            {
                vsyncToggle.isOn = !vsyncToggle.isOn;
                SoundManager.PlaySound(SoundType.UISelect, null, 1f);
                return;
            }
        }
        
        ExecuteMenuAction(selectedOption);
        SoundManager.PlaySound(SoundType.UISelect, null, 1f);
    }

    public void OnCancel(InputAction.CallbackContext context)
    {
        if (!IsLinked || !isConnected) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameStates.MainMenu) return;

        // Only process on performed phase (button press)
        if (!context.performed) return;

        // Handle back navigation in submenus
        if (isInSubmenu)
        {
            GoBack();
            SoundManager.PlaySound(SoundType.UICancel, null, 0.7f);
        }
        else
        {
            // Optional: Handle back/cancel action in main menu
            SoundManager.PlaySound(SoundType.UICancel, null, 0.7f);
        }
    }
    #endregion

    #region Menu Logic
    private void InitializeSubmenus()
    {
        // Initialize Start Game submenu
        var startGameOption = menuOptions.Find(option => option.action == MenuAction.StartGame);
        if (startGameOption != null)
        {
            startGameOption.hasSubmenu = true;
            startGameOption.submenuOptions.Clear();

            // Single player — opens battle mode submenu
            var singlePlayerOption = new MenuOption
            {
                optionName = "single player",
                action = MenuAction.SinglePlayer,
                enabled = true,
                hasSubmenu = true,
                submenuOptions = CreateBattleModeSubmenu()
            };
            startGameOption.submenuOptions.Add(singlePlayerOption);

            // Local multiplayer — opens battle mode submenu
            var localMultiplayerOption = new MenuOption
            {
                optionName = "local multiplayer",
                action = MenuAction.LocalMultiplayer,
                enabled = true,
                hasSubmenu = true,
                submenuOptions = CreateBattleModeSubmenu()
            };
            startGameOption.submenuOptions.Add(localMultiplayerOption);
            
            startGameOption.submenuOptions.Add(new MenuOption
            {
                optionName = "online multiplayer",
                action = MenuAction.OnlineMultiplayer,
                enabled = true
            });
            
            startGameOption.submenuOptions.Add(new MenuOption
            {
                optionName = "back",
                action = MenuAction.Back,
                enabled = true
            });
        }
        
        // Initialize Settings submenu
        var settingsOption = menuOptions.Find(option => option.action == MenuAction.Settings);
        if (settingsOption != null)
        {
            settingsOption.hasSubmenu = true;
            settingsOption.submenuOptions.Clear();
            
            // Graphics submenu option
            var graphicsOption = new MenuOption
            {
                optionName = "graphics",
                action = MenuAction.Graphics,
                enabled = true,
                hasSubmenu = true
            };
            
            // Add graphics settings to submenu
            graphicsOption.submenuOptions.Add(new MenuOption
            {
                optionName = GetResolutionDisplayText(),
                optionUI = resolutionDropdown != null ? resolutionDropdown.gameObject : null,
                optionText = (TextMeshProUGUI)(resolutionDropdown != null ? resolutionDropdown.captionText : null),
                action = MenuAction.Resolution,
                enabled = true
            });
            
            // graphicsOption.submenuOptions.Add(new MenuOption
            // {
            //     optionName = GetQualityDisplayText(),
            //     optionUI = qualityDropdown != null ? qualityDropdown.gameObject : null,
            //     optionText = (TextMeshProUGUI)(qualityDropdown != null ? qualityDropdown.captionText : null),
            //     action = MenuAction.Quality,
            //     enabled = true
            // });
            
            graphicsOption.submenuOptions.Add(new MenuOption
            {
                optionName = GetFullscreenDisplayText(),
                optionUI = fullscreenToggle?.gameObject,
                optionText = fullscreenToggle?.GetComponentInChildren<TextMeshProUGUI>(),
                action = MenuAction.Fullscreen,
                enabled = true
            });
            
            graphicsOption.submenuOptions.Add(new MenuOption
            {
                optionName = GetVSyncDisplayText(),
                optionUI = vsyncToggle?.gameObject,
                optionText = vsyncToggle?.GetComponentInChildren<TextMeshProUGUI>(),
                action = MenuAction.VSync,
                enabled = true
            });
            
            graphicsOption.submenuOptions.Add(new MenuOption
            {
                optionName = "back",
                action = MenuAction.Back,
                enabled = true
            });
            
            settingsOption.submenuOptions.Add(graphicsOption);
            
            // Audio submenu option
            var audioOption = new MenuOption
            {
                optionName = "audio",
                action = MenuAction.Audio,
                enabled = true,
                hasSubmenu = true
            };
            
            // Add audio settings to submenu
            audioOption.submenuOptions.Add(new MenuOption
            {
                optionName = GetMasterVolumeDisplayText(),
                optionUI = masterVolumeSlider?.gameObject,
                optionText = masterVolumeText,
                action = MenuAction.MasterVolume,
                enabled = true
            });
            
            audioOption.submenuOptions.Add(new MenuOption
            {
                optionName = GetMusicVolumeDisplayText(),
                optionUI = musicVolumeSlider?.gameObject,
                optionText = musicVolumeText,
                action = MenuAction.MusicVolume,
                enabled = true
            });
            
            audioOption.submenuOptions.Add(new MenuOption
            {
                optionName = GetSFXVolumeDisplayText(),
                optionUI = sfxVolumeSlider?.gameObject,
                optionText = sfxVolumeText,
                action = MenuAction.SFXVolume,
                enabled = true
            });
            
            audioOption.submenuOptions.Add(new MenuOption
            {
                optionName = "back",
                action = MenuAction.Back,
                enabled = true
            });
            
            settingsOption.submenuOptions.Add(audioOption);
            
            settingsOption.submenuOptions.Add(new MenuOption
            {
                optionName = "controls",
                action = MenuAction.Controls,
                enabled = true
            });
            
            settingsOption.submenuOptions.Add(new MenuOption
            {
                optionName = "back",
                action = MenuAction.Back,
                enabled = true
            });
        }
    }
    
    // Display text helpers for settings
    private string GetResolutionDisplayText()
    {
        if (availableResolutions != null && currentResolutionIndex < availableResolutions.Length)
        {
            var res = availableResolutions[currentResolutionIndex];
            return $"{res.width}x{res.height}";
        }
        return $"{Screen.currentResolution.width}x{Screen.currentResolution.height}";
    }
    
    private string GetQualityDisplayText()
    {
        return $"quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}";
    }
    
    private string GetFullscreenDisplayText()
    {
        return $"fullscreen";
    }
    
    private string GetVSyncDisplayText()
    {
        return $"vsync";
    }
    
    private string GetMasterVolumeDisplayText()
    {
        float volume = masterVolumeSlider != null ? masterVolumeSlider.value : PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1f);
        return $"master";
    }
    
    private string GetMusicVolumeDisplayText()
    {
        float volume = musicVolumeSlider != null ? musicVolumeSlider.value : PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1f);
        return $"music";
    }
    
    private string GetSFXVolumeDisplayText()
    {
        float volume = sfxVolumeSlider != null ? sfxVolumeSlider.value : PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
        return $"sfx";
    }

    private List<MenuOption> GetEnabledOptions()
    {
        var enabled = new List<MenuOption>();
        var optionsToCheck = currentMenuOptions ?? menuOptions;
        
        foreach (var option in optionsToCheck)
        {
            if (option != null && option.enabled)
            {
                enabled.Add(option);
            }
        }
        return enabled;
    }

    private void EnterSubmenu(MenuOption parentOption)
    {
        if (parentOption?.hasSubmenu != true || parentOption.submenuOptions.Count == 0) return;
        
        // Push current menu to stack
        menuStack.Push(currentMenuOptions);
        
        // Switch to submenu
        currentMenuOptions = parentOption.submenuOptions;
        currentSelection = 0;
        isInSubmenu = true;
        
        // Hide all submenu elements first
        HideAllSubmenuElements();
        
        // Handle settings UI visibility
        if (parentOption.action == MenuAction.Graphics)
        {
            ShowGraphicsElements();
        }
        else if (parentOption.action == MenuAction.Audio)
        {
            ShowAudioElements();
        }
        // Update title text if available
        if (titleText != null)
        {
            titleText.text = parentOption.optionName;
        }
        
        UpdateMenuDisplay();
    }
    
    private void ShowGraphicsElements()
    {
        if (resolutionDropdown != null) resolutionDropdown.gameObject.SetActive(true);
        // if (qualityDropdown != null) qualityDropdown.gameObject.SetActive(true);
        if (fullscreenToggle != null) fullscreenToggle.gameObject.SetActive(true);
        if (vsyncToggle != null) vsyncToggle.gameObject.SetActive(true);
    }
    
    private void HideGraphicsElements()
    {
        if (resolutionDropdown != null) resolutionDropdown.gameObject.SetActive(false);
        // if (qualityDropdown != null) qualityDropdown.gameObject.SetActive(false);
        if (fullscreenToggle != null) fullscreenToggle.gameObject.SetActive(false);
        if (vsyncToggle != null) vsyncToggle.gameObject.SetActive(false);
    }
    
    private void ShowAudioElements()
    {
        if (masterVolumeSlider != null) masterVolumeSlider.gameObject.SetActive(true);
        if (musicVolumeSlider != null) musicVolumeSlider.gameObject.SetActive(true);
        if (sfxVolumeSlider != null) sfxVolumeSlider.gameObject.SetActive(true);
        if (masterVolumeText != null) masterVolumeText.gameObject.SetActive(true);
        if (musicVolumeText != null) musicVolumeText.gameObject.SetActive(true);
        if (sfxVolumeText != null) sfxVolumeText.gameObject.SetActive(true);
    }
    
    private void HideAudioElements()
    {
        if (masterVolumeSlider != null) masterVolumeSlider.gameObject.SetActive(false);
        if (musicVolumeSlider != null) musicVolumeSlider.gameObject.SetActive(false);
        if (sfxVolumeSlider != null) sfxVolumeSlider.gameObject.SetActive(false);
        if (masterVolumeText != null) masterVolumeText.gameObject.SetActive(false);
        if (musicVolumeText != null) musicVolumeText.gameObject.SetActive(false);
        if (sfxVolumeText != null) sfxVolumeText.gameObject.SetActive(false);
    }

    private void HideAllSubmenuElements()
    {
        // Hide all graphics elements
        HideGraphicsElements();
        
        // Hide all audio elements  
        HideAudioElements();
        
        // Hide all submenu options from settings menu
        var settingsOption = menuOptions.Find(option => option.action == MenuAction.Settings);
        if (settingsOption?.hasSubmenu == true)
        {
            HideSubmenuOptions(settingsOption.submenuOptions);
        }
        
        // Hide submenu options from start game menu if it exists
        var startGameOption = menuOptions.Find(option => option.action == MenuAction.StartGame);
        if (startGameOption?.hasSubmenu == true)
        {
            HideSubmenuOptions(startGameOption.submenuOptions);
        }
    }
    
    private void HideSubmenuOptions(List<MenuOption> submenuOptions)
    {
        if (submenuOptions == null) return;
        
        foreach (var option in submenuOptions)
        {
            if (option.optionUI != null)
            {
                option.optionUI.SetActive(false);
            }
            
            // Recursively hide nested submenus
            if (option.hasSubmenu && option.submenuOptions.Count > 0)
            {
                HideSubmenuOptions(option.submenuOptions);
            }
        }
    }

    private void GoBack()
    {
        if (menuStack.Count == 0) return;
        
        // Save settings when leaving a settings submenu
        SaveSettings();
        
        // Clear borrowed UI references from submenu options so they don't interfere
        if (currentMenuOptions != null)
        {
            foreach (var option in currentMenuOptions)
            {
                // Only clear if this option borrowed a UI from the main menu (no own optionUI originally)
                bool isMainMenuUI = false;
                foreach (var mainOpt in menuOptions)
                {
                    if (option.optionUI == mainOpt.optionUI && option != mainOpt)
                    {
                        isMainMenuUI = true;
                        break;
                    }
                }
                if (isMainMenuUI)
                {
                    option.optionUI = null;
                    option.optionText = null;
                }
            }
        }
        
        // Hide all submenu elements when going back
        HideAllSubmenuElements();
        
        // Pop previous menu from stack
        currentMenuOptions = menuStack.Pop();
        currentSelection = 0;
        isInSubmenu = menuStack.Count > 0;

        // Update title text
        if (titleText != null)
        {
            if (isInSubmenu)
            {
                var parent = GetCurrentSubmenuParent();
                titleText.text = parent?.optionName ?? "menu";
            }
            else
            {
                titleText.text = "main menu";
            }
        }
        
        UpdateMenuDisplay();
    }
    
    private MenuOption GetCurrentSubmenuParent()
    {
        if (menuStack.Count == 0) return null;
        
        var parentOptions = menuStack.Peek();
        if (parentOptions == null) return null;
        
        // Find which parent option led to current submenu
        foreach (var option in parentOptions)
        {
            if (option.hasSubmenu && option.submenuOptions == currentMenuOptions)
            {
                return option;
            }
        }
        return null;
    }

    private void UpdateMenuDisplay()
    {
        var enabledOptions = GetEnabledOptions();
        
        // Hide all main menu options first
        foreach (var option in menuOptions)
        {
            if (option.optionUI != null)
            {
                option.optionUI.SetActive(false);
            }
        }
        
        // Show current menu options
        for (int i = 0; i < enabledOptions.Count; i++)
        {
            var option = enabledOptions[i];
            
            // For submenu options, we need to create or find UI elements
            if (isInSubmenu && option.optionUI == null)
            {
                // Try to find an existing UI element or create a temporary display
                CreateSubmenuUI(option, i);
            }
            
            if (option.optionUI != null)
            {
                option.optionUI.SetActive(true);
            }
            
            if (option.optionText != null)
            {
                option.optionText.color = (i == currentSelection) ? selectedColor : normalColor;
                option.optionText.text = option.optionName;
            }

            if (option.optionUI != null)
            {
                // Optional: Scale or highlight selected option
                float scale = (i == currentSelection) ? 1.1f : 1.0f;
                option.optionUI.transform.localScale = Vector3.one * scale;
            }
        }

        // Move selection indicator if available
        if (currentSelection >= 0 && currentSelection < enabledOptions.Count)
        {
            var selectedOption = enabledOptions[currentSelection];
            if (selectedOption.optionUI != null)
            {
                selectionIndicator.transform.SetParent(selectedOption.optionUI.transform, false);
                selectionIndicator.transform.localPosition = Vector3.zero;
                ShakeSelected(selectionIndicator.transform);
            }
        }
    }

    private void CreateSubmenuUI(MenuOption option, int index)
    {
        // For submenu options, we'll reuse existing UI elements or create simple text display
        if (index < menuOptions.Count && menuOptions[index].optionUI != null)
        {
            option.optionUI = menuOptions[index].optionUI;
            option.optionText = menuOptions[index].optionText;
        }
        else if (menuOptions.Count > 0 && menuOptions[0].optionUI != null)
        {
            // Fallback: use the first menu option's UI as template
            option.optionUI = menuOptions[0].optionUI;
            option.optionText = menuOptions[0].optionText;
        }
    }

    private void ExecuteMenuAction(MenuOption option)
    {
        if (option == null) return;

        switch (option.action)
        {
            case MenuAction.StartGame:
                if (option.hasSubmenu)
                {
                    EnterSubmenu(option);
                }
                else
                {
                    StartGame();
                }
                break;

            case MenuAction.SinglePlayer:
                if (option.hasSubmenu)
                {
                    Register.CurrentGameMode = GameMode.SinglePlayer;
                    pendingGameStartAction = () =>
                    {
                        GameManager.Instance.StartSinglePlayer();
                        MainMenuController.Instance.HideMainMenu();
                    };
                    pendingStockCount = Mathf.Clamp(Register.LastStockCount, 1, 10);
                    pendingTimeDuration = Mathf.Clamp(Mathf.RoundToInt(Register.LastTimeDuration), 30, 300);
                    EnterSubmenu(option);
                }
                else
                {
                    StartSinglePlayer();
                }
                break;

            case MenuAction.LocalMultiplayer:
                if (option.hasSubmenu)
                {
                    Register.CurrentGameMode = GameMode.LocalMultiplayer;
                    pendingGameStartAction = () =>
                    {
                        GameManager.Instance.StartLocalMultiplayer();
                        MainMenuController.Instance.HideMainMenu();
                    };
                    pendingStockCount = Mathf.Clamp(Register.LastStockCount, 1, 10);
                    pendingTimeDuration = Mathf.Clamp(Mathf.RoundToInt(Register.LastTimeDuration), 30, 300);
                    EnterSubmenu(option);
                }
                else
                {
                    StartLocalMultiplayer();
                }
                break;

            case MenuAction.OnlineMultiplayer:
                StartOnlineMultiplayer();
                break;

            case MenuAction.StockBattle:
                if (option.hasSubmenu)
                {
                    Register.CurrentBattleMode = BattleMode.Stock;
                    EnterSubmenu(option);
                }
                break;

            case MenuAction.TimedBattle:
                if (option.hasSubmenu)
                {
                    Register.CurrentBattleMode = BattleMode.Timed;
                    EnterSubmenu(option);
                }
                break;

            case MenuAction.StartMatch:
                ApplyModeSettingsAndStart();
                break;

            case MenuAction.Settings:
                if (option.hasSubmenu)
                {
                    EnterSubmenu(option);
                }
                else
                {
                    OpenSettings();
                }
                break;

            case MenuAction.Graphics:
                OpenGraphicsSettings();
                break;

            case MenuAction.Audio:
                OpenAudioSettings();
                break;

            case MenuAction.Controls:
                OpenControlsSettings();
                break;

            case MenuAction.Credits:
                OpenCredits();
                break;

            case MenuAction.Quit:
                QuitGame();
                break;

            case MenuAction.Back:
                GoBack();
                break;

            case MenuAction.Custom:
                // Custom action - can be extended
                Debug.Log($"Custom action triggered for: {option.optionName}");
                break;
        }
    }

    private void StartGame()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("GameManager instance not found!");
            return;
        }

        Register.CurrentGameMode = GameMode.SinglePlayer;
        GameManager.Instance.StartSinglePlayer();
        MainMenuController.Instance.HideMainMenu();
    }

    private void StartSinglePlayer()
    {
        Debug.Log("Starting Single Player game...");
        if (GameManager.Instance == null)
        {
            Debug.LogError("GameManager instance not found!");
            return;
        }

        Register.CurrentGameMode = GameMode.SinglePlayer;
        GameManager.Instance.StartSinglePlayer();
        MainMenuController.Instance.HideMainMenu();
    }

    private void StartLocalMultiplayer()
    {
        Debug.Log("Starting Local Multiplayer game...");
        if (GameManager.Instance == null)
        {
            Debug.LogError("GameManager instance not found!");
            return;
        }

        Register.CurrentGameMode = GameMode.LocalMultiplayer;
        GameManager.Instance.StartLocalMultiplayer();
        MainMenuController.Instance.HideMainMenu();
    }

    private void StartOnlineMultiplayer()
    {
        Register.CurrentGameMode = GameMode.OnlineMultiplayer; 
        Debug.Log("Starting Online Multiplayer game...");
        // Implement online multiplayer logic
        // For now, just show a message
        Debug.Log("Online multiplayer not implemented yet!");
    }

    #region Battle Mode Helpers

    /// <summary>
    /// Apply the selected battle mode settings and start the match.
    /// Called when the player selects "start" from the battle mode submenu.
    /// </summary>
    private void ApplyModeSettingsAndStart()
    {
        if (GameModeManager.Instance != null)
        {
            GameModeManager.Instance.SetBattleMode(Register.CurrentBattleMode);

            if (Register.CurrentBattleMode == BattleMode.Stock)
            {
                GameModeManager.Instance.SetStockCount(pendingStockCount);
                Register.LastStockCount = pendingStockCount;
            }
            else
            {
                GameModeManager.Instance.SetTimeDuration(pendingTimeDuration);
                Register.LastTimeDuration = pendingTimeDuration;
            }
        }

        Debug.Log($"MainMenuSelectUI: Starting match — {Register.CurrentBattleMode}, " +
                  $"Value={( Register.CurrentBattleMode == BattleMode.Stock ? pendingStockCount : pendingTimeDuration )}");

        SoundManager.PlaySound(SoundType.UISelect, null, 0.7f);
        pendingGameStartAction?.Invoke();
    }

    /// <summary>Create the battle mode submenu options (stock / timed / back) for reuse.</summary>
    private List<MenuOption> CreateBattleModeSubmenu()
    {
        var list = new List<MenuOption>();

        // Stock Battle option (has its own value submenu)
        var stockOption = new MenuOption
        {
            optionName = "stock battle",
            action = MenuAction.StockBattle,
            enabled = true,
            hasSubmenu = true
        };
        stockOption.submenuOptions.Add(new MenuOption
        {
            optionName = GetStockValueDisplayText(),
            action = MenuAction.StockValue,
            enabled = true
        });
        stockOption.submenuOptions.Add(new MenuOption
        {
            optionName = "start",
            action = MenuAction.StartMatch,
            enabled = true
        });
        stockOption.submenuOptions.Add(new MenuOption
        {
            optionName = "back",
            action = MenuAction.Back,
            enabled = true
        });
        list.Add(stockOption);

        // Time Battle option (has its own value submenu)
        var timedOption = new MenuOption
        {
            optionName = "time battle",
            action = MenuAction.TimedBattle,
            enabled = true,
            hasSubmenu = true
        };
        timedOption.submenuOptions.Add(new MenuOption
        {
            optionName = GetTimeValueDisplayText(),
            action = MenuAction.TimeValue,
            enabled = true
        });
        timedOption.submenuOptions.Add(new MenuOption
        {
            optionName = "start",
            action = MenuAction.StartMatch,
            enabled = true
        });
        timedOption.submenuOptions.Add(new MenuOption
        {
            optionName = "back",
            action = MenuAction.Back,
            enabled = true
        });
        list.Add(timedOption);

        // Back
        list.Add(new MenuOption
        {
            optionName = "back",
            action = MenuAction.Back,
            enabled = true
        });

        return list;
    }

    private string GetStockValueDisplayText()
    {
        return $"stocks < {pendingStockCount} >";
    }

    private string GetTimeValueDisplayText()
    {
        int minutes = pendingTimeDuration / 60;
        int seconds = pendingTimeDuration % 60;
        return $"time < {minutes}:{seconds:D2} >";
    }
    #endregion

    private void OpenSettings()
    {
        Debug.Log("Opening settings...");
        // Implement settings menu logic
    }

    private void OpenGraphicsSettings()
    {
        // Graphics settings are now handled through the submenu system
        // Find and enter the graphics submenu
        var settingsOption = menuOptions.Find(option => option.action == MenuAction.Settings);
        if (settingsOption != null)
        {
            var graphicsOption = settingsOption.submenuOptions.Find(option => option.action == MenuAction.Graphics);
            if (graphicsOption != null && graphicsOption.hasSubmenu)
            {
                EnterSubmenu(graphicsOption);
                Debug.Log("Opening graphics settings...");
            }
        }
        isInSettingsPanel = true;
    }

    private void OpenAudioSettings()
    {
        // Audio settings are now handled through the submenu system
        // Find and enter the audio submenu
        var settingsOption = menuOptions.Find(option => option.action == MenuAction.Settings);
        if (settingsOption != null)
        {
            var audioOption = settingsOption.submenuOptions.Find(option => option.action == MenuAction.Audio);
            if (audioOption != null && audioOption.hasSubmenu)
            {
                EnterSubmenu(audioOption);
                Debug.Log("Opening audio settings...");
            }
        }
        isInSettingsPanel = true;
    }

    private void OpenControlsSettings()
    {
        Debug.Log("Opening controls settings...");
        // Controls settings can be implemented similarly if needed
    }

    public void ResetAudioToDefaults()
    {
        if (masterVolumeSlider != null) masterVolumeSlider.value = 1f;
        if (musicVolumeSlider != null) musicVolumeSlider.value = 1f;
        if (sfxVolumeSlider != null) sfxVolumeSlider.value = 1f;
        
        SetMasterVolume(1f);
        SetMusicVolume(1f);
        SetSFXVolume(1f);
        
        SaveSettings();
    }

    public void ResetGraphicsToDefaults()
    {
        // Reset to default quality
        int defaultQuality = 2; // Medium
        // if (qualityDropdown != null)
        // {
        //     qualityDropdown.value = Mathf.Min(defaultQuality, QualitySettings.names.Length - 1);
        // }
        SetQuality(defaultQuality);
        
        // Reset fullscreen
        if (fullscreenToggle != null)
        {
            fullscreenToggle.isOn = true;
        }
        SetFullscreen(true);
        
        // Reset VSync
        if (vsyncToggle != null)
        {
            vsyncToggle.isOn = true;
        }
        SetVSync(true);
        
        SaveSettings();
    }

    private void OpenCredits()
    {
        Debug.Log("Opening credits...");
        // Implement credits screen logic
    }

    private void QuitGame()
    {
        Debug.Log("Quitting game...");
        
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
    #endregion

    #region Visual Effects
    private void ShakeSelected(Transform t)
    {
        if (t == null || shakeCoroutine != null) return;
        if (this.isActiveAndEnabled)
            shakeCoroutine = StartCoroutine(ShakeTransform(t, shakeDuration, shakeMagnitude));
    }

    private IEnumerator ShakeTransform(Transform target, float duration, float magnitude)
    {
        Vector3 original = target.localPosition;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            float x = (Random.value * 2f - 1f) * magnitude;
            float y = (Random.value * 2f - 1f) * magnitude;
            target.localPosition = original + new Vector3(x, y, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        target.localPosition = original;
        shakeCoroutine = null;
    }

    private IEnumerator FlashBackground()
    {
        if (backgroundImage == null) yield break;

        Color originalColor = backgroundImage.color;
        Color flashColor = Color.gray;
        
        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            backgroundImage.color = Color.Lerp(flashColor, originalColor, t);
            yield return null;
        }

        backgroundImage.color = originalColor;
    }
    #endregion

    #region Utility
    private int Mod(int a, int m)
    {
        if (m <= 0) return 0;
        int r = a % m;
        return r < 0 ? r + m : r;
    }

    public void SetMenuOptionEnabled(int index, bool enabled)
    {
        var optionsToModify = currentMenuOptions ?? menuOptions;
        if (index >= 0 && index < optionsToModify.Count)
        {
            optionsToModify[index].enabled = enabled;
            
            // Adjust selection if current selection is now disabled
            var enabledOptions = GetEnabledOptions();
            if (currentSelection >= enabledOptions.Count)
            {
                currentSelection = Mathf.Max(0, enabledOptions.Count - 1);
            }
            
            UpdateMenuDisplay();
        }
    }

    public void SetMenuOptionEnabled(MenuAction action, bool enabled)
    {
        var optionsToModify = currentMenuOptions ?? menuOptions;
        foreach (var option in optionsToModify)
        {
            if (option.action == action)
            {
                option.enabled = enabled;
            }
        }
        
        UpdateMenuDisplay();
    }

    public void AddSubmenuOption(MenuAction parentAction, MenuOption newOption)
    {
        var parentOption = menuOptions.Find(option => option.action == parentAction);
        if (parentOption != null)
        {
            parentOption.hasSubmenu = true;
            parentOption.submenuOptions.Add(newOption);
        }
    }

    public void RemoveSubmenuOption(MenuAction parentAction, MenuAction optionToRemove)
    {
        var parentOption = menuOptions.Find(option => option.action == parentAction);
        if (parentOption != null)
        {
            parentOption.submenuOptions.RemoveAll(option => option.action == optionToRemove);
        }
    }

    public bool IsInSubmenu()
    {
        return isInSubmenu;
    }

    public void ReturnToMainMenu()
    {
        
        while (menuStack.Count > 0)
        {
            menuStack.Pop();
        }
        
        // Hide all submenu elements when returning to main menu
        HideAllSubmenuElements();
        
        currentMenuOptions = menuOptions;
        currentSelection = 0;
        isInSubmenu = false;
        
        if (titleText != null)
        {
            titleText.text = "main menu";
        }
        
        UpdateMenuDisplay();
    }

    /// <summary>
    /// Get the current master volume (0-1 range)
    /// </summary>
    public float GetMasterVolume()
    {
        return masterVolumeSlider != null ? masterVolumeSlider.value : PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1f);
    }

    /// <summary>
    /// Get the current music volume (0-1 range)
    /// </summary>
    public float GetMusicVolume()
    {
        return musicVolumeSlider != null ? musicVolumeSlider.value : PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1f);
    }

    /// <summary>
    /// Get the current SFX volume (0-1 range)
    /// </summary>
    public float GetSFXVolume()
    {
        return sfxVolumeSlider != null ? sfxVolumeSlider.value : PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
    }

    /// <summary>
    /// Check if currently in settings panel
    /// </summary>
    public bool IsInSettings()
    {
        return isInSettingsPanel;
    }
    #endregion
}

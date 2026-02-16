using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using SmallHedge.SoundManager;
using UnityEngine.PlayerLoop;
using UnityEngine.UI;
using System.Text;

public class PlayerSelectUI : MonoBehaviour
{
    #region Selection Option Class
    [System.Serializable]
    public class SelectionOption
    {
        public bool enabled = true;
        public string optionName = "Option";
        public GameObject uiRow;
        public TextMeshProUGUI optionText;
        public OptionType type;
        
        public enum OptionType { Crown, Link, Driver, Bling, Finish }
    }
    #endregion

    #region Serialized Fields
    [Header("UI Elements")]
    [SerializeField] private GameObject playerSelectUI;
    // [SerializeField] private TextMeshProUGUI pointsText;
    [SerializeField] private TextMeshProUGUI coinsText;
    [SerializeField] private List<SelectionOption> availableOptions = new List<SelectionOption>();
    [SerializeField] private GameObject playerJoin;

    [Header("Info Display")]
    [SerializeField] private HeadlineController headlineController;
    
    [Header("Parts Info Texts")]
    [SerializeField] private TextMeshProUGUI crownInfoText;
    [SerializeField] private TextMeshProUGUI linkInfoText;
    [SerializeField] private TextMeshProUGUI driverInfoText;
    [SerializeField] private Image[] crownIndicator;
    [SerializeField] private Image[] linkIndicator;
    [SerializeField] private Image[] driverIndicator;
    [SerializeField] private Sprite notSelectedSprite;
    [SerializeField] private Sprite selectedSprite;
    [SerializeField] private TextMeshProUGUI blingInfoText;
    [SerializeField] private TextMeshProUGUI finalInfoText;
    
    [Header("Chip Display Systems")]
    [SerializeField] private ChipDisplaySystem chipDisplaySystem;
    
    [Header("Error Indicators")]
    [SerializeField] private GameObject errorCrown;
    [SerializeField] private GameObject errorLink;
    [SerializeField] private GameObject errorDriver;
    [SerializeField] private GameObject errorBling;
    
    [Header("Cost Display")]
    [SerializeField] private TextMeshProUGUI totalCostText;


    [Header("Bey Parts")]
    [SerializeField] private List<Crown> crown = new();
    [SerializeField] private List<Link> link = new();
    [SerializeField] private List<Driver> driver = new();
    [SerializeField] private List<Bling> bling = new();
    [SerializeField] private GameObject beyHolder;
    [SerializeField] private BeyMovement mainBey;

    [Header("Current Selection (read-only)")]
    [SerializeField] private GameObject beyCrown;
    [SerializeField] private GameObject beyLink;
    [SerializeField] private GameObject beyDriver;
    [SerializeField] private GameObject beyBling;
    [SerializeField] private GameObject beySticker;
    [SerializeField] private GameObject readyIndicator;
    [SerializeField] private TextMeshProUGUI gameTipText;
    
    [Header("Stats Display")]
    [SerializeField] private TextMeshProUGUI weightTotalText;
    [SerializeField] private TextMeshProUGUI spinTotalText;
    [SerializeField] private TextMeshProUGUI resistanceTotalText;
    [SerializeField] private Slider weightSlider;
    [SerializeField] private Slider spinSlider;
    [SerializeField] private Slider resistanceSlider;
    [SerializeField] private TextMeshProUGUI beyNameText;
    
    [Header("Main Menu Return")]
    [SerializeField] private float quickPressThreshold = 0.3f;
    [SerializeField] private float countdownDuration = 3f;
    [SerializeField] private Image countdownProgressImage;
    [SerializeField] private GameObject countdownUI;
    
    [Header("UI Pendulum Physics")]
    [SerializeField] private bool enablePendulumPhysics = true;
    [SerializeField] private float pendulumSpringForce = 50f; // How strong the return force is
    [SerializeField] private float pendulumDamping = 5f; // How much friction/air resistance
    [SerializeField] private float pendulumMass = 1f; // Mass of the UI (affects inertia)
    [SerializeField] private float pendulumImpulseStrength = 15f; // Force applied when moving
    [SerializeField] private float pendulumMaxAngle = 15f; // Maximum swing angle in degrees
    [SerializeField] private float pendulumMaxVelocity = 200f; // Maximum angular velocity in degrees/second
    [SerializeField] private float pendulumMinImpulseAtMaxVelocity = 0.1f; // Minimal impulse when at max velocity
    
    #endregion

    #region Constants
    private const float INPUT_DEADZONE = 0.5f;
    private const float SHAKE_DURATION = 0.1f;
    private const float SHAKE_MAGNITUDE = 0.5f;
    #endregion

    #region Private Fields
    private int row = 0;
    private int col = 0;
    private int totalCost = 0;
    private bool isReady = false;
    private bool isInGame = false;
    private bool isInitialBey = true;
    private string lastFinalInfoText = "";
    
    // Cancel button tracking for SSBU-style behavior using Input System
    private bool isCancelHeld = false;
    private bool isCountdownActive = false;
    private Coroutine countdownCoroutine = null;
    private Coroutine longPressCheckCoroutine = null;
    
    // Movement input holding with interval
    private Vector2 heldMoveInput = Vector2.zero;
    private float moveInputInterval = 0.8f; // Time between each movement when held
    private float moveInputTimer = 0f;
    
    // Select input holding with interval
    private bool isSelectHeld = false;
    private float selectInputInterval = 0.8f; // Time between each selection when held
    private float selectInputTimer = 0f;
    
    private Dictionary<int, int> selectedColsPerRow = new Dictionary<int, int>();
    private Dictionary<SelectionOption.OptionType, int> optionTypeToIndex = new Dictionary<SelectionOption.OptionType, int>();
    
    private Coroutine shakeCoroutine;
    private Coroutine scaleCoroutine;
    private Coroutine disassembleCoroutine;

    // Fields for animating score and coins
    private int displayedPoints = 0;
    private int displayedCoins = 0;
    private Coroutine pointsAnimCoroutine;
    private Coroutine coinsAnimCoroutine;
    
    // AI Selection fields
    private Coroutine aiSelectionCoroutine;
    private bool isAISelecting = false;
    [Header("AI Selection Settings")]
    [SerializeField] private float aiSelectionInterval = 0.1f;
    [SerializeField] private bool enableSmartSelection = false;
    
    // Pendulum physics state
    private float pendulumAngle = 0f; // Current angle in degrees
    private float pendulumAngularVelocity = 0f; // Current angular velocity in degrees/second
    private Quaternion pendulumOriginalRotation = Quaternion.identity;
    #endregion

    #region Public Properties
    public bool isLinked = false;
    private bool isAI = false;
    public bool isAIPlayer => isAI;

    // Player ID for global data access ("P1", "P2", "P3", "P4")
    private string playerId;
    public string GetPlayerId => playerId;

    /// <summary>Set the player ID and initialize their global data entry.</summary>
    public void SetPlayerId(string id)
    {
        playerId = id;
        // Ensure player data entry exists in Register
        if (!string.IsNullOrEmpty(playerId) && !Register.HasPlayer(playerId))
            Register.InitPlayer(playerId);
    }

    /// <summary>Shortcut to this player's global data. Returns null-safe default if no ID set.</summary>
    private PlayerData PlayerData => Register.GetPlayerData(playerId);

    public void SetIsAI(bool ai)
    {
        if(ai) {
            isAI = ai;
            enableSmartSelection = true;
        } else {
            isAI = false;
            enableSmartSelection = false;
        }
    }
    
    [ContextMenu("Start AI Selection")]
    public void TriggerAISelection()
    {
        if (enableSmartSelection)
        {
            StartAISelection();
        }
    }
    public bool IsReady() => isReady;

    bool isInitialized = false;
    public BeyMovement GetMainBey() => mainBey;
    #endregion

    #region Unity Lifecycle
    void Start()
    {
        Initialize();
    }

    void Update()
    {
        // Handle held movement input with interval
        if (heldMoveInput != Vector2.zero && !isInGame && !isReady)
        {
            moveInputTimer -= Time.deltaTime;
            if (moveInputTimer <= 0f)
            {
                MoveCursor(heldMoveInput);
                moveInputTimer = moveInputInterval;
            }
        }
        
        // Handle held select input with interval
        if (isSelectHeld && !isInGame && !isReady)
        {
            selectInputTimer -= Time.deltaTime;
            if (selectInputTimer <= 0f)
            {
                PerformSelect();
                selectInputTimer = selectInputInterval;
            }
        }
        
        // Update pendulum physics
        if (enablePendulumPhysics)
        {
            UpdatePendulumPhysics();
        }
    }

    public void Initialize()
    {
        if(isInitialized) return;
        isInitialized = true;

        // Initialize selectedColsPerRow with defaults
        for (int i = 0; i < availableOptions.Count; i++)
        {
            selectedColsPerRow[i] = 0;
        }
        RemoveAllParts(beyCrown.transform);
        RemoveAllParts(beyLink.transform);
        RemoveAllParts(beyDriver.transform);
        RemoveAllParts(beyBling.transform);

        BuildOptionTypeCache();
        // AttachUIToRow(row);
        // GetNewParts();
        ResetGame();
        ApplyLowcostSelection();
        // UpdateFinalChip(); // update so that the chip will get the first info
        // UpdateScore();
        // UpdateCoins();
    }

    void OnEnable()
    {
        if (playerJoin != null)
            playerJoin.SetActive(false);
        if (isAI && enableSmartSelection)
        {
            StartAISelection();
        }
        
        // Store original rotation for pendulum
        if (playerSelectUI != null)
        {
            pendulumOriginalRotation = playerSelectUI.transform.localRotation;
        }
    }

    void OnDisable()
    {
        if (playerJoin != null)
            playerJoin.SetActive(true);
        // Stop AI selection when disabled
        StopAISelection();
        StopAllCoroutines();
    }
    #endregion

    #region Initialization
    // Build a cache mapping OptionType to its index in availableOptions for O(1) lookup
    private void BuildOptionTypeCache()
    {
        optionTypeToIndex.Clear();
        for (int i = 0; i < availableOptions.Count; i++)
        {
            if (!optionTypeToIndex.ContainsKey(availableOptions[i].type))
            {
                optionTypeToIndex[availableOptions[i].type] = i;
            }
        }
    }

    // Get enabled options only
    private List<SelectionOption> GetEnabledOptions()
    {
        var enabled = new List<SelectionOption>();
        foreach (var opt in availableOptions)
        {
            if (opt.enabled)
                enabled.Add(opt);
        }
        return enabled;
    }
    #endregion

    #region Score and Coins Management
    public void UpdateScore()
    {
        if (mainBey == null) return;
        
        int targetPoints = PlayerData.Points;
        StringBuilder sb = new();
        // clear headline first
        if(PlayerData.IsWinner)
        {
            sb.AppendLine($"winner! {targetPoints-1}+(1) points");
            headlineController.ShowWinner(sb.ToString());
        } else
        {
            sb.AppendLine($"{targetPoints} points");
            headlineController.ShowCycling(sb.ToString());
        }
        if (targetPoints == displayedPoints) return;
    }

    public void UpdateCoins()
    {
        if (mainBey == null) return;
        
        int targetCoins = PlayerData.Coins;
        if (targetCoins == displayedCoins) return;
        
        if (coinsAnimCoroutine != null)
            StopCoroutine(coinsAnimCoroutine);
        
        if (gameObject.activeInHierarchy) 
            coinsAnimCoroutine = StartCoroutine(AnimateValue(
                displayedCoins,
                targetCoins,
                0.5f,
                (value) => {
                    displayedCoins = value;
                    if (coinsText != null) {
                        coinsText.text = value.ToString();
                        ShakeText(coinsText);
                    }
                }
            ));
    }

    private IEnumerator AnimateValue(int startValue, int endValue, float duration, System.Action<int> onUpdate)
    {
        float elapsed = 0f;
        int difference = endValue - startValue;
        int lastDisplayedValue = startValue;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            
            int currentValue = startValue + Mathf.RoundToInt(difference * smoothT);
            
            // Only call onUpdate when value actually changes
            if (currentValue != lastDisplayedValue)
            {
                onUpdate(currentValue);
                lastDisplayedValue = currentValue;
                
                // Decreasing interval: faster updates at start, slower at end
                float intervalT = 1f - t; // Inverted so it decreases over time
                float interval = Mathf.Max(0.01f, intervalT * 0.05f); // Decreases from 0.05 to 0.01
                yield return new WaitForSeconds(interval);
            }
            else
            {
                yield return null;
            }
        }
        
        onUpdate(endValue);
    }

    private void ShakeText(TextMeshProUGUI textElement)
    {
        if (textElement == null) return;
        
        // Random small offset for shake effect
        Vector3 originalPosition = textElement.transform.localPosition;
        float shakeAmount = 2f;
        
        textElement.transform.localPosition = originalPosition + new Vector3(
            Random.Range(-shakeAmount, shakeAmount),
            Random.Range(-shakeAmount, shakeAmount),
            0f
        );
        
        // Return to original position quickly
        textElement.transform.localPosition = originalPosition;
    }
    #endregion

    #region Parts Management

    public void GetNewParts()
    {
        var enabledOpts = GetEnabledOptions();
        row = Mathf.Clamp(row, 0, enabledOpts.Count - 1);
        col = 0;
        // Populate parts based on enabled options
        foreach (var opt in enabledOpts)
        {
            switch (opt.type)
            {
                case SelectionOption.OptionType.Crown:
                    crown.AddRange(PartsManager.Instance.GetRandomCrownPossibleParts(5));
                    SetupParts(crown, beyCrown);
                    opt.uiRow.SetActive(true);
                    break;
                case SelectionOption.OptionType.Link:
                    link.AddRange(PartsManager.Instance.GetRandomLinkPossibleParts(5));
                    SetupParts(link, beyLink);
                    opt.uiRow.SetActive(true);
                    break;
                case SelectionOption.OptionType.Driver:
                    driver.AddRange(PartsManager.Instance.GetRandomDriverPossibleParts(5));
                    SetupParts(driver, beyDriver);
                    opt.uiRow.SetActive(true);
                    break;
                case SelectionOption.OptionType.Bling:
                    bling.AddRange(PartsManager.Instance.GetRandomBlingParts(5));
                    SetupParts(bling, beyBling);
                    opt.uiRow.SetActive(true);
                    break;
            }
        }
    }

    private void SetupParts<T>(List<T> parts, GameObject holder) where T : MonoBehaviour
    {
        if (parts == null || holder == null) return;
        foreach (var part in parts)
        {
            Vector3 originalScale = part.transform.localScale;
            part.transform.SetParent(holder.transform);
            part.transform.SetPositionAndRotation(holder.transform.position, holder.transform.rotation);
            part.transform.localScale = originalScale;
        }
    }

    private void RemovePartsExceptActive(Transform parent)
    {
        foreach (Transform child in parent)
        {
            if (!child.gameObject.activeSelf)
            {
                Destroy(child.gameObject);
            }
        }
    }

    private void RemoveAllParts(Transform parent)
    {
        foreach (Transform child in parent)
        {
            Destroy(child.gameObject);
        }
    }

    private void ClearPartsExceptActive<Part>(List<Part> parts) where Part : MonoBehaviour
    {
        if (parts == null) return;
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            if (parts[i] == null) continue;
            // Destroy parts that are not the currently active one.
            if (!parts[i].gameObject.activeSelf)
            {
                Destroy(parts[i].gameObject);
                parts.RemoveAt(i);
            }
        }
    }
    void ApplyLowcostSelection()
    {
        if (isAI && enableSmartSelection)
        {
            StartAISelection();
        }
        else
        {
            // Fallback to simple low cost selection
            for (int i = 0; i < selectedColsPerRow.Count; i++)
            {
                int rowLen = GetRowLength(i);
                int minCostIndex = 0;
                float minCost = float.MaxValue;

                for (int colIndex = 0; colIndex < rowLen; colIndex++)
                {
                    float cost = GetPartCostAt(i, colIndex);
                    if (cost < minCost)
                    {
                        minCost = cost;
                        minCostIndex = colIndex;
                    }
                }
                selectedColsPerRow[i] = minCostIndex;
            }
            ApplySelection(false);
        }
    }
    
    public void StartAISelection()
    {
        if (isAISelecting) return;
        
        // Stop any existing AI selection
        if (aiSelectionCoroutine != null)
        {
            StopCoroutine(aiSelectionCoroutine);
        }
        
        aiSelectionCoroutine = StartCoroutine(AISelectBestParts());
    }
    
    public void StopAISelection()
    {
        if (aiSelectionCoroutine != null)
        {
            StopCoroutine(aiSelectionCoroutine);
            aiSelectionCoroutine = null;
        }
        isAISelecting = false;
    }
    
    private IEnumerator AISelectBestParts()
    {
        isAISelecting = true;
        
        // Calculate best parts for each category
        var bestSelections = CalculateBestValueParts();
        
        // Navigate through each row with animation
        for (int targetRow = 0; targetRow < bestSelections.Count; targetRow++)
        {
            // Move to target row
            row = targetRow;
            AttachUIToRow(row);
            
            // Get the best column for this row
            int targetCol = bestSelections[targetRow];
            int currentCol = selectedColsPerRow.ContainsKey(row) ? selectedColsPerRow[row] : 0;
            
            // Animate column selection by moving step by step
            while (currentCol != targetCol)
            {
                if (currentCol < targetCol)
                    currentCol++;
                else
                    currentCol--;
                
                col = currentCol;
                selectedColsPerRow[row] = col;
                ApplySelection();
                
                // Play UI sound for each step
                SoundManager.PlaySound(SoundType.UIMove, null, 0.3f);
                
                yield return new WaitForEndOfFrame(); // Faster column movement
            }
            
            // Final selection for this row
            selectedColsPerRow[row] = targetCol;
            ApplySelection();
            
            // Play selection sound
            SoundManager.PlaySound(SoundType.UISelect, null, 0.5f);
            
            // Wait before moving to next row
            yield return new WaitForSecondsRealtime(aiSelectionInterval);
        }
        // if its within the budget buy it
        if (mainBey != null && PlayerData.Coins >= totalCost)
        {
            PlayerData.DeductCoins(totalCost);
            // set all the selected parts as bought dynamically
            Crown selectedCrown = GetSelectedPart(SelectionOption.OptionType.Crown, crown);
            Link selectedLink = GetSelectedPart(SelectionOption.OptionType.Link, link);
            Driver selectedDriver = GetSelectedPart(SelectionOption.OptionType.Driver, driver);
            Bling selectedBling = GetSelectedPart(SelectionOption.OptionType.Bling, bling);
            if (selectedCrown != null) selectedCrown.SetBought(true);
            if (selectedLink != null) selectedLink.SetBought(true);
            if (selectedDriver != null) selectedDriver.SetBought(true);
            if (selectedBling != null) selectedBling.SetBought(true);
            UpdateCoins();
            ToastManager.ShowToast(beyNameText.text + " purchased!", ToastType.Success, 3f, ToastPosition.TopLeft);
        }
        SelectingDone();
        isAISelecting = false;
        aiSelectionCoroutine = null;
    }
    
    private List<int> CalculateBestValueParts()
    {
        List<int> bestSelections = new();
        int availableCoins = mainBey != null ? PlayerData.Coins : 0;
        
        // First pass: Select best value parts without budget constraint (avoiding broken parts)
        List<int> idealSelections = new();
        for (int rowIndex = 0; rowIndex < selectedColsPerRow.Count; rowIndex++)
        {
            int rowLen = GetRowLength(rowIndex);
            if (rowLen <= 0)
            {
                idealSelections.Add(0);
                continue;
            }
            
            int bestIndex = 0;
            float bestValue = float.MinValue;
            bool foundNonBroken = false;
            
            for (int colIndex = 1; colIndex < rowLen; colIndex++)
            {
                float value = CalculatePartValue(rowIndex, colIndex);
                
                if (value > bestValue)
                {
                    bestValue = value;
                    bestIndex = colIndex;
                    foundNonBroken = true;
                }
            }
            
            // If no non-broken parts found, fall back to first available part
            if (!foundNonBroken)
            {
                InGameLogger.Instance.LogWarning($"AI: No non-broken parts found for row {rowIndex}, using second available part");
                bestIndex = 1;
            }
            
            idealSelections.Add(bestIndex);
        }
        
        // Calculate total cost of ideal selection
        int totalIdealCost = 0;
        for (int i = 0; i < idealSelections.Count; i++)
        {
            totalIdealCost += GetPartCostAt(i, idealSelections[i]);
        }
        
        // If ideal selection is within budget, use it
        if (totalIdealCost <= availableCoins)
        {
            return idealSelections;
        }
        
        // Budget-constrained selection: Use iterative optimization (avoiding broken parts)
        bestSelections = new List<int>(idealSelections);
        
        // Try to reduce cost while maintaining as much value as possible
        for (int attempts = 0; attempts < 5; attempts++) // Limit iterations to prevent infinite loops
        {
            int currentTotalCost = 0;
            for (int i = 0; i < bestSelections.Count; i++)
            {
                currentTotalCost += GetPartCostAt(i, bestSelections[i]);
            }
            
            if (currentTotalCost <= availableCoins)
                break; // We're within budget
            
            // Find the part with worst value-to-cost ratio and try to replace it
            int worstPartRow = -1;
            float worstRatio = float.MaxValue;
            
            for (int rowIndex = 0; rowIndex < bestSelections.Count; rowIndex++)
            {
                int currentCol = bestSelections[rowIndex];
                float currentCost = GetPartCostAt(rowIndex, currentCol);
                float currentValue = CalculatePartValueRaw(rowIndex, currentCol); // Use raw value without budget bonus
                
                if (currentCost > 0)
                {
                    float ratio = currentValue / currentCost;
                    if (ratio < worstRatio)
                    {
                        worstRatio = ratio;
                        worstPartRow = rowIndex;
                    }
                }
            }
            
            if (worstPartRow == -1) break; // Safety check
            
            // Try to find a cheaper non-broken alternative for this part
            int bestAlternative = bestSelections[worstPartRow];
            float bestAlternativeValue = float.MinValue;
            int rowLen = GetRowLength(worstPartRow);
            bool foundAffordableNonBroken = false;
            
            for (int colIndex = 0; colIndex < rowLen; colIndex++)
            {
                    
                int costWithAlternative = currentTotalCost - GetPartCostAt(worstPartRow, bestSelections[worstPartRow]) + GetPartCostAt(worstPartRow, colIndex);
                
                if (costWithAlternative <= availableCoins)
                {
                    float value = CalculatePartValue(worstPartRow, colIndex);
                    if (value > bestAlternativeValue)
                    {
                        bestAlternativeValue = value;
                        bestAlternative = colIndex;
                        foundAffordableNonBroken = true;
                    }
                }
            }
            
            // Only update if we found a better non-broken alternative
            if (foundAffordableNonBroken)
            {
                bestSelections[worstPartRow] = bestAlternative;
            }
        }
        
        // Final fallback: If still over budget, select cheapest non-broken parts
        int finalTotalCost = 0;
        for (int i = 0; i < bestSelections.Count; i++)
        {
            finalTotalCost += GetPartCostAt(i, bestSelections[i]);
        }
        
        if (finalTotalCost > availableCoins)
        {
            Debug.LogWarning("AI: Falling back to cheapest non-broken parts selection due to budget constraints");
            for (int rowIndex = 0; rowIndex < selectedColsPerRow.Count; rowIndex++)
            {
                int rowLen = GetRowLength(rowIndex);
                int cheapestIndex = 0;
                int cheapestCost = int.MaxValue;
                bool foundNonBroken = false;
                
                // First try to find cheapest non-broken part
                for (int colIndex = 0; colIndex < rowLen; colIndex++)
                {
                        
                    int cost = GetPartCostAt(rowIndex, colIndex);
                    if (cost < cheapestCost)
                    {
                        cheapestCost = cost;
                        cheapestIndex = colIndex;
                        foundNonBroken = true;
                    }
                }
                
                // If no non-broken parts found, fall back to cheapest overall (including broken)
                if (!foundNonBroken)
                {
                    Debug.LogWarning($"AI: No affordable non-broken parts found for row {rowIndex}, selecting cheapest overall");
                    cheapestCost = int.MaxValue;
                    for (int colIndex = 0; colIndex < rowLen; colIndex++)
                    {
                        int cost = GetPartCostAt(rowIndex, colIndex);
                        if (cost < cheapestCost)
                        {
                            cheapestCost = cost;
                            cheapestIndex = colIndex;
                        }
                    }
                }
                
                bestSelections[rowIndex] = cheapestIndex;
            }
        }
        
        return bestSelections;
    }
    
    private float CalculatePartValue(int rowIndex, int colIndex)
    {
        float cost = GetPartCostAt(rowIndex, colIndex);
        float weight = GetPartWeightAt(rowIndex, colIndex);
        float spin = GetPartSpinAt(rowIndex, colIndex);
        float resistance = GetPartResistanceAt(rowIndex, colIndex);
        
        // Avoid division by zero
        if (cost <= 0) cost = 0.1f;
        
        // Calculate total stats (normalized)
        float totalStats = (weight * 0.3f) + (spin * 0.4f) + (resistance * 0.3f);
        
        // Value = Stats per cost (higher is better)
        float value = totalStats / cost;
        
        // Bonus for parts that are affordable
        if (mainBey != null && cost <= PlayerData.Coins)
        {
            value *= 1.2f; // 20% bonus for affordable parts
        }
        return value;
    }
    
    private float CalculatePartValueRaw(int rowIndex, int colIndex)
    {
        float cost = GetPartCostAt(rowIndex, colIndex);
        float weight = GetPartWeightAt(rowIndex, colIndex);
        float spin = GetPartSpinAt(rowIndex, colIndex);
        float resistance = GetPartResistanceAt(rowIndex, colIndex);
        
        // Avoid division by zero
        if (cost <= 0) cost = 0.1f;
        
        // Calculate total stats (normalized) - no budget bonus
        float totalStats = (weight * 0.3f) + (spin * 0.4f) + (resistance * 0.3f);
        
        // Value = Stats per cost (higher is better) - raw calculation without affordability bonus
        return totalStats / cost;
    }

    public void CalculateUI()
    {
        var enabledOpts = GetEnabledOptions();
        int enabledCount = enabledOpts.Count;

        float totalWeight = 0f;
        float totalSpin = 0f;
        float totalResistance = 0f;
        int totalCost = 0;

        for (int i = 0; i < enabledCount; i++)
        {
            selectedColsPerRow.TryGetValue(i, out int selCol);
            int rowLen = GetRowLength(i);
            if (rowLen <= 0) continue;
            selCol = Mathf.Clamp(selCol, 0, rowLen - 1);

            totalWeight += GetPartWeightAt(i, selCol);
            totalSpin += GetPartSpinAt(i, selCol);
            totalResistance += GetPartResistanceAt(i, selCol);
            totalCost += GetPartCostAt(i, selCol);
        }

        weightSlider.value = totalWeight;
        spinSlider.value = totalSpin;
        resistanceSlider.value = totalResistance;
        
        if(totalCost > PlayerData.Coins)
        {
            totalCostText.color = Color.red;
        }
        else
        {
            totalCostText.color = Color.black;
        }
        totalCostText.text = $"₱{totalCost:0.##}";
        this.totalCost = totalCost;
    }

    // helper: cost for a part at an option index / column
    int GetPartCostAt(int optionIndex, int col)
    {
        if (optionIndex < 0 || optionIndex >= availableOptions.Count) return 0;
        var opt = availableOptions[optionIndex];

        return opt.type switch
        {
            SelectionOption.OptionType.Driver => driver != null && col >= 0 && col < driver.Count ? driver[col].GetCost() : 0,
            SelectionOption.OptionType.Link => link != null && col >= 0 && col < link.Count ? link[col].GetCost() : 0,
            SelectionOption.OptionType.Crown => crown != null && col >= 0 && col < crown.Count ? crown[col].GetCost() : 0,
            SelectionOption.OptionType.Bling => bling != null && col >= 0 && col < bling.Count ? bling[col].GetCost() : 0,
            // If other parts have cost in your project, add cases here (e.g. Crown, Link, Driver).
            _ => 0,
        };
    }

    float GetPartWeightAt(int optionIndex, int col)
    {
        if (optionIndex < 0 || optionIndex >= availableOptions.Count) return 0f;
        var opt = availableOptions[optionIndex];

        switch (opt.type)
        {
            case SelectionOption.OptionType.Crown:
                return crown != null && col >= 0 && col < crown.Count ? crown[col].GetWeight() : 0f;
            case SelectionOption.OptionType.Link:
                return link != null && col >= 0 && col < link.Count ? link[col].GetWeight() : 0f;
            case SelectionOption.OptionType.Driver:
                return driver != null && col >= 0 && col < driver.Count ? driver[col].GetWeight() : 0f;
            case SelectionOption.OptionType.Bling:
                return 0f;
            default: return 0f;
        }
    }

    float GetPartSpinAt(int optionIndex, int col)
    {
        if (optionIndex < 0 || optionIndex >= availableOptions.Count) return 0f;
        var opt = availableOptions[optionIndex];

        switch (opt.type)
        {
            case SelectionOption.OptionType.Crown:
                return crown != null && col >= 0 && col < crown.Count ? crown[col].GetSpin() : 0f;
            case SelectionOption.OptionType.Link:
                return link != null && col >= 0 && col < link.Count ? link[col].GetSpin() : 0f;
            case SelectionOption.OptionType.Driver:
                return driver != null && col >= 0 && col < driver.Count ? driver[col].GetSpin() : 0f;
            case SelectionOption.OptionType.Bling:
                return 0f;
            default: return 0f;
        }
    }

    float GetPartResistanceAt(int optionIndex, int col)
    {
        if (optionIndex < 0 || optionIndex >= availableOptions.Count) return 0f;
        var opt = availableOptions[optionIndex];

        switch (opt.type)
        {
            case SelectionOption.OptionType.Crown:
                return crown != null && col >= 0 && col < crown.Count ? crown[col].GetResistance() : 0f;
            case SelectionOption.OptionType.Link:
                return link != null && col >= 0 && col < link.Count ? link[col].GetResistance() : 0f;
            case SelectionOption.OptionType.Driver:
                return driver != null && col >= 0 && col < driver.Count ? driver[col].GetResistance() : 0f;
            case SelectionOption.OptionType.Bling:
                return 0f;
            default: return 0f;
        }
    }
    
    // helper: check if a part is broken at an option index / column
    bool IsPartBrokenAt(int optionIndex, int col)
    {
        if (optionIndex < 0 || optionIndex >= availableOptions.Count) return false;
        var opt = availableOptions[optionIndex];

        return opt.type switch
        {
            SelectionOption.OptionType.Driver => driver != null && col >= 0 && col < driver.Count ? driver[col].IsBroken : false,
            SelectionOption.OptionType.Link => link != null && col >= 0 && col < link.Count ? link[col].IsBroken : false,
            SelectionOption.OptionType.Crown => crown != null && col >= 0 && col < crown.Count ? crown[col].IsBroken : false,
            SelectionOption.OptionType.Bling => bling != null && col >= 0 && col < bling.Count ? bling[col].IsBroken : false,
            _ => false,
        };
    }

    public float GetCurrentPartWeight()
    {
        var enabledOpts = GetEnabledOptions();
        if (row < 0 || row >= enabledOpts.Count) return 0f;
        return GetPartWeightAt(row, col);
    }

    public float GetCurrentPartSpin()
    {
        var enabledOpts = GetEnabledOptions();
        if (row < 0 || row >= enabledOpts.Count) return 0f;
        return GetPartSpinAt(row, col);
    }

    public float GetCurrentPartResistance()
    {
        var enabledOpts = GetEnabledOptions();
        if (row < 0 || row >= enabledOpts.Count) return 0f;
        return GetPartResistanceAt(row, col);
    }
    #endregion

    #region Input Handling
    public void OnMove(InputAction.CallbackContext context)
    {
        // 1. Basic Checks
        if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect) return;
        if (isInGame) return;
        
        // Extract value
        Vector2 v = context.ReadValue<Vector2>();
        
        // Handle input based on phase
        if (context.performed)
        {
            // Initial input - process immediately and start holding timer
            MoveCursor(v);
            heldMoveInput = v;
            moveInputTimer = moveInputInterval;
        }
        else if (context.canceled)
        {
            // Input released - stop holding
            heldMoveInput = Vector2.zero;
            moveInputTimer = 0f;
        }
    }

    private void MoveCursor(Vector2 v)
    {
        if (isInGame || isReady) return;
        if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect) return;
        
        // Prevent manual movement during AI selection
        if (isAISelecting) return;

        var enabledOpts = GetEnabledOptions();
        int optCount = enabledOpts.Count;

        if (Mathf.Abs(v.y) > Mathf.Abs(v.x))
        {
            // Vertical: change row
            int newRow = Mod(row - Mathf.RoundToInt(v.y), optCount);

            if (newRow != row)
            {
                row = newRow;
                AttachUIToRow(row);

                int saved = selectedColsPerRow.ContainsKey(row) ? selectedColsPerRow[row] : 0;
                col = Mathf.Clamp(saved, 0, Mathf.Max(0, GetRowLength(row) - 1));
                ApplySelection();
                // if row is the last one
                if(row == optCount - 1)
                {
                    PlayDisassembleAnimation();
                }
            }
        }
        else
        {
            // Horizontal: change column
            int length = Mathf.Max(1, GetRowLength(row));
            int direction = Mathf.RoundToInt(v.x);
            col = Mod(col + direction, length);
            selectedColsPerRow[row] = col;
            ApplySelection();
            
            // Apply pendulum impulse based on horizontal movement
            if (enablePendulumPhysics)
            {
                ApplyPendulumImpulse(direction);
            }
        }
        SoundManager.PlaySound(SoundType.UIMove, null, 0.5f);
    }

    public void SetReady(bool ready)
    {
        isReady = ready;
        readyIndicator.SetActive(ready);
    }

    public void OnSelect(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            // Initial input - process immediately and start holding timer
            PerformSelect();
            isSelectHeld = true;
            selectInputTimer = selectInputInterval;
        }
        else if (context.canceled)
        {
            // Input released - stop holding
            isSelectHeld = false;
            selectInputTimer = 0f;
        }
    }

    private void PerformSelect()
    {
        if (isInGame || isReady) return;
        if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect) return;

        // Prevent manual selection during AI operation
        if (isAISelecting) return;

        var enabledOpts = GetEnabledOptions();

        if (row >= enabledOpts.Count - 1)
        {
            if (errorBling.activeSelf || errorCrown.activeSelf || errorLink.activeSelf || errorDriver.activeSelf)
            {
                SoundManager.PlaySound(SoundType.UIError, null, 0.7f);
                return;
            }
            if (totalCost <= 0)
            {
                // means it is already bought
            }
            else if (mainBey != null && PlayerData.Coins >= totalCost)
            {
                PlayerData.DeductCoins(totalCost);
                // set all the selected parts as bought dynamically
                Crown selectedCrown = GetSelectedPart(SelectionOption.OptionType.Crown, crown);
                Link selectedLink = GetSelectedPart(SelectionOption.OptionType.Link, link);
                Driver selectedDriver = GetSelectedPart(SelectionOption.OptionType.Driver, driver);
                Bling selectedBling = GetSelectedPart(SelectionOption.OptionType.Bling, bling);
                if (selectedCrown != null) selectedCrown.SetBought(true);
                if (selectedLink != null) selectedLink.SetBought(true);
                if (selectedDriver != null) selectedDriver.SetBought(true);
                if (selectedBling != null) selectedBling.SetBought(true);

                UpdateCoins();
                ToastManager.ShowToast(beyNameText.text + " purchased!", ToastType.Success, 3f, ToastPosition.TopLeft);
            }
            else if (mainBey != null && PlayerData.Coins < totalCost)
            {
                SoundManager.PlaySound(SoundType.UIError, null, 0.7f);
                UpdateFinalInfoText("low coins!");
                return;
            }
            // Last option selected
            SelectingDone();
        }
        else
        {
            // Move to next row
            row = Mod(row + 1, enabledOpts.Count);
            AttachUIToRow(row);

            int saved = selectedColsPerRow.ContainsKey(row) ? selectedColsPerRow[row] : 0;
            col = Mathf.Clamp(saved, 0, Mathf.Max(0, GetRowLength(row) - 1));
            ApplySelection();
            SoundManager.PlaySound(SoundType.UISelect, null, 1f);
        }
    }

    private void SelectingDone()
    {
        headlineController.ShowCycling("ready!", Color.white, 1f, HeadlineController.TextEffect.Rainbow, HeadlineController.BgEffect.None);
        isReady = true;
        readyIndicator.SetActive(true);
        gameTipText.text = Register.GetRandomTip();
        SoundManager.PlaySound(SoundType.UIReady, null, 0.5f);
        GameManager.Instance.CheckAllReady();
    }

    /// <summary>
    /// Called when cancel button is first pressed down.
    /// </summary>
    public void OnCancelStarted()
    {
        if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect) return;
        
        isCancelHeld = true;
        
        // Start long press check coroutine
        if (longPressCheckCoroutine != null)
            StopCoroutine(longPressCheckCoroutine);
        longPressCheckCoroutine = StartCoroutine(CheckLongPressCoroutine());
    }

    /// <summary>
    /// Called when cancel button is released. Duration is provided by the Input System.
    /// </summary>
    public void OnCancelReleased(double duration)
    {
        if (GameManager.Instance.CurrentState != GameManager.GameStates.PlayerSelect) return;
        Debug.Log($"Cancel released after {duration} seconds");
        isCancelHeld = false;
        
        // Stop long press check coroutine
        if (longPressCheckCoroutine != null)
        {
            StopCoroutine(longPressCheckCoroutine);
            longPressCheckCoroutine = null;
        }
        
        if (isCountdownActive)
        {
            // Cancel the countdown if it was active
            CancelMainMenuCountdown();
        }
        else if (duration < quickPressThreshold && isReady)
        {
            // Quick press - normal cancel action (only if ready)
            SoundManager.PlaySound(SoundType.UICancel, null, 0.7f);
            CalculateUI();
            ResetDone();
        }
        // Note: Long press without countdown completion or quick press when not ready does nothing
    }

    public void ResetDone()
    {
        UpdateFinalInfoText("ready?");
        isReady = false;
        isInGame = false;
        readyIndicator.SetActive(false);
    }
    #endregion

    #region Selection Logic
    int GetRowLength(int optionIndex)
    {
        if (optionIndex < 0 || optionIndex >= availableOptions.Count) return 0;
        var opt = availableOptions[optionIndex];

        switch (opt.type)
        {
            case SelectionOption.OptionType.Crown: return crown != null ? crown.Count : 0;
            case SelectionOption.OptionType.Link: return link != null ? link.Count : 0;
            case SelectionOption.OptionType.Driver: return driver != null ? driver.Count : 0;
            case SelectionOption.OptionType.Bling: return bling != null ? bling.Count : 0;
            default: return 0;
        }
    }
    void CheckForBrokenParts()
    {
        UpdateFinalInfoText(errorCrown.activeSelf || errorLink.activeSelf || errorDriver.activeSelf || errorBling.activeSelf ? "part broken!" : "ready?");
    }
    void ApplySelection(bool useRow = true)
    {
        var enabledOpts = GetEnabledOptions();

        for (int i = 0; i < enabledOpts.Count; i++)
        {
            enabledOpts[i].uiRow.transform.localScale = Vector3.one * (i == row ? 1.1f : 1.0f);

            if (useRow && i != row) continue;

            int selCol = selectedColsPerRow.ContainsKey(i) ? selectedColsPerRow[i] : 0;
            selCol = Mathf.Clamp(selCol, 0, Mathf.Max(0, GetRowLength(i) - 1));

            switch (enabledOpts[i].type)
            {
                case SelectionOption.OptionType.Crown:
                    ActivatePart(crown, selCol, DisplayCrownInfo);
                    UpdateIndicators(crownIndicator, crown, selCol);
                    break;
                case SelectionOption.OptionType.Link:
                    ActivatePart(link, selCol, DisplayLinkInfo);
                    UpdateIndicators(linkIndicator, link, selCol);
                    break;
                case SelectionOption.OptionType.Driver:
                    ActivatePart(driver, selCol, DisplayDriverInfo);
                    UpdateIndicators(driverIndicator, driver, selCol);
                    break;
                case SelectionOption.OptionType.Bling:
                    ActivatePart(bling, selCol, DisplayBlingInfo);
                    break;
                case SelectionOption.OptionType.Finish:
                    UpdateFinalChip();
                    break;
            }
        }

        ShakeSelected(playerSelectUI.transform);
        CheckForBrokenParts();
        CalculateUI();
        UpdateBeyName();
    }

    private void UpdateFinalChip()
    {
        if (chipDisplaySystem != null)
        {
            Crown selectedCrown = GetSelectedPart(SelectionOption.OptionType.Crown, crown);
            Link selectedLink = GetSelectedPart(SelectionOption.OptionType.Link, link);
            Driver selectedDriver = GetSelectedPart(SelectionOption.OptionType.Driver, driver);
            Bling selectedBling = GetSelectedPart(SelectionOption.OptionType.Bling, bling);
            chipDisplaySystem.DisplayChipsForParts(selectedCrown, selectedLink, selectedDriver, selectedBling);
        }
    }

    private void UpdateIndicators<T>(Image[] indicator, List<T> parts, int selCol) where T : Part
    {
        if (indicator == null || parts == null) return;

        int count = Mathf.Max(0, parts.Count);
        int selected = Mathf.Clamp(selCol, 0, Mathf.Max(0, count - 1));

        // Find cheapest and 2nd cheapest parts
        int cheapestIdx = -1;
        int secondCheapestIdx = -1;
        int minCost = int.MaxValue;
        int secondMinCost = int.MaxValue;

        for (int i = 0; i < count; i++)
        {
            if (parts[i] == null) continue;
            int cost = parts[i].GetCost();
            
            if (cost < minCost)
            {
                secondMinCost = minCost;
                secondCheapestIdx = cheapestIdx;
                minCost = cost;
                cheapestIdx = i;
            }
            else if (cost < secondMinCost)
            {
                secondMinCost = cost;
                secondCheapestIdx = i;
            }
        }

        for (int i = 0; i < indicator.Length; i++)
        {
            var img = indicator[i];
            if (img == null) continue;

            bool active = i < count;
            img.gameObject.SetActive(active);
            if (!active) continue;

            img.sprite = (i == selected) ? selectedSprite : notSelectedSprite;
            // Color logic
            Color displayColor = Color.white; // Default color
            if (i < parts.Count && parts[i] != null)
            {
                // Check if broken (red)
                if (parts[i].IsBroken)
                {
                    displayColor = Color.red;
                }
                // Check if cheapest (green)
                else if (i == cheapestIdx)
                {
                    displayColor = Color.green;
                }
                // Check if 2nd cheapest (lighter green/yellow-green)
                else if (i == secondCheapestIdx)
                {
                    displayColor = new Color(0.5f, 1f, 0.5f); // Light green
                }
            }
            img.color = displayColor;
        }
    }

    private void ActivatePart<T>(List<T> parts, int selectedIndex, System.Func<T, bool> displayInfo) where T : MonoBehaviour
    {
        if (parts == null || parts.Count <= 0) return;

        for (int i = 0; i < parts.Count; i++)
            parts[i].gameObject.SetActive(i == selectedIndex);

        var selected = parts[selectedIndex];
        ShakeSelected(selected.transform);
        displayInfo(selected);
        ParticleEffectManager.Instance.PlayEffect(selected.transform.position, ParticleEffectType.Spark);
    }
    void UpdateBeyName()
    {
        if (beyNameText != null && isInitialBey)
            beyNameText.text = GenerateRandomBeyName();
    }

    void AttachUIToRow(int optionIndex)
    {
        var enabledOpts = GetEnabledOptions();
        if (optionIndex < 0 || optionIndex >= enabledOpts.Count) return;
        
        var opt = enabledOpts[optionIndex];
        if (playerSelectUI != null && opt.uiRow != null)
            playerSelectUI.transform.SetParent(opt.uiRow.transform, false);
    }
    void ShakeSelected(Transform t)
    {
        if (t == null || shakeCoroutine != null) return;
        if (this.isActiveAndEnabled)
            shakeCoroutine = StartCoroutine(ShakeTransform(t, SHAKE_DURATION, SHAKE_MAGNITUDE));
    }

    IEnumerator ShakeTransform(Transform target, float duration, float magnitude)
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

    public void PlayDisassembleAnimation()
    {
        if (disassembleCoroutine != null)
            return;
        disassembleCoroutine = StartCoroutine(DisassembleAndReassemble());
    }

    IEnumerator DisassembleAndReassemble()
    {
        // Store original positions
        Vector3 crownOriginal = beyCrown.transform.localPosition;
        Vector3 linkOriginal = beyLink.transform.localPosition;
        Vector3 driverOriginal = beyDriver.transform.localPosition;
        
        // Disassemble settings
        float disassembleDistance = 2f;
        float disassembleDuration = 0.5f;
        float waitDuration = 2f;
        float reassembleDuration = 0.5f;
        
        // Disassemble - move parts apart
        float elapsed = 0f;
        while (elapsed < disassembleDuration)
        {
            float t = elapsed / disassembleDuration;
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            
            beyCrown.transform.localPosition = Vector3.Lerp(crownOriginal, crownOriginal + Vector3.up * disassembleDistance, smoothT);
            beyDriver.transform.localPosition = Vector3.Lerp(driverOriginal, driverOriginal + Vector3.down * disassembleDistance, smoothT);
            // beyLink stays at linkOriginal (no movement)
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        // Ensure final positions are exact
        beyCrown.transform.localPosition = crownOriginal + Vector3.up * disassembleDistance;
        beyDriver.transform.localPosition = driverOriginal + Vector3.down * disassembleDistance;
        
        // Wait before reassembling (can be interrupted by player ready)
        float waitElapsed = 0f;
        while (waitElapsed < waitDuration)
        {
            if (isReady)
            {
                // Player is ready, reduce wait time to almost instant
                reassembleDuration = 0.2f;
                break;
            }
            waitElapsed += Time.deltaTime;
            yield return null;
        }
        
        // Reassemble - move parts back
        elapsed = 0f;
        Vector3 crownCurrent = beyCrown.transform.localPosition;
        Vector3 driverCurrent = beyDriver.transform.localPosition;
        
        while (elapsed < reassembleDuration)
        {
            float t = elapsed / reassembleDuration;
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            
            beyCrown.transform.localPosition = Vector3.Lerp(crownCurrent, crownOriginal, smoothT);
            beyDriver.transform.localPosition = Vector3.Lerp(driverCurrent, driverOriginal, smoothT);
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        // Ensure final positions are exact
        beyCrown.transform.localPosition = crownOriginal;
        beyDriver.transform.localPosition = driverOriginal;
        
        disassembleCoroutine = null;
    }

    int Mod(int a, int m)
    {
        if (m <= 0) return 0;
        int r = a % m;
        return r < 0 ? r + m : r;
    }

    public void InitializeBuild(bool isFast = false)
    {
        if (isFast)
        {
            // Find best parts for each enabled option
            var enabledOpts = GetEnabledOptions();
            for (int i = 0; i < enabledOpts.Count; i++)
            {
                int bestIdx = FindBestPart(i);
                selectedColsPerRow[i] = bestIdx;
            }
            row = GetEnabledOptions().Count - 1;
            ApplySelection(true);
        }
        TransferBuild(mainBey);
    }

    private int FindBestPart(int optionIndex)
    {
        if (optionIndex < 0 || optionIndex >= availableOptions.Count) return 0;
        var opt = availableOptions[optionIndex];

        int bestIdx = 0;
        float bestScore = float.MinValue;

        switch (opt.type)
        {
            case SelectionOption.OptionType.Crown:
                if (crown != null && crown.Count > 0)
                {
                    for (int i = 0; i < crown.Count; i++)
                    {
                        float score = (crown[i].GetWeight() * 0.4f) + (crown[i].GetSpin() * 0.4f) + (crown[i].GetResistance() * 0.2f);
                        if (score > bestScore) { bestScore = score; bestIdx = i; }
                    }
                }
                break;
            case SelectionOption.OptionType.Link:
                if (link != null && link.Count > 0)
                {
                    for (int i = 0; i < link.Count; i++)
                    {
                        float score = (link[i].GetWeight() * 0.3f) + (link[i].GetSpin() * 0.5f) + (link[i].GetResistance() * 0.2f);
                        if (score > bestScore) { bestScore = score; bestIdx = i; }
                    }
                }
                break;
            case SelectionOption.OptionType.Driver:
                if (driver != null && driver.Count > 0)
                {
                    for (int i = 0; i < driver.Count; i++)
                    {
                        float score = (driver[i].GetWeight() * 0.2f) + (driver[i].GetSpin() * 0.3f) + (driver[i].GetResistance() * 0.5f);
                        if (score > bestScore) { bestScore = score; bestIdx = i; }
                    }
                }
                break;
        }

        return bestIdx;
    }

    public void TransferBuild(BeyMovement selectedBey)
    {
        if (isInGame) return;
        isInGame = true;
        beyHolder.transform.GetChild(0).SetParent(null, true);
        selectedBey.transform.localScale = Vector3.one;
        selectedBey.SetBeyName(beyNameText.text);
        selectedBey.Initialize(GetTotalSpin(), GetTotalWeight(), GetTotalResistance(), beyNameText.text, isAI);
        
        // Link the bey to this player's global data via player ID
        if (!string.IsNullOrEmpty(playerId))
            selectedBey.SetPlayerId(playerId);
        
        // Get selected parts by finding their option indices dynamically
        Crown selectedCrown = GetSelectedPart(SelectionOption.OptionType.Crown, crown);
        Link selectedLink = GetSelectedPart(SelectionOption.OptionType.Link, link);
        Driver selectedDriver = GetSelectedPart(SelectionOption.OptionType.Driver, driver);
        
        selectedBey.SetComponent(selectedCrown, selectedLink, selectedDriver);
        isInitialBey = false;
    }

    private T GetSelectedPart<T>(SelectionOption.OptionType optionType, List<T> partsList) where T : MonoBehaviour
    {
        if (partsList == null || partsList.Count == 0 ) return null;
        
        // Use cached mapping for O(1) lookup
        if (!optionTypeToIndex.TryGetValue(optionType, out int optionIndex))
        {
            Debug.LogWarning($"Option type {optionType} not found in cache.");
            return null;
        }
        
        if (!selectedColsPerRow.TryGetValue(optionIndex, out int colIndex))
        {
            Debug.LogWarning($"No selected column for option index {optionIndex}.");
            return null;
        }
            
        colIndex = Mathf.Clamp(colIndex, 0, partsList.Count - 1);
        return partsList[colIndex];
    }

    public void ResetGame()
    {
        ResetDone();
        mainBey.SetState(BeyState.Offline);
        mainBey.ResetBlade();
        mainBey.transform.SetParent(beyHolder.transform, true);
        // reset rotation
        mainBey.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        mainBey.transform.localScale = Vector3.one;
        // remove all the parts except the active one
        for (int i = 0; i < availableOptions.Count; i++)
        {
            selectedColsPerRow[i] = 0;
        }
        GetNewParts();
        ApplySelection(false);

        // OpenBlingShop();
        UpdateScore();
        UpdateCoins();
        // if (isAI && enableSmartSelection)
        // {
        //     StartAISelection();
        // }
        SoundManager.PlaySound(SoundType.UIShopStart, null, 0.7f);
    }

    public void StartGame()
    {
        RemovePartsExceptActive(beyCrown.transform);
        RemovePartsExceptActive(beyLink.transform);
        RemovePartsExceptActive(beyDriver.transform);
        RemovePartsExceptActive(beyBling.transform);

        ClearPartsExceptActive(crown);
        ClearPartsExceptActive(link);
        ClearPartsExceptActive(driver);
        ClearPartsExceptActive(bling);
    }

    void OpenNormalShop()
    {
        foreach (var opt in availableOptions)
        {
            if(opt.type == SelectionOption.OptionType.Finish) continue;
            if(opt.type == SelectionOption.OptionType.Bling) {
                opt.uiRow.SetActive(false);
                opt.enabled = false;
                continue;
            }
            opt.uiRow.SetActive(true);
            opt.enabled = true;
        }
    }

    void OpenBlingShop()
    {
        Crown selectedCrown = GetSelectedPart(SelectionOption.OptionType.Crown, crown);
        if (selectedCrown != null && selectedCrown.IsBroken)
        {
            EnableOption(SelectionOption.OptionType.Crown);
        }else
        {
            DisableOption(SelectionOption.OptionType.Crown);
        }
        
        Link selectedLink = GetSelectedPart(SelectionOption.OptionType.Link, link);
        if (selectedLink != null && selectedLink.IsBroken)
        {
            EnableOption(SelectionOption.OptionType.Link);
        } else
        {
            DisableOption(SelectionOption.OptionType.Link);
        }
        
        Driver selectedDriver = GetSelectedPart(SelectionOption.OptionType.Driver, driver);
        if (selectedDriver != null && selectedDriver.IsBroken)
        {
            EnableOption(SelectionOption.OptionType.Driver);
        } else
        {
            DisableOption(SelectionOption.OptionType.Driver);
        }
        // EnableOption(SelectionOption.OptionType.Bling);
    }

    float GetTotalSpin()
    {
        float total = 0f;
        var enabledOpts = GetEnabledOptions();
        for (int i = 0; i < enabledOpts.Count; i++)
        {
            int selCol = selectedColsPerRow.ContainsKey(i) ? selectedColsPerRow[i] : 0;
            int rowLen = GetRowLength(i);
            if (rowLen <= 0) continue;
            selCol = Mathf.Clamp(selCol, 0, rowLen - 1);
            total += GetPartSpinAt(i, selCol);
        }
        return total;
    }

    float GetTotalWeight()
    {
        float total = 0f;
        var enabledOpts = GetEnabledOptions();
        for (int i = 0; i < enabledOpts.Count; i++)
        {
            int selCol = selectedColsPerRow.ContainsKey(i) ? selectedColsPerRow[i] : 0;
            int rowLen = GetRowLength(i);
            if (rowLen <= 0) continue;
            selCol = Mathf.Clamp(selCol, 0, rowLen - 1);
            total += GetPartWeightAt(i, selCol);
        }
        return total;
    }

    float GetTotalResistance()
    {
        float total = 0f;
        var enabledOpts = GetEnabledOptions();
        for (int i = 0; i < enabledOpts.Count; i++)
        {
            int selCol = selectedColsPerRow.ContainsKey(i) ? selectedColsPerRow[i] : 0;
            int rowLen = GetRowLength(i);
            if (rowLen <= 0) continue;
            selCol = Mathf.Clamp(selCol, 0, rowLen - 1);
            total += GetPartResistanceAt(i, selCol);
        }
        return total;
    }
    string[] baseNames = {
            // Existing
            "Blorb","Glorb","Plumbus","Zlorpian","Squanch","Fleeb","Dingus","Goober",
            "Blip","Zorp","Glorp","Bleep","Bonk","Zonk","Plop","Schlorp","Gribble",
            "Wombo","Combo","Doink","Boink","Flurbo","Shleem","Grumbo","Plumbis",
            "Schloop","Dingle","Blorbo","Glorbo","Zibble","Wubba","Flibber","Gleep",
            "Blurp","Glorph","Zlobby","Schlurp","Fleebly","Squibb","Blorpy","Gribby",
            "Wumble","Doinky","Flurble","Shlorpy","Glorp","Blurby","Zorp","Schlorb",
            "Goofle","Bloople","Zibber","Wubble","Flibbery","Gleepy","Blorbly","Glorbly",
            
            // Enhanced: Sharp Plosives & 'V/Z' Sounds
            "Spoot", "Gnarp", "Vlorp", "Quonk", "Sneeble", "Chortle", "Poot", "Zoint", 
            "Splart", "Flerp", "Skree", "Morp", "Vip", "Vap", "Voop", "Crunk", "Splort",
            "Gazorp", "Snart", "Weeb", "Snoot", "Zib", "Bwarb", "Thwomp", "Meep", "Yarble",
            "Glarb", "Snork", "Ploopy", "Zibzab", "Froop", "Krelp", "Vorp", "Shmeeb",
            "Glip", "Glop", "Crumbles", "Fub", "Nub", "Wub", "Zub", "Jub", "Quibble"
        };

        string[] prefixes = {
            // Existing
            "Plumbo", "Glorby", "Zlorpy", "Schlompy", "Fleeble", "Squanchy",
            "Blorby", "Gribby", "Wombly", "Doinky", "Flurby", "Shloompy",
            "Glorpo", "Blippy", "Zorpo", "Schlorpy", "Goopy", "Bloopy",
            "Blurby", "Glorpho", "Zlobbo", "Schlurpy", "Fleebly", "Squibby",
            "Blorpo", "Gribbo", "Wumbly", "Doinko", "Flurbly", "Shlorpo",
            "Glurbo", "Blurpo", "Zorpy", "Schlorbo", "Goofby", "Blurphy",
            
            // Enhanced: Textural & Adjectival
            "Sanky", "Wonky", "Jiggli", "Crusty", "Sloppy", "Greasy", "Stinky", 
            "Wobbly", "Floopy", "Zesty", "Funky", "Slimey", "Sticky", "Chunky", 
            "Squeaky", "Drippy", "Fuzzy", "Scuzzy", "Gooey", "Prickly", "Squishy",
            "Mega", "Giga", "Uber", "Nano", "Pico", "Hyper", "Super", "Ultra",
            "Snaggly", "Wiggly", "Janky", "Wonky", "Zippity", "Zoomy", "Boingy"
        };

        string[] suffixes = {
            // Existing
            "dorf", "borp", "gorp", "zorp", "plorp", "blop",
            "schmorp", "dingle", "wobble", "gobble", "flub", "schlub",
            "beep", "boop", "inator", "tron", "zoid", "goop",
            
            // Enhanced: Techno-Babble, Diminutives & Titles
            "stein", "berg", "snoot", "face", "pants", "noodle", "bucket",
            "meister", "boy", "lad", "nik", "ster", "bop", "toot", "thud",
            "whiz", "fuzz", "azoid", "ulon", "itar", "otron", "omatic",
            "snout", "bottom", "head", "brain", "juice", "sauce", "cakes",
            "fart", "burp", "sneeze", "weasel", "monkey", "chicken", "biscuit"
        };

        string[] goofyAdjectives = {
            // Texture & Mess
            "Soggy", "Crusty", "Goopy", "Sticky", "Greasy", 
            "Slimy", "Fuzzy", "Scuzzy", "Yeasty", "Sudsy",

            // Shape & Stance
            "Tubby", "Stubby", "Lumpy", "Squat", "Puny", 
            "Bulky", "Pudgy", "Boney", "Blobby", "Rolly",

            // State & Vibe
            "Wonky", "Janky", "Derpy", "Loopy", "Kooky", 
            "Dizzy", "Giddy", "Dopey", "Zesty", "Funky",

            // Movement
            "Wiggly", "Jiggly", "Bouncy", "Speedy", 
            "Slowy", "Twisty", "Shaky", "Fizzy", "Zoomy"
        };

        string[] rareAffixes = { "X", "MK", "Prime" };
    string GenerateRandomBeyName()
    {
        const int maxLen = 19;
        var nameBuilder = new StringBuilder(maxLen);

        string Titleize(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var words = s.Split(new[] { ' ', '-', '_' }, System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
                if (words[i].Length > 0)
                    words[i] = char.ToUpperInvariant(words[i][0]) + (words[i].Length > 1 ? words[i].Substring(1).ToLowerInvariant() : "");
            return string.Join(" ", words);
        }

        string ToRoman(int num)
        {
            if (num <= 0) return "";
            var romanBuilder = new StringBuilder();
            var romans = new[] { "X","IX","V","IV","I" };
            var vals = new[] { 10,9,5,4,1 };
            for (int i = 0; i < vals.Length; i++)
                while (num >= vals[i]) { num -= vals[i]; romanBuilder.Append(romans[i]); }
            return romanBuilder.ToString();
        }

        float p = Random.value;

        // Build core name using StringBuilder
        if (p < 0.15f)
        {
            nameBuilder.Append(baseNames[Random.Range(0, baseNames.Length)]);
        }
        else if (p < 0.35f)
        {
            nameBuilder.Append(prefixes[Random.Range(0, prefixes.Length)]);
            if (Random.value < 0.25f) nameBuilder.Append("-");
            nameBuilder.Append(baseNames[Random.Range(0, baseNames.Length)]);
        }
        else if (p < 0.60f)
        {
            nameBuilder.Append(baseNames[Random.Range(0, baseNames.Length)]);
            if (Random.value < 0.35f) nameBuilder.Append("-");
            nameBuilder.Append(suffixes[Random.Range(0, suffixes.Length)]);
        }
        else
        {
            nameBuilder.Append(prefixes[Random.Range(0, prefixes.Length)]);
            if (Random.value < 0.5f) nameBuilder.Append("-");
            nameBuilder.Append(baseNames[Random.Range(0, baseNames.Length)]);
            nameBuilder.Append(" ");
            nameBuilder.Append(goofyAdjectives[Random.Range(0, goofyAdjectives.Length)]);
        }

        // Try to add numeric or roman flair if fits
        if (Random.value < 0.12f && nameBuilder.Length < maxLen - 4) // Reserve space for roman numeral
        {
            string roman = ToRoman(Random.Range(2, 8));
            if (nameBuilder.Length + roman.Length + 1 <= maxLen)
            {
                nameBuilder.Append(" ");
                nameBuilder.Append(roman);
            }
        }
        else if (Random.value < 0.08f && nameBuilder.Length < maxLen - 4) // Reserve space for number
        {
            string num = Random.Range(2, 100).ToString();
            if (nameBuilder.Length + num.Length + 1 <= maxLen)
            {
                nameBuilder.Append("-");
                nameBuilder.Append(num);
            }
        }

        // Maybe append rare affix if it fits
        if (Random.value < 0.06f)
        {
            string aff = rareAffixes[Random.Range(0, rareAffixes.Length)];
            var tempBuilder = new StringBuilder(maxLen);
            
            if (aff == "MK")
            {
                tempBuilder.Append(aff).Append(".").Append(Random.Range(1, 9)).Append(" ").Append(nameBuilder);
            }
            else if (aff == "Prime")
            {
                tempBuilder.Append(nameBuilder).Append(" ").Append(aff);
            }
            else
            {
                tempBuilder.Append(aff).Append(" ").Append(nameBuilder);
            }
            
            if (tempBuilder.Length <= maxLen)
            {
                nameBuilder.Clear();
                nameBuilder.Append(tempBuilder);
            }
        }

        // Trim if too long
        if (nameBuilder.Length > maxLen)
        {
            nameBuilder.Length = maxLen;
            // Remove trailing punctuation or incomplete parts
            while (nameBuilder.Length > 0 && 
                   (nameBuilder[nameBuilder.Length - 1] == '-' || 
                    nameBuilder[nameBuilder.Length - 1] == ' ' || 
                    nameBuilder[nameBuilder.Length - 1] == '_'))
            {
                nameBuilder.Length--;
            }
        }

        return Titleize(nameBuilder.ToString().ToLower());
    }

    #endregion

    #region Info Display and Material Description
    private void UpdateFinalInfoText(string newText)
    {
        if (finalInfoText == null || newText == lastFinalInfoText)
            return;
        
        finalInfoText.text = newText;
        lastFinalInfoText = newText;
    }


    private bool DisplayPartInfo<T>(string partType, T part, TextMeshProUGUI displayText, GameObject errorIndicator, ChipDisplaySystem chipDisplay = null) where T : Part
    {
        if (part == null)
        {
            if (errorIndicator != null)
                errorIndicator.SetActive(true);
            if (chipDisplay != null)
                chipDisplay.HideAllChips();
            return false;
        }
        
        // Use new MaterialData system for display
        string materialName = part.GetMaterialName();
        
        bool isBroken = part.IsBroken;
        errorIndicator.SetActive(isBroken);
        
        // Display chips for visual feedback
        if (chipDisplay != null)
            chipDisplay.DisplayChipsForPart(part);
        
        // Optional: Still show text info
        if (displayText != null)
            displayText.text = $"{(part.IsLucky ? "🍀" : "")}{partType.ToLower()}";
        
        return isBroken;
    }

    public bool DisplayCrownInfo(Crown crown) => DisplayPartInfo("Crown", crown, crownInfoText, errorCrown, chipDisplaySystem);

    public bool DisplayLinkInfo(Link link) => DisplayPartInfo("Link", link, linkInfoText, errorLink, chipDisplaySystem);

    public bool DisplayDriverInfo(Driver driver) => DisplayPartInfo("Driver", driver, driverInfoText, errorDriver, chipDisplaySystem);

    public bool DisplayBlingInfo(Bling bling)
    {
        if (bling == null)
        {
            if (errorBling != null)
                errorBling.SetActive(true);
            if (chipDisplaySystem != null)
                chipDisplaySystem.HideAllChips();
            return false;
        }
        
        // Use new MaterialData system for display
        string materialName = bling.GetMaterialName();
        
        bool isBroken = bling.IsBroken;
        if (errorBling != null)
            errorBling.SetActive(isBroken);
        
        // Display chips for visual feedback
        if (chipDisplaySystem != null)
            chipDisplaySystem.DisplayChipsForPart(bling);
        
        // Optional: Still show text info
        if (blingInfoText != null)
        {
            if (isBroken)
                blingInfoText.text = $"bling (broken)";
            else
                blingInfoText.text = $"bling cost: {bling.GetCost()}\nrarity: {bling.rarity}\nluck bonus: {bling.LuckBonus}";
        }
        
        return isBroken;
    }
    #endregion

    #region Option Management
    // NEW: Disable an option by type
    public void DisableOption(SelectionOption.OptionType type)
    {
        foreach (var opt in availableOptions)
        {
            if (opt.type == type && opt.enabled)
            {
                opt.enabled = false;
                opt.uiRow.SetActive(false);
                break;
            }
        }

        // Adjust row if it's now out of bounds
        var enabledOpts = GetEnabledOptions();
        if (row >= enabledOpts.Count)
        {
            row = Mathf.Max(0, enabledOpts.Count - 1);
            if (enabledOpts.Count > 0)
                AttachUIToRow(row);
        }
    }

    // NEW: Disable option by index in availableOptions
    public void DisableOptionAt(int index)
    {
        if (index >= 0 && index < availableOptions.Count)
        {
            availableOptions[index].enabled = false;
            availableOptions[index].uiRow.SetActive(false);
            // Adjust row if it's now out of bounds
            var enabledOpts = GetEnabledOptions();
            if (row >= enabledOpts.Count)
            {
                row = Mathf.Max(0, enabledOpts.Count - 1);
                if (enabledOpts.Count > 0)
                    AttachUIToRow(row);
            }
        }
    }

    // NEW: Enable an option by type
    public void EnableOption(SelectionOption.OptionType type)
    {
        foreach (var opt in availableOptions)
        {
            if (opt.type == type && !opt.enabled)
            {
                opt.enabled = true;
                opt.uiRow.SetActive(true);
                break;
            }
        }
    }

    // NEW: Enable option by index in availableOptions
    public void EnableOptionAt(int index)
    {
        if (index >= 0 && index < availableOptions.Count)
        {
            availableOptions[index].enabled = true;
            availableOptions[index].uiRow.SetActive(true);
        }
    }
    #endregion

    #region Long Press Detection
    private IEnumerator CheckLongPressCoroutine()
    {
        Debug.Log("Started long press check coroutine");
        // Wait for the quick press threshold
        yield return new WaitForSecondsRealtime(quickPressThreshold);
        
        // If button is still held and countdown isn't active, start countdown
        if (isCancelHeld && !isCountdownActive)
        {
            Debug.Log("Long press detected - starting main menu countdown");
            StartMainMenuCountdown();
        }
        
        longPressCheckCoroutine = null;
    }
    #endregion

    #region Pendulum Physics
    private void UpdatePendulumPhysics()
    {
        
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f) return;
        
        // Calculate spring force (restoring force towards center)
        float springForce = -pendulumSpringForce * pendulumAngle;
        
        // Calculate damping force (opposes velocity)
        float dampingForce = -pendulumDamping * pendulumAngularVelocity;
        
        // Total force
        float totalForce = springForce + dampingForce;
        
        // Calculate acceleration (F = ma, so a = F/m)
        float angularAcceleration = totalForce / pendulumMass;
        
        // Update velocity
        pendulumAngularVelocity += angularAcceleration * deltaTime;
        
        // Clamp velocity to max
        pendulumAngularVelocity = Mathf.Clamp(pendulumAngularVelocity, -pendulumMaxVelocity, pendulumMaxVelocity);
        
        // Update angle
        pendulumAngle += pendulumAngularVelocity * deltaTime;
        
        // Clamp angle to max
        pendulumAngle = Mathf.Clamp(pendulumAngle, -pendulumMaxAngle, pendulumMaxAngle);
        
        // Apply rotation
        transform.localRotation = pendulumOriginalRotation * Quaternion.Euler(0f, 0f, pendulumAngle);
    }
    
    private void ApplyPendulumImpulse(float direction)
    {
        if (!enablePendulumPhysics) return;
        
        // Calculate impulse strength based on current velocity
        // If we're at max velocity, only apply minimal impulse
        float velocityRatio = Mathf.Abs(pendulumAngularVelocity) / pendulumMaxVelocity;
        float impulseMultiplier = Mathf.Lerp(1f, pendulumMinImpulseAtMaxVelocity, velocityRatio);
        
        // Apply impulse in the direction of movement
        float impulse = direction * pendulumImpulseStrength * impulseMultiplier;
        pendulumAngularVelocity += impulse;
        
        // Clamp to max velocity
        pendulumAngularVelocity = Mathf.Clamp(pendulumAngularVelocity, -pendulumMaxVelocity, pendulumMaxVelocity);
    }
    
    public void ResetPendulum()
    {
        pendulumAngle = 0f;
        pendulumAngularVelocity = 0f;
        transform.localRotation = pendulumOriginalRotation;
    }
    #endregion

    #region Main Menu Countdown
    private void StartMainMenuCountdown()
    {
        if (isCountdownActive) return;
        
        isCountdownActive = true;
        countdownCoroutine = StartCoroutine(MainMenuCountdownCoroutine());
        
        // Show countdown UI
        if (countdownUI != null) countdownUI.SetActive(true);
        if (countdownProgressImage != null) countdownProgressImage.fillAmount = 1f;
        
        // Show countdown feedback
        InGameLogger.Instance.LogWarning($"returning to main menu in {countdownDuration:0}s... (Release to cancel)");
        SoundManager.PlaySound(SoundType.UIMove, null, 0.8f);
    }
    
    private void CancelMainMenuCountdown()
    {
        if (!isCountdownActive) return;
        
        isCountdownActive = false;
        if (countdownCoroutine != null)
        {
            StopCoroutine(countdownCoroutine);
            countdownCoroutine = null;
        }
        
        // Hide countdown UI
        if (countdownUI != null) countdownUI.SetActive(false);
        
        // Shake effect when cancelled
        if (countdownProgressImage != null)
            ShakeSelected(countdownProgressImage.transform);
        
        InGameLogger.Instance.Log("main menu return cancelled");
        SoundManager.PlaySound(SoundType.UICancel, null, 0.7f);
    }
    
    private IEnumerator MainMenuCountdownCoroutine()
    {
        float timeRemaining = countdownDuration;
        
        while (timeRemaining > 0f && isCountdownActive)
        {
            // Update progress fill
            if (countdownProgressImage != null)
            {
                countdownProgressImage.fillAmount = timeRemaining / countdownDuration;
            }
            
            yield return new WaitForSecondsRealtime(0.1f);
            timeRemaining -= 0.1f;
            
            // Show countdown messages every second
            if (Mathf.FloorToInt(timeRemaining) != Mathf.FloorToInt(timeRemaining + 0.1f) && timeRemaining > 0f)
            {
                InGameLogger.Instance.LogWarning($"returning to main menu in {Mathf.CeilToInt(timeRemaining)}s...");
            }
        }
        
        if (isCountdownActive)
        {
            // Countdown completed - return to main menu
            isCountdownActive = false;
            if (countdownUI != null) countdownUI.SetActive(false);
            
            InGameLogger.Instance.LogSuccess("returning to main menu!");
            // Return to main menu
            GameManager.Instance.ReturnToMainMenu();
            SoundManager.PlaySound(SoundType.UISelect, null, 0.8f);
            
            // Clean up
            countdownCoroutine = null;
            if (longPressCheckCoroutine != null)
            {
                StopCoroutine(longPressCheckCoroutine);
                longPressCheckCoroutine = null;
            }
        }
    }
    #endregion
}

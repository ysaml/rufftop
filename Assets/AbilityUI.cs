using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AbilityUI : MonoBehaviour
{
    [SerializeField] Sprite CooldownSprite;
    [SerializeField] Sprite DashSprite;
    [SerializeField] Sprite ShieldSprite;
    [SerializeField] Gradient shieldBarGradient;
    [SerializeField] float shieldBreakShakeDuration = 0.3f;
    [SerializeField] float shieldBreakShakeMagnitude = 10f;

    [SerializeField] List<BeyMovement> beyMovements;
    [SerializeField] List<AbilityIndicator> abilityIndicators;
    
    [SerializeField] Vector2 indicatorOffset = Vector2.zero;
    [SerializeField] float followSmoothness = 5f;
    [SerializeField] float criticalHeightThreshold = 2f; // Height in meters below which to show "CRITICAL"
    [SerializeField] float metersToFeet = 3.28084f; // Conversion factor from meters to feet
    [SerializeField] float minHeightAlpha = 0.3f; // Alpha at safe height
    [SerializeField] float maxHeightAlpha = 1f; // Alpha at critical height
    
    private Canvas canvas;
    private RectTransform canvasRectTransform;
    private Camera mainCamera;
    private Dictionary<string, BeyMovement> beyMovementCache = new Dictionary<string, BeyMovement>();

    [Serializable] struct AbilityIndicator
    {
        public string playerName;
        public GameObject abilityIndicatorObject;
        public RectTransform abilityIndicatorRectTransform;
        public TextMeshProUGUI playerNameText;
        public TextMeshProUGUI heightText;
        public Image dashCooldownImage;
        public Image shieldCooldownImage;
        public Slider shieldBarSlider;
    }
    void OnEnable()
    {
        ListenToInput();
        CacheBeyMovements();
        // Initialize canvas reference if needed
        if (canvas == null)
        {
            canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
                canvasRectTransform = canvas.GetComponent<RectTransform>();
        }
        // Initialize main camera reference
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
    }

    void CacheBeyMovements()
    {
        beyMovementCache.Clear();
        foreach (var bey in beyMovements)
        {
            beyMovementCache[bey.name] = bey;
        }
    }

    BeyMovement GetBeyMovement(string playerName)
    {
        BeyMovement result;
        beyMovementCache.TryGetValue(playerName, out result);
        return result;
    }

    void LateUpdate()
    {
        UpdateIndicatorPositions();
    }

    public void DeactivateBeyUI()
    {
        foreach (var abilityIndicator in abilityIndicators)
        {
            abilityIndicator.abilityIndicatorObject.SetActive(false);
        }
    }

//  TODO: use listener to update positions and remove listener when not needed ???
    void UpdateIndicatorPositions()
    {

        foreach (var abilityIndicator in abilityIndicators)
        {
            if (!abilityIndicator.abilityIndicatorObject.activeSelf)
                continue;

            // Find the corresponding BeyMovement
            BeyMovement beyMovement = GetBeyMovement(abilityIndicator.playerName);

            if (beyMovement.CurrentState != BeyState.Spinning && !beyMovement.IsMaxSpinReached)
            {
                abilityIndicator.abilityIndicatorObject.SetActive(false);
                continue;
            }

            // Get world position of the Beyblade
            Vector3 beyWorldPos = beyMovement.transform.position + (Vector3)indicatorOffset;

            // Convert world position to canvas local position
            Vector3 canvasLocalPos = canvasRectTransform.InverseTransformPoint(beyWorldPos);

            // Smoothly move the indicator to the target position
            abilityIndicator.abilityIndicatorRectTransform.localPosition = Vector3.Lerp(
                abilityIndicator.abilityIndicatorRectTransform.localPosition,
                canvasLocalPos,
                Time.deltaTime * followSmoothness
            );

            // Make the ability indicator look towards the main camera
            if (mainCamera != null)
            {
                Vector3 directionToCamera = abilityIndicator.abilityIndicatorObject.transform.position- mainCamera.transform.position;
                if (directionToCamera != Vector3.zero)
                {
                    Quaternion lookRotation = Quaternion.LookRotation(directionToCamera);
                    abilityIndicator.abilityIndicatorObject.transform.rotation = Quaternion.Slerp(
                        abilityIndicator.abilityIndicatorObject.transform.rotation,
                        lookRotation,
                        Time.deltaTime * followSmoothness
                    );
                }
            }

            // Update shield bar slider with gradient color
            float shieldPercent = beyMovement.GetShieldBar() / beyMovement.GetMaxShieldBar();
            abilityIndicator.shieldBarSlider.value = shieldPercent;
            
            abilityIndicator.shieldBarSlider.fillRect.GetComponent<Image>().color = shieldBarGradient.Evaluate(shieldPercent);

            // Update height display
            float currentHeight = beyMovement.transform.position.y;
            
            // Calculate alpha based on distance from critical threshold
            float distanceToCritical = Mathf.Max(0,  criticalHeightThreshold - currentHeight);
            float maxDistance = currentHeight; // Use current height as reference for full range
            float alphaLerp = Mathf.Clamp01(1f - (distanceToCritical / Mathf.Max(criticalHeightThreshold, 0.1f)));
            float currentAlpha = Mathf.Lerp(minHeightAlpha, maxHeightAlpha, alphaLerp);
            
            // Set text with alpha
            Color textColor = abilityIndicator.heightText.color;
            textColor.a = currentAlpha;
            abilityIndicator.heightText.color = textColor;
            
            if (currentHeight >= criticalHeightThreshold)
            {
                abilityIndicator.heightText.SetText("CRITICAL");
            }
            else
            {
                float heightInFeet = currentHeight * metersToFeet;
                abilityIndicator.heightText.SetText($"{heightInFeet:F1} ft");
            }
        }
    }

    public void ActivatePlayers(int numberOfPlayers) {
        for (int i = 0; i < numberOfPlayers; i++) {
            if (i < beyMovements.Count) {
                abilityIndicators[i].playerNameText.SetText(beyMovements[i].getBeyName);
                if (abilityIndicators[i].heightText != null)
                    abilityIndicators[i].heightText.SetText("0.0 ft");
                abilityIndicators[i].abilityIndicatorObject.SetActive(true);
            } else {
                abilityIndicators[i].abilityIndicatorObject.SetActive(false);
            }
        }
    }
    public void ListenToInput()
    {
        foreach (var beyMovement in beyMovements)
        {
            beyMovement.onDash.AddListener(UpdateDashAbilityUI);
            beyMovement.onShield.AddListener(UpdateShieldAbilityUI);
            beyMovement.onShieldBreak.AddListener(OnShieldBreak);
        }
    }
    void OnDisable()
    {
        StopListeningToInput();
    }

    public void StopListeningToInput()
    {
        foreach (var beyMovement in beyMovements)
        {
            beyMovement.onDash.RemoveListener(UpdateDashAbilityUI);
            beyMovement.onShield.RemoveListener(UpdateShieldAbilityUI);
            beyMovement.onShieldBreak.RemoveListener(OnShieldBreak);
        }
    }

    public void UpdateDashAbilityUI(BeyMovement beyMovement)
    {
        foreach (var ability in abilityIndicators)
        {
            if (beyMovement.name == ability.playerName)
            {
                StartCoroutine(StartCooldownDash(ability));
            }
        }
    }

    public void UpdateShieldAbilityUI(BeyMovement beyMovement)
    {
        foreach (var ability in abilityIndicators)
        {
            if (beyMovement.name == ability.playerName)
            {
                StartCoroutine(StartCooldownShield(ability));
            }
        }
    }

    IEnumerator StartCooldownDash(AbilityIndicator abilityIndicator)
    {
        abilityIndicator.dashCooldownImage.fillAmount = 0f;
        
        // Find the corresponding BeyMovement to get initial cooldown
        BeyMovement beyMovement = null;
        foreach (var bey in beyMovements)
        {
            if (bey.name == abilityIndicator.playerName)
            {
                beyMovement = bey;
                break;
            }
        }
        
        if (beyMovement == null) yield break;
        
        float initialCooldown = beyMovement.GetCurrentDashCooldown;
        float timer = initialCooldown;
        
        while (timer > 0f)
        {
            timer -= Time.deltaTime;
            abilityIndicator.dashCooldownImage.fillAmount = Mathf.Clamp01(1f - (timer / initialCooldown));
            yield return null;
        }
        
        abilityIndicator.dashCooldownImage.fillAmount = 1f;
    }

    IEnumerator StartCooldownShield(AbilityIndicator abilityIndicator)
    {
        abilityIndicator.shieldCooldownImage.fillAmount = 0f;
        
        // Find the corresponding BeyMovement to get initial cooldown
        BeyMovement beyMovement = null;
        foreach (var bey in beyMovements)
        {
            if (bey.name == abilityIndicator.playerName)
            {
                beyMovement = bey;
                break;
            }
        }
        
        if (beyMovement == null) yield break;
        
        float initialCooldown = beyMovement.GetCurrentShieldCooldown;
        float timer = initialCooldown;
        
        while (timer > 0f)
        {
            timer -= Time.deltaTime;
            abilityIndicator.shieldCooldownImage.fillAmount = Mathf.Clamp01(1f - (timer / initialCooldown));
            yield return null;
        }
        
        abilityIndicator.shieldCooldownImage.fillAmount = 1f;
    }

    public void OnShieldBreak(BeyMovement beyMovement)
    {
        foreach (var ability in abilityIndicators)
        {
            if (beyMovement.name == ability.playerName)
            {
                StartCoroutine(ShieldBreakShake(ability));
            }
        }
    }

    IEnumerator ShieldBreakShake(AbilityIndicator abilityIndicator)
    {
        RectTransform shieldBarRect = abilityIndicator.shieldBarSlider.GetComponent<RectTransform>();
        Vector3 originalPos = shieldBarRect.localPosition;
        float elapsedTime = 0f;

        while (elapsedTime < shieldBreakShakeDuration)
        {
            elapsedTime += Time.deltaTime;
            float shake = Mathf.Sin(elapsedTime * Mathf.PI / shieldBreakShakeDuration) * shieldBreakShakeMagnitude;
            shieldBarRect.localPosition = originalPos + new Vector3(shake, 0, 0);
            yield return null;
        }

        shieldBarRect.localPosition = originalPos;
    }
}

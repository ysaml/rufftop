using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum IconStatus
{
    Cooldown,
    Dash,
    Shield,
    BrokenShield
}

public class AbilityUI : MonoBehaviour
{
    [SerializeField] Sprite CooldownSprite;
    [SerializeField] Sprite DashSprite;
    [SerializeField] Sprite ShieldSprite;
    [SerializeField] Sprite BrokenShieldSprite;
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
        public Image statusIcon;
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
            float shieldPercent = beyMovement.GetShieldBar / beyMovement.GetMaxShieldBar();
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

    IEnumerator StartCooldownDash(AbilityIndicator abilityIndicator, BeyMovement beyMovement)
    {
        // Get the actual cooldown duration from BeyMovement at the time of activation
        float cooldownDuration = beyMovement.GetInitialDashCooldown;
        abilityIndicator.dashCooldownImage.fillAmount = 0f;
        
        
        float timer = 0f;
        while (timer < cooldownDuration)
        {
            timer += Time.deltaTime;
            float progress = Mathf.Clamp01(timer / cooldownDuration);
            abilityIndicator.dashCooldownImage.fillAmount = progress;
            
            
            yield return null;
        }
        
        // Ensure final values
        abilityIndicator.dashCooldownImage.fillAmount = 1f;
    }

    IEnumerator StartCooldownShield(AbilityIndicator abilityIndicator, BeyMovement beyMovement)
    {
        // Get the actual cooldown duration from BeyMovement at the time of activation
        float cooldownDuration = beyMovement.GetInitialShieldCooldown;
        abilityIndicator.shieldCooldownImage.fillAmount = 0f;
        
        
        float timer = 0f;
        while (timer < cooldownDuration)
        {
            timer += Time.deltaTime;
            float progress = Mathf.Clamp01(timer / cooldownDuration);
            abilityIndicator.shieldCooldownImage.fillAmount = progress;
            
            
            yield return null;
        }
        
        // Ensure final values
        abilityIndicator.shieldCooldownImage.fillAmount = 1f;
    }

    public void UpdateDashAbilityUI(BeyMovement beyMovement)
    {
        foreach (var ability in abilityIndicators)
        {
            if (beyMovement.name == ability.playerName)
            {
                StartCoroutine(StartCooldownDash(ability, beyMovement));
            }
        }
    }

    public void UpdateShieldAbilityUI(BeyMovement beyMovement)
    {
        foreach (var ability in abilityIndicators)
        {
            if (beyMovement.name == ability.playerName)
            {
                StartCoroutine(StartCooldownShield(ability, beyMovement));
            }
        }
    }

    public void OnShieldBreak(BeyMovement beyMovement)
    {
        foreach (var ability in abilityIndicators)
        {
            if (beyMovement.name == ability.playerName)
            {
                StartCoroutine(ShieldBreakShake(ability));
                FlashShieldBreak(beyMovement);
                break;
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

    public void FlashShieldBreak(BeyMovement bey)
    {
        foreach (var ability in abilityIndicators)
        {
            if (bey.name == ability.playerName)
            {
                Sprite iconSprite = GetIconSprite(IconStatus.BrokenShield);
                if (iconSprite != null)
                {
                    ability.statusIcon.sprite = iconSprite;
                    StartCoroutine(FlashIconCoroutine(ability));
                }
                break;
            }
        }
    }

    private Sprite GetIconSprite(IconStatus statusName)
    {
        return statusName switch
        {
            IconStatus.Cooldown => CooldownSprite,
            IconStatus.Dash => DashSprite,
            IconStatus.Shield => ShieldSprite,
            IconStatus.BrokenShield => BrokenShieldSprite,
            _ => null
        };
    }

    float flashDuration = 1.8f;
    float elapsedTime = 0f;
    Color originalColor = Color.azure;
    float alpha = 0f;
    private IEnumerator FlashIconCoroutine(AbilityIndicator abilityIndicator)
    {
        originalColor = abilityIndicator.statusIcon.color;
        elapsedTime = 0f;
        // Flash the icon
        while (elapsedTime < flashDuration)
        {
            elapsedTime += Time.deltaTime;
            alpha = Mathf.PingPong(elapsedTime * 4f, 1f); // Flash 4 times over duration
            Color flashColor = originalColor;
            flashColor.a = alpha;
            abilityIndicator.statusIcon.color = flashColor;
            yield return null;
        }

        // Restore original color
        abilityIndicator.statusIcon.color = originalColor;
    }
}

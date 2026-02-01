// ToastManager.cs - Robust toast notification system for Unity UI
// Provides a modular, stackable, side-aware toast notification system using TextMesh Pro.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum ToastType { Info, Success, Warning, Error }
public enum ToastPosition { Top, Bottom, Left, Right, Center, TopLeft, TopRight, BottomLeft, BottomRight }

/// <summary>
/// Robust toast notification manager with proper lifecycle management, error handling, and resource cleanup.
/// </summary>
public class ToastManager : MonoBehaviour
{
    // ========== Singleton ==========
    private static ToastManager _instance;
    private static readonly object _singletonLock = new object();



    // ========== Configuration ==========
    [Header("Canvas")]
    public Canvas canvas;

    [Header("Defaults")]
    public GameObject toastBoxPrefab;
    public ToastPosition defaultPosition = ToastPosition.Top;
    public Vector2 toastSize = new Vector2(360, 60);
    public float spacing = 8f;
    public float showDuration = 3f;
    public float slideDuration = 0.25f;
    public float fadeDuration = 0.25f;
    public int maxToasts = 6;

    [Header("Styling")]
    public Color infoColor = new Color(0.12f, 0.46f, 0.82f);
    public Color successColor = new Color(0.20f, 0.72f, 0.33f);
    public Color warningColor = new Color(0.95f, 0.74f, 0.18f);
    public Color errorColor = new Color(0.86f, 0.24f, 0.21f);
    public Color textColor = Color.white;
    public int baseFontSize = 18;

    [Header("Text Styling")]
    public TMP_FontAsset customFont;
    public Vector4 textMargin = new Vector4(12, 8, 12, 8); // left, top, right, bottom
    public TextAlignmentOptions textAlignment = TextAlignmentOptions.MidlineLeft;
    public bool enableAutoSizing = false;
    public int minFontSize = 8;
    public int maxFontSize = 72;

    [Header("Behavior")]
    public bool debugLogging = false;

    // ========== Internal State ==========
    private RectTransform _container;
    private GameObject _canvasGameObject;
    private List<ToastItem> _activeToasts = new List<ToastItem>();
    private Dictionary<ToastPosition, List<ToastItem>> _toastsByPosition = new Dictionary<ToastPosition, List<ToastItem>>();
    private GameObject _toastPrefab;
    private bool _isInitialized = false;
    private bool _isDestroying = false;

    // ========== Lifecycle ==========
    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
        Initialize();
    }

    private void OnDestroy()
    {
        _isDestroying = true;
        
        // Clean up all active toasts
        var toastsCopy = new List<ToastItem>(_activeToasts);
        foreach (var toast in toastsCopy)
        {
            SafeDestroyToastItem(toast);
        }
        _activeToasts.Clear();
        _toastsByPosition.Clear();
        _container = null;
        _toastPrefab = null;
        _isInitialized = false;

        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void Initialize()
    {
        if (_isInitialized)
            return;

        try
        {
            // Use assigned canvas
            if (canvas == null)
            {
                Debug.LogError("[ToastManager] Canvas is not assigned! Please assign a Canvas in the inspector.");
                return;
            }

            _canvasGameObject = canvas.gameObject;

            if (debugLogging)
                Debug.Log("[ToastManager] Using assigned canvas");

            // Create container
            if (_container == null)
            {
                var containerGO = new GameObject("ToastsContainer");
                containerGO.transform.SetParent(canvas.transform, false);
                _container = containerGO.AddComponent<RectTransform>();
                _container.anchorMin = Vector2.zero;
                _container.anchorMax = Vector2.one;
                _container.sizeDelta = Vector2.zero;
                _container.pivot = new Vector2(0.5f, 0.5f);

                if (debugLogging)
                    Debug.Log("[ToastManager] Container created");
            }

            // Initialize position groups
            foreach (ToastPosition pos in System.Enum.GetValues(typeof(ToastPosition)))
            {
                if (!_toastsByPosition.ContainsKey(pos))
                    _toastsByPosition[pos] = new List<ToastItem>();
            }

            // Create prefab
            CreateToastPrefab();

            _isInitialized = true;
            if (debugLogging)
                Debug.Log("[ToastManager] Initialization complete");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] Initialization failed: {ex.Message}\n{ex.StackTrace}");
            _isInitialized = false;
        }
    }

    private void CreateToastPrefab()
    {
        try
        {
            if (toastBoxPrefab != null)
            {
                _toastPrefab = toastBoxPrefab;
                if (debugLogging)
                    Debug.Log("[ToastManager] Using assigned toastBoxPrefab");
                return;
            }

            // Create default prefab
            var go = new GameObject("ToastPrefab");
            go.SetActive(false);

            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = toastSize;
            rt.pivot = new Vector2(0.5f, 0.5f);

            // Background
            var bgGO = new GameObject("BG");
            bgGO.transform.SetParent(go.transform, false);
            var bg = bgGO.AddComponent<Image>();
            bg.raycastTarget = false;
            var bgRt = bgGO.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            // Text
            var textGO = new GameObject("Text");
            textGO.transform.SetParent(go.transform, false);
            var txt = textGO.AddComponent<TextMeshProUGUI>();
            txt.text = "";
            var txtRt = textGO.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0, 0);
            txtRt.anchorMax = new Vector2(1, 1);
            txtRt.offsetMin = new Vector2(textMargin.x, textMargin.w);
            txtRt.offsetMax = new Vector2(-textMargin.z, -textMargin.y);

            // CanvasGroup
            go.AddComponent<CanvasGroup>();

            _toastPrefab = go;
            if (debugLogging)
                Debug.Log("[ToastManager] Default toast prefab created");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] Failed to create toast prefab: {ex.Message}");
        }
    }

    // ========== Public API ==========
    public static void ShowToast(string message, ToastType type = ToastType.Info, float? duration = null, ToastPosition? position = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                Debug.LogWarning("[ToastManager] Show() called with null or empty message");
                return;
            }

            var manager = _instance;
            if (manager == null || manager._isDestroying)
            {
                Debug.LogWarning("[ToastManager] Manager is not available");
                return;
            }

            manager.InternalShow(
                message,
                type,
                duration ?? manager.showDuration,
                position ?? manager.defaultPosition
            );
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] Show() error: {ex.Message}\n{ex.StackTrace}");
        }
    }

    public static void ClearAll()
    {
        try
        {
            if (_instance == null || _instance._isDestroying)
                return;

            var toastsCopy = new List<ToastItem>(_instance._activeToasts);
            foreach (var toast in toastsCopy)
            {
                _instance.SafeDestroyToastItem(toast);
            }
            _instance._activeToasts.Clear();
            _instance._toastsByPosition.Clear();
            _instance.Initialize(); // Re-init position groups

            if (_instance.debugLogging)
                Debug.Log("[ToastManager] Cleared all toasts");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] ClearAll() error: {ex.Message}");
        }
    }

    // ========== Internal Methods ==========
    private void InternalShow(string message, ToastType type, float duration, ToastPosition position)
    {
        if (!_isInitialized)
            Initialize();

        if (_toastPrefab == null)
        {
            Debug.LogError("[ToastManager] Toast prefab is null");
            return;
        }

        // Enforce max toasts limit
        if (_activeToasts.Count >= maxToasts)
        {
            var oldest = _activeToasts[0];
            RemoveToastItem(oldest);
        }

        try
        {
            var item = CreateToastItem(message, type, duration, position);
            if (item == null)
            {
                Debug.LogError("[ToastManager] Failed to create toast item");
                return;
            }

            _activeToasts.Add(item);
            if (!_toastsByPosition.ContainsKey(position))
                _toastsByPosition[position] = new List<ToastItem>();
            _toastsByPosition[position].Add(item);

            RepositionAll();
            StartCoroutine(ToastLifecycle(item));

            if (debugLogging)
                Debug.Log($"[ToastManager] Showing toast: {message} (Type: {type}, Position: {position})");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] InternalShow() error: {ex.Message}\n{ex.StackTrace}");
        }
    }

    private ToastItem CreateToastItem(string message, ToastType type, float duration, ToastPosition position)
    {
        if (_container == null)
        {
            Debug.LogError("[ToastManager] Container is null");
            return null;
        }

        try
        {
            var go = Instantiate(_toastPrefab, _container);
            if (go == null)
            {
                Debug.LogError("[ToastManager] Failed to instantiate toast prefab");
                return null;
            }

            go.name = $"Toast_{type}";
            go.SetActive(true);

            var rt = go.GetComponent<RectTransform>();
            var cg = go.GetComponent<CanvasGroup>();
            if (rt == null || cg == null)
            {
                Debug.LogError("[ToastManager] Toast prefab missing RectTransform or CanvasGroup");
                Destroy(go);
                return null;
            }

            // Setup via ToastBox if available
            var toastBox = go.GetComponent<ToastBox>();
            if (toastBox != null)
            {
                toastBox.SetMessage(message);
                toastBox.SetType(type);
                rt.sizeDelta = toastBox.GetSize();
            }
            else
            {
                // Manual setup
                var bg = go.transform.Find("BG")?.GetComponent<Image>();
                var txt = go.transform.Find("Text")?.GetComponent<TextMeshProUGUI>();

                if (bg != null)
                    bg.color = ColorForType(type);
                if (txt != null)
                {
                    txt.text = message;
                    ApplyTextStyling(txt);
                }

                rt.sizeDelta = toastSize;
            }

            cg.alpha = 0f;

            // Set anchors and pivot based on toast position
            SetAnchorAndPivot(rt, position);

            var item = new ToastItem
            {
                root = go,
                rect = rt,
                canvasGroup = cg,
                position = position,
                duration = Mathf.Max(0.1f, duration),
                isActive = true
            };

            return item;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] CreateToastItem() error: {ex.Message}\n{ex.StackTrace}");
            return null;
        }
    }

    private void ApplyTextStyling(TextMeshProUGUI txt)
    {
        if (txt == null)
            return;

        try
        {
            txt.color = textColor;
            txt.alignment = textAlignment;
            txt.fontSize = CalculateFontSize(toastSize);
            txt.wordWrappingRatios = 0.4f;
            txt.overflowMode = TextOverflowModes.Truncate;

            if (customFont != null)
                txt.font = customFont;

            if (enableAutoSizing)
            {
                txt.enableAutoSizing = true;
                txt.fontSizeMin = minFontSize;
                txt.fontSizeMax = maxFontSize;
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] ApplyTextStyling() error: {ex.Message}");
        }
    }

    private int CalculateFontSize(Vector2 size)
    {
        float scale = size.y / 60f;
        return Mathf.Max(12, Mathf.RoundToInt(baseFontSize * scale));
    }

    private Color ColorForType(ToastType type)
    {
        return type switch
        {
            ToastType.Success => successColor,
            ToastType.Warning => warningColor,
            ToastType.Error => errorColor,
            ToastType.Info => infoColor,
            _ => infoColor
        };
    }

    private IEnumerator ToastLifecycle(ToastItem item)
    {
        if (item == null || !item.isActive)
            yield break;

        // Animate in
        IEnumerator animateInCoro = null;
        try
        {
            animateInCoro = AnimateIn(item);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] AnimateIn setup error: {ex.Message}");
            RemoveToastItem(item);
            yield break;
        }

        yield return StartCoroutine(animateInCoro);

        if (!item.isActive || _isDestroying)
        {
            RemoveToastItem(item);
            yield break;
        }

        // Display
        float elapsed = 0f;
        while (elapsed < item.duration && item.isActive && !_isDestroying)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!item.isActive || _isDestroying)
        {
            RemoveToastItem(item);
            yield break;
        }

        // Animate out
        IEnumerator animateOutCoro = null;
        try
        {
            animateOutCoro = AnimateOut(item);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] AnimateOut setup error: {ex.Message}");
            RemoveToastItem(item);
            yield break;
        }

        yield return StartCoroutine(animateOutCoro);
        RemoveToastItem(item);
    }

    private IEnumerator AnimateIn(ToastItem item)
    {
        if (item == null || item.root == null)
            yield break;

        try
        {
            RepositionAll();
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] AnimateIn RepositionAll error: {ex.Message}");
            yield break;
        }

        if (item.root == null)
            yield break;

        Vector2 target = item.rect.anchoredPosition;
        Vector2 start = GetStartPositionFor(item.position, target, item.rect);
        item.rect.anchoredPosition = start;

        float elapsed = 0f;
        while (elapsed < slideDuration && item.isActive && item.root != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / slideDuration);
            
            try
            {
                item.rect.anchoredPosition = Vector2.Lerp(start, target, progress);
                item.canvasGroup.alpha = Mathf.Lerp(0f, 1f, progress);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ToastManager] AnimateIn update error: {ex.Message}");
                yield break;
            }
            
            yield return null;
        }

        if (item.root != null)
        {
            item.rect.anchoredPosition = target;
            item.canvasGroup.alpha = 1f;
        }
    }

    private IEnumerator AnimateOut(ToastItem item)
    {
        if (item == null || item.root == null)
            yield break;

        Vector2 start = item.rect.anchoredPosition;
        Vector2 end = GetStartPositionFor(item.position, start, item.rect);

        float elapsed = 0f;
        while (elapsed < fadeDuration && item.root != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / fadeDuration);
            
            try
            {
                item.rect.anchoredPosition = Vector2.Lerp(start, end, progress);
                item.canvasGroup.alpha = Mathf.Lerp(1f, 0f, progress);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ToastManager] AnimateOut update error: {ex.Message}");
                yield break;
            }
            
            yield return null;
        }
    }

    private Vector2 GetStartPositionFor(ToastPosition pos, Vector2 target, RectTransform rt)
    {
        if (canvas == null)
            return target;

        var canvasRect = canvas.GetComponent<RectTransform>().rect;
        var offset = 20f;

        return pos switch
        {
            ToastPosition.Top => new Vector2(target.x, canvasRect.yMax + rt.sizeDelta.y * 0.5f + offset),
            ToastPosition.Bottom => new Vector2(target.x, canvasRect.yMin - rt.sizeDelta.y * 0.5f - offset),
            ToastPosition.Left => new Vector2(canvasRect.xMin - rt.sizeDelta.x * 0.5f - offset, target.y),
            ToastPosition.Right => new Vector2(canvasRect.xMax + rt.sizeDelta.x * 0.5f + offset, target.y),
            ToastPosition.Center => new Vector2(0, canvasRect.yMin - rt.sizeDelta.y * 0.5f - offset),
            ToastPosition.TopLeft => new Vector2(canvasRect.xMin - rt.sizeDelta.x * 0.5f - offset, canvasRect.yMax + rt.sizeDelta.y * 0.5f + offset),
            ToastPosition.TopRight => new Vector2(canvasRect.xMax + rt.sizeDelta.x * 0.5f + offset, canvasRect.yMax + rt.sizeDelta.y * 0.5f + offset),
            ToastPosition.BottomLeft => new Vector2(canvasRect.xMin - rt.sizeDelta.x * 0.5f - offset, canvasRect.yMin - rt.sizeDelta.y * 0.5f - offset),
            ToastPosition.BottomRight => new Vector2(canvasRect.xMax + rt.sizeDelta.x * 0.5f + offset, canvasRect.yMin - rt.sizeDelta.y * 0.5f - offset),
            _ => target
        };
    }

    private void SetAnchorAndPivot(RectTransform rt, ToastPosition position)
    {
        // Set anchors and pivot based on toast position for proper corner alignment
        switch (position)
        {
            case ToastPosition.TopLeft:
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                break;
            case ToastPosition.TopRight:
                rt.anchorMin = new Vector2(1, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(1, 1);
                break;
            case ToastPosition.BottomLeft:
                rt.anchorMin = new Vector2(0, 0);
                rt.anchorMax = new Vector2(0, 0);
                rt.pivot = new Vector2(0, 0);
                break;
            case ToastPosition.BottomRight:
                rt.anchorMin = new Vector2(1, 0);
                rt.anchorMax = new Vector2(1, 0);
                rt.pivot = new Vector2(1, 0);
                break;
            case ToastPosition.Top:
                rt.anchorMin = new Vector2(0.5f, 1);
                rt.anchorMax = new Vector2(0.5f, 1);
                rt.pivot = new Vector2(0.5f, 1);
                break;
            case ToastPosition.Bottom:
                rt.anchorMin = new Vector2(0.5f, 0);
                rt.anchorMax = new Vector2(0.5f, 0);
                rt.pivot = new Vector2(0.5f, 0);
                break;
            case ToastPosition.Left:
                rt.anchorMin = new Vector2(0, 0.5f);
                rt.anchorMax = new Vector2(0, 0.5f);
                rt.pivot = new Vector2(0, 0.5f);
                break;
            case ToastPosition.Right:
                rt.anchorMin = new Vector2(1, 0.5f);
                rt.anchorMax = new Vector2(1, 0.5f);
                rt.pivot = new Vector2(1, 0.5f);
                break;
            case ToastPosition.Center:
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                break;
        }
    }

    private void RepositionAll()
    {
        if (canvas == null)
            return;

        try
        {
            // Clear position groups
            foreach (var key in _toastsByPosition.Keys)
                _toastsByPosition[key].Clear();

            // Rebuild position groups
            foreach (var toast in _activeToasts)
            {
                if (!_toastsByPosition.ContainsKey(toast.position))
                    _toastsByPosition[toast.position] = new List<ToastItem>();
                _toastsByPosition[toast.position].Add(toast);
            }

            var canvasRect = canvas.GetComponent<RectTransform>().rect;

            // Position each group
            foreach (var kvp in _toastsByPosition)
            {
                var position = kvp.Key;
                var toasts = kvp.Value;

                for (int i = 0; i < toasts.Count; i++)
                {
                    var item = toasts[i];
                    if (item.root == null)
                        continue;

                    var anchored = CalculateAnchoredPosition(position, i, item, canvasRect);
                    item.rect.anchoredPosition = anchored;
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] RepositionAll() error: {ex.Message}");
        }
    }

    private Vector2 CalculateAnchoredPosition(ToastPosition position, int index, ToastItem item, Rect canvasRect)
    {
        float itemWidth = item.rect.sizeDelta.x;
        float itemHeight = item.rect.sizeDelta.y;
        float offset = itemHeight + spacing;
        float padding = 10f; // Internal padding from corner

        return position switch
        {
            ToastPosition.Top =>
                new Vector2(0f, -padding - index * offset),
            ToastPosition.Bottom =>
                new Vector2(0f, padding + index * offset),
            ToastPosition.Left =>
                new Vector2(padding + index * (itemWidth + spacing), 0f),
            ToastPosition.Right =>
                new Vector2(-padding - index * (itemWidth + spacing), 0f),
            ToastPosition.Center =>
                new Vector2(0f, -padding - index * offset * 0.5f),
            ToastPosition.TopLeft =>
                new Vector2(padding, -padding - index * offset),
            ToastPosition.TopRight =>
                new Vector2(-padding, -padding - index * offset),
            ToastPosition.BottomLeft =>
                new Vector2(padding, padding + index * offset),
            ToastPosition.BottomRight =>
                new Vector2(-padding, padding + index * offset),
            _ => Vector2.zero
        };
    }

    private void RemoveToastItem(ToastItem item)
    {
        if (item == null)
            return;

        try
        {
            item.isActive = false;
            _activeToasts.Remove(item);

            // Remove from position group
            if (_toastsByPosition.ContainsKey(item.position))
                _toastsByPosition[item.position].Remove(item);

            SafeDestroyToastItem(item);
            RepositionAll();
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] RemoveToastItem() error: {ex.Message}");
        }
    }

    private void SafeDestroyToastItem(ToastItem item)
    {
        if (item == null)
            return;

        try
        {
            if (item.root != null && !_isDestroying)
            {
                Destroy(item.root);
            }
            item.root = null;
            item.rect = null;
            item.canvasGroup = null;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ToastManager] SafeDestroyToastItem() error: {ex.Message}");
        }
    }

    // ========== Toast Item Class ==========
    private class ToastItem
    {
        public GameObject root;
        public RectTransform rect;
        public CanvasGroup canvasGroup;
        public ToastPosition position;
        public float duration;
        public bool isActive;
    }
}
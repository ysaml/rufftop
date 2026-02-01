using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum ToastType { Info, Success, Warning, Error }
public enum ToastPosition { Top, Bottom, Left, Right, Center, TopLeft, TopRight, BottomLeft, BottomRight }

/// <summary>
/// Optimized toast notification manager with automatic multi-toast positioning
/// </summary>
public class ToastManager : MonoBehaviour
{
    private static ToastManager _instance;

    [Header("Canvas")]
    public Canvas canvas;

    [Header("Defaults")]
    public GameObject toastBoxPrefab;
    public ToastPosition defaultPosition = ToastPosition.Top;
    public float toastEstimatedHeight = 60f; // Used for positioning calculations
    public float toastEstimatedWidth = 300f;
    public float spacing = 10f;
    public float showDuration = 3f;
    public float slideDuration = 0.1f;
    public float fadeDuration = 0.1f;
    public int maxToasts = 6;

    [Header("Styling")]
    public Color infoColor = new Color(0.12f, 0.46f, 0.82f);
    public Color successColor = new Color(0.20f, 0.72f, 0.33f);
    public Color warningColor = new Color(0.95f, 0.74f, 0.18f);
    public Color errorColor = new Color(0.86f, 0.24f, 0.21f);
    public Color textColor = Color.white;

    [Header("Behavior")]
    public bool debugLogging = false;

    // Internal state
    private RectTransform _container;
    private List<ToastItem> _activeToasts = new List<ToastItem>();
    private bool _isInitialized = false;
    private bool _isDestroying = false;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Initialize();
    }

    private void OnDestroy()
    {
        _isDestroying = true;
        var toastsCopy = new List<ToastItem>(_activeToasts);
        foreach (var toast in toastsCopy)
        {
            if (toast.root != null)
                Destroy(toast.root);
        }
        _activeToasts.Clear();
        
        if (_instance == this)
            _instance = null;
    }

    private void Initialize()
    {
        if (_isInitialized) return;

        if (canvas == null)
        {
            Debug.LogError("[ToastManager] Canvas not assigned!");
            return;
        }

        // Create container
        var containerGO = new GameObject("ToastsContainer");
        containerGO.transform.SetParent(canvas.transform, false);
        _container = containerGO.AddComponent<RectTransform>();
        _container.anchorMin = Vector2.zero;
        _container.anchorMax = Vector2.one;
        _container.sizeDelta = Vector2.zero;
        _container.offsetMin = Vector2.zero;
        _container.offsetMax = Vector2.zero;

        _isInitialized = true;
    }

    public static void ShowToast(string message, ToastType type = ToastType.Info, float? duration = null, ToastPosition? position = null)
    {
        if (_instance == null || _instance._isDestroying)
        {
            Debug.LogWarning("[ToastManager] Manager not available");
            return;
        }

        if (string.IsNullOrWhiteSpace(message))
            return;

        _instance.InternalShow(message, type, duration ?? _instance.showDuration, position ?? _instance.defaultPosition);
    }

    public static void ClearAll()
    {
        if (_instance == null || _instance._isDestroying)
            return;

        var toastsCopy = new List<ToastItem>(_instance._activeToasts);
        foreach (var toast in toastsCopy)
        {
            if (toast.root != null)
                Destroy(toast.root);
        }
        _instance._activeToasts.Clear();
    }

    private void InternalShow(string message, ToastType type, float duration, ToastPosition position)
    {
        if (!_isInitialized)
            Initialize();

        if (_container == null || toastBoxPrefab == null)
            return;

        // Remove oldest toast if at max
        if (_activeToasts.Count >= maxToasts)
        {
            var oldest = _activeToasts[0];
            if (oldest.root != null)
                Destroy(oldest.root);
            _activeToasts.RemoveAt(0);
        }

        // Create toast
        var toastGO = Instantiate(toastBoxPrefab, _container);
        var rectTransform = toastGO.GetComponent<RectTransform>();
        var canvasGroup = toastGO.GetComponent<CanvasGroup>();

        if (rectTransform == null || canvasGroup == null)
        {
            Debug.LogError("[ToastManager] Toast missing RectTransform or CanvasGroup");
            Destroy(toastGO);
            return;
        }

        // Configure toast
        if (toastGO.TryGetComponent<ToastBox>(out var toastBox))
        {
            toastBox.SetMessage(message);
            toastBox.SetColor(type switch
            {
                ToastType.Info => infoColor,
                ToastType.Success => successColor,
                ToastType.Warning => warningColor,
                ToastType.Error => errorColor,
                _ => infoColor
            });
        }

        canvasGroup.alpha = 0f;

        // Set anchors and pivot based on position
        SetAnchorAndPivot(rectTransform, position);

        var item = new ToastItem
        {
            root = toastGO,
            rect = rectTransform,
            canvasGroup = canvasGroup,
            position = position,
            duration = duration
        };

        _activeToasts.Add(item);
        RepositionToasts(position);
        StartCoroutine(ToastLifecycle(item));
    }

    private void RepositionToasts(ToastPosition position)
    {
        var toastsInPosition = new List<ToastItem>();
        foreach (var toast in _activeToasts)
        {
            if (toast.position == position)
                toastsInPosition.Add(toast);
        }

        for (int i = 0; i < toastsInPosition.Count; i++)
        {
            var item = toastsInPosition[i];
            var anchoredPos = CalculatePosition(position, i);
            item.rect.anchoredPosition = anchoredPos;
        }
    }

    private Vector2 CalculatePosition(ToastPosition position, int index)
    {
        float offset = (toastEstimatedHeight + spacing) * index;

        return position switch
        {
            ToastPosition.Top => new Vector2(0f, -10f - offset),
            ToastPosition.Bottom => new Vector2(0f, 10f + offset),
            ToastPosition.Left => new Vector2(10f + (toastEstimatedWidth + spacing) * index, 0f),
            ToastPosition.Right => new Vector2(-10f - (toastEstimatedWidth + spacing) * index, 0f),
            ToastPosition.Center => new Vector2(0f, -10f - offset * 0.5f),
            ToastPosition.TopLeft => new Vector2(10f, -10f - offset),
            ToastPosition.TopRight => new Vector2(-10f, -10f - offset),
            ToastPosition.BottomLeft => new Vector2(10f, 10f + offset),
            ToastPosition.BottomRight => new Vector2(-10f, 10f + offset),
            _ => Vector2.zero
        };
    }

    private void SetAnchorAndPivot(RectTransform rt, ToastPosition position)
    {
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

    private IEnumerator ToastLifecycle(ToastItem item)
    {
        // Animate in
        yield return StartCoroutine(AnimateIn(item));

        // Wait
        yield return new WaitForSeconds(item.duration);

        // Animate out
        yield return StartCoroutine(AnimateOut(item));

        // Cleanup
        if (item.root != null)
            Destroy(item.root);
        _activeToasts.Remove(item);
    }

    private IEnumerator AnimateIn(ToastItem item)
    {
        if (item.root == null) yield break;

        var startPos = GetStartPosition(item.position, item.rect);
        var targetPos = item.rect.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < slideDuration && item.root != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            item.rect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
            item.canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
            yield return null;
        }

        if (item.root != null)
        {
            item.rect.anchoredPosition = targetPos;
            item.canvasGroup.alpha = 1f;
        }
    }

    private IEnumerator AnimateOut(ToastItem item)
    {
        if (item.root == null) yield break;

        var startPos = item.rect.anchoredPosition;
        var endPos = GetStartPosition(item.position, item.rect);
        float elapsed = 0f;

        while (elapsed < fadeDuration && item.root != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            item.rect.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
            item.canvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
            yield return null;
        }
    }

    private Vector2 GetStartPosition(ToastPosition position, RectTransform rt)
    {
        if (canvas == null) return Vector2.zero;

        var canvasRect = canvas.GetComponent<RectTransform>().rect;
        float offset = 20f;

        return position switch
        {
            ToastPosition.Top => new Vector2(0, canvasRect.yMax + toastEstimatedHeight * 0.5f + offset),
            ToastPosition.Bottom => new Vector2(0, canvasRect.yMin - toastEstimatedHeight * 0.5f - offset),
            ToastPosition.Left => new Vector2(canvasRect.xMin - toastEstimatedWidth * 0.5f - offset, 0),
            ToastPosition.Right => new Vector2(canvasRect.xMax + toastEstimatedWidth * 0.5f + offset, 0),
            ToastPosition.Center => new Vector2(0, canvasRect.yMin - toastEstimatedHeight * 0.5f - offset),
            ToastPosition.TopLeft => new Vector2(canvasRect.xMin - toastEstimatedWidth * 0.5f - offset, canvasRect.yMax + toastEstimatedHeight * 0.5f + offset),
            ToastPosition.TopRight => new Vector2(canvasRect.xMax + toastEstimatedWidth * 0.5f + offset, canvasRect.yMax + toastEstimatedHeight * 0.5f + offset),
            ToastPosition.BottomLeft => new Vector2(canvasRect.xMin - toastEstimatedWidth * 0.5f - offset, canvasRect.yMin - toastEstimatedHeight * 0.5f - offset),
            ToastPosition.BottomRight => new Vector2(canvasRect.xMax + toastEstimatedWidth * 0.5f + offset, canvasRect.yMin - toastEstimatedHeight * 0.5f - offset),
            _ => Vector2.zero
        };
    }

    private class ToastItem
    {
        public GameObject root;
        public RectTransform rect;
        public CanvasGroup canvasGroup;
        public ToastPosition position;
        public float duration;
    }
}

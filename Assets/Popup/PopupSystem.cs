using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PopupSystem : MonoBehaviour
{
    public static PopupSystem Instance { get; private set; }

    [System.Flags]
    public enum PopupMode
    {
        None = 0,
        Fade = 1,
        Scale = 2,
        Shake = 4,
        Move = 8,
        Rotate = 16
    }

    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject popupPrefab;
    [SerializeField] private int poolSize = 20;
    [SerializeField] private Vector3 popupOffset = Vector3.zero;

    [Header("Animation Settings")]
    [SerializeField] private float defaultDuration = 2f;
    [SerializeField] private AnimationCurve easingCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Fade Settings")]
    [SerializeField] private float fadeOutDuration = 0.5f;

    [Header("Scale Settings")]
    [SerializeField] private Vector3 scaleStart = Vector3.zero;
    [SerializeField] private Vector3 scaleEnd = Vector3.one;

    [Header("Shake Settings")]
    [SerializeField] private float shakeMagnitude = 5f;
    [SerializeField] private float shakeSpeed = 20f;

    [Header("Move Settings")]
    [SerializeField] private Vector3 moveDirection = Vector3.up;
    [SerializeField] private float moveDistance = 100f;

    [Header("Rotate Settings")]
    [SerializeField] private float rotateSpeed = 360f;

    private Queue<PopupObject> popupPool = new Queue<PopupObject>();
    private List<PopupObject> activePopups = new List<PopupObject>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializePool();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializePool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject popupGO = Instantiate(popupPrefab, canvas.transform);
            popupGO.SetActive(false);
            PopupObject popup = popupGO.GetComponent<PopupObject>();
            popup.Initialize(this);
            popupPool.Enqueue(popup);
        }
    }

    public void ShowPopup(string text, Vector3 worldPosition, PopupMode modes = PopupMode.Fade, Color? color = null, float duration = -1)
    {
        if (duration < 0) duration = defaultDuration;

        PopupObject popup = GetPopupFromPool();
        if (popup == null) return;

        popup.Setup(text, worldPosition + popupOffset, modes, color ?? Color.white, duration);
        activePopups.Add(popup);
        
        StartCoroutine(PopupLifecycle(popup, duration, modes));
    }

    private PopupObject GetPopupFromPool()
    {
        if (popupPool.Count > 0)
        {
            PopupObject popup = popupPool.Dequeue();
            popup.gameObject.SetActive(true);
            return popup;
        }

        // Expand pool if needed
        GameObject popupGO = Instantiate(popupPrefab, canvas.transform);
        PopupObject newPopup = popupGO.GetComponent<PopupObject>();
        newPopup.Initialize(this);
        return newPopup;
    }

    private void ReturnPopupToPool(PopupObject popup)
    {
        popup.gameObject.SetActive(false);
        activePopups.Remove(popup);
        popupPool.Enqueue(popup);
    }

    private IEnumerator PopupLifecycle(PopupObject popup, float duration, PopupMode modes)
    {
        float elapsed = 0f;
        Vector3 startPos = popup.rectTransform.anchoredPosition;
        Vector3 startScale = popup.rectTransform.localScale;
        Color startColor = popup.textMesh.color;
        float startRotation = popup.rectTransform.localEulerAngles.z;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = easingCurve.Evaluate(t);

            // Fade
            if ((modes & PopupMode.Fade) != 0)
            {
                Color color = startColor;
                color.a = Mathf.Lerp(startColor.a, 0f, t);
                popup.textMesh.color = color;
            }

            // Scale
            if ((modes & PopupMode.Scale) != 0)
            {
                popup.rectTransform.localScale = Vector3.Lerp(scaleStart, scaleEnd, easedT);
            }

            // Move
            if ((modes & PopupMode.Move) != 0)
            {
                Vector3 offset = moveDirection.normalized * (moveDistance * easedT);
                popup.rectTransform.anchoredPosition = startPos + offset;
            }

            // Shake
            if ((modes & PopupMode.Shake) != 0)
            {
                float shake = Mathf.Sin(elapsed * shakeSpeed) * shakeMagnitude * (1f - t);
                Vector3 shakePos = startPos;
                shakePos.x += shake;
                if ((modes & PopupMode.Move) == 0)
                {
                    popup.rectTransform.anchoredPosition = shakePos;
                }
            }

            // Rotate
            if ((modes & PopupMode.Rotate) != 0)
            {
                float newRotation = startRotation + (rotateSpeed * elapsed);
                popup.rectTransform.localEulerAngles = new Vector3(0, 0, newRotation);
            }

            yield return null;
        }

        ReturnPopupToPool(popup);
    }
}

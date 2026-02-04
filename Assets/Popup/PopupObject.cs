using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class PopupObject : MonoBehaviour
{
    public RectTransform rectTransform;
    public TextMeshProUGUI textMesh;
    private PopupSystem popupSystem;
    private Camera mainCamera;

    public void Initialize(PopupSystem system)
    {
        popupSystem = system;
        rectTransform = GetComponent<RectTransform>();
        textMesh = GetComponentInChildren<TextMeshProUGUI>();
        mainCamera = Camera.main;
    }

    public void Setup(string text, Vector3 worldPosition, PopupSystem.PopupMode modes, Color color, float duration)
    {
        textMesh.text = text;
        textMesh.color = color;
        
        // Convert world position to canvas local position
        Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPosition);
        RectTransform canvasRect = GetComponentInParent<Canvas>().GetComponent<RectTransform>();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            new Vector2(screenPos.x, screenPos.y),
            mainCamera,
            out Vector2 localPos
        );
        
        rectTransform.anchoredPosition = localPos;
        rectTransform.localScale = Vector3.one;
        
        // Face the camera
        Vector3 directionToCamera =   transform.position - mainCamera.transform.position;
        transform.rotation = Quaternion.LookRotation(directionToCamera);
    }
}

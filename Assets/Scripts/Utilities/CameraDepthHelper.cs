
using UnityEngine;

public class CameraDepthHelper : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [SerializeField] private float fogDensity = 0.02f;
    
    void Start()
    {
        if (cam == null) cam = Camera.main;
        
        // Enable fog for depth perception
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.fogColor = new Color(0.5f, 0.5f, 0.6f);
    }
}
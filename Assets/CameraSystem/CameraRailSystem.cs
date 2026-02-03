using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Creates smooth camera rails for cinematic sequences
/// Uses Catmull-Rom splines for buttery smooth movement
/// </summary>
public class CameraRailSystem : MonoBehaviour
{
    [Header("Rail Points")]
    [SerializeField] private List<Transform> railPoints = new List<Transform>();
    [SerializeField] private bool closedLoop = false;
    
    [Header("Settings")]
    [SerializeField] private float defaultSpeed = 5f;
    [SerializeField] private bool useConstantSpeed = true;
    [SerializeField] private float tension = 0.5f; // Catmull-Rom tension
    
    [Header("Preview")]
    [SerializeField] private Color railColor = Color.cyan;
    [SerializeField] private int previewSegments = 50;
    [SerializeField] private bool showPreview = true;
    
    /// <summary>
    /// Gets position on rail at normalized time (0-1)
    /// </summary>
    public Vector3 GetPositionAtTime(float t)
    {
        if (railPoints.Count < 2) return transform.position;
        
        t = Mathf.Clamp01(t);
        
        int numPoints = closedLoop ? railPoints.Count : railPoints.Count - 1;
        float scaledT = t * numPoints;
        int segment = Mathf.Min(Mathf.FloorToInt(scaledT), numPoints - 1);
        float localT = scaledT - segment;
        
        return GetCatmullRomPosition(segment, localT);
    }
    
    /// <summary>
    /// Gets rotation on rail at normalized time (0-1)
    /// </summary>
    public Quaternion GetRotationAtTime(float t, Transform lookTarget = null)
    {
        Vector3 position = GetPositionAtTime(t);
        Vector3 forward = GetTangentAtTime(t);
        
        if (lookTarget != null)
        {
            forward = (lookTarget.position - position).normalized;
        }
        
        if (forward.sqrMagnitude < 0.001f)
            return Quaternion.identity;
        
        return Quaternion.LookRotation(forward, Vector3.up);
    }
    
    /// <summary>
    /// Gets tangent direction on rail at normalized time
    /// </summary>
    public Vector3 GetTangentAtTime(float t)
    {
        float delta = 0.001f;
        Vector3 p1 = GetPositionAtTime(t - delta);
        Vector3 p2 = GetPositionAtTime(t + delta);
        return (p2 - p1).normalized;
    }
    
    /// <summary>
    /// Gets the total length of the rail
    /// </summary>
    public float GetTotalLength()
    {
        float length = 0f;
        Vector3 prevPos = GetPositionAtTime(0f);
        
        for (int i = 1; i <= previewSegments; i++)
        {
            float t = (float)i / previewSegments;
            Vector3 pos = GetPositionAtTime(t);
            length += Vector3.Distance(prevPos, pos);
            prevPos = pos;
        }
        
        return length;
    }
    
    /// <summary>
    /// Gets time at a specific distance along the rail
    /// </summary>
    public float GetTimeAtDistance(float distance)
    {
        float totalLength = GetTotalLength();
        if (totalLength <= 0f) return 0f;
        
        float targetDist = Mathf.Clamp(distance, 0f, totalLength);
        float currentDist = 0f;
        Vector3 prevPos = GetPositionAtTime(0f);
        
        for (int i = 1; i <= previewSegments; i++)
        {
            float t = (float)i / previewSegments;
            Vector3 pos = GetPositionAtTime(t);
            float segmentLength = Vector3.Distance(prevPos, pos);
            
            if (currentDist + segmentLength >= targetDist)
            {
                float remainder = targetDist - currentDist;
                float segmentT = remainder / segmentLength;
                return ((float)(i - 1) / previewSegments) + (segmentT / previewSegments);
            }
            
            currentDist += segmentLength;
            prevPos = pos;
        }
        
        return 1f;
    }
    
    private Vector3 GetCatmullRomPosition(int segment, float t)
    {
        int count = railPoints.Count;
        
        int p0Index, p1Index, p2Index, p3Index;
        
        if (closedLoop)
        {
            p0Index = (segment - 1 + count) % count;
            p1Index = segment;
            p2Index = (segment + 1) % count;
            p3Index = (segment + 2) % count;
        }
        else
        {
            p0Index = Mathf.Max(segment - 1, 0);
            p1Index = segment;
            p2Index = Mathf.Min(segment + 1, count - 1);
            p3Index = Mathf.Min(segment + 2, count - 1);
        }
        
        Vector3 p0 = railPoints[p0Index].position;
        Vector3 p1 = railPoints[p1Index].position;
        Vector3 p2 = railPoints[p2Index].position;
        Vector3 p3 = railPoints[p3Index].position;
        
        return CatmullRom(p0, p1, p2, p3, t, tension);
    }
    
    private Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t, float alpha)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        
        Vector3 a = 2f * p1;
        Vector3 b = p2 - p0;
        Vector3 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
        Vector3 d = -p0 + 3f * p1 - 3f * p2 + p3;
        
        return 0.5f * (a + (b * t) + (c * t2) + (d * t3));
    }
    
    /// <summary>
    /// Adds a point to the rail
    /// </summary>
    public void AddPoint(Transform point)
    {
        if (point != null && !railPoints.Contains(point))
            railPoints.Add(point);
    }
    
    /// <summary>
    /// Removes a point from the rail
    /// </summary>
    public void RemovePoint(Transform point)
    {
        railPoints.Remove(point);
    }
    
    /// <summary>
    /// Clears all rail points
    /// </summary>
    public void ClearPoints()
    {
        railPoints.Clear();
    }
    
    void OnDrawGizmos()
    {
        if (!showPreview || railPoints.Count < 2) return;
        
        // Draw rail
        Gizmos.color = railColor;
        Vector3 prevPos = GetPositionAtTime(0f);
        
        for (int i = 1; i <= previewSegments; i++)
        {
            float t = (float)i / previewSegments;
            Vector3 pos = GetPositionAtTime(t);
            Gizmos.DrawLine(prevPos, pos);
            prevPos = pos;
        }
        
        // Draw points
        Gizmos.color = Color.yellow;
        foreach (var point in railPoints)
        {
            if (point != null)
                Gizmos.DrawWireSphere(point.position, 0.3f);
        }
    }
}

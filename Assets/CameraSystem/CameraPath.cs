using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Defines a camera path for scripted/cinematic sequences
/// </summary>
[System.Serializable]
public class CameraPathPoint
{
    public Vector3 position;
    public Vector3 rotation;
    public float zoom = 10f;
    public float duration = 2f;
    public AnimationCurve easeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    public bool lookAtTarget = false;
}

/// <summary>
/// Scriptable Object for camera paths
/// </summary>
[CreateAssetMenu(fileName = "CameraPath", menuName = "Camera System/Camera Path")]
public class CameraPath : ScriptableObject
{
    [Header("Path Settings")]
    public string pathName = "Cinematic Path";
    public bool loop = false;
    public bool pingPong = false;
    
    [Header("Path Points")]
    public List<CameraPathPoint> points = new List<CameraPathPoint>();
    
    [Header("Global Settings")]
    public float globalSpeedMultiplier = 1f;
    public bool useUnscaledTime = true;
    
    /// <summary>
    /// Gets the total duration of the path
    /// </summary>
    public float GetTotalDuration()
    {
        float total = 0f;
        foreach (var point in points)
        {
            total += point.duration;
        }
        return total / globalSpeedMultiplier;
    }
    
    /// <summary>
    /// Evaluates the path at a given time
    /// </summary>
    public (Vector3 position, Quaternion rotation, float zoom) Evaluate(float time, Transform lookTarget = null)
    {
        if (points.Count == 0)
            return (Vector3.zero, Quaternion.identity, 10f);
        
        if (points.Count == 1)
        {
            var p = points[0];
            Quaternion rot = p.lookAtTarget && lookTarget != null
                ? Quaternion.LookRotation(lookTarget.position - p.position)
                : Quaternion.Euler(p.rotation);
            return (p.position, rot, p.zoom);
        }
        
        time *= globalSpeedMultiplier;
        
        // Handle looping
        float totalDuration = 0f;
        foreach (var p in points) totalDuration += p.duration;
        
        if (loop)
        {
            time = time % totalDuration;
        }
        else if (pingPong)
        {
            float cycle = time / totalDuration;
            int cycleInt = Mathf.FloorToInt(cycle);
            if (cycleInt % 2 == 1)
            {
                time = totalDuration - (time % totalDuration);
            }
            else
            {
                time = time % totalDuration;
            }
        }
        else
        {
            time = Mathf.Clamp(time, 0f, totalDuration);
        }
        
        // Find current segment
        float accumulated = 0f;
        for (int i = 0; i < points.Count - 1; i++)
        {
            if (time <= accumulated + points[i].duration)
            {
                float t = (time - accumulated) / points[i].duration;
                t = points[i].easeCurve.Evaluate(t);
                
                var from = points[i];
                var to = points[i + 1];
                
                Vector3 pos = Vector3.Lerp(from.position, to.position, t);
                float zoom = Mathf.Lerp(from.zoom, to.zoom, t);
                
                Quaternion rot;
                if (from.lookAtTarget && lookTarget != null)
                {
                    rot = Quaternion.LookRotation(lookTarget.position - pos);
                }
                else
                {
                    rot = Quaternion.Slerp(
                        Quaternion.Euler(from.rotation),
                        Quaternion.Euler(to.rotation), t);
                }
                
                return (pos, rot, zoom);
            }
            accumulated += points[i].duration;
        }
        
        // Return last point
        var last = points[points.Count - 1];
        Quaternion lastRot = last.lookAtTarget && lookTarget != null
            ? Quaternion.LookRotation(lookTarget.position - last.position)
            : Quaternion.Euler(last.rotation);
        return (last.position, lastRot, last.zoom);
    }
}

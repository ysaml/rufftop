using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Editor tool to create and edit camera paths visually
/// </summary>
[ExecuteInEditMode]
public class CameraPathCreator : MonoBehaviour
{
    [Header("Path")]
    public CameraPath targetPath;
    
    [Header("Preview")]
    public bool showPreview = true;
    public bool showHandles = true;
    public Color pathColor = Color.cyan;
    public Color pointColor = Color.yellow;
    public Color selectedColor = Color.green;
    
    [Header("Live Preview")]
    public bool livePreview = false;
    [Range(0f, 1f)]
    public float previewPosition = 0f;
    
    [Header("Tools")]
    public int selectedPoint = -1;
    
    private Camera previewCamera;
    
    void OnDrawGizmos()
    {
        if (targetPath == null || targetPath.points.Count == 0) return;
        
        // Draw path
        Gizmos.color = pathColor;
        for (int i = 0; i < targetPath.points.Count - 1; i++)
        {
            Gizmos.DrawLine(targetPath.points[i].position, targetPath.points[i + 1].position);
        }
        
        if (targetPath.loop && targetPath.points.Count > 1)
        {
            Gizmos.DrawLine(targetPath.points[targetPath.points.Count - 1].position, 
                targetPath.points[0].position);
        }
        
        // Draw points
        for (int i = 0; i < targetPath.points.Count; i++)
        {
            var point = targetPath.points[i];
            
            Gizmos.color = (i == selectedPoint) ? selectedColor : pointColor;
            Gizmos.DrawWireSphere(point.position, 0.5f);
            
            // Draw rotation indicator
            Gizmos.color = Color.blue;
            Vector3 forward = Quaternion.Euler(point.rotation) * Vector3.forward;
            Gizmos.DrawRay(point.position, forward * 2f);
            
            Gizmos.color = Color.green;
            Vector3 up = Quaternion.Euler(point.rotation) * Vector3.up;
            Gizmos.DrawRay(point.position, up * 1f);
        }
        
        // Draw preview position
        if (livePreview && previewCamera != null)
        {
            float time = previewPosition * targetPath.GetTotalDuration();
            var (pos, rot, zoom) = targetPath.Evaluate(time);
            
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(pos, 0.3f);
            
            previewCamera.transform.position = pos;
            previewCamera.transform.rotation = rot;
            if (previewCamera.orthographic)
                previewCamera.orthographicSize = zoom;
        }
    }
    
    /// <summary>
    /// Adds a point at the current camera position
    /// </summary>
    public void AddPointAtCamera()
    {
        if (targetPath == null) return;
        
        var cam = Camera.main;
        if (cam == null) return;
        
        var point = new CameraPathPoint
        {
            position = cam.transform.position,
            rotation = cam.transform.eulerAngles,
            zoom = cam.orthographic ? cam.orthographicSize : cam.fieldOfView,
            duration = 2f
        };
        
        targetPath.points.Add(point);
    }
    
    /// <summary>
    /// Removes the selected point
    /// </summary>
    public void RemoveSelectedPoint()
    {
        if (targetPath == null || selectedPoint < 0 || selectedPoint >= targetPath.points.Count)
            return;
        
        targetPath.points.RemoveAt(selectedPoint);
        selectedPoint = -1;
    }
    
    /// <summary>
    /// Updates selected point to current camera position
    /// </summary>
    public void UpdateSelectedFromCamera()
    {
        if (targetPath == null || selectedPoint < 0 || selectedPoint >= targetPath.points.Count)
            return;
        
        var cam = Camera.main;
        if (cam == null) return;
        
        var point = targetPath.points[selectedPoint];
        point.position = cam.transform.position;
        point.rotation = cam.transform.eulerAngles;
        point.zoom = cam.orthographic ? cam.orthographicSize : cam.fieldOfView;
        targetPath.points[selectedPoint] = point;
    }
    
    /// <summary>
    /// Moves camera to selected point
    /// </summary>
    public void GoToSelectedPoint()
    {
        if (targetPath == null || selectedPoint < 0 || selectedPoint >= targetPath.points.Count)
            return;
        
        var cam = Camera.main;
        if (cam == null) return;
        
        var point = targetPath.points[selectedPoint];
        cam.transform.position = point.position;
        cam.transform.eulerAngles = point.rotation;
    }
    
    /// <summary>
    /// Sets the preview camera for live preview
    /// </summary>
    public void SetPreviewCamera(Camera cam)
    {
        previewCamera = cam;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(CameraPathCreator))]
public class CameraPathCreatorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        var creator = (CameraPathCreator)target;
        
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Tools", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add Point at Camera"))
        {
            creator.AddPointAtCamera();
        }
        
        if (GUILayout.Button("Remove Selected"))
        {
            creator.RemoveSelectedPoint();
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Update Selected"))
        {
            creator.UpdateSelectedFromCamera();
        }
        
        if (GUILayout.Button("Go To Selected"))
        {
            creator.GoToSelectedPoint();
        }
        EditorGUILayout.EndHorizontal();
        
        if (creator.targetPath != null)
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField($"Total Points: {creator.targetPath.points.Count}");
            EditorGUILayout.LabelField($"Total Duration: {creator.targetPath.GetTotalDuration():F2}s");
        }
    }
    
    void OnSceneGUI()
    {
        var creator = (CameraPathCreator)target;
        if (creator.targetPath == null || !creator.showHandles) return;
        
        for (int i = 0; i < creator.targetPath.points.Count; i++)
        {
            var point = creator.targetPath.points[i];
            
            EditorGUI.BeginChangeCheck();
            
            // Position handle
            Vector3 newPos = Handles.PositionHandle(point.position, Quaternion.Euler(point.rotation));
            
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(creator.targetPath, "Move Camera Path Point");
                point.position = newPos;
                creator.targetPath.points[i] = point;
                EditorUtility.SetDirty(creator.targetPath);
            }
            
            // Click to select
            if (Handles.Button(point.position, Quaternion.identity, 0.3f, 0.4f, Handles.SphereHandleCap))
            {
                creator.selectedPoint = i;
            }
            
            // Label
            Handles.Label(point.position + Vector3.up * 1.5f, $"Point {i}\n{point.duration:F1}s");
        }
    }
}
#endif

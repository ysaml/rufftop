using System.Collections.Generic;
using UnityEngine;

public class GravityManager : MonoBehaviour
{
    public static GravityManager Instance { get; private set; }
    
    [Header("Gravity Settings")]
    [SerializeField] private Vector3 gravityDirection = Vector3.down;
    [SerializeField] private float gravityStrength = 9.81f;
    [SerializeField] private bool useCustomGravity = true;
    
    private readonly HashSet<IGravityAffected> gravityObjects = new();
    private readonly List<IGravityAffected> objectsToRemove = new();
    
    public Vector3 GravityForce => useCustomGravity ? gravityDirection.normalized * gravityStrength : Physics.gravity;
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    void FixedUpdate()
    {
        Debug.Log($"Applying gravity to {gravityObjects.Count} objects with force {GravityForce}");
        if (!useCustomGravity || gravityObjects.Count == 0) return;
        
        // Clean up null references
        objectsToRemove.Clear();
        foreach (var obj in gravityObjects)
        {
            if (obj == null || obj.IsDestroyed)
            {
                objectsToRemove.Add(obj);
                continue;
            }
            
            // Apply gravity force
            obj.ApplyGravity(GravityForce);
        }
        
        // Remove null objects
        foreach (var obj in objectsToRemove)
        {
            gravityObjects.Remove(obj);
        }
    }
    
    public void RegisterObject(IGravityAffected obj)
    {
        if (obj != null && !obj.IsDestroyed && !gravityObjects.Contains(obj))
        {
            gravityObjects.Add(obj);
        }
    }
    
    public void UnregisterObject(IGravityAffected obj)
    {
        if (obj != null && gravityObjects.Contains(obj))
        {
            gravityObjects.Remove(obj);
        }
    }
    
    public void SetGravityDirection(Vector3 direction)
    {
        gravityDirection = direction.normalized;
    }
    
    public void SetGravityStrength(float strength)
    {
        gravityStrength = strength;
    }
    
    public void SetUseCustomGravity(bool useCustom)
    {
        useCustomGravity = useCustom;
    }
}

public interface IGravityAffected
{
    bool IsDestroyed { get; }
    void ApplyGravity(Vector3 gravityForce);
}
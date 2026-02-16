using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Generic Object Pool for reusing GameObjects
/// Uses a simpler List-based approach with better error handling
/// </summary>
public class ObjectPool<T> where T : Component
{
    private List<T> pool = new List<T>();
    private GameObject prefab;
    private Transform poolParent;
    private System.Action<T> onGetAction;
    private System.Action<T> onReturnAction;
    private int initialSize;

    public ObjectPool(GameObject prefabToPool, int size, Transform parent = null, System.Action<T> onGet = null, System.Action<T> onReturn = null)
    {
        if (prefabToPool == null)
        {
            Debug.LogError("ObjectPool: Prefab is null!");
            return;
        }

        prefab = prefabToPool;
        poolParent = parent;
        onGetAction = onGet;
        onReturnAction = onReturn;
        initialSize = size;

        // Create pool parent if not provided
        if (poolParent == null)
        {
            GameObject poolContainer = new GameObject($"Pool_{typeof(T).Name}");
            poolParent = poolContainer.transform;
        }

        // Pre-populate the pool
        for (int i = 0; i < initialSize; i++)
        {
            CreateNewObject();
        }
    }

    private T CreateNewObject()
    {
        GameObject instance = Object.Instantiate(prefab, poolParent);
        instance.name = $"{prefab.name}_{pool.Count}";
        
        T component = instance.GetComponent<T>();
        if (component == null)
        {
            component = instance.AddComponent<T>();
        }
        
        instance.SetActive(false);
        pool.Add(component);
        return component;
    }

    public T Get()
    {
        T obj = null;

        // Find first inactive object in pool
        foreach (T item in pool)
        {
            if (item != null && !item.gameObject.activeInHierarchy)
            {
                obj = item;
                break;
            }
        }

        // If no inactive object found, create a new one
        if (obj == null)
        {
            obj = CreateNewObject();
        }

        obj.gameObject.SetActive(true);
        onGetAction?.Invoke(obj);
        return obj;
    }

    public void Return(T obj)
    {
        if (obj == null || !pool.Contains(obj))
            return;

        obj.gameObject.SetActive(false);
        onReturnAction?.Invoke(obj);
    }

    public int GetTotalCount() => pool.Count;
    
    public int GetActiveCount()
    {
        int count = 0;
        foreach (T item in pool)
        {
            if (item != null && item.gameObject.activeInHierarchy)
                count++;
        }
        return count;
    }

    public int GetInactiveCount()
    {
        int count = 0;
        foreach (T item in pool)
        {
            if (item != null && !item.gameObject.activeInHierarchy)
                count++;
        }
        return count;
    }

    public void Clear()
    {
        foreach (T item in pool)
        {
            if (item != null)
                Object.Destroy(item.gameObject);
        }
        pool.Clear();
    }
}

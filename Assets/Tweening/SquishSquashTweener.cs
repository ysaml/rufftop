using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Core tweening engine for squish/squash scale animations.
/// Optimized for performance with object pooling and minimal allocations.
/// </summary>
public class SquishSquashTweener : MonoBehaviour
{
    private static SquishSquashTweener _instance;
    private List<SquishSquashTween> _activeTweens = new List<SquishSquashTween>();
    private List<SquishSquashTween> _tweenPool = new List<SquishSquashTween>();
    
    private const int INITIAL_POOL_SIZE = 32;
    private const float DELTA_TIME_CAP = 0.033f; // Cap at ~30fps for consistency

    public static SquishSquashTweener Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("SquishSquashTweener");
                _instance = go.AddComponent<SquishSquashTweener>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        InitializePool();
    }

    private void InitializePool()
    {
        _tweenPool.Clear();
        for (int i = 0; i < INITIAL_POOL_SIZE; i++)
        {
            _tweenPool.Add(new SquishSquashTween());
        }
    }

    private void Update()
    {
        float deltaTime = Mathf.Min(Time.deltaTime, DELTA_TIME_CAP);
        
        // Update all active tweens in reverse to safely remove completed ones
        for (int i = _activeTweens.Count - 1; i >= 0; i--)
        {
            var tween = _activeTweens[i];
            if (!tween.Update(deltaTime))
            {
                // Tween is complete, return to pool
                ReturnToPool(tween);
                _activeTweens.RemoveAt(i);
            }
        }
    }

    private SquishSquashTween GetFromPool()
    {
        SquishSquashTween tween;
        
        if (_tweenPool.Count > 0)
        {
            tween = _tweenPool[_tweenPool.Count - 1];
            _tweenPool.RemoveAt(_tweenPool.Count - 1);
        }
        else
        {
            tween = new SquishSquashTween();
        }

        return tween;
    }

    private void ReturnToPool(SquishSquashTween tween)
    {
        tween.Reset();
        _tweenPool.Add(tween);
    }

    /// <summary>
    /// Creates a new squish/squash tween for the given transform.
    /// </summary>
    public static SquishSquashTween Create(Transform target)
    {
        if (target == null)
        {
            Debug.LogError("Target transform cannot be null");
            return null;
        }

        var tweener = Instance;
        var tween = tweener.GetFromPool();
        tween.Initialize(target);
        tweener._activeTweens.Add(tween);

        return tween;
    }

    /// <summary>
    /// Kills all active tweens for a specific target.
    /// </summary>
    public static void KillTweensOf(Transform target)
    {
        if (target == null) return;

        var tweener = Instance;
        for (int i = tweener._activeTweens.Count - 1; i >= 0; i--)
        {
            if (tweener._activeTweens[i].Target == target)
            {
                tweener.ReturnToPool(tweener._activeTweens[i]);
                tweener._activeTweens.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Kills all active tweens.
    /// </summary>
    public static void KillAll()
    {
        var tweener = Instance;
        while (tweener._activeTweens.Count > 0)
        {
            tweener.ReturnToPool(tweener._activeTweens[0]);
            tweener._activeTweens.RemoveAt(0);
        }
    }

    /// <summary>
    /// Gets the count of active tweens (for debugging).
    /// </summary>
    public static int ActiveTweenCount => Instance._activeTweens.Count;

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }
}

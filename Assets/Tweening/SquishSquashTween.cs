using UnityEngine;
using System;

/// <summary>
/// Represents a single squish/squash scale tween.
/// Optimized to avoid allocations and reusable through pooling.
/// </summary>
public class SquishSquashTween
{
    public Transform Target { get; private set; }
    
    private Vector3 _startScale;
    private Vector3 _targetScale;
    private float _duration;
    private float _elapsed;
    private EasingFunction _easingFunction;
    private SquishType _squishType;
    
    private bool _isActive;
    private bool _isComplete;
    private bool _isPaused;
    
    private Action _onComplete;
    private Action<float> _onUpdate;

    public SquishSquashTween()
    {
        Reset();
    }

    public void Initialize(Transform target)
    {
        Target = target;
        _startScale = target.localScale;
        _isActive = true;
        _isComplete = false;
        _isPaused = false;
    }

    /// <summary>
    /// Sets the target scale and duration for this tween.
    /// </summary>
    public SquishSquashTween To(Vector3 scale, float duration)
    {
        _targetScale = scale;
        _duration = Mathf.Max(duration, 0.001f); // Prevent division by zero
        _elapsed = 0f;
        return this;
    }

    /// <summary>
    /// Sets the squish type (how the scale is applied).
    /// </summary>
    public SquishSquashTween SetSquishType(SquishType type)
    {
        _squishType = type;
        return this;
    }

    /// <summary>
    /// Sets the easing function for the animation.
    /// </summary>
    public SquishSquashTween SetEasing(EasingFunction easing)
    {
        _easingFunction = easing ?? EasingFunctions.EaseOutQuad;
        return this;
    }

    /// <summary>
    /// Sets a callback to be invoked when the tween completes.
    /// </summary>
    public SquishSquashTween OnComplete(Action callback)
    {
        _onComplete = callback;
        return this;
    }

    /// <summary>
    /// Sets a callback to be invoked on each update with the current progress (0-1).
    /// </summary>
    public SquishSquashTween OnUpdate(Action<float> callback)
    {
        _onUpdate = callback;
        return this;
    }

    /// <summary>
    /// Pauses the tween.
    /// </summary>
    public void Pause()
    {
        _isPaused = true;
    }

    /// <summary>
    /// Resumes the tween.
    /// </summary>
    public void Resume()
    {
        _isPaused = false;
    }

    /// <summary>
    /// Kills the tween immediately.
    /// </summary>
    public void Kill()
    {
        _isComplete = true;
        _isActive = false;
    }

    /// <summary>
    /// Updates the tween. Returns false when complete.
    /// </summary>
    public bool Update(float deltaTime)
    {
        if (!_isActive || _isComplete || Target == null)
        {
            return false;
        }

        if (_isPaused)
        {
            return true;
        }

        _elapsed += deltaTime;
        float progress = Mathf.Clamp01(_elapsed / _duration);

        // Apply easing
        float easedProgress = _easingFunction(progress);

        // Calculate and apply scale
        Vector3 currentScale = Vector3.Lerp(_startScale, _targetScale, easedProgress);
        ApplySquishType(currentScale);

        // Invoke update callback
        _onUpdate?.Invoke(progress);

        // Check if complete
        if (progress >= 1f)
        {
            _isComplete = true;
            _onComplete?.Invoke();
            return false;
        }

        return true;
    }

    private void ApplySquishType(Vector3 scale)
    {
        switch (_squishType)
        {
            case SquishType.Uniform:
                Target.localScale = scale;
                break;

            case SquishType.XY:
                Target.localScale = new Vector3(scale.x, scale.y, _startScale.z);
                break;

            case SquishType.XZ:
                Target.localScale = new Vector3(scale.x, _startScale.y, scale.z);
                break;

            case SquishType.YZ:
                Target.localScale = new Vector3(_startScale.x, scale.y, scale.z);
                break;

            case SquishType.X:
                Target.localScale = new Vector3(scale.x, _startScale.y, _startScale.z);
                break;

            case SquishType.Y:
                Target.localScale = new Vector3(_startScale.x, scale.y, _startScale.z);
                break;

            case SquishType.Z:
                Target.localScale = new Vector3(_startScale.x, _startScale.y, scale.z);
                break;

            default:
                Target.localScale = scale;
                break;
        }
    }

    public void Reset()
    {
        Target = null;
        _startScale = Vector3.one;
        _targetScale = Vector3.one;
        _duration = 0f;
        _elapsed = 0f;
        _easingFunction = EasingFunctions.EaseOutQuad;
        _squishType = SquishType.Uniform;
        _isActive = false;
        _isComplete = false;
        _isPaused = false;
        _onComplete = null;
        _onUpdate = null;
    }
}

/// <summary>
/// Defines how the squish/squash scale is applied to the transform.
/// </summary>
public enum SquishType
{
    /// <summary>Scales uniformly on all axes.</summary>
    Uniform,
    
    /// <summary>Scales only on X and Y axes (2D squish).</summary>
    XY,
    
    /// <summary>Scales only on X and Z axes.</summary>
    XZ,
    
    /// <summary>Scales only on Y and Z axes.</summary>
    YZ,
    
    /// <summary>Scales only on X axis.</summary>
    X,
    
    /// <summary>Scales only on Y axis.</summary>
    Y,
    
    /// <summary>Scales only on Z axis.</summary>
    Z
}

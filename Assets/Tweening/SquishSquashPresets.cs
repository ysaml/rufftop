using UnityEngine;

/// <summary>
/// Pre-configured presets for common squish/squash animation patterns.
/// </summary>
public static class SquishSquashPresets
{
    /// <summary>Quick squash animation (commonly used for impact effects).</summary>
    public static SquishSquashTween Squash(Transform target, float duration = 0.1f)
    {
        return SquishSquashTweener.Create(target)
            .To(new Vector3(2f, 0.5f, 1f), duration)
            .SetSquishType(SquishType.Uniform)
            .SetEasing(EasingFunctions.EaseOutQuad);
    }

    /// <summary>Quick squish animation (commonly used for stretching effects).</summary>
    public static SquishSquashTween Squish(Transform target, float duration = 0.1f)
    {
        return SquishSquashTweener.Create(target)
            .To(new Vector3(0.5f, 1.3f, 1f), duration)
            .SetSquishType(SquishType.Uniform)
            .SetEasing(EasingFunctions.EaseOutQuad);
    }

    /// <summary>Bounce effect - squash then stretch.</summary>
    public static SquishSquashTween Bounce(Transform target, float duration = 0.3f)
    {
        return SquishSquashTweener.Create(target)
            .To(new Vector3(1f, 1f, 1f), duration)
            .SetSquishType(SquishType.Uniform)
            .SetEasing(EasingFunctions.EaseOutBounce);
    }

    /// <summary>Elastic effect - bouncy squish/squash.</summary>
    public static SquishSquashTween Elastic(Transform target, float duration = 0.4f)
    {
        return SquishSquashTweener.Create(target)
            .To(new Vector3(1f, 1f, 1f), duration)
            .SetSquishType(SquishType.Uniform)
            .SetEasing(EasingFunctions.EaseOutElastic);
    }

    /// <summary>Subtle squash for UI feedback.</summary>
    public static SquishSquashTween SubtleSquash(Transform target, float duration = 0.15f)
    {
        return SquishSquashTweener.Create(target)
            .To(new Vector3(1.05f, 0.95f, 1f), duration)
            .SetSquishType(SquishType.XY)
            .SetEasing(EasingFunctions.EaseOutCubic);
    }

    /// <summary>Subtle squish for UI feedback.</summary>
    public static SquishSquashTween SubtleSquish(Transform target, float duration = 0.15f)
    {
        return SquishSquashTweener.Create(target)
            .To(new Vector3(0.95f, 1.05f, 1f), duration)
            .SetSquishType(SquishType.XY)
            .SetEasing(EasingFunctions.EaseOutCubic);
    }

    /// <summary>Punch effect - overshoot then settle back.</summary>
    public static SquishSquashTween Punch(Transform target, float magnitude = 0.1f, float duration = 0.3f)
    {
        return SquishSquashTweener.Create(target)
            .To(Vector3.one * (1f + magnitude), duration)
            .SetSquishType(SquishType.Uniform)
            .SetEasing(EasingFunctions.EaseOutBack);
    }

    /// <summary>Scale down with elastic bounce.</summary>
    public static SquishSquashTween ScaleDown(Transform target, float targetScale = 0.5f, float duration = 0.3f)
    {
        return SquishSquashTweener.Create(target)
            .To(Vector3.one * targetScale, duration)
            .SetSquishType(SquishType.Uniform)
            .SetEasing(EasingFunctions.EaseInOutCubic);
    }

    /// <summary>Scale up with elastic bounce.</summary>
    public static SquishSquashTween ScaleUp(Transform target, float targetScale = 1.5f, float duration = 0.3f)
    {
        return SquishSquashTweener.Create(target)
            .To(Vector3.one * targetScale, duration)
            .SetSquishType(SquishType.Uniform)
            .SetEasing(EasingFunctions.EaseOutElastic);
    }

    /// <summary>Breathing effect - gentle scale up and down (returns tween to scale 1).</summary>
    public static SquishSquashTween Breathe(Transform target, float magnitude = 0.1f, float duration = 1f)
    {
        return SquishSquashTweener.Create(target)
            .To(Vector3.one * (1f + magnitude), duration)
            .SetSquishType(SquishType.Uniform)
            .SetEasing(EasingFunctions.EaseInOutSine);
    }

    /// <summary>Jelly effect - compress then expand.</summary>
    public static SquishSquashTween Jelly(Transform target, float duration = 0.5f)
    {
        return SquishSquashTweener.Create(target)
            .To(new Vector3(0.9f, 1.1f, 1f), duration)
            .SetSquishType(SquishType.XY)
            .SetEasing(EasingFunctions.EaseOutElastic);
    }

    /// <summary>Smooth scale animation with minimal overshoot.</summary>
    public static SquishSquashTween Smooth(Transform target, Vector3 targetScale, float duration = 0.25f)
    {
        return SquishSquashTweener.Create(target)
            .To(targetScale, duration)
            .SetSquishType(SquishType.Uniform)
            .SetEasing(EasingFunctions.EaseInOutQuad);
    }
}

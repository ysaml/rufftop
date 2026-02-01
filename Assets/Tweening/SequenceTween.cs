using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Allows chaining multiple squish/squash tweens together in sequence.
/// Optimized for creating complex animation sequences without extra allocations.
/// </summary>
public class SequenceTween
{
    private List<TweenStep> _steps = new List<TweenStep>();
    private int _currentStepIndex = 0;
    private bool _isPlaying = false;
    private bool _isComplete = false;
    private bool _loop = false;
    private SquishSquashTween _currentTween;
    private Action _onSequenceComplete;

    private struct TweenStep
    {
        public float Delay;
        public SquishSquashTween Tween;
    }

    /// <summary>
    /// Appends a tween to the sequence with optional delay.
    /// </summary>
    public SequenceTween Append(SquishSquashTween tween, float delay = 0f)
    {
        if (tween == null)
        {
            Debug.LogError("Cannot append null tween to sequence");
            return this;
        }

        _steps.Add(new TweenStep { Delay = delay, Tween = tween });
        return this;
    }

    /// <summary>
    /// Appends a preset tween to the sequence with optional delay.
    /// </summary>
    public SequenceTween Append(SquishSquashTween tween)
    {
        return Append(tween, 0f);
    }

    /// <summary>
    /// Appends a delay before the next tween.
    /// </summary>
    public SequenceTween AppendDelay(float delay)
    {
        if (_steps.Count > 0)
        {
            _steps[_steps.Count - 1] = new TweenStep
            {
                Delay = _steps[_steps.Count - 1].Delay + delay,
                Tween = _steps[_steps.Count - 1].Tween
            };
        }
        return this;
    }

    /// <summary>
    /// Sets whether the sequence should loop.
    /// </summary>
    public SequenceTween SetLoop(bool loop)
    {
        _loop = loop;
        return this;
    }

    /// <summary>
    /// Sets a callback when the sequence completes.
    /// </summary>
    public SequenceTween OnComplete(Action callback)
    {
        _onSequenceComplete = callback;
        return this;
    }

    /// <summary>
    /// Starts playing the sequence.
    /// </summary>
    public void Play()
    {
        if (_steps.Count == 0)
        {
            Debug.LogWarning("Cannot play empty sequence");
            return;
        }

        _isPlaying = true;
        _isComplete = false;
        _currentStepIndex = 0;
        StartNextStep();
    }

    /// <summary>
    /// Pauses the sequence.
    /// </summary>
    public void Pause()
    {
        if (_currentTween != null)
        {
            _currentTween.Pause();
        }
        _isPlaying = false;
    }

    /// <summary>
    /// Resumes the sequence.
    /// </summary>
    public void Resume()
    {
        if (_currentTween != null)
        {
            _currentTween.Resume();
        }
        _isPlaying = true;
    }

    /// <summary>
    /// Stops and resets the sequence.
    /// </summary>
    public void Stop()
    {
        _isPlaying = false;
        _isComplete = false;
        _currentStepIndex = 0;
        if (_currentTween != null)
        {
            _currentTween.Kill();
            _currentTween = null;
        }
    }

    /// <summary>
    /// Gets whether the sequence is currently playing.
    /// </summary>
    public bool IsPlaying => _isPlaying;

    /// <summary>
    /// Gets whether the sequence is complete.
    /// </summary>
    public bool IsComplete => _isComplete;

    /// <summary>
    /// Gets the total number of steps in the sequence.
    /// </summary>
    public int StepCount => _steps.Count;

    private void StartNextStep()
    {
        if (_currentStepIndex >= _steps.Count)
        {
            if (_loop)
            {
                _currentStepIndex = 0;
            }
            else
            {
                _isComplete = true;
                _isPlaying = false;
                _onSequenceComplete?.Invoke();
                return;
            }
        }

        var step = _steps[_currentStepIndex];
        _currentTween = step.Tween;

        if (step.Delay > 0f)
        {
            ScheduleTween(step.Delay);
        }
        else
        {
            _currentTween.OnComplete(OnTweenComplete);
        }

        _currentStepIndex++;
    }

    private void ScheduleTween(float delay)
    {
        // Create a simple delay tween
        var delayTween = SquishSquashTweener.Create(_currentTween.Target)
            .To(_currentTween.Target.localScale, delay)
            .OnComplete(() =>
            {
                _currentTween.OnComplete(OnTweenComplete);
            });
    }

    private void OnTweenComplete()
    {
        StartNextStep();
    }
}

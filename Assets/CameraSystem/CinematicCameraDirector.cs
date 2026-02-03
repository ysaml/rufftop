using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Creates dramatic camera sequences for key game moments
/// Handles intros, outros, knockout replays, and special moves
/// </summary>
public class CinematicCameraDirector : MonoBehaviour
{
    #region Serialized Fields
    [Header("References")]
    [SerializeField] private AdvancedCameraController cameraController;
    
    [Header("Intro Sequence")]
    [SerializeField] private CameraPath introPath;
    [SerializeField] private float introDuration = 3f;
    [SerializeField] private bool playIntroOnStart = false;
    
    [Header("Victory Sequence")]
    [SerializeField] private float victoryOrbitDuration = 4f;
    [SerializeField] private float victorySlowMoScale = 0.3f;
    [SerializeField] private AnimationCurve victoryZoomCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0.5f);
    
    [Header("Knockout Replay")]
    [SerializeField] private bool enableKnockoutReplay = true;
    [SerializeField] private float replayDuration = 3f;
    [SerializeField] private float replaySlowMo = 0.25f;
    [SerializeField] private int replayAngles = 3;
    
    [Header("Special Move Camera")]
    [SerializeField] private float specialMoveZoom = 4f;
    [SerializeField] private float specialMoveDuration = 1.5f;
    [SerializeField] private AnimationCurve specialMoveCurve;
    
    [Header("Clash Camera")]
    [SerializeField] private float clashZoomIn = 5f;
    [SerializeField] private float clashDuration = 0.5f;
    [SerializeField] private float clashShakeIntensity = 1.5f;
    
    [Header("Events")]
    public UnityEvent OnIntroStarted;
    public UnityEvent OnIntroCompleted;
    public UnityEvent OnVictoryStarted;
    public UnityEvent OnVictoryCompleted;
    public UnityEvent OnReplayStarted;
    public UnityEvent OnReplayCompleted;
    #endregion
    
    #region Private Fields
    private bool isPlayingSequence;
    private Coroutine currentSequence;
    private List<CameraSnapshot> replayBuffer = new List<CameraSnapshot>();
    private int maxReplayFrames = 180; // 3 seconds at 60fps
    #endregion
    
    #region Structs
    [System.Serializable]
    private struct CameraSnapshot
    {
        public Vector3 position;
        public Quaternion rotation;
        public float zoom;
        public float timestamp;
    }
    #endregion
    
    #region Unity Lifecycle
    void Start()
    {
        if (cameraController == null)
            cameraController = AdvancedCameraController.Instance;
        
        if (playIntroOnStart)
            PlayIntro();
        else 
            cameraController.SetState(CameraState.MainMenu, CameraTransition.Smooth);
    }
    
    void LateUpdate()
    {
        // Record replay buffer during gameplay
        if (cameraController != null && cameraController.CurrentState == CameraState.InGame)
        {
            RecordReplayFrame();
        }
    }
    #endregion
    
    #region Replay Buffer
    private void RecordReplayFrame()
    {
        if (cameraController == null) return;
        
        var snapshot = new CameraSnapshot
        {
            position = cameraController.transform.position,
            rotation = cameraController.transform.rotation,
            zoom = cameraController.MainCamera.orthographicSize,
            timestamp = Time.time
        };
        
        replayBuffer.Add(snapshot);
        
        // Trim old frames
        while (replayBuffer.Count > maxReplayFrames)
        {
            replayBuffer.RemoveAt(0);
        }
    }
    
    /// <summary>
    /// Clears the replay buffer
    /// </summary>
    public void ClearReplayBuffer()
    {
        replayBuffer.Clear();
    }
    #endregion
    
    #region Intro Sequence
    /// <summary>
    /// Plays the intro camera sequence
    /// </summary>
    public void PlayIntro()
    {
        if (isPlayingSequence) return;
        
        if (currentSequence != null)
            StopCoroutine(currentSequence);
        
        currentSequence = StartCoroutine(IntroSequence());
    }
    
    private IEnumerator IntroSequence()
    {
        isPlayingSequence = true;
        OnIntroStarted?.Invoke();
        
        if (introPath != null && cameraController != null)
        {
            cameraController.PlayPath(introPath);
            yield return new WaitForSecondsRealtime(introPath.GetTotalDuration());
        }
        else
        {
            // Default intro - pan down to arena
            Vector3 startPos = cameraController.transform.position + Vector3.up * 20f;
            Vector3 endPos = cameraController.transform.position;
            
            float elapsed = 0f;
            while (elapsed < introDuration)
            {
                float t = elapsed / introDuration;
                t = EaseOutCubic(t);
                
                cameraController.transform.position = Vector3.Lerp(startPos, endPos, t);
                
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }
        
        isPlayingSequence = false;
        OnIntroCompleted?.Invoke();
        
        // Transition to appropriate state
        cameraController.SetState(CameraState.MainMenu, CameraTransition.Smooth);
    }
    #endregion
    
    #region Victory Sequence
    /// <summary>
    /// Plays a victory sequence for the winner
    /// </summary>
    public void PlayVictory(Transform winner)
    {
        if (isPlayingSequence || winner == null) return;
        
        if (currentSequence != null)
            StopCoroutine(currentSequence);
        
        currentSequence = StartCoroutine(VictorySequence(winner));
    }
    
    private IEnumerator VictorySequence(Transform winner)
    {
        isPlayingSequence = true;
        OnVictoryStarted?.Invoke();
        
        // Apply slow-mo
        float originalTimeScale = Time.timeScale;
        Time.timeScale = victorySlowMoScale;
        
        // Trigger camera victory state
        cameraController?.TriggerVictory(winner, victorySlowMoScale);
        
        // Wait for victory duration
        yield return new WaitForSecondsRealtime(victoryOrbitDuration);
        
        // Restore time scale
        Time.timeScale = originalTimeScale;
        
        isPlayingSequence = false;
        OnVictoryCompleted?.Invoke();
    }
    #endregion
    
    #region Knockout Replay
    /// <summary>
    /// Plays a knockout replay from multiple angles
    /// </summary>
    public void PlayKnockoutReplay(Transform knockedOut, Transform knocker)
    {
        if (!enableKnockoutReplay || isPlayingSequence) return;
        
        if (currentSequence != null)
            StopCoroutine(currentSequence);
        
        currentSequence = StartCoroutine(KnockoutReplaySequence(knockedOut, knocker));
    }
    
    private IEnumerator KnockoutReplaySequence(Transform knockedOut, Transform knocker)
    {
        isPlayingSequence = true;
        OnReplayStarted?.Invoke();
        
        // Store original time scale
        float originalTimeScale = Time.timeScale;
        
        // Calculate center point
        Vector3 center = knockedOut != null ? knockedOut.position : 
            (knocker != null ? knocker.position : Vector3.zero);
        
        // Play from different angles
        float anglePerSegment = 360f / replayAngles;
        float durationPerAngle = replayDuration / replayAngles;
        
        for (int i = 0; i < replayAngles; i++)
        {
            // Set slow-mo
            Time.timeScale = replaySlowMo;
            
            // Calculate camera position for this angle
            float angle = i * anglePerSegment * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(
                Mathf.Sin(angle) * 8f,
                4f,
                Mathf.Cos(angle) * 8f
            );
            
            Vector3 targetPos = center + offset;
            
            float elapsed = 0f;
            Vector3 startPos = cameraController.transform.position;
            
            while (elapsed < durationPerAngle)
            {
                float t = elapsed / durationPerAngle;
                
                // Smooth movement to new angle
                if (cameraController != null)
                {
                    cameraController.transform.position = Vector3.Lerp(startPos, targetPos, EaseInOutQuad(t));
                    
                    // Look at action
                    Vector3 lookTarget = knockedOut != null ? knockedOut.position : center;
                    Quaternion targetRot = Quaternion.LookRotation(lookTarget - cameraController.transform.position);
                    cameraController.transform.rotation = Quaternion.Slerp(
                        cameraController.transform.rotation, targetRot, Time.unscaledDeltaTime * 5f);
                }
                
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }
        
        // Restore time
        Time.timeScale = originalTimeScale;
        
        isPlayingSequence = false;
        OnReplayCompleted?.Invoke();
        
        // Return to normal camera
        cameraController?.SetState(CameraState.InGame, CameraTransition.Smooth);
    }
    #endregion
    
    #region Special Move Camera
    /// <summary>
    /// Plays a special move camera effect
    /// </summary>
    public void PlaySpecialMoveCamera(Transform user, float duration = -1f)
    {
        if (user == null) return;
        
        if (duration < 0f) duration = specialMoveDuration;
        
        StartCoroutine(SpecialMoveSequence(user, duration));
    }
    
    private IEnumerator SpecialMoveSequence(Transform user, float duration)
    {
        if (cameraController == null) yield break;
        
        // Focus on user
        cameraController.SetFocusTarget(user);
        cameraController.SetState(CameraState.FocusTarget, CameraTransition.Snappy, 0.2f);
        
        // Dramatic zoom
        float originalZoom = cameraController.MainCamera.orthographicSize;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float curveValue = specialMoveCurve != null ? specialMoveCurve.Evaluate(t) : EaseOutBack(t);
            
            cameraController.MainCamera.orthographicSize = Mathf.Lerp(originalZoom, specialMoveZoom, curveValue);
            
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        
        // Return to normal
        cameraController.SetState(CameraState.InGame, CameraTransition.Smooth);
    }
    #endregion
    
    #region Clash Camera
    /// <summary>
    /// Triggers a clash camera effect at the impact point
    /// </summary>
    public void TriggerClashCamera(Vector3 impactPoint)
    {
        StartCoroutine(ClashSequence(impactPoint));
    }
    
    private IEnumerator ClashSequence(Vector3 impactPoint)
    {
        if (cameraController == null) yield break;
        
        // Create temp target
        var tempTarget = new GameObject("ClashTarget");
        tempTarget.transform.position = impactPoint;
        
        // Quick zoom to impact
        cameraController.TriggerImpactCinematic(tempTarget.transform, clashDuration);
        
        // Shake
        cameraController.Shake(ShakeProfile.Heavy, (impactPoint - cameraController.transform.position).normalized);
        
        yield return new WaitForSecondsRealtime(clashDuration);
        
        Destroy(tempTarget);
    }
    #endregion
    
    #region Utility
    /// <summary>
    /// Stops any current cinematic sequence
    /// </summary>
    public void StopCurrentSequence()
    {
        if (currentSequence != null)
        {
            StopCoroutine(currentSequence);
            currentSequence = null;
        }
        
        isPlayingSequence = false;
        Time.timeScale = 1f;
        
        cameraController?.SetState(CameraState.InGame, CameraTransition.Smooth);
    }
    
    private float EaseOutCubic(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }
    
    private float EaseInOutQuad(float t)
    {
        return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
    }
    
    private float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
    #endregion
}

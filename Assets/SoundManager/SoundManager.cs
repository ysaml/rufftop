//Author: Small Hedge Games
//Updated: 13/06/2024
//Enhanced: Overlapping sounds support with audio source pooling

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace SmallHedge.SoundManager
{
    public class SoundManager : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private SoundsSO SO;
        [SerializeField] private AudioSource musicAudioSource;
        [SerializeField] private int maxConcurrentSounds = 10;
        [SerializeField] private bool logDebugInfo = false;

        [Header("Pooling Settings")]
        [SerializeField] private int initialPoolSize = 5;
        [SerializeField] private bool allowPoolExpansion = true;
        [SerializeField] private float audioSourceCleanupDelay = 0.1f;

        // Singleton
        private static SoundManager instance = null;
        private static bool canPlay = true;

        // Audio source pools for overlapping sounds
        private List<AudioSource> audioSourcePool = new List<AudioSource>();
        private List<AudioSource> activeAudioSources = new List<AudioSource>();
        private Queue<AudioSource> availableAudioSources = new Queue<AudioSource>();

        // Music management (single source, no overlap)
        private Coroutine currentMusicFade = null;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeAudioSourcePool();
            }
            else if (instance != this)
            {
                Destroy(gameObject);
                return;
            }

            canPlay = true;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                canPlay = false;
                CleanupAllAudioSources();
            }
        }

        /// <summary>
        /// Callback sent to all game objects before the application is quit.
        /// </summary>
        private void OnApplicationQuit()
        {
            canPlay = false;
        }

        /// <summary>
        /// Initialize the audio source pool for overlapping sound effects.
        /// </summary>
        private void InitializeAudioSourcePool()
        {
            if (logDebugInfo)
                Debug.Log($"[SoundManager] Initializing audio source pool with {initialPoolSize} sources");

            for (int i = 0; i < initialPoolSize; i++)
            {
                CreateAudioSource();
            }
        }

        /// <summary>
        /// Create a new audio source and add it to the pool.
        /// </summary>
        private AudioSource CreateAudioSource()
        {
            GameObject sourceObj = new GameObject($"AudioSource_Pool_{audioSourcePool.Count}");
            sourceObj.transform.SetParent(transform);
            AudioSource newSource = sourceObj.AddComponent<AudioSource>();
            newSource.playOnAwake = false;
            audioSourcePool.Add(newSource);
            availableAudioSources.Enqueue(newSource);
            return newSource;
        }

        /// <summary>
        /// Get an available audio source from the pool.
        /// </summary>
        private AudioSource GetAvailableAudioSource()
        {
            // Clean up finished audio sources
            CleanupFinishedAudioSources();

            // Check if we have available sources
            if (availableAudioSources.Count > 0)
            {
                return availableAudioSources.Dequeue();
            }

            // Check if we can expand the pool
            if (allowPoolExpansion && activeAudioSources.Count < maxConcurrentSounds)
            {
                if (logDebugInfo)
                    Debug.Log($"[SoundManager] Expanding pool. Current size: {audioSourcePool.Count}");
                return CreateAudioSource();
            }

            // Find the oldest playing source and stop it
            if (activeAudioSources.Count > 0)
            {
                AudioSource oldest = activeAudioSources[0];
                if (oldest != null && oldest.isPlaying)
                {
                    if (logDebugInfo)
                        Debug.LogWarning($"[SoundManager] Max concurrent sounds reached ({maxConcurrentSounds}). Stopping oldest sound.");
                    oldest.Stop();
                }
                return oldest;
            }

            // Fallback: create a temporary source (should rarely happen)
            if (logDebugInfo)
                Debug.LogWarning("[SoundManager] Creating temporary audio source");
            return CreateAudioSource();
        }

        /// <summary>
        /// Return an audio source to the pool after it finishes playing.
        /// </summary>
        private void ReturnAudioSourceToPool(AudioSource source)
        {
            if (source == null) return;

            activeAudioSources.Remove(source);
            if (!availableAudioSources.Contains(source))
            {
                availableAudioSources.Enqueue(source);
            }
        }

        /// <summary>
        /// Clean up audio sources that have finished playing.
        /// </summary>
        private void CleanupFinishedAudioSources()
        {
            for (int i = activeAudioSources.Count - 1; i >= 0; i--)
            {
                AudioSource source = activeAudioSources[i];
                if (source != null && !source.isPlaying)
                {
                    ReturnAudioSourceToPool(source);
                }
            }
        }

        /// <summary>
        /// Clean up all audio sources on destroy.
        /// </summary>
        private void CleanupAllAudioSources()
        {
            StopAllCoroutines();
            activeAudioSources.Clear();
            availableAudioSources.Clear();
            audioSourcePool.Clear();
        }

        /// <summary>
        /// Coroutine to automatically return audio source to pool after clip finishes.
        /// </summary>
        private IEnumerator ReturnToPoolAfterPlay(AudioSource source, float clipLength)
        {
            yield return new WaitForSeconds(clipLength + audioSourceCleanupDelay);
            
            if (source != null && !source.isPlaying)
            {
                ReturnAudioSourceToPool(source);
            }
        }

        /// <summary>
        /// Play a sound effect with support for overlapping sounds.
        /// </summary>
        public static void PlaySound(SoundType sound, AudioSource source = null, float volume = 1, float pitch = 1)
        {
            if (!canPlay || instance == null) return;

            try
            {
                instance.InternalPlaySound(sound, source, volume, pitch);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SoundManager] Error playing sound {sound}: {ex.Message}");
            }
        }

        /// <summary>
        /// Internal method to play sounds with proper error handling.
        /// </summary>
        private void InternalPlaySound(SoundType sound, AudioSource source, float volume, float pitch)
        {
            if (SO == null || SO.sounds == null || (int)sound >= SO.sounds.Length)
            {
                Debug.LogError($"[SoundManager] Invalid sound type or missing SO: {sound}");
                return;
            }

            SoundList soundList = SO.sounds[(int)sound];
            if (soundList.sounds == null || soundList.sounds.Length == 0)
            {
                Debug.LogWarning($"[SoundManager] No audio clips assigned for sound: {sound}");
                return;
            }

            AudioClip randomClip = soundList.sounds[UnityEngine.Random.Range(0, soundList.sounds.Length)];
            if (randomClip == null)
            {
                Debug.LogWarning($"[SoundManager] Null audio clip for sound: {sound}");
                return;
            }

            float finalVolume = volume * soundList.volume;
            
            if (logDebugInfo)
                Debug.Log($"[SoundManager] Playing {sound} - Volume: {finalVolume}, Pitch: {pitch}");

            // If a specific source is provided, use it
            if (source != null)
            {
                PlayOnAudioSource(source, randomClip, soundList.mixer, finalVolume, pitch);
                return;
            }

            // Determine mixer type and play accordingly
            if (soundList.mixer != null)
            {
                string mixerName = soundList.mixer.name;

                if (mixerName == "Music")
                {
                    // Music doesn't overlap, use dedicated source
                    PlayMusic(randomClip, soundList.mixer, finalVolume, pitch);
                }
                else
                {
                    // SFX and UI can overlap, use pooled sources
                    PlayOnPooledSource(randomClip, soundList.mixer, finalVolume, pitch);
                }
            }
            else
            {
                // No mixer specified, use pooled source
                PlayOnPooledSource(randomClip, null, finalVolume, pitch);
            }
        }

        /// <summary>
        /// Play sound on a specific audio source.
        /// </summary>
        private void PlayOnAudioSource(AudioSource source, AudioClip clip, AudioMixerGroup mixer, float volume, float pitch)
        {
            if (source == null) return;

            source.outputAudioMixerGroup = mixer;
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.Play();
        }

        /// <summary>
        /// Play music on the dedicated music source (no overlap).
        /// </summary>
        private void PlayMusic(AudioClip clip, AudioMixerGroup mixer, float volume, float pitch)
        {
            if (musicAudioSource == null)
            {
                Debug.LogWarning("[SoundManager] Music audio source is not assigned!");
                return;
            }

            musicAudioSource.outputAudioMixerGroup = mixer;
            musicAudioSource.clip = clip;
            musicAudioSource.volume = volume;
            musicAudioSource.pitch = pitch;
            musicAudioSource.Play();
        }

        /// <summary>
        /// Play sound on a pooled audio source (allows overlap).
        /// </summary>
        private void PlayOnPooledSource(AudioClip clip, AudioMixerGroup mixer, float volume, float pitch)
        {
            AudioSource source = GetAvailableAudioSource();
            if (source == null)
            {
                Debug.LogWarning("[SoundManager] No available audio source!");
                return;
            }

            source.outputAudioMixerGroup = mixer;
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.loop = false;
            source.Play();

            activeAudioSources.Add(source);
            StartCoroutine(ReturnToPoolAfterPlay(source, clip.length / pitch));
        }

        /// <summary>
        /// Stop all currently playing sounds (except music).
        /// </summary>
        public static void StopAllSounds()
        {
            if (instance == null) return;

            foreach (AudioSource source in instance.activeAudioSources)
            {
                if (source != null && source.isPlaying)
                {
                    source.Stop();
                }
            }

            instance.CleanupFinishedAudioSources();
        }

        /// <summary>
        /// Stop music playback.
        /// </summary>
        public static void StopMusic()
        {
            if (instance == null || instance.musicAudioSource == null) return;
            instance.musicAudioSource.Stop();
        }

        /// <summary>
        /// Fade out and stop music.
        /// </summary>
        public static void FadeOutMusic(float duration = 1f)
        {
            if (instance == null || instance.musicAudioSource == null) return;

            if (instance.currentMusicFade != null)
            {
                instance.StopCoroutine(instance.currentMusicFade);
            }

            instance.currentMusicFade = instance.StartCoroutine(instance.FadeMusicCoroutine(0f, duration));
        }

        /// <summary>
        /// Fade in music.
        /// </summary>
        public static void FadeInMusic(float targetVolume = 1f, float duration = 1f)
        {
            if (instance == null || instance.musicAudioSource == null) return;

            if (instance.currentMusicFade != null)
            {
                instance.StopCoroutine(instance.currentMusicFade);
            }

            instance.currentMusicFade = instance.StartCoroutine(instance.FadeMusicCoroutine(targetVolume, duration));
        }

        /// <summary>
        /// Coroutine for fading music volume.
        /// </summary>
        private IEnumerator FadeMusicCoroutine(float targetVolume, float duration)
        {
            if (musicAudioSource == null) yield break;

            float startVolume = musicAudioSource.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = elapsed / duration;
                musicAudioSource.volume = Mathf.Lerp(startVolume, targetVolume, progress);
                yield return null;
            }

            musicAudioSource.volume = targetVolume;

            if (targetVolume <= 0f)
            {
                musicAudioSource.Stop();
            }

            currentMusicFade = null;
        }

        /// <summary>
        /// Get pool statistics for debugging.
        /// </summary>
        public static string GetPoolStats()
        {
            if (instance == null) return "Instance not available";

            return $"Pool Size: {instance.audioSourcePool.Count}, " +
                   $"Active: {instance.activeAudioSources.Count}, " +
                   $"Available: {instance.availableAudioSources.Count}";
        }
    }

    [Serializable]
    public struct SoundList
    {
        [HideInInspector] public string name;
        [Range(0, 1)] public float volume;
        public AudioMixerGroup mixer;
        public AudioClip[] sounds;
    }
}
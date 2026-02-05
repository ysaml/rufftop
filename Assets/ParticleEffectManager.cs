using System;
using System.Collections.Generic;
using UnityEngine;

public enum ParticleEffectType
{
    LightImpact,
    MediumImpact,
    HeavyImpact,
    ExplosiveImpact,
    Death,
    Smoke,
    Spark,
}

public class ParticleEffectManager : MonoBehaviour
{
    public static ParticleEffectManager Instance { get; private set; }

    public void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    [Serializable]
    public struct ParticleEffect
    {
        public ParticleEffectType type;
        public ParticleSystem particleSystem;
        public float count;
        public bool playDuration;
    }

    [SerializeField]
    private List<ParticleEffect> particleEffects;

    public void PlayEffect(Vector3 position, ParticleEffectType type)
    {
        ParticleEffect effect = particleEffects.Find(e => e.type == type);
        if (effect.particleSystem != null)
        {
            effect.particleSystem.transform.position = position;
            if (effect.playDuration)
            {
                effect.particleSystem.Play();
            }
            else
            {
                effect.particleSystem.Emit((int)effect.count);
            }
        }
    }
}

using System;
using UnityEngine;

namespace OmTouk.Gameplay
{
    public enum AiPersonality
    {
        Aggressive,
        Balanced,
        Technical
    }

    [Serializable]
    public sealed class AiRacingProfile
    {
        [Min(1f)] public float cruiseSpeed;
        [Min(1f)] public float maximumSpeed;
        [Min(0.1f)] public float accelerationMultiplier;
        [Min(0.1f)] public float brakingMultiplier;
        [Min(0.1f)] public float steeringResponsivenessMultiplier;
        [Min(0.1f)] public float cornerCaution;
        [Min(0f)] public float burstSpeed;
        [Min(0f)] public float burstDuration;
        [Min(0f)] public float burstCooldown;

        public AiRacingProfile(float cruiseSpeed, float maximumSpeed, float accelerationMultiplier,
            float brakingMultiplier, float steeringResponsivenessMultiplier, float cornerCaution,
            float burstSpeed = 0f, float burstDuration = 0f, float burstCooldown = 0f)
        {
            this.cruiseSpeed = cruiseSpeed;
            this.maximumSpeed = maximumSpeed;
            this.accelerationMultiplier = accelerationMultiplier;
            this.brakingMultiplier = brakingMultiplier;
            this.steeringResponsivenessMultiplier = steeringResponsivenessMultiplier;
            this.cornerCaution = cornerCaution;
            this.burstSpeed = burstSpeed;
            this.burstDuration = burstDuration;
            this.burstCooldown = burstCooldown;
        }
    }
}

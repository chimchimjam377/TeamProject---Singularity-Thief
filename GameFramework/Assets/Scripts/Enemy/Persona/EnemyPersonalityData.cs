using UnityEngine;

namespace GameFramework.Enemy
{
    [CreateAssetMenu(
        fileName = "EnemyPersonality",
        menuName = "Game/Enemy/Personality"
    )]
    public class EnemyPersonalityData : ScriptableObject
    {
        [Header("Traits")]
        public bool alarmTrait;
        public bool cowardTrait;
        public bool berserkerTrait;


        [Header("Alarm Trait")]
        [Min(0f)]
        public float alertRadius = 8f;

        [Min(1)]
        public int alliesToAlert = 2;


        [Header("Coward Trait")]
        [Range(0f, 1f)]
        public float fleeHealthRatio = 0.5f;

        [Min(0.1f)]
        public float fleeDistance = 4f;

        [Min(0.1f)]
        public float fleeDuration = 3f;

        [Min(1f)]
        public float fleeSpeedMultiplier = 1.4f;


        [Header("Berserker Trait")]
        [Min(1f)]
        public float berserkerSpeedMultiplier = 1.15f;

        [Min(1f)]
        public float berserkerDamageMultiplier = 1.3f;

        [Min(1f)]
        public float berserkerChaseMemoryMultiplier = 2f;
    }
}
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.Enemy
{
    public class EnemyPersonality : MonoBehaviour
    {
        [Header("Personality Data")]
        [SerializeField] private EnemyPersonalityData data;

        [Header("References")]
        [SerializeField] private EnemyBrain brain;
        [SerializeField] private EnemyHealth health;
        [SerializeField] private EnemyCombat combat;
        [SerializeField] private GroundEnemyMovement movement;

        [Header("Alarm Settings")]
        [SerializeField] private LayerMask enemyLayers;

        private bool hasTriggeredFlee;
        private bool berserkerApplied;

        private void Awake()
        {
            if (brain == null)
                brain = GetComponent<EnemyBrain>();

            if (health == null)
                health = GetComponent<EnemyHealth>();

            if (combat == null)
                combat = GetComponent<EnemyCombat>();

            if (movement == null)
                movement = GetComponent<GroundEnemyMovement>();
        }

        private void Start()
        {
            ApplyBerserkerTrait();
        }

        private void Update()
        {
            UpdateCowardTrait();
        }

        // 플레이어를 직접 발견했을 때
        public void OnPlayerSpotted(Transform target)
        {
            if (data == null || target == null)
                return;

            if (data.alarmTrait)
            {
                AlertNearbyEnemies(target);
            }
        }

        // 주변 동료에게 경보 전달
        private void AlertNearbyEnemies(Transform target)
        {
            Collider2D[] detectedEnemies =
                Physics2D.OverlapCircleAll(
                    transform.position,
                    data.alertRadius,
                    enemyLayers
                );

            List<EnemyBrain> candidates =
                new List<EnemyBrain>();

            HashSet<EnemyBrain> unique =
                new HashSet<EnemyBrain>();

            foreach (Collider2D col in detectedEnemies)
            {
                if (col == null)
                    continue;

                EnemyBrain ally =
                    col.GetComponentInParent<EnemyBrain>();

                if (ally == null || ally == brain)
                    continue;

                if (!unique.Add(ally))
                    continue;

                candidates.Add(ally);
            }

            // 가까운 적부터 경보 전달
            candidates.Sort((a, b) =>
            {
                float distanceA =
                    Vector2.Distance(transform.position, a.transform.position);

                float distanceB =
                    Vector2.Distance(transform.position, b.transform.position);

                return distanceA.CompareTo(distanceB);
            });

            int alertedCount = 0;

            foreach (EnemyBrain ally in candidates)
            {
                if (ally.ReceiveAllyAlert(target))
                {
                    alertedCount++;

                    Debug.Log($"{name} : {ally.name}에게 경보 전달!");

                    if (alertedCount >= data.alliesToAlert)
                        break;
                }
            }
        }

        // 겁쟁이 특성
        private void UpdateCowardTrait()
        {
            if (data == null ||
                !data.cowardTrait ||
                data.berserkerTrait ||
                hasTriggeredFlee ||
                health == null ||
                brain == null)
            {
                return;
            }

            if (brain.CurrentState == EnemyBrainState.Hit ||
                brain.CurrentState == EnemyBrainState.Attack ||
                brain.CurrentState == EnemyBrainState.Flee ||
                brain.CurrentState == EnemyBrainState.Dead)
            {
                return;
            }

            if (health.HealthRatio <= data.fleeHealthRatio)
            {
                hasTriggeredFlee = true;

                combat?.CancelAttack(false);

                brain.StartFlee(
                    brain.CurrentTarget,
                    data.fleeDistance,
                    data.fleeDuration,
                    data.fleeSpeedMultiplier
                );
            }
        }

        // 광전사 특성
        private void ApplyBerserkerTrait()
        {
            if (data == null ||
                !data.berserkerTrait ||
                berserkerApplied)
            {
                return;
            }

            berserkerApplied = true;

            movement?.SetPersonalitySpeedMultiplier(
                data.berserkerSpeedMultiplier
            );

            combat?.SetDamageMultiplier(
                data.berserkerDamageMultiplier
            );

            brain?.SetChaseMemoryMultiplier(
                data.berserkerChaseMemoryMultiplier
            );

            Debug.Log($"{name} : 광전사 특성 활성화!");
        }

        private void OnDrawGizmosSelected()
        {
            if (data == null || !data.alarmTrait)
                return;

            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(
                transform.position,
                data.alertRadius
            );
        }
    }
}
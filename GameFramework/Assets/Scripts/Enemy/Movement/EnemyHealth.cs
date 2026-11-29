using System.Collections;
using UnityEngine;

namespace GameFramework.Enemy
{
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField] private int maxHealth = 40;

        [Header("Hit Reaction")]
        [SerializeField] private float hitReactionDuration = 0.25f;

        [Header("Death")]
        [SerializeField] private float deathAnimationDuration = 1.2f;
        [SerializeField] private bool destroyAfterDeathAnimation = true;

        [Header("References")]
        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private GroundEnemyMovement movement;
        [SerializeField] private EnemyBrain brain;
        [SerializeField] private EnemyCombat combat;
        [SerializeField] private EnemyAnimationController animationController;

        private int currentHealth;
        private bool isDead;
        private Coroutine hitCoroutine;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public float HealthRatio =>
            maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;

        public bool IsDead => isDead;

        private void Awake()
        {
            if (rb == null)
                rb = GetComponent<Rigidbody2D>();

            if (movement == null)
                movement = GetComponent<GroundEnemyMovement>();

            if (brain == null)
                brain = GetComponent<EnemyBrain>();

            if (combat == null)
                combat = GetComponent<EnemyCombat>();

            if (animationController == null)
                animationController = GetComponent<EnemyAnimationController>();

            currentHealth = maxHealth;
        }

        // IDamageable 구현
        public void TakeDamage(int damage, GameObject attacker)
        {
            if (isDead || damage <= 0)
                return;

            currentHealth = Mathf.Max(0, currentHealth - damage);

            Debug.Log(
                $"{name} 피격! 피해량: {damage} / 체력: {currentHealth}/{maxHealth}"
            );

            if (currentHealth <= 0)
            {
                Die();
                return;
            }

            // 공격 중이었다면 공격 취소
            combat?.CancelAttack(false);

            // AI를 피격 상태로 전환
            brain?.NotifyDamaged(attacker);

            // 피격 애니메이션
            animationController?.PlayHit();

            // 연속 피격 시 피격 경직 시간 갱신
            if (hitCoroutine != null)
                StopCoroutine(hitCoroutine);

            hitCoroutine = StartCoroutine(HitReaction());
        }

        private IEnumerator HitReaction()
        {
            yield return new WaitForSeconds(hitReactionDuration);

            hitCoroutine = null;

            if (brain != null)
            {
                brain.NotifyHitFinished();
            }
            else
            {
                movement?.SetAnimationLocked(false);
            }
        }

        private void Die()
        {
            if (isDead)
                return;

            isDead = true;

            if (hitCoroutine != null)
            {
                StopCoroutine(hitCoroutine);
                hitCoroutine = null;
            }

            combat?.CancelAttack(false);

            brain?.NotifyDeath();

            movement?.Stop();
            movement?.SetAnimationLocked(true);

            animationController?.PlayDeath();

            // 모든 콜라이더 비활성화
            Collider2D[] colliders =
                GetComponentsInChildren<Collider2D>();

            foreach (Collider2D col in colliders)
            {
                col.enabled = false;
            }

            // 물리 이동 정지
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.simulated = false;
            }

            Debug.Log($"{name} 사망!");

            if (destroyAfterDeathAnimation)
            {
                Destroy(gameObject, deathAnimationDuration);
            }
        }
    }
}
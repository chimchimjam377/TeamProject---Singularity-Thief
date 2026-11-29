using System.Collections;
using UnityEngine;

namespace GameFramework.Enemy
{
    public class EnemyCombat : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyBrain brain;
        [SerializeField] private GroundEnemyMovement movement;
        [SerializeField] private EnemyAnimationController animationController;
        [SerializeField] private Transform attackPoint;

        [Header("Attack Settings")]
        [SerializeField] private int attackDamage = 10;
        [SerializeField] private float attackRangeX = 1.0f;
        [SerializeField] private float attackRangeY = 0.55f;
        [SerializeField] private float attackCooldown = 1.0f;

        [Header("Hitbox Settings")]
        [Tooltip("공격 시작 후 히트박스가 활성화되기까지 걸리는 시간")]
        [SerializeField] private float hitboxStartDelay = 0.2f;

        [Tooltip("히트박스가 활성화되어 있는 시간")]
        [SerializeField] private float hitboxActiveDuration = 0.15f;

        [Tooltip("공격 시작부터 다음 행동이 가능해질 때까지의 시간")]
        [SerializeField] private float attackLockDuration = 0.7f;

        [Header("Hitbox Shape")]
        [SerializeField] private Vector2 hitboxSize = new Vector2(0.9f, 0.75f);
        [SerializeField] private Vector2 hitboxOffset = new Vector2(0.55f, 0.05f);
        [SerializeField] private LayerMask targetLayers;

        private bool isAttacking;
        private bool hasAppliedDamage;
        private bool hitboxActive;

        private float damageMultiplier = 1f;

        private float nextAttackTime;
        private Coroutine attackCoroutine;

        private void Awake()
        {
            if (brain == null)
                brain = GetComponent<EnemyBrain>();

            if (movement == null)
                movement = GetComponent<GroundEnemyMovement>();

            if (animationController == null)
                animationController = GetComponent<EnemyAnimationController>();
        }

        private void OnDisable()
        {
            if (attackCoroutine != null)
            {
                StopCoroutine(attackCoroutine);
                attackCoroutine = null;
            }

            isAttacking = false;
            hitboxActive = false;

            movement?.SetAnimationLocked(false);
        }

        // 공격 가능 거리 확인
        public bool IsTargetInAttackRange(Transform target)
        {
            if (target == null)
                return false;

            float distanceX = Mathf.Abs(target.position.x - transform.position.x);
            float distanceY = Mathf.Abs(target.position.y - transform.position.y);

            return distanceX <= attackRangeX &&
                   distanceY <= attackRangeY;
        }

        // 공격 시작
        public bool TryStartAttack(Transform target)
        {
            if (target == null || isAttacking)
                return false;

            if (Time.time < nextAttackTime)
                return false;

            if (!IsTargetInAttackRange(target))
                return false;

            if (animationController == null)
                return false;

            isAttacking = true;
            hasAppliedDamage = false;
            hitboxActive = false;

            nextAttackTime = Time.time + attackCooldown;

            movement?.Stop();
            movement?.FaceTowards(target.position);
            movement?.SetAnimationLocked(true);

            animationController.PlayAttack();

            // 공격 타이밍 관리 시작
            attackCoroutine = StartCoroutine(AttackRoutine());

            return true;
        }

        // 공격 시간 관리
        private IEnumerator AttackRoutine()
        {
            // 공격 시작 후 대기
            yield return new WaitForSeconds(hitboxStartDelay);

            // 히트박스 활성화
            hitboxActive = true;

            Debug.Log($"{name} : 히트박스 활성화");

            float elapsed = 0f;

            // 설정된 시간 동안 히트박스 유지
            while (elapsed < hitboxActiveDuration)
            {
                ApplyAttackHit();

                yield return new WaitForFixedUpdate();

                elapsed += Time.fixedDeltaTime;
            }

            // 히트박스 비활성화
            hitboxActive = false;

            Debug.Log($"{name} : 히트박스 비활성화");

            // 공격 애니메이션이 끝날 때까지 이동 및 행동 잠금
            float remainingTime =
                attackLockDuration -
                hitboxStartDelay -
                hitboxActiveDuration;

            if (remainingTime > 0f)
            {
                yield return new WaitForSeconds(remainingTime);
            }

            FinishAttack();
        }

        // 실제 공격 판정
        private void ApplyAttackHit()
        {
            if (!hitboxActive || hasAppliedDamage)
                return;

            if (attackPoint == null)
                return;

            float facing = movement != null
                ? movement.FacingDirection
                : 1f;

            Vector2 center = (Vector2)attackPoint.position +
                new Vector2(
                    hitboxOffset.x * facing,
                    hitboxOffset.y
                );

            Collider2D[] hits = Physics2D.OverlapBoxAll(
                center,
                hitboxSize,
                0f,
                targetLayers
            );

            foreach (Collider2D hit in hits)
            {
                if (hit == null)
                    continue;

                IDamageable damageable = FindDamageable(hit);

                if (damageable == null)
                    continue;

                damageable.TakeDamage( Mathf.Max(1, Mathf.RoundToInt(attackDamage * damageMultiplier)), gameObject);

                hasAppliedDamage = true;

                Debug.Log($"{name} : {attackDamage} 피해 적용!");

                break;
            }
        }

        // 부모 오브젝트까지 올라가며 IDamageable 검색
        private IDamageable FindDamageable(Collider2D target)
        {
            MonoBehaviour[] components =
                target.GetComponentsInParent<MonoBehaviour>();

            foreach (MonoBehaviour component in components)
            {
                if (component is IDamageable damageable)
                    return damageable;
            }

            return null;
        }

        // 공격 종료
        private void FinishAttack()
        {
            if (!isAttacking)
                return;

            isAttacking = false;
            hitboxActive = false;
            attackCoroutine = null;

            movement?.SetAnimationLocked(false);

            brain?.NotifyAttackFinished();

            Debug.Log($"{name} : 공격 종료");
        }

        private void OnDrawGizmosSelected()
        {
            if (attackPoint == null)
                return;

            float facing = movement != null
                ? movement.FacingDirection
                : 1f;

            Vector2 center = (Vector2)attackPoint.position +
                new Vector2(
                    hitboxOffset.x * facing,
                    hitboxOffset.y
                );

            Gizmos.color = hitboxActive ? Color.red : Color.yellow;

            Gizmos.DrawWireCube(center, hitboxSize);
        }

        private void OnValidate()
        {
            hitboxStartDelay = Mathf.Max(0f, hitboxStartDelay);
            hitboxActiveDuration = Mathf.Max(0.01f, hitboxActiveDuration);

            attackLockDuration = Mathf.Max(
                attackLockDuration,
                hitboxStartDelay + hitboxActiveDuration
            );
        }

        public void CancelAttack(bool unlockMovement = true)
        {
            if (attackCoroutine != null)
            {
                StopCoroutine(attackCoroutine);
                attackCoroutine = null;
            }

            isAttacking = false;
            hitboxActive = false;

            if (unlockMovement)
            {
                movement?.SetAnimationLocked(false);
            }
        }

        public void SetDamageMultiplier(float multiplier)
        {
            damageMultiplier = Mathf.Max(0f, multiplier);
        }


    }

}


    


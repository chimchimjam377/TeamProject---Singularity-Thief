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

        [Header("Attack Hitbox")]
        [SerializeField] private Vector2 hitboxSize = new Vector2(0.9f, 0.75f);
        [SerializeField] private Vector2 hitboxOffset = new Vector2(0.55f, 0.05f);
        [SerializeField] private LayerMask targetLayers;

        [Header("Animation Safety")]
        [Tooltip("공격 종료 이벤트가 누락되었을 때 자동으로 공격을 끝내는 시간")]
        [SerializeField] private float attackAnimationFailsafe = 2f;

        private bool isAttacking;
        private bool hasAppliedDamage;

        private float nextAttackTime;
        private float attackStartedTime;

        private void Awake()
        {
            if (brain == null)
                brain = GetComponent<EnemyBrain>();

            if (movement == null)
                movement = GetComponent<GroundEnemyMovement>();

            if (animationController == null)
                animationController = GetComponent<EnemyAnimationController>();
        }

        private void Update()
        {
            // 애니메이션 이벤트가 누락되는 상황에 대비
            if (isAttacking &&
                Time.time >= attackStartedTime + attackAnimationFailsafe)
            {
                FinishAttack();
            }
        }

        // 공격 가능 거리인지 확인
        public bool IsTargetInAttackRange(Transform target)
        {
            if (target == null)
                return false;

            float distanceX = Mathf.Abs(target.position.x - transform.position.x);
            float distanceY = Mathf.Abs(target.position.y - transform.position.y);

            return distanceX <= attackRangeX &&
                   distanceY <= attackRangeY;
        }

        // 공격 시작 시도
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

            attackStartedTime = Time.time;
            nextAttackTime = Time.time + attackCooldown;

            // 이동 중단
            movement?.Stop();

            // 플레이어 방향 바라보기
            movement?.FaceTowards(target.position);

            // 이동 애니메이션 제어 잠금
            movement?.SetAnimationLocked(true);

            // 공격 애니메이션
            animationController.PlayAttack();

            Debug.Log($"{name} : 공격 시작!");

            return true;
        }

        // Animation Event에서 호출
        public void ApplyAttackHit()
        {
            if (!isAttacking || hasAppliedDamage)
                return;

            if (attackPoint == null)
            {
                Debug.LogWarning("AttackPoint가 연결되지 않았습니다.", this);
                return;
            }

            float facing = movement != null
                ? movement.FacingDirection
                : 1f;

            // 바라보는 방향에 따라 공격 판정 위치 변경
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

                damageable.TakeDamage(attackDamage, gameObject);

                hasAppliedDamage = true;

                Debug.Log($"{name} : 플레이어에게 {attackDamage} 피해!");

                return;
            }

            Debug.Log($"{name} : 공격 빗나감!");
        }

        // 콜라이더의 부모까지 올라가며 IDamageable 검색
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

        // Animation Event에서 호출
        public void OnAttackAnimationFinished()
        {
            FinishAttack();
        }

        private void FinishAttack()
        {
            if (!isAttacking)
                return;

            isAttacking = false;

            movement?.SetAnimationLocked(false);

            Debug.Log($"{name} : 공격 종료");

            brain?.NotifyAttackFinished();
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

            Gizmos.color = Color.red;

            Gizmos.DrawWireCube(center, hitboxSize);
        }
    }
}

using UnityEngine;

namespace GameFramework.Enemy
{
    public class EnemyAnimationEventRelay : MonoBehaviour
    {
        [SerializeField] private EnemyCombat combat;

        private void Awake()
        {
            if (combat == null)
                combat = GetComponentInParent<EnemyCombat>();

            if (combat == null)
            {
                Debug.LogError(
                    "EnemyCombat을 찾을 수 없습니다.",
                    this
                );
            }
        }

        // 공격이 적중하는 프레임
        public void AttackHit()
        {
            combat?.ApplyAttackHit();
        }

        // 공격 애니메이션이 끝나는 프레임
        public void AttackFinished()
        {
            combat?.OnAttackAnimationFinished();
        }
    }
}
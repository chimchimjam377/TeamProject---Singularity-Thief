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

       
    }
}
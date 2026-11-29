using UnityEngine;

namespace GameFramework.Enemy
{
    public enum EnemyBrainState
    {
        Patrol,
        Chase,
        Attack,
        Investigate
    }

    [RequireComponent(typeof(GroundEnemyMovement))]
    public class EnemyBrain : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GroundEnemyMovement movement;
        [SerializeField] private GroundEnemyPatrol patrol;
        [SerializeField] private EnemyCombat combat;

        [Header("Chase Settings")]
        [SerializeField] private float chaseMemoryDuration = 8f;
        [SerializeField] private float targetRefreshDistance = 0.15f;

        [Tooltip("최근에 시각적으로 발견한 것으로 인정할 시간")]
        [SerializeField] private float visualContactGrace = 0.3f;

        [Header("Investigation Settings")]
        [SerializeField] private float investigateDuration = 3f;

        public EnemyBrainState CurrentState { get; private set; }
            = EnemyBrainState.Patrol;

        public Vector2 LastKnownPosition { get; private set; }

        private Transform currentTarget;

        private float lastSeenTime;
        private float lastCommandedX;

        private bool hasCommandedPosition;
        private bool reachedInvestigationPoint;

        private float investigateTimer;

        private void Awake()
        {
            if (movement == null)
                movement = GetComponent<GroundEnemyMovement>();

            if (patrol == null)
                patrol = GetComponent<GroundEnemyPatrol>();

            if (combat == null)
                combat = GetComponent<EnemyCombat>();
        }

        private void Update()
        {
            switch (CurrentState)
            {
                case EnemyBrainState.Patrol:
                    break;

                case EnemyBrainState.Chase:
                    UpdateChase();
                    break;

                case EnemyBrainState.Attack:
                    // 공격 종료는 애니메이션 이벤트에서 처리
                    break;

                case EnemyBrainState.Investigate:
                    UpdateInvestigate();
                    break;
            }
        }

        // EnemyVision에서 호출
        public void ReportVisualTarget(Transform target)
        {
            if (target == null)
                return;

            if (CurrentState == EnemyBrainState.Patrol ||
                CurrentState == EnemyBrainState.Investigate)
            {
                patrol?.PausePatrol();

                CurrentState = EnemyBrainState.Chase;

                hasCommandedPosition = false;

                Debug.Log($"{name} : 플레이어 발견!");
            }

            currentTarget = target;

            LastKnownPosition = target.position;

            lastSeenTime = Time.time;

            // 공격 중에는 이동 명령을 다시 내리지 않는다.
            if (CurrentState != EnemyBrainState.Attack)
            {
                CommandMoveTo(LastKnownPosition);
            }
        }

        // 추적
        private void UpdateChase()
        {
            // 추적 기억 시간이 끝나면 수색 시작
            if (Time.time - lastSeenTime >= chaseMemoryDuration)
            {
                StartInvestigation();
                return;
            }

            bool hasRecentVisualContact =
                currentTarget != null &&
                Time.time - lastSeenTime <= visualContactGrace;

            // 플레이어를 현재 시야에서 확인하고 공격 거리라면
            if (hasRecentVisualContact &&
                combat != null &&
                combat.IsTargetInAttackRange(currentTarget))
            {
                movement.Stop();

                movement.FaceTowards(currentTarget.position);

                if (combat.TryStartAttack(currentTarget))
                {
                    CurrentState = EnemyBrainState.Attack;
                }

                return;
            }

            // 마지막으로 발견한 위치를 향해 추적
            CommandMoveTo(LastKnownPosition);
        }

        private void CommandMoveTo(Vector2 destination)
        {
            float distance =
                Mathf.Abs(destination.x - lastCommandedX);

            if (!hasCommandedPosition ||
                distance >= targetRefreshDistance)
            {
                movement.MoveTo(destination);

                lastCommandedX = destination.x;
                hasCommandedPosition = true;
            }
        }

        // 공격이 끝나면 호출
        public void NotifyAttackFinished()
        {
            if (CurrentState != EnemyBrainState.Attack)
                return;

            if (Time.time - lastSeenTime >= chaseMemoryDuration)
            {
                StartInvestigation();
                return;
            }

            CurrentState = EnemyBrainState.Chase;

            hasCommandedPosition = false;
        }

        // 수색 시작
        private void StartInvestigation()
        {
            CurrentState = EnemyBrainState.Investigate;

            currentTarget = null;

            reachedInvestigationPoint = false;

            investigateTimer = investigateDuration;

            hasCommandedPosition = false;

            movement.SetAnimationLocked(false);

            movement.MoveTo(LastKnownPosition);

            Debug.Log($"{name} : 마지막 위치 수색");
        }

        // 수색
        private void UpdateInvestigate()
        {
            if (!reachedInvestigationPoint)
            {
                if (!movement.HasDestination)
                {
                    reachedInvestigationPoint = true;

                    movement.Stop();

                    Debug.Log($"{name} : 주변 수색 중");
                }

                return;
            }

            investigateTimer -= Time.deltaTime;

            if (investigateTimer <= 0f)
            {
                ReturnToPatrol();
            }
        }

        private void ReturnToPatrol()
        {
            CurrentState = EnemyBrainState.Patrol;

            currentTarget = null;

            hasCommandedPosition = false;

            movement.Stop();

            patrol?.ResumePatrol();

            Debug.Log($"{name} : 순찰 복귀");
        }
    }
}
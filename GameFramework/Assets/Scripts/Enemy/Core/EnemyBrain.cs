using UnityEngine;

namespace GameFramework.Enemy
{
    public enum EnemyBrainState
    {
        Patrol,
        Chase,
        Attack,
        Investigate,
        Hit,
        Flee,
        Dead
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


        [Header("Personality")]
        [SerializeField] private EnemyPersonality personality;

        private EnemyBrainState stateBeforeHit;

        private float chaseMemoryMultiplier = 1f;


        private float fleeEndTime;
        private float fleeDistance;
        private float fleeSpeedMultiplier;
        private Transform fleeTarget;

        public Transform CurrentTarget => currentTarget;

        // 성격 배율을 반영한 실제 추적 기억 시간
        private float GetEffectiveMemory()
        {
            return chaseMemoryDuration * chaseMemoryMultiplier;
        }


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
            if (personality == null)
                personality = GetComponent<EnemyPersonality>();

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

                case EnemyBrainState.Hit:
                    break;

                case EnemyBrainState.Flee:
                    UpdateFlee();
                    break;

                case EnemyBrainState.Dead:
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

                personality?.OnPlayerSpotted(target);

                Debug.Log($"{name} : 플레이어 발견!");
            }

            currentTarget = target;

            LastKnownPosition = target.position;

            lastSeenTime = Time.time;

            // 공격 중에는 이동 명령을 다시 내리지 않는다.
            if (CurrentState != EnemyBrainState.Attack &&
             CurrentState != EnemyBrainState.Hit &&
             CurrentState != EnemyBrainState.Flee &&
             CurrentState != EnemyBrainState.Dead)
            {
                CommandMoveTo(LastKnownPosition);
            }
        }

        // 추적
        private void UpdateChase()
        {
            float effectiveMemory = GetEffectiveMemory();

            // 추적 기억 시간이 끝나면 수색 시작
            if (Time.time - lastSeenTime >= effectiveMemory)
            {
                StartInvestigation();
                return;
            }

            bool hasRecentVisualContact =
                currentTarget != null &&
                Time.time - lastSeenTime <= visualContactGrace;

            // 플레이어를 발견했고 공격 거리라면 공격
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

            // 마지막으로 기억한 위치를 향해 추적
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

            float effectiveMemory = GetEffectiveMemory();

            // 추적 기억 시간이 끝났다면 수색 시작
            if (Time.time - lastSeenTime >= effectiveMemory)
            {
                StartInvestigation();
                return;
            }

            // 아직 추적할 시간이 남았다면 추적 복귀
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


        // 플레이어에게 공격받았을 때
        public void NotifyDamaged(GameObject attacker)
        {
            if (CurrentState == EnemyBrainState.Dead)
                return;

            if (CurrentState != EnemyBrainState.Hit)
            {
                stateBeforeHit = CurrentState;

                if (stateBeforeHit == EnemyBrainState.Attack)
                    stateBeforeHit = EnemyBrainState.Chase;
            }

            if (attacker != null)
            {
                Transform attackerRoot = attacker.transform.root;

                currentTarget = attackerRoot;
                LastKnownPosition = attackerRoot.position;
                lastSeenTime = Time.time;

                // 공격자를 발견했으므로 추적할 수 있도록 전환
                if (stateBeforeHit == EnemyBrainState.Patrol ||
                    stateBeforeHit == EnemyBrainState.Investigate)
                {
                    stateBeforeHit = EnemyBrainState.Chase;
                }
            }

            CurrentState = EnemyBrainState.Hit;

            movement.Stop();
            movement.SetAnimationLocked(true);

            hasCommandedPosition = false;
        }


        // 피격 경직 종료
        public void NotifyHitFinished()
        {
            if (CurrentState != EnemyBrainState.Hit)
                return;

            movement.SetAnimationLocked(false);

            if (stateBeforeHit == EnemyBrainState.Patrol &&
                currentTarget == null)
            {
                CurrentState = EnemyBrainState.Patrol;
                patrol?.ResumePatrol();
                return;
            }

            if (stateBeforeHit == EnemyBrainState.Investigate &&
                currentTarget == null)
            {
                CurrentState = EnemyBrainState.Investigate;
                hasCommandedPosition = false;
                movement.MoveTo(LastKnownPosition);
                return;
            }

            if (stateBeforeHit == EnemyBrainState.Flee)
            {
                CurrentState = EnemyBrainState.Flee;
                movement.SetTemporarySpeedMultiplier(fleeSpeedMultiplier);
                return;
            }

            CurrentState = EnemyBrainState.Chase;

            hasCommandedPosition = false;

            CommandMoveTo(LastKnownPosition);
        }


        // 사망
        public void NotifyDeath()
        {
            CurrentState = EnemyBrainState.Dead;

            currentTarget = null;

            movement.Stop();
            movement.SetAnimationLocked(true);

            patrol?.PausePatrol();
        }


        // 동료에게 경보를 받았을 때
        public bool ReceiveAllyAlert(Transform target)
        {
            if (target == null)
                return false;

            if (CurrentState == EnemyBrainState.Dead ||
                CurrentState == EnemyBrainState.Flee ||
                CurrentState == EnemyBrainState.Hit)
            {
                return false;
            }

            if (CurrentState != EnemyBrainState.Patrol &&
                CurrentState != EnemyBrainState.Investigate)
            {
                return false;
            }

            patrol?.PausePatrol();

            CurrentState = EnemyBrainState.Chase;

            currentTarget = target;
            LastKnownPosition = target.position;
            lastSeenTime = Time.time;

            hasCommandedPosition = false;

            CommandMoveTo(LastKnownPosition);

            Debug.Log($"{name} : 동료의 경보를 받고 추적 시작!");

            return true;
        }


        // 광전사 추적 기억 배율
        public void SetChaseMemoryMultiplier(float multiplier)
        {
            chaseMemoryMultiplier = Mathf.Max(1f, multiplier);
        }


        // 도주 시작
        public void StartFlee(
            Transform threat,
            float distance,
            float duration,
            float speedMultiplier)
        {
            if (CurrentState == EnemyBrainState.Dead ||
                CurrentState == EnemyBrainState.Flee ||
                CurrentState == EnemyBrainState.Hit)
            {
                return;
            }

            patrol?.PausePatrol();

            currentTarget = threat;
            fleeTarget = threat;

            fleeDistance = distance;
            fleeSpeedMultiplier = speedMultiplier;

            fleeEndTime = Time.time + duration;

            CurrentState = EnemyBrainState.Flee;

            movement.SetAnimationLocked(false);
            movement.SetTemporarySpeedMultiplier(speedMultiplier);

            MoveAwayFromThreat();

            Debug.Log($"{name} : 도주 시작!");
        }


        // 위협으로부터 멀어지는 이동
        private void MoveAwayFromThreat()
        {
            float direction;

            if (fleeTarget != null)
            {
                float difference =
                    transform.position.x - fleeTarget.position.x;

                direction = Mathf.Abs(difference) > 0.05f
                    ? Mathf.Sign(difference)
                    : -movement.FacingDirection;
            }
            else
            {
                direction = -movement.FacingDirection;
            }

            Vector2 destination = transform.position;

            destination.x += direction * fleeDistance;

            movement.MoveTo(destination);
        }


        // 도주 진행
        private void UpdateFlee()
        {
            if (Time.time >= fleeEndTime)
            {
                movement.Stop();
                movement.SetTemporarySpeedMultiplier(1f);

                CurrentState = EnemyBrainState.Patrol;

                currentTarget = null;
                fleeTarget = null;

                hasCommandedPosition = false;

                patrol?.ResumePatrol();

                Debug.Log($"{name} : 도주 종료, 순찰 복귀");

                return;
            }

            // 현재 목적지에 도착하면 더 멀리 이동
            if (!movement.HasDestination)
            {
                MoveAwayFromThreat();
            }
        }

        
    }
}
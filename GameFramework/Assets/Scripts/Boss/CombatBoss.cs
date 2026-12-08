
using System.Collections;
using UnityEngine;

namespace CombatBoss
{
    public class CombatBossAI : MonoBehaviour
    {
        public enum BossState
        {
            Dormant,
            Hidden,
            Searching,
            SelectingSpawnPoint,
            Relocating,
            Appearing,
            Analyzing,
            PreparingAttack,
            Attacking,
            Disappearing,
            Dead
        }

        [Header("References")]
        [SerializeField] private GameObject visualRoot;

        [Tooltip("숨었을 때 비활성화할 보스의 피격 판정 콜라이더만 연결")]
        [SerializeField] private Collider2D[] bossHurtboxes;

        [Header("Attack001 Bomb")]
        [SerializeField] private BossBomb attackBombPrefab;
        [SerializeField] private Transform attackBombSpawnPoint;



        [Header("Attack001")]
        [SerializeField, Min(0f)]
        private float attack001BombSpawnDelay = 0.65f;

        [Header("Attack002")]
        [SerializeField, Min(0f)]
        private float attack002BombSpawnDelay = 0.85f;


        [SerializeField] private float bombMinRise = 3.5f;
        [SerializeField] private float bombGravity = 16f;

        private bool attackBombSpawned;

        [SerializeField] private PlayerStats player;
        [SerializeField] private Rigidbody2D bossBody;

        [SerializeField]
        private CombatBossPositionSelector positionSelector;

        [SerializeField]
        private CombatBossPlayerAnalyzer playerAnalyzer;

        [SerializeField]
        private Animator animator;

        [Header("Teleport Effects")]
        [SerializeField] private GameObject disappearEffectPrefab;
        [SerializeField] private GameObject appearEffectPrefab;

        [SerializeField] private float effectLifetime = 2f;

        [Header("Facing Direction")]
        [SerializeField] private bool artworkFacesRight = true;

        [Header("Animation States")]
        [SerializeField] private string idleAnimation = "Idle";
        [SerializeField] private string walkAnimation = "Walk";

        [SerializeField] private string groundedReadyAnimation = "ready001";
        [SerializeField] private string airborneReadyAnimation = "ready002";

        [SerializeField] private string closeAttackAnimation = "Attack001";
        [SerializeField] private string farAttackAnimation = "Attack002";
        [SerializeField] private string airborneAttackAnimation = "Attack003";

        [SerializeField] private string hitAnimation = "Hit";
        [SerializeField] private string deadAnimation = "Dead";

        [Header("Pattern Test")]
        [SerializeField] private float closeRangeThreshold = 3f;

        private string selectedReadyAnimation;
        private string selectedAttackAnimation;

        [Header("State Durations")]
        [SerializeField] private float hiddenDuration = 1.5f;
        [SerializeField] private float searchingDuration = 0.3f;
        [SerializeField] private float relocatingDuration = 0.2f;
        [SerializeField] private float appearingDuration = 0.5f;
        [SerializeField] private float analyzingDuration = 0.3f;
        [SerializeField] private float telegraphDuration = 1f;
        [SerializeField] private float attackDuration = 1.5f;
        [SerializeField] private float disappearingDuration = 0.4f;

        [Header("Debug")]
        [SerializeField] private BossState currentState;

        [SerializeField] private bool startOnPlay = true;

        public BossState CurrentState => currentState;

        public CombatBossPlayerInfo CurrentPlayerInfo { get; private set; }

        private Coroutine stateCoroutine;

        private bool hasStarted;

        private Vector3 searchedPlayerPosition;

        private Transform selectedSpawnPoint;

        private Vector3 selectedSpawnPosition;

        private void Awake()
        {
            if (positionSelector == null)
                positionSelector =
                    GetComponent<CombatBossPositionSelector>();

            if (playerAnalyzer == null)
                playerAnalyzer =
                    GetComponent<CombatBossPlayerAnalyzer>();

            if (animator == null && visualRoot != null)
                animator =
                    visualRoot.GetComponentInChildren<Animator>(true);

            if (bossBody == null)
                bossBody = GetComponent<Rigidbody2D>();
        }

        private void Start()
        {
            if (startOnPlay)
                StartBattle();
        }

        public void StartBattle()
        {
            if (hasStarted)
                return;

            hasStarted = true;

            ChangeState(BossState.Hidden);
        }

        private void ChangeState(BossState newState)
        {
            if (currentState == BossState.Dead)
                return;

            if (stateCoroutine != null)
                StopCoroutine(stateCoroutine);

            currentState = newState;

            Debug.Log(
                $"[Combat Boss] State Changed: {newState}",
                this
            );

            stateCoroutine = StartCoroutine(RunState(newState));
        }

        private IEnumerator RunState(BossState state)
        {
            switch (state)
            {
                // ----------------------------
                // Hidden
                // ----------------------------
                case BossState.Hidden:

                    SetBossVisible(false);

                    yield return new WaitForSeconds(hiddenDuration);

                    GoToNextState(BossState.Searching);

                    break;


                // ----------------------------
                // Searching
                // ----------------------------
                case BossState.Searching:

                    while (!TryFindPlayer())
                    {
                        yield return new WaitForSeconds(0.5f);
                    }

                    searchedPlayerPosition = player.transform.position;

                    Debug.Log(
                        $"[Combat Boss] Player Position: {searchedPlayerPosition}",
                        this
                    );

                    yield return new WaitForSeconds(searchingDuration);

                    GoToNextState(BossState.SelectingSpawnPoint);

                    break;


                // ----------------------------
                // Selecting Spawn Point
                // ----------------------------
                case BossState.SelectingSpawnPoint:

                    selectedSpawnPoint = null;

                    if (positionSelector != null &&
                        positionSelector.TrySelectNearest(
                            searchedPlayerPosition,
                            out selectedSpawnPoint))
                    {
                        selectedSpawnPosition =
                            selectedSpawnPoint.position;
                    }
                    else
                    {
                        Debug.LogWarning(
                            "[Combat Boss] Spawn selection failed.",
                            this
                        );

                        selectedSpawnPosition = transform.position;
                    }

                    GoToNextState(BossState.Relocating);

                    break;


                // ----------------------------
                // Relocating
                // ----------------------------
                case BossState.Relocating:

                    // 기존 위치에 퇴장 이펙트 생성
                    SpawnEffect(
                        disappearEffectPrefab,
                        transform.position
                    );

                    // 보스 외형과 피격 판정 숨기기
                    SetBossVisible(false);

                    // 선택 지점으로 이동
                    MoveBossTo(selectedSpawnPosition);

                    yield return new WaitForSeconds(relocatingDuration);

                    GoToNextState(BossState.Appearing);

                    break;


                // ----------------------------
                // Appearing
                // ----------------------------
                case BossState.Appearing:

                    // 플레이어를 바라보는 방향 결정
                    FacePlayer();

                    // 보스 등장
                    SetBossVisible(true);

                    PlayAnimation(idleAnimation);

                    SpawnEffect(
                        appearEffectPrefab,
                        transform.position
                    );

                    yield return new WaitForSeconds(appearingDuration);

                    GoToNextState(BossState.Analyzing);

                    break;


                // ----------------------------
                // Analyzing
                // ----------------------------
                case BossState.Analyzing:

                    if (!TryFindPlayer())
                    {
                        GoToNextState(BossState.Disappearing);
                        yield break;
                    }

                    if (playerAnalyzer != null &&
                        playerAnalyzer.TryAnalyze(
                            player,
                            transform,
                            out CombatBossPlayerInfo info))
                    {
                        CurrentPlayerInfo = info;

                        SelectTestAnimation(info);
                    }
                    else
                    {
                        Debug.LogWarning(
                            "[Combat Boss] Player analysis failed.",
                            this
                        );

                        selectedReadyAnimation = groundedReadyAnimation;
                        selectedAttackAnimation = closeAttackAnimation;
                    }

                    PlayAnimation(idleAnimation);

                    yield return new WaitForSeconds(analyzingDuration);

                    GoToNextState(BossState.PreparingAttack);

                    break;


                // ----------------------------
                // Preparing Attack
                // ----------------------------
                case BossState.PreparingAttack:

                    PlayAnimation(selectedReadyAnimation);

                    yield return new WaitForSeconds(telegraphDuration);

                    GoToNextState(BossState.Attacking);

                    break;


                // ----------------------------
                // Attacking
                // ----------------------------


                case BossState.Attacking:

                    attackBombSpawned = false;

                    PlayAnimation(selectedAttackAnimation);

                    float spawnDelay = -1f;

                    // Attack001
                    if (selectedAttackAnimation == closeAttackAnimation)
                    {
                        spawnDelay = attack001BombSpawnDelay;
                    }
                    // Attack002
                    else if (selectedAttackAnimation == farAttackAnimation)
                    {
                        spawnDelay = attack002BombSpawnDelay;
                    }

                    if (spawnDelay >= 0f)
                    {
                        spawnDelay = Mathf.Clamp(
                            spawnDelay,
                            0f,
                            attackDuration
                        );

                        // 폭탄 생성 시점까지 대기
                        yield return new WaitForSeconds(spawnDelay);

                        SpawnAttackBomb();

                        // 나머지 공격 시간 대기
                        yield return new WaitForSeconds(
                            Mathf.Max(0f, attackDuration - spawnDelay)
                        );
                    }
                    else
                    {
                        yield return new WaitForSeconds(attackDuration);
                    }

                    GoToNextState(BossState.Disappearing);

                    break;




                // ----------------------------
                // Disappearing
                // ----------------------------
                case BossState.Disappearing:

                    SpawnEffect(
                        disappearEffectPrefab,
                        transform.position
                    );

                    SetBossVisible(false);

                    yield return new WaitForSeconds(disappearingDuration);

                    GoToNextState(BossState.Hidden);

                    break;


                case BossState.Dead:

                    SetHurtboxesEnabled(false);

                    break;
            }
        }

        // 테스트용 공격 선택
        private void SelectTestAnimation(CombatBossPlayerInfo info)
        {
            if (info.IsAirborne)
            {
                selectedReadyAnimation = airborneReadyAnimation;
                selectedAttackAnimation = airborneAttackAnimation;
            }
            else if (info.HorizontalDistance <= closeRangeThreshold)
            {
                selectedReadyAnimation = groundedReadyAnimation;
                selectedAttackAnimation = closeAttackAnimation;
            }
            else
            {
                selectedReadyAnimation = groundedReadyAnimation;
                selectedAttackAnimation = farAttackAnimation;
            }

            Debug.Log(
                $"[Combat Boss] Selected Animation: " +
                $"{selectedReadyAnimation} -> {selectedAttackAnimation}",
                this
            );
        }

        private bool TryFindPlayer()
        {
            if (player == null ||
                player.IsDead ||
                !player.gameObject.activeInHierarchy)
            {
                player = PlayerStats.Instance;

                if (player == null)
                    player = FindFirstObjectByType<PlayerStats>();
            }

            return player != null &&
                   !player.IsDead &&
                   player.gameObject.activeInHierarchy;
        }

        // Animator 재생
        private void PlayAnimation(string stateName)
        {
            if (animator == null)
            {
                Debug.LogWarning(
                    "[Combat Boss] Animator is missing.",
                    this
                );

                return;
            }

            if (string.IsNullOrEmpty(stateName))
                return;

            animator.Play(stateName, 0, 0f);

            Debug.Log(
                $"[Combat Boss] Animation: {stateName}",
                this
            );
        }

        // 나중에 데미지 시스템에서 호출
        public void PlayHitAnimation()
        {
            if (currentState == BossState.Dead)
                return;

            PlayAnimation(hitAnimation);
        }

        private void MoveBossTo(Vector3 position)
        {
            if (bossBody != null)
            {
                bossBody.linearVelocity = Vector2.zero;
                bossBody.position = position;
            }
            else
            {
                transform.position = position;
            }
        }

        private void GoToNextState(BossState nextState)
        {
            stateCoroutine = null;

            ChangeState(nextState);
        }

        private void SetBossVisible(bool visible)
        {
            if (visualRoot != null)
                visualRoot.SetActive(visible);

            SetHurtboxesEnabled(visible);
        }

        private void SetHurtboxesEnabled(bool enabled)
        {
            if (bossHurtboxes == null)
                return;

            foreach (Collider2D col in bossHurtboxes)
            {
                if (col != null)
                    col.enabled = enabled;
            }
        }

        private void SpawnEffect(GameObject prefab, Vector3 position)
        {
            if (prefab == null)
                return;

            GameObject effect = Instantiate(
                prefab,
                position,
                Quaternion.identity
            );

            Destroy(effect, effectLifetime);
        }

        public void Die()
        {
            if (currentState == BossState.Dead)
                return;

            if (stateCoroutine != null)
            {
                StopCoroutine(stateCoroutine);
                stateCoroutine = null;
            }

            currentState = BossState.Dead;

            SetHurtboxesEnabled(false);

            PlayAnimation(deadAnimation);

            Debug.Log("[Combat Boss] Dead", this);
        }

        private void OnDisable()
        {
            if (stateCoroutine != null)
            {
                StopCoroutine(stateCoroutine);
                stateCoroutine = null;
            }
        }





        public void SpawnAttackBomb()
        {
            if (currentState != BossState.Attacking)
                return;

            // Attack001과 Attack002만 허용
            bool validAttack =
                selectedAttackAnimation == closeAttackAnimation ||
                selectedAttackAnimation == farAttackAnimation;

            if (!validAttack)
                return;

            if (attackBombSpawned)
                return;

            if (attackBombPrefab == null)
            {
                Debug.LogWarning("[Combat Boss] Bomb Prefab is missing!");
                return;
            }

            if (!TryFindPlayer())
                return;

            attackBombSpawned = true;

            Vector3 spawnPosition = attackBombSpawnPoint
                ? attackBombSpawnPoint.position
                : transform.position + Vector3.up;

            Vector3 targetPosition = player.transform.position;

            BossBomb bomb = Instantiate(
                attackBombPrefab,
                spawnPosition,
                Quaternion.identity
            );

            bomb.InitializeLaunch(
                false,
                player,
                targetPosition,
                bombMinRise,
                bombGravity
            );

            Debug.Log(
                $"[Combat Boss] Bomb Spawned! Attack: {selectedAttackAnimation}"
            );
        }



        private void FacePlayer()
        {
            if (!TryFindPlayer())
                return;

            if (visualRoot == null)
                return;

            float directionX =
                player.transform.position.x - transform.position.x;

            if (Mathf.Abs(directionX) < 0.01f)
                return;

            // 플레이어가 보스의 오른쪽에 있는가?
            bool playerOnRight = directionX > 0f;

            // 원본 스프라이트의 기본 방향과 비교
            bool shouldFlip = playerOnRight != artworkFacesRight;

            Vector3 scale = visualRoot.transform.localScale;

            // 기존 크기는 유지하고 X 방향만 변경
            scale.x = Mathf.Abs(scale.x) *
                      (shouldFlip ? -1f : 1f);

            visualRoot.transform.localScale = scale;

            Debug.Log(
                $"[Combat Boss] Facing: {(playerOnRight ? "Right" : "Left")}"
            );
        }


    }
}

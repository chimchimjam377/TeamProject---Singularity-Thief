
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

            SpecialLaserPreparing,
            SpecialLaserFiring,

            Appearing,
            Analyzing,
            PreparingAttack,
            Attacking,

            MeleePreparing,
            MeleeAttacking,

            Disappearing,
            Dead
        }


        [Header("References")]
        [SerializeField] private GameObject visualRoot;

        [Tooltip("숨었을 때 비활성화할 보스의 피격 판정 콜라이더만 연결")]
        [SerializeField] private Collider2D[] bossHurtboxes;


        [Header("Attack Bomb Settings")]
        [SerializeField] private BossBomb attackBombPrefab;
        [SerializeField] private Transform attackBombSpawnPoint;

        [SerializeField] private float bombMinRise = 3.5f;
        [SerializeField] private float bombGravity = 16f;

        [Header("Attack001 - Bomb Barrage")]
        [SerializeField, Min(1)] private int attack001BombCount = 3;
        [SerializeField, Min(0.01f)] private float attack001BombInterval = 0.25f;
        [SerializeField, Min(0f)] private float attack001BombSpread = 1.5f;
        [SerializeField, Min(0f)] private float attack001BombSpawnDelay = 0.65f;

        [Header("Attack002 - Heavy Bomb Barrage")]
        [SerializeField, Min(1)] private int attack002BombCount = 5;
        [SerializeField, Min(0.01f)] private float attack002BombInterval = 0.18f;
        [SerializeField, Min(0f)] private float attack002BombSpread = 4f;
        [SerializeField, Min(0f)] private float attack002BombSpawnDelay = 0.85f;
        private bool attackBombSpawned;


        [Header("Special Laser Cycle")]

        [SerializeField] private CombatBossFanLaser fanLaserPrefab;
        [SerializeField] private GameObject laserWarningEffectPrefab;

        [Tooltip("전투 시작 후 특수 공격이 발동하기까지의 시간")]
        [SerializeField, Min(1f)]
        private float specialLaserInterval = 30f;

        [Tooltip("레이저 발사 전 예고 시간")]
        [SerializeField, Min(0f)]
        private float specialLaserWarningDuration = 0.7f;

        [Tooltip("레이저 지속 시간")]
        [SerializeField, Min(0.1f)]
        private float specialLaserDuration = 3f;

        [Tooltip("부채꼴 전체 각도")]
        [SerializeField, Range(10f, 160f)]
        private float specialLaserAngle = 70f;

        [Tooltip("기억한 플레이어 위치를 지나 추가로 뻗는 거리")]
        [SerializeField, Min(0f)]
        private float specialLaserExtraRange = 2f;

        [SerializeField, Min(0)]
        private int specialLaserDamagePerTick = 5;

        [SerializeField, Min(0.01f)]
        private float specialLaserDamageInterval = 0.25f;

        [SerializeField]
        private Vector2 specialLaserOriginOffset = new Vector2(0f, 1f);

        private float nextSpecialLaserTime;
        private bool isSpecialLaserCycle;
        private CombatBossFanLaser activeFanLaser;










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



        [Header("Melee Follow-up")]

        [SerializeField] private string meleeReadyAnimation = "ready002";
        [SerializeField] private string meleeAttackAnimation = "Attack003";

        [SerializeField, Min(0f)]
        private float meleeReadyDuration = 0.45f;

        [SerializeField, Min(0f)]
        private float meleeAttackDuration = 0.8f;

        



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

        //보스 사망
        private Coroutine deathCoroutine;
        private bool deathReported;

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

            nextSpecialLaserTime =
                Time.time + specialLaserInterval;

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

                    // 등장 전 플레이어의 위치를 기억한다.
                    searchedPlayerPosition = player.transform.position;

                    // 특수 공격 시간이 도래했는지 확인한다.
                    isSpecialLaserCycle =
                        Time.time >= nextSpecialLaserTime;

                    Debug.Log(
                        $"[Combat Boss] Player Position: {searchedPlayerPosition}"
                    );

                    Debug.Log(
                        $"[Combat Boss] Special Laser: {isSpecialLaserCycle}"
                    );

                    yield return new WaitForSeconds(searchingDuration);

                    GoToNextState(BossState.SelectingSpawnPoint);

                    break;


                // ----------------------------
                // Selecting Spawn Point
                // ----------------------------
                case BossState.SelectingSpawnPoint:

                    selectedSpawnPoint = null;

                    bool foundSpawn = false;

                    if (positionSelector != null)
                    {
                        if (isSpecialLaserCycle)
                        {
                            // 특수 공격: 가장 먼 지점
                            foundSpawn = positionSelector.TrySelectFarthest(
                                searchedPlayerPosition,
                                out selectedSpawnPoint
                            );
                        }
                        else
                        {
                            // 일반 공격: 가장 가까운 지점
                            foundSpawn = positionSelector.TrySelectNearest(
                                searchedPlayerPosition,
                                out selectedSpawnPoint
                            );
                        }
                    }

                    if (foundSpawn)
                    {
                        selectedSpawnPosition = selectedSpawnPoint.position;
                    }
                    else
                    {
                        Debug.LogWarning(
                            "[Combat Boss] Spawn selection failed!"
                        );

                        selectedSpawnPosition = transform.position;
                    }

                    GoToNextState(BossState.Relocating);

                    break;


                // ----------------------------
                // Relocating
                // ----------------------------
                case BossState.Relocating:

                    SpawnEffect(
                        disappearEffectPrefab,
                        transform.position
                    );

                    SetBossVisible(false);

                    MoveBossTo(selectedSpawnPosition);

                    yield return new WaitForSeconds(relocatingDuration);

                    // 특수 공격 여부와 관계없이 일단 등장한다.
                    GoToNextState(BossState.Appearing);

                    break;


                // ----------------------------
                // Appearing
                // ----------------------------
                case BossState.Appearing:

                    // 특수 공격이면 저장된 플레이어 위치를 바라본다.
                    if (isSpecialLaserCycle)
                    {
                        FacePosition(searchedPlayerPosition);
                    }
                    else
                    {
                        FacePlayer();
                    }

                    SetBossVisible(true);

                    PlayAnimation(idleAnimation);

                    SpawnEffect(
                        appearEffectPrefab,
                        transform.position
                    );

                    yield return new WaitForSeconds(appearingDuration);

                    if (isSpecialLaserCycle)
                    {
                        GoToNextState(BossState.SpecialLaserPreparing);
                    }
                    else
                    {
                        GoToNextState(BossState.Analyzing);
                    }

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
                    {
                        PlayAnimation(selectedAttackAnimation);

                        int bombCount = 0;
                        float bombInterval = 0f;
                        float bombSpread = 0f;
                        float spawnDelay = 0f;

                        // Attack001
                        if (selectedAttackAnimation == closeAttackAnimation)
                        {
                            bombCount = attack001BombCount;
                            bombInterval = attack001BombInterval;
                            bombSpread = attack001BombSpread;
                            spawnDelay = attack001BombSpawnDelay;
                        }
                        // Attack002
                        else if (selectedAttackAnimation == farAttackAnimation)
                        {
                            bombCount = attack002BombCount;
                            bombInterval = attack002BombInterval;
                            bombSpread = attack002BombSpread;
                            spawnDelay = attack002BombSpawnDelay;
                        }

                        if (bombCount > 0)
                        {
                            spawnDelay = Mathf.Max(0f, spawnDelay);
                            bombCount = Mathf.Max(1, bombCount);

                            // 첫 번째 폭탄 발사 전 대기
                            yield return new WaitForSeconds(spawnDelay);

                            // 폭탄 연속 발사
                            yield return StartCoroutine(
                                SpawnAttackBombVolley(
                                    bombCount,
                                    bombInterval,
                                    bombSpread
                                )
                            );

                            // 공격 최소 지속시간 유지
                            float volleyDuration =
                                spawnDelay +
                                (bombCount - 1) * Mathf.Max(0.01f, bombInterval);

                            float remainingTime = attackDuration - volleyDuration;

                            if (remainingTime > 0f)
                                yield return new WaitForSeconds(remainingTime);
                        }
                        else
                        {
                            yield return new WaitForSeconds(attackDuration);
                        }

                        GoToNextState(BossState.Disappearing);

                        break;
                    }



                case BossState.SpecialLaserPreparing:

                    SetBossVisible(true);

                    PlayAnimation(idleAnimation);

                    Vector3 warningPosition =
                        transform.position +
                        (Vector3)specialLaserOriginOffset;

                    SpawnEffect(
                        laserWarningEffectPrefab,
                        warningPosition
                    );

                    Debug.Log("[Combat Boss] Laser Warning!");

                    yield return new WaitForSeconds(
                        specialLaserWarningDuration
                    );

                    GoToNextState(BossState.SpecialLaserFiring);

                    break;


                // --------------------------------
                // 실제 레이저 발사
                // --------------------------------
                case BossState.SpecialLaserFiring:

                    // 레이저 발사 중에도 보스는 계속 보인다.
                    SetBossVisible(true);

                    PlayAnimation(idleAnimation);

                    Vector3 laserOrigin =
                        transform.position +
                        (Vector3)specialLaserOriginOffset;

                    // 숨기기 전에 저장했던 플레이어 위치를 사용한다.
                    Vector2 laserDirection =
                        (searchedPlayerPosition - laserOrigin).normalized;

                    if (laserDirection.sqrMagnitude < 0.001f)
                    {
                        laserDirection = Vector2.right;
                    }

                    float targetDistance = Vector2.Distance(
                        laserOrigin,
                        searchedPlayerPosition
                    );

                    float laserRange =
                        targetDistance + specialLaserExtraRange;

                    if (fanLaserPrefab != null)
                    {
                        GameObject laserObject = Instantiate(
                            fanLaserPrefab.gameObject,
                            laserOrigin,
                            Quaternion.identity
                        );

                        activeFanLaser =
                            laserObject.GetComponent<CombatBossFanLaser>();

                        if (activeFanLaser != null)
                        {
                            activeFanLaser.Initialize(
                                player,
                                laserOrigin,
                                laserDirection,
                                laserRange,
                                specialLaserAngle,
                                specialLaserDuration,
                                specialLaserDamagePerTick,
                                specialLaserDamageInterval,
                                gameObject
                            );
                        }
                        else
                        {
                            Debug.LogError(
                                "[Combat Boss] Fan Laser component missing!"
                            );

                            Destroy(laserObject);
                        }
                    }

                    Debug.Log("[Combat Boss] Special Laser Fired!");

                    yield return new WaitForSeconds(
                        specialLaserDuration
                    );

                    if (activeFanLaser != null)
                    {
                        activeFanLaser.StopLaser();
                        activeFanLaser = null;
                    }

                    nextSpecialLaserTime =
                        Time.time + specialLaserInterval;

                    isSpecialLaserCycle = false;

                    GoToNextState(BossState.Analyzing);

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

            // 피격 판정 비활성화
            SetHurtboxesEnabled(false);

            // 사망 애니메이션 재생
            PlayAnimation(deadAnimation);

            Debug.Log("[Combat Boss] Dead", this);

            // 사망 애니메이션 종료 대기
            deathCoroutine = StartCoroutine(
                WaitForDeathAnimation()
            );
        }


        private IEnumerator WaitForDeathAnimation()
        {
            if (animator == null)
            {
                Debug.LogError("[Combat Boss] Animator is missing!");

                NotifyRunManager();
                yield break;
            }

            // 사망 상태가 Animator에 반영될 때까지 대기
            float elapsed = 0f;
            float timeout = 2f;

            bool foundDeathState = false;

            while (elapsed < timeout)
            {
                AnimatorStateInfo stateInfo =
                    animator.GetCurrentAnimatorStateInfo(0);

                if (stateInfo.IsName(deadAnimation))
                {
                    foundDeathState = true;
                    break;
                }

                elapsed += Time.deltaTime;

                yield return null;
            }

            // 사망 상태를 찾지 못한 경우
            if (!foundDeathState)
            {
                Debug.LogError(
                    $"[Combat Boss] Death Animation State를 찾을 수 없습니다: {deadAnimation}"
                );

                NotifyRunManager();
                yield break;
            }

            Debug.Log("[Combat Boss] Death Animation Playing");

            // 사망 애니메이션이 끝날 때까지 대기
            while (true)
            {
                AnimatorStateInfo stateInfo =
                    animator.GetCurrentAnimatorStateInfo(0);

                if (!stateInfo.IsName(deadAnimation))
                {
                    Debug.LogWarning(
                        "[Combat Boss] Death Animation State가 종료되었습니다."
                    );

                    break;
                }

                if (stateInfo.normalizedTime >= 1f)
                    break;

                yield return null;
            }

            Debug.Log("[Combat Boss] Death Animation Finished!");

            NotifyRunManager();
        }

        private void NotifyRunManager()
        {
            if (deathReported)
                return;

            deathReported = true;

            if (RunManager.Instance == null)
            {
                Debug.LogError("[Combat Boss] RunManager가 없습니다!");
                return;
            }

            Debug.Log("[Combat Boss] Boss Defeated!");

            RunManager.Instance.OnBossDefeated();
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
            if (!TryFindPlayer() || visualRoot == null)
                return;

            float directionX =
                player.transform.position.x - transform.position.x;

            if (Mathf.Abs(directionX) < 0.01f)
                return;

            bool playerOnRight = directionX > 0f;
            bool shouldFlip = playerOnRight != artworkFacesRight;

            Vector3 scale = visualRoot.transform.localScale;

            scale.x = Mathf.Abs(scale.x) *
                      (shouldFlip ? -1f : 1f);

            visualRoot.transform.localScale = scale;
        }


        private void FacePosition(Vector3 targetPosition)
        {
            if (visualRoot == null)
                return;

            float directionX =
                targetPosition.x - transform.position.x;

            if (Mathf.Abs(directionX) < 0.01f)
                return;

            bool targetOnRight = directionX > 0f;

            bool shouldFlip =
                targetOnRight != artworkFacesRight;

            Vector3 scale = visualRoot.transform.localScale;

            scale.x = Mathf.Abs(scale.x) *
                (shouldFlip ? -1f : 1f);

            visualRoot.transform.localScale = scale;
        }



        private IEnumerator SpawnAttackBombVolley(
            int count,
            float interval,
            float spread)
        {
            if (!TryFindPlayer())
                yield break;

            if (attackBombPrefab == null)
            {
                Debug.LogWarning("[Combat Boss] Bomb Prefab is missing!");
                yield break;
            }

            // 공격 시작 시점의 플레이어 위치를 기억한다.
            // 모든 폭탄이 계속 플레이어를 추적하지 않도록 한다.
            Vector3 targetCenter = player.transform.position;

            float startOffset = -spread * 0.5f;

            for (int i = 0; i < count; i++)
            {
                if (currentState != BossState.Attacking)
                    yield break;

                // 폭탄마다 다른 착지 지점 지정
                float offsetX = count == 1
                    ? 0f
                    : startOffset + spread * i / (count - 1f);

                Vector3 targetPosition = targetCenter
                    + Vector3.right * offsetX;

                Vector3 spawnPosition = attackBombSpawnPoint
                    ? attackBombSpawnPoint.position
                    : transform.position + Vector3.up;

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
                    $"[Combat Boss] Bomb Volley {i + 1}/{count} " +
                    $"Target X: {targetPosition.x:F2}"
                );

                // 다음 폭탄까지 대기
                if (i < count - 1)
                {
                    yield return new WaitForSeconds(
                        Mathf.Max(0.01f, interval)
                    );
                }
            }
        }




    }
}

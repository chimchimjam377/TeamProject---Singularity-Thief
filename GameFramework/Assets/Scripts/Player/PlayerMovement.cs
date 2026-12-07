using UnityEngine;
using System.Collections;

[System.Serializable]
public class GroundSoundSettings
{
    public string groundTag;

    [Header("Footstep")]
    public AudioClip[] footstepClips;

    [Header("Landing")]
    public AudioClip landingClip;
}


public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private WallDetector wallDetector;
    [SerializeField] private Transform visual;
    [SerializeField] private Animator animator; // 애니메이터 추가

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 7f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 14f;
    [SerializeField] private int maxJumpCount = 2;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.1f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Wall Climb")]
    [SerializeField] private float wallClimbSpeed = 4f;

    [Header("State")]
    [SerializeField] private PlayerState playerState;

    [Header("Effects")]
    [SerializeField] private Animator smokeAnimator;
    [SerializeField] private float effectLifetime = 1f;

    [Header("Sound Effects")]
    [SerializeField] private AudioSource audioSource;

    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip landingSound;

    [SerializeField] private AudioClip defaultFootstepSound;

    [SerializeField] private float footstepInterval = 0.35f;

    private float footstepTimer;
    private Collider2D currentGround;

    [SerializeField] private GroundSoundSettings[] groundSounds;


    private float moveInput;
    private float verticalInput;

    private int jumpCount;

    private bool isGrounded;

    private bool previousGrounded;
    private bool groundCheckInitialized;

    // 공격 전용 이동이 일반 이동을 제어 중인지 여부
    private bool attackMovementActive;
    private bool isWallClimbing;

    // 현재 붙어 있는 벽
    // -1 = 왼쪽
    // +1 = 오른쪽
    private int currentWallDirection;

    private float defaultGravityScale;

    private string currentAnimState; // 현재 재생 중인 애니메이션

    public bool IsGrounded => isGrounded;
    public bool IsWallClimbing => isWallClimbing;

    //게임오버 용 코루틴
    private Coroutine animationEndRoutine;

    public void SetAttackMovementActive(bool active)
    {
        attackMovementActive = active;
    }


    // =========================================================
    // Awake
    // =========================================================

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (wallDetector == null)
            wallDetector = GetComponent<WallDetector>();

        if (playerState == null)
            playerState = GetComponent<PlayerState>();

        // Visual 자동 찾기
        if (visual == null)
            visual = transform.Find("Visual");

        // 애니메이터가 비어있으면 Visual에서 가져옴
        if (animator == null && visual != null)
            animator = visual.GetComponent<Animator>();

        defaultGravityScale = rb.gravityScale;

        if (smokeAnimator == null && visual != null)
        {
            Transform smoke = visual.Find("Smoke");

            if (smoke != null)
                smokeAnimator = smoke.GetComponent<Animator>();
        }

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

    }


    // =========================================================
    // Update
    // =========================================================

    private void Update()
    {
        if (playerState != null &&
        (playerState.Is(PlayerStateType.Hit) ||
         playerState.Is(PlayerStateType.Dead)))
        {
            return;
        }

        ReadInput();

        CheckGround();
        HandleWallClimbState();
        HandleJump();

        UpdateAnimations(); // 애니메이션 상태 업데이트 호출

        UpdateFootsteps(); // 발소리 업데이트
    }


    // =========================================================
    // FixedUpdate
    // =========================================================

    private void FixedUpdate()
    {

        if (playerState != null &&
        (playerState.Is(PlayerStateType.Hit) ||
         playerState.Is(PlayerStateType.Dead)))
        {
            return;
        }
        HandleMovement();
        HandleWallClimb();
    }


    // =========================================================
    // Input
    // =========================================================

    private void ReadInput()
    {
        moveInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");
    }


    // =========================================================
    // Ground
    // =========================================================

    private void CheckGround()
    {
        // Layer를 통해 바닥 감지
        currentGround = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer
        );

        isGrounded = currentGround != null;

        // 공중 -> 지상으로 변경된 순간
        if (groundCheckInitialized &&
            !previousGrounded && isGrounded)
        {
            PlayLandingSound();
            PlayEffect("Down");
        }

        previousGrounded = isGrounded;
        groundCheckInitialized = true;

        if (isGrounded)
        {
            jumpCount = 0;
        }
    }


    // =========================================================
    // Movement
    // =========================================================

    private void HandleMovement()
    {
        // 닷지 중에는 일반 이동이 PlayerDodge가 담당한다.
        if (playerState.Is(PlayerStateType.Dodge) ||
            attackMovementActive)
        {
            return;
        }


        // =====================================================
        // 플레이어 방향 전환
        // =====================================================

        if (moveInput > 0)
        {
            // 오른쪽
            visual.localScale = new Vector3(
                1f,
                1f,
                1f
            );
        }
        else if (moveInput < 0)
        {
            // 왼쪽
            visual.localScale = new Vector3(
                -1f,
                1f,
                1f
            );
        }


        // =====================================================
        // Wall Climb
        // =====================================================

        if (isWallClimbing)
        {
            // 벽에 붙어 있는 동안 좌우 이동 정지
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );

            return;
        }


        // =====================================================
        // 일반 이동
        // =====================================================

        rb.linearVelocity = new Vector2(
            moveInput * moveSpeed,
            rb.linearVelocity.y
        );
    }


    // =========================================================
    // Jump
    // =========================================================

    private void HandleJump()
    {
        if (playerState.Is(PlayerStateType.Dodge))
            return;

        if (!Input.GetKeyDown(KeyCode.Space))
            return;


        // =====================================================
        // 벽타기 중 점프
        // =====================================================

        if (isWallClimbing)
        {
            StopWallClimb();

            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpForce
            );

            PlayJumpSound();

            // 공중에서 다시 더블 점프할 수 있도록
            jumpCount = 0;

            return;
        }


        // =====================================================
        // 더블 점프 횟수 초과
        // =====================================================

        if (jumpCount >= maxJumpCount)
            return;


        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            jumpForce
        );

        jumpCount++;


        PlayJumpSound();
        PlayEffect("Up");

    }


    // =========================================================
    // Wall Climb State
    // =========================================================

    private void HandleWallClimbState()
    {
        // =====================================================
        // 이미 벽타기 중
        // =====================================================

        if (isWallClimbing)
        {
            // 공격 중에는 새로운 벽타기 상태로 진입하지 않는다.
            if (playerState != null &&
                playerState.Is(PlayerStateType.Attack))
            {
                return;
            }

            // 현재 붙어 있는 벽이 사라짐
            if (!wallDetector.HasWallOnDirection(currentWallDirection))
            {
                StopWallClimb();
                return;
            }


            // 벽에서 반대쪽으로 입력하면 벽에서 떨어짐
            if (moveInput * currentWallDirection < -0.1f)
            {
                StopWallClimb();
                return;
            }

            return;
        }


        // =====================================================
        // 벽타기 시작
        // =====================================================

        int wallDirection =
            wallDetector.GetWallDirection(moveInput);

        if (wallDirection == 0)
            return;


        // 지상에서는 W/S 입력으로 벽타기 시작
        if (isGrounded)
        {
            if (verticalInput <= 0.1f)
                return;
        }


        // 공중이면 자동으로 벽에 붙음
        StartWallClimb(wallDirection);
    }


    // =========================================================
    // Start Wall Climb
    // =========================================================

    private void StartWallClimb(int wallDirection)
    {
        isWallClimbing = true;

        currentWallDirection =
            wallDetector.GetWallDirection(moveInput);

        rb.gravityScale = 0f;

        rb.linearVelocity = Vector2.zero;

        playerState.SetState(PlayerStateType.WallClimb);
    }


    // =========================================================
    // Stop Wall Climb
    // =========================================================

    private void StopWallClimb()
    {
        isWallClimbing = false;

        currentWallDirection = 0;

        rb.gravityScale = defaultGravityScale;

        if (playerState.Is(PlayerStateType.WallClimb))
        {
            playerState.SetState(PlayerStateType.Normal);
        }
    }


    // =========================================================
    // Wall Climb Movement
    // =========================================================

    private void HandleWallClimb()
    {
        if (attackMovementActive)
            return;

        if (!isWallClimbing)
            return;

        if (playerState.Is(PlayerStateType.Dodge))
            return;


        rb.linearVelocity = new Vector2(
            0f,
            verticalInput * wallClimbSpeed
        );
    }


    // =========================================================
    // Force Stop Wall Climb
    // =========================================================

    public void ForceStopWallClimb()
    {
        if (!isWallClimbing)
            return;

        StopWallClimb();
    }


    // =========================================================
    // Animations (새로 추가된 로직)
    // =========================================================

    private void UpdateAnimations()
    {
        

        if (animator == null)
            return;

        // =================================================
        // 1. 벽타기
        // =================================================

        if (isWallClimbing)
        {
            if (verticalInput > 0.1f)
            {
                ChangeAnimationState("ClimbUP");
            }
            else if (verticalInput < -0.1f)
            {
                ChangeAnimationState("ClimbDown");
            }

            return;
        }

        // =================================================
        // 2. 특수 행동 상태
        // =================================================

        if (!playerState.Is(PlayerStateType.Normal))
        {
            currentAnimState = "";
            return;
        }

        // =================================================
        // 3. 공중 상태
        // =================================================

        if (!isGrounded)
        {
            if (rb.linearVelocity.y < -0.1f)
            {
                ChangeAnimationState("Down_side");
            }
            else if (rb.linearVelocity.y > 0.1f)
            {
                ChangeAnimationState("JumpSide");
            }

            return;
        }

        // =================================================
        // 4. 지상 상태
        // =================================================

        if (Mathf.Abs(moveInput) > 0.1f ||
            Mathf.Abs(rb.linearVelocity.x) > 0.1f)
        {
            ChangeAnimationState("Walk");
        }
        else
        {
            ChangeAnimationState("Idle");
        }
    }

    private void ChangeAnimationState(string newState)
    {
        if (currentAnimState == newState)
            return;

        animator.Play(newState);
        currentAnimState = newState;
    }

    // 피격 애니메이션
    public void PlayHitAnimation()
    {
        if (animator == null)
            return;

        if (animationEndRoutine != null)
            StopCoroutine(animationEndRoutine);

        currentAnimState = "Hit";
        animator.Play("Hit", 0, 0f);

        animationEndRoutine =
            StartCoroutine(WaitForAnimationEnd("Hit"));
    }

    // 사망 애니메이션
    public bool PlayDeadAnimation()
    {
        if (animator == null)
            return false;

        if (animationEndRoutine != null)
            StopCoroutine(animationEndRoutine);

        currentAnimState = "Dead";
        animator.Play("Dead", 0, 0f);

        animationEndRoutine =
            StartCoroutine(WaitForAnimationEnd("Dead"));

        return true;
    }

    private IEnumerator WaitForAnimationEnd(string animationName)
    {
        // Animator가 애니메이션을 갱신할 때까지 대기
        yield return null;

        // 해당 애니메이션이 시작될 때까지 대기
        while (!animator.GetCurrentAnimatorStateInfo(0).IsName(animationName))
        {
            yield return null;
        }

        // 애니메이션 재생이 끝날 때까지 대기
        while (animator.GetCurrentAnimatorStateInfo(0).IsName(animationName) &&
               animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            yield return null;
        }

        // Hit 종료
        if (animationName == "Hit")
        {
            if (playerState.Is(PlayerStateType.Hit))
            {
                playerState.SetState(PlayerStateType.Normal);
            }

            currentAnimState = "";
        }

        // Dead 종료
        else if (animationName == "Dead")
        {
            PlayerStats stats = GetComponent<PlayerStats>();

            if (stats != null)
            {
                stats.ShowGameOver();
            }
        }

        animationEndRoutine = null;
    }

    // 피격 애니메이션 종료
    public void FinishHitAnimation()
    {
        if (playerState != null &&
            playerState.Is(PlayerStateType.Hit))
        {
            playerState.SetState(PlayerStateType.Normal);
        }

        currentAnimState = "";
    }


    private void PlayEffect(string animationName)
    {
        if (smokeAnimator == null)
            return;

        // 현재 Smoke 위치에 복제
        GameObject effect = Instantiate(
            smokeAnimator.gameObject,
            smokeAnimator.transform.position,
            smokeAnimator.transform.rotation
        );

        // 플레이어와 분리
        effect.transform.SetParent(null, true);

        // 이펙트 활성화
        effect.SetActive(true);

        // 애니메이션 재생
        Animator effectAnimator = effect.GetComponent<Animator>();

        effectAnimator.Play(animationName, 0, 0f);

        // 일정 시간 뒤 삭제
        Destroy(effect, effectLifetime);
    }



    // 점프 효과음
    private void PlayJumpSound()
    {
        if (audioSource == null || jumpSound == null)
            return;

        audioSource.PlayOneShot(jumpSound);
    }


    // 착지 효과음
    private void PlayLandingSound()
    {
        if (audioSource == null)
            return;

        GroundSoundSettings sound = GetGroundSound();

        AudioClip clip = landingSound;

        if (sound != null && sound.landingClip != null)
        {
            clip = sound.landingClip;
        }

        if (clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    private GroundSoundSettings GetGroundSound()
    {
        if (currentGround == null || groundSounds == null)
            return null;

        foreach (GroundSoundSettings sound in groundSounds)
        {
            if (sound == null || string.IsNullOrEmpty(sound.groundTag))
                continue;

            if (currentGround.CompareTag(sound.groundTag))
                return sound;
        }

        return null;
    }


    private void PlayFootstepSound()
    {
        if (audioSource == null)
            return;

        GroundSoundSettings sound = GetGroundSound();

        AudioClip clip = defaultFootstepSound;

        if (sound != null &&
            sound.footstepClips != null &&
            sound.footstepClips.Length > 0)
        {
            clip = sound.footstepClips[
                Random.Range(0, sound.footstepClips.Length)
            ];

            if (clip == null)
                clip = defaultFootstepSound;
        }

        if (clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    private void UpdateFootsteps()
    {
        bool isWalking =
            isGrounded &&
            !isWallClimbing &&
            playerState.Is(PlayerStateType.Normal) &&
            Mathf.Abs(moveInput) > 0.1f &&
            Mathf.Abs(rb.linearVelocity.x) > 0.1f &&
            rb.linearVelocity.y <= 0.1f;

        if (!isWalking)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer += Time.deltaTime;

        if (footstepTimer >= footstepInterval)
        {
            PlayFootstepSound();
            footstepTimer = 0f;
        }
    }

    // =========================================================
    // Gizmos
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            groundCheck.position,
            groundCheckRadius
        );
    }
}
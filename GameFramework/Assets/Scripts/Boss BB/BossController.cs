using System.Collections;
using UnityEngine;

public class BossController : MonoBehaviour
{
    public enum BossState { Phase1, ChargingLaser, Stunned, Phase2, Dead, Transition }
    public BossState State { get; private set; } = BossState.Phase1;
    [Header("References")]
    [SerializeField] private PlayerStats player;
    [SerializeField] private Transform leftArm, rightArm, firePoint, phase2BossPoint;
    [SerializeField] private GameObject phase2Platforms, coreClosedVisual, coreOpenVisual;
    [SerializeField] private GameObject laserWarning, laserBlast;
    [Header("V7 Arena laser")]
    [SerializeField, Min(0)] private int laserDamage = 50;
    [SerializeField] private Transform laserRisePoint;
    [SerializeField] private Camera arenaCamera;
    [SerializeField] private float laserRiseTime = 1.2f, laserSkyChargeTime = 1.15f;
    [SerializeField] private float laserBeamDuration = 1.3f, laserReturnTime = 1.45f;
    [SerializeField] private float laserBeamTravelTime = 0.16f, laserFadeTime = 0.45f;
    [SerializeField] private float laserOffscreenMargin = 0.75f, laserFallbackRise = 20f;
    [SerializeField] private float chainStruggleTime = 0.65f, chainStruggleHeight = 0.35f;
    public bool LaserWarningVisible { get; private set; }
    public bool LaserBeamVisible { get; private set; }
    public float LaserBeamDepth { get; private set; }
    public float LaserBeamOpacity { get; private set; }
    public Camera ArenaCamera => arenaCamera;
    public PlayerStats ActivePlayer => PlayerAlive ? player : null;
    public bool UseAutomaticWarning => !laserWarning;
    public bool UseAutomaticBeam => !laserBlast;
    [Header("Phase 1 (test values)")]
    [SerializeField] private int phase1HP = 300;
    [SerializeField] private int laserThreshold = 180, phase2Threshold = 80;
    [SerializeField] private float laserChargeTime = 12f, stunTime = 8f, laserRetryDelay = 5f;
    [SerializeField] private int overloadDamage = 30;
    [Header("Phase 2 quick test")]
    [SerializeField] private bool testAutoPhase2AfterOverload = false;
    [SerializeField] private float testPhase2Delay = 1f;
    [Header("Phase 2 (test values)")]
    [SerializeField] private int coreHP = 180, bombsToOpenCore = 3;
    [SerializeField] private float coreOpenTime = 10f;
    [Header("Phase 2 - movement and delayed duds")]
    [SerializeField, Min(0f)] private float phase2IntroTime = 3f;
    [SerializeField, Min(0f)] private float phase2FirstDudDelay = 10f;
    [SerializeField, Min(0.1f)] private float phase2DudInterval = 3f;
    [SerializeField, Min(0f)] private float phase2HorizontalMove = 1.7f;
    [SerializeField, Min(0f)] private float phase2VerticalMove = 0.25f;
    [SerializeField, Min(0.1f)] private float phase2MovePeriod = 5f;
    [Header("Death animation - fall through floor")]
    [SerializeField] private Collider2D deathGround;
    [SerializeField, Range(-60f, 60f)] private float deathTiltAngle = -28f;
    [SerializeField, Min(0f)] private float deathPowerOffTime = 0.3f;
    [SerializeField, Min(0.01f)] private float deathFallTime = 1.25f;
    [SerializeField, Min(0f)] private float deathSideDrift = 0.35f;
    [SerializeField, Min(0.1f)] private float deathExitMargin = 1.5f;
    [Header("Run clear connection")]
    [SerializeField, Min(0f)] private float clearSceneDelay = 1.5f;
    [Header("Attack prefabs / drop points")]
    [SerializeField] private BossBomb bombPrefab;
    [SerializeField] private BossHomingBullet homingPrefab;
    [SerializeField] private Transform leftDudDropPoint, rightDudDropPoint, phase2DudDropPoint;
    [SerializeField] private float bombDropHeight = 9f, attackInterval = 1.2f;
    [Header("Mine rain (world-space left/right spawn markers)")]
    [SerializeField] private Transform rainLeft, rainRight;
    [SerializeField] private Transform mineLaunchPoint;
    [SerializeField] private float mineLaunchRise = 3.5f, mineLaunchGravity = 16f;
    [SerializeField] private int rainLanes = 9, minesPerWave = 5, rainWaves = 4;
    [SerializeField] private float rainWaveInterval = 0.55f, rainSpawnInterval = 0.065f;
    [SerializeField] private float rainFallbackWidth = 16f;
    [SerializeField] private int wavesPerDud = 2;
    private int rainWaveCounter;
    [Header("Arm attack (test values)")]
    [SerializeField] private int armDamage = 20;
    [Header("Animation")]
    [SerializeField] private float armReturnTime = 1f;
    [SerializeField] private float bodyWindupTime = 0.75f, bodyDropTime = 0.28f;
    [SerializeField] private float sweepTravelTime = 0.75f, sweepWindupHeight = 2f;
    [SerializeField] private float phase2RiseTime = 1.5f;
    [SerializeField] private float armHitRadius = 2f, sweepWorldY = 0f;
    [Header("Slam - lift then strike")]
    [SerializeField, Min(0f)] private float slamRiseHeight = 1f;
    [SerializeField, Min(0.01f)] private float slamRiseTime = 0.45f;
    [SerializeField, Min(0f)] private float slamPeakHold = 0.12f;
    [SerializeField, Min(0f)] private float slamMinimumDrop = 0.65f;
    [Header("Slam arm action")]
    [SerializeField, Range(0f, 80f)] private float slamArmLiftAngle = 55f;
    [SerializeField, Range(0.75f, 1f)] private float slamArmTuck = 0.9f;
    [SerializeField, Range(0f, 45f)] private float slamCounterArmAngle = 10f;
    [SerializeField, Min(0f)] private float slamRecoilHeight = 0.15f;
    [SerializeField, Min(0.01f)] private float slamRecoilTime = 0.12f;
    [SerializeField, Range(0f, 30f)] private float slamRecoilAngle = 8f;
    [Header("Two-fist slam")]
    [SerializeField] private bool slamBothFists = true;
    [SerializeField, HideInInspector] private float slamOverheadElevation = 45f;
    [SerializeField, Range(0f, 1f)] private float slamArmLead = 0.35f;
    [Header("V15 - Forward depth slam")]
    [SerializeField, Range(90f, 180f)] private float slamUpperPitch = 165f;
    [SerializeField, Range(90f, 180f)] private float slamForePitch = 180f;
    [SerializeField, HideInInspector] private float slamWristLift = 2.2f;
    [SerializeField, HideInInspector] private float slamAboveHead = 0.25f;
    [SerializeField, HideInInspector] private float slamOuterClearance = 0.8f;
    [SerializeField, HideInInspector] private float slamWristShoulderGap = 0.45f;
    [SerializeField, HideInInspector, Range(0f, 85f)] private float slamReadyAngle = 65f;
    [SerializeField, HideInInspector, Range(0.75f, 1f)] private float slamReadyReach = 0.8f;
    [SerializeField, Min(0f)] private float slamAimTravel = 1.5f;
    [SerializeField, Range(0f, 1f)] private float slamRecoverySideDelay = 0.35f;
    [Header("Natural motion (optional shoulder references)")]
    [SerializeField] private Transform leftShoulder, rightShoulder;
    [SerializeField] private float hoverHeight = 0.15f, hoverFrequency = 0.65f;
    [SerializeField] private float idleArmAngle = 3f, windupArmAngle = 16f;
    [SerializeField] private float impactHold = 0.10f, recoveryLift = 1.4f;
    [SerializeField] private float stunnedDrop = 0.3f;
    [Header("Full-arm sweep")]
    [SerializeField] private float sweepArmRadius = 0.55f;
    [SerializeField] private float sweepBodyTravel = 1f;
    [SerializeField] private float sweepWindbackAngle = 55f, sweepFollowThroughAngle = 78f;
    [SerializeField] private float sweepPoseHold = 0.22f;
    [SerializeField] private float sweepMaxLowering = 3.5f, sweepBodyClearance = 1f;
    [Header("Sweep - low swing, lift only at finish")]
    [SerializeField, Range(0f, 25f)] private float sweepGroundSwingAngle = 12f;
    [SerializeField, Range(0f, 80f)] private float sweepFinishLiftAngle = 45f;
    [SerializeField, Min(0.01f)] private float sweepFinishLiftTime = 0.25f;
    [Header("V11 - Continuous ground sweep")]
    [SerializeField, Range(25f, 65f)] private float sweepArcAngle = 48f;
    [SerializeField, Range(0.75f, 1f)] private float sweepMiddleReach = 0.82f;
    [SerializeField, Range(0f, 0.2f)] private float sweepArmLag = 0.06f;
    [Header("Arena-wide sweep (alternating arms)")]
    [SerializeField] private bool arenaWideSweep = true;
    [SerializeField] private Transform sweepLeftLimit, sweepRightLimit;
    [SerializeField, Min(0f)] private float sweepEdgePadding = 0.2f;
    [SerializeField, Min(0f)] private float sweepRootCameraMargin = 2.5f;
    [SerializeField, Min(1f)] private float sweepFallbackHalfWidth = 10f;
    [Header("Normal attack movement limits (not laser)")]
    [SerializeField, Min(0f)] private float normalAttackMaxHorizontalTravel = 3f;
    [SerializeField, Min(0f)] private float normalAttackMaxRise = 1.5f;
    [SerializeField, Min(0f)] private float normalAttackMaxDrop = 2f;
    [SerializeField, Min(0f)] private float normalAttackCameraMargin = 0.3f;
    [SerializeField] private bool logAttackPatterns = true;
    private Vector2 initialVisualMin, initialVisualMax;
    [Header("V16 - Arm rig references (required for new slam)")]
    [SerializeField] private BossMechaArmRig leftRig, rightRig;
    [Header("V17 - Animation test (Play mode)")]
    [SerializeField] private AnimationTestMode animationTest = AnimationTestMode.Off;
    // V17: Phase 1 always uses a right-left pair. Old V16 toggle is no longer needed.
    public enum AnimationTestMode { Off, SlamOnly, SweepBoth, SlamAndSweepBoth, SweepRightOnly, SweepLeftOnly }
    private bool IsAnimationTest => animationTest != AnimationTestMode.Off;
    private float leftAngle, rightAngle;
    private float leftReach = 1f, rightReach = 1f;
    private Vector3 phase2Home;
    private float phase2StartedAt, nextPhase2DudTime;
    private int phase2Pattern;
    private int hp, currentCoreHP, chains, coreBombHits, dudCounter;
    private bool hasOverloaded, coreOpen;
    private float nextLaserTime, coreCloseTime;
    private Vector3 leftHome, rightHome, bodyHome;
    private bool bodyAttackActive;
    private BossBombCarrier carrier;
    private float nextReferenceSearch;
    private bool warnedMissingPlayer;
    public int CurrentHP => State == BossState.Phase2 || State == BossState.Dead ? currentCoreHP : hp;
    // Read-only values for the boss HUD. No combat behaviour is changed.
    public int HudPhase1HP => hp;
    public int HudPhase1MaxHP => Mathf.Max(1, phase1HP);
    public int HudCoreHP => currentCoreHP;
    public int HudCoreMaxHP => Mathf.Max(1, coreHP);
    public int HudCoreBombHits => coreBombHits;
    public int HudCoreBombsRequired => Mathf.Max(1, bombsToOpenCore);
    public float HudCoreSecondsRemaining => coreOpen ? Mathf.Max(0f, coreCloseTime - Time.time) : 0f;
    public bool HudHasOverloaded => hasOverloaded;
    public bool HudPhase2DudsUnlocked => State == BossState.Phase2 &&
        Time.time >= phase2StartedAt + Mathf.Max(phase2IntroTime, phase2FirstDudDelay);
    public int ChainCount => chains;
    public bool CoreOpen => coreOpen;
    public bool BodyAttackActive => bodyAttackActive;
    private bool PlayerAlive => player != null && !player.IsDead && player.gameObject.activeInHierarchy;
    private bool Attacking => (PlayerAlive || (IsAnimationTest && State == BossState.Phase1))
        && (State == BossState.Phase1 || State == BossState.Phase2);

    private void Start()
    {
        bodyHome = transform.position;
        ResolveSceneReferences(true);
        if ((!laserWarning || !laserBlast) && !GetComponent<BossArenaLaserEffect>())
            gameObject.AddComponent<BossArenaLaserEffect>();
        hp = Mathf.Max(1, phase1HP);
        currentCoreHP = Mathf.Max(1, coreHP);
        if (leftArm) leftHome = leftArm.localPosition;
        if (rightArm) rightHome = rightArm.localPosition;
        ResolveArmRigs();
        CacheNormalAttackBounds();
        if ((leftArm && leftArm.parent != transform) || (rightArm && rightArm.parent != transform))
            Debug.LogWarning("Boss: Left Arm and Right Arm must reference the empty direct children of Boss, not the hand sprites.", this);
        SetActive(phase2Platforms, false);
        SetActive(laserWarning, false);
        SetActive(laserBlast, false);
        SetActive(coreClosedVisual, true);
        SetActive(coreOpenVisual, false);
        StartCoroutine(AttackLoop());
    }

    // The persistent player and the gameplay camera may arrive after this scene starts.
    private void ResolveSceneReferences(bool force = false)
    {
        if (!force && Time.unscaledTime < nextReferenceSearch) return;
        nextReferenceSearch = Time.unscaledTime + 0.25f;
        PlayerStats candidate = PlayerStats.Instance;
        if (!candidate)
            candidate = player && player.gameObject.activeInHierarchy
                ? player : FindFirstObjectByType<PlayerStats>();
        if (candidate != player || (candidate && !carrier))
        {
            if (carrier && candidate != player) carrier.EndGrab();
            bool changed = candidate != player;
            player = candidate;
            carrier = player ? player.GetComponent<BossBombCarrier>() : null;
            if (changed && player)
                Debug.Log("[Boss Scene] Player bound: " + player.name, this);
        }
        if (player) warnedMissingPlayer = false;
        else if (!warnedMissingPlayer && !IsAnimationTest)
        {
            warnedMissingPlayer = true;
            Debug.LogWarning("[Boss Scene] Waiting for PlayerStats; boss will start when the player arrives.", this);
        }
        if (!arenaCamera || !arenaCamera.isActiveAndEnabled)
        {
            arenaCamera = Camera.main;
            if (!arenaCamera && Camera.allCamerasCount == 1)
                arenaCamera = Camera.allCameras[0];
        }
    }

    private void ResolveArmRigs()
    {
        var rigs = GetComponentsInChildren<BossMechaArmRig>(true);
        leftRig = ResolveRig(leftRig, leftArm, rigs, "Left");
        rightRig = ResolveRig(rightRig, rightArm, rigs, "Right");
        if (leftRig) leftShoulder = leftRig.ShoulderPivot;
        if (rightRig) rightShoulder = rightRig.ShoulderPivot;
        Debug.Log("[Boss V16] Left rig: " + (leftRig ? leftRig.name : "MISSING") +
            " | Right rig: " + (rightRig ? rightRig.name : "MISSING"), this);
    }

    private BossMechaArmRig ResolveRig(BossMechaArmRig assigned, Transform hand,
        BossMechaArmRig[] rigs, string side)
    {
        if (!hand)
        {
            Debug.LogError("[Boss V16] " + side + " Arm is missing on BossController.", this);
            return null;
        }
        if (assigned && assigned.HandTarget != hand)
            Debug.LogWarning("[Boss V16] " + side + " Rig Hand Target does not match BossController Arm. Searching for matching rig.", this);
        if (!assigned || assigned.HandTarget != hand || !assigned.isActiveAndEnabled)
        {
            assigned = null;
            foreach (var rig in rigs)
                if (rig && rig.isActiveAndEnabled && rig.HandTarget == hand)
                { assigned = rig; break; }
        }
        if (!assigned || !assigned.TryGetPose(hand.position, out _, out _, out _))
        {
            Debug.LogError("[Boss V16] " + side + " arm rig not ready. Check enabled component, Shoulder Pivot, Hand Target, Upper Arm, Forearm and Elbow Visual.", this);
            return null;
        }
        return assigned;
    }

    private void ApplyArmDamage(Transform arm)
    {
        if (!IsAnimationTest && PlayerAlive && arm) player.TakeDamage(armDamage, arm.gameObject);
    }

    private void Update()
    {
        if (State != BossState.Dead) ResolveSceneReferences();
        if (!PlayerAlive && !IsAnimationTest) return;
        UpdateHover();
        if (State == BossState.Phase2 && PlayerAlive && Time.time >= nextPhase2DudTime)
        {
            nextPhase2DudTime = Time.time + Mathf.Max(0.1f, phase2DudInterval);
            SpawnDud();
        }
        if (!IsAnimationTest && State == BossState.Phase1 && !bodyAttackActive && hp <= laserThreshold && Time.time >= nextLaserTime)
            StartCoroutine(LaserRoutine());
        if (State == BossState.Phase2 && coreOpen && Time.time >= coreCloseTime)
        {
            coreOpen = false;
            coreBombHits = 0;
            SetActive(coreClosedVisual, true);
            SetActive(coreOpenVisual, false);
            Debug.Log("Core closed");
        }
    }

    public void TakePartDamage(int damage, bool isCore)
    {
        if (!PlayerAlive && State != BossState.Dead) ResolveSceneReferences(true);
        Debug.Log($"[Boss Hit] Damage={damage}, Part={(isCore ? "Core" : "Body")}, State={State}", this);
        if (damage <= 0 || !PlayerAlive)
        {
            Debug.Log($"[Boss Blocked] Damage={damage}, PlayerAlive={PlayerAlive}", this);
            return;
        }
        if (State == BossState.Phase2)
        {
            if (!isCore || !coreOpen)
            {
                Debug.Log($"[Boss Blocked] Phase2: IsCore={isCore}, CoreOpen={coreOpen}", this);
                return;
            }
            currentCoreHP = Mathf.Max(0, currentCoreHP - damage);
            Debug.Log($"Core HP: {currentCoreHP}/{coreHP}", this);
            if (currentCoreHP == 0) Defeat();
            return;
        }
        if (isCore || State == BossState.Dead || State == BossState.ChargingLaser || State == BossState.Transition)
        {
            Debug.Log($"[Boss Blocked] IsCore={isCore}, State={State}", this);
            return;
        }
        if (State == BossState.Phase1 && !hasOverloaded)
        {
            int before = hp;
            hp = Mathf.Max(laserThreshold, hp - damage);
            Debug.Log($"[Boss HP] {before} -> {hp}/{phase1HP} (actual damage: {before - hp})", this);
        }
        else if (State == BossState.Stunned)
        {
            int before = hp;
            hp = Mathf.Max(0, hp - damage);
            Debug.Log($"[Boss HP] {before} -> {hp}/{phase1HP} (actual damage: {before - hp})", this);
            if (hp <= phase2Threshold) EnterPhase2();
        }
        else
        {
            Debug.Log($"[Boss Blocked] State={State}, HasOverloaded={hasOverloaded}", this);
        }
    }

    public bool AddChain()
    {
        if ((State != BossState.Phase1 && State != BossState.ChargingLaser) || chains >= 2) return false;
        chains++;
        Debug.Log($"Boss chains: {chains}/2");
        return true;
    }

    public void HitCoreWithBomb()
    {
        if (State != BossState.Phase2 || coreOpen) return;
        coreBombHits++;
        Debug.Log($"Core armor: {coreBombHits}/{bombsToOpenCore}");
        if (coreBombHits >= Mathf.Max(1, bombsToOpenCore))
        {
            coreOpen = true;
            coreCloseTime = Time.time + coreOpenTime;
            SetActive(coreClosedVisual, false);
            SetActive(coreOpenVisual, true);
            Debug.Log("Core OPEN for " + coreOpenTime + " seconds");
        }
    }

    private IEnumerator LaserRoutine()
    {
        State = BossState.ChargingLaser;
        bodyAttackActive = true;
        if (carrier) carrier.EndGrab();
        ResetArms();
        ShowLaserWarning(true);
        // A ground-level preparation window supplies duds before the ascent.
        float end = Time.time + Mathf.Max(0f, laserChargeTime);
        float nextBomb = Time.time;
        while (PlayerAlive && chains < 2 && Time.time < end)
        {
            if (Time.time >= nextBomb)
            {
                SpawnDud();
                SpawnRainMine(0); SpawnRainMine(2); SpawnRainMine(4);
                nextBomb = Time.time + 2f;
            }
            yield return null;
        }
        if (!PlayerAlive) { AbortLaser(); yield break; }

        // With both chains attached the boss cannot leave the arena.
        if (chains < 2)
        {
            Vector3 from = transform.position;
            Vector3 sky = GetLaserSkyPosition();
            float duration = Mathf.Max(0.01f, laserRiseTime);
            for (float t = 0f; t < duration && PlayerAlive && chains < 2; t += Time.deltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                transform.position = Vector3.Lerp(from, sky, p * p);
                yield return null;
            }
            if (PlayerAlive && chains < 2)
            {
                transform.position = sky;
                float skyEnd = Time.time + Mathf.Max(0f, laserSkyChargeTime);
                while (PlayerAlive && chains < 2 && Time.time < skyEnd) yield return null;
            }
        }
        if (!PlayerAlive) { AbortLaser(); yield break; }
        ShowLaserWarning(false);
        if (chains >= 2)
        {
            // If the final chain was activated during the ascent, pull back to the tethered pose.
            Vector3 restrained = bodyHome + Vector3.up * Mathf.Max(0f, chainStruggleHeight);
            yield return LaserMove(restrained, 0.35f);
            float duration = Mathf.Max(0.01f, chainStruggleTime);
            for (float t = 0f; t < duration && PlayerAlive; t += Time.deltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                transform.position = restrained + Vector3.up * (Mathf.Sin(p * Mathf.PI * 5f) * 0.10f * (1f - p));
                yield return null;
            }
            if (!PlayerAlive) { AbortLaser(); yield break; }
            transform.position = bodyHome;
            bodyAttackActive = false;
            State = BossState.Stunned;
            hasOverloaded = true;
            hp = Mathf.Max(phase2Threshold + 1, hp - Mathf.Max(0, overloadDamage));
            Debug.Log("Boss ascent stopped by two chains / overloaded");
            if (testAutoPhase2AfterOverload)
            {
                yield return new WaitForSeconds(Mathf.Max(0f, testPhase2Delay));
                if (State == BossState.Stunned && PlayerAlive)
                {
                    hp = Mathf.Min(hp, Mathf.Max(0, phase2Threshold));
                    Debug.Log("[Boss test] Automatic phase 2 after overload");
                    EnterPhase2();
                    yield break;
                }
            }
            yield return new WaitForSeconds(stunTime);
            if (State == BossState.Stunned)
            {
                State = BossState.Phase1;
                nextLaserTime = Time.time + laserRetryDelay;
            }
            yield break;
        }

        // Arena-wide damage is deliberately independent of collision, guard or dodge.
        LaserBeamVisible = true;
        LaserBeamOpacity = 1f;
        LaserBeamDepth = 0f;
        SetActive(laserBlast, true);
        float travel = Mathf.Max(0.01f, laserBeamTravelTime);
        for (float t = 0f; t < travel; t += Time.deltaTime)
        {
            LaserBeamDepth = Mathf.Clamp01(t / travel);
            yield return null;
        }
        LaserBeamDepth = 1f;
        if (PlayerAlive) player.TakeUnavoidableDamage(Mathf.Max(0, laserDamage));
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, laserBeamDuration));
        float fade = Mathf.Max(0.01f, laserFadeTime);
        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            LaserBeamOpacity = 1f - Mathf.Clamp01(t / fade);
            yield return null;
        }
        HideLaserBeam();
        yield return LaserMove(bodyHome, laserReturnTime);
        bodyAttackActive = false;
        State = BossState.Phase1;
        nextLaserTime = Time.time + laserRetryDelay;
    }

    private Vector3 GetLaserSkyPosition()
    {
        Vector3 pos = transform.position;
        // A fixed arena camera is assumed. Use the lowest sprite edge so the entire robot clears the view.
        float lowest = pos.y;
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
            if (sr.enabled) lowest = Mathf.Min(lowest, sr.bounds.min.y);
        float bottomOffset = pos.y - lowest;
        Vector3 sky = laserRisePoint ? laserRisePoint.position : bodyHome + Vector3.up * laserFallbackRise;
        if (arenaCamera && arenaCamera.orthographic)
        {
            float top = arenaCamera.transform.position.y + arenaCamera.orthographicSize;
            sky.y = Mathf.Max(sky.y, top + bottomOffset + Mathf.Max(0.1f, laserOffscreenMargin));
        }
        sky.z = bodyHome.z;
        return sky;
    }

    private IEnumerator LaserMove(Vector3 target, float duration)
    {
        Vector3 start = transform.position;
        duration = Mathf.Max(0.01f, duration);
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            transform.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }
        transform.position = target;
    }

    private void ShowLaserWarning(bool visible)
    {
        LaserWarningVisible = visible;
        SetActive(laserWarning, visible);
    }

    private void HideLaserBeam()
    {
        LaserBeamVisible = false;
        LaserBeamOpacity = LaserBeamDepth = 0f;
        SetActive(laserBlast, false);
    }

    private void AbortLaser()
    {
        ShowLaserWarning(false);
        HideLaserBeam();
        bodyAttackActive = false;
        State = BossState.Phase1;
        transform.position = bodyHome;
    }

    private void EnterPhase2()
    {
        State = BossState.Transition;
        if (carrier) carrier.EndGrab();
        ResetArms();
        ShowLaserWarning(false);
        HideLaserBeam();
        foreach (var bomb in FindObjectsByType<BossBomb>(FindObjectsSortMode.None)) Destroy(bomb.gameObject);
        foreach (var bullet in FindObjectsByType<BossHomingBullet>(FindObjectsSortMode.None)) Destroy(bullet.gameObject);
        SetActive(phase2Platforms, true);
        if (leftArm) leftArm.gameObject.SetActive(false);
        if (rightArm) rightArm.gameObject.SetActive(false);
        StartCoroutine(RiseToPhase2());
    }

    private IEnumerator RiseToPhase2()
    {
        Vector3 start = transform.position;
        Vector3 end = phase2BossPoint ? phase2BossPoint.position : start;
        float duration = Mathf.Max(0.01f, phase2RiseTime);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (State != BossState.Transition) yield break;
            transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }
        transform.position = end;
        phase2Home = end;
        phase2StartedAt = Time.time;
        nextPhase2DudTime = phase2StartedAt + Mathf.Max(phase2IntroTime, phase2FirstDudDelay);
        phase2Pattern = 0;
        bodyAttackActive = false;
        State = BossState.Phase2;
        coreOpen = false;
        coreBombHits = 0;
        SetActive(coreClosedVisual, true);
        SetActive(coreOpenVisual, false);
        Debug.Log("PHASE 2");
    }

    private void Defeat()
    {
        if (State == BossState.Dead) return;
        State = BossState.Dead;
        coreOpen = false;
        bodyAttackActive = false;
        if (carrier) carrier.EndGrab();
        ClearDepthSlam();
        StopAllCoroutines();
        ShowLaserWarning(false);
        HideLaserBeam();
        foreach (var bullet in FindObjectsByType<BossHomingBullet>(FindObjectsSortMode.None)) Destroy(bullet.gameObject);
        foreach (var bomb in FindObjectsByType<BossBomb>(FindObjectsSortMode.None)) Destroy(bomb.gameObject);
        // The dead boss can no longer damage or block the player.
        foreach (var col in GetComponentsInChildren<Collider2D>(true))
        {
            if (phase2Platforms && (col.transform == phase2Platforms.transform ||
                col.transform.IsChildOf(phase2Platforms.transform))) continue;
            col.enabled = false;
        }
        // Disable physics on the defeated body; the fall is animated, not a collision.
        foreach (var body in GetComponentsInChildren<Rigidbody2D>(true))
        {
            if (phase2Platforms && (body.transform == phase2Platforms.transform ||
                body.transform.IsChildOf(phase2Platforms.transform))) continue;
            body.simulated = false;
        }
        // Stop optional cosmetic bobbing so it cannot override the fall.
        var visualMotion = GetComponent("BossVisualMotion") as Behaviour;
        if (visualMotion) visualMotion.enabled = false;
        Debug.Log("BOSS DEFEATED");
        StartCoroutine(DeathFall());
    }

    private IEnumerator DeathFall()
    {
        Vector3 start = transform.position;
        Quaternion startRotation = transform.rotation;
        float tilt = deathTiltAngle;
        float drift = -Mathf.Sign(tilt) * Mathf.Max(0f, deathSideDrift);
        if (Mathf.Approximately(tilt, 0f)) drift = 0f;
        float off = Mathf.Max(0f, deathPowerOffTime);
        float fall = Mathf.Max(0.01f, deathFallTime);
        Quaternion endRotation = startRotation * Quaternion.Euler(0f, 0f, tilt);

        // Allow the arm rigs to finish hiding the detached arms before measuring the body.
        yield return null;
        SpriteRenderer[] sprites = GetComponentsInChildren<SpriteRenderer>();
        if (!deathGround)
        {
            GameObject ground = GameObject.Find("Ground");
            if (ground) deathGround = ground.GetComponent<Collider2D>();
        }
        Camera cam = arenaCamera ? arenaCamera : Camera.main;
        float floorBottom = deathGround ? deathGround.bounds.min.y : sweepWorldY;
        float exitLine = floorBottom - 2f;
        if (cam && cam.orthographic)
            exitLine = Mathf.Min(exitLine, cam.transform.position.y - cam.orthographicSize);

        // Measure the top of the tilted silhouette, not its pivot. The entire body
        // must pass below the floor and the bottom edge of the fixed arena camera.
        transform.rotation = endRotation;
        float topOffset = 0f;
        foreach (var sr in sprites)
        {
            if (!sr || !sr.enabled || !sr.gameObject.activeInHierarchy || !sr.sprite) continue;
            if (phase2Platforms && (sr.transform == phase2Platforms.transform ||
                sr.transform.IsChildOf(phase2Platforms.transform))) continue;
            topOffset = Mathf.Max(topOffset, sr.bounds.max.y - start.y);
        }
        transform.rotation = startRotation;
        Vector3 end = start + Vector3.right * drift;
        end.y = Mathf.Min(start.y - 1f, exitLine - topOffset - Mathf.Max(0.1f, deathExitMargin));

        // Lose power and lean slightly, then accelerate continuously through the floor.
        for (float t = 0f; t < off; t += Time.deltaTime)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / off);
            transform.rotation = startRotation * Quaternion.Euler(0f, 0f, tilt * 0.3f * p);
            yield return null;
        }
        for (float t = 0f; t < fall; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / fall);
            float q = p * p;
            transform.position = Vector3.Lerp(start, end, q);
            transform.rotation = startRotation * Quaternion.Euler(0f, 0f,
                Mathf.Lerp(tilt * 0.3f, tilt, Mathf.SmoothStep(0f, 1f, p)));
            yield return null;
        }
        transform.position = end;
        transform.rotation = endRotation;
        Debug.Log("Boss death animation finished: fell below arena", this);

        // Keep the defeated message visible briefly before progressing the run.
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, clearSceneDelay));

        // Let the existing RunManager decide whether to load the next theme or the clear scene.
        RunManager run = RunManager.Instance;
        if (run != null && run.IsRunActive && run.CurrentPhase == RunPhase.Boss && run.CurrentTheme != null)
        {
            Debug.Log("[Boss Clear] Notifying RunManager.OnBossDefeated()", this);
            run.OnBossDefeated();
        }
        else
        {
            Debug.LogWarning("[Boss Clear] No active boss run. Start from the normal run flow to test scene progression.", this);
        }
        gameObject.SetActive(false);
    }

    [ContextMenu("Test Phase 2 Death (Play Mode)")]
    private void TestPhase2Death()
    {
        if (!Application.isPlaying || State != BossState.Phase2)
        {
            Debug.LogWarning("Death test is only available during Phase 2 in Play Mode.", this);
            return;
        }
        currentCoreHP = 0;
        Defeat();
    }

    private IEnumerator AttackLoop()
    {
        int pattern = 0;
        while (State != BossState.Dead)
        {
            if (!Attacking) { yield return null; continue; }
            if (IsAnimationTest && State == BossState.Phase1)
            {
                if (animationTest == AnimationTestMode.SlamOnly || animationTest == AnimationTestMode.SlamAndSweepBoth)
                    yield return Slam(leftArm);
                if (animationTest == AnimationTestMode.SweepBoth || animationTest == AnimationTestMode.SlamAndSweepBoth)
                    yield return SweepPair();
                else if (animationTest == AnimationTestMode.SweepRightOnly)
                    yield return Sweep(true);
                else if (animationTest == AnimationTestMode.SweepLeftOnly)
                    yield return Sweep(false);
                yield return new WaitForSeconds(1f);
                continue;
            }
            if (State == BossState.Phase2)
            {
                // Intro: let the player see the detached platforms and boss movement.
                if (Time.time - phase2StartedAt < Mathf.Max(0f, phase2IntroTime))
                {
                    yield return null;
                    continue;
                }
                // Duds have their own delayed schedule in Update. Normal mines remain dangerous.
                if (phase2Pattern++ % 2 == 0) yield return HomingVolley();
                else yield return BombVolley();
            }
            else
            {
                switch (pattern++ % 5)
                {
                    case 0: yield return BombVolley(); break;
                    case 1: yield return HomingVolley(); break;
                    case 2: if (logAttackPatterns) Debug.Log("Boss attack: Slam", this); yield return Slam(leftArm); break;
                    case 3:
                        if (logAttackPatterns) Debug.Log("Boss attack: Sweep", this);
                        yield return SweepPair();
                        break;
                    case 4: if (logAttackPatterns) Debug.Log("Boss attack: Grab", this); yield return Grab(leftArm); break;
                }
            }
            yield return new WaitForSeconds(attackInterval);
        }
        if (carrier) carrier.EndGrab();
        ResetArms();
    }

    private IEnumerator BombVolley()
    {
        // Scatter across the arena, leaving two adjacent lanes empty per volley wave.
        BossState attackPhase = State;
        for (int wave = 0; wave < Mathf.Max(1, rainWaves) && Attacking && State == attackPhase; wave++)
        {
            int lanes = Mathf.Max(3, rainLanes);
            int gap = Random.Range(0, lanes - 1);
            var choices = new System.Collections.Generic.List<int>();
            for (int i = 0; i < lanes; i++) if (i != gap && i != gap + 1) choices.Add(i);
            int count = Mathf.Min(Mathf.Max(1, minesPerWave), choices.Count);
            if (attackPhase == BossState.Phase1 && ++rainWaveCounter % Mathf.Max(1, wavesPerDud) == 0)
                SpawnDud();
            for (int i = 0; i < count && Attacking && State == attackPhase; i++)
            {
                int pick = Random.Range(0, choices.Count);
                SpawnRainMine(choices[pick]); choices.RemoveAt(pick);
                yield return new WaitForSeconds(Mathf.Max(0.01f, rainSpawnInterval));
            }
            yield return new WaitForSeconds(Mathf.Max(0.01f, rainWaveInterval));
        }
    }

    private void SpawnRainMine(int lane)
    {
        if (!bombPrefab || !PlayerAlive) return;
        int lanes = Mathf.Max(3, rainLanes);
        float u = Mathf.Clamp01((Mathf.Clamp(lane, 0, lanes - 1) + 0.5f) / lanes);
        Vector3 a = rainLeft ? rainLeft.position : new Vector3(bodyHome.x - rainFallbackWidth * 0.5f,
            player.transform.position.y + bombDropHeight, bodyHome.z);
        Vector3 b = rainRight ? rainRight.position : new Vector3(bodyHome.x + rainFallbackWidth * 0.5f,
            player.transform.position.y + bombDropHeight, bodyHome.z);
        Vector3 pos = Vector3.Lerp(a, b, u);
        LaunchMine(pos, false);
    }

    private void SpawnDud()
    {
        if (!bombPrefab || !PlayerAlive) return;
        Transform point = State == BossState.Phase2 ? phase2DudDropPoint :
            (dudCounter++ % 2 == 0 ? leftDudDropPoint : rightDudDropPoint);
        Vector3 pos = point ? point.position : player.transform.position + Vector3.up * bombDropHeight;
        // Duds do not expire on the ground, so avoid flooding the same collection point.
        foreach (var existing in FindObjectsByType<BossBomb>(FindObjectsSortMode.None))
            if (existing.IsAvailableDud && Mathf.Abs(existing.IntendedLandingX - pos.x) < 0.45f) return;
        LaunchMine(pos, true);
    }

    private void LaunchMine(Vector3 guide, bool dud)
    {
        Vector3 origin = mineLaunchPoint ? mineLaunchPoint.position :
            (firePoint ? firePoint.position : transform.position + Vector3.up);
        Instantiate(bombPrefab, origin, Quaternion.identity)
            .InitializeLaunch(dud, player, guide, mineLaunchRise, mineLaunchGravity);
    }

    private IEnumerator HomingVolley()
    {
        BossState attackPhase = State;
        for (int i = 0; i < 3 && Attacking && State == attackPhase; i++)
        {
            SpawnHoming();
            yield return new WaitForSeconds(0.35f);
        }
    }

    private void SpawnHoming()
    {
        if (!homingPrefab || !PlayerAlive) return;
        Vector3 pos = firePoint ? firePoint.position : transform.position;
        Instantiate(homingPrefab, pos, Quaternion.identity).Initialize(player);
    }

    private bool CanBodyAttack => Attacking && State == BossState.Phase1;

    // Calculate a ROOT position that brings the hand to the requested location.
    // The hand's local position never changes; the whole boss moves instead.
    private Vector3 BodyPositionForHand(Transform hand, Vector3 worldTarget)
    {
        Vector3 home = hand == leftArm ? leftHome : rightHome;
        Vector3 worldHome = hand.parent ? hand.parent.TransformPoint(home) : home;
        Vector3 offset = worldHome - transform.position;
        return new Vector3(worldTarget.x - offset.x, worldTarget.y - offset.y, bodyHome.z);
    }

    private IEnumerator Slam(Transform arm)
    {
        if (!CanBodyAttack) yield break;
        if (!arm) { Debug.LogError("[Boss V16] Slam skipped: Left Arm missing.", this); yield break; }
        if (slamBothFists)
        {
            if (!leftArm || !rightArm || !leftShoulder || !rightShoulder || !leftRig || !rightRig)
            {
                ResolveArmRigs();
                if (!leftArm || !rightArm || !leftShoulder || !rightShoulder || !leftRig || !rightRig)
                {
                    Debug.LogError("[Boss V16] Depth slam skipped: both arm rigs must be connected. Old slam will not run as a fallback.", this);
                    yield break;
                }
            }
            Debug.Log("[Boss V16] Depth slam started (both fists)", this);
            yield return HeavySlam(arm);
            yield break;
        }
        if (logAttackPatterns) Debug.Log("[Boss V16] Legacy single-arm slam (Slam Both Fists is off)", this);
        bodyAttackActive = true;
        Vector3 target = PlayerAlive ? player.transform.position : new Vector3(bodyHome.x, sweepWorldY, bodyHome.z);
        Vector3 strike = ClampNormalAttackPosition(BodyPositionForHand(arm, target));
        // Lift above the current/neutral hover height, not above the low impact pose.
        // Align with the locked target during the lift, then strike vertically.
        Vector3 peak = strike;
        peak.y = Mathf.Max(transform.position.y, bodyHome.y) + Mathf.Max(0f, slamRiseHeight);
        peak = ClampNormalAttackPosition(peak);
        // Even an airborne target must not turn a downward slam into an upward hit.
        strike.y = Mathf.Min(strike.y, peak.y - Mathf.Max(0f, slamMinimumDrop));
        strike = ClampNormalAttackPosition(strike);
        // Raise and slightly retract the striking arm while the other arm braces.
        // The calibrated IK lengths stay unchanged; only the wrist target moves.
        bool right = arm == rightArm;
        float lift = Mathf.Clamp(slamArmLiftAngle, 0f, 80f);
        Transform pivot = right ? rightShoulder : leftShoulder;
        Vector3 neutralHand = arm.parent ? arm.parent.TransformPoint(right ? rightHome : leftHome) : arm.position;
        float liftedAngle = right ? lift : -lift;
        if (pivot)
        {
            Vector2 direction = neutralHand - pivot.position;
            if (direction.sqrMagnitude > 0.00001f)
            {
                float neutral = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                liftedAngle = Mathf.DeltaAngle(neutral, -90f + (right ? lift : -lift));
            }
        }
        float counter = Mathf.Clamp(slamCounterArmAngle, 0f, 45f);
        float tuck = Mathf.Clamp(slamArmTuck, 0.75f, 1f);
        yield return MoveBody(peak, slamRiseTime,
            right ? -counter : liftedAngle, right ? liftedAngle : counter,
            false, false, right ? 1f : tuck, right ? tuck : 1f);
        if (!CanBodyAttack) { bodyAttackActive = false; yield break; }
        if (slamPeakHold > 0f) yield return new WaitForSeconds(slamPeakHold);
        if (!CanBodyAttack) { bodyAttackActive = false; yield break; }
        yield return MoveBody(strike, bodyDropTime, 0f, 0f, true);
        if (CanBodyAttack && InRange(arm)) ApplyArmDamage(arm);
        if (CanBodyAttack) yield return new WaitForSeconds(Mathf.Max(0f, impactHold));
        if (CanBodyAttack)
        {
            // Small mechanical recoil AFTER contact, then the slow recovery.
            Vector3 recoil = transform.position + Vector3.up * Mathf.Max(0f, slamRecoilHeight);
            float kick = Mathf.Clamp(slamRecoilAngle, 0f, 30f);
            yield return MoveBody(recoil, slamRecoilTime,
                right ? 0f : -kick, right ? kick : 0f);
            yield return ReturnBody();
        }
        bodyAttackActive = false;
    }

    private bool slamReachWarningShown, depthPoseFailureLogged;

    private void DepthSlamPose(float upper, float fore)
    {
        bool leftOk = leftRig && leftRig.SetSlamDepthPose(upper, fore);
        bool rightOk = rightRig && rightRig.SetSlamDepthPose(upper, fore);
        if ((!leftOk || !rightOk) && !depthPoseFailureLogged)
        {
            depthPoseFailureLogged = true;
            Debug.LogError("[Boss V16] Depth pose rejected by arm rig: left=" + leftOk + ", right=" + rightOk, this);
        }
    }

    private void ClearDepthSlam()
    {
        if (leftRig) leftRig.ClearSlamDepthPose();
        if (rightRig) rightRig.ClearSlamDepthPose();
    }

    private IEnumerator HeavySlam(Transform aimArm)
    {
        bodyAttackActive = true;
        Vector3 start = transform.position;
        ResetArms();
        Vector3 leftOffset = leftArm.parent.TransformPoint(leftHome) - start;
        Vector3 rightOffset = rightArm.parent.TransformPoint(rightHome) - start;
        float centreOffset = (leftOffset.x + rightOffset.x) * 0.5f;
        float aimX = PlayerAlive ? player.transform.position.x : bodyHome.x;
        float targetX = Mathf.Clamp(aimX - centreOffset,
            bodyHome.x - slamAimTravel, bodyHome.x + slamAimTravel);
        Vector3 peak = ClampNormalAttackPosition(new Vector3(targetX,
            Mathf.Max(start.y, bodyHome.y) + Mathf.Max(0f, slamRiseHeight), bodyHome.z));
        Vector3 strike = ClampNormalAttackPosition(new Vector3(peak.x,
            sweepWorldY - Mathf.Min(leftOffset.y, rightOffset.y), bodyHome.z));
        strike.y = Mathf.Min(strike.y, peak.y);
        // Forearms fold ahead of the upper arms on the way up; the shoulder
        // follows in depth, rather than swinging in the 2D plane.
        float rise = Mathf.Max(0.01f, slamRiseTime);
        for (float elapsed = 0f; CanBodyAttack; elapsed += Time.deltaTime)
        {
            float p = Mathf.Clamp01(elapsed / rise);
            float f = Mathf.SmoothStep(0f, 1f, p);
            float fold = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 1.25f));
            transform.position = Vector3.Lerp(start, peak, f);
            DepthSlamPose(slamUpperPitch * f, slamForePitch * fold);
            if (p >= 1f) break;
            yield return null;
        }
        if (CanBodyAttack && logAttackPatterns)
            Debug.Log("[Boss V16] Slam peak: left wrist Y=" + leftArm.position.y.ToString("F2") +
                ", right wrist Y=" + rightArm.position.y.ToString("F2") +
                ", initial silhouette top Y=" + (transform.position.y + initialVisualMax.y).ToString("F2"), this);
        if (CanBodyAttack && !slamReachWarningShown &&
            Mathf.Min(leftArm.position.y, rightArm.position.y) < transform.position.y + initialVisualMax.y - 0.05f)
        {
            slamReachWarningShown = true;
            Debug.LogWarning("Boss slam: arm reach is below the top of the initial silhouette. Increase calibrated arm reach or adjust shoulder height; depth motion does not stretch bones.", this);
        }
        if (CanBodyAttack && slamPeakHold > 0f) yield return new WaitForSeconds(slamPeakHold);
        if (!CanBodyAttack) { ClearDepthSlam(); ResetArms(); bodyAttackActive = false; yield break; }
        float duration = Mathf.Max(0.01f, bodyDropTime);
        for (float elapsed = 0f; CanBodyAttack; elapsed += Time.deltaTime)
        {
            float p = Mathf.Clamp01(elapsed / duration);
            float f = p * p;
            // Upper arm drives the strike, forearm follows a fraction later.
            float shoulderDrive = Mathf.Clamp01(f + 0.16f * Mathf.Sin(Mathf.PI * f));
            transform.position = Vector3.Lerp(peak, strike, f);
            DepthSlamPose(slamUpperPitch * (1f - shoulderDrive), slamForePitch * (1f - f));
            if (p >= 1f) break;
            yield return null;
        }
        ClearDepthSlam();
        ResetArms();
        if (CanBodyAttack && (InRange(leftArm) || InRange(rightArm)))
            ApplyArmDamage(aimArm);
        if (CanBodyAttack && impactHold > 0f) yield return new WaitForSeconds(impactHold);
        if (CanBodyAttack)
        {
            // Stage 3: lift first, then drift back slowly, retaining neutral arm pose.
            Vector3 low = transform.position;
            float recovery = Mathf.Max(0.01f, armReturnTime);
            for (float elapsed = 0f; CanBodyAttack; elapsed += Time.deltaTime)
            {
                float p = Mathf.Clamp01(elapsed / recovery);
                float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / 0.7f));
                float sideways = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(slamRecoverySideDelay, 1f, p));
                transform.position = new Vector3(Mathf.Lerp(low.x, bodyHome.x, sideways),
                    Mathf.Lerp(low.y, bodyHome.y, up), bodyHome.z);
                if (p >= 1f) break;
                yield return null;
            }
        }
        bodyAttackActive = false;
    }

    private IEnumerator SweepPair()
    {
        if (!CanBodyAttack) yield break;
        yield return Sweep(true);
        if (!CanBodyAttack)
        {
            Debug.LogWarning("[Boss V17] Reverse sweep cancelled: player dead/inactive or boss left Phase1.", this);
            yield break;
        }
        yield return new WaitForSeconds(0.5f);
        if (!CanBodyAttack)
        {
            Debug.LogWarning("[Boss V17] Reverse sweep cancelled during interval: player dead/inactive or boss left Phase1.", this);
            yield break;
        }
        yield return Sweep(false);
    }

    private IEnumerator Sweep(bool right)
    {
        if (!CanBodyAttack) yield break;
        string side = right ? "RIGHT" : "LEFT";
        Debug.Log("[Boss V17] Sweep attempt: " + (right ? "RIGHT -> LEFT" : "LEFT -> RIGHT"), this);
        if (!leftArm || !rightArm)
        {
            Debug.LogError("[Boss V17] Sweep requires both Left Arm and Right Arm targets.", this);
            yield break;
        }
        ClearDepthSlam();
        BossMechaArmRig rig = right ? rightRig : leftRig;
        Transform arm = right ? rightArm : leftArm;
        if (!rig || !rig.isActiveAndEnabled || rig.HandTarget != arm)
        {
            ResolveArmRigs();
            rig = right ? rightRig : leftRig;
        }
        if (!rig || !rig.isActiveAndEnabled || !arm.gameObject.activeInHierarchy || rig.HandTarget != arm || !rig.ShoulderPivot)
        {
            Debug.LogError("[Boss V17] " + side + " sweep skipped: check active arm, rig, Hand Target and Shoulder Pivot.", this);
            yield break;
        }
        if (arenaWideSweep) yield return ArenaSweep(right);
        else yield return LocalSweep(right);
    }

    private IEnumerator ArenaSweep(bool right)
    {
        Transform arm = right ? rightArm : leftArm;
        BossMechaArmRig rig = right ? rightRig : leftRig;
        if (!rig || !arm || !arm.parent)
        { Debug.LogError("[Boss V16] " + (right ? "Right" : "Left") + " sweep skipped: arm rig or target missing.", this); yield break; }
        Vector3 home = right ? rightHome : leftHome;
        if (!rig.TryGetPose(arm.parent.TransformPoint(home), out Vector2 shoulder, out Vector2 elbow, out Vector2 wrist))
        { Debug.LogError("[Boss V16] " + (right ? "Right" : "Left") + " sweep skipped: rig pose could not be calculated.", this); yield break; }
        Vector2 shoulderOffset = shoulder - (Vector2)transform.position;
        Vector2 elbowOffset = elbow - shoulder, wristOffset = wrist - shoulder;
        float side = right ? 1f : -1f;
        // Angles are measured from straight down in the wide version so a manually
        // posed inward hand does not produce an upwards follow-through.
        float neutralAngle = Mathf.Atan2(wristOffset.y, wristOffset.x) * Mathf.Rad2Deg;
        float arc = Mathf.Clamp(sweepArcAngle, 25f, 65f);
        float outward = -90f + side * arc;
        float inward = -90f - side * arc;
        float startAngle = Mathf.DeltaAngle(neutralAngle, outward);
        float endAngle = startAngle + Mathf.DeltaAngle(outward, inward);
        float counterPose = 0f; // V18: keep the non-attacking arm in its authored home pose.
        GetArenaSweepLimits(out float leftEdge, out float rightEdge);
        float startX = right ? rightEdge : leftEdge;
        float endX = right ? leftEdge : rightEdge;
        Vector3 start = ArenaSweepRootPose(startAngle, startX, shoulderOffset, elbowOffset, wristOffset, leftEdge, rightEdge);
        bodyAttackActive = true;
        // The preparation and recovery have their own bounded arena movement.
        // Normal attack clamps remain unchanged for slam/grab.
        yield return MoveBody(start, bodyWindupTime, right ? counterPose : startAngle,
            right ? startAngle : counterPose, false, true);
        if (!CanBodyAttack) { bodyAttackActive = false; yield break; }
        if (sweepPoseHold > 0f) yield return new WaitForSeconds(sweepPoseHold);
        if (!CanBodyAttack) { bodyAttackActive = false; yield break; }
        if (!rig.TryGetPose(arm.position, out Vector2 ps, out Vector2 pe, out Vector2 pw))
        { Debug.LogError("[Boss V17] " + (right ? "RIGHT" : "LEFT") + " sweep: windup pose failed.", this); yield return MoveBody(bodyHome, armReturnTime, 0f, 0f, false, true); bodyAttackActive = false; yield break; }
        bool hit = false;
        float duration = Mathf.Max(0.05f, sweepTravelTime);
        float elapsed = 0f;
        while (CanBodyAttack)
        {
            float p = Mathf.Clamp01(elapsed / duration);
            float f = Mathf.SmoothStep(0f, 1f, p);
            float armProgress = Mathf.Clamp01(p - sweepArmLag * Mathf.Sin(p * Mathf.PI));
            float angle = Mathf.Lerp(startAngle, endAngle, Mathf.SmoothStep(0f, 1f, armProgress));
            float reach = Mathf.Lerp(1f, Mathf.Clamp(sweepMiddleReach, 0.75f, 1f), Mathf.Sin(p * Mathf.PI));
            float wristX = Mathf.Lerp(startX, endX, f);
            float other = 0f; // V18: no counter-arm rotation during the sweep.
            SetArmAngles(right ? other : angle, right ? angle : other, right ? 1f : reach, right ? reach : 1f);
            // Solve the actual bent arm before positioning the body; this prevents
            // the wrist from lifting during the sweep as the elbow folds.
            if (rig.TryGetPose(arm.position, out Vector2 sa, out Vector2 se, out Vector2 sw))
                transform.position = ArenaSweepRootPose(0f, wristX, sa - (Vector2)transform.position,
                    se - sa, sw - sa, leftEdge, rightEdge);
            else
                transform.position = ArenaSweepRootPose(angle, wristX, shoulderOffset, elbowOffset,
                    wristOffset, leftEdge, rightEdge, reach);
            if (rig.TryGetPose(arm.position, out Vector2 ns, out Vector2 ne, out Vector2 nw))
            {
                // Test the entire swept upper arm, forearm and wrist, not just the hand.
                if (!IsAnimationTest && PlayerAlive && !hit && SweepHits(player.transform.position, ps, pe, pw, ns, ne, nw))
                { ApplyArmDamage(arm); hit = true; }
                ps = ns; pe = ne; pw = nw;
            }
            if (p >= 1f) break;
            yield return null;
            elapsed += Time.deltaTime;
        }
        if (CanBodyAttack) yield return FinishSweep(right, true);
        bodyAttackActive = false;
        if (CanBodyAttack) Debug.Log("[Boss V17] Sweep completed: " + (right ? "RIGHT -> LEFT" : "LEFT -> RIGHT"), this);
    }

    private void GetLowSweepAngles(float side, float neutralAngle, out float startAngle, out float endAngle)
    {
        // A shallow arc around vertical down. No upward follow-through during travel.
        float low = Mathf.Clamp(sweepGroundSwingAngle, 0f, 25f);
        float outward = -90f + side * Mathf.Min(low, Mathf.Abs(sweepWindbackAngle));
        float inward = -90f - side * Mathf.Min(low, Mathf.Abs(sweepFollowThroughAngle));
        startAngle = Mathf.DeltaAngle(neutralAngle, outward);
        endAngle = startAngle + Mathf.DeltaAngle(outward, inward);
    }

    private IEnumerator FinishSweep(bool right, bool wide)
    {
        // All sweep damage has already been evaluated. The end lift is visual recovery.
        if (!CanBodyAttack) yield break;
        float side = right ? 1f : -1f;
        float finish = Mathf.Min(Mathf.Clamp(sweepFinishLiftAngle, 0f, 80f),
            85f - (wide ? Mathf.Clamp(sweepArcAngle, 25f, 65f) : Mathf.Clamp(sweepGroundSwingAngle, 0f, 25f)));
        float l = leftAngle, r = rightAngle;
        if (right) r -= side * finish; else l -= side * finish;
        // Keep the root at the far end while the attacking arm alone lifts.
        // For local sweeps this pose is already inside the normal movement bounds.
        yield return MoveBody(transform.position, sweepFinishLiftTime, l, r, false, wide);
        if (CanBodyAttack && impactHold > 0f) yield return new WaitForSeconds(impactHold);
        if (!CanBodyAttack) yield break;
        Vector3 lifted = transform.position;
        lifted.y = Mathf.Max(lifted.y, Mathf.Min(bodyHome.y, lifted.y + Mathf.Max(0f, recoveryLift)));
        yield return MoveBody(lifted, armReturnTime * 0.4f, l, r, false, wide);
        yield return MoveBody(bodyHome, armReturnTime * 0.6f, 0f, 0f, false, wide);
    }

    private void GetArenaSweepLimits(out float left, out float right)
    {
        // Prefer explicit floor-side markers; rain markers are a convenient fallback.
        Transform a = sweepLeftLimit ? sweepLeftLimit : rainLeft;
        Transform b = sweepRightLimit ? sweepRightLimit : rainRight;
        if (a && b)
        {
            left = Mathf.Min(a.position.x, b.position.x);
            right = Mathf.Max(a.position.x, b.position.x);
        }
        else
        {
            float half = Mathf.Max(1f, sweepFallbackHalfWidth);
            left = bodyHome.x - half;
            right = bodyHome.x + half;
            if (a) left = a.position.x;
            if (b) right = b.position.x;
        }
        if (right <= left + 0.1f)
        { left = bodyHome.x - 1f; right = bodyHome.x + 1f; }
        float pad = Mathf.Min(Mathf.Max(0f, sweepEdgePadding), (right - left) * 0.45f);
        left += pad;
        right -= pad;
    }

    private Vector3 ArenaSweepRootPose(float angle, float wristX, Vector2 shoulder, Vector2 elbow, Vector2 wrist, float left, float right, float reach = 1f)
    {
        Quaternion q = Quaternion.Euler(0f, 0f, angle);
        Vector2 e = q * (Vector3)elbow, w = q * (Vector3)(wrist * reach);
        // Place the root so the attacking wrist tracks the selected horizontal path.
        // Never scale or stretch the arm to reach an endpoint.
        float minX = left, maxX = right;
        float maxY = bodyHome.y + Mathf.Max(0f, normalAttackMaxRise);
        if (arenaCamera && arenaCamera.orthographic)
        {
            float half = arenaCamera.orthographicSize * arenaCamera.aspect;
            float margin = Mathf.Min(Mathf.Max(0f, sweepRootCameraMargin), half * 0.9f);
            float cx = arenaCamera.transform.position.x;
            float camLeft = cx - half + margin, camRight = cx + half - margin;
            minX = Mathf.Max(left, Mathf.Min(bodyHome.x, camLeft));
            maxX = Mathf.Min(right, Mathf.Max(bodyHome.x, camRight));
            if (minX > maxX) { minX = Mathf.Min(bodyHome.x, camLeft); maxX = Mathf.Max(bodyHome.x, camRight); }
            maxY = Mathf.Min(maxY, Mathf.Max(bodyHome.y, arenaCamera.transform.position.y + arenaCamera.orthographicSize
                - Mathf.Max(0f, normalAttackCameraMargin) - initialVisualMax.y));
        }
        float minY = Mathf.Max(bodyHome.y - Mathf.Max(0f, sweepMaxLowering), sweepWorldY + Mathf.Max(0f, sweepBodyClearance));
        minY = Mathf.Min(minY, maxY);
        float lowest = shoulder.y + Mathf.Min(0f, Mathf.Min(e.y, w.y));
        float y = Mathf.Clamp(sweepWorldY - lowest, minY, maxY);
        return new Vector3(Mathf.Clamp(wristX - shoulder.x - w.x, minX, maxX), y, bodyHome.z);
    }

    private IEnumerator LocalSweep(bool right)
    {
        if (!CanBodyAttack || !leftArm || !rightArm) yield break;
        Transform arm = right ? rightArm : leftArm;
        BossMechaArmRig rig = right ? rightRig : leftRig;
        if (!rig) { Debug.LogWarning("Sweep requires a configured arm rig", this); yield break; }
        float side = right ? 1f : -1f;
        // A planar arc around the shoulder: draw back, pass low across the body,
        // then follow through. The arm lengths are calibrated once and never stretch.
        Vector3 home = right ? rightHome : leftHome;
        Vector2 neutralHand = arm.parent.TransformPoint(home);
        if (!rig.TryGetPose(neutralHand, out Vector2 shoulder, out Vector2 elbow, out Vector2 wrist))
        { Debug.LogError("[Boss V17] " + (right ? "RIGHT" : "LEFT") + " local sweep: neutral pose failed.", this); yield break; }
        Vector2 elbowOffset = elbow - shoulder, wristOffset = wrist - shoulder;
        Vector2 shoulderOffset = shoulder - (Vector2)transform.position;
        float neutralAngle = Mathf.Atan2(wristOffset.y, wristOffset.x) * Mathf.Rad2Deg;
        GetLowSweepAngles(side, neutralAngle, out float startAngle, out float endAngle);
        float counterPose = 0f; // V18: keep the non-attacking arm in its authored home pose.
        float halfTravel = Mathf.Min(1f, Mathf.Max(0f, sweepBodyTravel)) * 0.5f;
        Vector3 start = SweepRootPose(startAngle, side * halfTravel, shoulderOffset, elbowOffset, wristOffset);
        bodyAttackActive = true;
        yield return MoveBody(start, bodyWindupTime, right ? counterPose : startAngle, right ? startAngle : counterPose);
        yield return new WaitForSeconds(Mathf.Max(0f, sweepPoseHold));
        bool hit = false;
        if (!rig.TryGetPose(arm.position, out Vector2 ps, out Vector2 pe, out Vector2 pw))
        { Debug.LogError("[Boss V17] " + (right ? "RIGHT" : "LEFT") + " local sweep: windup pose failed.", this); yield return ReturnBody(); bodyAttackActive = false; yield break; }
        float duration = Mathf.Max(0.05f, sweepTravelTime);
        for (float t = 0f; t < duration && CanBodyAttack; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / duration);
            float f = Mathf.SmoothStep(0f, 1f, p);
            float angle = Mathf.Lerp(startAngle, endAngle, f);
            transform.position = SweepRootPose(angle, Mathf.Lerp(side * halfTravel, -side * halfTravel, f), shoulderOffset, elbowOffset, wristOffset);
            SetArmAngles(right ? Mathf.Lerp(counterPose, 0f, f) : angle, right ? angle : Mathf.Lerp(counterPose, 0f, f));
            if (rig.TryGetPose(arm.position, out Vector2 ns, out Vector2 ne, out Vector2 nw))
            {
                if (!IsAnimationTest && PlayerAlive && !hit && SweepHits(player.transform.position, ps, pe, pw, ns, ne, nw))
                { ApplyArmDamage(arm); hit = true; }
                ps = ns; pe = ne; pw = nw;
            }
            yield return null;
        }
        if (CanBodyAttack)
        {
            transform.position = SweepRootPose(endAngle, -side * halfTravel, shoulderOffset, elbowOffset, wristOffset);
            SetArmAngles(right ? 0f : endAngle, right ? endAngle : 0f);
            if (!IsAnimationTest && PlayerAlive && !hit && rig.TryGetPose(arm.position, out Vector2 ns, out Vector2 ne, out Vector2 nw)
                && SweepHits(player.transform.position, ps, pe, pw, ns, ne, nw)) ApplyArmDamage(arm);
        }
        if (CanBodyAttack) yield return FinishSweep(right, false);
        bodyAttackActive = false;
        if (CanBodyAttack) Debug.Log("[Boss V17] Sweep completed: " + (right ? "RIGHT -> LEFT" : "LEFT -> RIGHT"), this);
    }

    private Vector3 SweepRootPose(float angle, float xOffset, Vector2 shoulder, Vector2 elbow, Vector2 wrist)
    {
        Quaternion q = Quaternion.Euler(0f, 0f, angle);
        Vector2 e = q * (Vector3)elbow, w = q * (Vector3)wrist;
        // Keep the lowest part of the attacking arm near the authored ground-height line.
        float lowest = shoulder.y + Mathf.Min(0f, Mathf.Min(e.y, w.y));
        // Compensate for the shallow rotation to keep the lowest link near the ground.
        float lowPose = Mathf.Max(bodyHome.y - Mathf.Max(0f, sweepMaxLowering), sweepWorldY + Mathf.Max(0f, sweepBodyClearance));
        float y = Mathf.Max(lowPose, sweepWorldY - lowest);
        return ClampNormalAttackPosition(new Vector3(bodyHome.x + xOffset, y, bodyHome.z));
    }

    private bool SweepHits(Vector2 p, Vector2 ps, Vector2 pe, Vector2 pw, Vector2 ns, Vector2 ne, Vector2 nw)
    {
        return SweptLinkHit(p, ps, pe, ns, ne) || SweptLinkHit(p, pe, pw, ne, nw)
            || DistanceToSegment(p, pw, nw) <= Mathf.Max(0.01f, sweepArmRadius * 1.5f);
    }

    // Swept capsule approximation: both link positions, both moving ends, and the enclosed area.
    private bool SweptLinkHit(Vector2 p, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        float radius = Mathf.Max(0.01f, sweepArmRadius);
        return DistanceToSegment(p, a, b) <= radius || DistanceToSegment(p, c, d) <= radius
            || DistanceToSegment(p, a, c) <= radius || DistanceToSegment(p, b, d) <= radius
            || InTriangle(p, a, b, d) || InTriangle(p, a, d, c);
    }
    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        if (Mathf.Abs(Cross(b - a, c - a)) < 0.00001f) return false;
        float x = Cross(b - a, p - a), y = Cross(c - b, p - b), z = Cross(a - c, p - c);
        return (x >= 0f && y >= 0f && z >= 0f) || (x <= 0f && y <= 0f && z <= 0f);
    }

    private IEnumerator Grab(Transform arm)
    {
        if (!arm || !carrier || !CanBodyAttack) yield break;
        bodyAttackActive = true;
        Vector3 target = BodyPositionForHand(arm, player.transform.position);
        yield return MoveBody(target + Vector3.up * Mathf.Max(0.5f, sweepWindupHeight), bodyWindupTime,
            arm == leftArm ? -windupArmAngle : 0f, arm == rightArm ? windupArmAngle : 0f);
        yield return new WaitForSeconds(0.4f);
        yield return MoveBody(target, bodyDropTime, 0f, 0f, true);
        bool grabbed = CanBodyAttack && InRange(arm) && carrier.BeginGrab(arm);
        // Return to the normal hover position with the player in the hand.
        yield return ReturnBody();
        if (grabbed)
        {
            for (int i = 0; i < 3 && CanBodyAttack; i++)
            {
                SpawnHoming();
                yield return new WaitForSeconds(0.65f);
            }
            carrier.EndGrab();
        }
        bodyAttackActive = false;
    }

    private IEnumerator ReturnBody()
    {
        // Lift vertically before drifting back; never drag the hands through the floor.
        Vector3 lifted = transform.position;
        lifted.y = Mathf.Min(bodyHome.y, lifted.y + Mathf.Max(0f, recoveryLift));
        yield return MoveBody(lifted, armReturnTime * 0.4f);
        yield return MoveBody(bodyHome, armReturnTime * 0.6f);
    }

    private IEnumerator MoveBody(Vector3 target, float duration, float endLeft = 0f,
        float endRight = 0f, bool acceleratingStrike = false, bool arenaSweepMove = false,
        float endLeftReach = 1f, float endRightReach = 1f)
    {
        if (!arenaSweepMove) target = ClampNormalAttackPosition(target);
        Vector3 start = transform.position;
        float startLeft = leftAngle, startRight = rightAngle;
        float startLeftReach = leftReach, startRightReach = rightReach;
        duration = Mathf.Max(0.01f, duration);
        for (float t = 0f; t < duration && CanBodyAttack; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / duration);
            float f = acceleratingStrike ? p * p : Mathf.SmoothStep(0f, 1f, p);
            transform.position = Vector3.Lerp(start, target, f);
            SetArmAngles(Mathf.Lerp(startLeft, endLeft, f), Mathf.Lerp(startRight, endRight, f),
                Mathf.Lerp(startLeftReach, endLeftReach, f), Mathf.Lerp(startRightReach, endRightReach, f));
            yield return null;
        }
        if (CanBodyAttack)
        {
            transform.position = target;
            SetArmAngles(endLeft, endRight, endLeftReach, endRightReach);
        }
    }

    // Cache the starting visible size, in world units relative to the Boss root.
    // These limits are intentionally not used by the arena laser or phase transition.
    private void CacheNormalAttackBounds()
    {
        initialVisualMin = initialVisualMax = Vector2.zero;
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
        {
            if (!sr.enabled || !sr.sprite) continue;
            initialVisualMin = Vector2.Min(initialVisualMin, (Vector2)(sr.bounds.min - bodyHome));
            initialVisualMax = Vector2.Max(initialVisualMax, (Vector2)(sr.bounds.max - bodyHome));
        }
    }

    private Vector3 ClampNormalAttackPosition(Vector3 target)
    {
        float minX = bodyHome.x - Mathf.Max(0f, normalAttackMaxHorizontalTravel);
        float maxX = bodyHome.x + Mathf.Max(0f, normalAttackMaxHorizontalTravel);
        float minY = bodyHome.y - Mathf.Max(0f, normalAttackMaxDrop);
        float maxY = bodyHome.y + Mathf.Max(0f, normalAttackMaxRise);
        if (arenaCamera && arenaCamera.orthographic)
        {
            float halfHeight = arenaCamera.orthographicSize;
            float halfWidth = halfHeight * arenaCamera.aspect;
            Vector3 cameraPos = arenaCamera.transform.position;
            float margin = Mathf.Max(0f, normalAttackCameraMargin);
            // Keep the initial silhouette within the view whenever possible.
            // Include the home position so a tightly framed boss never snaps on return.
            minX = Mathf.Max(minX, Mathf.Min(bodyHome.x, cameraPos.x - halfWidth + margin - initialVisualMin.x));
            maxX = Mathf.Min(maxX, Mathf.Max(bodyHome.x, cameraPos.x + halfWidth - margin - initialVisualMax.x));
            maxY = Mathf.Min(maxY, Mathf.Max(bodyHome.y, cameraPos.y + halfHeight - margin - initialVisualMax.y));
        }
        target.x = Mathf.Clamp(target.x, minX, maxX);
        target.y = Mathf.Clamp(target.y, minY, maxY);
        target.z = bodyHome.z;
        return target;
    }

    private void UpdateHover()
    {
        if (bodyAttackActive || State == BossState.Transition || State == BossState.Dead) return;
        if (State == BossState.Phase2)
        {
            UpdatePhase2Movement();
            return;
        }
        float wave = Time.time * Mathf.Max(0f, hoverFrequency) * Mathf.PI * 2f;
        Vector3 home = bodyHome;
        float y = Mathf.Sin(wave) * hoverHeight;
        if (State == BossState.Stunned) y = -stunnedDrop + y * 0.2f;
        float blend = 1f - Mathf.Exp(-7f * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, home + Vector3.up * y, blend);
        if (State == BossState.Phase1)
            SetArmAngles(Mathf.Lerp(leftAngle, Mathf.Sin(wave + 0.8f) * idleArmAngle, blend),
                         Mathf.Lerp(rightAngle, -Mathf.Sin(wave + 1.5f) * idleArmAngle, blend));
        else if (State != BossState.Phase2) SetArmAngles(Mathf.Lerp(leftAngle, 0f, blend), Mathf.Lerp(rightAngle, 0f, blend));
    }

    private void UpdatePhase2Movement()
    {
        float elapsed = Mathf.Max(0f, Time.time - phase2StartedAt);
        float wave = elapsed * Mathf.PI * 2f / Mathf.Max(0.1f, phase2MovePeriod);
        float easeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 1f));
        // Return to the center while the core is open, so melee attacks remain practical.
        float amount = coreOpen ? 0f : easeIn;
        Vector3 target = phase2Home + new Vector3(
            Mathf.Sin(wave) * Mathf.Max(0f, phase2HorizontalMove) * amount,
            Mathf.Sin(wave * 2f) * Mathf.Max(0f, phase2VerticalMove) * amount, 0f);
        // Only constrain the additional drift; keep the authored Phase2BossPoint as the home.
        if (arenaCamera && arenaCamera.orthographic)
        {
            Vector2 low = Vector2.zero, high = Vector2.zero;
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
            {
                if (!sr.enabled || !sr.sprite) continue;
                low = Vector2.Min(low, (Vector2)(sr.bounds.min - transform.position));
                high = Vector2.Max(high, (Vector2)(sr.bounds.max - transform.position));
            }
            Vector3 cam = arenaCamera.transform.position;
            float h = arenaCamera.orthographicSize, w = h * arenaCamera.aspect;
            float margin = Mathf.Max(0f, normalAttackCameraMargin);
            target.x = Mathf.Clamp(target.x,
                Mathf.Min(phase2Home.x, cam.x - w + margin - low.x),
                Mathf.Max(phase2Home.x, cam.x + w - margin - high.x));
            target.y = Mathf.Clamp(target.y,
                Mathf.Min(phase2Home.y, cam.y - h + margin - low.y),
                Mathf.Max(phase2Home.y, cam.y + h - margin - high.y));
        }
        float blend = 1f - Mathf.Exp(-5f * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, target, blend);
    }

    private void SetArmAngles(float l, float r, float lReach = 1f, float rReach = 1f)
    {
        leftAngle = l; rightAngle = r;
        leftReach = lReach; rightReach = rReach;
        RotateHandAroundShoulder(leftArm, leftShoulder, leftHome, l, lReach);
        RotateHandAroundShoulder(rightArm, rightShoulder, rightHome, r, rReach);
    }

    private static void RotateHandAroundShoulder(Transform hand, Transform shoulder, Vector3 home, float angle, float reach)
    {
        if (!hand) return;
        if (!shoulder || !hand.parent) { hand.localPosition = home; return; }
        Vector3 pivot = hand.parent.InverseTransformPoint(shoulder.position);
        Vector3 offset = home - pivot;
        Vector3 rotated = Quaternion.Euler(0f, 0f, angle) * (offset * Mathf.Clamp(reach, 0.75f, 1f));
        Vector3 target = pivot + rotated;
        target.z = home.z;
        hand.localPosition = target;
    }

    private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        float t = d.sqrMagnitude > 0.00001f ? Mathf.Clamp01(Vector2.Dot(point - a, d) / d.sqrMagnitude) : 0f;
        return Vector2.Distance(point, a + d * t);
    }

    private bool InRange(Transform arm) => PlayerAlive && Vector2.Distance(arm.position, player.transform.position) <= armHitRadius;
    private void OnDisable()
    {
        ClearDepthSlam();
        ShowLaserWarning(false);
        HideLaserBeam();
        if (carrier) carrier.EndGrab();
    }
    private void ResetArms() { SetArmAngles(0f, 0f); }
    private static void SetActive(GameObject obj, bool value) { if (obj) obj.SetActive(value); }
}

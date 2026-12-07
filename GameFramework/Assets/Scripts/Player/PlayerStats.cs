using UnityEngine;
using System;

public class PlayerStats : MonoBehaviour, IDamageable
{
    public static PlayerStats Instance { get; private set; }

    private PlayerMovement playerMovement;
    //게임 오버
    [SerializeField] private GameObject gameOverPanel;

    [Header("기본 스탯 (사망 시 돌아갈 초기값)")]
    [SerializeField] private int baseLevel = 1;
    [SerializeField] private int baseMaxHealth = 100;
    [SerializeField] private float baseAttackBonus = 0f; // 기본 추가 공격력 (또는 기본 공격력)

    [Header("레벨 업 당 상승량")]
    [SerializeField] private int healthIncreasePerLevel = 20;
    [SerializeField] private float attackIncreasePerLevel = 5f;

    [Header("현재 스탯 (인스펙터 확인용)")]
    public int currentLevel;
    [SerializeField] private int maxHealth = 100;
    public float currentAttackBonus;

    [Header("스태미나")]
    [Min(0f)]
    [SerializeField] private float maxStamina = 100f;

    [Min(0f)]
    [SerializeField] private float staminaRecoveryPerSecond = 20f;

    [Min(0f)]
    [SerializeField] private float staminaRecoveryDelay = 1.5f;


    // 런 시작 시점의 스탯 저장
    private float initialMaxStamina;

    private float initialCriticalChanceBonus;
    private float initialCriticalDamageBonus;

    private float initialSlashDamageBonus;
    private float initialPierceDamageBonus;
    private float initialBluntDamageBonus;

    private int currentHealth;
    private float currentStamina;
    private float staminaRecoveryTimer;

    private PlayerDodge playerDodge;
    private PlayerState playerState;
    private PlayerGuard playerGuard;

    private bool isDead;

    // =========================================
    // 사망 데이터
    // =========================================
    [Header("사망 데이터 (인스펙터 확인용)")]
    public int currentDeathCount = 0;

    // =========================================
    // 장비 보너스 스탯
    // =========================================
    private int equipHealthBonus = 0;
    private float equipStaminaBonus = 0f;
    private float equipCritChance = 0f;
    private float equipCritDamage = 0f;
    private float equipSlash = 0f;
    private float equipPierce = 0f;
    private float equipBlunt = 0f;

    // =========================================
    // 기본 스탯 + 장비 보너스
    // =========================================
    public int MaxHealth => maxHealth + equipHealthBonus;
    public int CurrentHealth => currentHealth;
    public bool IsDead => isDead;

    public float MaxStamina => maxStamina + equipStaminaBonus;
    public float CurrentStamina => currentStamina;

    public float StaminaRatio =>
        MaxStamina > 0f ? currentStamina / MaxStamina : 0f;

    public event Action<float, float> OnStaminaChanged;

    // =========================================
    // Detection
    // =========================================
    [Header("Detection")]
    public float SoundPower = 10f;

    // =========================================
    // Critical
    // =========================================
    [Header("Critical Stats")]
    [Tooltip("모든 공격에 적용되는 추가 크리티컬 확률")]
    [Range(0f, 1f)]
    [SerializeField] private float criticalChanceBonus = 0f;

    [Tooltip("크리티컬 발생 시 추가 피해량. 0.5 = 50%")]
    [Min(0f)]
    [SerializeField] private float criticalDamageBonus = 0.5f;

    public float CriticalChanceBonus => criticalChanceBonus + equipCritChance;
    public float CriticalDamageBonus => criticalDamageBonus + equipCritDamage;

    // =========================================
    // Attack Type Damage Bonuses
    // =========================================
    [Header("Attack Type Damage Bonus")]
    [Tooltip("베기 피해 증가. 0.2 = 20%")]
    [Min(0f)]
    [SerializeField] private float slashDamageBonus = 0f;

    [Tooltip("찌르기 피해 증가. 0.2 = 20%")]
    [Min(0f)]
    [SerializeField] private float pierceDamageBonus = 0f;

    [Tooltip("타격 피해 증가. 0.2 = 20%")]
    [Min(0f)]
    [SerializeField] private float bluntDamageBonus = 0f;

    public float SlashDamageBonus => slashDamageBonus + equipSlash;
    public float PierceDamageBonus => pierceDamageBonus + equipPierce;
    public float BluntDamageBonus => bluntDamageBonus + equipBlunt;

    // =========================================
    // Awake
    // =========================================
    private void Awake()
    {
        // 싱글톤 처리 (씬이 넘어가도 유지)
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        playerDodge = GetComponent<PlayerDodge>();
        playerState = GetComponent<PlayerState>();
        playerGuard = GetComponent<PlayerGuard>();

        playerMovement = GetComponent<PlayerMovement>();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        // 초기 스탯 저장
        initialMaxStamina = maxStamina;

        initialCriticalChanceBonus = criticalChanceBonus;
        initialCriticalDamageBonus = criticalDamageBonus;

        initialSlashDamageBonus = slashDamageBonus;
        initialPierceDamageBonus = pierceDamageBonus;
        initialBluntDamageBonus = bluntDamageBonus;



        ResetStats();
    }

    // =========================================
    // Start
    // =========================================
    private void Start()
    {
        currentDeathCount = PlayerPrefs.GetInt("DeathCount", 0);
        Debug.Log($"현재 누적 사망 횟수: {currentDeathCount}");
    }

    // =========================================
    // Update
    // =========================================
    private void Update()
    {
        UpdateStaminaRecovery();

        // 테스트용: F12를 누르면 사망 횟수를 0으로 초기화
        if (Input.GetKeyDown(KeyCode.F12))
        {
            ResetDeathCount();
        }
    }

    // =========================================
    // Level Up & Reset Stats
    // =========================================
    public void LevelUp()
    {
        currentLevel++;
        maxHealth += healthIncreasePerLevel;
        currentAttackBonus += attackIncreasePerLevel;

        // 레벨 업 시 체력 및 스태미나 전체 회복
        currentHealth = MaxHealth;
        currentStamina = MaxStamina;
        NotifyStaminaChanged();

        Debug.Log($"레벨 업! Lv.{currentLevel} | 최대 체력: {MaxHealth} | 추가 공격력: {currentAttackBonus}");
    }

    public void ResetStats()
    {
        isDead = false;
        gameObject.SetActive(true);

        currentLevel = baseLevel;
        maxHealth = baseMaxHealth;
        currentAttackBonus = baseAttackBonus;

        maxStamina = initialMaxStamina;

        criticalChanceBonus = initialCriticalChanceBonus;
        criticalDamageBonus = initialCriticalDamageBonus;

        slashDamageBonus = initialSlashDamageBonus;
        pierceDamageBonus = initialPierceDamageBonus;
        bluntDamageBonus = initialBluntDamageBonus;

        // 장비 보너스 초기화
        equipHealthBonus = 0;
        equipStaminaBonus = 0f;

        equipCritChance = 0f;
        equipCritDamage = 0f;

        equipSlash = 0f;
        equipPierce = 0f;
        equipBlunt = 0f;

        currentHealth = MaxHealth;
        currentStamina = MaxStamina;

        staminaRecoveryTimer = 0f;

        NotifyStaminaChanged();
        if (playerState != null)
        {
            // Idle 등 기본 상태가 있다면 여기서 초기화 (예: PlayerStateType.Idle)
            // playerState.SetState(PlayerStateType.Idle); 
        }

        if (playerState != null)
        {
            playerState.ResetState();
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

    }
        
    

    // =========================================
    // Equipment
    // =========================================
    public void ApplyEquipmentBonuses(
        int hBonus,
        float sBonus,
        float ccBonus,
        float cdBonus,
        float slBonus,
        float piBonus,
        float blBonus)
    {
        equipHealthBonus = hBonus;
        equipStaminaBonus = sBonus;
        equipCritChance = ccBonus;
        equipCritDamage = cdBonus;
        equipSlash = slBonus;
        equipPierce = piBonus;
        equipBlunt = blBonus;

        if (currentStamina > MaxStamina)
            currentStamina = MaxStamina;

        if (currentHealth > MaxHealth)
            currentHealth = MaxHealth;

        NotifyStaminaChanged();
    }

    // =========================================
    // Stamina Recovery & Usage
    // =========================================
    private void UpdateStaminaRecovery()
    {
        if (isDead || currentStamina >= MaxStamina)
            return;

        if (staminaRecoveryTimer > 0f)
        {
            staminaRecoveryTimer = Mathf.Max(0f, staminaRecoveryTimer - Time.deltaTime);
            return;
        }

        if (playerState != null && playerState.Is(PlayerStateType.Attack))
            return;

        float previousStamina = currentStamina;
        currentStamina = Mathf.Min(currentStamina + staminaRecoveryPerSecond * Time.deltaTime, MaxStamina);

        if (!Mathf.Approximately(previousStamina, currentStamina))
            NotifyStaminaChanged();
    }

    public bool CanUseStamina(float amount)
    {
        if (isDead || amount < 0f) return false;
        return currentStamina >= amount;
    }

    public bool TryConsumeStamina(float amount)
    {
        if (!CanUseStamina(amount)) return false;
        if (amount <= 0f) return true;

        currentStamina -= amount;
        staminaRecoveryTimer = staminaRecoveryDelay;
        NotifyStaminaChanged();
        return true;
    }

    public void RestoreStamina(float amount)
    {
        if (isDead || amount <= 0f) return;
        currentStamina = Mathf.Min(currentStamina + amount, MaxStamina);
        NotifyStaminaChanged();
    }

    public void IncreaseMaxStamina(float amount)
    {
        if (isDead || amount <= 0f) return;
        maxStamina += amount;
        NotifyStaminaChanged();
    }

    private void NotifyStaminaChanged()
    {
        OnStaminaChanged?.Invoke(currentStamina, MaxStamina);
    }

    // =========================================
    // Attack Damage Calculation
    // =========================================
    public int CalculateAttackDamage(AttackDefinition attack, out bool isCritical)
    {
        isCritical = false;
        if (attack == null) return 0;

        float typeBonus = GetAttackTypeDamageBonus(attack.Type);

        // 기본 무기 공격력 + 레벨업 추가 공격력(currentAttackBonus) 반영
        float finalDamage = (attack.Damage + currentAttackBonus) * (1f + typeBonus);

        float finalCriticalChance = Mathf.Clamp01(attack.CriticalChance + CriticalChanceBonus);
        isCritical = UnityEngine.Random.value < finalCriticalChance;

        if (isCritical)
        {
            finalDamage *= 1f + CriticalDamageBonus;
        }

        return Mathf.Max(0, Mathf.RoundToInt(finalDamage));
    }

    // 공격 유형별 피해 증가율 반환
    // 공격 유형별 피해 증가율 반환
    public float GetAttackTypeDamageBonus(AttackType type)
    {
        switch (type)
        {
            case AttackType.Slash:
                return SlashDamageBonus;

            case AttackType.Pierce:
                return PierceDamageBonus;

            case AttackType.Blunt:
                return BluntDamageBonus;

            default:
                return 0f;
        }
    }

    // 플레이어 보정까지 적용한 최종 크리티컬 확률
    public float GetFinalCriticalChance(AttackDefinition attack)
    {
        if (attack == null)
            return 0f;

        return Mathf.Clamp01(
            attack.CriticalChance + criticalChanceBonus
        );
    }

    // 플레이어 피해 보너스를 적용한 일반 피해량
    public int GetNormalAttackDamage(AttackDefinition attack)
    {
        if (attack == null)
            return 0;

        float damage = attack.Damage *
            (1f + GetAttackTypeDamageBonus(attack.Type));

        return Mathf.Max(0, Mathf.RoundToInt(damage));
    }

    // 크리티컬이 발생했을 때의 예상 피해량
    public int GetCriticalAttackDamage(AttackDefinition attack)
    {
        if (attack == null)
            return 0;

        float damage = attack.Damage *
            (1f + GetAttackTypeDamageBonus(attack.Type)) *
            (1f + criticalDamageBonus);

        return Mathf.Max(0, Mathf.RoundToInt(damage));
    }

    public void AddCriticalChance(float amount)
    {
        criticalChanceBonus = Mathf.Clamp01(criticalChanceBonus + amount);
    }

    public void AddCriticalDamageBonus(float amount)
    {
        criticalDamageBonus = Mathf.Max(0f, criticalDamageBonus + amount);
    }

    public void AddAttackTypeDamageBonus(AttackType type, float amount)
    {
        switch (type)
        {
            case AttackType.Slash:
                slashDamageBonus = Mathf.Max(0f, slashDamageBonus + amount);
                break;
            case AttackType.Pierce:
                pierceDamageBonus = Mathf.Max(0f, pierceDamageBonus + amount);
                break;
            case AttackType.Blunt:
                bluntDamageBonus = Mathf.Max(0f, bluntDamageBonus + amount);
                break;
        }
    }

    // =========================================
    // Damage & Death
    // =========================================
    public void TakeDamage(int damage, GameObject attacker)
    {
        if (isDead || damage <= 0) return;

        // 닷지 무적
        if (playerDodge != null && playerDodge.IsInvincible) return;

        // 방향 가드
        if (playerGuard != null && attacker != null)
        {
            if (playerGuard.CanBlockAttack(attacker.transform.position))
            {
                Debug.Log("공격 방어 성공!");
                return;
            }
        }

        // 실제 데미지
        currentHealth = Mathf.Max(currentHealth - damage, 0);
        Debug.Log($"Player Damage: {damage} / HP: {currentHealth}/{MaxHealth}");

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            PlayHit();
        }
    }

    // 광역 레이저 전용 피해: 닷지 무적 및 가드 무시
    public void TakeUnavoidableDamage(int damage)
    {
        if (isDead || damage <= 0) return;

        currentHealth = Mathf.Max(currentHealth - damage, 0);
        Debug.Log($"Unavoidable Damage: {damage} / HP: {currentHealth}/{MaxHealth}");

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            PlayHit();
        }
    }

    private void PlayHit()
    {
        if (isDead)
            return;

        if (playerState != null)
        {
            playerState.SetState(PlayerStateType.Hit);
        }

        if (playerMovement != null)
        {
            playerMovement.PlayHitAnimation();
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        // 사망 횟수 증가 및 저장
        if (SaveManager.Instance != null)
        {
            currentDeathCount = SaveManager.Instance.RegisterDeath();
        }
        else
        {
            Debug.LogError("SaveManager를 찾을 수 없습니다.");
        }

        Debug.Log($"플레이어 사망! 누적 사망 횟수: {currentDeathCount}");

        if (playerState != null)
        {
            playerState.SetState(PlayerStateType.Dead);
        }

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (playerMovement == null ||
        !playerMovement.PlayDeadAnimation())
        {
            ShowGameOver();
        }


    }
    

    // 게임 오버 창 출력
    public void ShowGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("GameOverPanel이 연결되지 않았습니다.");
        }
    }
    public void ResetDeathCount()
    {
        currentDeathCount = 0;
        PlayerPrefs.SetInt("DeathCount", 0);
        PlayerPrefs.Save();
        Debug.Log("사망 횟수가 0으로 초기화되었습니다.");
    }

    // =========================================
    // Heal
    // =========================================
    public void Heal(int amount)
    {
        if (isDead || amount <= 0) return;
        currentHealth = Mathf.Min(currentHealth + amount, MaxHealth);
    }
}
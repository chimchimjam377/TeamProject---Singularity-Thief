using System;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class EquipmentRunSnapshot
{
    public int health;
    public float stamina;

    public float criticalChance;
    public float criticalDamage;

    public float slashDamage;
    public float pierceDamage;
    public float bluntDamage;
}


[Serializable]
public class EquippedEquipmentEntry
{
    public EquipmentSlot slot;
    public EquipmentData equipment;
}

[RequireComponent(typeof(PlayerStats))]
[RequireComponent(typeof(PlayerAbilityController))]
public class EquipmentManager : MonoBehaviour
{
    public static EquipmentManager Instance { get; private set; }

    [Header("장착 장비")]
    [SerializeField]
    private List<EquippedEquipmentEntry> equippedSlots = new();

    [Header("개발 테스트")]
    [SerializeField]
    private EquipmentData debugEquipment;

    [Header("Current Run Equipment Bonuses")]
    [SerializeField]
    private EquipmentRunSnapshot currentRunBonus
    = new EquipmentRunSnapshot();

    public EquipmentRunSnapshot CurrentRunBonus => currentRunBonus;

    private PlayerStats playerStats;
    private PlayerAbilityController abilityController;

    // 장비 변경 알림
    public event Action OnEquipmentChanged;

    public IReadOnlyList<EquippedEquipmentEntry> EquippedSlots
        => equippedSlots;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        playerStats = GetComponent<PlayerStats>();
        abilityController = GetComponent<PlayerAbilityController>();

        InitializeSlots();
    }

    private void Start()
    {
        // 초기 장비 효과 적용
        RefreshEquipmentEffects();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // =========================================
    // Slot Initialization
    // =========================================

    private void InitializeSlots()
    {
        equippedSlots.RemoveAll(entry => entry == null);

        foreach (EquipmentSlot slot in Enum.GetValues(
                     typeof(EquipmentSlot)))
        {
            if (FindEntry(slot) == null)
            {
                equippedSlots.Add(new EquippedEquipmentEntry
                {
                    slot = slot,
                    equipment = null
                });
            }
        }
    }

    private EquippedEquipmentEntry FindEntry(EquipmentSlot slot)
    {
        return equippedSlots.Find(
            entry => entry != null && entry.slot == slot
        );
    }

    // =========================================
    // Equip
    // =========================================

    public bool TryEquip(EquipmentData equipment)
    {
        if (equipment == null)
        {
            Debug.LogWarning("[EquipmentManager] 장비 데이터가 없습니다.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(equipment.EquipmentId))
        {
            Debug.LogError(
                $"[EquipmentManager] {equipment.name}의 Equipment ID가 비어 있습니다."
            );
            return false;
        }

        EquippedEquipmentEntry entry = FindEntry(equipment.Slot);

        if (entry == null)
        {
            Debug.LogError(
                $"[EquipmentManager] {equipment.Slot} 슬롯을 찾을 수 없습니다."
            );
            return false;
        }

        // 이미 같은 장비라면 변경하지 않음
        if (entry.equipment == equipment)
            return true;

        // 기존 장비를 새로운 장비로 교체
        entry.equipment = equipment;

        RefreshEquipmentEffects();

        OnEquipmentChanged?.Invoke();

        Debug.Log(
            $"장비 장착 완료: {equipment.EquipmentName}"
        );

        return true;
    }

    // =========================================
    // Unequip
    // =========================================

    public bool TryUnequip(EquipmentSlot slot)
    {
        EquippedEquipmentEntry entry = FindEntry(slot);

        if (entry == null || entry.equipment == null)
            return false;

        Debug.Log(
            $"장비 해제: {entry.equipment.EquipmentName}"
        );

        entry.equipment = null;

        RefreshEquipmentEffects();

        OnEquipmentChanged?.Invoke();

        return true;
    }

    // =========================================
    // Get Equipment
    // =========================================

    public EquipmentData GetEquipped(EquipmentSlot slot)
    {
        EquippedEquipmentEntry entry = FindEntry(slot);

        return entry != null ? entry.equipment : null;
    }

    public bool IsEquipped(EquipmentSlot slot)
    {
        return GetEquipped(slot) != null;
    }

    // =========================================
    // Apply Equipment Effects
    // =========================================

    private void RefreshEquipmentEffects()
    {
        if (playerStats == null || abilityController == null)
        {
            Debug.LogError(
                "[EquipmentManager] 필요한 컴포넌트가 없습니다."
            );
            return;
        }

        int healthBonus = 0;
        float staminaBonus = 0f;

        float critChance = 0f;
        float critDamage = 0f;

        float slash = 0f;
        float pierce = 0f;
        float blunt = 0f;

        HashSet<PlayerAbilityType> unlockedAbilities = new();

        // 현재 장착된 모든 장비 확인
        foreach (EquippedEquipmentEntry entry in equippedSlots)
        {
            if (entry == null || entry.equipment == null)
                continue;

            EquipmentData equipment = entry.equipment;

            // 능력치 합산
            EquipmentStatBonus bonus = equipment.StatBonus;

            healthBonus += bonus.health;
            staminaBonus += bonus.stamina;

            critChance += bonus.criticalChance;
            critDamage += bonus.criticalDamage;

            slash += bonus.slashDamage;
            pierce += bonus.pierceDamage;
            blunt += bonus.bluntDamage;


            // Inspector에서 현재 RUN 장비 보너스 확인
            currentRunBonus.health = healthBonus;
            currentRunBonus.stamina = staminaBonus;

            currentRunBonus.criticalChance = critChance;
            currentRunBonus.criticalDamage = critDamage;

            currentRunBonus.slashDamage = slash;
            currentRunBonus.pierceDamage = pierce;
            currentRunBonus.bluntDamage = blunt;

            // 해금 기능 수집
            if (equipment.UnlockedAbilities == null)
                continue;

            foreach (PlayerAbilityType ability in equipment.UnlockedAbilities)
            {
                unlockedAbilities.Add(ability);
            }
        }

        // PlayerStats에 모든 장비 보너스 전달
        playerStats.ApplyEquipmentBonuses(
            healthBonus,
            staminaBonus,
            critChance,
            critDamage,
            slash,
            pierce,
            blunt
        );

        // 해금된 기능 적용
        abilityController.SetUnlockedAbilities(
            unlockedAbilities
        );


        Debug.Log(
        $"[장비 적용 확인]\n" +
        $"베기 피해: {playerStats.SlashDamageBonus}\n" +
        $"찌르기 피해: {playerStats.PierceDamageBonus}\n" +
        $"타격 피해: {playerStats.BluntDamageBonus}\n" +
        $"크리티컬 확률: {playerStats.CriticalChanceBonus}"
            );

    }

    // =========================================
    // Reset
    // =========================================

    public void ResetEquipment()
    {
        foreach (EquippedEquipmentEntry entry in equippedSlots)
        {
            if (entry != null)
                entry.equipment = null;
        }

        RefreshEquipmentEffects();

        OnEquipmentChanged?.Invoke();

        Debug.Log("[EquipmentManager] 모든 장비 초기화 완료");
    }

    // =========================================
    // Development Test
    // =========================================

    [ContextMenu("테스트/장비 장착")]
    private void DebugEquip()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("Play Mode에서 실행해 주세요.");
            return;
        }

        if (debugEquipment == null)
        {
            Debug.LogError("Debug Equipment가 연결되지 않았습니다.");
            return;
        }

        TryEquip(debugEquipment);
    }

    [ContextMenu("테스트/장비 초기화")]
    private void DebugReset()
    {
        ResetEquipment();
    }
}
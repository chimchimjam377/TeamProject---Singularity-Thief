using UnityEngine;

[CreateAssetMenu(
    fileName = "EquipmentData",
    menuName = "Game/Equipment/Equipment Data"
)]
public class EquipmentData : ScriptableObject
{
    [Header("기본 정보")]
    [SerializeField] private string equipmentId;
    [SerializeField] private string equipmentName;

    [TextArea]
    [SerializeField] private string description;

    [SerializeField] private Sprite icon;

    [Header("장착 정보")]
    [SerializeField] private EquipmentSlot slot;

    [Min(0)]
    [SerializeField] private int price = 100;

    [Header("능력치 보너스")]
    [SerializeField] private EquipmentStatBonus statBonus;

    [Header("해금 기능")]
    [SerializeField] private PlayerAbilityType[] unlockedAbilities;

    public string EquipmentId => equipmentId;
    public string EquipmentName => equipmentName;
    public string Description => description;
    public Sprite Icon => icon;

    public EquipmentSlot Slot => slot;
    public int Price => price;

    public EquipmentStatBonus StatBonus => statBonus;

    public PlayerAbilityType[] UnlockedAbilities => unlockedAbilities;
}

[System.Serializable]
public struct EquipmentStatBonus
{
    public int health;
    public float stamina;

    public float criticalChance;
    public float criticalDamage;

    public float slashDamage;
    public float pierceDamage;
    public float bluntDamage;
}
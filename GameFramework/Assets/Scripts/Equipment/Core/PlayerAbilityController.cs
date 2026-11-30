using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PlayerAbilityBinding
{
    public PlayerAbilityType abilityType;

    public Behaviour abilityComponent;
}

public class PlayerAbilityController : MonoBehaviour
{
    [Header("능력 컴포넌트 연결")]
    [SerializeField]
    private PlayerAbilityBinding[] abilityBindings;

    private readonly HashSet<PlayerAbilityType> unlockedAbilities = new();

    private void Awake()
    {
        // 처음에는 모든 장비 해금 기능 비활성화
        SetUnlockedAbilities(null);
    }

    public void SetUnlockedAbilities(
        IEnumerable<PlayerAbilityType> abilities)
    {
        unlockedAbilities.Clear();

        if (abilities != null)
        {
            foreach (PlayerAbilityType ability in abilities)
            {
                unlockedAbilities.Add(ability);
            }
        }

        if (abilityBindings == null)
            return;

        foreach (PlayerAbilityBinding binding in abilityBindings)
        {
            if (binding == null || binding.abilityComponent == null)
                continue;

            binding.abilityComponent.enabled =
                unlockedAbilities.Contains(binding.abilityType);
        }

        // 해금했지만 연결된 컴포넌트가 없는 기능 확인
        foreach (PlayerAbilityType ability in unlockedAbilities)
        {
            bool found = false;

            foreach (PlayerAbilityBinding binding in abilityBindings)
            {
                if (binding != null &&
                    binding.abilityType == ability &&
                    binding.abilityComponent != null)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                Debug.LogWarning(
                    $"[PlayerAbilityController] {ability} 기능의 컴포넌트가 연결되지 않았습니다."
                );
            }
        }
    }

    public bool HasAbility(PlayerAbilityType ability)
    {
        return unlockedAbilities.Contains(ability);
    }
}

using System;
using UnityEngine;

namespace CombatBoss
{
    public class CombatBossHealth : MonoBehaviour
    {
        [Header("Health Settings")]
        [SerializeField, Min(1)]
        private int maxHealth = 300;

        private int currentHealth;

        private CombatBossAI bossAI;

        public int MaxHealth => maxHealth;
        public int CurrentHealth => currentHealth;

        public bool IsDead => currentHealth <= 0;

        // 체력이 변경되면 UI에 알림
        public event Action<int, int> OnHealthChanged;

        private void Awake()
        {
            bossAI = GetComponent<CombatBossAI>();

            maxHealth = Mathf.Max(1, maxHealth);
            currentHealth = maxHealth;
        }

        // 피해를 받았을 때 호출
        public void TakeDamage(int damage, GameObject attacker)
        {
            if (IsDead || damage <= 0)
                return;

            int previousHealth = currentHealth;

            currentHealth = Mathf.Max(
                0,
                currentHealth - damage
            );

            int actualDamage = previousHealth - currentHealth;

            Debug.Log(
                $"[Combat Boss] Damage: {actualDamage} " +
                $"| HP: {currentHealth}/{maxHealth}",
                this
            );

            // 체력바 갱신 알림
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            // 사망 판정
            if (currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            Debug.Log("[Combat Boss] Health Depleted!");

            if (bossAI != null)
            {
                bossAI.Die();
            }
            else
            {
                Debug.LogError(
                    "[Combat Boss] CombatBossAI is missing!",
                    this
                );
            }
        }
    }
}

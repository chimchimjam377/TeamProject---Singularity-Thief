
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CombatBoss
{
    public class CombatBossHealthBar : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CombatBossHealth bossHealth;

        [SerializeField] private Slider healthSlider;

        [SerializeField] private TMP_Text healthText;

        private void Awake()
        {
            if (bossHealth == null)
                Debug.LogError("[Combat Boss UI] Health reference is missing!");

            if (healthSlider == null)
                Debug.LogError("[Combat Boss UI] Slider reference is missing!");
        }

        private void OnEnable()
        {
            if (bossHealth != null)
            {
                bossHealth.OnHealthChanged += UpdateHealthBar;
            }
        }

        private void Start()
        {
            if (bossHealth == null || healthSlider == null)
                return;

            // 최초 체력 설정
            UpdateHealthBar(
                bossHealth.CurrentHealth,
                bossHealth.MaxHealth
            );
        }

        private void OnDisable()
        {
            if (bossHealth != null)
            {
                bossHealth.OnHealthChanged -= UpdateHealthBar;
            }
        }

        private void UpdateHealthBar(int current, int max)
        {
            if (healthSlider == null)
                return;

            healthSlider.minValue = 0;
            healthSlider.maxValue = Mathf.Max(1, max);

            healthSlider.value = current;

            healthSlider.interactable = false;

            if (healthText != null)
            {
                healthText.text = $"{current} / {max}";
            }
        }
    }
}

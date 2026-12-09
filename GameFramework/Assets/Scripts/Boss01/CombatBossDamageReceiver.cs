
using UnityEngine;

namespace CombatBoss
{
    [RequireComponent(typeof(Collider2D))]
    public class CombatBossDamageReceiver : MonoBehaviour, IDamageable
    {
        [SerializeField] private CombatBossHealth health;

        private void Awake()
        {
            if (health == null)
                health = GetComponentInParent<CombatBossHealth>();

            Collider2D col = GetComponent<Collider2D>();

            if (col != null && !col.isTrigger)
            {
                Debug.LogWarning(
                    "[Combat Boss] Hurtbox Collider should normally use Is Trigger.",
                    this
                );
            }
        }

        public void TakeDamage(int damage, GameObject attacker)
        {
            if (health == null)
                return;

            health.TakeDamage(damage, attacker);
        }
    }
}

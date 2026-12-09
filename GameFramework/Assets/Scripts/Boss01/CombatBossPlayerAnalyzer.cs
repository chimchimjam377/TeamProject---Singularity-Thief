
using UnityEngine;

namespace CombatBoss
{
    [System.Serializable]
    public struct CombatBossPlayerInfo
    {
        public bool IsGrounded;
        public bool IsAirborne;

        public float Distance;
        public float HorizontalDistance;
        public float VerticalDistance;

        public float VerticalVelocity;

        public Vector3 PlayerPosition;
    }

    public class CombatBossPlayerAnalyzer : MonoBehaviour
    {
        [Header("Ground Detection")]
        [SerializeField] private LayerMask groundLayers;

        [SerializeField, Min(0.01f)]
        private float groundCheckRadius = 0.12f;

        [SerializeField]
        private float groundCheckOffset = 0.02f;

        [Header("Debug")]
        [SerializeField] private bool showDebugLog = true;

        private Collider2D playerCollider;
        private Rigidbody2D playerBody;

        // 플레이어 분석
        public bool TryAnalyze(
            PlayerStats player,
            Transform boss,
            out CombatBossPlayerInfo info)
        {
            info = default;

            if (player == null || boss == null)
                return false;

            // 플레이어 컴포넌트 참조 확보
            if (playerCollider == null ||
                playerCollider.transform != player.transform)
            {
                playerCollider = player.GetComponent<Collider2D>();

                if (playerCollider == null)
                {
                    playerCollider =
                        player.GetComponentInChildren<Collider2D>();
                }
            }

            if (playerBody == null ||
                playerBody.transform != player.transform)
            {
                playerBody = player.GetComponent<Rigidbody2D>();

                if (playerBody == null)
                    playerBody =
                        player.GetComponentInChildren<Rigidbody2D>();
            }

            Vector3 playerPosition = player.transform.position;
            Vector3 bossPosition = boss.position;

            // 거리 계산
            Vector2 difference =
                (Vector2)(playerPosition - bossPosition);

            info.PlayerPosition = playerPosition;

            info.Distance = difference.magnitude;

            info.HorizontalDistance =
                Mathf.Abs(difference.x);

            info.VerticalDistance =
                Mathf.Abs(difference.y);

            // 플레이어의 수직 속도
            info.VerticalVelocity =
                playerBody != null
                    ? playerBody.linearVelocity.y
                    : 0f;

            // 지상 판정
            info.IsGrounded = CheckGrounded();

            // 공중 판정
            info.IsAirborne = !info.IsGrounded;

            if (showDebugLog)
            {
                Debug.Log(
                    "[Combat Boss Analyzer]\n" +
                    $"Grounded: {info.IsGrounded}\n" +
                    $"Airborne: {info.IsAirborne}\n" +
                    $"Distance: {info.Distance:F2}\n" +
                    $"Horizontal: {info.HorizontalDistance:F2}\n" +
                    $"Vertical: {info.VerticalDistance:F2}\n" +
                    $"Vertical Velocity: {info.VerticalVelocity:F2}",
                    this
                );
            }

            return true;
        }

        // 바닥 감지
        private bool CheckGrounded()
        {
            if (playerCollider == null)
                return false;

            Bounds bounds = playerCollider.bounds;

            Vector2 checkPosition = new Vector2(
                bounds.center.x,
                bounds.min.y + groundCheckOffset
            );

            Collider2D ground = Physics2D.OverlapCircle(
                checkPosition,
                groundCheckRadius,
                groundLayers
            );

            return ground != null;
        }

        private void OnDrawGizmosSelected()
        {
            if (playerCollider == null)
                return;

            Bounds bounds = playerCollider.bounds;

            Vector2 checkPosition = new Vector2(
                bounds.center.x,
                bounds.min.y + groundCheckOffset
            );

            Gizmos.color = Color.green;

            Gizmos.DrawWireSphere(
                checkPosition,
                groundCheckRadius
            );
        }
    }
}

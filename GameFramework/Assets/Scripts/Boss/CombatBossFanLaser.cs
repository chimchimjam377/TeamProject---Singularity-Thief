
using UnityEngine;

namespace CombatBoss
{
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public class CombatBossFanLaser : MonoBehaviour
    {
        [Header("Visual")]
        [SerializeField, Range(8, 100)]
        private int meshSegments = 48;

        [SerializeField]
        private string sortingLayerName = "Default";

        [SerializeField]
        private int sortingOrder = 20;

        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private Mesh fanMesh;

        private PlayerStats target;
        private Collider2D targetCollider;
        private GameObject attacker;

        private Vector2 direction;

        private float range;
        private float fullAngle;
        private float duration;

        private int damagePerTick;
        private float damageInterval;

        private float endTime;
        private float nextDamageTime;

        private bool initialized;

        private void Awake()
        {
            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();

            meshRenderer.sortingLayerName = sortingLayerName;
            meshRenderer.sortingOrder = sortingOrder;

            fanMesh = new Mesh();
            fanMesh.name = "CombatBoss Fan Laser";

            meshFilter.sharedMesh = fanMesh;
        }

        public void Initialize(
            PlayerStats player,
            Vector3 origin,
            Vector2 aimDirection,
            float laserRange,
            float angle,
            float laserDuration,
            int damage,
            float tickInterval,
            GameObject damageSource)
        {
            target = player;
            attacker = damageSource;

            direction = aimDirection.sqrMagnitude > 0.0001f
                ? aimDirection.normalized
                : Vector2.right;

            transform.position = origin;

            // 메시는 오른쪽(+X)을 향하도록 제작하고
            // 실제 목표 방향으로 회전시킨다.
            transform.rotation = Quaternion.FromToRotation(
                Vector3.right,
                direction
            );

            range = Mathf.Max(0.1f, laserRange);
            fullAngle = Mathf.Clamp(angle, 1f, 179f);
            duration = Mathf.Max(0.1f, laserDuration);

            damagePerTick = Mathf.Max(0, damage);
            damageInterval = Mathf.Max(0.01f, tickInterval);

            targetCollider = target != null
                ? target.GetComponent<Collider2D>()
                : null;

            if (targetCollider == null && target != null)
                targetCollider = target.GetComponentInChildren<Collider2D>();

            endTime = Time.time + duration;

            // 첫 피해 판정은 발사 직후
            nextDamageTime = Time.time;

            BuildFanMesh();

            initialized = true;
        }

        private void Update()
        {
            if (!initialized)
                return;

            if (Time.time >= endTime)
            {
                StopLaser();
                return;
            }

            if (target == null || target.IsDead)
                return;

            if (Time.time >= nextDamageTime)
            {
                ApplyDamageIfInside();

                nextDamageTime = Time.time + damageInterval;
            }
        }

        // 부채꼴 메시 생성
        private void BuildFanMesh()
        {
            int segments = Mathf.Max(8, meshSegments);

            Vector3[] vertices = new Vector3[segments + 2];

            int[] triangles = new int[segments * 3];

            float halfAngle = fullAngle * 0.5f;

            vertices[0] = Vector3.zero;

            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(
                    -halfAngle,
                    halfAngle,
                    (float)i / segments
                );

                float radian = angle * Mathf.Deg2Rad;

                vertices[i + 1] = new Vector3(
                    Mathf.Cos(radian) * range,
                    Mathf.Sin(radian) * range,
                    0f
                );
            }

            for (int i = 0; i < segments; i++)
            {
                int index = i * 3;

                triangles[index] = 0;
                triangles[index + 1] = i + 1;
                triangles[index + 2] = i + 2;
            }

            fanMesh.Clear();

            fanMesh.vertices = vertices;
            fanMesh.triangles = triangles;

            fanMesh.RecalculateNormals();
            fanMesh.RecalculateBounds();
        }

        // 레이저 범위 안에 플레이어가 있는지 검사
        private void ApplyDamageIfInside()
        {
            if (target == null || target.IsDead)
                return;

            Vector2 playerPosition = targetCollider != null
                ? targetCollider.bounds.center
                : target.transform.position;

            Vector2 origin = transform.position;

            Vector2 toPlayer = playerPosition - origin;

            float distance = toPlayer.magnitude;

            // 사거리 검사
            if (distance > range)
                return;

            // 중심점에 있는 경우 각도 판정 불필요
            if (distance > 0.001f)
            {
                float angle = Vector2.Angle(
                    direction,
                    toPlayer.normalized
                );

                // 부채꼴의 절반 각도와 비교
                if (angle > fullAngle * 0.5f)
                    return;
            }

            // 범위 안에 있다면 피해 적용
            if (damagePerTick > 0)
            {
                target.TakeDamage(
                    damagePerTick,
                    attacker != null ? attacker : gameObject
                );

                Debug.Log(
                    $"[Combat Boss Laser] Hit! Damage: {damagePerTick}",
                    this
                );
            }
        }

        public void StopLaser()
        {
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (fanMesh != null)
                Destroy(fanMesh);
        }
    }
}

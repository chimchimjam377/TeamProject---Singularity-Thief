
using UnityEngine;

namespace CombatBoss
{
    public class CombatBossPositionSelector : MonoBehaviour
    {
        [Header("Boss Spawn Points")]
        [SerializeField] private Transform[] spawnPoints;

        public bool TrySelectNearest(
            Vector3 playerPosition,
            out Transform selectedPoint)
        {
            selectedPoint = null;

            float nearestDistance = float.MaxValue;

            foreach (Transform point in spawnPoints)
            {
                if (point == null)
                    continue;

                // 2D 게임이므로 X, Y 거리만 검사한다.
                float distance = (
                    (Vector2)point.position -
                    (Vector2)playerPosition
                ).sqrMagnitude;

                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    selectedPoint = point;
                }
            }

            if (selectedPoint == null)
            {
                Debug.LogError(
                    "[Combat Boss] No valid spawn point!",
                    this
                );

                return false;
            }

            Debug.Log(
                $"[Combat Boss] Selected Spawn Point: {selectedPoint.name}",
                this
            );

            return true;


        }


        public bool TrySelectFarthest(
            Vector3 playerPosition,
            out Transform selectedPoint)
        {
            selectedPoint = null;

            float farthestDistance = -1f;

            foreach (Transform point in spawnPoints)
            {
                if (point == null)
                    continue;

                float distance = (
                    (Vector2)point.position -
                    (Vector2)playerPosition
                ).sqrMagnitude;

                if (distance > farthestDistance)
                {
                    farthestDistance = distance;
                    selectedPoint = point;
                }
            }

            if (selectedPoint == null)
            {
                Debug.LogError(
                    "[Combat Boss] No valid farthest spawn point!",
                    this
                );

                return false;
            }

            Debug.Log(
                $"[Combat Boss] Farthest Spawn Point: {selectedPoint.name}",
                this
            );

            return true;
        }




        private void OnDrawGizmosSelected()
        {
            if (spawnPoints == null)
                return;

            foreach (Transform point in spawnPoints)
            {
                if (point == null)
                    continue;

                Gizmos.DrawWireSphere(point.position, 0.35f);
            }
        }
    }
}

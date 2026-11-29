
using System;
using UnityEngine;

namespace GameFramework.Environment
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class SoundZone : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BoxCollider2D zoneCollider;

        [SerializeField] private Transform soundSource;

        [Header("Ambient Sound Settings")]
        [SerializeField, Range(0f, 100f)]
        private float baseAmbientPower = 30f;

        [SerializeField, Range(0f, 100f)]
        private float currentAmbientPower = 30f;

        // 외부 시스템에서 읽기 전용으로 접근
        public float BaseAmbientPower => baseAmbientPower;

        public float CurrentAmbientPower => currentAmbientPower;

        // 조사할 위치
        public Vector2 InvestigationPosition =>
            soundSource != null
                ? (Vector2)soundSource.position
                : (Vector2)transform.position;

        // 환경 소리 변화 이벤트
        public event Action<SoundZone, float, float>
            OnAmbientPowerChanged;

        private void Awake()
        {
            if (zoneCollider == null)
                zoneCollider = GetComponent<BoxCollider2D>();

            // 구역 범위는 Trigger로 사용
            zoneCollider.isTrigger = true;

            // 게임 시작 시 기본 환경 소리 적용
            currentAmbientPower = baseAmbientPower;
        }

        // 환경 소리 파워 변경
        public void SetAmbientSoundPower(float newPower)
        {
            newPower = Mathf.Clamp(newPower, 0f, 100f);

            if (Mathf.Approximately(
                currentAmbientPower,
                newPower))
            {
                return;
            }

            float previousPower = currentAmbientPower;

            currentAmbientPower = newPower;

            Debug.Log(
                $"[{name}] 환경 소리 변경: " +
                $"{previousPower} → {currentAmbientPower}"
            );

            // 다른 시스템에 변경 사실 전달
            OnAmbientPowerChanged?.Invoke(
                this,
                previousPower,
                currentAmbientPower
            );
        }

        // 환경 소리 완전히 제거
        public void Silence()
        {
            SetAmbientSoundPower(0f);
        }

        // 기본 환경 소리 복구
        public void RestoreDefaultSound()
        {
            SetAmbientSoundPower(baseAmbientPower);
        }

        private void OnValidate()
        {
            baseAmbientPower =
                Mathf.Clamp(baseAmbientPower, 0f, 100f);

            currentAmbientPower =
                Mathf.Clamp(currentAmbientPower, 0f, 100f);
        }

        // Scene 뷰에서 구역 확인
        private void OnDrawGizmosSelected()
        {
            BoxCollider2D area = zoneCollider;

            if (area == null)
                area = GetComponent<BoxCollider2D>();

            if (area == null)
                return;

            Gizmos.color = Color.cyan;

            Matrix4x4 previousMatrix = Gizmos.matrix;

            Gizmos.matrix = transform.localToWorldMatrix;

            Gizmos.DrawWireCube(
                area.offset,
                area.size
            );

            Gizmos.matrix = previousMatrix;

            // 소리 발생 위치 표시
            if (soundSource != null)
            {
                Gizmos.color = Color.yellow;

                Gizmos.DrawSphere(
                    soundSource.position,
                    0.15f
                );
            }
        }
    }
}

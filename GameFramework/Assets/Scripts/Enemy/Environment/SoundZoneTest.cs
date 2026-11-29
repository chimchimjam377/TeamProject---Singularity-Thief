
using UnityEngine;

namespace GameFramework.Environment
{
    public class SoundZoneTest : MonoBehaviour
    {
        [SerializeField] private SoundZone soundZone;

        private void Update()
        {
            // F1 : 환경 소리 제거
            if (Input.GetKeyDown(KeyCode.F1))
            {
                soundZone.Silence();
            }

            // F2 : 환경 소리 증가
            if (Input.GetKeyDown(KeyCode.F2))
            {
                soundZone.SetAmbientSoundPower(80f);
            }

            // F3 : 기본 환경 소리 복구
            if (Input.GetKeyDown(KeyCode.F3))
            {
                soundZone.RestoreDefaultSound();
            }
        }
    }
}

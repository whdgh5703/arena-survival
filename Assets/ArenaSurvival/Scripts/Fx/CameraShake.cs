using UnityEngine;

namespace ArenaSurvival
{
    // 피격·보스 공격·전설 장비 획득 때 화면을 흔든다.
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }
        Vector3 origin;
        float strength;
        float until;

        void Awake()
        {
            Instance = this;
            origin = transform.localPosition;
        }

        public static void Shake(float amount, float duration)
        {
            if (!Instance || !Settings.ScreenShake) return;
            Instance.strength = Mathf.Max(Instance.strength, amount);
            Instance.until = Mathf.Max(Instance.until, Time.unscaledTime + duration);
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < until)
            {
                transform.localPosition = origin + (Vector3)(Random.insideUnitCircle * strength);
                strength *= 0.92f;
            }
            else
            {
                strength = 0f;
                transform.localPosition = origin;
            }
        }
    }
}

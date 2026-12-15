using UnityEngine;

namespace ArenaSurvival
{
    // 적 처치·대시 등에 쓰는 원형 퍼짐 효과와 적 등장 예고 표시. 둘 다 풀에서 꺼내 쓴다.
    public class Effects : MonoBehaviour
    {
        static Effects instance;
        [SerializeField] FadeSprite puffPrefab;
        [SerializeField] FadeSprite markerPrefab;
        [SerializeField] DamageNumber damageNumberPrefab;

        void Awake()
        {
            instance = this;
            DamageNumber.SetPrefab(damageNumberPrefab);
        }

        public static void Puff(Vector2 position, Color color, float size, float duration = 0.3f)
        {
            if (!instance) return;
            PoolManager.Get(instance.puffPrefab, position, Quaternion.identity).Play(color, size * 0.4f, size, 0.6f, duration, false);
        }

        // 적이 나타날 자리에 깜빡이는 붉은 고리를 먼저 보여준다.
        // size를 주면 그 지름 그대로 깜빡인다. (자폭 범위·운석 낙하 지점 예고)
        public static void SpawnWarning(Vector2 position, float duration, float size = 0f)
        {
            if (!instance) return;
            var marker = PoolManager.Get(instance.markerPrefab, position, Quaternion.identity);
            if (size > 0f) marker.Play(new Color(1f, 0.3f, 0.2f), size, size, 0.85f, duration, true);
            else marker.Play(new Color(1f, 0.3f, 0.3f), 1.4f, 0.7f, 0.8f, duration, true);
        }
    }
}

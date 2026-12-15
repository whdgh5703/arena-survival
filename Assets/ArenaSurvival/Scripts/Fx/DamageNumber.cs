using TMPro;
using UnityEngine;

namespace ArenaSurvival
{
    // 적이 맞을 때 떠오르는 피해 숫자. 치명타는 노란색으로 크게 보인다. (풀링)
    public class DamageNumber : MonoBehaviour
    {
        static DamageNumber prefab;
        [SerializeField] TextMeshPro text;
        const float Life = 0.6f;
        float startTime;
        Vector3 start;
        Vector3 drift;
        Color color;
        float scale;

        public static void SetPrefab(DamageNumber value) => prefab = value;

        public static void Show(Vector3 position, int amount, bool critical)
        {
            if (!prefab || !Settings.DamageNumbers) return;
            var number = PoolManager.Get(prefab, position, Quaternion.identity);
            number.Play(amount, critical);
        }

        // 흡혈 회복: 초록색 "+1"
        public static void ShowHeal(Vector3 position, int amount)
        {
            if (!prefab) return;
            var number = PoolManager.Get(prefab, position, Quaternion.identity);
            number.Play(amount, false, true);
        }

        void Play(int amount, bool critical, bool heal = false)
        {
            text.text = heal ? "+" + amount : critical ? amount + "!" : amount.ToString();
            color = heal ? new Color(0.4f, 1f, 0.5f) : critical ? new Color(1f, 0.85f, 0.2f) : Color.white;
            scale = heal ? 1.3f : critical ? 1.5f : 1f;
            start = transform.position + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.2f, 0.65f), 0f);
            drift = new Vector3(Random.Range(-0.4f, 0.4f), 1.2f, 0f);
            startTime = Time.time;
            Update();
        }

        void Update()
        {
            float p = (Time.time - startTime) / Life;
            if (p >= 1f)
            {
                PoolManager.Release(this);
                return;
            }
            transform.position = start + drift * p;
            float pop = p < 0.15f ? Mathf.Lerp(1.6f, 1f, p / 0.15f) : 1f;
            transform.localScale = Vector3.one * scale * pop;
            color.a = p < 0.6f ? 1f : Mathf.InverseLerp(1f, 0.6f, p);
            text.color = color;
        }
    }
}

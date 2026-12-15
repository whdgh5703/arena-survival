using UnityEngine;

namespace ArenaSurvival
{
    // 크기가 변하며 서서히 사라지는 스프라이트 효과. 끝나면 풀로 돌아간다.
    [RequireComponent(typeof(SpriteRenderer))]
    public class FadeSprite : MonoBehaviour
    {
        SpriteRenderer sprite;
        Color color;
        float fromSize;
        float toSize;
        float alpha;
        float duration;
        float startTime;
        bool blink;

        void Awake() => sprite = GetComponent<SpriteRenderer>();

        public void Play(Color color, float fromSize, float toSize, float alpha, float duration, bool blink)
        {
            this.color = color;
            this.fromSize = fromSize;
            this.toSize = toSize;
            this.alpha = alpha;
            this.duration = duration;
            this.blink = blink;
            startTime = Time.time;
            Update();
        }

        void Update()
        {
            float p = (Time.time - startTime) / duration;
            if (p >= 1f)
            {
                PoolManager.Release(this);
                return;
            }
            transform.localScale = Vector3.one * Mathf.Lerp(fromSize, toSize, p);
            float a = blink ? alpha * (Mathf.Repeat(p * 6f, 1f) < 0.6f ? 1f : 0.3f) : alpha * (1f - p);
            sprite.color = new Color(color.r, color.g, color.b, a);
        }
    }
}

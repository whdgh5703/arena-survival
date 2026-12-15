using UnityEngine;

namespace ArenaSurvival
{
    // 용암 웅덩이: 플레이어가 서 있으면 피해를 준다. (피격 무적 시간이 있어 1초에 1번 정도)
    public class HazardZone : MonoBehaviour
    {
        SpriteRenderer sprite;
        Color baseColor;

        void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            baseColor = sprite.color;
        }

        void Update()
        {
            // 일렁이는 느낌
            float pulse = 0.88f + Mathf.Sin(Time.time * 3f + transform.position.x) * 0.12f;
            sprite.color = new Color(baseColor.r * pulse, baseColor.g * pulse, baseColor.b * pulse, baseColor.a);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlayerHealth player)) player.TakeDamage(1);
        }
    }
}

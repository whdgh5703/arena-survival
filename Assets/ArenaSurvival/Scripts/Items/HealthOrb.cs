using UnityEngine;

namespace ArenaSurvival
{
    // 적이 가끔 떨어뜨리는 회복 구슬. 닿으면 체력 1 회복. 장비처럼 가까우면 끌려온다.
    public class HealthOrb : MonoBehaviour
    {
        [SerializeField] SpriteRenderer sprite;
        [SerializeField] float lifetime = 12f;
        LootManager loot;
        float despawnTime;

        public void Init(LootManager loot)
        {
            this.loot = loot;
            despawnTime = Time.time + lifetime;
        }

        void Update()
        {
            if (loot.CanAttractOrb)
            {
                Vector2 toPlayer = loot.PlayerPosition - (Vector2)transform.position;
                if (toPlayer.magnitude < loot.MagnetRadius)
                    transform.position += (Vector3)(toPlayer.normalized * (loot.Vacuuming ? 18f : 7f) * Time.deltaTime);
            }
            float left = despawnTime - Time.time;
            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            transform.localScale = Vector3.one * (0.45f + Mathf.Sin(Time.time * 6f) * 0.05f);
            sprite.enabled = left > 3f || Mathf.Repeat(Time.time * 6f, 1f) < 0.6f;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PlayerController player)) return;
            if (!loot.TryHeal(player)) return;
            Destroy(gameObject);
        }
    }
}

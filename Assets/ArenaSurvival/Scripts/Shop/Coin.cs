using UnityEngine;

namespace ArenaSurvival
{
    // 몬스터가 떨어뜨리는 골드. 장비보다 넓은 범위에서 끌려오고, 웨이브 클리어 때 모두 회수된다. (풀링)
    public class Coin : MonoBehaviour
    {
        [SerializeField] SpriteRenderer sprite;
        [SerializeField] float lifetime = 15f;
        LootManager loot;
        int value;
        float despawnTime;
        Vector2 velocity;
        bool collected;

        public int Value => value;

        public void Init(int value, LootManager loot)
        {
            this.value = value;
            this.loot = loot;
            collected = false;
            despawnTime = Time.time + lifetime;
            // 처치 지점에서 살짝 튀어 나간다.
            velocity = Random.insideUnitCircle * 3f;
            transform.localScale = Vector3.one * (value >= 5 ? 0.38f : 0.28f);
        }

        void Update()
        {
            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity = Vector2.MoveTowards(velocity, Vector2.zero, 8f * Time.deltaTime);
            if (loot.CanAttractOrb)
            {
                Vector2 toPlayer = loot.PlayerPosition - (Vector2)transform.position;
                float radius = loot.Vacuuming ? 100f : loot.MagnetRadius * 1.6f;
                if (toPlayer.magnitude < radius)
                    transform.position += (Vector3)(toPlayer.normalized * (loot.Vacuuming ? 20f : 9f) * Time.deltaTime);
            }
            float left = despawnTime - Time.time;
            if (left <= 0f)
            {
                PoolManager.Release(this);
                return;
            }
            sprite.enabled = left > 3f || Mathf.Repeat(Time.time * 6f, 1f) < 0.6f;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || !other.GetComponent<PlayerController>()) return;
            if (!loot.CollectCoin(this)) return;
            collected = true;
            PoolManager.Release(this);
        }
    }
}

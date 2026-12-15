using UnityEngine;

namespace ArenaSurvival
{
    // 총알. 풀에서 꺼내 쓰므로 발사할 때마다 속도·피해·관통·수명을 모두 다시 정한다.
    [RequireComponent(typeof(Rigidbody2D))]
    public class Bullet : MonoBehaviour
    {
        [SerializeField] bool fromPlayer = true;
        [SerializeField] float lifetime = 3f;
        Rigidbody2D body;
        Vector2 direction;
        int damage;
        int pierceLeft;
        bool critical;
        float expireTime;
        bool spent;

        void Awake() => body = GetComponent<Rigidbody2D>();

        // pierce: 적을 맞히고도 사라지지 않고 더 뚫고 지나갈 수 있는 횟수
        public void Launch(Vector2 direction, float speed, int damage, int pierce = 0, bool critical = false)
        {
            this.direction = direction.normalized;
            this.damage = damage;
            this.critical = critical;
            pierceLeft = pierce;
            spent = false;
            expireTime = Time.time + lifetime;
            body.linearVelocity = this.direction * speed;
        }

        void Update()
        {
            if (Time.time >= expireTime) Despawn();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            // 이미 사라질 총알이거나, 다른 총알·장비(트리거)와 겹친 경우는 무시한다.
            if (spent || other.isTrigger) return;
            if (fromPlayer)
            {
                if (other.GetComponent<PlayerHealth>()) return;
                if (other.TryGetComponent(out EnemyBase enemy))
                {
                    enemy.TakeDamage(critical ? damage * 2 : damage, direction, critical);
                    if (pierceLeft-- > 0) return;
                }
            }
            else
            {
                if (other.GetComponent<EnemyBase>()) return;
                if (other.TryGetComponent(out PlayerHealth player)) player.TakeDamage(damage);
            }
            // 적·플레이어·벽 중 하나에 닿으면 사라진다.
            Despawn();
        }

        public void Despawn()
        {
            if (spent) return;
            spent = true;
            body.linearVelocity = Vector2.zero;
            PoolManager.Release(this);
        }
    }
}

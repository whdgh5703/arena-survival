using UnityEngine;

namespace ArenaSurvival
{
    // 플레이어와 일정 거리를 유지하며 옆으로 돌고, 주기적으로 총알을 쏘는 적
    public class ShooterEnemy : EnemyBase
    {
        [SerializeField] Bullet bulletPrefab;
        [SerializeField] float preferredDistance = 5f;
        [SerializeField] float fireInterval = 1.8f;
        [SerializeField] float bulletSpeed = 6f;
        [SerializeField] int bulletDamage = 1;
        // 한 번에 쏘는 탄 수와 벌어지는 각도 (화염 사수는 3갈래)
        [SerializeField] int bulletsPerShot = 1;
        [SerializeField] float spreadAngle = 15f;
        float nextFireTime;
        float strafeSign;
        float approachUntil;
        float nextStrafeFlip;

        public override void Init(Transform target, float speedMultiplier, float healthMultiplier)
        {
            base.Init(target, speedMultiplier, healthMultiplier);
            // 등장하자마자 쏘지 않도록 첫 발사를 늦춘다.
            nextFireTime = Time.time + Random.Range(1f, 2f);
            strafeSign = Random.value < 0.5f ? -1f : 1f;
        }

        protected override void Move()
        {
            Vector2 toTarget = (Vector2)target.position - body.position;
            float distance = toTarget.magnitude;
            Vector2 forward = toTarget / Mathf.Max(distance, 0.01f);
            Vector2 side = new Vector2(-forward.y, forward.x) * strafeSign;

            Vector2 direction;
            // 장애물에 가려 쏠 수 없으면 거리를 유지하지 않고 길을 따라 다가온다.
            if (!HasLineOfSight()) approachUntil = Time.time + 1.2f;
            var mode = UpdateRangeMode(distance, preferredDistance, 1.5f);
            // 가려졌다 보였다 할 때마다 다가갔다 물러났다 하지 않도록, 가려진 뒤 1.2초 동안은 물러나지 않는다.
            if (Time.time < approachUntil) direction = distance > 3f ? forward : side;
            else if (mode == RangeMode.Approach) direction = forward;
            else if (mode == RangeMode.Retreat) direction = -forward;
            else direction = side;
            SmoothMove(Steer(direction) * Speed);
        }

        protected override void Update()
        {
            base.Update();
            if (!Active || Time.time < nextFireTime || !HasLineOfSight()) return;
            nextFireTime = Time.time + fireInterval;
            Vector2 aim = ((Vector2)target.position - body.position).normalized;
            float center = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            for (int i = 0; i < bulletsPerShot; i++)
            {
                float angle = center + (i - (bulletsPerShot - 1) / 2f) * spreadAngle;
                var rotation = Quaternion.Euler(0f, 0f, angle);
                Vector2 direction = rotation * Vector2.right;
                var bullet = PoolManager.Get(bulletPrefab, (Vector3)(body.position + aim * 0.6f), rotation);
                bullet.Launch(direction, bulletSpeed, bulletDamage);
            }
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            // 벽에 막히면 도는 방향을 바꾼다.
            // (너무 자주 바뀌면 벽 앞에서 왔다 갔다 하므로 1초에 한 번까지만)
            if (!collision.rigidbody && Time.time >= nextStrafeFlip)
            {
                strafeSign = -strafeSign;
                nextStrafeFlip = Time.time + 1f;
            }
        }
    }
}

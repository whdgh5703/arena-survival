using UnityEngine;

namespace ArenaSurvival
{
    // 저격수: 멀리 떨어져서 천천히 맴돌다가, 붉은 조준선으로 예고한 뒤 아주 빠른 탄을 쏜다.
    // 조준선이 굵어지며 고정되는 순간 옆으로 피하면 된다.
    public class SniperEnemy : EnemyBase
    {
        [SerializeField] Bullet bulletPrefab;
        [SerializeField] LineRenderer aimLine;
        [SerializeField] float preferredDistance = 8f;
        [SerializeField] float fireInterval = 2.8f;
        [SerializeField] float aimTime = 0.9f;
        [SerializeField] float bulletSpeed = 16f;
        float nextAimTime;
        float aimEnd;
        bool aiming;
        Vector2 aimDirection;
        float strafeSign;
        float approachUntil;

        public override void Init(Transform target, float speedMultiplier, float healthMultiplier)
        {
            base.Init(target, speedMultiplier, healthMultiplier);
            nextAimTime = Time.time + Random.Range(1.5f, 2.5f);
            aiming = false;
            aimLine.enabled = false;
            strafeSign = Random.value < 0.5f ? -1f : 1f;
        }

        public override void Freeze()
        {
            base.Freeze();
            aiming = false;
            aimLine.enabled = false;
        }

        protected override void Move()
        {
            if (aiming)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }
            Vector2 toTarget = (Vector2)target.position - body.position;
            float distance = toTarget.magnitude;
            Vector2 forward = toTarget / Mathf.Max(distance, 0.01f);
            // 장애물에 가려 쏠 수 없으면 거리를 유지하지 않고 길을 따라 다가온다.
            if (!HasLineOfSight()) approachUntil = Time.time + 1.2f;
            bool approach = Time.time < approachUntil;
            Vector2 side = new Vector2(-forward.y, forward.x) * strafeSign;
            // 가려진 뒤 1.2초 동안은 물러나지 않는다 (보였다 가려졌다 할 때 왔다 갔다 하지 않게)
            var mode = UpdateRangeMode(distance, preferredDistance, 2f);
            Vector2 direction = approach ? (distance > 3f ? forward : side)
                : mode == RangeMode.Approach ? forward
                : mode == RangeMode.Retreat ? -forward
                : side;
            SmoothMove(Steer(direction) * Speed);
        }

        protected override bool HoldingStill => aiming;

        protected override void Update()
        {
            base.Update();
            if (!Active) return;
            if (!aiming && Time.time >= nextAimTime && HasLineOfSight())
            {
                aiming = true;
                aimEnd = Time.time + aimTime;
                aimLine.enabled = true;
            }
            if (!aiming) return;

            float left = aimEnd - Time.time;
            // 처음엔 플레이어를 따라가다가 마지막 0.3초에 방향을 고정한다.
            if (left > 0.3f) aimDirection = ((Vector2)target.position - body.position).normalized;
            Vector3 start = body.position;
            aimLine.SetPosition(0, start);
            aimLine.SetPosition(1, start + (Vector3)(aimDirection * 30f));
            float width = left > 0.3f ? 0.04f : 0.12f;
            aimLine.startWidth = aimLine.endWidth = width;
            var color = new Color(1f, 0.2f, 0.2f, left > 0.3f ? 0.45f : 0.9f);
            aimLine.startColor = aimLine.endColor = color;

            if (left > 0f) return;
            aiming = false;
            aimLine.enabled = false;
            nextAimTime = Time.time + fireInterval;
            float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
            var bullet = PoolManager.Get(bulletPrefab, (Vector3)(body.position + aimDirection * 0.6f), Quaternion.Euler(0f, 0f, angle));
            bullet.Launch(aimDirection, bulletSpeed, 1);
            SoundManager.Play(Sfx.Shoot, 0.8f);
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (!collision.rigidbody) strafeSign = -strafeSign;
        }
    }
}

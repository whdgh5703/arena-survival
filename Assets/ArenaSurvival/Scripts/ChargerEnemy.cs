using UnityEngine;

namespace ArenaSurvival
{
    // 가까이 다가와 멈춘 뒤, 빨갛게 깜빡이며 예고하고 플레이어 쪽으로 빠르게 돌진하는 적
    public class ChargerEnemy : EnemyBase
    {
        enum Phase { Approach, Windup, Charge, Recover }

        [SerializeField] float chargeRange = 5f;
        [SerializeField] float windupTime = 0.6f;
        [SerializeField] float chargeTime = 0.45f;
        [SerializeField] float chargeSpeedMultiplier = 4.5f;
        [SerializeField] float recoverTime = 0.9f;
        Phase phase;
        float phaseEnd;
        Vector2 chargeDirection;

        public override void Init(Transform target, float speedMultiplier, float healthMultiplier)
        {
            base.Init(target, speedMultiplier, healthMultiplier);
            phase = Phase.Approach;
        }

        protected override void Move()
        {
            Vector2 toTarget = (Vector2)target.position - body.position;
            switch (phase)
            {
                case Phase.Approach:
                    body.linearVelocity = Steer(toTarget) * Speed;
                    if (toTarget.magnitude < chargeRange) Enter(Phase.Windup, windupTime);
                    break;
                case Phase.Windup:
                    body.linearVelocity = Vector2.zero;
                    chargeDirection = toTarget.normalized;
                    if (Time.time >= phaseEnd) Enter(Phase.Charge, chargeTime);
                    break;
                case Phase.Charge:
                    body.linearVelocity = chargeDirection * Speed * chargeSpeedMultiplier;
                    if (Time.time >= phaseEnd) Enter(Phase.Recover, recoverTime);
                    break;
                default:
                    body.linearVelocity = Vector2.zero;
                    if (Time.time >= phaseEnd) Enter(Phase.Approach, 0f);
                    break;
            }
        }

        // 예고·회복 중에는 일부러 멈춰 있다.
        protected override bool HoldingStill => phase == Phase.Windup || phase == Phase.Recover;

        void Enter(Phase next, float duration)
        {
            phase = next;
            phaseEnd = Time.time + duration;
        }

        protected override void Update()
        {
            // 돌진 예고: 빨강/원래 색으로 빠르게 깜빡인다.
            tint = phase == Phase.Windup && Mathf.Repeat(Time.time * 12f, 1f) < 0.5f ? new Color(1f, 0.3f, 0.25f) : (Color?)null;
            base.Update();
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            // 돌진 중 벽에 부딪히면 멈춘다.
            if (phase == Phase.Charge && !collision.rigidbody) Enter(Phase.Recover, recoverTime);
        }
    }
}

using UnityEngine;

namespace ArenaSurvival
{
    // 자폭병: 빠르게 다가와 가까워지면 멈추고 깜빡이며 붉은 고리로 폭발 범위를 예고한 뒤 터진다.
    // 터지기 전에 처치하거나 범위 밖으로 피하면 된다. 스스로 터지면 처치 보상은 없다.
    public class BomberEnemy : EnemyBase
    {
        [SerializeField] float triggerRange = 1.8f;
        [SerializeField] float fuseTime = 0.8f;
        [SerializeField] float blastRadius = 2.2f;
        [SerializeField] int blastDamage = 2;
        float explodeTime;
        bool armed;

        public override void Init(Transform target, float speedMultiplier, float healthMultiplier)
        {
            base.Init(target, speedMultiplier, healthMultiplier);
            armed = false;
        }

        protected override void Move()
        {
            if (armed)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }
            Vector2 toTarget = (Vector2)target.position - body.position;
            body.linearVelocity = Steer(toTarget) * Speed;
            if (toTarget.magnitude < triggerRange)
            {
                armed = true;
                explodeTime = Time.time + fuseTime;
                Effects.SpawnWarning(body.position, fuseTime, blastRadius * 2f);
            }
        }

        protected override bool HoldingStill => armed;

        protected override void Update()
        {
            tint = armed && Mathf.Repeat(Time.time * 14f, 1f) < 0.5f ? new Color(1f, 0.35f, 0.25f) : (Color?)null;
            base.Update();
            if (!Active || !armed || Time.time < explodeTime) return;
            Effects.Puff(transform.position, new Color(1f, 0.55f, 0.15f), blastRadius * 2.2f, 0.35f);
            CameraShake.Shake(0.3f, 0.25f);
            SoundManager.Play(Sfx.EnemyDie);
            if (Vector2.Distance(target.position, transform.position) <= blastRadius)
                target.GetComponent<PlayerHealth>().TakeDamage(blastDamage);
            SelfDestruct();
        }
    }
}
